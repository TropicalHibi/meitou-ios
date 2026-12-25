using Meitou.Ios.Checks;

// SharpMetal marks its types as macOS only. The Metal calls it makes are the same on iOS.
#pragma warning disable CA1416

namespace Meitou.Ios.Display;

/// <summary>
/// The cost of a Metal call through SharpMetal. iOS cannot compile code while the app runs, so a call that was not compiled ahead is interpreted.
/// </summary>
internal static class MetalCalls
{
    /// <summary>
    /// The calls timed.
    /// </summary>
    private const int Calls = 100_000;

    /// <summary>
    /// The average time of a call that does next to nothing in Metal.
    /// </summary>
    public static string AverageTime(PhoneDisplay display) => Timing.Average(Calls, () => _ = display.Device.HasUnifiedMemory);
}
