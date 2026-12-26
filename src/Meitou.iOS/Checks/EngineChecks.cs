using System.Diagnostics;

namespace Meitou.Ios.Checks;

/// <summary>
/// The checks that Core, Data, Simulation, the game itself and the app's own rules work without game files. A check passes
/// when it returns and fails when it throws.
/// </summary>
internal static class EngineChecks
{
    /// <summary>
    /// The checks in the order they run, by the name the log gives them.
    /// </summary>
    private static readonly (string Name, Action<CheckLog> Run)[] All =
    [
        ("Core", LibraryChecks.Core),
        ("Data", LibraryChecks.Data),
        ("Expression tree", DynamicCodeChecks.ExpressionTree),
        ("Generic method", DynamicCodeChecks.GenericMethod),
        ("Simulation codec", ReplicationChecks.Codec),
        ("Simulation commands", ReplicationChecks.Commands),
        ("Zstd", ReplicationChecks.Zstd),
        ("JSON", JsonCheck.Container),
        ("Game", GameCheck.SettingsSchemaMode),
        ("Text", TextCheck.Glyph),
        ("Shaders", ShaderCheck.Compile),
        ("Input", InputChecks.Run),
        ("Touch", TouchChecks.Run),
        ("Control layout", ControlLayoutChecks.Run),
        ("Menu sizes", MenuSizeChecks.Run),
        ("Background", BackgroundChecks.Run),
        ("Kenshi folder", KenshiFolderChecks.Run),
        ("File name capitals", FileNameChecks.Run),
        ("Game start", StartChecks.Run),
        ("Benchmark", BenchmarkChecks.Run),
        ("Restore defaults", DefaultsChecks.Run),
        ("Long pause", PauseChecks.Run),
        ("Saves", SaveChecks.Run),
        ("Memory settings", RuntimeMemoryCheck.Run),
        ("Low memory", MemoryPressureCheck.Run),
    ];

    /// <summary>
    /// Runs every check, also after one failed; true when all passed. A check's name is in the log before it starts.
    /// </summary>
    public static bool Run(CheckLog log)
    {
        int failed = 0;
        foreach ((string name, Action<CheckLog> run) in All)
        {
            if (!Passes(name, run, log)) failed++;
        }

        log.Write(failed == 0 ? "RESULT all " + All.Length + " checks passed" : "RESULT " + failed + " of " + All.Length + " checks failed");
        return failed == 0;
    }

    /// <summary>
    /// Runs one check and logs how it ended; a failure with the whole exception.
    /// </summary>
    private static bool Passes(string name, Action<CheckLog> run, CheckLog log)
    {
        log.Write("START " + name);
        long start = Stopwatch.GetTimestamp();

        try
        {
            run(log);
            log.Write("PASS " + name + ", " + Timing.Since(start));
            return true;
        }
        catch (Exception e)
        {
            log.Write("FAIL " + name + ", " + Timing.Since(start) + "\n" + e);
            return false;
        }
    }

    /// <summary>
    /// Fails the running check unless <paramref name="condition"/> holds.
    /// </summary>
    public static void Require(bool condition, string failure)
    {
        if (!condition) throw new InvalidOperationException(failure);
    }
}
