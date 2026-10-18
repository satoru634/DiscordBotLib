using System.Globalization;
using System.Text.RegularExpressions;
using DiscordBotLib.Models;
using DiscordBotLib.Resources;

namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// スラッシュコマンドの定義が Discord の制限を満たしているか検証する（仕様 7.2）。
    /// 登録の前に検証することで、Discord の API エラーより分かりやすいメッセージで誤りを伝える。
    /// </summary>
    public static partial class SlashCommandValidator
    {
        /// <summary>1 つのサーバーに登録できるコマンド（チャット入力のコマンド）の最大数。</summary>
        public const int MaxCommandsPerGuild = 100;

        /// <summary>コマンド名・引数名の最大文字数。</summary>
        public const int MaxNameLength = 32;

        /// <summary>説明の最大文字数。</summary>
        public const int MaxDescriptionLength = 100;

        /// <summary>1 つのコマンドの引数の最大数。</summary>
        public const int MaxOptions = 25;

        /// <summary>1 つの引数の選択肢の最大数。</summary>
        public const int MaxChoices = 25;

        /// <summary>選択肢の表示名・文字列の値の最大文字数。</summary>
        public const int MaxChoiceLength = 100;

        /// <summary>コマンド名・引数名に使える文字（Discord の規則。英字は小文字のみ）。</summary>
        [GeneratedRegex(@"^[-_\p{L}\p{N}]{1,32}$")]
        private static partial Regex NameRegex();

        /// <summary>
        /// 名前がコマンド名・引数名として正しいかどうかを返す。
        /// </summary>
        /// <param name="name">名前</param>
        public static bool IsValidName(string? name)
        {
            return !string.IsNullOrEmpty(name)
                && NameRegex().IsMatch(name)
                && name == name.ToLowerInvariant();
        }

        /// <summary>
        /// 1 つのサーバーに登録するコマンドの一覧を検証する。
        /// </summary>
        /// <param name="commands">コマンドの一覧</param>
        /// <param name="culture">例外メッセージの言語</param>
        /// <exception cref="ArgumentException">制限を満たさない場合（最初に見つかった誤りを伝える）</exception>
        public static void Validate(IReadOnlyList<SlashCommandDefinition> commands, CultureInfo? culture)
        {
            ArgumentNullException.ThrowIfNull(commands);
            if (commands.Count > MaxCommandsPerGuild)
            {
                throw Error(culture, "Error_TooManyCommands", MaxCommandsPerGuild);
            }

            HashSet<string> commandNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (SlashCommandDefinition command in commands)
            {
                ValidateCommand(command, culture);
                if (!commandNames.Add(command.Name))
                {
                    throw Error(culture, "Error_DuplicateCommandName", command.Name);
                }
            }
        }

        /// <summary>
        /// 1 つのコマンドを検証する。
        /// </summary>
        /// <param name="command">コマンド</param>
        /// <param name="culture">例外メッセージの言語</param>
        /// <exception cref="ArgumentException">制限を満たさない場合</exception>
        public static void ValidateCommand(SlashCommandDefinition command, CultureInfo? culture)
        {
            ArgumentNullException.ThrowIfNull(command);
            ValidateNameAndDescription(command.Name, command.Description, culture);

            IReadOnlyList<SlashCommandOptionDefinition> options = command.Options ?? Array.Empty<SlashCommandOptionDefinition>();
            if (options.Count > MaxOptions)
            {
                throw Error(culture, "Error_TooManyOptions", command.Name, MaxOptions);
            }

            HashSet<string> optionNames = new HashSet<string>(StringComparer.Ordinal);
            bool optionalSeen = false;
            foreach (SlashCommandOptionDefinition option in options)
            {
                ValidateNameAndDescription(option.Name, option.Description, culture);
                if (!optionNames.Add(option.Name))
                {
                    throw Error(culture, "Error_DuplicateOptionName", command.Name, option.Name);
                }

                if (option.IsRequired && optionalSeen)
                {
                    throw Error(culture, "Error_RequiredOptionOrder", command.Name, option.Name);
                }

                optionalSeen |= !option.IsRequired;

                if (option.IsAutocomplete && option.Type == SlashCommandOptionType.Boolean)
                {
                    throw Error(culture, "Error_InvalidAutocomplete", command.Name, option.Name);
                }

                if (option.Choices is { Count: > 0 } choices && !AreValidChoices(option, choices))
                {
                    throw Error(culture, "Error_InvalidChoices", command.Name, option.Name, MaxChoices);
                }
            }
        }

        /// <summary>
        /// 名前と説明を検証する。
        /// </summary>
        private static void ValidateNameAndDescription(string name, string description, CultureInfo? culture)
        {
            if (!IsValidName(name))
            {
                throw Error(culture, "Error_InvalidCommandName", name);
            }

            if (string.IsNullOrWhiteSpace(description) || description.Length > MaxDescriptionLength)
            {
                throw Error(culture, "Error_InvalidCommandDescription", name);
            }
        }

        /// <summary>
        /// 選択肢が正しいか（数・表示名の長さ・値の型、オートコンプリートとの併用）を返す。
        /// </summary>
        private static bool AreValidChoices(SlashCommandOptionDefinition option, IReadOnlyList<SlashCommandChoice> choices)
        {
            if (option.IsAutocomplete || option.Type == SlashCommandOptionType.Boolean || choices.Count > MaxChoices)
            {
                return false;
            }

            foreach (SlashCommandChoice choice in choices)
            {
                if (string.IsNullOrWhiteSpace(choice.Name) || choice.Name.Length > MaxChoiceLength || choice.Value == null)
                {
                    return false;
                }

                bool validValue = option.Type switch
                {
                    SlashCommandOptionType.String => choice.Value.Length is > 0 and <= MaxChoiceLength,
                    SlashCommandOptionType.Integer => long.TryParse(choice.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
                    SlashCommandOptionType.Number => double.TryParse(choice.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
                    _ => false,
                };
                if (!validValue)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 指定した言語のメッセージで <see cref="ArgumentException"/> を作る。
        /// </summary>
        private static ArgumentException Error(CultureInfo? culture, string key, params object?[] args)
        {
            return new ArgumentException(LibStrings.Format(key, culture, args));
        }
    }
}
