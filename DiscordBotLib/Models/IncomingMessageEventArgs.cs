namespace DiscordBotLib.Models
{
    /// <summary>
    /// 応答対象のメッセージを受信したときのイベント引数。
    /// </summary>
    public class IncomingMessageEventArgs : EventArgs
    {
        /// <summary>受信したメッセージ。</summary>
        public IIncomingMessage Message { get; }

        /// <summary>
        /// 受信したメッセージを指定して初期化する。
        /// </summary>
        public IncomingMessageEventArgs(IIncomingMessage message)
        {
            Message = message;
        }
    }
}
