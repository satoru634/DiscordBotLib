using System.Globalization;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// 長い本文を Discord の文字数上限に収まるよう分割する（仕様 2.5）。
    /// </summary>
    public static class MessageSplitter
    {
        /// <summary>Discord の 1 メッセージあたりの文字数上限。</summary>
        public const int DiscordMaxMessageLength = 2000;

        /// <summary>
        /// 本文を <paramref name="maxLength"/> 文字以内の断片に分割する。
        /// 分割位置は上限以内で最も後ろにある改行を優先し（区切りの改行は断片に含めない）、改行がなければ上限の位置で区切る。
        /// サロゲートペアの途中では区切らない。空白だけの断片は送信できないため、結果から除く。
        /// </summary>
        /// <param name="text">分割する本文</param>
        /// <param name="maxLength">1 断片あたりの最大文字数（2 以上）</param>
        /// <param name="culture">例外メッセージの言語（日本語・英語。null または未対応の言語の場合は日本語）</param>
        /// <returns>分割後の断片。本文が空または空白のみの場合は空のリスト</returns>
        public static IReadOnlyList<string> Split(string? text, int maxLength = DiscordMaxMessageLength, CultureInfo? culture = null)
        {
            if (maxLength < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLength), LibStrings.Get("Error_InvalidMaxLength", culture));
            }

            List<string> chunks = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return chunks;
            }

            string rest = text;
            while (rest.Length > maxLength)
            {
                string chunk;
                int nextStart;

                // 上限ちょうどの位置にある改行も区切りに使えるよう、maxLength の位置から後ろ向きに探す
                int newlineIndex = rest.LastIndexOf('\n', maxLength);
                if (newlineIndex > 0)
                {
                    chunk = rest[..newlineIndex];
                    nextStart = newlineIndex + 1;
                }
                else
                {
                    int cut = maxLength;
                    if (char.IsHighSurrogate(rest[cut - 1]))
                    {
                        cut--;
                    }

                    chunk = rest[..cut];
                    nextStart = cut;
                }

                AddIfNotBlank(chunks, chunk.TrimEnd('\r'));
                rest = rest[nextStart..];
            }

            AddIfNotBlank(chunks, rest);
            return chunks;
        }

        /// <summary>
        /// 空白のみでない断片だけをリストに追加する。
        /// </summary>
        private static void AddIfNotBlank(List<string> chunks, string chunk)
        {
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }
        }
    }
}
