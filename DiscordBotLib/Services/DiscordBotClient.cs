using System.Globalization;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using DiscordBotLib.Helpers;
using DiscordBotLib.Models;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// Discord.Net（<see cref="DiscordSocketClient"/>）を用いた <see cref="IDiscordBotClient"/> の実装。
    /// 起動ごとに <see cref="DiscordSocketClient"/> を生成し、停止時に破棄する。
    /// </summary>
    public sealed class DiscordBotClient : IDiscordBotClient
    {
        /// <summary>メンション・DM の本文を受信するために必要な Intent。</summary>
        internal const GatewayIntents RequiredIntents =
            GatewayIntents.Guilds | GatewayIntents.GuildMessages | GatewayIntents.DirectMessages | GatewayIntents.MessageContent;

        /// <summary>起動・停止を直列化するためのロック。</summary>
        private readonly SemaphoreSlim _lifecycleLock = new SemaphoreSlim(1, 1);

        /// <summary>状態の読み書きを保護するためのロック。</summary>
        private readonly object _stateLock = new object();

        private CultureInfo _culture;
        private DiscordSocketClient? _client;
        private BotConnectionState _state = BotConnectionState.Stopped;
        private volatile bool _isStopping;

        /// <summary>例外メッセージの既定の言語（日本語）。</summary>
        public static CultureInfo DefaultCulture => LibStrings.DefaultCulture;

        /// <summary>
        /// 例外メッセージの言語を既定（日本語）として初期化する。
        /// </summary>
        public DiscordBotClient()
            : this(DefaultCulture)
        {
        }

        /// <summary>
        /// 例外メッセージの言語を指定して初期化する。
        /// </summary>
        /// <param name="culture">例外メッセージの言語（日本語・英語。未対応の言語の場合は日本語）</param>
        /// <exception cref="ArgumentNullException"><paramref name="culture"/> が null の場合</exception>
        public DiscordBotClient(CultureInfo culture)
        {
            ArgumentNullException.ThrowIfNull(culture);
            _culture = culture;
        }

        /// <inheritdoc />
        public CultureInfo Culture
        {
            get => Volatile.Read(ref _culture);
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                Volatile.Write(ref _culture, value);
            }
        }

        /// <inheritdoc />
        public BotConnectionState State
        {
            get { lock (_stateLock) { return _state; } }
        }

        /// <inheritdoc />
        public string? BotUserName { get; private set; }

        /// <inheritdoc />
        public Exception? LastError { get; private set; }

        /// <inheritdoc />
        public event EventHandler<BotConnectionStateChangedEventArgs>? StateChanged;

        /// <inheritdoc />
        public event EventHandler<IncomingMessageEventArgs>? MessageReceived;

        /// <inheritdoc />
        public event EventHandler<SlashCommandEventArgs>? SlashCommandReceived;

        /// <inheritdoc />
        public event EventHandler<AutocompleteEventArgs>? AutocompleteReceived;

        /// <inheritdoc />
        public event EventHandler? GuildsChanged;

        /// <inheritdoc />
        public async Task StartAsync(string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException(LibStrings.Get("Error_TokenEmpty", Culture), nameof(token));
            }

            await _lifecycleLock.WaitAsync(cancellationToken);
            try
            {
                if (State is not (BotConnectionState.Stopped or BotConnectionState.Error))
                {
                    throw new InvalidOperationException(LibStrings.Get("Error_AlreadyStarted", Culture));
                }

                cancellationToken.ThrowIfCancellationRequested();
                _isStopping = false;
                LastError = null;
                SetState(BotConnectionState.Connecting);

                DiscordSocketClient client = new DiscordSocketClient(new DiscordSocketConfig
                {
                    GatewayIntents = RequiredIntents,
                });
                client.Connected += OnConnectedAsync;
                client.Disconnected += OnDisconnectedAsync;
                client.MessageReceived += OnMessageReceivedAsync;
                client.SlashCommandExecuted += OnSlashCommandExecutedAsync;
                client.AutocompleteExecuted += OnAutocompleteExecutedAsync;
                client.GuildAvailable += OnGuildChangedAsync;
                client.GuildUnavailable += OnGuildChangedAsync;
                client.JoinedGuild += OnGuildChangedAsync;
                client.LeftGuild += OnGuildChangedAsync;
                client.GuildUpdated += OnGuildUpdatedAsync;
                _client = client;

                try
                {
                    // LoginAsync は形式不正のトークンでも警告を出すだけで接続を続けるため、接続前に自前で検証する
                    TokenUtils.ValidateToken(TokenType.Bot, token);
                    await client.LoginAsync(TokenType.Bot, token);
                    await client.StartAsync();
                }
                catch (Exception ex)
                {
                    await DisposeClientAsync();
                    DiscordBotException error = new DiscordBotException(GetLoginFailureMessage(ex, Culture), ex);
                    LastError = error;
                    SetState(BotConnectionState.Error, error);
                    throw error;
                }
            }
            finally
            {
                _lifecycleLock.Release();
            }
        }

        /// <inheritdoc />
        public async Task StopAsync()
        {
            await _lifecycleLock.WaitAsync();
            try
            {
                if (State is BotConnectionState.Stopped or BotConnectionState.Error)
                {
                    return;
                }

                _isStopping = true;
                SetState(BotConnectionState.Stopping);
                await DisposeClientAsync();
                BotUserName = null;
                SetState(BotConnectionState.Stopped);
            }
            finally
            {
                _lifecycleLock.Release();
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<GuildInfo> GetGuilds()
        {
            DiscordSocketClient? client = _client;
            if (client == null || State != BotConnectionState.Running)
            {
                return Array.Empty<GuildInfo>();
            }

            // 接続した直後は、サーバーの情報（名前・チャンネル・ロール）が少し遅れて届くため、届いていないサーバーは含めない
            return client.Guilds
                .Where(IsGuildReady)
                .Select(ToGuildInfo)
                .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <inheritdoc />
        public async Task RegisterGuildCommandsAsync(
            ulong guildId, IReadOnlyList<SlashCommandDefinition> commands, CancellationToken cancellationToken = default)
        {
            CultureInfo culture = Culture;
            SlashCommandValidator.Validate(commands, culture);

            DiscordSocketClient? client = _client;
            if (client == null || State != BotConnectionState.Running)
            {
                throw new InvalidOperationException(LibStrings.Get("Error_NotRunning", culture));
            }

            SocketGuild guild = client.GetGuild(guildId)
                ?? throw new DiscordBotException(LibStrings.Format("Error_GuildNotFound", culture, guildId));

            ApplicationCommandProperties[] properties = commands
                .Select(c => (ApplicationCommandProperties)SlashCommandPropertiesFactory.Create(c))
                .ToArray();
            try
            {
                await guild.BulkOverwriteApplicationCommandAsync(properties, new RequestOptions { CancelToken = cancellationToken });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (HttpException ex) when (ex.HttpCode == System.Net.HttpStatusCode.Forbidden)
            {
                // 「applications.commands」のスコープなしで招待されたボットは、コマンドを登録できない
                throw new DiscordBotException(LibStrings.Get("Error_MissingCommandsScope", culture), ex);
            }
            catch (Exception ex)
            {
                throw new DiscordBotException(LibStrings.Get("Error_RegisterCommandsFailed", culture), ex);
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await StopAsync();
            _lifecycleLock.Dispose();
        }

        /// <summary>
        /// 回復しない切断が起きたときに、クライアントを破棄してエラー状態にする。
        /// </summary>
        private async Task StopWithErrorAsync(DiscordBotException error)
        {
            await _lifecycleLock.WaitAsync();
            try
            {
                if (State is BotConnectionState.Stopped or BotConnectionState.Error)
                {
                    return;
                }

                _isStopping = true;
                await DisposeClientAsync();
                BotUserName = null;
                LastError = error;
                SetState(BotConnectionState.Error, error);
            }
            finally
            {
                _lifecycleLock.Release();
            }
        }

        /// <summary>
        /// クライアントのイベント購読を解除し、切断・ログアウトして破棄する。切断時の例外は無視する。
        /// </summary>
        private async Task DisposeClientAsync()
        {
            DiscordSocketClient? client = _client;
            _client = null;
            if (client == null)
            {
                return;
            }

            client.Connected -= OnConnectedAsync;
            client.Disconnected -= OnDisconnectedAsync;
            client.MessageReceived -= OnMessageReceivedAsync;
            client.SlashCommandExecuted -= OnSlashCommandExecutedAsync;
            client.AutocompleteExecuted -= OnAutocompleteExecutedAsync;
            client.GuildAvailable -= OnGuildChangedAsync;
            client.GuildUnavailable -= OnGuildChangedAsync;
            client.JoinedGuild -= OnGuildChangedAsync;
            client.LeftGuild -= OnGuildChangedAsync;
            client.GuildUpdated -= OnGuildUpdatedAsync;
            try
            {
                await client.StopAsync();
                await client.LogoutAsync();
            }
            catch (Exception)
            {
                // 停止処理中の例外は回復手段がないため無視する
            }

            client.Dispose();
        }

        /// <summary>
        /// 状態を変更し、変化があれば <see cref="StateChanged"/> を発生させる。
        /// </summary>
        private void SetState(BotConnectionState newState, Exception? error = null)
        {
            BotConnectionState oldState;
            lock (_stateLock)
            {
                oldState = _state;
                if (oldState == newState)
                {
                    return;
                }

                _state = newState;
            }

            StateChanged?.Invoke(this, new BotConnectionStateChangedEventArgs(oldState, newState, error));
        }

        /// <summary>
        /// Gateway への接続完了（READY / RESUMED 受信後）時の処理。
        /// </summary>
        private Task OnConnectedAsync()
        {
            if (_isStopping)
            {
                return Task.CompletedTask;
            }

            BotUserName = _client?.CurrentUser?.Username;
            SetState(BotConnectionState.Running);
            return Task.CompletedTask;
        }

        /// <summary>
        /// サーバーの情報が届いた・使えなくなった、サーバーに参加した・外れたときの処理。
        /// </summary>
        private Task OnGuildChangedAsync(SocketGuild guild)
        {
            RaiseGuildsChanged();
            return Task.CompletedTask;
        }

        /// <summary>
        /// サーバーの情報が更新されたときの処理。一覧に表示する名前が変わった場合だけ通知する。
        /// </summary>
        private Task OnGuildUpdatedAsync(SocketGuild before, SocketGuild after)
        {
            if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            {
                RaiseGuildsChanged();
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// 稼働中であれば <see cref="GuildsChanged"/> を発生させる。
        /// </summary>
        private void RaiseGuildsChanged()
        {
            if (_isStopping || State != BotConnectionState.Running)
            {
                return;
            }

            GuildsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// サーバーの情報（名前など）が届いていて、使える状態かどうか。
        /// </summary>
        internal static bool IsGuildReady(SocketGuild guild) => guild.IsConnected && !string.IsNullOrEmpty(guild.Name);

        /// <summary>
        /// Gateway からの切断時の処理。回復しない切断はエラーとして停止し、それ以外は自動再接続に任せる。
        /// </summary>
        private Task OnDisconnectedAsync(Exception exception)
        {
            if (_isStopping)
            {
                return Task.CompletedTask;
            }

            // 無効なトークン（REST の HTTP 401）や、設定の見直しが必要な切断コードは、再接続しても回復しないためエラーにする
            string? fatalReason = FatalDisconnectDetector.GetFatalReason(exception, Culture);
            if (fatalReason != null)
            {
                // 切断イベントの中でクライアントを停止するとデッドロックするため、別タスクで停止する
                DiscordBotException error = new DiscordBotException(fatalReason, exception);
                _ = Task.Run(() => StopWithErrorAsync(error));
                return Task.CompletedTask;
            }

            SetState(BotConnectionState.Connecting, exception);
            return Task.CompletedTask;
        }

        /// <summary>
        /// メッセージ受信時の処理。応答対象であれば加工して <see cref="MessageReceived"/> を発生させる。
        /// </summary>
        private Task OnMessageReceivedAsync(SocketMessage message)
        {
            if (_isStopping || message is not SocketUserMessage userMessage)
            {
                return Task.CompletedTask;
            }

            ISelfUser? self = _client?.CurrentUser;
            if (self == null)
            {
                return Task.CompletedTask;
            }

            bool isDirectMessage = userMessage.Channel is IDMChannel;
            bool mentionsBot = userMessage.MentionedUserIds.Contains(self.Id);
            string content = MentionFormatter.Format(userMessage.Content, self.Id, userId => ResolveMentionedUserName(userMessage, userId));
            if (!MessageFilter.ShouldRespond(userMessage.Author.IsBot, isDirectMessage, mentionsBot, content))
            {
                return Task.CompletedTask;
            }

            string? guildName = null;
            string? channelName = null;
            if (userMessage.Channel is SocketGuildChannel guildChannel)
            {
                guildName = guildChannel.Guild.Name;
                channelName = guildChannel.Name;
            }

            InteractionScope? scope = isDirectMessage ? null : ResolveScope(userMessage.Channel, userMessage.Author);
            SocketIncomingMessage incoming = new SocketIncomingMessage(
                userMessage, isDirectMessage, guildName, channelName, ResolveDisplayName(userMessage.Author), content, () => Culture, scope);
            try
            {
                MessageReceived?.Invoke(this, new IncomingMessageEventArgs(incoming));
            }
            catch (Exception)
            {
                // 購読側の例外で Discord の受信処理を止めないよう、ここで握りつぶす（購読側で処理すること）
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// スラッシュコマンドの受信時の処理。サーバーで実行されたものだけを <see cref="SlashCommandReceived"/> で伝える。
        /// </summary>
        private Task OnSlashCommandExecutedAsync(SocketSlashCommand command)
        {
            if (_isStopping || command.GuildId is not ulong guildId)
            {
                return Task.CompletedTask;
            }

            SocketGuild? guild = _client?.GetGuild(guildId);
            InteractionScope scope = ResolveInteractionScope(guildId, command.ChannelId, command.Channel, command.User);
            SocketSlashCommandContext context = new SocketSlashCommandContext(
                command, scope, guild?.Name ?? string.Empty, ResolveDisplayName(command.User), () => Culture);
            try
            {
                SlashCommandReceived?.Invoke(this, new SlashCommandEventArgs(context));
            }
            catch (Exception)
            {
                // 購読側の例外で Discord の受信処理を止めないよう、ここで握りつぶす（購読側で処理すること）
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// オートコンプリートの問い合わせの受信時の処理。サーバーで行われたものだけを <see cref="AutocompleteReceived"/> で伝える。
        /// </summary>
        private Task OnAutocompleteExecutedAsync(SocketAutocompleteInteraction interaction)
        {
            if (_isStopping || interaction.GuildId is not ulong guildId)
            {
                return Task.CompletedTask;
            }

            InteractionScope scope = ResolveInteractionScope(guildId, interaction.ChannelId, interaction.Channel, interaction.User);
            SocketAutocompleteContext context = new SocketAutocompleteContext(interaction, scope, () => Culture);
            try
            {
                AutocompleteReceived?.Invoke(this, new AutocompleteEventArgs(context));
            }
            catch (Exception)
            {
                // 購読側の例外で Discord の受信処理を止めないよう、ここで握りつぶす
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// メッセージのチャンネルと発言者から、場所と権限に関わる情報を解決する（サーバーでの発言のみ）。
        /// </summary>
        private InteractionScope? ResolveScope(ISocketMessageChannel channel, IUser author)
        {
            if (channel is not SocketGuildChannel guildChannel)
            {
                return null;
            }

            return ResolveInteractionScope(guildChannel.Guild.Id, channel.Id, channel, author);
        }

        /// <summary>
        /// サーバー・チャンネル・ユーザーから、場所と権限に関わる情報を解決する。
        /// チャンネルが手元にない場合（キャッシュにない場合）は、クライアントから探す。
        /// </summary>
        private InteractionScope ResolveInteractionScope(ulong guildId, ulong? channelId, IChannel? channel, IUser user)
        {
            ulong resolvedChannelId = channelId ?? channel?.Id ?? 0;
            IChannel? resolvedChannel = channel ?? (resolvedChannelId != 0 ? _client?.GetChannel(resolvedChannelId) : null);
            ulong? parentChannelId = (resolvedChannel as SocketThreadChannel)?.ParentChannel?.Id;
            string? channelName = (resolvedChannel as IGuildChannel)?.Name;

            IReadOnlyList<ulong> roleIds = Array.Empty<ulong>();
            bool isAdministrator = false;
            if (user is SocketGuildUser guildUser)
            {
                roleIds = guildUser.Roles.Where(r => !r.IsEveryone).Select(r => r.Id).ToList();
                isAdministrator = guildUser.GuildPermissions.Administrator;
            }

            return new InteractionScope(guildId, resolvedChannelId, parentChannelId, channelName, roleIds, isAdministrator);
        }

        /// <summary>
        /// サーバーの情報を、チャンネル（スレッドを除く）とロール（@everyone を除く）を含めて変換する。
        /// </summary>
        private static GuildInfo ToGuildInfo(SocketGuild guild)
        {
            List<GuildChannelInfo> channels = guild.Channels
                .Where(c => c is not SocketThreadChannel && c is SocketTextChannel or SocketForumChannel)
                .OrderBy(c => c.Position)
                .Select(c => new GuildChannelInfo(c.Id, c.Name, c switch
                {
                    SocketForumChannel => GuildChannelKind.Forum,
                    SocketVoiceChannel => GuildChannelKind.Voice,
                    SocketNewsChannel => GuildChannelKind.Announcement,
                    _ => GuildChannelKind.Text,
                }))
                .ToList();

            List<GuildRoleInfo> roles = guild.Roles
                .Where(r => !r.IsEveryone)
                .OrderByDescending(r => r.Position)
                .Select(r => new GuildRoleInfo(r.Id, r.Name, r.IsManaged))
                .ToList();

            return new GuildInfo(guild.Id, guild.Name, channels, roles);
        }

        /// <summary>
        /// メッセージ内でメンションされたユーザーの表示名を解決する。見つからない場合は null を返す。
        /// </summary>
        private static string? ResolveMentionedUserName(SocketUserMessage message, ulong userId)
        {
            SocketUser? user = message.MentionedUsers.FirstOrDefault(u => u.Id == userId);
            return user == null ? null : ResolveDisplayName(user);
        }

        /// <summary>
        /// ユーザーの表示名を解決する（サーバーのメンバーであればニックネームを優先する）。
        /// </summary>
        private static string ResolveDisplayName(IUser user)
        {
            string? nickname = (user as IGuildUser)?.Nickname;
            return DisplayNameResolver.Resolve(nickname, user.GlobalName, user.Username);
        }

        /// <summary>
        /// ログイン失敗時の利用者向けメッセージを、指定した言語で返す。
        /// </summary>
        private static string GetLoginFailureMessage(Exception exception, CultureInfo culture)
        {
            string key = exception switch
            {
                ArgumentException => "Error_TokenInvalidFormat",
                HttpException { HttpCode: System.Net.HttpStatusCode.Unauthorized } => "Error_AuthenticationFailed",
                _ => "Error_LoginFailed",
            };

            return LibStrings.Get(key, culture);
        }
    }
}
