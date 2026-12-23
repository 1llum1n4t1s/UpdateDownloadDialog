namespace VelopackUpdateDialog;

/// <summary>
/// ライブラリ内で散在しがちなマジックナンバーを集約する内部定数。公開せず、利用者からは変更できない。
/// </summary>
internal static class UpdateDialogDefaults
{
    /// <summary>
    /// ウィンドウ幅。本文幅 398px + 面の枠線 1px×2 + 本文の左右余白 24px×2 + 面の左右余白 6px×2。
    /// 常にこの幅に固定し、状態遷移でウィンドウが揺れないようにする。
    /// </summary>
    public const double ContentWidth = 460;
}
