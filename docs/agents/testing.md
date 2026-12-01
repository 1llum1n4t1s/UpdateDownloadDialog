# テストと目視確認

## 回帰テスト

xUnit v3 + Avalonia.Headless。ダウンロード終了・適用開始・Window close の競合、終了後 callback、ShowAsync の Window 経路、ApplyOptions を扱う。

```powershell
# 1件・1クラスだけ実行（フィルターは -- の後ろ。ワイルドカード可）
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release -- --filter-method "*ACloseThatWinsBeforeApplyStarts_NeverCallsApply"
dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release -- --filter-class "VelopackUpdateDialog.ApplyOptionsTests"

# 実行順のシャッフル（REGRESSION_TESTS_SEED の整数を種に、コレクションとテストの順を入れ替える。未設定なら既定の順）
$env:REGRESSION_TESTS_SEED = '12345'; dotnet test --project tests/VelopackUpdateDialog.Avalonia.RegressionTests/VelopackUpdateDialog.Avalonia.RegressionTests.csproj -c Release
```

## 規約

- `dotnet test` は `global.json` の `test.runner = Microsoft.Testing.Platform` で動く（.NET 10 SDK 以降は xUnit v3 を VSTest で走らせられないため）。プロジェクトは `--project` で指定する。
- `xunit.v3` は 3.2.2 に固定している。`Avalonia.Headless.XUnit` 12.2.1 が 3.2.x の内部 API に依存し、4.x では探索時に MissingMethodException になる。
- Avalonia を使うテストは `[AvaloniaFact]` にして `[Collection(AvaloniaWindowCollection.Name)]` で直列化する。
- バグの固定テストと、正しい挙動を表す `[Fact(Skip = "bug: …")]` を対にする。

## 目視確認

表示・操作は DemoApp（`dotnet run --project samples/DemoApp/DemoApp.csproj`）で確認する。`OnShowAvailable` 等のボタンで各 `UpdateState` を再現できる。競合とタスク寿命は回帰テストで確認する。
