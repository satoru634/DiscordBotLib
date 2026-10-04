using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class DisplayNameResolverTests
    {
        [Fact]
        public void Resolve_NicknameExists_ReturnsNickname()
        {
            Assert.Equal("ニック", DisplayNameResolver.Resolve("ニック", "グローバル", "user"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Resolve_NoNickname_ReturnsGlobalName(string? nickname)
        {
            Assert.Equal("グローバル", DisplayNameResolver.Resolve(nickname, "グローバル", "user"));
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", "")]
        [InlineData(null, " ")]
        public void Resolve_NoNicknameAndGlobalName_ReturnsUsername(string? nickname, string? globalName)
        {
            Assert.Equal("user", DisplayNameResolver.Resolve(nickname, globalName, "user"));
        }

        [Fact]
        public void Resolve_AllNull_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, DisplayNameResolver.Resolve(null, null, null));
        }
    }
}
