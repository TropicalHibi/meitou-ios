using System.Diagnostics;

namespace Meitou.Ios.Trial;

/// <summary>
/// Logs how evenly the frames come and how hot iOS says the phone is, once every <see cref="Frames"/>, under the name <paramref name="source"/>.
/// </summary>
internal sealed class FrameTimes(string source)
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
    /// Counts a frame that just ended, with the GPU's time for one when it is known.
    /// </summary>
    public void Add(double? gpuMilliseconds = null)
    {
        long now = Stopwatch.GetTimestamp();
        double took = _last == 0 ? 0 : Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        _last = now;

        if (took > AwayMilliseconds) Console.WriteLine($"{source,-10}drawing again after {took / 1000:0.0} s");
        if (took is 0 or > AwayMilliseconds) return;

        _sum = (_sum.Count + 1, _sum.Total + took, Math.Max(_sum.Worst, took));
        if (_sum.Count < Frames) return;

        string gpu = gpuMilliseconds is { } time ? $", GPU {time:0.00} ms" : "";
        string heat = $", heat {NSProcessInfo.ProcessInfo.ThermalState}";
        Console.WriteLine($"{source,-10}{Frames} frames: {_sum.Total / Frames:0.00} ms each, {_sum.Worst:0.0} ms at most{gpu}{heat}");
        _sum = default;
    }
}
