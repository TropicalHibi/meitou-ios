namespace Meitou.Ios.Bench;

/// <summary>
/// One run of the benchmark, kept on disk while it goes on, so that the next start knows of a run that iOS cut off.
/// </summary>
/// <param name="Preset">The graphics preset.</param>
/// <param name="App">The app's version with its commit.</param>
/// <param name="System">The version of iOS.</param>
/// <param name="HeatBefore">The heat level at the start.</param>
/// <param name="Heat">The highest heat level so far.</param>
/// <param name="Memory">The highest memory use so far, in bytes, loading included.</param>
/// <param name="MemoryLimit">The memory in bytes at which iOS ends the app; null when unknown.</param>
/// <param name="Changed">The player's launch-options.txt changed what ran.</param>
/// <param name="PluggedIn">The phone was on the cable at some time in the run, as it is with the phone test script: charging warms it.</param>
/// <param name="Left">The app went to the background during the run, which stops the game and so spoils its times.</param>
/// <param name="LowPower">Low Power Mode was on at some time in the run, which slows the phone.</param>
/// <param name="Result">What the game measured; null until it is done.</param>
internal sealed record BenchmarkRun(BenchmarkPreset Preset, string App, string System, HeatLevel HeatBefore, HeatLevel Heat, long Memory,
    long? MemoryLimit, bool Changed, bool PluggedIn = false, bool Left = false, bool LowPower = false, FlightResult? Result = null)
{
    /// <summary>
    /// The growth of the memory use in bytes that is worth writing the run to disk again.
    /// </summary>
    private const long MemoryStep = 64 << 20;

    /// <summary>
    /// Whether the run can stand beside those of other phones: a finished one by its numbers, one that iOS cut off by how it ended. The phone test script
    /// reads it from the file.
    /// </summary>
    public bool Comparable => !Changed && !Left && (Result is null || (!LowPower && Result.TownWasReady));

    /// <summary>
    /// The run with a new reading of the heat, the memory use, the cable and Low Power Mode.
    /// </summary>
    public BenchmarkRun With(HeatLevel heat, long memory, bool pluggedIn, bool lowPower) => this with
    {
        Heat = heat > Heat ? heat : Heat,
        Memory = Math.Max(memory, Memory),
        PluggedIn = PluggedIn || pluggedIn,
        LowPower = LowPower || lowPower,
    };

    /// <summary>
    /// Whether this run tells enough more than <paramref name="saved"/>, the one on disk, to be written.
    /// </summary>
    public bool IsNews(BenchmarkRun saved) =>
        Heat != saved.Heat || PluggedIn != saved.PluggedIn || LowPower != saved.LowPower || Memory - saved.Memory >= MemoryStep;
}

/// <summary>
/// What the game measured in the flight over the town, without the seconds before it in which the town settles.
/// </summary>
/// <param name="Fps">The average frames a second.</param>
/// <param name="LongestMilliseconds">The longest time between two frames.</param>
/// <param name="Resolution">The size the game drew at, such as 1920x1080.</param>
/// <param name="SettleSeconds">How long the town took to settle before the flight.</param>
internal sealed record FlightResult(double Fps, double LongestMilliseconds, string Resolution, double SettleSeconds)
{
    /// <summary>
    /// The longest settling in seconds of a town whose walking maps were there: the game settles for 15, and longer only while the town still fills.
    /// </summary>
    private const double ReadySeconds = 20;

    /// <summary>
    /// Whether the town's walking maps were there. The game keeps them, but builds them anew after some updates, which slows the flight too.
    /// </summary>
    public bool TownWasReady => SettleSeconds <= ReadySeconds;
}
