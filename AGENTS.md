# AGENTS.md

Avalonia 12 上で動く Velopack 自動更新ダイアログの再利用可能 NuGet パッケージ。利用方法は [README.md](README.md)、構造・責務・不変条件は [DESIGN.md](DESIGN.md) を正とする。本ファイルはコーディングエージェント向けの必須規則を記す。

## 必須コマンド

```powershell
dotnet build VelopackUpdateDialog.Avalonia.slnx -c Release
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release
dotnet run --project samples/DemoApp/DemoApp.csproj   # 各状態の目視確認
```

- SDK は [global.json](global.json) の `11.0.100`（`latestFeature` 許可）、TFM は `net11.0`。
- 競合とタスク寿命は回帰テスト、表示・操作は DemoApp で確認する。
- テストの絞り込み・シャッフル・規約を使う前に [docs/agents/testing.md](docs/agents/testing.md) を読む。
- コードを書く前に [docs/agents/code-style.md](docs/agents/code-style.md) を読む（警告はビルドエラー）。

## PackageId と namespace がずれている

- NuGet PackageId = `VelopackUpdateDialog.Avalonia`
- RootNamespace / AssemblyName / 全 namespace = `VelopackUpdateDialog`（`.Avalonia` なし）

新規ファイルの namespace は必ず `VelopackUpdateDialog` にする。

## バージョン番号は触らない

`<Version>` は [Directory.Build.props](Directory.Build.props) で一元管理。コード修正のついでに上げない。更新が必要なら `/vava` を提案する。

## 設計変更時の規約

実装前に [DESIGN.md](DESIGN.md) の該当節を読み、責務の境界と不変条件を維持する。公開レイヤー、状態遷移、自動・手動チェック、スレッド・キャンセル所有権、Window 外観、ホストとのイベント境界を変えたら、同じ変更内で DESIGN.md を現在形へ更新する。

- `UpdateState` または派生表示プロパティを変えるときは、`OnStateChanged` の通知と `UpdateDialogView.axaml` の表示パネルを同時に照合する。
- 非同期更新処理を変えるときは、UI スレッドへの dispatch とダウンロード CTS の所有・破棄位置を照合する。
- 公開 API や利用方法を変えたら README.md も同時に更新する。

## CI・リリース

workflow、パッケージ構成、Dependabot、公開を変更する前に [docs/agents/release-ci.md](docs/agents/release-ci.md) を読む。公開は main のタグ `vX.Y.Z` の push で起動し、配信タグは `/vava` が作成する。

## ディレクトリ

- `src/VelopackUpdateDialog.Avalonia/`: ライブラリ本体（`Models/` `ViewModels/` `Controls/` `Windows/` `Themes/` `Util/`）
- `samples/DemoApp/`: 目視確認用アプリ
- `tests/VelopackUpdateDialog.Avalonia.RegressionTests/`: 回帰テスト
- `artifacts/`: `dotnet pack` 出力先
