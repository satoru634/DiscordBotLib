namespace DiscordBotLib
{
    /// <summary>
    /// DiscordBotLib が外部に公開する例外。
    /// Discord.Net 由来の例外は、この例外の <see cref="Exception.InnerException"/> に格納して送出する。
    /// </summary>
    public class DiscordBotException : Exception
    {
        /// <summary>
        /// メッセージを指定して初期化する。
        /// </summary>
        /// <param name="message">エラーメッセージ</param>
        public DiscordBotException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// メッセージと原因となった例外を指定して初期化する。
        /// </summary>
        /// <param name="message">エラーメッセージ</param>
        /// <param name="innerException">原因となった例外</param>
        public DiscordBotException(string message, Exception? innerException)
            : base(message, innerException)
        {
        }
    }
}
