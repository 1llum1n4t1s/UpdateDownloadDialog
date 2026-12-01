# DESIGN.md

この文書は、現在の実装から確認できる `VelopackUpdateDialog.Avalonia` の設計正本である。利用者向けの導入・使い方・設定は [README.md](README.md)、開発時のコマンドと変更規約は [AGENTS.md](AGENTS.md) を参照する。

## 目的と範囲

このリポジトリは、Avalonia 12 / `net11.0` のホストアプリへ Velopack の更新確認 UI と更新実行フローを組み込む NuGet パッケージを提供する。ホストは完成形の Window、任意 Window に埋め込む UserControl、状態機械だけを持つ ViewModel のいずれかを選べる。

パッケージが担当するのは、更新確認、状態表示、ダウンロード、適用と再起動の指示、最終結果の通知である。更新元と `UpdateManager` の構成、無視バージョンの永続化、エラーの外部送信、Velopack によるアプリのパッケージ化と署名はホスト側の責務である。

## 主要コンポーネントと境界

| コンポーネント | 責務 | 境界 |
|---|---|---|
| `UpdateDialogWindow` | `ShowAsync` の入口、自動・手動チェック時の表示判断、Window 設定、閉じる処理、最終結果の返却 | 更新ロジックは `UpdateDialogViewModel`、本文 UI は `UpdateDialogView` に委譲する |
| `UpdateDialogView` | 状態別 XAML、ダウンロード・無視・閉じる操作、`CloseRequested` の通知 | Window を直接所有しない。ホストが `TryOnClosing` で close を確定し、`WaitForDownloadCompletionAsync` で処理完了を待つ |
| `UpdateDialogViewModel` | `UpdateState` 状態機械、Velopack 呼び出し、進捗、エラー、`UpdateOutcome` の確定 | Window の生成・表示とホスト固有の永続化を行わない。手動・自動による表示差は Window 側が担い、更新確認の状態遷移自体は同じ |
| `UpdateDialogOptions` / `IUpdateDialogStrings` | 配色、文字列、Window 外観、無視・エラー・ログ通知などの公開カスタマイズ契約 | 永続化先やログ送信先は持たず、イベントでホストへ返す |
| `Models/` | 状態、結果、Window モード、内部既定値の型定義 | UI と Velopack の処理を持たない |
| `Themes/` / `AcrylicFallbackHelper` | 共通スタイルと Custom chrome の背景切替 | System chrome ではソリッド背景を使い、RDP・透明効果無効・acrylic 非許可時も不透明背景へフォールバックする。acrylic 非許可時は OS 状態を照会せず、RDP 時は透明効果のレジストリを照会しない |
| `samples/DemoApp` | 各状態、テーマ、Window モード、文字列差し替えの目視確認 | 配布パッケージには含まれない |
| `tests/VelopackUpdateDialog.Avalonia.RegressionTests` | ダウンロード完了・適用開始・Window close の順序と終了後 callback 抑止、`ShowAsync` の Window 生成後の経路、`ApplyOptions` の回帰確認（xUnit v3 + Avalonia.Headless） | 実際の更新適用やネットワークは行わず、`UpdateManager` の fake と internal のテスト境界から決定的に競合を再現する。Window は Headless プラットフォームで生成する。Window を扱うテストは同じ collection で直列化し、ViewModel だけのテストはクラス単位で並列に動く |

外部依存の境界は次のとおり。

- Velopack の `UpdateManager` が更新情報、ダウンロード、適用と再起動を担う。
- CommunityToolkit.Mvvm が状態通知を生成し、Avalonia の compiled binding が XAML へ反映する。
- ライブラリ自身はログを出力せず、特定のロガー実装にも依存しない。状態遷移、警告、失敗は `LogEmitted` から構造化した項目としてホストへ返し、失敗は `ErrorOccurred` と `UpdateDialogResult` からも観測できる。未購読時はログ項目を生成せず、購読者の列挙でも配列を生成しない。

## データフロー

### 手動チェック

1. ホストが `UpdateDialogWindow.ShowAsync(..., manualCheck: true)` を呼ぶ。
2. Window と ViewModel を生成し、Window の表示処理と並行して更新確認を開始する。更新確認タスクは追跡し、Window の寿命トークンと呼び出し元トークンを結合する。
3. ViewModel が `Checking` から `Available`、`UpToDate`、`Failed` のいずれかへ遷移する。
4. `UpdateDialogView` の compiled binding が対応パネルを表示する。
5. ユーザー操作と Window の閉じ処理から `FinalOutcome` を確定し、`UpdateDialogResult` を返す。

### 自動チェック

1. ホストが `ShowAsync(..., manualCheck: false)` を呼ぶ。
2. Window を生成する前に `CheckAsync` を完了させる。インストール済みアプリで更新確認を開始した後は、呼び出し元トークンのキャンセルを `WaitAsync` で待機へ即時反映する。
3. `SuppressUpToDateOnAutoCheck=true` の最新版、無視タグ一致、失敗では Window を表示せず、それぞれ `UpToDate`、`Ignored`、`Failed` を返す。
4. それ以外は Window を生成し、更新があれば `Available`、最新版の抑止が無効なら `UpToDate` 状態を提示する。

