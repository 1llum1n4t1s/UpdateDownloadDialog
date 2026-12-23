# 変更履歴

Git のバージョン記録・コミット差分と既存の変更履歴をもとに、確認できた版ごとの変更点をまとめています。「Git 記録日」は公開日ではありません。番号の欠番だけから未確認のリリースは補っていません。

## [1.0.29] — 2026-12-24

- 更新ダイアログの操作ボタンを右寄せから中央寄せに変更。
- 更新ダイアログの外観（配色・サイズ・フレーム）をどのアプリでも同じになるよう固定。`UpdateDialogOptions` の `ChromeMode`・`ResizeMode`・`InitialSize`・`MinSize`・`MaxSize`・`AccentBrush` は、設定しても無視されます（既存コードのビルドを壊さないよう API は残しています）。
- 依存する Avalonia の最小版を 12.2.2 へ更新。12.2.1 以前を参照するアプリは Avalonia も合わせて更新してください。

## [1.0.28] — 2026-12-17

- 「新版あり」の見出しが長いと途中で省略される不具合を修正。見出しは折り返し、バージョンタグは幅に収まらないとき次の行の中央に表示します。

## [1.0.27] — 2026-12-17

- 更新ダイアログの見た目を変更: 操作ボタンを中央寄せから右寄せにし、最小幅を 240px から 100px へ縮小。
- ダウンロードボタンの強調色を廃止し、他の操作ボタンと同じ中立色に変更。`UpdateDialogOptions.AccentBrush` はバージョンバッジにのみ反映されます。
- 本文の面を半透明にし、アクリルの上にテーマ色の膜を重ねて透け具合を調整。
- 本文の文字サイズを 14px に統一。

## [1.0.26] — 2026-12-12

- 更新ダイアログの外観を刷新: すっきりしたタイトルバー、角丸の本文面、ホバーで赤くなる閉じるボタン。
- 状態（確認中・新版あり・ダウンロード中・最新・失敗）が変わってもウィンドウの幅と高さが揺れないよう、幅を 460px に固定し本文の高さを確保。
- 操作ボタンを各状態 1 個・中央寄せ・最小幅 240px に統一。「このバージョンを無視」ボタンを廃止（`ShowAsync` では `VersionIgnored` が発火しなくなりました。`AllowIgnoreVersion` などの API は互換のため残しています）。
- 長い翻訳文の見出し・タグを折り返しまたは省略表示し、ダイアログからはみ出さないよう修正。
- ダークテーマのアクセント色を白文字と十分なコントラストのある青へ変更。
- ダウンロード中に閉じる操作を拒否したとき、`LogEmitted` へ Warning を 1 回出すように変更。

## [1.0.25] — 2026-12-02

- 依存する Avalonia の最小版を 12.2.1 へ更新。
- 開発者向け: 回帰テストを xUnit v3 と Avalonia.Headless へ移行し、更新確認・ダイアログ表示・ウィンドウ設定のテストを追加（ライブラリの動作に変更なし）。

## [1.0.24] — 2026-11-18

- 利用者に見える変更はありません。配信の起動を release ブランチの push から、main のコミットに付けた版タグ（v1.0.24）の push へ変更しました（ライブラリの動作に変更なし）。

## [1.0.23] — 2026-11-18

- 利用者に見える機能変更はありません。公開工程（NuGet パッケージのリリースブランチ記録）と開発者向け文書の保守のみです。

## [1.0.22] — 2026-11-12

- 対象フレームワークを `net11.0` へ変更。利用側アプリは .NET 11 以上が必要（.NET 10 のアプリは 1.0.21 を継続利用）。
- 依存する Avalonia の最小版を 12.1.6 へ更新。

## [1.0.21] — 2026-10-31

- 自動確認時に最新版の結果を表示するオプションの説明を明確化。
- リモートデスクトップでの背景判定時に不要な設定照会を省略。

## [1.0.20] — 2026-10-23

- 更新状態の通知とログ通知に伴うメモリ割り当てを削減。
- Acrylic が利用できない場合の背景判定を軽量化。
- ダウンロード・無視・閉じるボタンの読み上げ名を表示言語に合わせて修正。

## [1.0.19] — Git 記録日: 2026-09-19

