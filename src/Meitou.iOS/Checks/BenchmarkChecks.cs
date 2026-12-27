using Meitou.Game.DevTools.Benchmark;
using Meitou.Game.Host;
using Meitou.Ios.Bench;
using Meitou.Ios.Start;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks what is kept, shown and shared of a benchmark run.
/// </summary>
internal static class BenchmarkChecks
{
    /// <summary>
    /// A run in the middle.
    /// </summary>
    private static readonly BenchmarkRun Running = new(BenchmarkPreset.Low, "0.1+123456789", "27.3.1", HeatLevel.Nominal, HeatLevel.Nominal, 2L << 30,
        6L << 30, Changed: false);

    /// <summary>
    /// Runs the checks in a folder of their own, deleted afterwards.
    /// </summary>
    public static void Run(CheckLog log)
    {
        string folder = Path.Combine(Path.GetTempPath(), "meitou-benchmark-check-" + Guid.NewGuid().ToString("N"));

        try
        {
            GameTakesThePresets();
            ScriptRunsWhatTheButtonRuns(folder);
            RunSurvivesTheApp(folder);
            ResultIsRead(folder);
            FormGetsTheNumbersOnly();
            OnlyComparableRunsAreShared();
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }

        log.Write("  " + BenchmarkText.CutOff(Running).ReplaceLineEndings(" "));
    }

    /// <summary>
    /// The game's parser knows each preset by its name, and none needs ray tracing.
    /// </summary>
    private static void GameTakesThePresets()
    {
        foreach (BenchmarkPreset preset in Enum.GetValues<BenchmarkPreset>())
        {
            string[] arguments = GameArguments.For(StartStep.Benchmark, preset, "caches", null, "results", null, new HudRoom(874, 402, 62, 21), []);
            (GameOptions game, _) = GameOptions.Split(arguments);
            EngineChecks.Require(game.Benchmark is { } tier && BenchmarkSpec.TierName(tier) == preset.ToString().ToLowerInvariant(),
                "The game runs another preset than " + preset + ".");
            EngineChecks.Require(!BenchmarkSpec.LacksRayQueries(game, hasRayQuery: false, "a phone"), preset + " needs ray tracing.");
        }
    }

    /// <summary>
    /// A benchmark that the phone test script starts gets the same command line as one from the button with the same preset.
    /// </summary>
    private static void ScriptRunsWhatTheButtonRuns(string folder)
    {
        HudRoom room = new(874, 402, 62, 21);
        foreach (BenchmarkPreset preset in Enum.GetValues<BenchmarkPreset>())
        {
            LaunchOptions tapped = LaunchOptions.Read(["Meitou"], folder);
            LaunchOptions asked = LaunchOptions.Read(["Meitou", "--start", "benchmark", "--preset", preset.ToString().ToLowerInvariant()], folder);

            string[] button = GameArguments.For(StartStep.Benchmark, preset, "caches", null, "results", 6L << 30, room, tapped.Game);
            string[] script = GameArguments.For(asked.Start!.Value, asked.Preset, "caches", null, "results", 6L << 30, room, asked.Game);
            EngineChecks.Require(script.SequenceEqual(button) && asked.Variables.Count == 0, "The script runs another benchmark on " + preset + ".");
        }
    }

    /// <summary>
    /// The run on disk is the one written last, only news is worth writing, and a damaged file counts as none.
    /// </summary>
    private static void RunSurvivesTheApp(string folder)
    {
        EngineChecks.Require(BenchmarkFiles.Read(folder) is null, "There is a run before the first.");

        BenchmarkRun hotter = Running.With(HeatLevel.Serious, 1L << 30, pluggedIn: false, lowPower: false);
        EngineChecks.Require(hotter is { Heat: HeatLevel.Serious, HeatBefore: HeatLevel.Nominal } && hotter.Memory == 2L << 30, "The highest is lost.");
        BenchmarkRun unplugged = Running.With(HeatLevel.Nominal, 0, pluggedIn: true, lowPower: false)
            .With(HeatLevel.Nominal, 0, pluggedIn: false, lowPower: false);
        EngineChecks.Require(unplugged.PluggedIn && unplugged.IsNews(Running), "The cable is forgotten.");
        BenchmarkRun saving = Running.With(HeatLevel.Nominal, 0, pluggedIn: false, lowPower: true)
            .With(HeatLevel.Nominal, 0, pluggedIn: false, lowPower: false);
        EngineChecks.Require(saving.LowPower && saving.IsNews(Running), "Low Power Mode is forgotten.");
        bool sameIsNews = Running.With(HeatLevel.Nominal, (2L << 30) + 1, pluggedIn: false, lowPower: false).IsNews(Running);
        EngineChecks.Require(hotter.IsNews(Running) && !sameIsNews, "The wrong readings are news.");

        BenchmarkFiles.Write(folder, Running);
        BenchmarkFiles.Write(folder, hotter);
        EngineChecks.Require(BenchmarkFiles.Read(folder) == hotter, "The run comes back changed.");

        BenchmarkFiles.Write(folder, Running with { Result = new FlightResult(31.4, 1235.16, "1920x1080", 31.896) });
        string written = File.ReadAllText(Path.Combine(folder, "phone.json"));
        EngineChecks.Require(written.Contains("\"townWasReady\": false") && written.Contains("\"lowPower\": false"), "The phone test script misses a field.");

        File.WriteAllText(Path.Combine(folder, "phone.json"), "{");
        EngineChecks.Require(BenchmarkFiles.Read(folder) is null, "A damaged run is read.");

        BenchmarkFiles.Write(folder, null);
        EngineChecks.Require(!File.Exists(Path.Combine(folder, "phone.json")), "The run was not deleted.");
    }

