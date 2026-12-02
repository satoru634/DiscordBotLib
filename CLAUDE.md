# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## プロジェクト概要

Discord ボット用の共通ライブラリ。[Discord.Net](https://github.com/discord-net/Discord.Net) をラップし、ボットの接続・切断・状態通知、応答対象メッセージの判定と本文の加工、応答の送信（返信・分割送信・入力中表示）を提供する。

**Discord 関連のクラスのみ** を置く。LLM（Ollama など）や UI（WPF など）に関するコードは置かない。

主な利用先は `DiscordLLMChatBot`（WPF アプリ）で、同リポジトリに Git submodule（`DiscordBotLib/`）として取り込まれている。機能仕様は利用側リポジトリの `.claude/specification.md` に定められており、本ライブラリの各クラスのコメントにある「仕様 x.x」はその章番号を指す。

## 詳細ドキュメント

タスク開始前に、関連するドキュメントを確認すること。

- 実装状況: @.claude/implementation_status.md
- 技術スタック・設計: @.claude/tech_stack.md
- ディレクトリ構成: @.claude/directory_structure.md
- クラス関係図（Mermaid。クラスの依存関係と主なメンバー）: `.claude/class_diagram.md`

クラス関係図は分量が多いため、常には読み込まない（`@` を付けていない）。クラスの役割や依存関係を調べるときに読むこと。

## ビルド・テスト

```powershell
# ビルド（ライブラリ・テストプロジェクト）
dotnet build DiscordBotLib.sln

# ユニットテスト実行（xUnit v3）
dotnet test DiscordBotLib.sln
# 単一テストのみ実行する場合
dotnet test DiscordBotLib.sln --filter "FullyQualifiedName~MessageSplitterTests"
```

環境によっては `dotnet test` が xunit.v3 のテストを検出できないことがある（既知の環境依存事象）。その場合は `DiscordBotLibTests/bin/Debug/net8.0/DiscordBotLibTests.exe` を直接実行する（xunit.v3 の in-process ランナー）ことでテスト結果を確認できる。

## 開発ルール

- ファイルの変更や追加を行う前に、作業ブランチを切ること。
- クラスを追加・変更したら、対応するユニットテストを追加すること（テストフレームワーク: xUnit v3、配置先: `DiscordBotLibTests/<同じ名前空間>/`）。
- ユニットテストがパスするまで次の実装に進まないこと。
- 指示があるまでコミットしないこと。
- ファイルやディレクトリ構成を変更した場合は、CLAUDE.md および `.claude` 配下に記載の該当箇所も変更する。
- 主な機能・公開 API の使い方・動作環境を変えた場合は、`README.md`（日本語）と `README.en.md`（英語）の両方を更新する。
- クラスを追加・削除した場合や、クラスの役割・依存関係・主なメンバーを変えた場合は、`.claude/class_diagram.md` も更新する。利用側リポジトリの `.claude/class_overview.md`・`.claude/class_diagram.md` にも本ライブラリのクラスを載せているため、利用側にも反映する。
- プルリクマージ後は、作業ブランチをローカル・リモート共に削除し、master ブランチを最新にする。利用側リポジトリの submodule 参照も更新する。

## コーディング規約

- 非同期メソッドは必ず `async`/`await` を使用（`Task.Result` / `.Wait()` 禁止）
- nullable 有効化済み（`Nullable` / `ImplicitUsings` 有効）
- 公開 API には日本語の XML ドキュメントコメントを付ける（`GenerateDocumentationFile` 有効）
- Discord.Net 由来の例外は、外部に公開する前に `DiscordBotException` に包む（`InnerException` に元の例外を格納する）。ただし `OperationCanceledException` はそのまま送出する
- Discord.Net の型は、できるだけ公開 API に出さない（利用側は `IDiscordBotClient` / `IIncomingMessage` を通して利用し、テストではフェイクに差し替えられるようにする）
- Discord.Net に依存しない判定・加工処理は `Helpers/` の静的クラスに切り出し、ユニットテストで網羅する
- ボットトークンをログや例外メッセージに含めない
- 例外メッセージなど利用者の目に触れる文言は、コードに直接書かず `Resources/Strings.resx`（日本語、既定）と `Resources/Strings.en.resx`（英語）の両方に追加し、`LibStrings.Get(キー, カルチャ)` で取得する。カルチャは利用側から渡された値（`DiscordBotClient.Culture` など）を使う
