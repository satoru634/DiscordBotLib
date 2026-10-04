using System.Text.RegularExpressions;

namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// 受信した本文のメンションを加工する（仕様 2.2）。
    /// </summary>
    public static partial class MentionFormatter
    {
        /// <summary>ユーザーメンション（<c>&lt;@ID&gt;</c> または旧形式の <c>&lt;@!ID&gt;</c>）。</summary>
        [GeneratedRegex(@"<@!?(\d+)>")]
        private static partial Regex UserMentionRegex();

        /// <summary>
        /// 本文を加工する。
        /// ボット自身へのメンションを取り除き、他のユーザーへのメンションを <c>@表示名</c> に置き換え、前後の空白を取り除く。
        /// </summary>
        /// <param name="content">受信した本文</param>
        /// <param name="botUserId">ボット自身のユーザー ID</param>
        /// <param name="resolveDisplayName">
        /// ユーザー ID から表示名を解決する関数。解決できない場合は null を返す（その場合、メンションは元のまま残す）。
        /// </param>
        /// <returns>加工後の本文</returns>
        public static string Format(string? content, ulong botUserId, Func<ulong, string?> resolveDisplayName)
        {
            if (string.IsNullOrEmpty(content))
            {
                return string.Empty;
            }

            string replaced = UserMentionRegex().Replace(content, match =>
            {
                if (!ulong.TryParse(match.Groups[1].Value, out ulong userId))
                {
                    return match.Value;
                }

                if (userId == botUserId)
                {
                    return string.Empty;
                }

                string? name = resolveDisplayName(userId);
                return string.IsNullOrWhiteSpace(name) ? match.Value : "@" + name;
            });

            return replaced.Trim();
        }
    }
}
