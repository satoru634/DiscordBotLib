using Discord;
using DiscordBotLib.Models;
using DiscordBotLib.Services;

namespace DiscordBotLibTests.Services
{
    /// <summary>
    /// コマンド定義から Discord.Net の登録用の型への変換のテスト（Discord とは通信しない）。
    /// </summary>
    public class SlashCommandPropertiesFactoryTests
    {
        [Fact]
        public void Create_NameAndDescription()
        {
            SlashCommandProperties properties = SlashCommandPropertiesFactory.Create(new SlashCommandDefinition("reset", "会話履歴を消去します"));

            Assert.Equal("reset", properties.Name.Value);
            Assert.Equal("会話履歴を消去します", properties.Description.Value);
        }

        [Fact]
        public void Create_NoOptions_HasNoOptions()
        {
            SlashCommandProperties properties = SlashCommandPropertiesFactory.Create(new SlashCommandDefinition("reset", "説明"));

            Assert.True(!properties.Options.IsSpecified || properties.Options.Value.Count == 0);
        }

        [Fact]
        public void Create_OptionsWithTypesRequiredAndAutocomplete()
        {
            SlashCommandDefinition definition = new SlashCommandDefinition("preset", "プリセットを切り替えます", new[]
            {
                new SlashCommandOptionDefinition("name", "プリセット名", SlashCommandOptionType.String, IsRequired: true, IsAutocomplete: true),
                new SlashCommandOptionDefinition("count", "件数", SlashCommandOptionType.Integer),
                new SlashCommandOptionDefinition("ratio", "割合", SlashCommandOptionType.Number),
                new SlashCommandOptionDefinition("public", "全員に表示", SlashCommandOptionType.Boolean),
            });

            SlashCommandProperties properties = SlashCommandPropertiesFactory.Create(definition);

            List<ApplicationCommandOptionProperties> options = properties.Options.Value;
            Assert.Equal(new[] { "name", "count", "ratio", "public" }, options.Select(o => o.Name));
            Assert.Equal(
                new[] { ApplicationCommandOptionType.String, ApplicationCommandOptionType.Integer, ApplicationCommandOptionType.Number, ApplicationCommandOptionType.Boolean },
                options.Select(o => o.Type));
            Assert.True(options[0].IsRequired);
            Assert.True(options[0].IsAutocomplete);
            Assert.False(options[1].IsRequired ?? false);
            Assert.False(options[1].IsAutocomplete);
            Assert.Equal("プリセット名", options[0].Description);
        }

        [Fact]
        public void Create_ChoicesAreConvertedToOptionType()
        {
            SlashCommandDefinition definition = new SlashCommandDefinition("cmd", "説明", new[]
            {
                new SlashCommandOptionDefinition("unit", "単位", SlashCommandOptionType.String,
                    Choices: new[] { new SlashCommandChoice("摂氏", "metric"), new SlashCommandChoice("華氏", "imperial") }),
                new SlashCommandOptionDefinition("count", "件数", SlashCommandOptionType.Integer,
                    Choices: new[] { new SlashCommandChoice("10 件", "10") }),
                new SlashCommandOptionDefinition("ratio", "割合", SlashCommandOptionType.Number,
                    Choices: new[] { new SlashCommandChoice("半分", "0.5") }),
            });

            List<ApplicationCommandOptionProperties> options = SlashCommandPropertiesFactory.Create(definition).Options.Value;

            Assert.Equal(new object[] { "metric", "imperial" }, options[0].Choices.Select(c => c.Value));
            Assert.Equal(new[] { "摂氏", "華氏" }, options[0].Choices.Select(c => c.Name));
            Assert.Equal(10L, Assert.Single(options[1].Choices).Value);
            Assert.Equal(0.5d, Assert.Single(options[2].Choices).Value);
        }

        [Theory]
        [InlineData(SlashCommandOptionType.String, ApplicationCommandOptionType.String)]
        [InlineData(SlashCommandOptionType.Integer, ApplicationCommandOptionType.Integer)]
        [InlineData(SlashCommandOptionType.Number, ApplicationCommandOptionType.Number)]
        [InlineData(SlashCommandOptionType.Boolean, ApplicationCommandOptionType.Boolean)]
        public void ToDiscordType_Maps(SlashCommandOptionType type, ApplicationCommandOptionType expected)
        {
            Assert.Equal(expected, SlashCommandPropertiesFactory.ToDiscordType(type));
        }
    }
}
