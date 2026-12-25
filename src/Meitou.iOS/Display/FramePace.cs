namespace Meitou.Ios.Display;

/// <summary>
/// Spreads the frames evenly at <paramref name="perSecond"/>, fewer than the screen shows, to spare battery and heat. Game thread.
/// </summary>
internal sealed class FramePace(int perSecond, TimeProvider clock)
{
    /// <summary>
    /// The time between two frames, in the clock's ticks.
    /// </summary>
    private readonly long _period = clock.TimestampFrequency / perSecond;

    /// <summary>
    /// When the next frame is due, in the clock's ticks; null before the first.
    /// </summary>
    private long? _due;

    /// <summary>
    /// How long to wait before the next frame. One that is late by a whole frame or more, as after a loading step, starts the pace anew.
    /// </summary>
    public TimeSpan Next()
    {
        long now = clock.GetTimestamp();
        long due = _due is { } planned && now < planned + _period ? planned : now;
        _due = due + _period;

        return due > now ? clock.GetElapsedTime(now, due) : TimeSpan.Zero;
    }
}
