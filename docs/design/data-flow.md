# データフロー

## 手動チェック

1. ホストが `UpdateDialogWindow.ShowAsync(..., manualCheck: true)` を呼ぶ。
2. Window と ViewModel を生成し、Window の表示と並行して更新確認を開始する。確認タスクは追跡し、Window の寿命トークンと呼び出し元トークンを結合する。
3. ViewModel が `Checking` から `Available`、`UpToDate`、`Failed` のいずれかへ遷移し、`UpdateDialogView` の compiled binding が対応パネルを表示する。
4. ユーザー操作と Window の閉じ処理から `FinalOutcome` を確定し、`UpdateDialogResult` を返す。

## 自動チェック

1. ホストが `ShowAsync(..., manualCheck: false)` を呼ぶ。
2. Window を生成する前に `CheckAsync` を完了させる。インストール済みアプリでは、呼び出し元トークンのキャンセルを `WaitAsync` で待機へ即時反映する。
3. `SuppressUpToDateOnAutoCheck=true` の最新版、無視タグ一致、失敗では Window を表示せず、それぞれ `UpToDate`、`Ignored`、`Failed` を返す。失敗は `LogEmitted`、`ErrorOccurred`、`UpdateDialogResult.Error` から観測でき、同一失敗のイベント通知は各経路 1 回に保つ。
4. それ以外は Window を生成し、更新があれば `Available`、最新版の抑止が無効なら `UpToDate` を提示する。

## ダウンロードと適用

1. `Available` でダウンロード操作を受けると `Downloading` へ遷移し、バックグラウンドタスクを開始する。
2. Velopack の進捗 callback を `Dispatcher.UIThread.Post` で UI スレッドへ戻す。
3. 完了時は Window close と同じ同期 gate でキャンセルを再確認して適用開始を確定し、勝った側だけを進める。適用開始後は close を拒否する。
4. close または破棄が先なら以後の進捗・状態・結果・エラー callback を抑止し、`ShowAsync` はダウンロードタスクの完了を待ってから結果を返す。
5. ダウンロード用 CTS はタスク完了後、同期 gate 内の `finally` で参照を外して破棄する。

排他と寿命の詳細は [threading-cancellation.md](threading-cancellation.md) を参照する。
