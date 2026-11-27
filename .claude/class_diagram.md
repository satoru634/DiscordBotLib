# クラス関係図

本ライブラリ（`DiscordBotLib`）のクラスの関係を、Mermaid で示す。公開 API の使い方・設計の方針は `tech_stack.md`、ファイルの置き場所は `directory_structure.md` を参照すること。

- 対象は製品コード（`DiscordBotLib/`）。テストプロジェクトは含めない。
- 図は領域ごとに分けている。各図には、その領域の理解に必要なクラスと主なメンバーだけを載せる（メンバーは抜粋）。
- `<<internal>>` は利用側から見えない型、`<<Discord.Net>>` は Discord.Net の型（本ライブラリの外のもの）を示す。
- 矢印の意味:

| 記法 | 意味 |
|---|---|
| `A <\|.. B` | B が A（インターフェース）を実装する |
| `A <\|-- B` | B が A を継承する |
| `A *-- B` | A が B を持つ（入れ子・所有） |
| `A --> B` | A が B を参照する（コンストラクターで受け取る、フィールドで持つ） |
| `A ..> B` | A が B を使う・作る（引数・戻り値・一時的な利用） |

- クラスを追加・削除したり、依存関係を変えたりしたときは、本書も更新すること。

## 目次

1. [クライアントとイベント](#1-クライアントとイベント)
2. [受信したメッセージ・コマンド・オートコンプリート](#2-受信したメッセージコマンドオートコンプリート)
3. [スラッシュコマンドの定義とサーバーの情報](#3-スラッシュコマンドの定義とサーバーの情報)
4. [判定・加工の静的クラス（Helpers）](#4-判定加工の静的クラスhelpers)

---

## 1. クライアントとイベント

利用側は `IDiscordBotClient` だけを通してボットを動かす。Discord.Net の `DiscordSocketClient` は `DiscordBotClient` の中に閉じ込めていて、公開 API には出さない。

```mermaid
classDiagram
    direction TB

    class IDiscordBotClient {
        <<interface>>
        +State BotConnectionState
        +BotUserName string?
        +LastError Exception?
        +Culture CultureInfo
        +StateChanged event
        +MessageReceived event
        +SlashCommandReceived event
        +AutocompleteReceived event
        +GuildsChanged event
        +StartAsync(token, cancellationToken) Task
        +StopAsync() Task
        +GetGuilds() IReadOnlyList~GuildInfo~
        +RegisterGuildCommandsAsync(guildId, commands, cancellationToken) Task
    }
    class IAsyncDisposable {
        <<interface>>
        +DisposeAsync() ValueTask
    }
    class DiscordBotClient {
        +DefaultCulture CultureInfo$
        ~RequiredIntents GatewayIntents$
        -DiscordSocketClient? _client
        -bool _isStopping
        +DiscordBotClient()
        +DiscordBotClient(culture)
        ~IsGuildReady(guild) bool$
        -SetState(newState, error) void
        -StopWithErrorAsync(error) Task
        -OnConnectedAsync() Task
        -OnDisconnectedAsync(exception) Task
        -OnMessageReceivedAsync(message) Task
        -OnSlashCommandExecutedAsync(command) Task
        -OnAutocompleteExecutedAsync(interaction) Task
        -OnGuildChangedAsync(guild) Task
    }
    class DiscordSocketClient {
        <<Discord.Net>>
    }
    class BotConnectionState {
        <<enumeration>>
        Stopped
        Connecting
        Running
        Stopping
        Error
    }
    class BotConnectionStateChangedEventArgs {
        +OldState BotConnectionState
        +NewState BotConnectionState
        +Error Exception?
    }
    class IncomingMessageEventArgs {
        +Message IIncomingMessage
    }
    class SlashCommandEventArgs {
        +Command ISlashCommandContext
    }
    class AutocompleteEventArgs {
        +Request IAutocompleteContext
    }
    class IIncomingMessage {
        <<interface>>
    }
    class ISlashCommandContext {
        <<interface>>
    }
    class IAutocompleteContext {
        <<interface>>
    }
    class DiscordBotException {
        +DiscordBotException(message)
        +DiscordBotException(message, innerException)
    }
    class Exception
    class LibStrings {
        <<internal>>
        +DefaultCulture CultureInfo$
        +Get(key, culture) string$
        +Format(key, culture, args) string$
    }

    IAsyncDisposable <|-- IDiscordBotClient
    IDiscordBotClient <|.. DiscordBotClient
    Exception <|-- DiscordBotException
    DiscordBotClient --> DiscordSocketClient : 起動ごとに作る
    DiscordBotClient --> BotConnectionState
    DiscordBotClient ..> BotConnectionStateChangedEventArgs : StateChanged
    DiscordBotClient ..> IncomingMessageEventArgs : MessageReceived
    DiscordBotClient ..> SlashCommandEventArgs : SlashCommandReceived
    DiscordBotClient ..> AutocompleteEventArgs : AutocompleteReceived
    DiscordBotClient ..> DiscordBotException : 送出
    DiscordBotClient ..> LibStrings : 例外の文言
    BotConnectionStateChangedEventArgs --> BotConnectionState
    IncomingMessageEventArgs --> IIncomingMessage
    SlashCommandEventArgs --> ISlashCommandContext
    AutocompleteEventArgs --> IAutocompleteContext
```

- `DiscordSocketClient` は `StartAsync` のたびに作り、停止（`StopAsync`・回復しない切断の `StopWithErrorAsync`）で破棄する。
- 状態は `SetState` だけで変え、変わったときに `StateChanged` を発生させる。状態の遷移の条件は `tech_stack.md` を参照すること。
- `GuildsChanged` は引数のないイベント（`EventHandler`）。サーバーの情報が届いた・参加した・外れた・名前が変わったときに発生する。情報が届いていないサーバー（`IsGuildReady` が false）は `GetGuilds` に含めない。
- `LibStrings` は `Resources/Strings.resx`（日本語、既定）と `Strings.en.resx`（英語）から文言を取り出す。例外の文言を作るすべてのクラス（2〜4 章のクラスを含む）が使うが、2 章以降の図では省く。

---

## 2. 受信したメッセージ・コマンド・オートコンプリート

受信したものは、Discord.Net の型を包んだ内部のクラスとして作り、インターフェースで利用側に渡す。テストでは、利用側がこれらのインターフェースをフェイクに差し替える。

```mermaid
classDiagram
    direction TB

    class DiscordBotClient {
        -ResolveScope(channel, author) InteractionScope?
        -ResolveInteractionScope(guildId, channelId, channel, user) InteractionScope
        -ResolveDisplayName(user) string$
    }
    class IIncomingMessage {
        <<interface>>
        +MessageId ulong
        +ChannelId ulong
        +IsDirectMessage bool
        +GuildId ulong?
        +ParentChannelId ulong?
        +GuildName string?
        +ChannelName string?
        +Location string
        +AuthorId ulong
        +AuthorDisplayName string
        +AuthorRoleIds IReadOnlyList~ulong~
        +IsAuthorAdministrator bool
        +Content string
        +EnterTypingState() IDisposable
        +SendResponseAsync(text, cancellationToken) Task
    }
    class ISlashCommandContext {
        <<interface>>
        +CommandName string
        +Options IReadOnlyDictionary
        +GuildId ulong
        +GuildName string
        +ChannelId ulong
        +ParentChannelId ulong?
        +ChannelName string?
        +Location string
        +UserId ulong
        +UserDisplayName string
        +UserRoleIds IReadOnlyList~ulong~
        +IsUserAdministrator bool
        +HasResponded bool
        +DeferAsync(ephemeral, cancellationToken) Task
        +RespondAsync(text, ephemeral, cancellationToken) Task
        +FollowupAsync(text, ephemeral, cancellationToken) Task
    }
    class IAutocompleteContext {
        <<interface>>
        +CommandName string
        +OptionName string
        +CurrentValue string
        +GuildId ulong
        +ChannelId ulong
        +ParentChannelId ulong?
        +UserId ulong
        +UserRoleIds IReadOnlyList~ulong~
        +IsUserAdministrator bool
        +RespondAsync(choices, cancellationToken) Task
    }
    class AutocompleteChoice {
        <<record>>
        +Name string
        +Value string
    }
    class SocketIncomingMessage {
        <<internal>>
        -IUserMessage _source
        -Func~CultureInfo~ _cultureProvider
    }
    class SocketSlashCommandContext {
        <<internal>>
        -SocketSlashCommand _command
        -Func~CultureInfo~ _cultureProvider
        -bool _isDeferredPending
        -SplitOrThrow(text) IReadOnlyList~string~
    }
    class SocketAutocompleteContext {
        <<internal>>
        -SocketAutocompleteInteraction _interaction
        -Func~CultureInfo~ _cultureProvider
    }
    class InteractionScope {
        <<internal>>
        <<record>>
        +GuildId ulong
        +ChannelId ulong
        +ParentChannelId ulong?
        +ChannelName string?
        +UserRoleIds IReadOnlyList~ulong~
        +IsUserAdministrator bool
    }
    class IUserMessage {
        <<Discord.Net>>
    }
    class SocketSlashCommand {
        <<Discord.Net>>
    }
    class SocketAutocompleteInteraction {
        <<Discord.Net>>
    }
    class MessageSplitter {
        <<static>>
        +Split(text, maxLength, culture) IReadOnlyList~string~$
    }
    class MessageLocation {
        <<static>>
        +Format(isDirectMessage, guildName, channelName) string$
    }
    class AutocompleteChoiceLimiter {
        <<static>>
        +Limit(choices) IReadOnlyList~AutocompleteChoice~$
    }
    class DiscordBotException

    IIncomingMessage <|.. SocketIncomingMessage
    ISlashCommandContext <|.. SocketSlashCommandContext
    IAutocompleteContext <|.. SocketAutocompleteContext
    DiscordBotClient ..> InteractionScope : 場所と権限の情報を集める
    DiscordBotClient ..> SocketIncomingMessage : 作る
    DiscordBotClient ..> SocketSlashCommandContext : 作る
    DiscordBotClient ..> SocketAutocompleteContext : 作る
    SocketIncomingMessage ..> InteractionScope : コンストラクター（DM では null）
    SocketSlashCommandContext ..> InteractionScope : コンストラクター
    SocketAutocompleteContext ..> InteractionScope : コンストラクター
    SocketIncomingMessage --> IUserMessage : 返信・入力中表示
    SocketSlashCommandContext --> SocketSlashCommand : 応答
    SocketAutocompleteContext --> SocketAutocompleteInteraction : 候補を返す
    SocketIncomingMessage ..> MessageSplitter : 2000 文字で分割
    SocketSlashCommandContext ..> MessageSplitter : 2000 文字で分割
    SocketIncomingMessage ..> MessageLocation : Location
    SocketSlashCommandContext ..> MessageLocation : Location
    SocketAutocompleteContext ..> AutocompleteChoiceLimiter : 制限に収める
    IAutocompleteContext ..> AutocompleteChoice
    SocketIncomingMessage ..> DiscordBotException : 送信の失敗
    SocketSlashCommandContext ..> DiscordBotException : 応答の失敗
    SocketAutocompleteContext ..> DiscordBotException : 応答の失敗
```

- `InteractionScope` は、サーバー・チャンネル（スレッドの場合は親チャンネル）・使う人のロールと管理者かどうかをまとめたもの。3 つのクラスは、コンストラクターで受け取った値を自身のプロパティに写し、`InteractionScope` 自体は持たない。DM の発言では `ResolveScope` が null を返し、`SocketIncomingMessage` はサーバーの ID を null に、ロールを空にする。
- `Options` の型は `IReadOnlyDictionary<string, object?>`（引数の名前 → 値）。
- 3 つのクラスは表示言語を、作ったときの値ではなく関数（`() => Culture`）で受け取る。応答の途中で利用側が `Culture` を変えても、その時点の言語で例外の文言を作る。
- `SocketSlashCommandContext` は、遅延応答（`DeferAsync`）の後の `RespondAsync` を、遅延応答の差し替えとして送る（`_isDeferredPending`）。

---

## 3. スラッシュコマンドの定義とサーバーの情報

利用側は Discord.Net の型を使わずにコマンドを定義し、サーバー・チャンネル・ロールの一覧を受け取る。

```mermaid
classDiagram
    direction LR

    class DiscordBotClient {
        +GetGuilds() IReadOnlyList~GuildInfo~
        +RegisterGuildCommandsAsync(guildId, commands, cancellationToken) Task
        -ToGuildInfo(guild) GuildInfo$
    }
    class SlashCommandDefinition {
        <<record>>
        +Name string
        +Description string
        +Options IReadOnlyList~SlashCommandOptionDefinition~
    }
    class SlashCommandOptionDefinition {
        <<record>>
        +Name string
        +Description string
        +Type SlashCommandOptionType
        +IsRequired bool
        +Choices IReadOnlyList~SlashCommandChoice~?
        +IsAutocomplete bool
    }
    class SlashCommandOptionType {
        <<enumeration>>
        String
        Integer
        Number
        Boolean
    }
    class SlashCommandChoice {
        <<record>>
        +Name string
        +Value string
    }
    class SlashCommandValidator {
        <<static>>
        +MaxCommandsPerGuild int$
        +MaxNameLength int$
        +MaxDescriptionLength int$
        +MaxOptions int$
        +MaxChoices int$
        +MaxChoiceLength int$
        +IsValidName(name) bool$
        +Validate(commands, culture) void$
        +ValidateCommand(command, culture) void$
    }
    class SlashCommandPropertiesFactory {
        <<internal>>
        <<static>>
        +Create(definition) SlashCommandProperties$
        ~ToDiscordType(type) ApplicationCommandOptionType$
    }
    class SlashCommandProperties {
        <<Discord.Net>>
    }
    class GuildInfo {
        <<record>>
        +Id ulong
        +Name string
        +Channels IReadOnlyList~GuildChannelInfo~
        +Roles IReadOnlyList~GuildRoleInfo~
    }
    class GuildChannelInfo {
        <<record>>
        +Id ulong
        +Name string
        +Kind GuildChannelKind
    }
    class GuildChannelKind {
        <<enumeration>>
        Text
        Announcement
        Voice
        Forum
    }
    class GuildRoleInfo {
        <<record>>
        +Id ulong
        +Name string
        +IsManaged bool
    }

    DiscordBotClient ..> SlashCommandValidator : 登録の前に検証
    DiscordBotClient ..> SlashCommandPropertiesFactory : Discord.Net の型に変換
    DiscordBotClient ..> SlashCommandDefinition : 受け取る
    DiscordBotClient ..> GuildInfo : 返す
    SlashCommandPropertiesFactory ..> SlashCommandDefinition
    SlashCommandPropertiesFactory ..> SlashCommandProperties : 作る
    SlashCommandValidator ..> SlashCommandDefinition : 検証する
    SlashCommandDefinition *-- SlashCommandOptionDefinition
    SlashCommandOptionDefinition --> SlashCommandOptionType
    SlashCommandOptionDefinition *-- SlashCommandChoice
    GuildInfo *-- GuildChannelInfo
    GuildInfo *-- GuildRoleInfo
    GuildChannelInfo --> GuildChannelKind
```

- `RegisterGuildCommandsAsync` は、`SlashCommandValidator.Validate` で定義を検証し（制限を満たさなければ `ArgumentException`）、`SlashCommandPropertiesFactory.Create` で Discord.Net の型に変換してから、サーバーのコマンドを一括で置き換える。空の一覧を渡すと、そのサーバーのコマンドを消す。
- `SlashCommandChoice.Value` は文字列で持ち、`SlashCommandPropertiesFactory` が引数の型（整数・数値）に合わせて変換する。
- `GuildInfo` のチャンネルには、テキスト・アナウンス・ボイス・フォーラムのチャンネルだけを、並び順に含める（スレッド・カテゴリは含めない）。ロールは @everyone を除き、上位のものから並べる。`IsManaged` は、ボットや連携サービスが管理するロールかどうか。

---

## 4. 判定・加工の静的クラス（Helpers）

Discord.Net に依存しない判定と加工は、`Helpers/` の公開の静的クラスに切り出している（ユニットテストで網羅するため）。

```mermaid
classDiagram
    direction LR

    class DiscordBotClient {
        -OnMessageReceivedAsync(message) Task
        -OnDisconnectedAsync(exception) Task
        -ResolveDisplayName(user) string$
        -ResolveMentionedUserName(message, userId) string?$
    }
    class MessageFilter {
        <<static>>
        +ShouldRespond(isAuthorBot, isDirectMessage, mentionsBot, processedContent) bool$
    }
    class MentionFormatter {
        <<static>>
        +Format(content, botUserId, resolveDisplayName) string$
    }
    class DisplayNameResolver {
        <<static>>
        +Resolve(nickname, globalName, username) string$
    }
    class FatalDisconnectDetector {
        <<static>>
        +GetFatalReason(exception, culture) string?$
    }
    class GatewayCloseCodes {
        <<static>>
        +AuthenticationFailed int$
        +InvalidShard int$
        +ShardingRequired int$
        +InvalidApiVersion int$
        +InvalidIntents int$
        +DisallowedIntents int$
        +GetFatalReason(closeCode, culture) string?$
    }
    class MessageSplitter {
        <<static>>
        +DiscordMaxMessageLength int$
        +Split(text, maxLength, culture) IReadOnlyList~string~$
    }
    class MessageLocation {
        <<static>>
        +DirectMessage string$
        +Format(isDirectMessage, guildName, channelName) string$
    }
    class AutocompleteChoiceLimiter {
        <<static>>
        +MaxChoices int$
        +MaxLength int$
        +Limit(choices) IReadOnlyList~AutocompleteChoice~$
    }
    class SlashCommandValidator {
        <<static>>
    }

    DiscordBotClient ..> MentionFormatter : 1. 本文の加工
    DiscordBotClient ..> MessageFilter : 2. 応答するか
    DiscordBotClient ..> DisplayNameResolver : 発言者・メンションの表示名
    DiscordBotClient ..> FatalDisconnectDetector : 回復しない切断か
    FatalDisconnectDetector ..> GatewayCloseCodes : 切断コードで判定
    MessageFilter ..> MentionFormatter : 加工後の本文で判定
```

| クラス | 使う側 | 役割 |
|---|---|---|
| `MentionFormatter` | `DiscordBotClient` | ボットへのメンションを取り除き、ほかのユーザーへのメンションを `@表示名` にして、前後の空白を取り除く（仕様 2.2） |
| `MessageFilter` | `DiscordBotClient` | 加工後の本文と、発言者がボットか・DM か・メンションされたかから、応答するかを決める（仕様 2.1） |
| `DisplayNameResolver` | `DiscordBotClient` | サーバーのニックネーム → グローバル表示名 → ユーザー名の順に表示名を決める（仕様 2.4） |
| `FatalDisconnectDetector` | `DiscordBotClient` | 切断の例外（内部例外を含む）から、回復しない切断かを判定し、理由を返す。HTTP 401 は認証の失敗とする |
| `GatewayCloseCodes` | `FatalDisconnectDetector` | 回復しない Gateway の切断コード（4004・4010〜4014）と、その理由の文言 |
| `MessageSplitter` | `SocketIncomingMessage`・`SocketSlashCommandContext` | 2000 文字以内に分割する（改行を優先。仕様 2.5） |
| `MessageLocation` | `SocketIncomingMessage`・`SocketSlashCommandContext` | `サーバー名#チャンネル名` または `DM` の表示を作る |
| `AutocompleteChoiceLimiter` | `SocketAutocompleteContext` | 表示名が空白だけの候補と、値が空・100 文字を超える候補を除き、表示名を 100 文字に切り詰めて（サロゲートペアの途中では切らない）、25 件までにする |
| `SlashCommandValidator` | `DiscordBotClient`（3 章） | コマンドの定義が Discord の制限を満たすか検証する |

- 図の `MessageFilter ..> MentionFormatter` は、`ShouldRespond` に渡す本文が `MentionFormatter.Format` の結果であることを示す（`MessageFilter` が `MentionFormatter` を呼ぶわけではない）。
