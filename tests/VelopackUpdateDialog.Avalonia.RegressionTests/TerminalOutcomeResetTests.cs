using Xunit;
using static VelopackUpdateDialog.TestSupport;

namespace VelopackUpdateDialog;

// 新しい操作が、前回の失敗を引き継がずに結果を確定し直す。
public class TerminalOutcomeResetTests
{
    [Fact]
    public async Task ASuccessfulRecheck_ReplacesThePreviousFailure()
    {
        var manager = new ControlledUpdateManager();
        using var viewModel = CreateViewModel(manager, _ => { });
        viewModel.SetFailed(new InvalidOperationException("previous check failure"));
        var checkTask = viewModel.CheckAsync(cancellationToken: Ct);
        await manager.CheckStarted.Within();

        var outcomeWhileChecking = viewModel.FinalOutcome;
        var errorWhileChecking = viewModel.FinalError;
        var messageWhileChecking = viewModel.ErrorMessage;
        manager.CompleteCheck(null);
        await checkTask.Within();

        Assert.Equal(UpdateOutcome.Closed, outcomeWhileChecking);
        Assert.Null(errorWhileChecking);
        Assert.Null(messageWhileChecking);
        Assert.Equal(UpdateState.UpToDate, viewModel.State);
        Assert.True(viewModel.TryOnClosing());
        Assert.Equal(UpdateOutcome.UpToDate, viewModel.FinalOutcome);
    }

    [Fact]
    public void ADirectAvailableState_ReplacesThePreviousFailure()
    {
        using var viewModel = CreateViewModel(new ControlledUpdateManager(), _ => { });
        viewModel.SetFailed(new InvalidOperationException("previous direct failure"));

        viewModel.SetAvailable(CreateUpdateInfo());
        var outcomeAfterSet = viewModel.FinalOutcome;
        var errorAfterSet = viewModel.FinalError;
        var messageAfterSet = viewModel.ErrorMessage;
        var accepted = viewModel.TryOnClosing();

        Assert.Equal(UpdateOutcome.Closed, outcomeAfterSet);
        Assert.Null(errorAfterSet);
        Assert.Null(messageAfterSet);
        Assert.True(accepted);
        Assert.Equal(UpdateOutcome.Closed, viewModel.FinalOutcome);
    }
}
