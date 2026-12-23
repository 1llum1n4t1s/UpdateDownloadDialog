# DESIGN.md

`VelopackUpdateDialog.Avalonia` の設計正本。導入・使い方は [README.md](README.md)、開発コマンドと変更規約は [AGENTS.md](AGENTS.md) を参照する。詳細は `docs/design/` に分割している。

## 目的と範囲

Avalonia 12 / `net11.0` のホストアプリへ Velopack の更新確認 UI と更新実行フローを組み込む NuGet パッケージ。ホストは完成形の Window、埋め込み用 UserControl、状態機械だけの ViewModel から選べる。

担当は更新確認、状態表示、ダウンロード、適用と再起動の指示、最終結果の通知。`UpdateManager` の構成、無視バージョンの永続化、エラーの外部送信、アプリのパッケージ化と署名はホストの責務。

## 主要部品と責務

- `UpdateDialogWindow`: `ShowAsync` の入口、表示判断、閉じる処理、結果返却。
- `UpdateDialogView`: 状態別 XAML と操作。Window を所有しない。
- `UpdateDialogViewModel`: `UpdateState` 状態機械、Velopack 呼び出し、`UpdateOutcome` の確定。
- `UpdateDialogOptions` / `IUpdateDialogStrings`: 文字列と振る舞いの公開カスタマイズ契約。永続化・ログ送信はイベントでホストへ返す。

依存方向は Window → View → ViewModel で、更新ロジックは ViewModel に集約する。各部品の境界、DemoApp、回帰テスト、外部依存は [components.md](docs/design/components.md) を参照する。

## データフロー

手動チェックは Window 表示と並行して確認し、自動チェックは Window 生成前に確認して、不要・無視・失敗では表示しない。ダウンロードは追跡可能なバックグラウンドタスクで行い、進捗は UI スレッドへ戻す。詳細は [data-flow.md](docs/design/data-flow.md) を参照する。

## 重要な不変条件

- PackageId は `VelopackUpdateDialog.Avalonia`、AssemblyName・RootNamespace・公開 namespace は `VelopackUpdateDialog`。
- すべての `UpdateState` は表示パネルに対応し、終了結果は状態とは別の `UpdateOutcome` で表す。確認の再入防止・再利用時のリセット・操作世代・キャンセルの意味は [state-machine.md](docs/design/state-machine.md) を参照する。
- 適用開始と Window close は同じ同期 gate で順序を確定し、close または破棄の後は callback で状態・結果・イベントを更新しない。`ShowAsync` は所有する処理の完了を待つ。詳細は [threading-cancellation.md](docs/design/threading-cancellation.md) を参照する。
- 外観はライブラリ側で固定し、ホストからは文字列と振る舞いだけを変えられる。背景は acrylic と不透明を環境に応じて切り替える。外観の詳細とアクセシビリティは [window-appearance.md](docs/design/window-appearance.md) を参照する。
- URL から作る `UpdateManager` は絶対 HTTPS かつ `github.com` に限る。他はホストが注入する。

## 採用した設計判断

3 レイヤー公開、状態機械の ViewModel 集約、自動チェックの先行実行、ダウンロードの追跡タスク化、永続化のイベント境界、PackageId と namespace の分離、外観の固定。理由とトレードオフは [design-decisions.md](docs/design/design-decisions.md) を参照する。

## ビルド・検証・配布の境界

回帰テストは xUnit v3 + Avalonia.Headless で、Microsoft.Testing.Platform 経由で実行する。配布は軽量タグ `vX.Y.Z` の push で `publish.yml` が検査・build・テスト・pack を行い、NuGet.org Trusted Publishing で公開する。成果物は nuspec・同梱ファイル・ハッシュを照合し、失敗したものは送信しない。詳細は [build-release-boundary.md](docs/design/build-release-boundary.md) を参照する。
