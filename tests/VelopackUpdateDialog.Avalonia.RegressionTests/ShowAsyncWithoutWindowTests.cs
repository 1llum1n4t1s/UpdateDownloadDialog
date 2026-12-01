using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// UpdateDialogWindow.ShowAsync の自動チェックのうち、Window を作らずに戻る分岐。
public class ShowAsyncWithoutWindowTests
{
    [Fact]
    public async Task AnUpToDateAutoCheck_ReturnsUpToDate()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(null);

        var result = await UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct).Within();

        Assert.Equal(UpdateOutcome.UpToDate, result.Outcome);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task AnIgnoredTagInADifferentSpelling_ReturnsIgnored()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        var options = new UpdateDialogOptions { IgnoredTagName = "V2.0.0" };

        var result = await UpdateDialogWindow.ShowAsync(null, manager, options, cancellationToken: Ct).Within();

        Assert.Equal(UpdateOutcome.Ignored, result.Outcome);
    }

    [Fact]
    public async Task AFailedAutoCheck_ReturnsFailedWithItsException()
    {
        var manager = new ControlledUpdateManager();
        var failure = new InvalidOperationException("source unavailable");
        manager.FailCheck(failure);

        var result = await UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct).Within();

        Assert.Equal(UpdateOutcome.Failed, result.Outcome);
        Assert.Same(failure, result.Error);
    }

    [Fact]
    public async Task ACancelledAutoCheck_ReturnsCancelled()
    {
        var manager = new ControlledUpdateManager();
        using var cts = new CancellationTokenSource();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: cts.Token);
        await manager.CheckStarted.Within();

        cts.Cancel();
        var result = await showTask.Within();
        manager.CompleteCheck(null);

        Assert.Equal(UpdateOutcome.Cancelled, result.Outcome);
    }

    [Fact]
    public async Task AManualCheckWithACancelledToken_ReturnsCancelledWithoutContactingTheSource()
    {
        var manager = new ControlledUpdateManager();

        var result = await UpdateDialogWindow.ShowAsync(
            null,
            manager,
            manualCheck: true,
            cancellationToken: new CancellationToken(canceled: true)).Within();

        Assert.Equal(UpdateOutcome.Cancelled, result.Outcome);
        Assert.Equal(0, manager.CheckCount);
    }
}
