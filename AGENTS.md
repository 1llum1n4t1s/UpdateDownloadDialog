# AGENTS.md

This file provides guidance to Codex when working in this repository.

## このリポジトリの概要

Avalonia 12 上で動く **Velopack 自動更新ダイアログ** の再利用可能 NuGet パッケージ。利用者向けドキュメント（インストール・使い方・オプション一覧）は [README.md](README.md)、現在の構造・責務・不変条件は [DESIGN.md](DESIGN.md) を正とする。本ファイルは開発者・Codex などのコーディングエージェント向けに、必須コマンドと変更時の規約を記す。

## ビルド / 実行コマンド

```powershell
# ソリューション全体ビルド（ライブラリ + DemoApp + 回帰テスト）
dotnet build VelopackUpdateDialog.Avalonia.slnx -c Release

# 回帰テスト（xUnit v3 + Avalonia.Headless。ダウンロード終了・適用開始・Window close の競合、終了後 callback、ShowAsync の Window 経路、ApplyOptions）
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release

# 1件・1クラスだけ実行（xUnit v3 のフィルター。ワイルドカード可）
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release -- --filter-method "*ACloseThatWinsBeforeApplyStarts_NeverCallsApply"
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release -- --filter-class "VelopackUpdateDialog.ApplyOptionsTests"

# 実行順のシャッフル（環境変数 REGRESSION_TESTS_SEED の整数を種に、コレクションとテストの順を入れ替える。未設定なら既定の順）
$env:REGRESSION_TESTS_SEED = '12345'; dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release

# DemoApp を起動して各状態のダイアログを目視確認
dotnet run --project samples/DemoApp/DemoApp.csproj

# NuGet パッケージ生成（artifacts/ に .nupkg + .snupkg が出力される）
dotnet pack src/VelopackUpdateDialog.Avalonia/VelopackUpdateDialog.Avalonia.csproj -c Release

# NuGet へ公開は main のコミットに付けた軽量タグ vx.y.z の push で Trusted Publishing workflow が起動する（やり直しは既存タグを --ref に指定）
gh workflow run publish.yml --ref vx.y.z
```

- **.NET SDK の選択基準は [global.json](global.json) の `11.0.100` で、`latestFeature` ロールフォワードを許可**する。TFM は `net11.0`。
- 競合とタスク寿命は回帰テストを実行し、表示・操作は DemoApp の目視（`OnShowAvailable` 等のボタンで各 `UpdateState` を再現）で確認する。
- **`dotnet test` は `global.json` の `test.runner = Microsoft.Testing.Platform` で動く**（.NET 10 SDK 以降は xUnit v3 を VSTest で走らせられないため）。プロジェクトは `--project` で指定し、フィルターは `--` の後ろに `--filter-method` / `--filter-class` などを渡す。xUnit は `xunit.v3` 3.2.2 に固定している（`Avalonia.Headless.XUnit` 12.2.1 が 3.2.x の内部 API に依存し、4.x では探索時に MissingMethodException になる）。Avalonia を使うテストは `[AvaloniaFact]` にして `[Collection(AvaloniaWindowCollection.Name)]` で直列化する。バグの固定テストと、正しい挙動を表す `[Fact(Skip = "bug: …")]` を対にする。
- `TreatWarningsAsErrors=true` + `EnforceCodeStyleInBuild=true`（[Directory.Build.props](Directory.Build.props)）のため、警告とエラーレベルのコードスタイル違反はビルドを失敗させる。[.editorconfig](.editorconfig) のスタイル（file-scoped namespace / using は namespace 外 / `var` は型が自明なときのみ / private フィールドは `_camelCase` / 中括弧必須）に従う。

## 最重要の非自明ポイント

### PackageId と namespace がずれている
- NuGet **PackageId** = `VelopackUpdateDialog.Avalonia`
- C# **RootNamespace / AssemblyName / 全 namespace** = `VelopackUpdateDialog`（`.Avalonia` 接尾辞なし）

将来の WPF/WinForms 派生との namespace 共有を見越した意図的な設計。新規ファイルの namespace は必ず `VelopackUpdateDialog` にする。XAML 側は `xmlns:upd="using:VelopackUpdateDialog"`。

### バージョン番号は触らない
`<Version>` は [Directory.Build.props](Directory.Build.props) で一元管理。コード修正のついでに勝手に上げない。バージョン更新が必要なら `/vava` ワークフローを提案する（グローバル AGENTS.md の方針）。

## 設計変更時の規約

実装着手前に [DESIGN.md](DESIGN.md) の該当節を読み、責務の境界と不変条件を維持する。公開レイヤー、状態遷移、自動・手動チェック、スレッド・キャンセル所有権、Window 外観、ホストとのイベント境界を変更した場合は、実装と同じ変更内で DESIGN.md を現在形へ更新する。

- `UpdateState` または派生表示プロパティを変更するときは、`OnStateChanged` の通知と `UpdateDialogView.axaml` の表示パネルを同時に照合する。
- 非同期更新処理を変更するときは、UI スレッドへの dispatch とダウンロード CTS の所有・破棄位置を照合する。
- 公開 API や利用方法を変更したときは、利用者向けの [README.md](README.md) も同時に更新する。

## CI / リリース

[.github/workflows/publish.yml](.github/workflows/publish.yml): main のコミットに付けた軽量タグ `vX.Y.Z` の push（または既存タグを `--ref` に指定した手動 dispatch）で、タグ・祖先・版の検証 → build → 回帰テスト → pack → NuGet.org Trusted Publishing で公開。release ブランチと GitHub Release は使わず、配信タグは `/vava` が作成する。publish.yml は第三者 Action を使わず、checkout・.NET 導入（SHA pin した公式インストーラーの SHA-256 照合）・NuGet OIDC 認証をインライン pwsh で行う。固定 SHA は detached HEAD で checkout するため、nuspec の repository branch は空であることを照合する。他の workflow の Action は SHA pin、権限は `contents: read` と `id-token: write` に限定し、長期 API キーは保存しない。公開前の成果物照合と配布の境界は [DESIGN.md](DESIGN.md#ビルド・検証・配布の境界) を参照する。workflow やパッケージ構成を変更するときは、配信タグ名・版・ソース情報・同梱ファイル・依存関係の照合と、送信直前のハッシュ再照合を維持する。既存版の重複公開は失敗として扱い、`--skip-duplicate` で隠さない。

[.github/dependabot.yml](.github/dependabot.yml) は GitHub Actions、`global.json` の .NET SDK、全3プロジェクトの NuGet 依存を監視する。プロジェクトの追加・移動時は監視ディレクトリも同時に更新し、Avalonia 系はライブラリと DemoApp で同一バージョンを保つ。

## ディレクトリ早見

| パス | 役割 |
|---|---|
| `src/VelopackUpdateDialog.Avalonia/` | ライブラリ本体（`Models/` `ViewModels/` `Controls/` `Windows/` `Themes/` `Util/`） |
| `samples/DemoApp/` | 各状態を再現する目視確認用 Avalonia アプリ |
| `tests/VelopackUpdateDialog.Avalonia.RegressionTests/` | xUnit v3 + Avalonia.Headless の回帰テスト（ダウンロード・適用・終了順序の決定的な再現、ShowAsync の Window 経路、ApplyOptions） |
| `DESIGN.md` | 現在の構造、責務、データフロー、不変条件、設計判断の正本 |
| `Directory.Build.props` | バージョン・パッケージメタデータ・共通ビルド設定の一元管理 |
| `artifacts/` | `dotnet pack` 出力先 |
| `icon/` | パッケージアイコン（存在時のみ条件付きで同梱） |
