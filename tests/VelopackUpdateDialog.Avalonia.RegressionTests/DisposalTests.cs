using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// Dispose 後に完了した処理は、host への通知も状態更新もしない。
public class DisposalTests
{
    [Fact]
    public async Task ALateDownloadFailure_IsSuppressedAfterDispose()
    {
        var manager = new ControlledUpdateManager();
        var errorCount = 0;
        var logCount = 0;
        var options = new UpdateDialogOptions();
        options.ErrorOccurred += _ => Interlocked.Increment(ref errorCount);
        options.LogEmitted += _ => Interlocked.Increment(ref logCount);
        var viewModel = CreateViewModel(manager, _ => throw new InvalidOperationException("apply must not run"), options);
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        var trackedTask = viewModel.WaitForDownloadCompletionAsync();
        var logCountBeforeDisposal = Volatile.Read(ref logCount);

        viewModel.Dispose();
        manager.FailDownload(new InvalidOperationException("late download failure"));
        await trackedTask.Within();

        Assert.Same(downloadTask, trackedTask);
        Assert.Equal(0, errorCount);
        Assert.Equal(logCountBeforeDisposal, logCount);
        Assert.Null(viewModel.FinalError);
        Assert.Equal(UpdateState.Downloading, viewModel.State);
    }

    [Fact]
    public async Task ALateCheckResult_IsSuppressedAfterDispose()
    {
        var manager = new ControlledUpdateManager();
        var logCount = 0;
        var errorCount = 0;
        var options = new UpdateDialogOptions();
        options.LogEmitted += _ => Interlocked.Increment(ref logCount);
        options.ErrorOccurred += _ => Interlocked.Increment(ref errorCount);
        var viewModel = CreateViewModel(manager, _ => throw new InvalidOperationException("apply must not run"), options);
        var checkTask = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();
        var stateBeforeDisposal = viewModel.State;
        var logCountBeforeDisposal = Volatile.Read(ref logCount);

        viewModel.Dispose();
        manager.CompleteCheck(CreateUpdateInfo());
        await checkTask.Within();

        Assert.True(manager.IsInstalled);
        Assert.Equal(UpdateState.Checking, stateBeforeDisposal);
        Assert.Equal(logCountBeforeDisposal, logCount);
        Assert.Equal(0, errorCount);
        Assert.Equal(UpdateState.Checking, viewModel.State);
        Assert.Null(viewModel.AvailableTagName);
    }
}
