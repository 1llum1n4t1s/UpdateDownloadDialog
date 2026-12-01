using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Velopack;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(VelopackUpdateDialog.TestAppBuilder))]

namespace VelopackUpdateDialog;

public sealed class TestApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
    }
}

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}

// Avalonia の UI スレッドと Window を共有するテストは同じ collection に入れて直列化する。
[CollectionDefinition(Name)]
public sealed class AvaloniaWindowCollection
{
    public const string Name = "Avalonia window";
}

internal static class TestSupport
{
    // 競合を決定的に再現するための待機上限。通常は待たず、固まったときだけ失敗させる。
    public static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(5);

    public static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task Within(this Task task)
    {
        return task.WaitAsync(WaitLimit, Ct);
    }

    public static Task<T> Within<T>(this Task<T> task)
    {
        return task.WaitAsync(WaitLimit, Ct);
    }

    public static UpdateDialogViewModel CreateViewModel(
        UpdateManager manager,
        Action<UpdateInfo> apply,
        UpdateDialogOptions? options = null,
        Action<Action>? postToUi = null)
    {
        return new UpdateDialogViewModel(manager, options, apply, postToUi ?? (static callback => callback()));
    }

    public static UpdateInfo CreateUpdateInfo()
    {
        return new UpdateInfo(
            new VelopackAsset
            {
                PackageId = "RegressionTests",
                Version = SemanticVersion.Parse("2.0.0"),
                FileName = "RegressionTests-2.0.0-full.nupkg",
            },
            false);
    }
}
