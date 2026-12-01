using System;

namespace VelopackUpdateDialog;

internal static class VersionTag
{
    // バージョンタグ比較。先頭 v/V プレフィックスと前後空白を正規化して
    // ホストが "v1.0.5" / "V1.0.5" / "1.0.5" のどれで永続化しても一致するようにする。
    internal static bool IsSame(string? available, string? ignored)
    {
        if (string.IsNullOrEmpty(available) || string.IsNullOrEmpty(ignored))
            return false;

        var a = available.AsSpan().Trim();
        var b = ignored.AsSpan().Trim();
        if (a.Length > 0 && (a[0] == 'v' || a[0] == 'V')) a = a[1..];
        if (b.Length > 0 && (b[0] == 'v' || b[0] == 'V')) b = b[1..];
        return a.SequenceEqual(b);
    }
}
