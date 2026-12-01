using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// UpdateDialogViewModel.CheckAsync の分岐。
public class CheckAsyncTests
{
    [Fact]
    public async Task AFoundUpdate_BecomesAvailable()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        var checkTask = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();
        var stateWhileChecking = viewModel.State;

        manager.CompleteCheck(CreateUpdateInfo());
        await checkTask.Within();

        Assert.Equal(UpdateState.Checking, stateWhileChecking);
        Assert.Equal(UpdateState.Available, viewModel.State);
        Assert.Equal("v2.0.0", viewModel.AvailableTagName);
        Assert.Equal(UpdateOutcome.Closed, viewModel.FinalOutcome);
    }

    [Fact]
    public void AnUninstalledApp_IsUpToDateWithoutContactingTheSource()
    {
        var manager = new ControlledUpdateManager { Installed = false };
        using var viewModel = CreateViewModel(manager, _ => { });

        var checkTask = viewModel.CheckAsync(cancellationToken: new CancellationToken(canceled: true));

        Assert.True(checkTask.IsCompletedSuccessfully);
        Assert.Equal(UpdateState.UpToDate, viewModel.State);
        Assert.Equal(0, manager.CheckCount);
    }

    [Fact]
    public async Task AFailingSource_BecomesFailedInsteadOfThrowing()
    {
        var manager = new ControlledUpdateManager();
        var errorCount = 0;
        var options = new UpdateDialogOptions();
        options.ErrorOccurred += _ => Interlocked.Increment(ref errorCount);
        using var viewModel = CreateViewModel(manager, _ => { }, options);
        var failure = new InvalidOperationException("source unavailable");
        var checkTask = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();

        manager.FailCheck(failure);
        await checkTask.Within();

        Assert.Equal(UpdateState.Failed, viewModel.State);
        Assert.Equal(UpdateOutcome.Failed, viewModel.FinalOutcome);
        Assert.Same(failure, viewModel.FinalError);
        Assert.Equal("source unavailable", viewModel.ErrorMessage);
        Assert.Equal(1, errorCount);
    }

    [Fact]
    public async Task ACancellationTheCallerDidNotRequest_IsAFailure()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        var timeoutFailure = new OperationCanceledException("http timeout");
        var checkTask = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();

        manager.FailCheck(timeoutFailure);
        await checkTask.Within();

        Assert.Equal(UpdateState.Failed, viewModel.State);
        Assert.Equal(UpdateOutcome.Failed, viewModel.FinalOutcome);
        Assert.Same(timeoutFailure, viewModel.FinalError);
    }

    [Fact]
    public async Task AnAlreadyCancelledToken_DoesNotStartTheCheck()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });

        var checkTask = viewModel.CheckAsync(cancellationToken: new CancellationToken(canceled: true));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checkTask.Within());
        Assert.Equal(0, manager.CheckCount);
        Assert.Equal(UpdateOutcome.Cancelled, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ACheckWhileChecking_ReturnsImmediatelyWithoutASecondRequest()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        var firstCheck = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();

        var secondCheck = viewModel.CheckAsync(cancellationToken: Ct);
        var secondCompleted = secondCheck.IsCompletedSuccessfully;
        var checkCountAfterSecond = manager.CheckCount;
        manager.CompleteCheck(null);
        await firstCheck.Within();

        Assert.True(secondCompleted);
        Assert.Equal(1, checkCountAfterSecond);
        Assert.Equal(UpdateState.UpToDate, viewModel.State);
    }

    [Fact]
    public async Task ACheckWhileDownloading_ReturnsImmediatelyAndKeepsDownloading()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        var check = viewModel.CheckAsync(cancellationToken: Ct);

        Assert.True(check.IsCompletedSuccessfully);
        Assert.Equal(0, manager.CheckCount);
        Assert.Equal(UpdateState.Downloading, viewModel.State);
        Assert.True(viewModel.TryOnClosing());
        manager.CompleteDownload();
        await downloadTask.Within();
    }

    [Fact]
    public async Task ARecheckAfterCallerCancellation_RunsAndClearsCancelled()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        using var checkCts = new CancellationTokenSource();
        var cancelledCheck = viewModel.CheckAsync(cancellationToken: checkCts.Token);
        await manager.CheckStarted.Within();
        checkCts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelledCheck.Within());

        var secondCheck = viewModel.CheckAsync(cancellationToken: Ct);
        var checkCountAfterSecond = manager.CheckCount;
        manager.CompleteCheck(null);
        await secondCheck.Within();

        Assert.Equal(2, checkCountAfterSecond);
        Assert.Equal(UpdateState.UpToDate, viewModel.State);
        Assert.Equal(UpdateOutcome.Closed, viewModel.FinalOutcome);
    }
}
