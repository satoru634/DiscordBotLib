using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using Discord.Net;
using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class FatalDisconnectDetectorTests
    {
        private static readonly CultureInfo Japanese = CultureInfo.GetCultureInfo("ja");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

        private const string AuthFailedJa = "Discord の認証に失敗しました。ボットトークンが正しいか確認してください。";

        /// <summary>Discord.Net が REST 呼び出しの失敗で送出する例外を作る。</summary>
        private static HttpException Http(HttpStatusCode statusCode) => new HttpException(statusCode, null!, null, null!, null!);

        // ── 無効なトークン（REST の HTTP 401） ──────────────────────────────

        [Fact]
        public void Unauthorized_IsFatalAuthenticationFailure()
        {
            // 形式は正しいが無効なトークンは、Gateway に接続する前の REST 呼び出しで HTTP 401 になる（Discord.Net 3.20.1 で確認）
            Assert.Equal(AuthFailedJa, FatalDisconnectDetector.GetFatalReason(Http(HttpStatusCode.Unauthorized), Japanese));
        }

        [Fact]
        public void Unauthorized_English()
        {
            Assert.Equal(
                "Discord authentication failed. Please check that the bot token is correct.",
                FatalDisconnectDetector.GetFatalReason(Http(HttpStatusCode.Unauthorized), English));
        }

        [Fact]
        public void Unauthorized_AsInnerException_IsFatal()
        {
            Exception wrapped = new InvalidOperationException("外側", Http(HttpStatusCode.Unauthorized));

            Assert.Equal(AuthFailedJa, FatalDisconnectDetector.GetFatalReason(wrapped, Japanese));
        }

        [Fact]
        public void Unauthorized_InsideAggregateException_IsFatal()
        {
            Exception aggregate = new AggregateException(new IOException("別の失敗"), Http(HttpStatusCode.Unauthorized));

            Assert.Equal(AuthFailedJa, FatalDisconnectDetector.GetFatalReason(aggregate, Japanese));
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.BadGateway)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        public void OtherHttpErrors_AreRecoverable(HttpStatusCode statusCode)
        {
            // Discord 側の一時的な障害やレート制限は、再接続で回復しうる
            Assert.Null(FatalDisconnectDetector.GetFatalReason(Http(statusCode), Japanese));
        }

        // ── Gateway の切断コード ───────────────────────────────────────────

        [Theory]
        [InlineData(4004)]
        [InlineData(4013)]
        [InlineData(4014)]
        public void FatalCloseCodes_AreFatal(int closeCode)
        {
            Exception ex = new WebSocketClosedException(closeCode, "closed");

            Assert.Equal(GatewayCloseCodes.GetFatalReason(closeCode, Japanese), FatalDisconnectDetector.GetFatalReason(ex, Japanese));
        }

        [Fact]
        public void DisallowedIntents_AsInnerException_IsFatal()
        {
            Exception wrapped = new Exception("外側", new WebSocketClosedException(GatewayCloseCodes.DisallowedIntents, "Disallowed intent(s)."));

            Assert.Contains("Message Content Intent", FatalDisconnectDetector.GetFatalReason(wrapped, Japanese));
        }

        [Theory]
        [InlineData(1000)]
        [InlineData(1006)]
        [InlineData(4000)]
        [InlineData(4009)]
        public void RecoverableCloseCodes_AreRecoverable(int closeCode)
        {
            Assert.Null(FatalDisconnectDetector.GetFatalReason(new WebSocketClosedException(closeCode, "closed"), Japanese));
        }

        // ── そのほかの切断 ─────────────────────────────────────────────────

        [Fact]
        public void NetworkErrors_AreRecoverable()
        {
            // 実際に記録された一時的な切断（ネットワークの切断）
            Exception ex = new WebSocketException(
                "WebSocket connection was closed",
                new WebSocketException("The remote party closed the WebSocket connection without completing the close handshake.", new IOException("切断")));

            Assert.Null(FatalDisconnectDetector.GetFatalReason(ex, Japanese));
        }

        [Fact]
        public void Null_IsRecoverable()
        {
            Assert.Null(FatalDisconnectDetector.GetFatalReason(null, Japanese));
        }
    }
}
