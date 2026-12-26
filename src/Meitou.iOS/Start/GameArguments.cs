using System.Globalization;
using Meitou.Ios.Bench;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Start;

/// <summary>
/// The game's command line on the phone.
/// </summary>
internal static class GameArguments
{
    /// <summary>
    /// The game's GPU memory limit in MB when the app's own limit is unknown, and the least it is given.
    /// </summary>
    private const long LeastBudgetMegabytes = 1024;

    /// <summary>
    /// The part of the app's memory the GPU's resources may take: the same memory also holds the world, the game data and the runtime.
    /// </summary>
    private const int BudgetPart = 3;

    /// <summary>
    /// The options for <paramref name="step"/>, with the player's <paramref name="added"/> ones last. <paramref name="save"/>: the folder of the save to
    /// continue. <paramref name="preset"/> and <paramref name="results"/>: a benchmark's preset and the folder for its results.
    /// <paramref name="room"/>: the screen the menus are sized for.
    /// </summary>
    public static string[] For(StartStep step, BenchmarkPreset preset, string caches, string? save, string results, long? memoryLimit, HudRoom room,
        IReadOnlyList<string> added) =>
    [
        "--renderer", "metal",
        // Compiles methods ahead on a desktop; iOS allows no code made at run time.
        "--no-precompile",
        "--no-gi",
        "--no-steam-online",
        "--cache-root", caches,
        // The game's default is made for Macs and could be more than iOS gives the whole app.
        "--metal-gpu-budget", BudgetMegabytes(memoryLimit).ToString(CultureInfo.InvariantCulture),
        "--phone-screen", string.Create(CultureInfo.InvariantCulture, $"{room.Width}x{room.Height},{room.Side},{room.Bottom}"),
        .. ForStep(step, preset, save, results),
        .. added,
    ];

    /// <summary>
    /// What makes the game start with <paramref name="step"/>. Not the game's --continue: that also takes the folder of a save cut off while it was written.
    /// </summary>
    private static string[] ForStep(StartStep step, BenchmarkPreset preset, string? save, string results) => step switch
    {
        StartStep.Floor => ["--sandbox", "1"],
        StartStep.NewGame => ["--new-game", "Wanderer"],
        StartStep.Continue => ["--load", save ?? throw new ArgumentNullException(nameof(save))],
        StartStep.Benchmark => ["--benchmark", preset.ToString().ToLowerInvariant(), "--benchmark-scenario", "shark-flyby", "--benchmark-out", results],
        _ => [],
    };

    /// <summary>
    /// The GPU memory limit in MB for an app that may use <paramref name="memoryLimit"/> bytes (null: unknown).
    /// </summary>
    public static long BudgetMegabytes(long? memoryLimit) =>
        Math.Max((memoryLimit ?? 0) / BudgetPart >> 20, LeastBudgetMegabytes);
}
