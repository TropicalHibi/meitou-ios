namespace Meitou.Ios.Display;

/// <summary>
/// Holds the game thread while the app is in the background, where iOS allows no GPU work. The main thread closes and opens it; the game thread stops
/// at it between two frames, so nothing it draws is cut off.
/// </summary>
internal sealed class BackgroundGate
{
    /// <summary>
    /// Guards the two states below; a change of either wakes who waits for it.
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    /// The app is leaving or away.
    /// </summary>
    private bool _closed;

    /// <summary>
    /// The game thread waits in <see cref="Pass"/>, with its GPU work handed over.
    /// </summary>
    private bool _held;

    /// <summary>
    /// The game thread has ended: there is nothing to wait for any more.
    /// </summary>
    private bool _ended;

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
    /// Main thread: closes the gate and waits until the game thread is held there or has ended; false when that took longer than
    /// <paramref name="patience"/>.
    /// </summary>
    public bool Close(TimeSpan patience)
    {
        lock (_lock)
        {
            _closed = true;
            long deadline = Environment.TickCount64 + (long)patience.TotalMilliseconds;

            while (!_held && !_ended)
            {
                long left = deadline - Environment.TickCount64;
                if (left <= 0 || !Monitor.Wait(_lock, (int)left)) return _held || _ended;
            }

            return true;
        }
    }

    /// <summary>
    /// Main thread: lets the game thread go on.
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
    /// Game thread: it ends, so nobody will come to the gate again.
    /// </summary>
    public void End()
    {
        lock (_lock)
        {
            _ended = true;
            Monitor.PulseAll(_lock);
        }
    }

    /// <summary>
    /// Game thread: goes straight through while the gate is open. Else hands the GPU work over with <paramref name="finishWork"/> and stays until
    /// the gate opens; true when it was held.
    /// </summary>
    public bool Pass(Action finishWork)
    {
        if (!IsClosed) return false;

        finishWork();

        lock (_lock)
        {
            _held = true;
            Monitor.PulseAll(_lock);
            while (_closed) Monitor.Wait(_lock);

            _held = false;
        }

        return true;
    }
}
