using Avalonia;

namespace VelopackUpdateDialog;

/// <summary>
/// ライブラリ内で散在しがちなマジックナンバーを集約する内部定数。
/// 公開はしない (利用者は <see cref="UpdateDialogOptions"/> 経由で上書き可能)。
/// </summary>
internal static class UpdateDialogDefaults
{
    /// <summary>
    /// 既定のウィンドウ幅。本文幅 398px + 面の枠線 1px×2 + 本文の左右余白 24px×2 + 面の左右余白 6px×2。
    /// Fixed モード (InitialSize なし) ではこの幅に固定し、状態遷移でウィンドウが揺れないようにする。
    /// </summary>
    public const double ContentWidth = 460;

    /// <summary>Resizable モードのデフォルト初期サイズ。</summary>
    public static readonly Size InitialSize = new(ContentWidth, 200);

    /// <summary>Resizable モードのデフォルト最小サイズ。</summary>
    public static readonly Size MinSize = new(ContentWidth, 120);
}
