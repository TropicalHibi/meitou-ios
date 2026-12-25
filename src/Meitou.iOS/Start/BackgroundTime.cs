namespace Meitou.Ios.Start;

/// <summary>
/// Asks iOS to let the app run on for a while after it was left, about half a minute at most, until the work it is for is done.
/// </summary>
internal sealed class BackgroundTime
{
    /// <summary>
    /// The app.
    /// </summary>
    private readonly UIApplication _app = UIApplication.SharedApplication;

    /// <summary>
    /// iOS's number for the time asked for.
    /// </summary>
    private nint _task;

    /// <summary>
    /// Starts the time. Main thread; iOS ends it there as well when it takes too long.
    /// </summary>
    private BackgroundTime() => _task = _app.BeginBackgroundTask("Save", () =>
    {
        Console.WriteLine("phone     iOS gives no more time for the save");
        End();
    });

    /// <summary>
    /// Asks for the time; the result gives it back, once, from any thread.
    /// </summary>
    public static Action Begin() => new BackgroundTime().End;

    /// <summary>
    /// Gives the time back. iOS ends an app that does not.
    /// </summary>
    private void End()
    {
        nint task = Interlocked.Exchange(ref _task, UIApplication.BackgroundTaskInvalid);
        if (task != UIApplication.BackgroundTaskInvalid) _app.EndBackgroundTask(task);
    }
}
