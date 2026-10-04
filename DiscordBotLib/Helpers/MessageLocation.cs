namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// ログ表示用の「場所」文字列を組み立てる（仕様 4.1）。
    /// </summary>
    public static class MessageLocation
    {
        /// <summary>DM を表す場所文字列。</summary>
        public const string DirectMessage = "DM";

        /// <summary>
        /// 場所文字列を返す。DM の場合は <c>DM</c>、それ以外は <c>サーバー名#チャンネル名</c>。
        /// </summary>
        /// <param name="isDirectMessage">DM かどうか</param>
        /// <param name="guildName">サーバー名</param>
        /// <param name="channelName">チャンネル名</param>
        public static string Format(bool isDirectMessage, string? guildName, string? channelName)
        {
            if (isDirectMessage)
            {
                return DirectMessage;
            }

            return $"{guildName}#{channelName}";
        }
    }
}
