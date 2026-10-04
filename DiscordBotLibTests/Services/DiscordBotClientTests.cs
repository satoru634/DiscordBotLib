using DiscordBotLib;
using DiscordBotLib.Models;
using DiscordBotLib.Services;

namespace DiscordBotLibTests.Services
{
    /// <summary>
    /// <see cref="DiscordBotClient"/> のうち、Discord に接続せずに確認できる挙動のテスト。
    /// 実際の接続・送受信は、実環境での動作確認（フェーズ 5）で確認する。
    /// </summary>
    public class DiscordBotClientTests
    {
        [Fact]
        public void InitialState_IsStopped()
        {
            DiscordBotClient client = new DiscordBotClient();

            Assert.Equal(BotConnectionState.Stopped, client.State);
            Assert.Null(client.BotUserName);
            Assert.Null(client.LastError);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task StartAsync_EmptyToken_ThrowsArgumentException(string token)
        {
            DiscordBotClient client = new DiscordBotClient();

            await Assert.ThrowsAsync<ArgumentException>(() => client.StartAsync(token, TestContext.Current.CancellationToken));
            Assert.Equal(BotConnectionState.Stopped, client.State);
        }

        [Fact]
        public async Task StartAsync_MalformedToken_ThrowsAndEntersErrorState()
        {
            DiscordBotClient client = new DiscordBotClient();
            List<BotConnectionStateChangedEventArgs> changes = new List<BotConnectionStateChangedEventArgs>();
            client.StateChanged += (_, e) => changes.Add(e);

            // 形式が不正なトークンは、Discord.Net がネットワークに接続する前に検証して弾く
            DiscordBotException ex = await Assert.ThrowsAsync<DiscordBotException>(
                () => client.StartAsync("invalid token", TestContext.Current.CancellationToken));

            Assert.IsAssignableFrom<ArgumentException>(ex.InnerException);
            Assert.Equal(BotConnectionState.Error, client.State);
            Assert.Same(ex, client.LastError);
            Assert.Equal(
                new[] { BotConnectionState.Connecting, BotConnectionState.Error },
                changes.Select(c => c.NewState));
            Assert.Same(ex, changes[^1].Error);
        }

        [Fact]
        public async Task StopAsync_WhenStopped_DoesNothing()
        {
            DiscordBotClient client = new DiscordBotClient();
            int changeCount = 0;
            client.StateChanged += (_, _) => changeCount++;

            await client.StopAsync();

            Assert.Equal(BotConnectionState.Stopped, client.State);
            Assert.Equal(0, changeCount);
        }

        [Fact]
        public async Task StopAsync_WhenError_KeepsErrorState()
        {
            DiscordBotClient client = new DiscordBotClient();
            await Assert.ThrowsAsync<DiscordBotException>(
                () => client.StartAsync("invalid token", TestContext.Current.CancellationToken));

            await client.StopAsync();

            Assert.Equal(BotConnectionState.Error, client.State);
        }

        [Fact]
        public async Task StartAsync_CanceledBeforeStart_ThrowsOperationCanceled()
        {
            DiscordBotClient client = new DiscordBotClient();
            using CancellationTokenSource cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.StartAsync("token", cts.Token));
            Assert.Equal(BotConnectionState.Stopped, client.State);
        }

        [Fact]
        public async Task DisposeAsync_WhenStopped_Completes()
        {
            DiscordBotClient client = new DiscordBotClient();

            await client.DisposeAsync();

            Assert.Equal(BotConnectionState.Stopped, client.State);
        }
    }
}
