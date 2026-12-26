namespace Meitou.Ios.Checks;

/// <summary>
/// A clock that a check sets by hand.
/// </summary>
internal sealed class HandClock : TimeProvider
{
    /// <summary>
    /// The time since the clock was made.
    /// </summary>
    public TimeSpan Now { get; set; }

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp() => Now.Ticks;
}
