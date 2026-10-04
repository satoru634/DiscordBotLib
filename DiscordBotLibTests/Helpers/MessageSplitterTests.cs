using System.Globalization;
using DiscordBotLib.Helpers;

namespace DiscordBotLibTests.Helpers
{
    public class MessageSplitterTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   \n ")]
        public void Split_EmptyOrBlank_ReturnsEmptyList(string? text)
        {
            Assert.Empty(MessageSplitter.Split(text));
        }

        [Fact]
        public void Split_ShortText_ReturnsSingleChunk()
        {
            IReadOnlyList<string> result = MessageSplitter.Split("こんにちは");

            Assert.Equal(new[] { "こんにちは" }, result);
        }

        [Fact]
        public void Split_ExactlyMaxLength_ReturnsSingleChunk()
        {
            string text = new string('あ', MessageSplitter.DiscordMaxMessageLength);

            IReadOnlyList<string> result = MessageSplitter.Split(text);

            Assert.Single(result);
            Assert.Equal(text, result[0]);
        }

        [Fact]
        public void Split_LongTextWithoutNewline_SplitsAtMaxLength()
        {
            string text = new string('a', 2500);

            IReadOnlyList<string> result = MessageSplitter.Split(text);

            Assert.Equal(2, result.Count);
            Assert.Equal(2000, result[0].Length);
            Assert.Equal(500, result[1].Length);
        }

        [Fact]
        public void Split_PrefersLastNewlineWithinLimit()
        {
            string text = "aaaaa\nbbbb\ncccc";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 12);

            Assert.Equal(new[] { "aaaaa\nbbbb", "cccc" }, result);
        }

        [Fact]
        public void Split_NewlineExactlyAtLimit_UsedAsSeparator()
        {
            string text = "aaaa\nbbbb";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 4);

            Assert.Equal(new[] { "aaaa", "bbbb" }, result);
        }

        [Fact]
        public void Split_CrLfNewline_RemovesCarriageReturn()
        {
            string text = "aaaa\r\nbbbb";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 6);

            Assert.Equal(new[] { "aaaa", "bbbb" }, result);
        }

        [Fact]
        public void Split_NoNewlineWithinLimit_HardCuts()
        {
            string text = "aaaaaaaa\nbb";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 5);

            Assert.Equal(new[] { "aaaaa", "aaa", "bb" }, result);
        }

        [Fact]
        public void Split_DoesNotBreakSurrogatePair()
        {
            // "😀" はサロゲートペア（2 文字）。上限 5 で区切るとペアの途中になるため、手前で区切る
            string text = "aaaa😀bb";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 5);

            Assert.Equal(new[] { "aaaa", "😀bb" }, result);
        }

        [Fact]
        public void Split_BlankChunksAreSkipped()
        {
            string text = "aaaa\n\n\n\nbbbb";

            IReadOnlyList<string> result = MessageSplitter.Split(text, maxLength: 4);

            Assert.Equal(new[] { "aaaa", "bbbb" }, result);
        }

        [Fact]
        public void Split_AllChunksWithinLimit()
        {
            string line = new string('x', 300);
            string text = string.Join("\n", Enumerable.Repeat(line, 20));

            IReadOnlyList<string> result = MessageSplitter.Split(text);

            Assert.All(result, chunk => Assert.True(chunk.Length <= MessageSplitter.DiscordMaxMessageLength));
            Assert.Equal(text.Replace("\n", string.Empty), string.Concat(result).Replace("\n", string.Empty));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Split_InvalidMaxLength_Throws(int maxLength)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MessageSplitter.Split("abc", maxLength));
        }

        [Fact]
        public void Split_InvalidMaxLength_DefaultCulture_JapaneseMessage()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(() => MessageSplitter.Split("abc", 1));

            Assert.StartsWith("maxLength は 2 以上を指定してください。", ex.Message);
        }

        [Fact]
        public void Split_InvalidMaxLength_English_EnglishMessage()
        {
            ArgumentOutOfRangeException ex = Assert.Throws<ArgumentOutOfRangeException>(
                () => MessageSplitter.Split("abc", 1, CultureInfo.GetCultureInfo("en")));

            Assert.StartsWith("maxLength must be 2 or greater.", ex.Message);
        }
    }
}
