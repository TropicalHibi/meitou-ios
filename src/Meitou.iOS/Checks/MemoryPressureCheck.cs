using Meitou.Ios.Start;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks when the app collects unused objects early.
/// </summary>
internal static class MemoryPressureCheck
{
    /// <summary>
    /// Only with little memory left, and again only after the heap grew from its smallest size since.
    /// </summary>
    public static void Run(CheckLog log)
    {
        const long plenty = MemoryPressure.Tight, little = MemoryPressure.Tight - 1, grown = MemoryPressure.Growth, start = 1L << 30;
        MemoryPressure pressure = new();

        EngineChecks.Require(!pressure.Collects(little, start), "It collects at the first look.");
        EngineChecks.Require(!pressure.Collects(plenty, start + grown), "It collects with plenty of memory.");
        EngineChecks.Require(!pressure.Collects(null, start + grown), "It collects without knowing the memory.");
        EngineChecks.Require(!pressure.Collects(little, start + grown - 1), "It collects before the heap grew.");
        EngineChecks.Require(pressure.Collects(little, start + grown), "It does not collect.");

        EngineChecks.Require(!pressure.Collects(little, start + grown), "It collects twice.");
        EngineChecks.Require(!pressure.Collects(little, start), "It collects after the heap shrank.");
        EngineChecks.Require(pressure.Collects(little, start + grown), "It does not collect a second time.");
        log.Write("  collects under " + (MemoryPressure.Tight >> 20) + " MB left, after " + (MemoryPressure.Growth >> 20) + " MB of growth");
    }
}
