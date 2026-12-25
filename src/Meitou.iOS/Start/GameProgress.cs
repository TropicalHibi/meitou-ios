using System.Diagnostics;
using Meitou.Game.Rendering.Metal;
using Meitou.Ios.Checks;
using Meitou.Ios.Trial;

namespace Meitou.Ios.Start;

/// <summary>
/// Logs how the game's start goes, from the names the game handles its events under: how long each loading step took, with the time spent on shaders and
/// the memory in use at its end, then the frames' times. Game thread. <paramref name="shown"/> is called once, when the picture has stood for a while.
/// </summary>
internal sealed class GameProgress(Action shown)
{
    /// <summary>
    /// The name of the game's own frames, once it has loaded.
    /// </summary>
    public const string Frame = "a frame";

    /// <summary>
    /// The name of a wait in the middle of something else.
    /// </summary>
    private const string Wait = "a wait";

    /// <summary>
    /// The frames after which the loading screen is gone and the picture counts as shown: about two seconds.
    /// </summary>
    private const int FramesToShow = 120;

    /// <summary>
    /// The frames' times, for the log.
    /// </summary>
    private readonly FrameTimes _times = new("phone");

    /// <summary>
    /// What the game does now, since when (Stopwatch ticks) and the shader time by then in milliseconds.
    /// </summary>
    private (string Name, long Since, double Shaders) _step = ("the start", Stopwatch.GetTimestamp(), 0);

    /// <summary>
    /// The frames so far.
    /// </summary>
    private int _frames;

    /// <summary>
    /// The game handled its events under this name.
    /// </summary>
    public void Note(string during)
    {
        if (during == Wait) return;
        if (during != _step.Name) EndStep(during);
        if (during != Frame) return;

        _times.Add();
        if (++_frames == FramesToShow) shown();
    }

    /// <summary>
    /// Logs the step that ended and begins the next.
    /// </summary>
    private void EndStep(string next)
    {
        double shaders = MetalStage.CompileMilliseconds;
        double took = Stopwatch.GetElapsedTime(_step.Since).TotalSeconds;
        Console.WriteLine($"phone     {_step.Name} took {took:0.00} s, shaders {shaders - _step.Shaders:0} ms, memory {MemoryUse.Describe()}");
        _step = (next, Stopwatch.GetTimestamp(), shaders);
    }
}
