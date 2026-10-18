namespace DiscordBotLib.Services
{
    /// <summary>
    /// 発言・コマンドが行われた場所と、行った人の権限に関わる情報（権限の判定に使う。仕様 7.5）。
    /// </summary>
    /// <param name="GuildId">サーバー ID</param>
    /// <param name="ChannelId">チャンネル（スレッドの場合はスレッド）の ID</param>
    /// <param name="ParentChannelId">スレッドの場合は親チャンネルの ID</param>
    /// <param name="ChannelName">チャンネル名</param>
    /// <param name="UserRoleIds">行った人が持つロールの ID（@everyone は含まない）</param>
    /// <param name="IsUserAdministrator">行った人がサーバーの管理者かどうか</param>
    internal sealed record InteractionScope(
        ulong GuildId,
        ulong ChannelId,
        ulong? ParentChannelId,
        string? ChannelName,
        IReadOnlyList<ulong> UserRoleIds,
        bool IsUserAdministrator);
}
