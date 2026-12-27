namespace Meitou.Ios.Bench;

/// <summary>
/// The graphics presets the benchmark offers, by the names of the game's quality tiers. The higher ones need more than a phone has.
/// </summary>
internal enum BenchmarkPreset
{
    /// <summary>
    /// The lowest, which the app starts with.
    /// </summary>
    Potato,

    /// <summary>
    /// The second lowest.
    /// </summary>
    Low,

    /// <summary>
    /// The one between Low and High.
    /// </summary>
    Medium,
}
