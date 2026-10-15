# ディレクトリ構成

```
DiscordBotLib/                              <- リポジトリルート
  DiscordBotLib.sln
  CLAUDE.md
  .claude/                                  <- Claude Code 向けドキュメント
  DiscordBotLib/                            <- クラスライブラリ（net8.0）
    DiscordBotLib.csproj
    DiscordBotException.cs                  <- 本ライブラリが送出する例外
    Helpers/                                <- Discord.Net に依存しない判定・加工処理（静的クラス）
      DisplayNameResolver.cs                <- 表示名の解決（ニックネーム → グローバル表示名 → ユーザー名）
      FatalDisconnectDetector.cs            <- 切断の原因の例外から、回復しない切断（無効なトークンの HTTP 401・切断コード）を判定
      GatewayCloseCodes.cs                  <- 回復しない Gateway 切断コードの判定
      MentionFormatter.cs                   <- 本文のメンション加工（ボットへのメンション除去、他ユーザーの表示名置換）
      MessageFilter.cs                      <- 応答対象かどうかの判定
      MessageLocation.cs                    <- ログ用の場所文字列（サーバー名#チャンネル名 / DM）
      MessageSplitter.cs                    <- 2000 文字での分割（改行優先）
    Models/
      BotConnectionState.cs                 <- 接続状態の列挙型
      BotConnectionStateChangedEventArgs.cs <- 接続状態変化のイベント引数
      IIncomingMessage.cs                   <- 応答対象の受信メッセージ（インターフェース）
      IncomingMessageEventArgs.cs           <- メッセージ受信のイベント引数
    Resources/
      Strings.resx                          <- メッセージ文言（日本語、既定）
      Strings.en.resx                       <- メッセージ文言（英語）
      LibStrings.cs                         <- 文言をカルチャ指定で取得する内部クラス
    Services/
      IDiscordBotClient.cs                  <- ボットクライアントのインターフェース
      DiscordBotClient.cs                   <- Discord.Net による実装
      SocketIncomingMessage.cs              <- IIncomingMessage の Discord.Net による実装（internal）
  DiscordBotLibTests/                       <- xUnit v3 テストプロジェクト（本体と同じ名前空間構成）
    DiscordBotLibTests.csproj
    DiscordBotExceptionTests.cs
    Helpers/
      DisplayNameResolverTests.cs / FatalDisconnectDetectorTests.cs / GatewayCloseCodesTests.cs / MentionFormatterTests.cs
      MessageFilterTests.cs / MessageLocationTests.cs / MessageSplitterTests.cs
    Models/
      BotConnectionStateChangedEventArgsTests.cs
    Resources/
      LibStringsTests.cs                    <- 日本語・英語・フォールバック、キーの一致
    Services/
      DiscordBotClientTests.cs              <- 接続を伴わない挙動のみ
```
