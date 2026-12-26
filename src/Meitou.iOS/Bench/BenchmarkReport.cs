using System.Globalization;
using Meitou.Ios.Start;

namespace Meitou.Ios.Bench;

/// <summary>
/// The page behind Share result: a new issue on this port's form for benchmarks. It carries the phone's model, the versions of iOS and the app, and the
/// run's numbers, nothing else, in English. The app sends nothing itself: the player submits the form with their own account.
/// </summary>
internal static class BenchmarkReport
{
    /// <summary>
    /// The page for <paramref name="run"/> on this phone.
    /// </summary>
    public static Uri Page(BenchmarkRun run) => Page(run, IssueForm.PhoneModel());

    /// <summary>
    /// The page for <paramref name="run"/> on a phone of model <paramref name="phone"/>. The names are the fields' ids in
    /// .github/ISSUE_TEMPLATE/benchmark.yml.
    /// </summary>
    internal static Uri Page(BenchmarkRun run, string phone)
    {
        List<(string Id, string Value)> fields =
        [
            ("title", $"Benchmark: {phone}, {run.Preset}"),
            ("phone", phone),
            ("ios", run.System),
            ("version", run.App),
            ("preset", run.Preset.ToString()),
            ("ending", run.Result is null ? "The app closed during the benchmark" : "Finished"),
        ];

        if (run.Result is { } result)
        {
            fields.Add(("fps", Number(result.Fps, "0.0")));
            fields.Add(("stop", Number(result.LongestMilliseconds / 1000, "0.00") + " s"));
        }

        fields.Add(("memory", MemoryText(run)));
        fields.Add(("heat", $"{run.HeatBefore} at the start, {run.Heat} at most"));
        return IssueForm.Page("benchmark.yml", fields);
    }

    /// <summary>
    /// The highest memory use, with the limit when it is known, such as 4.7 of 6.0 GB.
    /// </summary>
    internal static string MemoryText(BenchmarkRun run) =>
        (run.MemoryLimit is { } limit ? $"{Gigabytes(run.Memory)} of {Gigabytes(limit)}" : Gigabytes(run.Memory)) + " GB";

    /// <summary>
    /// A byte count in GB, without the unit.
    /// </summary>
    internal static string Gigabytes(long bytes) => Number(bytes / (double)(1 << 30), "0.0");

    /// <summary>
    /// A number with a point, whatever the phone's language.
    /// </summary>
    internal static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
}
