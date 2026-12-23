using System.ComponentModel;

namespace VelopackUpdateDialog;

/// <summary>
/// 互換のため残している型。どの値を指定しても、ダイアログは独自タイトルバーで表示する。
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public enum WindowChromeMode
{
    /// <summary>指定しても無視される。</summary>
    System,

    /// <summary>独自のタイトルバー。常にこの表示になる。</summary>
    Custom,
}
