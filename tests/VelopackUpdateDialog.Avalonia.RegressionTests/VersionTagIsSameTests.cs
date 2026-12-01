using Xunit;

namespace VelopackUpdateDialog;

// ホストが v 付き・大小文字違い・空白付きで永続化した無視タグでも一致させる。
public class VersionTagIsSameTests
{
    [Theory]
    [InlineData("v1.0.5", "v1.0.5")]
    [InlineData("v1.0.5", "1.0.5")]
    [InlineData("1.0.5", "v1.0.5")]
    [InlineData("v1.0.5", "V1.0.5")]
    [InlineData("V1.0.5", "v1.0.5")]
    [InlineData("  v1.0.5 \t", "v1.0.5")]
    [InlineData("v1.0.5", "  v1.0.5 \t")]
    public void TagsThatDifferOnlyInPrefixCaseOrWhitespace_Match(string available, string ignored)
    {
        Assert.True(VersionTag.IsSame(available, ignored));
    }

    [Theory]
    [InlineData("v1.0.5", "v1.0.6")]
    [InlineData("v1.0.5", "v1.0.50")]
    [InlineData("v1.0.5", "vv1.0.5")]
    [InlineData(null, "v1.0.5")]
    [InlineData("v1.0.5", null)]
    [InlineData("", "")]
    [InlineData("v1.0.5", "")]
    public void DifferentMissingOrEmptyTags_DoNotMatch(string? available, string? ignored)
    {
        Assert.False(VersionTag.IsSame(available, ignored));
    }
}
