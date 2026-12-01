using Xunit;
using Xunit.Sdk;
using Xunit.v3;

[assembly: TestCollectionOrderer(typeof(VelopackUpdateDialog.ShuffledCollectionOrderer))]
[assembly: TestCaseOrderer(typeof(VelopackUpdateDialog.ShuffledTestCaseOrderer))]

namespace VelopackUpdateDialog;

// 環境変数 REGRESSION_TESTS_SEED に整数を入れると、その種でコレクションとテストの実行順を入れ替える。
// 未設定なら xUnit の既定の順序のまま。順序への依存を同じ種で再現できる。
internal static class ShuffleSeed
{
    public static int? Current { get; } = int.TryParse(
        Environment.GetEnvironmentVariable("REGRESSION_TESTS_SEED"),
        System.Globalization.NumberStyles.Integer,
        System.Globalization.CultureInfo.InvariantCulture,
        out var seed)
        ? seed
        : null;

    public static List<T> Shuffle<T>(IEnumerable<T> items, int seed)
    {
        var list = items.ToList();
        var random = new Random(seed);
        random.Shuffle(CollectionsMarshalSpan(list));
        return list;
    }

    private static Span<T> CollectionsMarshalSpan<T>(List<T> list)
    {
        return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list);
    }
}

public sealed class ShuffledCollectionOrderer : ITestCollectionOrderer
{
    public IReadOnlyCollection<TTestCollection> OrderTestCollections<TTestCollection>(
        IReadOnlyCollection<TTestCollection> testCollections)
        where TTestCollection : ITestCollection
    {
        return ShuffleSeed.Current is { } seed ? ShuffleSeed.Shuffle(testCollections, seed) : testCollections;
    }
}

public sealed class ShuffledTestCaseOrderer : ITestCaseOrderer
{
    public IReadOnlyCollection<TTestCase> OrderTestCases<TTestCase>(IReadOnlyCollection<TTestCase> testCases)
        where TTestCase : notnull, ITestCase
    {
        return ShuffleSeed.Current is { } seed ? ShuffleSeed.Shuffle(testCases, seed) : testCases;
    }
}
