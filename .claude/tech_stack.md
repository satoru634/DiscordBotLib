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
| `IDiscordBotClient` / `DiscordBotClient` | ボットの起動（`StartAsync`）・停止（`StopAsync`）、接続状態（`State` / `StateChanged`）、応答対象メッセージの受信通知（`MessageReceived`） |
| `IIncomingMessage` | 応答対象の受信メッセージ。場所・発言者の表示名・加工済み本文を持ち、入力中表示（`EnterTypingState`）と応答送信（`SendResponseAsync`）を行う |
| `BotConnectionState` | 接続状態（`Stopped` / `Connecting` / `Running` / `Stopping` / `Error`） |
| `DiscordBotException` | 本ライブラリが送出する例外 |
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
- 回復しない切断（`GatewayCloseCodes.GetFatalReason` が理由を返すもの）では、`Disconnected` イベントの中でクライアントを停止するとデッドロックするため、別タスクで停止してから `Error` にする。

### スレッドに関する注意

- `StateChanged` と `MessageReceived` は、Discord.Net のスレッド（UI スレッド以外）から発生する。UI を更新する場合は、利用側で UI スレッドに戻すこと。
- `MessageReceived` のハンドラーは Discord の受信処理の中で同期的に呼ばれる。LLM への問い合わせなど時間のかかる処理は、利用側で別タスクに切り離すこと。ハンドラーが投げた例外は、受信処理を止めないよう本ライブラリ側で握りつぶす。

### Gateway Intent

`Guilds` / `GuildMessages` / `DirectMessages` / `MessageContent` を指定する。`MessageContent` は特権 Intent のため、Discord Developer Portal で有効にしておく必要がある。

### 応答送信時のメンション抑止

LLM の応答に `@everyone` やメンションが含まれても通知が飛ばないよう、`AllowedMentions` ですべての種類を抑止する。返信先ユーザーへの通知（`MentionRepliedUser`）だけは、通常の返信と同じく有効にする。
