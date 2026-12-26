namespace Meitou.Ios.Display;

/// <summary>
/// Holds the game's frames to a limit: one starts at each tick of the screen, which comes at the rate that was asked for. Ticks come from the main
/// thread, the frames wait on the game thread.
/// </summary>
internal sealed class FrameTicks
{
    /// <summary>
    /// The limit a new player starts with, in frames a second.
    /// </summary>
    public const int Default = 60;

    /// <summary>
    /// The least and the most frames a second to choose from.
    /// </summary>
    public const int Least = 30, Most = 120;

    /// <summary>
    /// How long a frame waits for a tick at most: iOS sends none while the app is not in front, and that must not hold the game thread for good.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// The rates from <see cref="Least"/> to <see cref="Most"/> that an iPhone's ProMotion screen can show (docs/ios-port.md "The platform's parts").
    /// </summary>
    private static readonly int[] Rates = [Least, 40, 48, 60, 80, Most];

    /// <summary>
    /// Set by a tick no frame has used yet. A frame that took longer than a tick finds it set and starts at once; more ticks do not add up.
    /// </summary>
    private readonly AutoResetEvent _tick = new(false);

    /// <summary>
    /// The frames a second the ticks come at; 0: the frames do not wait.
    /// </summary>
    private volatile int _limit;

    /// <summary>
    /// See <see cref="_limit"/>.
    /// </summary>
    public int Limit
    {
        get => _limit;
        set => _limit = value;
    }

    /// <summary>
    /// The rate the screen can show that is nearest to <paramref name="wanted"/> frames a second, the lower of two as near; 0 (no limit) stays. More than
    /// <see cref="Most"/> is no choice of the player's but a value made for desktops, such as Restore defaults' 240: <see cref="Default"/>.
    /// </summary>
    public static int Nearest(int wanted) => wanted switch
    {
        <= 0 => 0,
        > Most => Default,
        _ => Rates.MinBy(rate => Math.Abs(rate - wanted)),
    };

    /// <summary>
    /// The screen's tick. Main thread.
    /// </summary>
    public void Tick() => _tick.Set();

    /// <summary>
    /// Waits for the next tick, unless there is no limit or one has come since the last frame. Game thread.
    /// </summary>
    public void Wait()
    {
        if (_limit > 0) _tick.WaitOne(Patience);
    }
}
