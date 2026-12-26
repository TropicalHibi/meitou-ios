using Meitou.Ios.Bench;
using Meitou.Localisation;

namespace Meitou.Ios.Start;

/// <summary>
/// What the start screen tells the player when iOS gives the app too little memory: iOS then ends the game without a word
/// (docs/ios-port.md "The memory limit").
/// </summary>
internal static class MemoryWarning
{
    /// <summary>
    /// The memory in bytes the game needs, by what play has used on the phone (docs/ios-port.md "Runtime settings").
    /// </summary>
    public const long Needed = 5L << 30;

    /// <summary>
    /// The page with the iPhones that have enough.
    /// </summary>
    public static readonly Uri PhonesPage =
        new("https://github.com/TropicalHibi/meitou-ios/blob/ios-port/docs/ios-known-problems.md#which-iphones-work");

    /// <summary>
    /// The warning for an app that may use <paramref name="limit"/> bytes; null when that is enough or unknown.
    /// </summary>
    public static string? For(long? limit)
    {
        if (limit is not { } bytes || bytes >= Needed) return null;

        // Rounded down, so that it never reads as the memory the game needs.
        long tenths = bytes * 10 >> 30;

        return Loc.Tr("iOS gives Meitou only {1} GB of memory. The game needs about {2} GB, so it will probably close by itself.",
                BenchmarkReport.Gigabytes((tenths << 30) / 10), Needed >> 30)
            + "\n"
            + Loc.Tr("Install Meitou again with the newest version of iloader. Don't delete the app first, or your saves and Kenshi files are gone. "
                + "If this text stays, your iPhone probably has too little memory.");
    }
}
