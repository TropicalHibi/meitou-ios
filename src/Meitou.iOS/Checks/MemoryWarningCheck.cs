using Meitou.Ios.Start;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks when the start screen warns of too little memory.
/// </summary>
internal static class MemoryWarningCheck
{
    /// <summary>
    /// What an iPhone app gets without the higher limit, as others measured it.
    /// </summary>
    private const long Usual = 3300L << 20;

    /// <summary>
    /// What the iPhone 18 Pro gives with the higher limit.
    /// </summary>
    private const long Higher = 6144L << 20;

    /// <summary>
    /// Only under what the game needs, and never when the limit is unknown.
    /// </summary>
    public static void Run(CheckLog log)
    {
        EngineChecks.Require(MemoryWarning.For(null) is null, "It warns without knowing the memory.");
        EngineChecks.Require(MemoryWarning.For(Higher) is null, "It warns with the higher limit.");
        EngineChecks.Require(MemoryWarning.For(MemoryWarning.Needed) is null, "It warns with just enough.");
        EngineChecks.Require(MemoryWarning.For(MemoryWarning.Needed - 1) is not null, "It does not warn with a little too little.");

        string? warning = MemoryWarning.For(Usual);
        EngineChecks.Require(warning?.Contains("3.2", StringComparison.Ordinal) == true, "It does not name the memory: " + warning);
        log.Write("  warns under " + (MemoryWarning.Needed >> 20) + " MB");
    }
}
