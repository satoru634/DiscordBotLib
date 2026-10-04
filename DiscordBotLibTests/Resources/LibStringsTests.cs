using System.Globalization;
using DiscordBotLib.Resources;

namespace DiscordBotLibTests.Resources
{
    public class LibStringsTests
    {
        private static readonly CultureInfo Japanese = CultureInfo.GetCultureInfo("ja");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

        [Fact]
        public void DefaultCulture_IsJapanese()
        {
            Assert.Equal("ja", LibStrings.DefaultCulture.Name);
        }

        [Fact]
        public void Get_Japanese_ReturnsJapaneseText()
        {
            Assert.Equal("ボットトークンが指定されていません。", LibStrings.Get("Error_TokenEmpty", Japanese));
        }

        [Fact]
        public void Get_English_ReturnsEnglishText()
        {
            Assert.Equal("The bot token is not specified.", LibStrings.Get("Error_TokenEmpty", English));
        }

        [Fact]
        public void Get_EnglishRegionalCulture_ReturnsEnglishText()
        {
            Assert.Equal("The bot token is not specified.", LibStrings.Get("Error_TokenEmpty", CultureInfo.GetCultureInfo("en-US")));
        }

        [Fact]
        public void Get_NullCulture_ReturnsJapaneseText()
        {
            Assert.Equal("ボットトークンが指定されていません。", LibStrings.Get("Error_TokenEmpty", null));
        }

        [Theory]
        [InlineData("fr")]
        [InlineData("zh-CN")]
        public void Get_UnsupportedCulture_FallsBackToJapanese(string cultureName)
        {
            Assert.Equal("ボットトークンが指定されていません。", LibStrings.Get("Error_TokenEmpty", CultureInfo.GetCultureInfo(cultureName)));
        }

        [Fact]
        public void Get_UnknownKey_ReturnsKey()
        {
            Assert.Equal("No_Such_Key", LibStrings.Get("No_Such_Key", Japanese));
        }

        [Fact]
        public void AllKeys_ExistInBothLanguages_WithDifferentText()
        {
            IReadOnlyCollection<string> defaultKeys = LibStrings.GetKeys(CultureInfo.InvariantCulture, tryParents: false);
            IReadOnlyCollection<string> englishKeys = LibStrings.GetKeys(English, tryParents: false);

            Assert.NotEmpty(defaultKeys);
            Assert.Equal(defaultKeys.OrderBy(k => k), englishKeys.OrderBy(k => k));
            Assert.All(defaultKeys, key => Assert.NotEqual(LibStrings.Get(key, Japanese), LibStrings.Get(key, English)));
        }
    }
}
