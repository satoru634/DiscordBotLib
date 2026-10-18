namespace DiscordBotLib.Models
{
    /// <summary>
    /// スラッシュコマンドの引数の型。
    /// </summary>
    public enum SlashCommandOptionType
    {
        /// <summary>文字列。</summary>
        String,

        /// <summary>整数。</summary>
        Integer,

        /// <summary>数値（小数を含む）。</summary>
        Number,

        /// <summary>真偽値。</summary>
        Boolean,
    }

    /// <summary>
    /// スラッシュコマンドの引数の選択肢。
    /// </summary>
    /// <param name="Name">表示名（1〜100 文字）</param>
    /// <param name="Value">値（引数の型に合わせて、文字列・整数・数値のいずれかを文字列で表したもの）</param>
    public sealed record SlashCommandChoice(string Name, string Value);

    /// <summary>
    /// スラッシュコマンドの引数の定義。
    /// </summary>
    /// <param name="Name">引数名（英小文字・数字・<c>-</c>・<c>_</c> などで 1〜32 文字）</param>
    /// <param name="Description">説明（1〜100 文字）</param>
    /// <param name="Type">引数の型</param>
    /// <param name="IsRequired">必須かどうか（必須の引数は、任意の引数より前に並べる）</param>
    /// <param name="Choices">選択肢（最大 25 個。オートコンプリートとは同時に指定できない）</param>
    /// <param name="IsAutocomplete">入力中に候補を表示するかどうか（文字列・整数・数値の引数のみ）</param>
    public sealed record SlashCommandOptionDefinition(
        string Name,
        string Description,
        SlashCommandOptionType Type,
        bool IsRequired = false,
        IReadOnlyList<SlashCommandChoice>? Choices = null,
        bool IsAutocomplete = false);

    /// <summary>
    /// スラッシュコマンドの定義（仕様 7.2）。
    /// </summary>
    /// <param name="Name">コマンド名（英小文字・数字・<c>-</c>・<c>_</c> などで 1〜32 文字）</param>
    /// <param name="Description">説明（1〜100 文字）</param>
    /// <param name="Options">引数の一覧（最大 25 個）</param>
    public sealed record SlashCommandDefinition(
        string Name,
        string Description,
        IReadOnlyList<SlashCommandOptionDefinition>? Options = null);
}
