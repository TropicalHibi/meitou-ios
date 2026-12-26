namespace Meitou.Ios.Start;

/// <summary>
/// Decides when to collect unused managed objects before .NET would. .NET sizes its heap by the phone's memory and lets it grow far past what the game
/// uses, up to the limit at which iOS ends the app (docs/ios-port.md "Runtime settings").
/// </summary>
internal sealed class MemoryPressure
{
    /// <summary>
    /// The bytes iOS still gives the app below which a collection is worth its time.
    /// </summary>
    public const long Tight = 2048L << 20;

    /// <summary>
    /// The growth of the managed heap in bytes, since its smallest size after the last collection, that makes another one worthwhile.
    /// </summary>
    public const long Growth = 256L << 20;

    /// <summary>
    /// The smallest managed heap since the last collection this asked for; null before the first look.
    /// </summary>
    private long? _smallest;

    /// <summary>
    /// Whether to collect now, with <paramref name="left"/> bytes left (null: unknown) and a managed heap of <paramref name="heap"/> bytes.
    /// </summary>
    public bool Collects(long? left, long heap)
    {
        _smallest = Math.Min(_smallest ?? heap, heap);
        if (left is not < Tight || heap - _smallest < Growth) return false;

        _smallest = heap;
        return true;
    }
}
