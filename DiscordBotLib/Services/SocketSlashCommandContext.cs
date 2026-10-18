using System.Globalization;
using Discord;
using Discord.WebSocket;
using DiscordBotLib.Helpers;
using DiscordBotLib.Models;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// Discord.Net の <see cref="SocketSlashCommand"/> をラップした <see cref="ISlashCommandContext"/> の実装。
    /// </summary>
    internal sealed class SocketSlashCommandContext : ISlashCommandContext
    {
        /// <summary>応答ではメンションによる通知を行わない（LLM の出力などを含むため。仕様 2.5 と同じ）。</summary>
        private static readonly AllowedMentions NoMentions = new AllowedMentions(AllowedMentionTypes.None);

        private readonly SocketSlashCommand _command;
        private readonly Func<CultureInfo> _cultureProvider;

        /// <summary>遅延応答のあとに、まだ結果に差し替えていないかどうか。</summary>
        private bool _isDeferredPending;

        /// <summary>
        /// 受信したコマンドと、解決済みの情報を指定して初期化する。
        /// </summary>
        public SocketSlashCommandContext(
            SocketSlashCommand command, InteractionScope scope, string guildName, string userDisplayName, Func<CultureInfo> cultureProvider)
        {
            _command = command;
            _cultureProvider = cultureProvider;
            GuildId = scope.GuildId;
            GuildName = guildName;
            ChannelId = scope.ChannelId;
            ParentChannelId = scope.ParentChannelId;
            ChannelName = scope.ChannelName;
            UserRoleIds = scope.UserRoleIds;
            IsUserAdministrator = scope.IsUserAdministrator;
            UserDisplayName = userDisplayName;
            Options = command.Data.Options.ToDictionary(o => o.Name, o => (object?)o.Value, StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public string CommandName => _command.Data.Name;

        /// <inheritdoc />
        public IReadOnlyDictionary<string, object?> Options { get; }

        /// <inheritdoc />
        public ulong GuildId { get; }

        /// <inheritdoc />
        public string GuildName { get; }

        /// <inheritdoc />
        public ulong ChannelId { get; }

        /// <inheritdoc />
        public ulong? ParentChannelId { get; }

        /// <inheritdoc />
        public string? ChannelName { get; }

        /// <inheritdoc />
        public string Location => MessageLocation.Format(false, GuildName, ChannelName);

        /// <inheritdoc />
        public ulong UserId => _command.User.Id;

        /// <inheritdoc />
        public string UserDisplayName { get; }

        /// <inheritdoc />
        public IReadOnlyList<ulong> UserRoleIds { get; }

        /// <inheritdoc />
        public bool IsUserAdministrator { get; }

        /// <inheritdoc />
        public bool HasResponded => _command.HasResponded;

        /// <inheritdoc />
        public async Task DeferAsync(bool ephemeral, CancellationToken cancellationToken = default)
        {
            await RunAsync(() => _command.DeferAsync(ephemeral, CreateRequestOptions(cancellationToken)));
            _isDeferredPending = true;
        }

        /// <inheritdoc />
        public async Task RespondAsync(string text, bool ephemeral, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<string> chunks = SplitOrThrow(text);
            RequestOptions options = CreateRequestOptions(cancellationToken);
            await RunAsync(async () =>
            {
                if (_isDeferredPending)
                {
                    // 遅延応答の「考え中…」を、結果の最初の断片に差し替える
                    await _command.ModifyOriginalResponseAsync(p =>
                    {
                        p.Content = chunks[0];
                        p.AllowedMentions = NoMentions;
                    }, options);
                    _isDeferredPending = false;
                }
                else
                {
                    await _command.RespondAsync(chunks[0], ephemeral: ephemeral, allowedMentions: NoMentions, options: options);
                }

                for (int i = 1; i < chunks.Count; i++)
                {
                    await _command.FollowupAsync(chunks[i], ephemeral: ephemeral, allowedMentions: NoMentions, options: options);
                }
            });
        }

        /// <inheritdoc />
        public async Task FollowupAsync(string text, bool ephemeral, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<string> chunks = SplitOrThrow(text);
            RequestOptions options = CreateRequestOptions(cancellationToken);
            await RunAsync(async () =>
            {
                foreach (string chunk in chunks)
                {
                    await _command.FollowupAsync(chunk, ephemeral: ephemeral, allowedMentions: NoMentions, options: options);
                }
            });
        }

        /// <summary>
        /// 本文を 2000 文字以内に分割する。空の場合は例外にする。
        /// </summary>
        private IReadOnlyList<string> SplitOrThrow(string text)
        {
            CultureInfo culture = _cultureProvider();
            IReadOnlyList<string> chunks = MessageSplitter.Split(text, culture: culture);
            if (chunks.Count == 0)
            {
                throw new ArgumentException(LibStrings.Get("Error_ResponseEmpty", culture), nameof(text));
            }

            return chunks;
        }

        /// <summary>
        /// キャンセルトークンを指定した Discord.Net の要求オプションを作る。
        /// </summary>
        private static RequestOptions CreateRequestOptions(CancellationToken cancellationToken) => new RequestOptions { CancelToken = cancellationToken };

        /// <summary>
        /// Discord.Net の呼び出しを実行し、失敗を <see cref="DiscordBotException"/> に変換する（キャンセルはそのまま伝える）。
        /// </summary>
        private async Task RunAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new DiscordBotException(LibStrings.Get("Error_InteractionResponseFailed", _cultureProvider()), ex);
            }
        }
    }
}
