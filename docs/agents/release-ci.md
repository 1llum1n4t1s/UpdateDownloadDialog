# CI・リリース・依存監視

## 公開

[.github/workflows/publish.yml](../../.github/workflows/publish.yml): main のコミットに付けた軽量タグ `vX.Y.Z` の push（または既存タグを `--ref` に指定した手動 dispatch）で、タグ・祖先・版の検証 → build → 回帰テスト → pack → NuGet.org Trusted Publishing で公開する。やり直しは `gh workflow run publish.yml --ref vx.y.z`。

- release ブランチと GitHub Release は使わない。配信タグは `/vava` が作成する。
- 第三者 Action を使わず、checkout・.NET 導入（SHA pin した公式インストーラーの SHA-256 照合）・NuGet OIDC 認証をインライン pwsh で行う。
- 固定 SHA は detached HEAD で checkout するため、nuspec の repository branch は空であることを照合する。
- 権限は `contents: read` と `id-token: write` に限定し、長期 API キーは保存しない。他の workflow で使う Action は SHA pin する。
- 公開前の成果物照合と配布の境界は [DESIGN.md](../../DESIGN.md#ビルド・検証・配布の境界) を参照する。
- workflow やパッケージ構成を変更するときは、配信タグ名・版・ソース情報・同梱ファイル・依存関係の照合と、送信直前のハッシュ再照合を維持する。
- 既存版の重複公開は失敗として扱い、`--skip-duplicate` で隠さない。

## パッケージ生成

`dotnet pack src/VelopackUpdateDialog.Avalonia/VelopackUpdateDialog.Avalonia.csproj -c Release` で `artifacts/` に .nupkg と .snupkg が出る。`icon/` は存在時のみ同梱される。

## Dependabot

[.github/dependabot.yml](../../.github/dependabot.yml) は GitHub Actions、`global.json` の .NET SDK、全3プロジェクトの NuGet 依存を監視する。プロジェクトの追加・移動時は監視ディレクトリも同時に更新し、Avalonia 系はライブラリと DemoApp で同一バージョンを保つ。

[dependabot-auto-merge.yml](../../.github/workflows/dependabot-auto-merge.yml) は、`Dependency validation` の完了などを契機に既定ブランチ上で動き、CI に成功した Dependabot PR をマージする。変更時は次を維持する。

- `pull_request_target` を起動条件にせず、PR のコードを実行しない（書き込み権限を持つ workflow で未検証のコードを動かさないため）。
- `patches/` 配下の変更と、`package.json` の依存の固定・差し替え定義（`overrides`・`resolutions`・`patchedDependencies`、pnpm の同等項目）、`trustedDependencies`、`workspaces` の変更は、自動マージせず手動確認にする（依存の中身やインストール時の挙動が変わりうるため）。`package.json` を読めない場合も保留する。
- 判定ジョブは読み取り権限だけとし、書き込み権限はマージと、マージ後の workflow 起動のジョブに限る。
- `GITHUB_TOKEN` によるマージでは push トリガーの CI が起動しない。マージ後に既定ブランチで動かす workflow は `post_merge_workflows` に列挙し、対象側に `workflow_dispatch` を持たせる（現在は空）。
