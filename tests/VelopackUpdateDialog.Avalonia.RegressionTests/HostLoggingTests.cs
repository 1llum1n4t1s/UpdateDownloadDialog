using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

public class HostLoggingTests
{
    [Fact]
    public void StateChangesWarningsAndFailures_AreReturnedToTheHost()
    {
        var entries = new List<UpdateDialogLogEntry>();
        var errorCount = 0;
        var options = new UpdateDialogOptions();
        options.LogEmitted += _ => throw new InvalidOperationException("a log sink must not break the update flow");
        options.LogEmitted += entries.Add;
        options.ErrorOccurred += _ => errorCount++;
        using var viewModel = CreateViewModel(
            new ControlledUpdateManager(),
            _ => throw new InvalidOperationException("apply must not run"),
            options);
        var failure = new InvalidOperationException("host-visible failure");

        viewModel.SetUpToDate();
        viewModel.SetFailed(failure);
        viewModel.State = UpdateState.Available;
        var noOpTask = viewModel.DownloadAndApplyAsync();

        Assert.True(noOpTask.IsCompletedSuccessfully);
        Assert.Contains(entries, entry =>
            entry.Level == UpdateDialogLogLevel.Information
            && entry.Message == "State changed to UpToDate.");
        Assert.Contains(entries, entry =>
            entry.Level == UpdateDialogLogLevel.Warning
            && entry.Message.StartsWith("DownloadAndApplyAsync was called without UpdateInfo", StringComparison.Ordinal));
        Assert.Contains(entries, entry =>
            entry.Level == UpdateDialogLogLevel.Error
            && ReferenceEquals(entry.Exception, failure));
        Assert.Equal(1, errorCount);
    }
}
