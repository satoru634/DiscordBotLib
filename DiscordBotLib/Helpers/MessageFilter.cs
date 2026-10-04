namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// 受信メッセージに応答するかどうかを判定する（仕様 2.1）。
    /// </summary>
    public static class MessageFilter
    {
        /// <summary>
        /// 応答対象かどうかを判定する。
        /// </summary>
        /// <param name="isAuthorBot">発言者がボット（ボット自身を含む）かどうか</param>
        /// <param name="isDirectMessage">DM かどうか</param>
        /// <param name="mentionsBot">
        /// ボットがメンションされているかどうか。
        /// Discord の返信で自動的に付くメンションも含む（返信時にメンションを外した場合は含まない）。
        /// </param>
        /// <param name="processedContent">加工後の本文（<see cref="MentionFormatter.Format"/> の結果）</param>
        /// <returns>応答する場合は true</returns>
        public static bool ShouldRespond(bool isAuthorBot, bool isDirectMessage, bool mentionsBot, string? processedContent)
        {
            if (isAuthorBot)
            {
                return false;
            }

            if (!isDirectMessage && !mentionsBot)
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(processedContent);
        }
    }
}
