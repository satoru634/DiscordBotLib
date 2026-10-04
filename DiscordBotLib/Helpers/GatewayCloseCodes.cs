namespace DiscordBotLib.Helpers
{
    /// <summary>
    /// Discord Gateway の切断コードのうち、再接続しても回復しない（設定の見直しが必要な）ものを判定する。
    /// https://discord.com/developers/docs/topics/opcodes-and-status-codes#gateway-gateway-close-event-codes
    /// </summary>
    public static class GatewayCloseCodes
    {
        /// <summary>認証失敗（トークンが無効）。</summary>
        public const int AuthenticationFailed = 4004;

        /// <summary>シャード指定が無効。</summary>
        public const int InvalidShard = 4010;

        /// <summary>シャーディングが必要。</summary>
        public const int ShardingRequired = 4011;

        /// <summary>API バージョンが無効。</summary>
        public const int InvalidApiVersion = 4012;

        /// <summary>Intent の指定が無効。</summary>
        public const int InvalidIntents = 4013;

        /// <summary>許可されていない Intent を指定した（Developer Portal で Message Content Intent が無効など）。</summary>
        public const int DisallowedIntents = 4014;

        /// <summary>
        /// 回復しない切断コードであれば、利用者向けの理由を返す。回復可能な（再接続すべき）コードの場合は null を返す。
        /// </summary>
        /// <param name="closeCode">切断コード</param>
        public static string? GetFatalReason(int closeCode)
        {
            return closeCode switch
            {
                AuthenticationFailed => "Discord の認証に失敗しました。ボットトークンが正しいか確認してください。",
                DisallowedIntents => "許可されていない Intent が指定されました。Discord Developer Portal で Message Content Intent を有効にしてください。",
                InvalidIntents => "Intent の指定が無効です。",
                InvalidShard or ShardingRequired => "シャードの設定が無効、またはシャーディングが必要です。",
                InvalidApiVersion => "Discord API のバージョンが無効です。",
                _ => null,
            };
        }
    }
}
