namespace DiscordBotLib.Models
{
    /// <summary>
    /// ボットが応答すべきと判定された受信メッセージ。
    /// 本文は加工済み（ボットへのメンションを除去し、他ユーザーへのメンションを表示名に置換済み）。
    /// </summary>
    public interface IIncomingMessage
    {
        /// <summary>メッセージ ID。</summary>
        ulong MessageId { get; }

        /// <summary>チャンネル ID（DM の場合は DM チャンネルの ID）。会話履歴のキーに使う。</summary>
        ulong ChannelId { get; }

        /// <summary>DM で受信したかどうか。</summary>
        bool IsDirectMessage { get; }

        /// <summary>サーバー ID（DM の場合は null）。</summary>
        ulong? GuildId { get; }

        /// <summary>スレッドで受信した場合は親チャンネルの ID（権限の判定に使う。仕様 7.5）。それ以外は null。</summary>
        ulong? ParentChannelId { get; }

        /// <summary>サーバー名（DM の場合は null）。</summary>
        string? GuildName { get; }

        /// <summary>チャンネル名（DM の場合は null）。</summary>
        string? ChannelName { get; }

        /// <summary>ログ表示用の場所（<c>サーバー名#チャンネル名</c>、または <c>DM</c>）。</summary>
        string Location { get; }

        /// <summary>発言者のユーザー ID。</summary>
        ulong AuthorId { get; }

        /// <summary>発言者の表示名（ニックネーム → グローバル表示名 → ユーザー名 の順で解決済み）。</summary>
        string AuthorDisplayName { get; }

        /// <summary>発言者が持つロールの ID（@everyone は含まない。DM の場合は空）。</summary>
        IReadOnlyList<ulong> AuthorRoleIds { get; }

        /// <summary>発言者がサーバーの管理者（Administrator 権限、またはサーバーの所有者）かどうか（DM の場合は false）。</summary>
        bool IsAuthorAdministrator { get; }

        /// <summary>加工済みの本文（空にはならない）。</summary>
        string Content { get; }

        /// <summary>
        /// 受信したチャンネルで「入力中…」の表示を開始する。戻り値を破棄するまで表示を続ける。
        /// </summary>
        IDisposable EnterTypingState();

        /// <summary>
        /// 応答を送信する。サーバーのチャンネルでは元の発言への返信として、DM では通常のメッセージとして送る。
        /// 2000 文字を超える場合は分割して送り、返信の形にするのは最初の 1 通だけとする。
        /// 応答中のメンションによる通知は、返信先のユーザーへの通知を除いて抑止する。
        /// </summary>
        /// <param name="text">応答本文（空白のみは不可）</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="ArgumentException">本文が空、または空白のみの場合</exception>
        /// <exception cref="DiscordBotException">送信に失敗した場合</exception>
        Task SendResponseAsync(string text, CancellationToken cancellationToken = default);
    }
}
