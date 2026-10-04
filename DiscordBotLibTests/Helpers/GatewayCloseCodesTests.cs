using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class GatewayCloseCodesTests
    {
        [Theory]
        [InlineData(4004)]
        [InlineData(4010)]
        [InlineData(4011)]
        [InlineData(4012)]
        [InlineData(4013)]
        [InlineData(4014)]
        public void GetFatalReason_FatalCodes_ReturnsReason(int closeCode)
        {
            Assert.False(string.IsNullOrWhiteSpace(GatewayCloseCodes.GetFatalReason(closeCode)));
        }

        [Fact]
        public void GetFatalReason_DisallowedIntents_MentionsMessageContentIntent()
        {
            Assert.Contains("Message Content Intent", GatewayCloseCodes.GetFatalReason(GatewayCloseCodes.DisallowedIntents));
        }

        [Theory]
        [InlineData(1000)]
        [InlineData(1006)]
        [InlineData(4000)]
        [InlineData(4007)]
        [InlineData(4009)]
        public void GetFatalReason_RecoverableCodes_ReturnsNull(int closeCode)
        {
            Assert.Null(GatewayCloseCodes.GetFatalReason(closeCode));
        }
    }
}
