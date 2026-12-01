using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// UI スレッドへ積んだ callback が、close や次のダウンロードより後に走っても結果を壊さない。
public class DeferredCallbackTests
{
    [Fact]
    public async Task ADeferredApplyCompletion_SurvivesAClose()
    {
        var manager = new ControlledUpdateManager();
        var callbacks = new Queue<Action>();
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        using var viewModel = CreateViewModel(manager, _ => { }, options, callbacks.Enqueue);
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.CompleteDownload();
        await downloadTask.Within();

        var queuedCount = callbacks.Count;
        var outcomeBeforeCallback = viewModel.FinalOutcome;
        var stateBeforeCallback = viewModel.State;
        var acceptedBeforeCallback = viewModel.TryOnClosing();
        callbacks.Dequeue()();

        Assert.Equal(1, queuedCount);
        Assert.Equal(UpdateOutcome.Updated, outcomeBeforeCallback);
        Assert.Equal(UpdateState.Downloading, stateBeforeCallback);
        Assert.True(acceptedBeforeCallback);
        Assert.Equal(UpdateOutcome.Updated, viewModel.FinalOutcome);
    }

    [Fact]
    public async Task ADeferredDownloadFailure_SurvivesAClose()
    {
        var manager = new ControlledUpdateManager();
        var callbacks = new Queue<Action>();
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        using var viewModel = CreateViewModel(
            manager,
            _ => throw new InvalidOperationException("apply must not run"),
            options,
            callbacks.Enqueue);
        viewModel.SetAvailable(CreateUpdateInfo());
        var failure = new InvalidOperationException("deferred download failure");
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.FailDownload(failure);
        await downloadTask.Within();

        var queuedCount = callbacks.Count;
        var outcomeBeforeCallback = viewModel.FinalOutcome;
        var errorBeforeCallback = viewModel.FinalError;
        var acceptedBeforeCallback = viewModel.TryOnClosing();
        callbacks.Dequeue()();

        Assert.Equal(1, queuedCount);
        Assert.Equal(UpdateOutcome.Failed, outcomeBeforeCallback);
        Assert.Same(failure, errorBeforeCallback);
        Assert.True(acceptedBeforeCallback);
        Assert.Equal(UpdateOutcome.Failed, viewModel.FinalOutcome);
        Assert.Same(failure, viewModel.FinalError);
    }

    [Fact]
    public async Task ADeferredApplyFailure_SurvivesAClose()
    {
        var manager = new ControlledUpdateManager();
        var callbacks = new Queue<Action>();
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        var failure = new InvalidOperationException("deferred apply failure");
        using var viewModel = CreateViewModel(manager, _ => throw failure, options, callbacks.Enqueue);
        viewModel.SetAvailable(CreateUpdateInfo());
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.CompleteDownload();
        await downloadTask.Within();

        var queuedCount = callbacks.Count;
        var outcomeBeforeCallback = viewModel.FinalOutcome;
        var errorBeforeCallback = viewModel.FinalError;
        var acceptedBeforeCallback = viewModel.TryOnClosing();
        callbacks.Dequeue()();

        Assert.Equal(1, queuedCount);
        Assert.Equal(UpdateOutcome.Failed, outcomeBeforeCallback);
        Assert.Same(failure, errorBeforeCallback);
        Assert.True(acceptedBeforeCallback);
        Assert.Equal(UpdateOutcome.Failed, viewModel.FinalOutcome);
        Assert.Same(failure, viewModel.FinalError);
    }

    [Fact]
    public async Task APreviousDownloadsSuccessCallbacks_DoNotMutateTheNewDownload()
    {
        var manager = new ControlledUpdateManager();
        var callbacks = new Queue<Action>();
        using var viewModel = CreateViewModel(manager, _ => { }, postToUi: callbacks.Enqueue);
        viewModel.SetAvailable(CreateUpdateInfo());
        var firstDownload = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.ReportProgress(42);
        manager.CompleteDownload();
        await firstDownload.Within();
        var queuedCount = callbacks.Count;
        manager.PrepareNextDownload();
        viewModel.SetAvailable(CreateUpdateInfo());

        callbacks.Dequeue()();
        var progressAfterOldProgress = viewModel.DownloadProgress;
        callbacks.Dequeue()();
        var stateAfterOldSuccess = viewModel.State;
        var outcomeAfterOldSuccess = viewModel.FinalOutcome;
        var secondDownload = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        Assert.Equal(2, queuedCount);
        Assert.Equal(0, progressAfterOldProgress);
        Assert.Equal(UpdateState.Available, stateAfterOldSuccess);
        Assert.Equal(UpdateOutcome.Closed, outcomeAfterOldSuccess);
        Assert.Equal(0, viewModel.DownloadProgress);
        Assert.Equal(UpdateState.Downloading, viewModel.State);
        Assert.True(viewModel.TryOnClosing());
        manager.CompleteDownload();
        await secondDownload.Within();
    }

    [Fact]
    public async Task APreviousDownloadsFailureCallback_DoesNotMutateTheNewDownload()
    {
        var manager = new ControlledUpdateManager();
        var callbacks = new Queue<Action>();
        using var viewModel = CreateViewModel(manager, _ => { }, postToUi: callbacks.Enqueue);
        viewModel.SetAvailable(CreateUpdateInfo());
        var firstDownload = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();
        manager.FailDownload(new InvalidOperationException("previous download failure"));
        await firstDownload.Within();
        var queuedCount = callbacks.Count;
        manager.PrepareNextDownload();
        viewModel.SetAvailable(CreateUpdateInfo());
        var secondDownload = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        callbacks.Dequeue()();

        Assert.Equal(1, queuedCount);
        Assert.Equal(UpdateState.Downloading, viewModel.State);
        Assert.Equal(UpdateOutcome.Closed, viewModel.FinalOutcome);
        Assert.Null(viewModel.FinalError);
        Assert.Null(viewModel.ErrorMessage);
        Assert.True(viewModel.TryOnClosing());
        manager.CompleteDownload();
        await secondDownload.Within();
    }
}