### ダウンロードと適用

1. `Available` 状態でダウンロード操作を受けると `Downloading` へ遷移し、バックグラウンドタスクを開始する。
2. Velopack の進捗 callback を `Dispatcher.UIThread.Post` で UI スレッドへ戻す。
3. ダウンロード完了時は、Window close と同じ同期 gate でキャンセルを再確認して適用開始を確定し、勝った側だけを進める。適用開始後は Window close を拒否する。
4. close または破棄が先なら以後の進捗・状態・結果・エラー callback を抑止し、`ShowAsync` はダウンロードタスクの完了を待ってから結果を返す。
5. ダウンロード用 `CancellationTokenSource` はタスク完了後、同期 gate 内の `finally` で参照を外して破棄する。

## 状態と結果

状態遷移の中核は次のとおり。

```text
Idle -> Checking
Checking -> Available | UpToDate | Failed
Available -> Downloading
Downloading -> 適用・再起動 | Available（キャンセル） | Failed
```

`Idle` は専用パネルを持たず、`IsPreparing` により `Checking` と同じ表示へフォールバックする。終了結果は状態とは別の `UpdateOutcome` で表し、更新、最新版、無視、キャンセル、失敗、単純なクローズをホストが区別できる。

## 重要な不変条件

- NuGet PackageId は `VelopackUpdateDialog.Avalonia`、AssemblyName・RootNamespace・公開 namespace は `VelopackUpdateDialog` とする。
- Window → View → ViewModel の依存方向を保ち、更新ロジックは ViewModel に集約する。
- すべての `UpdateState` は表示可能なパネルへ対応する。`OnStateChanged` が派生表示プロパティの変更を通知する。派生プロパティの通知引数は名前ごとに共有し、通知順を維持する。状態・表示の変更時の照合手順は [AGENTS.md](AGENTS.md#設計変更時の規約) を参照する。
- アイコン・複合コンテンツの操作ボタンには、表示文言と同じ `Strings` の値をアクセシビリティ名として明示する。
- 更新確認の再入防止は `_checkInFlight` で行う。呼び出し元トークンによる確認キャンセル時は `FinalOutcome` を `Cancelled` にし、Window が閉じるまで `Checking` 表示を維持する。
- 公開 ViewModel の再利用時は、新しい確認・ダウンロードの開始時と `Available` / `UpToDate` の確定時に、過去の `FinalOutcome` / `FinalError` / `ErrorMessage` をリセットする。現在の close 結果と進行中判定へ過去操作の終端情報を持ち越さない。
- ダウンロード由来の Dispatcher callback は操作世代 ID を持つ。新しい確認・`Available` / `UpToDate`・ダウンロードへ進んだ時点で世代を更新し、遅延した旧世代の進捗・成功・失敗を反映しない。
- Window / View からの ViewModel 呼び出し、および ViewModel 直接利用時の公開状態変更 API は UI スレッドから呼ぶ。内部のバックグラウンド処理から UI に bind される `DownloadProgress`、`State`、`ErrorMessage` を更新するときは UI スレッドへ戻す。close と競合する `FinalOutcome` / `FinalError`、ダウンロード CTS、タスク参照は同期 gate 内で先に確定する。
- `CancelDownload` と `Dispose` は走行中 CTS のキャンセルだけを行い、破棄はダウンロードタスク側の `finally` に任せる。
- ダウンロード完了後の適用開始と Window close は同じ同期 gate で順序を確定する。close が先なら適用せず、適用開始が先なら close を拒否する。
- 適用成功・失敗の最終結果は UI callback より先に同期 gate 内で確定する。Dispatcher の反映が遅延しても close は終端結果を `Cancelled` へ上書きせず、適用処理が戻った場合は `UpToDate` へ遷移して `Downloading` 表示を残さない。
- Window close または ViewModel の破棄後は、更新確認・ダウンロード由来の進捗、状態、結果、`ErrorOccurred`、`LogEmitted` を更新・通知しない。状態反映と寿命判定は同じ同期 gate 内で行い、`ShowAsync` は所有するバックグラウンド処理を完了まで待つ。
- インストール済みアプリでの更新確認の呼び出し元キャンセルは `Cancelled`、確認中の Window をユーザーが閉じた場合は `Closed` とする。`UpdateManager.IsInstalled == false` の開発実行では、通信もトークン確認も行わず `UpToDate` とする。Window を閉じる際は寿命トークンで待機を終了し、追跡タスクの完了後に結果を返すため、閉じた後に状態や `ErrorOccurred` を更新しない。
- 現在参照する Velopack の `CheckForUpdatesAsync` は `CancellationToken` を受け取らないため、キャンセルできるのは待機だけであり、内部通信は完了まで継続し得る。切り離されたタスクは例外が未観測にならないよう完了まで観測し、結果を状態へ反映しない。
- 更新確認またはダウンロードの `OperationCanceledException` は、対応する呼び出し元トークンが要求済みの場合だけキャンセルとして扱う。HTTP タイムアウトなどトークン由来でない失敗は `Failed` とする。
- 自動チェックの失敗は Window を表示せず、`LogEmitted`、`ErrorOccurred`、`UpdateDialogResult.Error` から観測可能にする。`SetFailed` による同一失敗のイベント通知は各経路 1 回に保つ。
- `LogEmitted` は状態変更などを行ったスレッドで同期通知する。購読ハンドラが失敗しても更新フローと他の購読者を止めず、ライブラリ側から代替出力もしない。
- URL から `UpdateManager` を作る便利コンストラクタは絶対 HTTPS URL かつ `github.com` に限定する。その他の更新元は、ホストが構成した `UpdateManager` を注入する。
- Custom chrome は acrylic と不透明背景の両方を持ち、実行環境に応じて一方だけを表示する。System chrome は OS フレームとソリッド背景を使う。
- Resizable の既定幅と推奨最小幅は、500px のダウンロード進捗バーと左右余白を収める 540px とする。

## 採用済みの設計判断

| 判断 | 理由 | トレードオフ |
|---|---|---|
| Window / View / ViewModel の 3 レイヤーを公開 | ホストの UI 所有範囲に合わせて再利用単位を選べる | 公開 API と保守対象が増える |
| 状態機械を ViewModel に集約 | Window と View を薄くし、同じロジックを独自 UI からも利用できる | 状態追加時は派生 binding と XAML の同時更新が必要になる |
| 自動チェックを先行実行 | 更新が不要・無視・失敗のときに起動時ポップアップを出さない | fire-and-forget ではホストがイベントまたはログを設定しないと失敗を見落としやすい |
| ダウンロードを追跡可能なバックグラウンドタスクとして実行 | UI を応答可能なまま維持しつつ、Window 終了時に完了を join して遅延 callback を残さない | UI スレッドへの dispatch、同期 gate、CTS とタスクの所有権管理が必要になる |
| 永続化をイベント境界に限定 | ライブラリをホストの設定基盤や OS ストレージへ依存させない | 無視バージョンの保存はホストが実装する必要がある |
| PackageId と namespace を分離 | 将来の UI 派生パッケージ間で利用コードの namespace を共有できる | パッケージ名から namespace を推測できないため README で明示が必要になる |
| System / Custom chrome を選択可能にする | OS 標準操作と独自外観のどちらも利用できる | Window 設定と背景フォールバックの分岐が増える |

## ビルド・検証・配布の境界

`VelopackUpdateDialog.Avalonia.slnx` は配布ライブラリ、DemoApp、xUnit v3 の回帰テストから成る。回帰テストは `global.json` の `test.runner` で Microsoft.Testing.Platform を選び、`dotnet test --project` で実行する。テスト系パッケージは回帰テストプロジェクトだけが参照し、配布ライブラリの依存へ混ざらない。ローカルのビルド・回帰テスト・目視確認の手順は [AGENTS.md](AGENTS.md#ビルド--実行コマンド) を参照する。

パッケージメタデータと製品バージョンは `Directory.Build.props` に集約され、pack 出力は `artifacts/` に置かれる。main のコミットに付けた軽量タグ `vX.Y.Z` の push または手動実行で GitHub Actions が、先頭でタグであること・厳密な形・軽量タグが実行 commit を指すこと・既定ブランチの祖先であること・`Directory.Build.props` の版との一致を検査し、配布ライブラリと回帰テストをまとめて build し、その成果物で回帰テストと pack を行う。workflow は第三者 Action に依存せず、固定 SHA の commit を checkout し（detached HEAD のため SourceLink は branch を nuspec へ記録しない）、SHA-256 を照合した公式インストーラーで .NET を導入する。NuGet.org Trusted Publishing では GitHub OIDC トークンから取得した短期資格情報だけを使って公開する。CI は DemoApp の build と目視確認を行わない。公開の成立条件は次のとおりで、照合に失敗した成果物は送信しない。

- ref は軽量タグ `v<Version>` と一致し、`artifacts/` に対象版の `.nupkg` と `.snupkg` が各1件存在する。
- 両成果物の nuspec で PackageId・版・リポジトリ URL・commit と（branch が空であること） `net11.0` の公開依存関係をソースに照合する。`PrivateAssets=all` の参照は公開依存関係に含めない。
- 通常パッケージには README・LICENSE・DLL・XML ドキュメント、シンボルパッケージには PDB を要求し、アイコンは元ファイルが存在する場合だけ要求する。公開前の成果物にパッケージ署名が含まれていないことも確認する。
- 成果物全体と各 ZIP エントリの SHA256 をログへ残し、送信直前に両成果物全体のハッシュを再照合する。これにより、照合した成果物と送信対象の一致を確認する。重複版も公開失敗として扱う。
