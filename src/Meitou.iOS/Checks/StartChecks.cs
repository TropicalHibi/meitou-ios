using System.Diagnostics;
using Meitou.Game.Host;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Settings;
using Meitou.Game.Ui;
using Meitou.Ios.Bench;
using Meitou.Ios.Display;
using Meitou.Ios.Start;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks what the app starts the game with: the game takes the command line, the options file is read, and the first settings come back as they were meant.
/// </summary>
internal static class StartChecks
{
    /// <summary>
    /// Runs the checks in a folder of their own, deleted afterwards.
    /// </summary>
    public static void Run(CheckLog log)
    {
        string folder = Path.Combine(Path.GetTempPath(), "meitou-start-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            GameTakesTheOptions(folder);
            StepsStartTheRightGame(folder);
            OptionsFileIsRead(folder);
            FrameLimitFitsTheScreen(folder);
            FramesFollowTheTicks();
            FirstSettingsAreRead(folder);
            InstantReplayStartsOff(folder);
            FeedbackPageIsFilledIn(log);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        log.Write("  GPU limit for 3000 MB: " + GameArguments.BudgetMegabytes(3000L << 20) + " MB, for 6000 MB: "
            + GameArguments.BudgetMegabytes(6000L << 20) + " MB");
    }

    /// <summary>
    /// The game's own parser reads each option as the app means it, and an added one wins.
    /// </summary>
    private static void GameTakesTheOptions(string folder)
    {
        (GameOptions floor, _) = Parse(StartStep.Floor, folder, []);
        EngineChecks.Require(floor.Sandbox == 1, "The test floor has " + floor.Sandbox + " characters.");
        EngineChecks.Require(floor is { Renderer: "metal", NoPrecompile: true, NoSteamOnline: true }, "The game did not take an option.");
        EngineChecks.Require(floor.MetalGpuBudgetMb == 2000, "The GPU limit is " + floor.MetalGpuBudgetMb + " MB.");
        EngineChecks.Require(floor.PhoneScreen == new PhoneScreen(874, 402, 62, 21), "The menus are sized for " + floor.PhoneScreen + ".");

        (GameOptions menu, WorldOptions world) = Parse(StartStep.Menu, folder, ["--metal-gpu-budget", "900"]);
        EngineChecks.Require(menu.Sandbox == 0, "The menu starts a sandbox.");
        EngineChecks.Require(menu.MetalGpuBudgetMb == 900, "The added option did not win.");
        EngineChecks.Require(!world.Gi, "Ray-traced light is on.");

        // The phone test script's pictures of water and grass.
        (GameOptions water, WorldOptions swamp) = Parse(StartStep.Menu, folder, ["--no-population", "--view", "swamp-low"]);
        EngineChecks.Require(water.NoPopulation && swamp.Town == "Shark", "The water picture is elsewhere.");
        (_, WorldOptions turned) = Parse(StartStep.Menu, folder, ["--no-population", "--view", "swamp-low", "--yaw", "240"]);
        EngineChecks.Require(turned is { Town: "Shark", Yaw: 240 }, "The second water picture is not turned.");
        (_, WorldOptions grass) = Parse(StartStep.Menu, folder, ["--no-population", "--at", "-48153,-25640", "--distance", "300", "--pitch", "20", "--time", "12"]);
        EngineChecks.Require(grass is { X: -48153, Z: -25640, Distance: 300 }, "The grass picture is elsewhere.");

        // The script's playthrough that pauses itself.
        (GameOptions paused, _) = Parse(StartStep.Menu, folder, ["--new-game", "Wanderer", "--exec", "pause"]);
        EngineChecks.Require(paused is { NewGame: true, NewGameName: "Wanderer", Exec: "pause" }, "The playthrough does not pause itself.");
    }

    /// <summary>
    /// The page behind the Feedback button names the app, the phone and iOS, each in the form's own field and nothing else.
    /// </summary>
    private static void FeedbackPageIsFilledIn(CheckLog log)
    {
        const string page = "https://github.com/TropicalHibi/meitou-ios/issues/new?template=bug.yml&version=0.1%2B123456789&phone=iPhone18%2C1&ios=27.1.0";
        string app = ProblemReport.AppVersion("0.1+1234567890abcdef");
        EngineChecks.Require(ProblemReport.Page(app, "iPhone18,1", "27.1.0").AbsoluteUri == page, "The Feedback page is another one.");
        EngineChecks.Require(ProblemReport.AppVersion("0.1") == "0.1", "A version without a commit is not told as it is.");

        log.Write("  Feedback tells the version " + ProblemReport.AppVersion(ProblemReport.InformationalVersion));
    }

    /// <summary>
    /// New game, Continue and Benchmark through the game's own parser.
    /// </summary>
    private static void StepsStartTheRightGame(string folder)
    {
        (GameOptions started, _) = Parse(StartStep.NewGame, folder, []);
        EngineChecks.Require(started is { NewGame: true, NewGameName: "Wanderer", Load: null }, "New game does not start the Wanderer's.");

        (GameOptions continued, _) = Parse(StartStep.Continue, folder, []);
        EngineChecks.Require(continued is { NewGame: false, Load: "the save" }, "Continue does not load the save.");

        (GameOptions benchmark, _) = Parse(StartStep.Benchmark, folder, []);
        EngineChecks.Require(benchmark is { Benchmark: not null, BenchmarkScenario: "shark-flyby", BenchmarkOut: "the results" },
            "The benchmark is another one.");
    }

    /// <summary>
    /// The app's options through the game's parser, for an app that may use 6000 MB.
    /// </summary>
    private static (GameOptions Game, WorldOptions World) Parse(StartStep step, string folder, string[] added)
    {
        (GameOptions game, string[] rest) = GameOptions.Split(GameArguments.For(step, BenchmarkPreset.Potato, folder, "the save", "the results", 6000L << 20,
            new HudRoom(874, 402, 62, 21), added));
        WorldOptions? world = WorldOptions.Parse(rest);
        EngineChecks.Require(world is not null, "The game refused the options.");

        return (game, world!);
    }

    /// <summary>
    /// Options, variables, quotes and comments, and the step among the app's arguments.
    /// </summary>
    private static void OptionsFileIsRead(string folder)
    {
        LaunchOptions none = LaunchOptions.Read(["Meitou"], folder);
        EngineChecks.Require(none.Start is null && none.Game.Count == 0 && none.Variables.Count == 0, "There are options without a file.");

        File.WriteAllText(Path.Combine(folder, LaunchOptions.FileName), "# --no-water\n--load \"my save\"  --no-foliage\nMEITOU_METAL_WATER=0\n");
        LaunchOptions read = LaunchOptions.Read(["Meitou", "--start", "floor"], folder);
        EngineChecks.Require(read.Start == StartStep.Floor, "The step is " + read.Start + ".");
        EngineChecks.Require(read.Preset == BenchmarkPreset.Potato, "A benchmark has another preset by itself.");
        LaunchOptions medium = LaunchOptions.Read(["Meitou", "--start", "benchmark", "--preset", "medium"], folder);
        EngineChecks.Require(medium is { Start: StartStep.Benchmark, Preset: BenchmarkPreset.Medium }, "The benchmark's preset is not taken.");
        EngineChecks.Require(read.Game.SequenceEqual(["--load", "my save", "--no-foliage"]), "The options are " + string.Join('|', read.Game) + ".");
        EngineChecks.Require(read.Variables.SequenceEqual([("MEITOU_METAL_WATER", "0")]), "The variables were not read.");

        // Double quotes inside single ones stay for the game's console; a lone apostrophe is a letter.
        File.WriteAllText(Path.Combine(folder, LaunchOptions.FileName), "--exec 'gfx \"Grass density x\" 1' --town Shark's");
        LaunchOptions nested = LaunchOptions.Read(["Meitou"], folder);
        EngineChecks.Require(nested.Game.SequenceEqual(["--exec", "gfx \"Grass density x\" 1", "--town", "Shark's"]),
            "The quoted options are " + string.Join('|', nested.Game) + ".");
    }

    /// <summary>
    /// A limit the phone cannot use becomes the default, the player's own stays, and the screen gets the nearest rate it has.
    /// </summary>
    private static void FrameLimitFitsTheScreen(string folder)
    {
        string file = Path.Combine(folder, "frames", UserConfig.FileName);
        EngineChecks.Require(FrameSettings.Correct(file) && UserConfig.Load(file).FpsLimit == 60, "The game's own default stays without a file.");
        EngineChecks.Require(!FrameSettings.Correct(file), "A right limit is written again.");

        File.WriteAllText(file, """{"fpsLimit": 0}""");
        EngineChecks.Require(FrameSettings.Correct(file) && UserConfig.Load(file).FpsLimit == 60, "No limit stays.");

        File.WriteAllText(file, """{"fpsLimit": 120}""");
        EngineChecks.Require(!FrameSettings.Correct(file) && UserConfig.Load(file).FpsLimit == 120, "The player's limit was replaced.");

        int[] rates = [.. new[] { 0, 1, 34, 35, 55, 60, 71, 101, 120, 240 }.Select(FrameTicks.Nearest)];
        EngineChecks.Require(rates.SequenceEqual([0, 30, 30, 30, 60, 60, 80, 120, 120, 60]), "The rates are " + string.Join(", ", rates) + ".");
    }

    /// <summary>
    /// A frame waits for a tick, one tick lets one frame go however many came, and without a limit none waits.
    /// </summary>
    private static void FramesFollowTheTicks()
    {
        FrameTicks ticks = new() { Limit = 60 };
        ticks.Tick();
        ticks.Tick();
        EngineChecks.Require(!Waits(ticks), "A late frame waits.");
        EngineChecks.Require(Waits(ticks), "Missed ticks add up.");

        ticks.Limit = 0;
        EngineChecks.Require(!Waits(ticks), "A frame without a limit waits.");
    }

    /// <summary>
    /// Whether a frame waits when no tick comes: it goes on after 100 ms.
    /// </summary>
    private static bool Waits(FrameTicks ticks)
    {
        long started = Stopwatch.GetTimestamp();
        ticks.Wait();
        return Stopwatch.GetElapsedTime(started) > TimeSpan.FromMilliseconds(50);
    }

    /// <summary>
    /// The lowest preset, no Discord, and never over the player's own settings.
    /// </summary>
    private static void FirstSettingsAreRead(string folder)
    {
        string file = Path.Combine(folder, "settings", UserConfig.FileName);
        EngineChecks.Require(FirstSettings.WriteIfMissing(file) && File.Exists(file), "The first settings were not written.");

        UserConfig settings = UserConfig.Load(file);
        EngineChecks.Require(QualityTiers.SavedPresetIndex(settings) == QualityTiers.PotatoPreset, "The preset is " + settings.GraphicsPreset + ".");
        EngineChecks.Require(settings is { MeitouMainMenu: true, DiscordPresence: false, Tutorials: false, InstantReplay: false, FpsLimit: 60, InterfaceScale: 1.5f },
            "The menu, Discord, the tutorial hints, Instant replay, the frame limit or the interface's scale is set otherwise.");

        File.WriteAllText(file, "{}");
        EngineChecks.Require(!FirstSettings.WriteIfMissing(file) && File.ReadAllText(file) == "{}", "The player's settings were replaced.");
    }

    /// <summary>
    /// Instant replay is turned off in settings from before Meitou had it, once: what the player chooses afterwards stays, and so does the rest.
    /// </summary>
    private static void InstantReplayStartsOff(string folder)
    {
        string file = Path.Combine(folder, "older", UserConfig.FileName);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, """{"fpsLimit": 40, "continueSave": "older"}""");
        FirstSettings.Update(file);

        UserConfig settings = UserConfig.Load(file);
        EngineChecks.Require(settings is { InstantReplay: false, FpsLimit: 40, ContinueSave: null },
            "In older settings, Instant replay or the save to continue stayed, or the frame limit was lost.");

        settings.InstantReplay = true;
        settings.Save();
        FirstSettings.Update(file);
        EngineChecks.Require(UserConfig.Load(file).InstantReplay, "The player's Instant replay was turned off.");
    }
}
