using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class MentionFormatterTests
    {
        private const ulong BotId = 100;

        private static readonly Dictionary<ulong, string> Names = new()
        {
            [200] = "たろう",
            [300] = "Hanako",
        };

        private static string? Resolve(ulong userId) => Names.TryGetValue(userId, out string? name) ? name : null;

        [Fact]
        public void Format_BotMentionAtStart_RemovesMentionAndTrims()
        {
            Assert.Equal("こんにちは", MentionFormatter.Format("<@100> こんにちは", BotId, Resolve));
        }

        [Fact]
        public void Format_LegacyBotMention_RemovesMention()
        {
            Assert.Equal("こんにちは", MentionFormatter.Format("<@!100>こんにちは", BotId, Resolve));
        }

        [Fact]
        public void Format_BotMentionAtEnd_RemovesMentionAndTrims()
        {
            Assert.Equal("教えて", MentionFormatter.Format("教えて <@100>", BotId, Resolve));
        }

        [Fact]
        public void Format_OtherUserMention_ReplacedWithDisplayName()
        {
            Assert.Equal("@たろう と @Hanako について", MentionFormatter.Format("<@100> <@200> と <@!300> について", BotId, Resolve));
        }

        [Fact]
        public void Format_UnresolvableMention_KeepsOriginal()
        {
            Assert.Equal("<@999> は誰？", MentionFormatter.Format("<@100> <@999> は誰？", BotId, Resolve));
        }

        [Fact]
        public void Format_ResolverReturnsBlank_KeepsOriginal()
        {
            Assert.Equal("<@200> さん", MentionFormatter.Format("<@200> さん", BotId, _ => " "));
        }

        [Fact]
        public void Format_RoleAndChannelMentions_NotChanged()
        {
            Assert.Equal("<@&200> と <#300>", MentionFormatter.Format("<@100> <@&200> と <#300>", BotId, Resolve));
        }

        [Theory]
        [InlineData("<@100>")]
        [InlineData("  <@100>  <@!100> ")]
        public void Format_OnlyBotMention_ReturnsEmpty(string content)
        {
            Assert.Equal(string.Empty, MentionFormatter.Format(content, BotId, Resolve));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Format_NullOrEmpty_ReturnsEmpty(string? content)
        {
            Assert.Equal(string.Empty, MentionFormatter.Format(content, BotId, Resolve));
        }

        [Fact]
        public void Format_NoMention_OnlyTrims()
        {
            Assert.Equal("今日の天気は？", MentionFormatter.Format("  今日の天気は？\n", BotId, Resolve));
        }

        [Fact]
        public void Format_MultilineContent_KeepsInnerNewlines()
        {
            Assert.Equal("1行目\n2行目", MentionFormatter.Format("<@100>\n1行目\n2行目", BotId, Resolve));
        }
    }
}
