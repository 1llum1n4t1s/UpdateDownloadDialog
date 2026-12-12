using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// ダウンロード完了・適用開始・Window close の境界を ViewModel の同じ gate で確定する。
public class CloseGateTests
{
    [Fact]
    public async Task ACloseThatWinsBeforeApplyStarts_NeverCallsApply()
    {
        var manager = new ControlledUpdateManager();
        var applyCount = 0;
        using var viewModel = CreateViewModel(manager, _ => Interlocked.Increment(ref applyCount));
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        var accepted = viewModel.TryOnClosing();
        manager.CompleteDownload();
        await downloadTask.Within();

        Assert.True(accepted);
        Assert.Equal(0, applyCount);
        Assert.Equal(UpdateOutcome.Cancelled, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ACloseAfterApplyStarted_IsRejectedUntilApplyReturns()
    {
        var manager = new ControlledUpdateManager();
        using var applyEntered = new ManualResetEventSlim();
        using var releaseApply = new ManualResetEventSlim();
        var applyCount = 0;
        using var viewModel = CreateViewModel(
            manager,
            _ =>
            {
                Interlocked.Increment(ref applyCount);
                applyEntered.Set();
                Assert.True(releaseApply.Wait(WaitLimit, Ct), "test did not release the simulated apply call");
            });
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.CompleteDownload();
        Assert.True(applyEntered.Wait(WaitLimit, Ct), "update application did not start");

        var acceptedWhileApplying = viewModel.TryOnClosing();
        releaseApply.Set();
        await downloadTask.Within();

        Assert.False(acceptedWhileApplying);
        Assert.Equal(1, applyCount);
        Assert.Equal(UpdateOutcome.Updated, viewModel.FinalOutcome);
        Assert.Equal(UpdateState.UpToDate, viewModel.State);
        Assert.True(viewModel.TryOnClosing());
        Assert.Equal(UpdateOutcome.Updated, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ACloseDuringDownloadWhenDisallowed_IsRejectedUntilAllowed()
    {
        var manager = new ControlledUpdateManager();
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        var warnings = new List<string>();
        using var viewModel = CreateViewModel(manager, _ => { }, options);
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        options.LogEmitted += entry =>
        {
            if (entry.Level == UpdateDialogLogLevel.Warning)
                warnings.Add(entry.Message);
        };

        var acceptedWhileDisallowed = viewModel.TryOnClosing();
        options.AllowCloseDuringDownload = true;
        var acceptedWhenAllowed = viewModel.TryOnClosing();
        manager.CompleteDownload();
        await downloadTask.Within();

        Assert.False(acceptedWhileDisallowed);
        Assert.Equal(["Close was rejected because AllowCloseDuringDownload is false and a download is in progress."], warnings);
        Assert.True(acceptedWhenAllowed);
        Assert.Equal(UpdateOutcome.Cancelled, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ADownloadAfterACancelledCheck_StillObeysTheClosePolicy()
    {
        var manager = new ControlledUpdateManager();
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        using var viewModel = CreateViewModel(manager, _ => { }, options);
        using var checkCts = new CancellationTokenSource();
        var checkTask = viewModel.CheckAsync(cancellationToken: checkCts.Token);
        await manager.CheckStarted.Within();
        checkCts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checkTask.Within());
        var outcomeAfterCancelledCheck = viewModel.FinalOutcome;
        manager.CompleteCheck(null);
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        var acceptedWhileDisallowed = viewModel.TryOnClosing();
        options.AllowCloseDuringDownload = true;
        var acceptedWhenAllowed = viewModel.TryOnClosing();
        manager.CompleteDownload();
        await downloadTask.Within();

        Assert.Equal(UpdateOutcome.Cancelled, outcomeAfterCancelledCheck);
        Assert.False(acceptedWhileDisallowed);
        Assert.True(acceptedWhenAllowed);
        Assert.Equal(UpdateOutcome.Cancelled, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ACloseDuringACheck_WinsOverALateCheckCancellation()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        using var checkCts = new CancellationTokenSource();
        var checkTask = viewModel.CheckAsync(cancellationToken: checkCts.Token);
        await manager.CheckStarted.Within();

        var accepted = viewModel.TryOnClosing();
        checkCts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checkTask.Within());
        manager.CompleteCheck(null);

        Assert.True(accepted);
        Assert.Equal(UpdateOutcome.Closed, viewModel.FinalOutcome);
    }
}
