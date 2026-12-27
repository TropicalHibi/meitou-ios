using System.Diagnostics;

namespace Meitou.Ios.Trial;

/// <summary>
/// Logs how evenly the frames come, how long .NET's memory cleanup stopped the game and how hot iOS says the phone is, once every <see cref="Frames"/> and
/// after a gap, under the name <paramref name="source"/>.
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
    /// How long the memory cleanup had stopped the game by the last line.
    /// </summary>
    private TimeSpan _stopped = GC.GetTotalPauseDuration();

    /// <summary>
    /// Counts a frame that just ended, with the GPU's time for one when it is known.
    /// </summary>
    public void Add(double? gpuMilliseconds = null)
    {
        long now = Stopwatch.GetTimestamp();
        double took = _last == 0 ? 0 : Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        _last = now;

        if (took > AwayMilliseconds) Write($"drawing again after {took / 1000:0.0} s");
        if (took is 0 or > AwayMilliseconds) return;

        _sum = (_sum.Count + 1, _sum.Total + took, Math.Max(_sum.Worst, took));
        if (_sum.Count < Frames) return;

        string gpu = gpuMilliseconds is { } time ? $", GPU {time:0.00} ms" : "";
        string heat = $", heat {NSProcessInfo.ProcessInfo.ThermalState}";
        Write($"{Frames} frames: {_sum.Total / Frames:0.00} ms each, {_sum.Worst:0.0} ms at most{gpu}{heat}");
        _sum = default;
    }

    /// <summary>
    /// Writes a line with the time of day and how long the memory cleanup stopped the game since the line before.
    /// </summary>
    private void Write(string text)
    {
        TimeSpan stopped = GC.GetTotalPauseDuration();
        Console.WriteLine($"{source,-10}{text}, cleanup {(stopped - _stopped).TotalMilliseconds:0} ms, at {DateTime.Now:HH:mm:ss}");
        _stopped = stopped;
    }
}
