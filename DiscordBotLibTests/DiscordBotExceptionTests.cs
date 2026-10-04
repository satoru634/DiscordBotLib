using DiscordBotLib;

namespace DiscordBotLibTests
{
    public class DiscordBotExceptionTests
    {
        [Fact]
        public void Constructor_Message_SetsMessage()
        {
            DiscordBotException ex = new DiscordBotException("エラー");

            Assert.Equal("エラー", ex.Message);
            Assert.Null(ex.InnerException);
        }

        [Fact]
        public void Constructor_MessageAndInner_SetsBoth()
        {
            InvalidOperationException inner = new InvalidOperationException("inner");

            DiscordBotException ex = new DiscordBotException("エラー", inner);

            Assert.Equal("エラー", ex.Message);
            Assert.Same(inner, ex.InnerException);
        }
    }
}
