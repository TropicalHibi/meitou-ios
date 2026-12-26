using Meitou.Ios.Start;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that .NET's memory settings arrived in the app.
/// </summary>
internal static class RuntimeMemoryCheck
{
    /// <summary>
    /// The two settings of RuntimeMemory.props, as the runtime gives them back.
    /// </summary>
    public static void Run(CheckLog log)
    {
        log.Write("  " + RuntimeMemory.Describe());
        EngineChecks.Require(RuntimeMemory.ConserveMemory == 5, "The runtime did not take the setting for less memory.");
        EngineChecks.Require(RuntimeMemory.NewObjects == 16 << 20, "The runtime did not take the limit for new objects.");
    }
}
