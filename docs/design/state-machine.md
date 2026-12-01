# 状態機械と結果

```text
Idle -> Checking
Checking -> Available | UpToDate | Failed
Available -> Downloading
Downloading -> 適用・再起動 | Available（キャンセル） | Failed
```

- `Idle` は専用パネルを持たず、`IsPreparing` により `Checking` と同じ表示へフォールバックする。
- すべての `UpdateState` は表示可能なパネルへ対応し、`OnStateChanged` が派生表示プロパティの変更を通知する。通知引数は名前ごとに共有し、通知順を維持する。変更時の照合手順は [AGENTS.md](../../AGENTS.md#設計変更時の規約) を参照する。
- 終了結果は状態とは別の `UpdateOutcome` で表し、更新、最新版、無視、キャンセル、失敗、単純なクローズを区別できる。

## 再入・再利用・世代

- 更新確認の再入防止は `_checkInFlight` で行う。
- 公開 ViewModel の再利用時は、新しい確認・ダウンロードの開始時と `Available` / `UpToDate` の確定時に、過去の `FinalOutcome` / `FinalError` / `ErrorMessage` をリセットする。
- ダウンロード由来の Dispatcher callback は操作世代 ID を持つ。新しい確認・`Available` / `UpToDate`・ダウンロードへ進んだ時点で世代を更新し、遅延した旧世代の進捗・成功・失敗を反映しない。

## キャンセルの意味

- インストール済みアプリでの確認の呼び出し元キャンセルは `Cancelled`、確認中に Window をユーザーが閉じた場合は `Closed` とする。呼び出し元キャンセル時は Window が閉じるまで `Checking` 表示を維持する。
- `UpdateManager.IsInstalled == false` の開発実行では、通信もトークン確認も行わず `UpToDate` とする。
- `OperationCanceledException` は、対応する呼び出し元トークンが要求済みの場合だけキャンセルとして扱う。HTTP タイムアウトなどトークン由来でない失敗は `Failed` とする。
- Velopack の `CheckForUpdatesAsync` は `CancellationToken` を受け取らないため、キャンセルできるのは待機だけで、内部通信は完了まで継続し得る。切り離されたタスクは例外が未観測にならないよう完了まで観測し、結果を状態へ反映しない。
