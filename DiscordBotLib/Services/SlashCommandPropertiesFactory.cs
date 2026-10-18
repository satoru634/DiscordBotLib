using System.Globalization;
using Discord;
using DiscordBotLib.Models;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// 本ライブラリのコマンド定義（<see cref="SlashCommandDefinition"/>）を、Discord.Net の登録用の型に変換する。
    /// Discord とは通信しないため、ユニットテストで確認できる。
    /// </summary>
    internal static class SlashCommandPropertiesFactory
    {
        /// <summary>
        /// コマンド定義を Discord.Net の <see cref="SlashCommandProperties"/> に変換する。
        /// 定義は <see cref="Helpers.SlashCommandValidator"/> で検証済みであること。
        /// </summary>
        /// <param name="definition">コマンド定義</param>
        public static SlashCommandProperties Create(SlashCommandDefinition definition)
        {
            SlashCommandBuilder builder = new SlashCommandBuilder()
                .WithName(definition.Name)
                .WithDescription(definition.Description);

            foreach (SlashCommandOptionDefinition option in definition.Options ?? Array.Empty<SlashCommandOptionDefinition>())
            {
                SlashCommandOptionBuilder optionBuilder = new SlashCommandOptionBuilder()
                    .WithName(option.Name)
                    .WithDescription(option.Description)
                    .WithType(ToDiscordType(option.Type))
                    .WithRequired(option.IsRequired)
                    .WithAutocomplete(option.IsAutocomplete);

                foreach (SlashCommandChoice choice in option.Choices ?? Array.Empty<SlashCommandChoice>())
                {
                    AddChoice(optionBuilder, option.Type, choice);
                }

                builder.AddOption(optionBuilder);
            }

            return builder.Build();
        }

        /// <summary>
        /// 引数の型を Discord.Net の型に変換する。
        /// </summary>
        internal static ApplicationCommandOptionType ToDiscordType(SlashCommandOptionType type)
        {
            return type switch
            {
                SlashCommandOptionType.String => ApplicationCommandOptionType.String,
                SlashCommandOptionType.Integer => ApplicationCommandOptionType.Integer,
                SlashCommandOptionType.Number => ApplicationCommandOptionType.Number,
                SlashCommandOptionType.Boolean => ApplicationCommandOptionType.Boolean,
                _ => throw new ArgumentOutOfRangeException(nameof(type)),
            };
        }

        /// <summary>
        /// 選択肢を、引数の型に合わせた値で追加する。
        /// </summary>
        private static void AddChoice(SlashCommandOptionBuilder builder, SlashCommandOptionType type, SlashCommandChoice choice)
        {
            switch (type)
            {
                case SlashCommandOptionType.Integer:
                    builder.AddChoice(choice.Name, long.Parse(choice.Value, NumberStyles.Integer, CultureInfo.InvariantCulture));
                    break;
                case SlashCommandOptionType.Number:
                    builder.AddChoice(choice.Name, double.Parse(choice.Value, NumberStyles.Float, CultureInfo.InvariantCulture));
                    break;
                default:
                    builder.AddChoice(choice.Name, choice.Value);
                    break;
            }
        }
    }
}
