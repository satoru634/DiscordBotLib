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
        /// Gateway からの切断時の処理。回復しない切断はエラーとして停止し、それ以外は自動再接続に任せる。
        /// </summary>
        private Task OnDisconnectedAsync(Exception exception)
        {
            if (_isStopping)
            {
                return Task.CompletedTask;
            }

            int? closeCode = FindCloseCode(exception);
            string? fatalReason = closeCode.HasValue ? GatewayCloseCodes.GetFatalReason(closeCode.Value, Culture) : null;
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

            SocketIncomingMessage incoming = new SocketIncomingMessage(
                userMessage, isDirectMessage, guildName, channelName, ResolveDisplayName(userMessage.Author), content, () => Culture);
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
        /// 例外（内部例外を含む）から Gateway の切断コードを探す。
        /// </summary>
        private static int? FindCloseCode(Exception? exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is WebSocketClosedException closed)
                {
                    return closed.CloseCode;
                }
            }

            return null;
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
