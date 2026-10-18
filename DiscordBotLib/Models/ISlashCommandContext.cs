namespace DiscordBotLib.Models
{
    /// <summary>
    /// 受信したスラッシュコマンドと、その応答の手段。
    /// スラッシュコマンドはサーバーに登録するため、DM からは届かない（仕様 7.2.1）。
    /// </summary>
    public interface ISlashCommandContext
    {
        /// <summary>コマンド名。</summary>
        string CommandName { get; }

        /// <summary>
        /// 指定された引数（引数名 → 値）。値の型は、文字列は <see cref="string"/>、整数は <see cref="long"/>、
        /// 数値は <see cref="double"/>、真偽値は <see cref="bool"/>。省略された引数は含まない。
        /// </summary>
        IReadOnlyDictionary<string, object?> Options { get; }

        /// <summary>サーバー ID。</summary>
        ulong GuildId { get; }

        /// <summary>サーバー名。</summary>
        string GuildName { get; }

        /// <summary>実行されたチャンネル（スレッドの場合はスレッド）の ID。会話履歴のキーに使う。</summary>
        ulong ChannelId { get; }

        /// <summary>スレッドで実行された場合は親チャンネルの ID（権限の判定に使う。仕様 7.5）。それ以外は null。</summary>
        ulong? ParentChannelId { get; }

        /// <summary>チャンネル名。</summary>
        string? ChannelName { get; }

        /// <summary>ログ表示用の場所（<c>サーバー名#チャンネル名</c>）。</summary>
        string Location { get; }

        /// <summary>実行した人のユーザー ID。</summary>
        ulong UserId { get; }

        /// <summary>実行した人の表示名（ニックネーム → グローバル表示名 → ユーザー名）。</summary>
        string UserDisplayName { get; }

        /// <summary>実行した人が持つロールの ID（@everyone は含まない）。</summary>
        IReadOnlyList<ulong> UserRoleIds { get; }

        /// <summary>実行した人がサーバーの管理者（Administrator 権限、またはサーバーの所有者）かどうか。</summary>
        bool IsUserAdministrator { get; }

        /// <summary>すでに応答（遅延応答を含む）したかどうか。</summary>
        bool HasResponded { get; }

        /// <summary>
        /// 遅延応答を返す（Discord 上は「考え中…」と表示される）。3 秒以内に結果を返せない処理の前に呼ぶ（仕様 7.2.4）。
        /// </summary>
        /// <param name="ephemeral">実行した人だけに見える応答にするかどうか（このあとの <see cref="RespondAsync"/> の結果もこれに従う）</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="DiscordBotException">応答に失敗した場合</exception>
        Task DeferAsync(bool ephemeral, CancellationToken cancellationToken = default);

        /// <summary>
        /// 結果を返す。遅延応答のあとであれば「考え中…」を結果に差し替え、そうでなければ通常の応答として返す。
        /// 2000 文字を超える場合は分割し、2 通目以降は追加のメッセージとして送る。メンションによる通知は行わない。
        /// </summary>
        /// <param name="text">結果の本文（空白のみは不可）</param>
        /// <param name="ephemeral">実行した人だけに見えるかどうか（遅延応答のあとは、遅延応答の指定に従う）</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="ArgumentException">本文が空、または空白のみの場合</exception>
        /// <exception cref="DiscordBotException">応答に失敗した場合</exception>
        Task RespondAsync(string text, bool ephemeral, CancellationToken cancellationToken = default);

        /// <summary>
        /// 応答のあとに、追加のメッセージを送る（例: 設定を変更した旨を、チャンネルの全員に知らせる。仕様 7.2.2）。
        /// </summary>
        /// <param name="text">本文（空白のみは不可。2000 文字を超える場合は分割する）</param>
        /// <param name="ephemeral">実行した人だけに見えるかどうか</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="ArgumentException">本文が空、または空白のみの場合</exception>
        /// <exception cref="DiscordBotException">送信に失敗した場合</exception>
        Task FollowupAsync(string text, bool ephemeral, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// スラッシュコマンドを受信したときのイベント引数。
    /// </summary>
    public class SlashCommandEventArgs : EventArgs
    {
        /// <summary>受信したコマンド。</summary>
        public ISlashCommandContext Command { get; }

        /// <summary>
        /// 受信したコマンドを指定して初期化する。
        /// </summary>
        public SlashCommandEventArgs(ISlashCommandContext command)
        {
            Command = command;
        }
    }
}
