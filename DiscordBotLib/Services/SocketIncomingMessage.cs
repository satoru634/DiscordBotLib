using System.Globalization;
using Discord;
using DiscordBotLib.Helpers;
using DiscordBotLib.Models;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// Discord.Net の受信メッセージをラップした <see cref="IIncomingMessage"/> の実装。
    /// </summary>
    internal sealed class SocketIncomingMessage : IIncomingMessage
    {
        /// <summary>返信用のメンション設定。返信先ユーザーへの通知のみ許可する（仕様 2.5）。</summary>
        private static readonly AllowedMentions ReplyMentions = new AllowedMentions(AllowedMentionTypes.None) { MentionRepliedUser = true };

        /// <summary>通常送信用のメンション設定。すべての通知を抑止する（仕様 2.5）。</summary>
        private static readonly AllowedMentions NoMentions = new AllowedMentions(AllowedMentionTypes.None) { MentionRepliedUser = false };

        private readonly IUserMessage _source;

        /// <summary>例外メッセージの言語を取得する関数（送信時点のクライアントの設定を使う）。</summary>
        private readonly Func<CultureInfo> _cultureProvider;

        /// <inheritdoc />
        public ulong MessageId => _source.Id;

        /// <inheritdoc />
        public ulong ChannelId => _source.Channel.Id;

        /// <inheritdoc />
        public bool IsDirectMessage { get; }

        /// <inheritdoc />
        public string? GuildName { get; }

        /// <inheritdoc />
        public string? ChannelName { get; }

        /// <inheritdoc />
        public string Location => MessageLocation.Format(IsDirectMessage, GuildName, ChannelName);

        /// <inheritdoc />
        public ulong AuthorId => _source.Author.Id;

        /// <inheritdoc />
        public string AuthorDisplayName { get; }

        /// <inheritdoc />
        public string Content { get; }

        /// <summary>
        /// 受信メッセージと、加工済みの情報を指定して初期化する。
        /// </summary>
        public SocketIncomingMessage(
            IUserMessage source, bool isDirectMessage, string? guildName, string? channelName,
            string authorDisplayName, string content, Func<CultureInfo> cultureProvider)
        {
            _source = source;
            _cultureProvider = cultureProvider;
            IsDirectMessage = isDirectMessage;
            GuildName = guildName;
            ChannelName = channelName;
            AuthorDisplayName = authorDisplayName;
            Content = content;
        }

        /// <inheritdoc />
        public IDisposable EnterTypingState()
        {
            return _source.Channel.EnterTypingState();
        }

        /// <inheritdoc />
        public async Task SendResponseAsync(string text, CancellationToken cancellationToken = default)
        {
            CultureInfo culture = _cultureProvider();
            IReadOnlyList<string> chunks = MessageSplitter.Split(text, culture: culture);
            if (chunks.Count == 0)
            {
                throw new ArgumentException(LibStrings.Get("Error_ResponseEmpty", culture), nameof(text));
            }

            RequestOptions options = new RequestOptions { CancelToken = cancellationToken };
            try
            {
                for (int i = 0; i < chunks.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (i == 0 && !IsDirectMessage)
                    {
                        await _source.ReplyAsync(chunks[i], allowedMentions: ReplyMentions, options: options);
                    }
                    else
                    {
                        await _source.Channel.SendMessageAsync(chunks[i], allowedMentions: NoMentions, options: options);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new DiscordBotException(LibStrings.Get("Error_SendFailed", culture), ex);
            }
        }
    }
}
