using System.Globalization;
using DiscordBotLib.Models;

namespace DiscordBotLib.Services
{
    /// <summary>
    /// Discord ボットクライアント。アプリ側はこのインターフェース経由で利用し、テストではフェイクに差し替える。
    /// </summary>
    public interface IDiscordBotClient : IAsyncDisposable
    {
        /// <summary>現在の接続状態。</summary>
        BotConnectionState State { get; }

        /// <summary>ボットのユーザー名。接続済み（<see cref="BotConnectionState.Running"/>）のときのみ設定される。</summary>
        string? BotUserName { get; }

        /// <summary>直近に <see cref="BotConnectionState.Error"/> となった原因のエラー。</summary>
        Exception? LastError { get; }

        /// <summary>
        /// 例外メッセージの言語（日本語・英語。未対応の言語の場合は日本語）。
        /// 起動中でも変更でき、変更後に発生した例外から反映される。
        /// </summary>
        /// <exception cref="ArgumentNullException">null を設定した場合</exception>
        CultureInfo Culture { get; set; }

        /// <summary>
        /// 接続状態が変化したときに発生する。UI スレッド以外から発生することがある。
        /// </summary>
        event EventHandler<BotConnectionStateChangedEventArgs>? StateChanged;

        /// <summary>
        /// 応答対象のメッセージ（仕様 2.1）を受信したときに発生する。UI スレッド以外から発生する。
        /// ハンドラーは Discord の受信処理をブロックしないよう、重い処理を別タスクに切り離すこと。
        /// </summary>
        event EventHandler<IncomingMessageEventArgs>? MessageReceived;

        /// <summary>
        /// ボットトークンでログインし、Discord への接続を開始する。
        /// 接続の完了は <see cref="StateChanged"/>（<see cref="BotConnectionState.Running"/> への変化）で通知する。
        /// </summary>
        /// <param name="token">ボットトークン</param>
        /// <param name="cancellationToken">キャンセルトークン（ログイン開始前のみ有効）</param>
        /// <exception cref="ArgumentException">トークンが空の場合</exception>
        /// <exception cref="InvalidOperationException">すでに起動している場合</exception>
        /// <exception cref="DiscordBotException">ログインに失敗した場合（状態は <see cref="BotConnectionState.Error"/> になる）</exception>
        Task StartAsync(string token, CancellationToken cancellationToken = default);

        /// <summary>
        /// Discord から切断して停止する。停止中・エラー状態のときは何もしない。
        /// </summary>
        Task StopAsync();
    }
}
