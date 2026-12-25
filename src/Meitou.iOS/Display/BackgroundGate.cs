namespace Meitou.Ios.Display;

/// <summary>
/// Holds the game's GPU work while the app is in the background, where iOS allows none. The main thread closes and opens it. The game thread rests at it
/// between two frames, and work it sends in the middle of one, or while it loads, waits for the app to be back: it comes late instead of being lost.
/// </summary>
internal sealed class BackgroundGate
{
    /// <summary>
    /// Guards the state below, and is held while work is sent: none is on its way once <see cref="Close"/> returns.
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    /// The app is leaving or away.
    /// </summary>
    private bool _closed;

    /// <summary>
    /// The app is leaving or away: start no frame.
    /// </summary>
    public bool IsClosed
    {
        get
        {
            lock (_lock) return _closed;
        }
    }

    /// <summary>
    /// Main thread: nothing is sent from now on.
    /// </summary>
    public void Close()
    {
        lock (_lock) _closed = true;
    }

    /// <summary>
    /// Main thread: lets everyone go on.
    /// </summary>
    public void Open()
    {
        lock (_lock)
        {
            _closed = false;
            Monitor.PulseAll(_lock);
        }
    }

    /// <summary>
    /// Goes straight through while the gate is open, else stays until it opens; true when it was held.
    /// </summary>
    public bool Pass()
    {
        lock (_lock)
        {
            bool held = _closed;
            while (_closed) Monitor.Wait(_lock);

            return held;
        }
    }

    /// <summary>
    /// Has <paramref name="send"/> send <paramref name="work"/>, once the gate is open. From any thread.
    /// </summary>
    public void Send<T>(T work, Action<T> send)
    {
        lock (_lock)
        {
            while (_closed) Monitor.Wait(_lock);

            send(work);
        }
    }
}
