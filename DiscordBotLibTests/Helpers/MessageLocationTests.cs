using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class MessageLocationTests
    {
        [Fact]
        public void Format_DirectMessage_ReturnsDM()
        {
            Assert.Equal("DM", MessageLocation.Format(true, "サーバー", "general"));
        }

        [Fact]
        public void Format_GuildChannel_ReturnsGuildHashChannel()
        {
            Assert.Equal("テストサーバー#general", MessageLocation.Format(false, "テストサーバー", "general"));
        }
    }
}
