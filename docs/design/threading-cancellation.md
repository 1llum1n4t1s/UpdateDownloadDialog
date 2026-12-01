# スレッド・同期・寿命

- Window / View からの ViewModel 呼び出し、および ViewModel 直接利用時の公開状態変更 API は UI スレッドから呼ぶ。バックグラウンド処理から UI に bind される `DownloadProgress`、`State`、`ErrorMessage` を更新するときは UI スレッドへ戻す。
- close と競合する `FinalOutcome` / `FinalError`、ダウンロード CTS、タスク参照は同期 gate 内で先に確定する。
- `CancelDownload` と `Dispose` は走行中 CTS のキャンセルだけを行い、破棄はダウンロードタスク側の `finally` に任せる。
- ダウンロード完了後の適用開始と Window close は同じ同期 gate で順序を確定する。close が先なら適用せず、適用開始が先なら close を拒否する。
- 適用成功・失敗の最終結果は UI callback より先に同期 gate 内で確定する。Dispatcher の反映が遅延しても close は終端結果を `Cancelled` へ上書きせず、適用処理が戻った場合は `UpToDate` へ遷移して `Downloading` 表示を残さない。
- Window close または ViewModel の破棄後は、確認・ダウンロード由来の進捗、状態、結果、`ErrorOccurred`、`LogEmitted` を更新・通知しない。状態反映と寿命判定は同じ同期 gate 内で行う。
- `ShowAsync` は所有するバックグラウンド処理（確認タスク、ダウンロードタスク）の完了まで待ってから結果を返す。Window を閉じる際は寿命トークンで確認の待機を終了する。
