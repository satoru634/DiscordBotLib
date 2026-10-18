using System.Globalization;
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

        // ── 例外メッセージの言語 ─────────────────────────────────────────────

        [Fact]
        public void Culture_Default_IsJapanese()
        {
            DiscordBotClient client = new DiscordBotClient();

            Assert.Equal("ja", client.Culture.Name);
            Assert.Same(DiscordBotClient.DefaultCulture, client.Culture);
        }

        [Fact]
        public void Constructor_WithCulture_SetsCulture()
        {
            DiscordBotClient client = new DiscordBotClient(CultureInfo.GetCultureInfo("en"));

            Assert.Equal("en", client.Culture.Name);
        }

        [Fact]
        public void Constructor_NullCulture_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DiscordBotClient(null!));
        }

        [Fact]
        public void Culture_SetNull_Throws()
        {
            DiscordBotClient client = new DiscordBotClient();

            Assert.Throws<ArgumentNullException>(() => client.Culture = null!);
        }

        [Fact]
        public async Task StartAsync_EmptyToken_Japanese_JapaneseMessage()
        {
            DiscordBotClient client = new DiscordBotClient();

            ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(
                () => client.StartAsync("", TestContext.Current.CancellationToken));

            Assert.StartsWith("ボットトークンが指定されていません。", ex.Message);
        }

        [Fact]
        public async Task StartAsync_EmptyToken_English_EnglishMessage()
        {
            DiscordBotClient client = new DiscordBotClient(CultureInfo.GetCultureInfo("en"));

            ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(
                () => client.StartAsync("", TestContext.Current.CancellationToken));

            Assert.StartsWith("The bot token is not specified.", ex.Message);
        }

        [Fact]
        public async Task StartAsync_MalformedToken_CultureChangedAfterConstruction_UsesNewCulture()
        {
            DiscordBotClient client = new DiscordBotClient();
            client.Culture = CultureInfo.GetCultureInfo("en");

            DiscordBotException ex = await Assert.ThrowsAsync<DiscordBotException>(
                () => client.StartAsync("invalid token", TestContext.Current.CancellationToken));

            Assert.Equal("The bot token format is invalid.", ex.Message);
        }

        [Fact]
        public async Task StartAsync_MalformedToken_Japanese_JapaneseMessage()
        {
            DiscordBotClient client = new DiscordBotClient(CultureInfo.GetCultureInfo("ja"));

            DiscordBotException ex = await Assert.ThrowsAsync<DiscordBotException>(
                () => client.StartAsync("invalid token", TestContext.Current.CancellationToken));

            Assert.Equal("ボットトークンの形式が正しくありません。", ex.Message);
        }

        // ── スラッシュコマンド・サーバー情報（接続しない範囲） ─────────────────

        [Fact]
        public void GetGuilds_WhenStopped_ReturnsEmpty()
        {
            DiscordBotClient client = new DiscordBotClient();

            Assert.Empty(client.GetGuilds());
        }

        [Fact]
        public async Task RegisterGuildCommandsAsync_WhenStopped_ThrowsInvalidOperation()
        {
            DiscordBotClient client = new DiscordBotClient();

            InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(() => client.RegisterGuildCommandsAsync(
                123, new[] { new SlashCommandDefinition("reset", "会話履歴を消去します") }, TestContext.Current.CancellationToken));

            Assert.Equal("ボットが稼働していません。", ex.Message);
        }

        [Fact]
        public async Task RegisterGuildCommandsAsync_InvalidDefinition_ThrowsArgumentBeforeConnecting()
        {
            // 定義の誤りは、稼働状態に関係なく先に検出する
            DiscordBotClient client = new DiscordBotClient(CultureInfo.GetCultureInfo("en"));

            ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() => client.RegisterGuildCommandsAsync(
                123, new[] { new SlashCommandDefinition("Reset", "description") }, TestContext.Current.CancellationToken));

            Assert.StartsWith("The command or option name \"Reset\" is invalid.", ex.Message);
        }

        [Fact]
        public async Task RegisterGuildCommandsAsync_Null_Throws()
        {
            DiscordBotClient client = new DiscordBotClient();

            await Assert.ThrowsAsync<ArgumentNullException>(() => client.RegisterGuildCommandsAsync(123, null!, TestContext.Current.CancellationToken));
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
