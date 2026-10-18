using DiscordBotLib.Helpers;
using DiscordBotLib.Models;

namespace DiscordBotLibTests.Helpers
{
    public class AutocompleteChoiceLimiterTests
    {
        [Fact]
        public void Limit_KeepsFirst25()
        {
            AutocompleteChoice[] choices = Enumerable.Range(0, 30).Select(i => new AutocompleteChoice($"名前{i}", $"v{i}")).ToArray();

            IReadOnlyList<AutocompleteChoice> result = AutocompleteChoiceLimiter.Limit(choices);

            Assert.Equal(25, result.Count);
            Assert.Equal("v0", result[0].Value);
            Assert.Equal("v24", result[^1].Value);
        }

        [Fact]
        public void Limit_TruncatesLongName()
        {
            IReadOnlyList<AutocompleteChoice> result = AutocompleteChoiceLimiter.Limit(new[] { new AutocompleteChoice(new string('あ', 150), "v") });

            Assert.Equal(100, Assert.Single(result).Name.Length);
        }

        [Fact]
        public void Limit_DoesNotBreakSurrogatePair()
        {
            string name = new string('a', 99) + "😀";

            IReadOnlyList<AutocompleteChoice> result = AutocompleteChoiceLimiter.Limit(new[] { new AutocompleteChoice(name + "後続", "v") });

            Assert.Equal(new string('a', 99), Assert.Single(result).Name);
        }

        [Fact]
        public void Limit_RemovesInvalidChoices()
        {
            AutocompleteChoice[] choices =
            {
                new AutocompleteChoice("正常", "ok"),
                new AutocompleteChoice(" ", "blank-name"),
                new AutocompleteChoice("空の値", ""),
                new AutocompleteChoice("長すぎる値", new string('v', 101)),
            };

            IReadOnlyList<AutocompleteChoice> result = AutocompleteChoiceLimiter.Limit(choices);

            Assert.Equal(new[] { "ok" }, result.Select(c => c.Value));
        }

        [Fact]
        public void Limit_Empty_ReturnsEmpty()
        {
            Assert.Empty(AutocompleteChoiceLimiter.Limit(Array.Empty<AutocompleteChoice>()));
        }

        [Fact]
        public void Limit_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => AutocompleteChoiceLimiter.Limit(null!));
        }
    }
}
