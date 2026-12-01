using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace VelopackUpdateDialog;

// ネットワークへ出る UpdateManager の境界を、テストが完了順序を決める fake に置き換える。
internal sealed class ControlledUpdateManager : UpdateManager
{
    private readonly TaskCompletionSource<UpdateInfo?> _checkCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _checkStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _downloadCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _downloadStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Action<int>? _downloadProgress;
    private int _checkCount;

    public ControlledUpdateManager()
        : base(
            new SimpleWebSource("https://example.invalid"),
            null,
            new TestVelopackLocator("RegressionTests", "1.0.0", AppContext.BaseDirectory))
    {
    }

    public Task CheckStarted => _checkStarted.Task;

    public Task DownloadStarted => _downloadStarted.Task;

    public int CheckCount => Volatile.Read(ref _checkCount);

    public bool Installed { get; set; } = true;

    public override bool IsInstalled => Installed;

    public override async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        Interlocked.Increment(ref _checkCount);
        _checkStarted.TrySetResult();
        return await _checkCompletion.Task.ConfigureAwait(false);
    }

    public override async Task DownloadUpdatesAsync(
        UpdateInfo updates,
        Action<int>? progress = null,
        CancellationToken cancelToken = default)
    {
        _downloadStarted.TrySetResult();
        _downloadProgress = progress;
        await _downloadCompletion.Task.ConfigureAwait(false);
    }

    public void PrepareNextDownload()
    {
        if (!_downloadCompletion.Task.IsCompleted)
        {
            throw new InvalidOperationException("the current controlled download has not completed");
        }

        _downloadCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _downloadStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _downloadProgress = null;
    }

    public void ReportProgress(int progress)
    {
        _downloadProgress?.Invoke(progress);
    }

    public void CompleteDownload()
    {
        _downloadCompletion.TrySetResult();
    }

    public void CompleteCheck(UpdateInfo? updateInfo)
    {
        _checkCompletion.TrySetResult(updateInfo);
    }

    public void FailCheck(Exception exception)
    {
        _checkCompletion.TrySetException(exception);
    }

    public void FailDownload(Exception exception)
    {
        _downloadCompletion.TrySetException(exception);
    }
}
