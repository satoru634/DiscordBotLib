namespace DiscordBotLib.Models
{
    /// <summary>
    /// オートコンプリートの候補（仕様 7.2.2）。
    /// </summary>
    /// <param name="Name">表示名</param>
    /// <param name="Value">選ばれたときに引数に入る値</param>
    public sealed record AutocompleteChoice(string Name, string Value);

    /// <summary>
    /// スラッシュコマンドの引数の入力中に届く、候補の問い合わせと、その応答の手段。
    /// Discord は 3 秒以内の応答を求めるため、時間のかかる処理はしないこと。
    /// </summary>
    public interface IAutocompleteContext
    {
        /// <summary>コマンド名。</summary>
        string CommandName { get; }

        /// <summary>入力中の引数名。</summary>
        string OptionName { get; }

        /// <summary>入力中の値（未入力の場合は空文字列）。</summary>
        string CurrentValue { get; }

        /// <summary>サーバー ID。</summary>
        ulong GuildId { get; }

        /// <summary>チャンネル（スレッドの場合はスレッド）の ID。</summary>
        ulong ChannelId { get; }

        /// <summary>スレッドの場合は親チャンネルの ID。それ以外は null。</summary>
        ulong? ParentChannelId { get; }

        /// <summary>入力している人のユーザー ID。</summary>
        ulong UserId { get; }

        /// <summary>入力している人が持つロールの ID（@everyone は含まない）。</summary>
        IReadOnlyList<ulong> UserRoleIds { get; }

        /// <summary>入力している人がサーバーの管理者かどうか。</summary>
        bool IsUserAdministrator { get; }

        /// <summary>
        /// 候補を返す。Discord の制限に合わせて、先頭の 25 件までにし、表示名・値は 100 文字までに切り詰める。
        /// </summary>
        /// <param name="choices">候補</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="DiscordBotException">応答に失敗した場合</exception>
        Task RespondAsync(IReadOnlyList<AutocompleteChoice> choices, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// オートコンプリートの問い合わせを受信したときのイベント引数。
    /// </summary>
    public class AutocompleteEventArgs : EventArgs
    {
        /// <summary>受信した問い合わせ。</summary>
        public IAutocompleteContext Request { get; }

        /// <summary>
        /// 受信した問い合わせを指定して初期化する。
        /// </summary>
        public AutocompleteEventArgs(IAutocompleteContext request)
        {
            Request = request;
        }
    }
}
