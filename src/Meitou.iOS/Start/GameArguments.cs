using System.Globalization;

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
    /// The options for <paramref name="step"/>, with the player's <paramref name="added"/> ones last.
    /// </summary>
    public static string[] For(StartStep step, string caches, long? memoryLimit, IReadOnlyList<string> added) =>
    [
        "--renderer", "metal",
        // Compiles methods ahead on a desktop; iOS allows no code made at run time.
        "--no-precompile",
        "--no-gi",
        "--no-steam-online",
        "--cache-root", caches,
        // The game's default is made for Macs and could be more than iOS gives the whole app.
        "--metal-gpu-budget", BudgetMegabytes(memoryLimit).ToString(CultureInfo.InvariantCulture),
        .. step == StartStep.Floor ? ["--sandbox", "1"] : Array.Empty<string>(),
        .. added,
    ];

    /// <summary>
    /// The GPU memory limit in MB for an app that may use <paramref name="memoryLimit"/> bytes (null: unknown).
    /// </summary>
    public static long BudgetMegabytes(long? memoryLimit) =>
        Math.Max((memoryLimit ?? 0) / BudgetPart >> 20, LeastBudgetMegabytes);
}
