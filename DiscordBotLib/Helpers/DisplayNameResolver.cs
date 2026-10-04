namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// ユーザーの表示名を解決する（仕様 2.4）。
    /// </summary>
    public static class DisplayNameResolver
    {
        /// <summary>
        /// サーバーのニックネーム → グローバル表示名 → ユーザー名 の順で、最初に空でないものを返す。
        /// </summary>
        /// <param name="nickname">サーバーのニックネーム（DM の場合は null）</param>
        /// <param name="globalName">グローバル表示名</param>
        /// <param name="username">ユーザー名</param>
        /// <returns>表示名。すべて空の場合は空文字列</returns>
        public static string Resolve(string? nickname, string? globalName, string? username)
        {
            if (!string.IsNullOrWhiteSpace(nickname))
            {
                return nickname;
            }

            if (!string.IsNullOrWhiteSpace(globalName))
            {
                return globalName;
            }

            return username ?? string.Empty;
        }
    }
}
