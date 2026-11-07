# 技術スタック

## DiscordBotLib

- .NET 8（`net8.0`。UI に依存しないため Windows 固有の TFM にはしない）
- [Discord.Net](https://github.com/discord-net/Discord.Net) v3.20.1 — Discord Gateway / REST API クライアント

## テスト

- xUnit v3（`xunit.v3` 3.2.2）+ Microsoft.NET.Test.Sdk + coverlet.collector
- テストプロジェクト: `DiscordBotLibTests`（`OutputType=Exe`。xunit.v3 の in-process ランナーとして直接実行できる）

## 設計

### 公開 API

| 型 | 役割 |
|---|---|
| `IDiscordBotClient` / `DiscordBotClient` | ボットの起動（`StartAsync`）・停止（`StopAsync`）、接続状態（`State` / `StateChanged`）、応答対象メッセージの受信通知（`MessageReceived`）、スラッシュコマンド・オートコンプリートの受信通知（`SlashCommandReceived` / `AutocompleteReceived`）、ギルドコマンドの登録（`RegisterGuildCommandsAsync`）、サーバー一覧（`GetGuilds`）とその変化の通知（`GuildsChanged`） |
| `ISlashCommandContext` / `IAutocompleteContext` | 受信したスラッシュコマンド・オートコンプリートの問い合わせ。場所・実行者のロール・管理者かどうかを持ち、応答（`DeferAsync` / `RespondAsync` / `FollowupAsync`、候補の `RespondAsync`）を行う |
| `SlashCommandDefinition` / `SlashCommandOptionDefinition` / `SlashCommandChoice` | 登録するスラッシュコマンドの定義（Discord.Net の型を使わずに定義する） |
| `GuildInfo` / `GuildChannelInfo` / `GuildRoleInfo` | サーバー・チャンネル（スレッドを除く）・ロール（@everyone を除く）の情報 |
| `IIncomingMessage` | 応答対象の受信メッセージ。場所・発言者の表示名・加工済み本文を持ち、入力中表示（`EnterTypingState`）と応答送信（`SendResponseAsync`）を行う |
| `BotConnectionState` | 接続状態（`Stopped` / `Connecting` / `Running` / `Stopping` / `Error`） |
| `DiscordBotException` | 本ライブラリが送出する例外 |
| `DiscordBotClient.Culture` / `DefaultCulture` | 例外メッセージの言語（日本語・英語）。既定は日本語 |
| `Helpers/*` | Discord.Net に依存しない判定・加工処理（静的クラス） |

利用側は `IDiscordBotClient` と `IIncomingMessage` だけを通して利用する。どちらもインターフェースなので、利用側のテストではフェイクに差し替えられる。

### 接続状態の遷移

```
Stopped ──StartAsync──▶ Connecting ──接続完了（Connected）──▶ Running
   ▲                       │  ▲                                  │
   │                       │  └────── 一時的な切断（自動再接続）──┘
   │                       │
   │          ログイン失敗・回復しない切断
   │                       ▼
   │                     Error ──StartAsync──▶ Connecting
   │
   └──── Stopping ◀──StopAsync──（Connecting / Running）
```

- 起動・停止は `SemaphoreSlim` で直列化している。
- `DiscordSocketClient` は起動ごとに生成し、停止時に破棄する（再起動時に前回の状態を持ち越さないため）。
- 回復しない切断（`FatalDisconnectDetector.GetFatalReason` が理由を返すもの。WebSocket の切断コードは `GatewayCloseCodes` で判定し、REST の HTTP 401 は無効なトークンとして判定する）では、`Disconnected` イベントの中でクライアントを停止するとデッドロックするため、別タスクで停止してから `Error` にする。

### スレッドに関する注意

- `StateChanged` と `MessageReceived` は、Discord.Net のスレッド（UI スレッド以外）から発生する。UI を更新する場合は、利用側で UI スレッドに戻すこと。
- `MessageReceived` のハンドラーは Discord の受信処理の中で同期的に呼ばれる。LLM への問い合わせなど時間のかかる処理は、利用側で別タスクに切り離すこと。ハンドラーが投げた例外は、受信処理を止めないよう本ライブラリ側で握りつぶす。

### スラッシュコマンド（利用側の仕様 7.2）

- 登録はギルドコマンドで行い、`RegisterGuildCommandsAsync` は、そのサーバーに本ボットが登録していたコマンドを一括で置き換える（`SocketGuild.BulkOverwriteApplicationCommandAsync`）。空の一覧を渡すと、すべて削除する。
- 登録の前に `SlashCommandValidator` で Discord の制限（名前は英小文字・数字・`-`・`_` などで 1〜32 文字、説明は 1〜100 文字、引数は 25 個まで、必須の引数は任意の引数より前、選択肢は 25 個まで、1 サーバーあたり 100 コマンドまで など）を検証し、分かりやすいメッセージの `ArgumentException` にする。
- `SlashCommandReceived` / `AutocompleteReceived` は Discord.Net のスレッドから同期的に発生する。Discord は 3 秒以内の応答を求めるため、利用側はハンドラーからすぐに戻り、時間のかかる処理は遅延応答（`DeferAsync`）を返してから別タスクで行う。
- `ISlashCommandContext.RespondAsync` は、遅延応答のあとなら「考え中…」を結果に差し替え（`ModifyOriginalResponseAsync`）、そうでなければ通常の応答を返す。2000 文字を超える分は追加のメッセージ（`FollowupAsync`）で送る。メンションによる通知は行わない。
- Discord は、接続した直後にはサーバーの名前・チャンネル・ロールをまだ送ってこない（`Connected` の後に、サーバーごとに `GuildAvailable` で届く）。`GetGuilds` は情報が届いていないサーバー（`SocketGuild.IsConnected` が false、または名前が空）を含めず、届いたとき・サーバーに参加した・外れたとき・名前が変わったときに `GuildsChanged` を発生させる（稼働中のみ）。利用側は、`GuildsChanged` を受けてコマンドの登録や一覧の表示をやり直す。
- サーバー外（DM）からのコマンド・オートコンプリートは、ギルドコマンドのため届かない（届いても無視する）。

### 例外メッセージの多言語化

- 文言は `Resources/Strings.resx`（日本語、既定のリソース）と `Resources/Strings.en.resx`（英語、サテライトアセンブリ `en/DiscordBotLib.resources.dll`）で管理し、内部クラス `LibStrings` で取得する。
- 言語は利用側が `CultureInfo` で指定する（`new DiscordBotClient(culture)` または `client.Culture = culture`）。利用側の表示言語の設定をそのまま渡し、言語を切り替えたときは設定し直す想定。
- `en-US` などの地域付きカルチャは親カルチャ（`en`）のリソースを使う。日本語・英語以外のカルチャは、既定のリソース（日本語）にフォールバックする。
- 静的なヘルパーで例外やメッセージを返すもの（`FatalDisconnectDetector.GetFatalReason` / `GatewayCloseCodes.GetFatalReason` / `MessageSplitter.Split`）は、引数でカルチャを受け取る。

### Gateway Intent

`Guilds` / `GuildMessages` / `DirectMessages` / `MessageContent` を指定する。`MessageContent` は特権 Intent のため、Discord Developer Portal で有効にしておく必要がある。

### 応答送信時のメンション抑止

LLM の応答に `@everyone` やメンションが含まれても通知が飛ばないよう、`AllowedMentions` ですべての種類を抑止する。返信先ユーザーへの通知（`MentionRepliedUser`）だけは、通常の返信と同じく有効にする。
