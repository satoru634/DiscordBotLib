namespace DiscordBotLib.Models
{
    /// <summary>
    /// ボットが参加しているサーバー（ギルド）の情報。スラッシュコマンドの登録先や、権限の設定画面での選択に使う。
    /// </summary>
    /// <param name="Id">サーバー ID</param>
    /// <param name="Name">サーバー名</param>
    /// <param name="Channels">チャンネルの一覧（並び順は Discord 上の表示順。スレッドは含まない）</param>
    /// <param name="Roles">ロールの一覧（上位のロールから順。@everyone は含まない）</param>
    public sealed record GuildInfo(ulong Id, string Name, IReadOnlyList<GuildChannelInfo> Channels, IReadOnlyList<GuildRoleInfo> Roles);

    /// <summary>
    /// チャンネルの種類。
    /// </summary>
    public enum GuildChannelKind
    {
        /// <summary>テキストチャンネル。</summary>
        Text,

        /// <summary>アナウンスチャンネル。</summary>
        Announcement,

        /// <summary>ボイスチャンネル（テキストチャットを持つ）。</summary>
        Voice,

        /// <summary>フォーラムチャンネル（投稿はスレッドになる）。</summary>
        Forum,
    }

    /// <summary>
    /// サーバーのチャンネルの情報。
    /// </summary>
    /// <param name="Id">チャンネル ID</param>
    /// <param name="Name">チャンネル名</param>
    /// <param name="Kind">チャンネルの種類</param>
    public sealed record GuildChannelInfo(ulong Id, string Name, GuildChannelKind Kind);

    /// <summary>
    /// サーバーのロールの情報。
    /// </summary>
    /// <param name="Id">ロール ID</param>
    /// <param name="Name">ロール名</param>
    /// <param name="IsManaged">ボットや連携サービスが管理するロール（利用者が手動で付け外しできない）かどうか</param>
    public sealed record GuildRoleInfo(ulong Id, string Name, bool IsManaged);
}
