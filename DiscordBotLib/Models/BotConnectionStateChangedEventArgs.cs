namespace DiscordBotLib.Models
{
    /// <summary>
    /// 接続状態が変化したときのイベント引数。
    /// </summary>
    public class BotConnectionStateChangedEventArgs : EventArgs
    {
        /// <summary>変化前の状態。</summary>
        public BotConnectionState OldState { get; }

        /// <summary>変化後の状態。</summary>
        public BotConnectionState NewState { get; }

        /// <summary>
        /// 状態が変化した原因となったエラー。
        /// <see cref="BotConnectionState.Error"/> への変化時や、切断による再接続時に設定される（それ以外は null）。
        /// </summary>
        public Exception? Error { get; }

        /// <summary>
        /// 変化前後の状態と原因のエラーを指定して初期化する。
        /// </summary>
        public BotConnectionStateChangedEventArgs(BotConnectionState oldState, BotConnectionState newState, Exception? error = null)
        {
            OldState = oldState;
            NewState = newState;
            Error = error;
        }
    }
}
