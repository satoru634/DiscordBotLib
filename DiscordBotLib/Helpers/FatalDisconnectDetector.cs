using System.Globalization;
using System.Net;
using Discord.Net;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// Discord.Net の切断（<c>Disconnected</c> イベント）の原因となった例外から、再接続しても回復しない切断かどうかを判定する。
    /// </summary>
    /// <remarks>
    /// Discord.Net は Gateway（WebSocket）に接続する前に、トークンを付けて REST API（Gateway の URL の取得）を呼ぶ。
    /// そのため、形式は正しいが無効なトークンは、WebSocket の切断コード 4004 ではなく、この REST 呼び出しの HTTP 401
    /// （<see cref="HttpException"/>）として届き、Discord.Net はそれを一時的な切断として再接続を繰り返す（Discord.Net 3.20.1 で確認）。
    /// 例外の型は Discord.Net のものを参照するが、Discord との通信は行わないため、ユニットテストで確認できる。
    /// </remarks>
    public static class FatalDisconnectDetector
    {
        /// <summary>
        /// 回復しない切断であれば、利用者向けの理由を返す。回復可能な（再接続すべき）切断の場合は null を返す。
        /// <list type="bullet">
        /// <item>例外の連鎖に <see cref="WebSocketClosedException"/> があれば、その切断コードで判定する（<see cref="GatewayCloseCodes"/>）。</item>
        /// <item>例外の連鎖に HTTP 401（Unauthorized）の <see cref="HttpException"/> があれば、トークンが無効として認証失敗とする。</item>
        /// </list>
        /// </summary>
        /// <param name="exception">切断の原因となった例外（内部例外・<see cref="AggregateException"/> の内部例外もたどる）</param>
        /// <param name="culture">理由の言語（日本語・英語。null または未対応の言語の場合は日本語）</param>
        public static string? GetFatalReason(Exception? exception, CultureInfo? culture)
        {
            foreach (Exception current in Enumerate(exception))
            {
                switch (current)
                {
                    case WebSocketClosedException closed:
                        string? reason = GatewayCloseCodes.GetFatalReason(closed.CloseCode, culture);
                        if (reason != null)
                        {
                            return reason;
                        }

                        break;

                    case HttpException { HttpCode: HttpStatusCode.Unauthorized }:
                        return LibStrings.Get("Error_AuthenticationFailed", culture);
                }
            }

            return null;
        }

        /// <summary>
        /// 例外と、その内部例外（<see cref="AggregateException"/> の場合はすべての内部例外）を順にたどる。
        /// </summary>
        private static IEnumerable<Exception> Enumerate(Exception? exception)
        {
            if (exception == null)
            {
                yield break;
            }

            Stack<Exception> pending = new Stack<Exception>();
            pending.Push(exception);
            while (pending.Count > 0)
            {
                Exception current = pending.Pop();
                yield return current;

                if (current is AggregateException aggregate)
                {
                    for (int i = aggregate.InnerExceptions.Count - 1; i >= 0; i--)
                    {
                        pending.Push(aggregate.InnerExceptions[i]);
                    }
                }
                else if (current.InnerException != null)
                {
                    pending.Push(current.InnerException);
                }
            }
        }
    }
}