    /// <summary>
    /// The flight's numbers come out of the game's result, and a missing or cut-off one is no result.
    /// </summary>
    private static void ResultIsRead(string folder)
    {
        string file = Path.Combine(folder, "result.json");
        EngineChecks.Require(BenchmarkFiles.ReadResult(folder) is null, "There is a result without a file.");

        File.WriteAllText(file, """{"resolution": "1920x1080", "groups": {"flight": {"avgFps": 59, "maxMs": 198.63}}}""");
        EngineChecks.Require(BenchmarkFiles.ReadResult(folder) is null, "There is a result without the frames.");

        string frames = Path.Combine(folder, "frames.csv");
        File.WriteAllText(frames, "frame,segment,t,frame_ms\n0,settle,0.007,6.80\n1,settle,14.993,8.81\n2,circle-high,15.009,16.69\n3,pass,90.005,16.83\n");
        EngineChecks.Require(BenchmarkFiles.ReadResult(folder) == new FlightResult(59, 198.63, "1920x1080", 15.009), "The result is another one.");

        foreach (string text in new[] { """{"groups": {"flight": {"frames": 0}}}""", """{"groups": 1}""", "{", "null" })
        {
            File.WriteAllText(file, text);
            EngineChecks.Require(BenchmarkFiles.ReadResult(folder) is null, "A result was read from " + text);
        }

        BenchmarkFiles.Begin(folder, Running);
        EngineChecks.Require(!File.Exists(file) && !File.Exists(frames) && BenchmarkFiles.Read(folder) == Running, "A new run keeps the last one's result.");
    }

    /// <summary>
    /// The form gets the phone, the versions and the numbers, each in its own field and nothing else.
    /// </summary>
    private static void FormGetsTheNumbersOnly()
    {
        const string start = "https://github.com/TropicalHibi/meitou-ios/issues/new?template=benchmark.yml&title=Benchmark%3A%20iPhone18%2C1%2C%20Low"
            + "&phone=iPhone18%2C1&ios=27.3.1&version=0.1%2B123456789&preset=Low";
        BenchmarkRun done = Running with { Heat = HeatLevel.Fair, Result = new FlightResult(58.94, 198.63, "1920x1080", 15) };

        EngineChecks.Require(BenchmarkReport.Page(done, "iPhone18,1").AbsoluteUri == start
            + "&ending=Finished&fps=58.9&stop=0.20%20s&memory=2.0%20of%206.0%20GB&heat=Nominal%20at%20the%20start%2C%20Fair%20at%20most",
            "The finished run's form is another one.");
        EngineChecks.Require(BenchmarkReport.Page(Running, "iPhone18,1").AbsoluteUri == start
            + "&ending=The%20app%20closed%20during%20the%20benchmark&memory=2.0%20of%206.0%20GB&heat=Nominal%20at%20the%20start%2C%20Nominal%20at%20most",
            "The cut-off run's form is another one.");
    }

    /// <summary>
    /// A run that the player left or changed with options of their own is not for the table, nor one that ended in Low Power Mode or began before the town
    /// was ready. One that iOS cut off is, also in Low Power Mode.
    /// </summary>
    private static void OnlyComparableRunsAreShared()
    {
        EngineChecks.Require(Running.Comparable && !(Running with { Left = true }).Comparable && !(Running with { Changed = true }).Comparable,
            "The wrong runs can be shared.");

        BenchmarkRun done = Running with { Result = new FlightResult(58.9, 198.63, "1920x1080", 15.009) };
        BenchmarkRun first = Running with { Result = new FlightResult(31.4, 1235.16, "1920x1080", 31.896) };
        EngineChecks.Require(done.Comparable && !first.Comparable, "A first run counts, or a later one does not.");
        EngineChecks.Require(!(done with { LowPower = true }).Comparable && (Running with { LowPower = true }).Comparable, "Low Power Mode counts wrongly.");
    }
}
