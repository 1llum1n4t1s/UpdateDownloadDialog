using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Media;

namespace VelopackUpdateDialog;

/// <summary>
/// 更新ダイアログの文字列と振る舞いを指定するオプション集。外観 (配色・サイズ・フレーム) は変更できない。
/// 全プロパティに既定値があるため、ホスト側は差し替えたい項目だけ設定すれば良い。
/// </summary>
public sealed class UpdateDialogOptions
{
    // ---------------- ローカライゼーション ----------------

    /// <summary>表示文字列セット。null の場合は <see cref="DefaultStrings.Instance"/>。</summary>
    public IUpdateDialogStrings? Strings { get; set; }

    /// <summary>解決された文字列セット (null セーフ アクセサ)。</summary>
    public IUpdateDialogStrings ResolvedStrings => Strings ?? DefaultStrings.Instance;

    // ---------------- 外観 (互換のため残した無効な設定) ----------------
    // 外観はどのホストでも同じにするためライブラリ側で固定する。
    // 既存ホストのビルドを壊さないよう型とプロパティだけを残し、値はどこからも参照しない。

    /// <summary>互換のため残している設定。値は無視され、常に独自タイトルバーで表示する。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public WindowChromeMode ChromeMode { get; set; } = WindowChromeMode.Custom;

    /// <summary>互換のため残している設定。値は無視され、常に固定サイズで表示する。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public WindowResizeMode ResizeMode { get; set; } = WindowResizeMode.Fixed;

    /// <summary>互換のため残している設定。値は無視される。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Size? InitialSize { get; set; }

    /// <summary>互換のため残している設定。値は無視される。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Size MinSize { get; set; } = new(UpdateDialogDefaults.ContentWidth, 120);

    /// <summary>互換のため残している設定。値は無視される。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Size? MaxSize { get; set; }

    /// <summary>互換のため残している設定。値は無視され、バージョン バッジは常にテーマ既定の色で表示する。</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IBrush? AccentBrush { get; set; }

    // ---------------- 振る舞い ----------------

    /// <summary>
    /// 互換のため残している設定。操作ボタンを常に 1 個に揃えたため、ダイアログに「このバージョンを無視」ボタンは表示しない。
    /// <see cref="UpdateDialogWindow.ShowAsync"/> 経路では無視を実行できない。
    /// View/ViewModel 層を使うホストが自分の UI から <see cref="UpdateDialogViewModel.IgnoreCurrentAvailable"/> を呼んだときだけ無視が確定する。
    /// </summary>
    public bool AllowIgnoreVersion { get; set; } = true;

    /// <summary>ダウンロード中にウィンドウを閉じることを許可するか。
    /// false にすると Close ボタン / Esc を抑止する。既定 = true (閉じる = キャンセル扱い)。</summary>
    public bool AllowCloseDuringDownload { get; set; } = true;

    /// <summary>最新版だった場合、自動チェック時は表示しない (true)。
    /// 手動チェック時に必ず結果を表示するなら <see cref="UpdateDialogWindow.ShowAsync"/> で
    /// <c>manualCheck: true</c> を指定する。既定 = true。</summary>
    public bool SuppressUpToDateOnAutoCheck { get; set; } = true;

    /// <summary>ホスト側が無視として永続化したタグ名を渡しておくと、
    /// 自動チェック時にそのタグの更新が見つかってもダイアログを一切表示しない。
    /// 手動チェック時は無視されず通常通り表示される（ユーザー主導の操作を妨げないため）。
    /// null / 空文字なら判定しない。例: <c>"v1.0.5"</c>。</summary>
    public string? IgnoredTagName { get; set; }

    // ---------------- コールバック / イベント ----------------

    /// <summary>ホストが <see cref="UpdateDialogViewModel.IgnoreCurrentAvailable"/> を呼んだ時に発火。
    /// ダイアログには無視ボタンがないため、<see cref="UpdateDialogWindow.ShowAsync"/> 経路では発火しない。
    /// ホスト側で Preferences 等への永続化を行う想定。
    /// <para>このオプションは 1 ダイアログ呼び出しにつき 1 インスタンスの利用を想定する。
    /// 同一インスタンスを使い回してハンドラを毎回登録すると、二重発火やハンドラがキャプチャした
    /// オブジェクト (UI 要素等) の購読者リークの原因になる。</para></summary>
    public event Action<string>? VersionIgnored;

    /// <summary>例外発生時に発火する、失敗に特化した通知。
    /// ログ全体は <see cref="LogEmitted"/> から受け取る。
    /// 使い回し時の注意は <see cref="VersionIgnored"/> と同じ。</summary>
    public event Action<Exception>? ErrorOccurred;

    /// <summary>
    /// 状態遷移、警告、失敗のログ項目をホストへ通知する。
    /// 本ライブラリ自身はログを出力しないため、必要に応じてホスト側のロガーやテレメトリへ転送する。
    /// 通知は状態変更などを行ったスレッドで同期実行されるため、時間のかかる転送はホスト側で非同期化する。
    /// 使い回し時の注意は <see cref="VersionIgnored"/> と同じ。
    /// </summary>
    public event Action<UpdateDialogLogEntry>? LogEmitted;

    internal void RaiseVersionIgnored(string tagName) => VersionIgnored?.Invoke(tagName);

    internal void RaiseErrorOccurred(Exception ex) => ErrorOccurred?.Invoke(ex);

    internal void RaiseLog(UpdateDialogLogLevel level, string message, Exception? exception = null)
    {
        if (LogEmitted is not { } handlers)
            return;

        var entry = new UpdateDialogLogEntry(level, message, exception);
        foreach (var handler in Delegate.EnumerateInvocationList(handlers))
        {
            try
            {
                handler(entry);
            }
            catch (Exception)
            {
                // ログ転送先の障害で更新フローを失敗させない。
                // 本ライブラリは独自の代替出力を行わないため、ここでは通知を打ち切らず次の購読者へ進む。
            }
        }
    }
}
