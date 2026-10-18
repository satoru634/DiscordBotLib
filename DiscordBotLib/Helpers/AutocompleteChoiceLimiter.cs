using DiscordBotLib.Models;

namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// オートコンプリートの候補を、Discord の制限（最大 25 件、表示名・値は 1〜100 文字）に収める。
    /// </summary>
    public static class AutocompleteChoiceLimiter
    {
        /// <summary>返せる候補の最大数。</summary>
        public const int MaxChoices = 25;

        /// <summary>表示名・値の最大文字数。</summary>
        public const int MaxLength = 100;

        /// <summary>
        /// 先頭の 25 件までにし、表示名・値を 100 文字までに切り詰める。表示名か値が空の候補は除く。
        /// 値を切り詰めると別の値になってしまうため、値が 100 文字を超える候補も除く。
        /// </summary>
        /// <param name="choices">候補</param>
        /// <returns>制限内に収めた候補</returns>
        public static IReadOnlyList<AutocompleteChoice> Limit(IEnumerable<AutocompleteChoice> choices)
        {
            ArgumentNullException.ThrowIfNull(choices);
            return choices
                .Where(c => !string.IsNullOrWhiteSpace(c.Name) && !string.IsNullOrEmpty(c.Value) && c.Value.Length <= MaxLength)
                .Select(c => c.Name.Length <= MaxLength ? c : c with { Name = Truncate(c.Name) })
                .Take(MaxChoices)
                .ToList();
        }

        /// <summary>
        /// 100 文字までに切り詰める（サロゲートペアの途中では切らない）。
        /// </summary>
        private static string Truncate(string text)
        {
            int length = MaxLength;
            if (char.IsHighSurrogate(text[length - 1]))
            {
                length--;
            }

            return text[..length];
        }
    }
}
