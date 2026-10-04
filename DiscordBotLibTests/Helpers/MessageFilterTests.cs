using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class MessageFilterTests
    {
        [Fact]
        public void ShouldRespond_GuildMessageWithMention_ReturnsTrue()
        {
            Assert.True(MessageFilter.ShouldRespond(isAuthorBot: false, isDirectMessage: false, mentionsBot: true, "こんにちは"));
        }

        [Fact]
        public void ShouldRespond_DirectMessageWithoutMention_ReturnsTrue()
        {
            Assert.True(MessageFilter.ShouldRespond(isAuthorBot: false, isDirectMessage: true, mentionsBot: false, "こんにちは"));
        }

        [Fact]
        public void ShouldRespond_GuildMessageWithoutMention_ReturnsFalse()
        {
            Assert.False(MessageFilter.ShouldRespond(isAuthorBot: false, isDirectMessage: false, mentionsBot: false, "こんにちは"));
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public void ShouldRespond_AuthorIsBot_ReturnsFalse(bool isDirectMessage, bool mentionsBot)
        {
            Assert.False(MessageFilter.ShouldRespond(isAuthorBot: true, isDirectMessage, mentionsBot, "こんにちは"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\n\t")]
        public void ShouldRespond_EmptyContent_ReturnsFalse(string? content)
        {
            Assert.False(MessageFilter.ShouldRespond(isAuthorBot: false, isDirectMessage: false, mentionsBot: true, content));
            Assert.False(MessageFilter.ShouldRespond(isAuthorBot: false, isDirectMessage: true, mentionsBot: false, content));
        }
    }
}
