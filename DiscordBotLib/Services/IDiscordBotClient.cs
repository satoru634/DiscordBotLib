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

        /// <summary>
        /// スラッシュコマンド（仕様 7.2）を受信したときに発生する。UI スレッド以外から発生する。
        /// Discord は 3 秒以内の応答を求めるため、ハンドラーはすぐに戻り、時間のかかる処理は
        /// <see cref="ISlashCommandContext.DeferAsync"/> で遅延応答を返してから別タスクで行うこと。
        /// </summary>
        event EventHandler<SlashCommandEventArgs>? SlashCommandReceived;

        /// <summary>
        /// スラッシュコマンドの引数の入力中に、候補の問い合わせ（オートコンプリート）を受信したときに発生する。
        /// UI スレッド以外から発生する。3 秒以内に <see cref="IAutocompleteContext.RespondAsync"/> で応答すること。
        /// </summary>
        event EventHandler<AutocompleteEventArgs>? AutocompleteReceived;

        /// <summary>
        /// 稼働中に、<see cref="GetGuilds"/> が返すサーバーの一覧が変わったときに発生する（UI スレッド以外から発生する）。
        /// 接続した直後に各サーバーの情報が届いたとき、サーバーに参加した・サーバーから外れたとき、
        /// サーバー名が変わったとき、サーバーが一時的に使えなくなった・使えるようになったときに発生する。
        /// 接続した直後は、サーバーの情報が届くたびに続けて発生する。
        /// </summary>
        event EventHandler? GuildsChanged;

        /// <summary>
        /// ボットが参加しているサーバーの一覧（チャンネル・ロールを含む）を返す（名前順）。
        /// 稼働中（<see cref="BotConnectionState.Running"/>）でない場合は空の一覧を返す。
        /// 接続した直後でサーバーの情報（名前・チャンネル・ロール）がまだ届いていないサーバーや、
        /// 一時的に使えなくなっているサーバーは含めない（届いたら <see cref="GuildsChanged"/> が発生する）。
        /// </summary>
        IReadOnlyList<GuildInfo> GetGuilds();

        /// <summary>
        /// 指定したサーバーに、スラッシュコマンドを登録する（ギルドコマンド。仕様 7.2.1）。
        /// そのサーバーに本ボットが登録していたコマンドは、指定した一覧で置き換える（空の一覧を渡すと、すべて削除する）。
        /// </summary>
        /// <param name="guildId">サーバー ID</param>
        /// <param name="commands">登録するコマンドの一覧</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <exception cref="ArgumentException">コマンドの定義が Discord の制限を満たさない場合</exception>
        /// <exception cref="InvalidOperationException">稼働中でない場合</exception>
        /// <exception cref="DiscordBotException">サーバーが見つからない、登録の権限がない、登録に失敗した場合</exception>
        Task RegisterGuildCommandsAsync(ulong guildId, IReadOnlyList<SlashCommandDefinition> commands, CancellationToken cancellationToken = default);
    }
}
