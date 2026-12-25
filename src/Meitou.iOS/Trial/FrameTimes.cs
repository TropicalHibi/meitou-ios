using System.Diagnostics;

namespace Meitou.Ios.Trial;

/// <summary>
/// Logs how evenly the frames come, once every <see cref="Frames"/>.
/// </summary>
internal sealed class FrameTimes
{
    /// <summary>
    /// Frames per line in the log: ten seconds at 60 a second.
    /// </summary>
    private const int Frames = 600;

    /// <summary>
    /// A gap in milliseconds that is no slow frame: the app was away.
    /// </summary>
    private const double AwayMilliseconds = 500;

    /// <summary>
    /// When the last frame ended (Stopwatch ticks); 0 before the first.
    /// </summary>
    private long _last;

    /// <summary>
    /// The frames counted since the last line, and the milliseconds they took together and at most.
    /// </summary>
    private (int Count, double Total, double Worst) _sum;

    /// <summary>
    /// Counts a frame that just ended.
    /// </summary>
    public void Add(double gpuMilliseconds)
    {
        long now = Stopwatch.GetTimestamp();
        double took = _last == 0 ? 0 : Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        _last = now;

        if (took > AwayMilliseconds) Console.WriteLine($"trial     drawing again after {took / 1000:0.0} s");
        if (took is 0 or > AwayMilliseconds) return;

        _sum = (_sum.Count + 1, _sum.Total + took, Math.Max(_sum.Worst, took));
        if (_sum.Count < Frames) return;

        Console.WriteLine($"trial     {Frames} frames: {_sum.Total / Frames:0.00} ms each, {_sum.Worst:0.0} ms at most, GPU {gpuMilliseconds:0.00} ms");
        _sum = default;
    }
}
