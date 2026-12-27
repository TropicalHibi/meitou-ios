using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Meitou.Ios.Bench;

/// <summary>
/// The files in the benchmark's folder: the app's own <see cref="BenchmarkRun"/>, and the result that the game writes there.
/// </summary>
internal static class BenchmarkFiles
{
    /// <summary>
    /// The file with the last run.
    /// </summary>
    private const string RunName = "phone.json";

    /// <summary>
    /// The file with the game's result.
    /// </summary>
    private const string ResultName = "result.json";

    /// <summary>
    /// The file with the game's times of every frame.
    /// </summary>
    private const string FramesName = "frames.csv";

    /// <summary>
    /// The file with the game's result as text.
    /// </summary>
    private const string SummaryName = "summary.md";

    /// <summary>
    /// The segment of <see cref="FramesName"/> in which the town settles, before the flight.
    /// </summary>
    private const string SettleSegment = "settle";

    /// <summary>
    /// The last run in <paramref name="folder"/>; null without a readable one.
    /// </summary>
    public static BenchmarkRun? Read(string folder)
    {
        string file = Path.Combine(folder, RunName);
        if (!File.Exists(file)) return null;

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(file), BenchmarkJson.Default.BenchmarkRun);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.WriteLine($"phone     the last benchmark cannot be read: {error.Message}");
            return null;
        }
    }

    /// <summary>
    /// Begins <paramref name="run"/>: an earlier run's result goes, so that it can't pass for this one's.
    /// </summary>
    public static void Begin(string folder, BenchmarkRun run)
    {
        Write(folder, run);
        try
        {
            foreach (string name in new[] { ResultName, FramesName, SummaryName }) File.Delete(Path.Combine(folder, name));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"phone     the last benchmark's result cannot be deleted: {error.Message}");
        }
    }

    /// <summary>
    /// Writes <paramref name="run"/>, or deletes the last one (null). The log says when that fails: the benchmark goes on without.
    /// </summary>
    public static void Write(string folder, BenchmarkRun? run)
    {
        string file = Path.Combine(folder, RunName), fresh = file + ".new";
        try
        {
            Directory.CreateDirectory(folder);
            if (run is null)
            {
                File.Delete(file);
                return;
            }

            File.WriteAllText(fresh, JsonSerializer.Serialize(run, BenchmarkJson.Default.BenchmarkRun));
            File.Move(fresh, file, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"phone     the benchmark's run cannot be saved: {error.Message}");
        }
    }

    /// <summary>
    /// The flight's numbers from the files that the game wrote; null, with the reason in the log, when they are not there.
    /// </summary>
    public static FlightResult? ReadResult(string folder)
    {
        try
        {
            JsonNode? result = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, ResultName)));
            JsonNode? flight = result?["groups"]?["flight"];
            if (flight?["avgFps"] is { } fps && flight["maxMs"] is { } longest && result?["resolution"] is { } resolution
                && ReadSettleSeconds(folder) is { } settle)
                return new(fps.GetValue<double>(), longest.GetValue<double>(), resolution.GetValue<string>(), settle);

            Console.WriteLine("phone     the benchmark's result lacks the flight's numbers");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            Console.WriteLine($"phone     the benchmark's result cannot be read: {error.Message}");
        }

        return null;
    }

    /// <summary>
    /// When the flight began, in seconds since the town began to settle; null when the frames do not tell.
    /// </summary>
    private static double? ReadSettleSeconds(string folder)
    {
        // The columns: frame, segment, t (seconds since the start of the script), and more.
        string? first = File.ReadLines(Path.Combine(folder, FramesName))
            .Skip(1)
            .FirstOrDefault(line => line.Split(',', 3) is [_, not SettleSegment, _]);

        return first?.Split(',', 4) is [_, _, string seconds, _] ? double.Parse(seconds, CultureInfo.InvariantCulture) : null;
    }
}

/// <summary>
/// How the run is written: by name, so that it can be read by hand.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BenchmarkRun))]
internal sealed partial class BenchmarkJson : JsonSerializerContext;
