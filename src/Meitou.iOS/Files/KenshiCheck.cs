using Meitou.Ios.Checks;

namespace Meitou.Ios.Files;

/// <summary>
/// Runs the check of the player's Kenshi folder on a thread of its own, again and again while the files are still being copied, and hands each text for
/// the player to <paramref name="show"/>, and the folder to <paramref name="ready"/> when all is there, on that thread. Its log is
/// <c>kenshi-files.log</c> beside the app's.
/// </summary>
internal sealed class KenshiCheck(Action<string> show, Action<string> ready)
{
    /// <summary>
    /// How long the files must stay the same to count as copied.
    /// </summary>
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The log of this launch, opened by the first check.
    /// </summary>
    private CheckLog? _log;

    /// <summary>
    /// 1 while a check runs.
    /// </summary>
    private int _running;

    /// <summary>
    /// Whether the last check found everything.
    /// </summary>
    private volatile bool _ready;

    /// <summary>
    /// Checks when the app comes back to the front, unless all was found before.
    /// </summary>
    public void StartUnlessReady()
    {
        if (!_ready) Start();
    }

    /// <summary>
    /// Starts a check, unless one runs.
    /// </summary>
    public void Start()
    {
        if (Interlocked.Exchange(ref _running, 1) == 1) return;

        Thread thread = new(Run) { IsBackground = true, Name = "Kenshi files" };
        thread.Start();
    }

    /// <summary>
    /// The thread: a failure is shown and logged, and the next check can still run.
    /// </summary>
    private void Run()
    {
        try
        {
            show(KenshiMessage.Checking);
            _log ??= new CheckLog(PhoneFolders.Documents, "kenshi-files");
            CheckUntilCopied(_log);
        }
        catch (Exception e)
        {
            _ready = false;
            Console.Error.WriteLine(e);
            _log?.Write("FAIL " + e);
            show(KenshiMessage.Failed(e));
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    /// <summary>
    /// Checks until the files no longer change.
    /// </summary>
    private void CheckUntilCopied(CheckLog log)
    {
        KenshiFolder kenshi = new(PhoneFolders.Documents, Settle);
        KenshiReport report;

        do
        {
            report = kenshi.Check(log);
            if (report.Folder is { } folder) BackupMark.Exclude(folder, log);

            _ready = report.State == KenshiState.Ready;
            show(KenshiMessage.For(report));
            if (_ready) ready(report.Folder!);
        }
        while (report.State == KenshiState.Copying);
    }
}
