# ビルド・検証・配布の境界

`VelopackUpdateDialog.Avalonia.slnx` は配布ライブラリ、DemoApp、xUnit v3 の回帰テストから成る。回帰テストは `global.json` の `test.runner`（Microsoft.Testing.Platform）で選び、`dotnet test --project` で実行する。テスト系パッケージ（`xunit.v3` 3.2.2、`Avalonia.Headless.XUnit`、`Avalonia.Themes.Fluent`）は回帰テストプロジェクトだけが参照し、配布ライブラリの依存へ混ざらない。手順は [AGENTS.md](../../AGENTS.md#ビルド--実行コマンド) を参照する。

パッケージメタデータと製品バージョンは `Directory.Build.props` に集約し、pack 出力は `artifacts/` に置く。main のコミットに付けた軽量タグ `vX.Y.Z` の push または手動実行で `publish.yml` が起動し、先頭でタグであること・厳密な形・軽量タグが実行 commit を指すこと・既定ブランチの祖先であること・`Directory.Build.props` の版との一致を検査する。そのうえで配布ライブラリと回帰テストをまとめて build し、その成果物で回帰テストと pack を行う。

workflow は第三者 Action に依存せず、固定 SHA の commit を detached HEAD で checkout し（SourceLink は branch を nuspec へ記録しない）、SHA-256 を照合した公式インストーラーで .NET を導入する。NuGet.org Trusted Publishing では GitHub OIDC から得た短期資格情報だけで公開する。CI は DemoApp の build と目視確認を行わない。

## 公開の成立条件

照合に失敗した成果物は送信しない。

- ref は軽量タグ `v<Version>` と一致し、`artifacts/` に対象版の `.nupkg` と `.snupkg` が各1件ある。
- 両成果物の nuspec で PackageId・版・リポジトリ URL・commit・空の branch・`net11.0` の公開依存関係をソースと照合する。`PrivateAssets=all` の参照は公開依存関係に含めない。
- 通常パッケージには README・LICENSE・DLL・XML ドキュメント、シンボルパッケージには PDB を要求し、アイコンは元ファイルがある場合だけ要求する。パッケージ署名が含まれていないことも確認する。
- 成果物全体と各 ZIP エントリの SHA256 をログへ残し、送信直前に両成果物全体のハッシュを再照合する。重複版も公開失敗として扱う。
