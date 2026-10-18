using System.Globalization;
using DiscordBotLib.Helpers;
using DiscordBotLib.Models;

namespace DiscordBotLibTests.Helpers
{
    public class SlashCommandValidatorTests
    {
        private static readonly CultureInfo Japanese = CultureInfo.GetCultureInfo("ja");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

        private static SlashCommandDefinition Command(string name = "reset", params SlashCommandOptionDefinition[] options)
            => new SlashCommandDefinition(name, "会話履歴を消去します", options);

        private static SlashCommandOptionDefinition Option(
            string name = "name", SlashCommandOptionType type = SlashCommandOptionType.String, bool required = false,
            IReadOnlyList<SlashCommandChoice>? choices = null, bool autocomplete = false)
            => new SlashCommandOptionDefinition(name, "説明", type, required, choices, autocomplete);

        private static void AssertInvalid(SlashCommandDefinition command, string expectedMessageStart)
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() => SlashCommandValidator.ValidateCommand(command, Japanese));
            Assert.StartsWith(expectedMessageStart, ex.Message);
        }

        // ── 名前 ───────────────────────────────────────────────────────────

        [Theory]
        [InlineData("reset")]
        [InlineData("get_weather")]
        [InlineData("my-command")]
        [InlineData("tool2")]
        [InlineData("天気")]
        [InlineData("abcdefghijklmnopqrstuvwxyz012345")]
        public void IsValidName_ValidNames(string name)
        {
            Assert.True(SlashCommandValidator.IsValidName(name));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Reset")]
        [InlineData("my command")]
        [InlineData("cmd!")]
        [InlineData("abcdefghijklmnopqrstuvwxyz0123456")]
        public void IsValidName_InvalidNames(string? name)
        {
            Assert.False(SlashCommandValidator.IsValidName(name));
        }

        // ── コマンド ───────────────────────────────────────────────────────

        [Fact]
        public void ValidateCommand_Valid_DoesNotThrow()
        {
            SlashCommandDefinition command = Command("preset",
                Option("name", required: true, autocomplete: true),
                Option("count", SlashCommandOptionType.Integer, choices: new[] { new SlashCommandChoice("1 件", "1"), new SlashCommandChoice("10 件", "10") }),
                Option("ratio", SlashCommandOptionType.Number, choices: new[] { new SlashCommandChoice("半分", "0.5") }),
                Option("public", SlashCommandOptionType.Boolean));

            SlashCommandValidator.ValidateCommand(command, Japanese);
        }

        [Fact]
        public void ValidateCommand_InvalidName_Throws()
        {
            AssertInvalid(Command("Reset"), "コマンド名・引数名「Reset」が正しくありません。");
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void ValidateCommand_EmptyDescription_Throws(string description)
        {
            AssertInvalid(new SlashCommandDefinition("reset", description), "「reset」の説明は 1〜100 文字にしてください。");
        }

        [Fact]
        public void ValidateCommand_DescriptionTooLong_Throws()
        {
            AssertInvalid(new SlashCommandDefinition("reset", new string('あ', 101)), "「reset」の説明は");
        }

        [Fact]
        public void ValidateCommand_DescriptionOf100Chars_IsValid()
        {
            SlashCommandValidator.ValidateCommand(new SlashCommandDefinition("reset", new string('あ', 100)), Japanese);
        }

        // ── 引数 ───────────────────────────────────────────────────────────

        [Fact]
        public void ValidateCommand_TooManyOptions_Throws()
        {
            SlashCommandOptionDefinition[] options = Enumerable.Range(0, 26).Select(i => Option($"opt{i}")).ToArray();

            AssertInvalid(Command("many", options), "コマンド「many」の引数は 25 個までです。");
        }

        [Fact]
        public void ValidateCommand_25Options_IsValid()
        {
            SlashCommandOptionDefinition[] options = Enumerable.Range(0, 25).Select(i => Option($"opt{i}")).ToArray();

            SlashCommandValidator.ValidateCommand(Command("many", options), Japanese);
        }

        [Fact]
        public void ValidateCommand_InvalidOptionName_Throws()
        {
            AssertInvalid(Command("cmd", Option("City Name")), "コマンド名・引数名「City Name」が正しくありません。");
        }

        [Fact]
        public void ValidateCommand_DuplicateOptionName_Throws()
        {
            AssertInvalid(Command("cmd", Option("city"), Option("city")), "コマンド「cmd」の引数名「city」が重複しています。");
        }

        [Fact]
        public void ValidateCommand_RequiredAfterOptional_Throws()
        {
            AssertInvalid(Command("cmd", Option("a"), Option("b", required: true)), "コマンド「cmd」の必須の引数「b」は、任意の引数より前に並べてください。");
        }

        [Fact]
        public void ValidateCommand_AutocompleteOnBoolean_Throws()
        {
            AssertInvalid(Command("cmd", Option("flag", SlashCommandOptionType.Boolean, autocomplete: true)), "コマンド「cmd」の引数「flag」は、型が真偽値のため");
        }

        // ── 選択肢 ─────────────────────────────────────────────────────────

        public static TheoryData<SlashCommandOptionDefinition> InvalidChoiceOptions => new()
        {
            // 26 個以上
            Option("o", choices: Enumerable.Range(0, 26).Select(i => new SlashCommandChoice($"c{i}", $"v{i}")).ToArray()),
            // オートコンプリートとの併用
            Option("o", choices: new[] { new SlashCommandChoice("a", "a") }, autocomplete: true),
            // 真偽値に選択肢
            Option("o", SlashCommandOptionType.Boolean, choices: new[] { new SlashCommandChoice("はい", "true") }),
            // 整数の値が数字でない
            Option("o", SlashCommandOptionType.Integer, choices: new[] { new SlashCommandChoice("一", "one") }),
            // 整数の値が小数
            Option("o", SlashCommandOptionType.Integer, choices: new[] { new SlashCommandChoice("半分", "0.5") }),
            // 数値の値が数字でない
            Option("o", SlashCommandOptionType.Number, choices: new[] { new SlashCommandChoice("半分", "half") }),
            // 表示名が空
            Option("o", choices: new[] { new SlashCommandChoice(" ", "a") }),
            // 表示名が長すぎる
            Option("o", choices: new[] { new SlashCommandChoice(new string('a', 101), "a") }),
            // 文字列の値が長すぎる
            Option("o", choices: new[] { new SlashCommandChoice("a", new string('a', 101)) }),
            // 文字列の値が空
            Option("o", choices: new[] { new SlashCommandChoice("a", "") }),
        };

        [Theory]
        [MemberData(nameof(InvalidChoiceOptions))]
        public void ValidateCommand_InvalidChoices_Throws(SlashCommandOptionDefinition option)
        {
            AssertInvalid(Command("cmd", option), "コマンド「cmd」の引数「o」の選択肢が正しくありません");
        }

        // ── コマンドの一覧 ─────────────────────────────────────────────────

        [Fact]
        public void Validate_EmptyList_IsValid()
        {
            SlashCommandValidator.Validate(Array.Empty<SlashCommandDefinition>(), Japanese);
        }

        [Fact]
        public void Validate_DuplicateCommandName_Throws()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => SlashCommandValidator.Validate(new[] { Command("reset"), Command("reset") }, Japanese));

            Assert.Equal("コマンド名「reset」が重複しています。", ex.Message);
        }

        [Fact]
        public void Validate_TooManyCommands_Throws()
        {
            SlashCommandDefinition[] commands = Enumerable.Range(0, 101).Select(i => Command($"cmd{i}")).ToArray();

            ArgumentException ex = Assert.Throws<ArgumentException>(() => SlashCommandValidator.Validate(commands, Japanese));

            Assert.Equal("1 つのサーバーに登録できるコマンドは 100 個までです。", ex.Message);
        }

        [Fact]
        public void Validate_English_EnglishMessage()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => SlashCommandValidator.Validate(new[] { Command("Bad") }, English));

            Assert.StartsWith("The command or option name \"Bad\" is invalid.", ex.Message);
        }

        [Fact]
        public void Validate_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SlashCommandValidator.Validate(null!, Japanese));
        }
    }
}
