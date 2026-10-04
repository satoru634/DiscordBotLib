using DiscordBotLib.Models;

namespace DiscordBotLibTests.Models
{
    public class BotConnectionStateChangedEventArgsTests
    {
        [Fact]
        public void Constructor_SetsProperties()
        {
            InvalidOperationException error = new InvalidOperationException();

            BotConnectionStateChangedEventArgs args = new BotConnectionStateChangedEventArgs(
                BotConnectionState.Connecting, BotConnectionState.Error, error);

            Assert.Equal(BotConnectionState.Connecting, args.OldState);
            Assert.Equal(BotConnectionState.Error, args.NewState);
            Assert.Same(error, args.Error);
        }

        [Fact]
        public void Constructor_WithoutError_ErrorIsNull()
        {
            BotConnectionStateChangedEventArgs args = new BotConnectionStateChangedEventArgs(
                BotConnectionState.Stopped, BotConnectionState.Connecting);

            Assert.Null(args.Error);
        }
    }
}
