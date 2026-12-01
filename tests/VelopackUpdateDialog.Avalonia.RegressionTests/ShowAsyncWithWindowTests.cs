using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// UpdateDialogWindow.ShowAsync のうち、Window を生成して表示した後の経路。
[Collection(AvaloniaWindowCollection.Name)]
public class ShowAsyncWithWindowTests
{
    [AvaloniaFact]
    public async Task AnAvailableAutoCheck_ShowsTheWindowAndReturnsClosedWhenTheUserCloses()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        var stateWhileOpen = viewModel.State;
        var visibleWhileOpen = window.IsVisible;

        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateState.Available, stateWhileOpen);
        Assert.True(visibleWhileOpen);
        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
        Assert.Null(result.Error);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task AnIgnoredTagThatDiffersFromTheAvailableOne_StillShowsTheWindow()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        var options = new UpdateDialogOptions { IgnoredTagName = "v1.9.0" };
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, options, cancellationToken: Ct);
        var window = await probe.Opened.Within();

        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
    }

    [AvaloniaFact]
    public async Task AnUpToDateAutoCheckThatIsNotSuppressed_ShowsTheWindowAndReturnsUpToDate()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(null);
        var options = new UpdateDialogOptions { SuppressUpToDateOnAutoCheck = false };
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, options, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        var stateWhileOpen = viewModel.State;

        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateState.UpToDate, stateWhileOpen);
        Assert.Equal(UpdateOutcome.UpToDate, result.Outcome);
    }

    [AvaloniaFact]
    public async Task AnOwner_ShowsTheWindowAsItsDialog()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        var owner = new Window();
        owner.Show();
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(owner, manager, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var ownedWhileOpen = owner.OwnedWindows.Contains(window);

        window.Close();
        var result = await showTask.Within();
        owner.Close();

        Assert.True(ownedWhileOpen);
        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
    }

    [AvaloniaFact]
    public async Task AManualCheckThatFindsAnUpdate_ShowsCheckingThenAvailable()
    {
        var manager = new ControlledUpdateManager();
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, manualCheck: true, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        await manager.CheckStarted.Within();
        var stateWhileChecking = viewModel.State;

        manager.CompleteCheck(CreateUpdateInfo());
        await WaitForStateAsync(viewModel, UpdateState.Available);
        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateState.Checking, stateWhileChecking);
        Assert.Equal("v2.0.0", viewModel.AvailableTagName);
        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
    }

    [AvaloniaFact]
    public async Task AManualCheckThatFindsNothing_ShowsUpToDateAndReturnsUpToDate()
    {
        var manager = new ControlledUpdateManager();
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, manualCheck: true, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        await manager.CheckStarted.Within();

        manager.CompleteCheck(null);
        await WaitForStateAsync(viewModel, UpdateState.UpToDate);
        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateOutcome.UpToDate, result.Outcome);
    }

    [AvaloniaFact]
    public async Task AManualCheckThatFails_ShowsFailedAndReturnsTheException()
    {
        var manager = new ControlledUpdateManager();
        var failure = new InvalidOperationException("source unavailable");
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, manualCheck: true, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        await manager.CheckStarted.Within();

        manager.FailCheck(failure);
        await WaitForStateAsync(viewModel, UpdateState.Failed);
        window.Close();
        var result = await showTask.Within();

        Assert.Equal(UpdateOutcome.Failed, result.Outcome);
        Assert.Same(failure, result.Error);
    }

    [AvaloniaFact]
    public async Task AManualCheckCancelledByTheCaller_ClosesTheWindowAndReturnsCancelled()
    {
        var manager = new ControlledUpdateManager();
        using var cts = new CancellationTokenSource();
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, manualCheck: true, cancellationToken: cts.Token);
        var window = await probe.Opened.Within();
        await manager.CheckStarted.Within();

        await cts.CancelAsync();
        var result = await showTask.Within();
        manager.CompleteCheck(null);

        Assert.Equal(UpdateOutcome.Cancelled, result.Outcome);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task AUserCloseDuringAManualCheck_ReturnsClosedWithoutWaitingForTheCheck()
    {
        var manager = new ControlledUpdateManager();
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, manualCheck: true, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        await manager.CheckStarted.Within();

        window.Close();
        var result = await showTask.Within();
        manager.CompleteCheck(null);

        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
        Assert.Null(result.Error);
    }

    [AvaloniaFact]
    public async Task ACloseDuringDownload_ReturnsCancelledOnlyAfterTheDownloadFinishes()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        window.Close();
        // ダウンロードが続く間は ShowAsync が返らないこと。待ち時間は「返らない」ことの確認だけに使う。
        var first = await Task.WhenAny(showTask, Task.Delay(TimeSpan.FromMilliseconds(150), Ct));
        var completedBeforeDownloadFinished = ReferenceEquals(first, showTask);
        manager.CompleteDownload();
        var result = await showTask.Within();
        await downloadTask.Within();

        Assert.False(completedBeforeDownloadFinished);
        Assert.Equal(UpdateOutcome.Cancelled, result.Outcome);
    }

    [AvaloniaFact]
    public async Task ACloseDuringDownloadWhenDisallowed_KeepsTheWindowOpen()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        var options = new UpdateDialogOptions { AllowCloseDuringDownload = false };
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, options, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var viewModel = (UpdateDialogViewModel)window.DataContext!;
        var downloadTask = viewModel.DownloadAndApplyAsync();
        await manager.DownloadStarted.Within();

        window.Close();
        var visibleAfterRejectedClose = window.IsVisible;
        options.AllowCloseDuringDownload = true;
        window.Close();
        manager.CompleteDownload();
        var result = await showTask.Within();
        await downloadTask.Within();

        Assert.True(visibleAfterRejectedClose);
        Assert.Equal(UpdateOutcome.Cancelled, result.Outcome);
    }

    [AvaloniaFact]
    public async Task TheEscapeKey_ClosesTheWindow()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct);
        var window = await probe.Opened.Within();

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        var result = await showTask.Within();

        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task TheTitleBarCloseButton_ClosesTheWindow()
    {
        var manager = new ControlledUpdateManager();
        manager.CompleteCheck(CreateUpdateInfo());
        using var probe = new OpenedWindowProbe();
        var showTask = UpdateDialogWindow.ShowAsync(null, manager, cancellationToken: Ct);
        var window = await probe.Opened.Within();
        var closeButton = window.FindControl<Button>("BtnClose")!;

        closeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var result = await showTask.Within();

        Assert.Equal(UpdateOutcome.Closed, result.Outcome);
        Assert.False(window.IsVisible);
    }

    private static Task WaitForStateAsync(UpdateDialogViewModel viewModel, UpdateState expected)
    {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        viewModel.PropertyChanged += (_, _) =>
        {
            if (viewModel.State == expected)
            {
                reached.TrySetResult();
            }
        };
        if (viewModel.State == expected)
        {
            reached.TrySetResult();
        }

        return reached.Task.Within();
    }

    // ShowAsync は生成した Window を返さないため、開いた UpdateDialogWindow をイベントで受け取る。
    private sealed class OpenedWindowProbe : IDisposable
    {
        private readonly TaskCompletionSource<UpdateDialogWindow> _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly IDisposable _subscription;

        public OpenedWindowProbe()
        {
            _subscription = Window.WindowOpenedEvent.AddClassHandler<UpdateDialogWindow>((window, _) => _opened.TrySetResult(window));
        }

        public Task<UpdateDialogWindow> Opened => _opened.Task;

        public void Dispose()
        {
            _subscription.Dispose();
        }
    }
}
