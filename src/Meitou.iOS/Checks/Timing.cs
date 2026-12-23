using System.Diagnostics;
using System.Globalization;

namespace Meitou.Ios.Checks;

/// <summary>
/// Times for the log. They are reported, never judged: slow does not fail a check.
/// </summary>
internal static class Timing
{
    /// <summary>
    /// The time since a <see cref="Stopwatch"/> timestamp, in milliseconds.
    /// </summary>
    public static string Since(long start) =>
        Stopwatch.GetElapsedTime(start).TotalMilliseconds.ToString("0.000", CultureInfo.InvariantCulture) + " ms";

    /// <summary>
    /// The time <paramref name="action"/> takes once, in milliseconds.
    /// </summary>
    public static string Once(Action action)
    {
        long start = Stopwatch.GetTimestamp();
        action();
        return Since(start);
    }

    /// <summary>
    /// The average time of <paramref name="count"/> calls of <paramref name="action"/>, in nanoseconds.
    /// </summary>
    public static string Average(int count, Action action)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) action();

        double nanoseconds = Stopwatch.GetElapsedTime(start).TotalNanoseconds / count;
        return nanoseconds.ToString("0", CultureInfo.InvariantCulture) + " ns";
    }
}
