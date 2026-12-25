using Meitou.Game.Host;

namespace Meitou.Ios.Start;

/// <summary>
/// Has the game save when the app is left, since iOS may end it in the background without a word. <paramref name="stayAwake"/> asks iOS for the time to
/// finish, and its result gives it back.
/// </summary>
internal sealed class LeaveSave(GamePlatform platform, Func<Action> stayAwake, TimeProvider clock)
{
    /// <summary>
    /// The least time between two saves: Control Center and every message pulled down cover the app too.
    /// </summary>
    private static readonly TimeSpan Least = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Guards the state below: the answer comes from another thread.
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    /// A save is asked for and not finished.
    /// </summary>
    private bool _asked;

    /// <summary>
    /// When the last save was asked for that was written, in the clock's ticks; null before the first.
    /// </summary>
    private long? _saved;

    /// <summary>
    /// Asks for a save, unless one is under way or was made less than a minute ago. Main thread.
    /// </summary>
    public void Ask()
    {
        lock (_lock)
        {
            if (_asked || (_saved is { } last && clock.GetElapsedTime(last) < Least)) return;

            _asked = true;
        }

        long asked = clock.GetTimestamp();
        Action rest = stayAwake();
        platform.AskForSave(written => Finish(written, asked, rest));
    }

    /// <summary>
    /// The app is away and the game rests: a save it has not begun would only come after the return. Main thread.
    /// </summary>
    public void Withdraw() => platform.TakeSaveAsked()?.Invoke(false);

    /// <summary>
    /// The save is on disk, or there is none.
    /// </summary>
    private void Finish(bool written, long asked, Action rest)
    {
        lock (_lock)
        {
            _asked = false;
            if (written) _saved = asked;
        }

        string result = written ? "written" : "not made";
        Console.WriteLine($"phone     save on leaving the app: {result} after {clock.GetElapsedTime(asked).TotalMilliseconds:0} ms");
        rest();
    }
}
