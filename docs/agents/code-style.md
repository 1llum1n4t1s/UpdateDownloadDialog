# コードスタイルと警告

[Directory.Build.props](../../Directory.Build.props) の `TreatWarningsAsErrors=true` と `EnforceCodeStyleInBuild=true` により、警告とエラーレベルのコードスタイル違反はビルドを失敗させる。[.editorconfig](../../.editorconfig) のスタイルに従う。

- file-scoped namespace
- using は namespace の外
- `var` は型が自明なときのみ
- private フィールドは `_camelCase`
- 中括弧必須
- XAML 側の名前空間宣言は `xmlns:upd="using:VelopackUpdateDialog"`
