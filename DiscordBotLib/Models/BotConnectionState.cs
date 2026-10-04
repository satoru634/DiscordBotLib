namespace DiscordBotLib.Models
{
    /// <summary>
    /// ボットクライアントの接続状態。
    /// </summary>
    public enum BotConnectionState
    {
        /// <summary>停止中（未接続）。</summary>
        Stopped,

        /// <summary>Discord に接続している途中、または切断から再接続している途中。</summary>
        Connecting,

        /// <summary>接続済みで、メッセージを受信・送信できる。</summary>
        Running,

        /// <summary>切断している途中。</summary>
        Stopping,

        /// <summary>ログインの失敗などにより停止した。</summary>
        Error,
    }
}