- SuperLightLogger への依存とライブラリ独自のログ出力を廃止し、ログ項目を `UpdateDialogOptions.LogEmitted` からホストへ通知するよう変更。
- ViewModel の破棄後に遅延した更新確認・ダウンロード callback が状態やログを通知しないよう、寿命判定と状態反映を同じ同期 gate で保護。
- Dispatcher の反映待ちに close しても適用成功・失敗が `Cancelled` へ上書きされないよう、終端結果を同期 gate 内で先に確定。
- Resizable の既定・推奨最小幅を 540px に揃え、任意 Window 埋め込み向けに close 判定とダウンロード完了待ち API を公開。

## [1.0.18] — Git 記録日: 2026-09-19

- README の導入例を、手動・自動チェック、View 埋め込み、ViewModel の寿命管理に合わせて更新。
- SuperLightLogger を 1.0.17 へ更新。

## [1.0.17] — Git 記録日: 2026-09-12

- 利用者向けの機能・動作に変更はありません。

## [1.1.0] — Git 記録日: 2026-05-17

- 開発履歴上の版番号。エラー通知の二重発火を修正し、内部処理を整理。後続では 1.0.x の版番号を使用。

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/c6120e68bf6dbd99dffd2993a02479ed7c0d4483) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/900f3cdf7c5f644a496d88c6ce6811aae325478e...c6120e68bf6dbd99dffd2993a02479ed7c0d4483)。

## [1.0.16] — Git 記録日: 2026-08-30

- 依存関係: SuperLightLoggerを1.0.15へ更新
- NuGet公開をTrusted Publishingへ移行

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/e9161e66e6fc017c6a5d8b0199286a1ae37142dc) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/414ecdfd5dd8aa16564f11ed34b168bf956bfa65...e9161e66e6fc017c6a5d8b0199286a1ae37142dc)。

## [1.0.15] — Git 記録日: 2026-08-29

- 更新処理と公開手順を堅牢化する
- SuperLightLoggerを1.0.13へ更新
- NuGet依存関係を更新 (#20)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/414ecdfd5dd8aa16564f11ed34b168bf956bfa65) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/f0c8e9e28088a2b31ae7692d048312e7b679edaa...414ecdfd5dd8aa16564f11ed34b168bf956bfa65)。

## [1.0.14] — Git 記録日: 2026-08-06

- Bump the avalonia group with 4 updates (#15)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/f0c8e9e28088a2b31ae7692d048312e7b679edaa) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/550d5d8567547a7b28c8528ac277a788a8632163...f0c8e9e28088a2b31ae7692d048312e7b679edaa)。

## [1.0.13] — Git 記録日: 2026-07-27

- Esc キーで閉じられるようにし、キャンセル時に空の画面が表示される問題を修正。
- ダウンロード中の資源解放と例外通知を改善し、アクセントカラーの背景上乗せを削除。

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/550d5d8567547a7b28c8528ac277a788a8632163) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/b720a0041a2530f56a7de602cdf37c67ca31ef7a...550d5d8567547a7b28c8528ac277a788a8632163)。

## [1.0.12] — Git 記録日: 2026-07-26

- bump actions/checkout from 7.0.0 to 7.0.1 (#14)
- SuperLightLogger を 1.0.9 から 1.0.10 へ更新
- bump actions/setup-dotnet from 5.4.0 to 6.0.0 (#12)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/b720a0041a2530f56a7de602cdf37c67ca31ef7a) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/32a00eab5d3653c6140d5ed069b60628122f00e4...b720a0041a2530f56a7de602cdf37c67ca31ef7a)。

## [1.0.11] — Git 記録日: 2026-07-21

- bump actions/setup-dotnet from 5.3.0 to 5.4.0 (#8)
- Bump Avalonia from 12.0.4 to 12.1.0 (#11)
- Bump SuperLightLogger from 1.0.8 to 1.0.9 (#10)
- bump actions/checkout from 6.0.3 to 7.0.0 (#7)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/32a00eab5d3653c6140d5ed069b60628122f00e4) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/d0a9e29059987e6c3fa638e744e8ed7d3b566bb1...32a00eab5d3653c6140d5ed069b60628122f00e4)。

## [1.0.10] — Git 記録日: 2026-06-14

- macOS の横クリップを MinWidth で安定化 (1.0.9 の chrome 切替は revert)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/d0a9e29059987e6c3fa638e744e8ed7d3b566bb1) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/9944bcf09e62562d9138ac001646e4a5cdc9ae7e...d0a9e29059987e6c3fa638e744e8ed7d3b566bb1)。

## [1.0.9] — Git 記録日: 2026-06-14

- macOS でダイアログ表示が崩れる問題を修正

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/9944bcf09e62562d9138ac001646e4a5cdc9ae7e) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/6e0e0d824268823854fc46c1f5f71ec71e3271be...9944bcf09e62562d9138ac001646e4a5cdc9ae7e)。

## [1.0.8] — Git 記録日: 2026-06-13

- ライトテーマ最適化とウィンドウ色の改善

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/6e0e0d824268823854fc46c1f5f71ec71e3271be) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/ce25ac6093e76b737842302782aecd16a0235b99...6e0e0d824268823854fc46c1f5f71ec71e3271be)。

