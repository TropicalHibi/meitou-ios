using Meitou.Localisation;

namespace Meitou.Ios.Bench;

/// <summary>
/// What the benchmark's panel says.
/// </summary>
internal static class BenchmarkText
{
    /// <summary>
    /// What to do before a run, and below it what does not fit now.
    /// </summary>
    public static string Hint(bool lowPower, bool pluggedIn, HeatLevel heat, bool changed)
    {
        List<string> lines =
        [
            Loc.Tr("For a fair result, let the phone cool down, unplug it and turn off Low Power Mode."),
            Loc.Tr("The run takes about three minutes. Don't leave the app or lock the phone meanwhile."),
            Loc.Tr("Low and Medium need more memory, so the app may close during the run. Your own settings stay as they are."),
        ];

        if (lowPower) lines.Add("• " + Loc.Tr("Low Power Mode is on now."));
        if (pluggedIn) lines.Add("• " + Loc.Tr("The phone is plugged in now."));
        if (heat > HeatLevel.Nominal) lines.Add("• " + Loc.Tr("The phone is warm now."));
        if (changed) lines.Add("• " + ChangedText());
        return string.Join("\n", lines);
    }

    /// <summary>
    /// The numbers of a finished run and what they mean.
    /// </summary>
    public static string Finished(BenchmarkRun run, FlightResult result)
    {
        List<string> lines =
        [
            Loc.Tr("Preset: {1}", Name(run.Preset)),
            Loc.Tr("Average: {1} frames a second", BenchmarkReport.Number(result.Fps, "0.0")),
            Loc.Tr("Longest stop: {1} s", BenchmarkReport.Number(result.LongestMilliseconds / 1000, "0.00")),
            Memory(run),
            Loc.Tr("Heat level: {1} at the start, {2} at most", Heat(run.HeatBefore), Heat(run.Heat)),
            Loc.Tr("The benchmark always draws {1} pixels, so your own game can run faster or slower.", result.Resolution),
        ];

        if (run.PluggedIn) lines.Add(Loc.Tr("The phone was plugged in during the run. Charging makes it warmer, which can slow it down."));
        if (run.Left) lines.Add(Loc.Tr("You left the app during the run, so this result can't be compared. Please run it again."));
        if (!result.TownWasReady)
            lines.Add(Loc.Tr("The game was still preparing the town, as it does the first time and after some updates. This result can't be compared. Please run it again."));
        if (run.LowPower) lines.Add(Loc.Tr("Low Power Mode was on during the run, which slows the phone, so this result can't be compared."));
        if (run.Changed) lines.Add(ChangedText());
        if (run.Comparable) lines.Add(ShareText());
        return string.Join("\n", lines);
    }

    /// <summary>
    /// What is known of a run that ended with the app.
    /// </summary>
    public static string CutOff(BenchmarkRun run) => string.Join("\n",
        Loc.Tr("The app closed during the last benchmark. It probably needed more memory than the phone can give, but an error is possible too."),
        Loc.Tr("Preset: {1}", Name(run.Preset)),
        Memory(run),
        Loc.Tr("That is worth sharing too: it shows which iPhones can't run the game yet."),
        ShareText());

    /// <summary>
    /// A preset's name, as in the game's settings.
    /// </summary>
    public static string Name(BenchmarkPreset preset) => preset switch
    {
        BenchmarkPreset.Potato => Loc.Tr("Potato"),
        BenchmarkPreset.Low => Loc.Tr("Low"),
        _ => Loc.Tr("Medium"),
    };

    /// <summary>
    /// The highest memory use, with the limit when it is known.
    /// </summary>
    private static string Memory(BenchmarkRun run) => run.MemoryLimit is { } limit
        ? Loc.Tr("Highest memory use: {1} of {2} GB", BenchmarkReport.Gigabytes(run.Memory), BenchmarkReport.Gigabytes(limit))
        : Loc.Tr("Highest memory use: {1} GB", BenchmarkReport.Gigabytes(run.Memory));

    /// <summary>
    /// What Share result does.
    /// </summary>
    private static string ShareText() =>
        Loc.Tr("Share result opens a form on GitHub, which needs an account. Nothing is sent until you submit it there.");

    /// <summary>
    /// Why a run with the player's own launch options is not shared.
    /// </summary>
    private static string ChangedText() => Loc.Tr("Your launch-options.txt changes the benchmark, so its result can't be compared.");

    /// <summary>
    /// A heat level in words.
    /// </summary>
    private static string Heat(HeatLevel level) => level switch
    {
        HeatLevel.Nominal => Loc.Tr("normal"),
        HeatLevel.Fair => Loc.Tr("slightly raised"),
        HeatLevel.Serious => Loc.Tr("high"),
        _ => Loc.Tr("very high"),
    };
}
