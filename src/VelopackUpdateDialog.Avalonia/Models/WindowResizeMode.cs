using System.ComponentModel;

namespace VelopackUpdateDialog;

/// <summary>
/// 互換のため残している型。どの値を指定しても、ダイアログは固定サイズで表示する。
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public enum WindowResizeMode
{
    /// <summary>固定サイズ。常にこの表示になる。</summary>
    Fixed,

    /// <summary>指定しても無視される。</summary>
    Resizable,
}
