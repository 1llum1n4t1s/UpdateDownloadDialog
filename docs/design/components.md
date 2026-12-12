# コンポーネントと境界

| コンポーネント | 責務 | 境界 |
|---|---|---|
| `UpdateDialogWindow` | `ShowAsync` の入口、自動・手動チェック時の表示判断、Window 設定、閉じる処理、最終結果の返却 | 更新ロジックは `UpdateDialogViewModel`、本文 UI は `UpdateDialogView` に委譲する |
| `UpdateDialogView` | 状態別 XAML、ダウンロード・閉じる操作 (操作ボタンは各状態 1 個)、`CloseRequested` の通知 | Window を直接所有しない。ホストが `TryOnClosing` で close を確定し、`WaitForDownloadCompletionAsync` で処理完了を待つ |
| `UpdateDialogViewModel` | `UpdateState` 状態機械、Velopack 呼び出し、進捗、エラー、`UpdateOutcome` の確定 | Window の生成・表示とホスト固有の永続化を行わない。手動・自動による表示差は Window 側が担い、更新確認の状態遷移自体は同じ |
| `UpdateDialogOptions` / `IUpdateDialogStrings` | 配色、文字列、Window 外観、無視・エラー・ログ通知などの公開カスタマイズ契約 | 永続化先やログ送信先は持たず、イベントでホストへ返す |
| `Models/` | 状態、結果、Window モード、内部既定値の型定義 | UI と Velopack の処理を持たない |
| `Themes/` / `Util/AcrylicFallbackHelper` | 共通スタイルと Custom chrome の背景切替 | [window-appearance.md](window-appearance.md) を参照 |
| `samples/DemoApp` | 各状態、テーマ、Window モード、文字列差し替えの目視確認 | 配布パッケージには含まれない |
| `tests/VelopackUpdateDialog.Avalonia.RegressionTests` | ダウンロード完了・適用開始・Window close の順序と終了後 callback 抑止、`ShowAsync` の Window 経路、`ApplyOptions` の回帰確認（xUnit v3 + Avalonia.Headless） | ネットワークや実際の適用は行わず、`UpdateManager` の fake と internal のテスト境界で競合を決定的に再現する。Window を扱うテストは同じ collection で直列化し、ViewModel だけのテストはクラス単位で並列に動く |

## 外部依存

- Velopack の `UpdateManager`（1.2.161）が更新情報、ダウンロード、適用と再起動を担う。
- CommunityToolkit.Mvvm が状態通知を生成し、Avalonia 12.2.1 の compiled binding が XAML へ反映する。
- ライブラリ自身はログを出力せず、特定のロガーに依存しない。状態遷移、警告、失敗は `LogEmitted` から構造化した項目としてホストへ返し、失敗は `ErrorOccurred` と `UpdateDialogResult` からも観測できる。未購読時はログ項目を生成しない。`LogEmitted` は状態変更を行ったスレッドで同期通知し、購読ハンドラが失敗しても更新フローと他の購読者を止めない。
- URL から `UpdateManager` を作る便利コンストラクタは絶対 HTTPS URL かつ `github.com` に限定する。その他の更新元は、ホストが構成した `UpdateManager` を注入する。
