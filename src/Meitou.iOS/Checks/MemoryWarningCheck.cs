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

        RequireAmount(MemoryWarning.Needed - 1, "4.9");
        RequireAmount(Usual, "3.2");
        log.Write("  warns under " + (MemoryWarning.Needed >> 20) + " MB");
    }

    /// <summary>
    /// The warning for <paramref name="limit"/> names <paramref name="amount"/>.
    /// </summary>
    private static void RequireAmount(long limit, string amount)
    {
        string? warning = MemoryWarning.For(limit);
        EngineChecks.Require(warning?.Contains(amount, StringComparison.Ordinal) == true, "It does not warn of " + amount + " GB: " + warning);
    }
}