## [1.0.7] — Git 記録日: 2026-06-12

- DemoApp の Microsoft.Extensions.Logging.Console を 10.0.9 に更新
- Bump actions/checkout from 6.0.2 to 6.0.3 (#5)
- Bump Velopack from 1.1.1 to 1.2.0 (#6)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/ce25ac6093e76b737842302782aecd16a0235b99) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/65897d40afb8f5a78f3c15fa12976380b473db7d...ce25ac6093e76b737842302782aecd16a0235b99)。

## [1.0.6] — Git 記録日: 2026-06-01

- Velopack を 1.1.1 に更新

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/65897d40afb8f5a78f3c15fa12976380b473db7d) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/39781c43069fa28674de2def8645ead6dff140cb...65897d40afb8f5a78f3c15fa12976380b473db7d)。

## [1.0.5] — Git 記録日: 2026-05-29

- ダイアログのボタンがホストテーマの影響を受ける問題を修正

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/39781c43069fa28674de2def8645ead6dff140cb) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/774b875507d24a21ed8bdd139f2eefd3b264e939...39781c43069fa28674de2def8645ead6dff140cb)。

## [1.0.4] — Git 記録日: 2026-05-29

- Bump actions/setup-dotnet from 4.3.1 to 5.3.0 (#2)
- アイコンをライブラリ側で固定化 + Avalonia 12.0.4 / Velopack 1.0.1 へ更新 (#4)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/774b875507d24a21ed8bdd139f2eefd3b264e939) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/cbb05ce224250c8939cda55e865466d8f398cbab...774b875507d24a21ed8bdd139f2eefd3b264e939)。

## [1.0.3] — Git 記録日: 2026-05-17

- ウィンドウのアクリル化 + ダーク追従 + アイコン縦揃え修正
- Bump Microsoft.SourceLink.GitHub from 8.0.0 to 10.0.300 (#3)
- Bump actions/checkout from 4.3.1 to 6.0.2 (#1)

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/cbb05ce224250c8939cda55e865466d8f398cbab) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/e95805632a4593450a7ba7e18a9f04019b6bd239...cbb05ce224250c8939cda55e865466d8f398cbab)。

## [1.0.2] — Git 記録日: 2026-05-17

- 公開 API と配布設定を整理し、更新タグの正規化と SourceLink 対応を追加。

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/e95805632a4593450a7ba7e18a9f04019b6bd239) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/c6120e68bf6dbd99dffd2993a02479ed7c0d4483...e95805632a4593450a7ba7e18a9f04019b6bd239)。

## [1.0.1] — Git 記録日: 2026-05-16

- ドキュメント更新
- NuGet パッケージ用のアイコンを追加

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/900f3cdf7c5f644a496d88c6ce6811aae325478e) / [変更差分](https://github.com/1llum1n4t1s/UpdateDownloadDialog/compare/27b56c29e613a31bf08f162466f830f94e8fa28f...900f3cdf7c5f644a496d88c6ce6811aae325478e)。

## [1.0.0] — Git 記録日: 2026-05-16

- Avalonia 向け Velopack 自動更新ダイアログ パッケージを追加

出典: [版の記録](https://github.com/1llum1n4t1s/UpdateDownloadDialog/commit/27b56c29e613a31bf08f162466f830f94e8fa28f)。
