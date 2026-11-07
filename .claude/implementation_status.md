# 実装状況

## 実装済み

`DiscordLLMChatBot` のフェーズ 1 として、メンション・DM に応答するボットに必要な最低限の機能を実装済み。

| 機能 | クラス | 利用側の仕様 |
|---|---|---|
| ボットの起動・停止、接続状態の通知 | `Services/DiscordBotClient`（`IDiscordBotClient`） | 3.2 |
| 回復しない切断（トークン不正・Intent 不許可など）の判定 | `Helpers/FatalDisconnectDetector`、`Helpers/GatewayCloseCodes` | 3.2 |
| 応答対象の判定（メンション・DM、ボットの発言の除外、空本文の除外） | `Helpers/MessageFilter` | 2.1 |
| 本文の加工（ボットへのメンションの除去、他ユーザーへのメンションの表示名への置換） | `Helpers/MentionFormatter` | 2.2 |
| 表示名の解決（ニックネーム → グローバル表示名 → ユーザー名） | `Helpers/DisplayNameResolver` | 2.4 |
| 受信メッセージ（場所・発言者・加工済み本文、入力中表示、応答送信） | `Models/IIncomingMessage`（実装: `Services/SocketIncomingMessage`） | 2.5 |
| 応答の分割（2000 文字、改行優先） | `Helpers/MessageSplitter` | 2.5 |
| ログ用の場所文字列（`サーバー名#チャンネル名` / `DM`） | `Helpers/MessageLocation` | 4.1 |
| 例外メッセージの日本語・英語対応 | `Resources/LibStrings`、`Strings.resx` / `Strings.en.resx` | 2.8 |
| スラッシュコマンドの登録（ギルドコマンド。一括で置き換え・削除） | `DiscordBotClient.RegisterGuildCommandsAsync`、`Models/SlashCommandDefinition` | 7.2.1 |
| スラッシュコマンドの定義の検証（名前・説明・引数・選択肢・数の制限） | `Helpers/SlashCommandValidator` | 7.2 |
| スラッシュコマンドの受信と応答（遅延応答・結果への差し替え・追加のメッセージ・分割・通知の抑止） | `SlashCommandReceived`、`Models/ISlashCommandContext`（実装: `Services/SocketSlashCommandContext`） | 7.2.2・7.2.4 |
| オートコンプリートの受信と応答（25 件・100 文字の制限） | `AutocompleteReceived`、`Models/IAutocompleteContext`、`Helpers/AutocompleteChoiceLimiter` | 7.2.2 |
| サーバー・チャンネル・ロールの一覧と、その変化の通知（接続直後に情報が届いたとき・参加・離脱・名前の変更） | `DiscordBotClient.GetGuilds` / `GuildsChanged`、`Models/GuildInfo` | 7.2.1・7.5 |
| 発言者・コマンド実行者のロール・管理者かどうか、スレッドの親チャンネル（権限の判定用） | `IIncomingMessage` / `ISlashCommandContext` / `IAutocompleteContext` | 7.5 |

### 挙動に関する補足

- 返信で自動的に付くメンションは、Discord の `mentions` に含まれるため、メンションとして扱われる（返信時に「@オン」を外した場合は含まれない）。
- Discord.Net の `LoginAsync` は形式不正のトークンでも例外を投げずに接続を続けるため、`StartAsync` の中で `TokenUtils.ValidateToken` を使って事前に検証している。形式は正しいが無効なトークンは、Discord.Net が Gateway（WebSocket）に接続する前に呼ぶ REST API（Gateway の URL の取得）が HTTP 401 になり、その `HttpException` を原因とする `Disconnected` イベントとして届く（切断コード 4004 にはならない。Discord.Net 3.20.1 で確認）。Discord.Net はこれを一時的な切断として再接続を繰り返すため、`FatalDisconnectDetector` で HTTP 401 を回復しない切断と判定し、エラー状態にする。
  - 以前は WebSocket の切断コードしか見ておらず、無効なトークンで起動すると「接続中」のまま再接続を繰り返していた（実環境での動作確認で発見し、修正済み）。
- Developer Portal で Message Content Intent が無効な場合は、切断コード 4014 で検知してエラー状態にする（`DiscordBotException` のメッセージで設定方法を案内する）。
- 一時的な切断は Discord.Net の自動再接続に任せ、その間は `Connecting` 状態とする。
- 例外メッセージの言語は `DiscordBotClient.Culture`（コンストラクターまたはプロパティで指定、既定は日本語）で決まる。起動中に変更した場合は、変更後に発生した例外から反映される。英語（`en`、`en-US` など）以外のカルチャは日本語になる。

## テストの範囲

- `Helpers/` の各クラスは、ユニットテストで網羅している。`FatalDisconnectDetector` は、Discord.Net の例外（`HttpException` / `WebSocketClosedException`）を生成して判定を確認している（Discord とは通信しない）。
- `Resources/LibStrings` は、日本語・英語・フォールバックの挙動と、日本語・英語のリソースのキーが一致していることをテストしている。
- `DiscordBotClient` は、Discord に接続せずに確認できる挙動（初期状態、トークンの検証、停止中の停止、キャンセル、停止中のサーバー一覧・コマンドの登録）のみをテストしている。
- `SlashCommandPropertiesFactory`（コマンド定義から Discord.Net の登録用の型への変換）は、Discord と通信しないためテストしている。
- `SocketIncomingMessage` / `SocketSlashCommandContext` / `SocketAutocompleteContext` と、`DiscordBotClient` の接続後の挙動（受信イベント・状態遷移・送信・コマンドの登録・サーバー一覧）は、Discord.Net の型を生成できないためユニットテストの対象外。実環境での動作確認で確認する。

### スラッシュコマンドに関する補足（実環境で確認済み）

- `bot` のスコープだけで招待したボットでも、ギルドコマンドを登録できた（現在の Discord では `bot` に `applications.commands` が含まれる）。登録の権限がない場合（HTTP 403）は、招待のし直しを案内するエラーにする。
- オートコンプリート・コマンドの受信、引数の型（文字列・整数は `long`・真偽値）、遅延応答から 4 秒後の結果への差し替え、全員に見える追加のメッセージを確認した。
- 未確認: スレッドの中での実行（親チャンネルの取得）、メッセージの発言者のロールの取得（利用側のアプリへの組み込み後に確認する）。

## 今後の候補

- 応答のストリーミング表示のための、送信済みメッセージの編集
