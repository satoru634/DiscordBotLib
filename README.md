# DiscordBotLib

日本語 | [English](README.en.md)

[Discord.Net](https://github.com/discord-net/Discord.Net) をラップした、Discord ボット用の .NET ライブラリです。ボットの接続・切断と状態の通知、応答すべき発言の判定と本文の加工、応答の送信（返信・分割送信・入力中表示）、スラッシュコマンドの登録と受信を、Discord.Net の型をなるべく表に出さないインターフェース（`IDiscordBotClient` / `IIncomingMessage` など）で提供します。

[DiscordLLMChatBot](https://github.com/satoru634/DiscordLLMChatBot)（ローカルの LLM を使う Discord のチャットボット）の Discord 部分として作ったもので、同リポジトリに Git submodule として取り込まれています。Discord 以外（LLM・UI）のコードは含みません。

## 主な機能

- **接続と状態の通知**: トークンでログインして Gateway に接続し、状態（停止中・接続中・稼働中・停止処理中・エラー）の変化を通知します。一時的な切断は Discord.Net の自動再接続に任せ、無効なトークンや回復しない切断はエラーとして扱います。
- **応答する発言の判定**: ボットへのメンションと DM だけを通知します（ボット自身・他のボットの発言や、メンションのない発言は通知しません）。
- **本文の加工**: ボットへのメンションを取り除き、他のユーザーへのメンションを `@表示名` に置き換えます。表示名は、ニックネーム → グローバル表示名 → ユーザー名の順に決めます。
- **応答の送信**: サーバーでは元の発言への返信、DM では通常のメッセージとして送ります。2000 文字を超える応答は改行を優先して分割します。入力中の表示も出せます。応答に含まれる `@everyone` やメンションでは通知を飛ばしません（返信先への通知だけは有効）。
- **スラッシュコマンド**: ギルドコマンドの登録（一括で置き換え。Discord の制限を事前に検証）・受信・遅延応答・オートコンプリート。
- **サーバーの情報**: ボットが参加しているサーバー・チャンネル・ロールの一覧と、その変化の通知。発言者・コマンドを実行した人のロールと、管理者かどうか。
- **例外メッセージの多言語化**: 例外のメッセージを日本語（既定）・英語で返します。

## 動作環境

- .NET 8
- Discord のボット（[Discord Developer Portal](https://discord.com/developers/applications) で作成し、**Message Content Intent** を有効にしたもの）。Gateway Intent は `Guilds` / `GuildMessages` / `DirectMessages` / `MessageContent` を使います。

## 使い方

NuGet のパッケージは公開していません。リポジトリを取得して（submodule として取り込むなど）、プロジェクト参照で使います。

```powershell
git submodule add https://github.com/satoru634/DiscordBotLib.git DiscordBotLib
dotnet add <あなたのプロジェクト>.csproj reference DiscordBotLib/DiscordBotLib/DiscordBotLib.csproj
```

受け取った発言に、そのまま言い返すだけの例です。

```csharp
using System.Globalization;
using DiscordBotLib;
using DiscordBotLib.Models;
using DiscordBotLib.Services;

var client = new DiscordBotClient(CultureInfo.GetCultureInfo("ja"));

// 状態の変化（Discord.Net のスレッドから届く）
client.StateChanged += (_, e) =>
    Console.WriteLine($"{e.OldState} -> {e.NewState} {e.Error?.Message}");

// ボットへのメンション・DM だけが届く。本文はメンションを加工済み
client.MessageReceived += (_, e) =>
{
    // 受信処理を止めないよう、時間のかかる処理は別タスクに切り離す
    _ = Task.Run(async () =>
    {
        IIncomingMessage message = e.Message;
        using (message.EnterTypingState())
        {
            // サーバーでは返信、DM では通常のメッセージとして送る（2000 文字を超えると分割）
            await message.SendResponseAsync($"{message.AuthorDisplayName}: {message.Content}");
        }
    });
};

try
{
    await client.StartAsync(token);
}
catch (DiscordBotException ex)
{
    Console.WriteLine(ex.Message);
}

// ...

await client.StopAsync();
```

### 注意点

- イベント（`StateChanged`・`MessageReceived`・`SlashCommandReceived` など）は、Discord.Net のスレッドから発生します。UI を更新する場合は、UI スレッドに戻してください。
- `MessageReceived` のハンドラーは受信処理の中で同期的に呼ばれます。LLM への問い合わせなど時間のかかる処理は、別タスクに切り離してください。
- スラッシュコマンドには 3 秒以内に応答する必要があります。時間がかかる場合は、先に `DeferAsync` で遅延応答を返してください。
- 接続した直後は、Discord からサーバーの情報（名前・チャンネル・ロール）がまだ届いていないため、そのサーバーは `GetGuilds` に含まれません。`GuildsChanged` を受けて取得し直してください。
- ログインの失敗（無効なトークンなど）は、`StartAsync` が終わった後に判明することがあります。その場合は、状態が `Error` に変わったこと（`StateChanged`）で分かります。
- Discord.Net の例外は `DiscordBotException` に包んで送出します（中断は `OperationCanceledException` のまま）。

## ビルドとテスト

```powershell
dotnet build DiscordBotLib.sln
dotnet test DiscordBotLib.sln
```

テストは実際の Discord には接続しません。環境によっては `dotnet test` が xUnit v3 のテストを検出できないことがあります。その場合は、`DiscordBotLibTests/bin/Debug/net8.0/DiscordBotLibTests.exe` を直接実行してください。

## ライセンス

[MIT License](LICENSE)
