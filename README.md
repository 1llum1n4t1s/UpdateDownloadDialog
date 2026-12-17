# VelopackUpdateDialog.Avalonia

Avalonia 12 で動く **Velopack 自動更新ダイアログ**。`Window` / `UserControl` / `ViewModel` の 3 段提供で、ホストの設計に合わせて組み込める。

## インストール

```bash
dotnet add package VelopackUpdateDialog.Avalonia
```

依存: `Avalonia 12.2.1+`, `CommunityToolkit.Mvvm 8.4.2+`, `Velopack 1.2.161+`, TFM `net11.0`。

> PackageId は `VelopackUpdateDialog.Avalonia`、C# namespace は `VelopackUpdateDialog`（`.Avalonia` なし）。将来の WPF/WinForms 派生との namespace 共有を見越した設計。

## 使い方

```csharp
using Velopack;
using Velopack.Sources;
using VelopackUpdateDialog;

var mgr = new UpdateManager(new GithubSource("https://github.com/owner/repo", string.Empty, false));
await UpdateDialogWindow.ShowAsync(parentWindow, mgr, manualCheck: true);
```

起動時のサイレント確認は `manualCheck: false`（既定）。最新版・無視対象・確認失敗では Window を出さず結果だけを返す。

### オプション

```csharp
var options = new UpdateDialogOptions
{
    Strings = new MyJapaneseStrings(),      // IUpdateDialogStrings 実装（例: samples/DemoApp/MainWindow.axaml.cs）
    ResizeMode = WindowResizeMode.Fixed,    // 既定。可変は Resizable + InitialSize / MinSize / MaxSize
    ChromeMode = WindowChromeMode.Custom,   // OS フレームなら System
    AccentBrush = Brushes.DodgerBlue,       // バージョンバッジの色（操作ボタンには反映しない）
    AllowCloseDuringDownload = true,
    SuppressUpToDateOnAutoCheck = true,     // false なら最新版でも表示
    IgnoredTagName = Preferences.IgnoreUpdateTag,   // 自動チェック時、このタグの更新を無視
};
// VersionIgnored は View/ViewModel 層でホストが IgnoreCurrentAvailable() を呼んだときだけ発火する（ShowAsync では発火しない）
options.ErrorOccurred += ex => HandleUpdateFailure(ex);

var result = await UpdateDialogWindow.ShowAsync(parentWindow, mgr, options, manualCheck: true);
// result.Outcome: Updated / UpToDate / Ignored / Cancelled / Failed (result.Error) / Closed
```

## レイヤー別の提供

1. **`UpdateDialogWindow`**: タイトルバー込みの完成形。`ShowAsync` で使う。
2. **`UpdateDialogView : UserControl`**: 任意の Window に貼り付ける。
3. **`UpdateDialogViewModel`**: 状態機械と Velopack 呼び出しだけを使い、UI は自前。`new UpdateDialogViewModel("https://github.com/owner/repo")` も可。`State` の変更を購読して UI を更新し、`await vm.CheckAsync()` で開始する。

```xml
<Window xmlns:upd="using:VelopackUpdateDialog">
    <upd:UpdateDialogView x:Name="UpdateView"/>
</Window>
```

```csharp
var vm = new UpdateDialogViewModel(updateManager, options);
UpdateView.DataContext = vm;
UpdateView.CloseRequested += (_, _) => Close();
Closing += (_, e) => e.Cancel = !vm.TryOnClosing();   // 適用開始済み等なら close を取り消す
Closed += async (_, _) =>
{
    await vm.WaitForDownloadCompletionAsync();         // 処理の終了を待ってから破棄
    vm.Dispose();
};
await vm.CheckAsync();
```

`UpdateDialogView` は Window を所有せず、`CloseRequested` を通知する。ホストが close の方針、完了待ち、`Dispose` を所有する。`TryOnClosing()` は、適用開始済みまたは `AllowCloseDuringDownload=false` のダウンロード中に false を返す。

テーマ (Light/Dark) はホストの `Application.RequestedThemeVariant` に従う。

## 動作

状態: `Idle`・`Checking`（スピナー）→ `Available`（バッジ + 「ダウンロードしてインストール」。操作ボタンは常に 1 個で、見送りはタイトルバーの閉じるか Esc）→ `Downloading`（進捗 0-100）、または `UpToDate` / `Failed`（`ErrorOccurred` で 1 回通知）。ダウンロード完了後は `ApplyUpdatesAndRestart` を自動で呼ぶ。

| | 手動 (`manualCheck: true`) | 自動 (`false`) |
|---|---|---|
| Window | 即表示 | チェック完了まで表示しない |
| UpToDate | 「最新版です」を表示 | `SuppressUpToDateOnAutoCheck`（既定 true）なら表示せず `UpToDate` を返す |
| Available | バッジ + ボタン | `IgnoredTagName` と一致すれば表示せず `Ignored` を返す。それ以外は表示 |
| Failed | エラー詳細を表示 | 表示せず `Failed` を返す |

## 事前条件

- ホストは Velopack でパッケージ化（`vpk pack`）されていること。`UpdateManager.IsInstalled` が `false`（開発実行など）なら最新版として扱う。
- `Program.Main` 冒頭で `VelopackApp.Build().Run()` を呼ぶ。
- `ShowAsync` と ViewModel の状態変更 API は UI スレッドから呼ぶ。

## ロギング

本ライブラリは自らログを出さず、ロガーにも依存しない。状態遷移・警告・失敗は `LogEmitted` から `UpdateDialogLogEntry` として同期通知される。ハンドラの例外は更新フローに影響しない。重い転送はホスト側で非同期化する。

`UpdateDialogLogEntry` は `Level`（`UpdateDialogLogLevel`）・`Message`・`Exception` を持ち、`options.LogEmitted += entry => ...` で任意のロガーへ転送できる。

> 起動時チェックを fire-and-forget（`_ = ShowAsync(...)`）で呼ぶと失敗を見逃すため、`ErrorOccurred` か `LogEmitted` を購読すること。

## Troubleshooting

- 何も表示されない: `manualCheck: true` か、`SuppressUpToDateOnAutoCheck` や `IgnoredTagName`（更新版と一致）が原因でないか確認する。
- 新版があるのに「最新版です」: `vpk pack` 経由でインストール済みか（`IsInstalled`）、`GithubSource` の URL と `prerelease` を確認する。
- 0% から進まない: `LogEmitted` で原因を取得し、プロキシ・TLS 1.2+・`accessToken` を確認する。
- `githubRepoUrl host must be github.com`: URL 指定は `https://github.com/...` のみ。Enterprise などは `UpdateManager` 版コンストラクタを使う。

## Security

- 配布パッケージは `vpk pack --signParams`（Windows）/ `--signEntitlements`（macOS）で必ず署名する。未署名だと Release への push 権限を得た攻撃者が任意コードを実行させられる。Release の push 権限は branch protection で絞る。
- `accessToken` は `Authorization` ヘッダに送られる。平文で保存せず Credential Manager / Keychain / DPAPI などで保護する。
- 本ライブラリは `Exception` のメッセージを sanitize しない。外部テレメトリへ送るときは、ホスト側で PII / token を redact する。

詳細は [Velopack 公式ドキュメント](https://docs.velopack.io/packaging/signing) を参照。

## License

MIT
