using Meitou.Game.Host;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Settings;
using Meitou.Game.Ui;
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
            FrameLimitIsRead(folder);
            FramesKeepTheirPace();
            FirstSettingsAreRead(folder);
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
        (GameOptions game, string[] rest) = GameOptions.Split(GameArguments.For(step, folder, "the save", "the results", 6000L << 20,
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
        EngineChecks.Require(read.Game.SequenceEqual(["--load", "my save", "--no-foliage"]), "The options are " + string.Join('|', read.Game) + ".");
        EngineChecks.Require(read.Variables.SequenceEqual([("MEITOU_METAL_WATER", "0")]), "The variables were not read.");

        // Double quotes inside single ones stay for the game's console; a lone apostrophe is a letter.
        File.WriteAllText(Path.Combine(folder, LaunchOptions.FileName), "--exec 'gfx \"Grass density x\" 1' --town Shark's");
        LaunchOptions nested = LaunchOptions.Read(["Meitou"], folder);
        EngineChecks.Require(nested.Game.SequenceEqual(["--exec", "gfx \"Grass density x\" 1", "--town", "Shark's"]),
            "The quoted options are " + string.Join('|', nested.Game) + ".");
    }

    /// <summary>
    /// The app takes its frame limit out of the options file, and leaves one without a number for the game to refuse.
    /// </summary>
    private static void FrameLimitIsRead(string folder)
    {
        string file = Path.Combine(folder, LaunchOptions.FileName);
        File.WriteAllText(file, "--no-foliage --phone-fps 30 --no-water");
        LaunchOptions read = LaunchOptions.Read(["Meitou"], folder);
        EngineChecks.Require(read.FramesPerSecond == 30, "The frame limit is " + read.FramesPerSecond + ".");
        EngineChecks.Require(read.Game.SequenceEqual(["--no-foliage", "--no-water"]), "The options are " + string.Join('|', read.Game) + ".");

        File.WriteAllText(file, "--phone-fps many");
        LaunchOptions wrong = LaunchOptions.Read(["Meitou"], folder);
        EngineChecks.Require(wrong.FramesPerSecond is null && wrong.Game.Count == 2, "A frame limit without a number was taken.");
    }

    /// <summary>
    /// Quick frames wait for their turn, a slow one does not, and after a long pause the pace starts anew instead of catching up.
    /// </summary>
    private static void FramesKeepTheirPace()
    {
        HandClock clock = new();
        FramePace pace = new(30, clock);
        TimeSpan first = pace.Next();
        clock.Now += TimeSpan.FromMilliseconds(10);
        TimeSpan quick = pace.Next();
        EngineChecks.Require(first == TimeSpan.Zero && Math.Abs(quick.TotalMilliseconds - 23.3) < 0.1, "A quick frame waits " + quick + ".");

        clock.Now += TimeSpan.FromMilliseconds(63.4);
        EngineChecks.Require(pace.Next() == TimeSpan.Zero, "A slow frame waits.");

        clock.Now += TimeSpan.FromSeconds(60);
        pace.Next();
        EngineChecks.Require(pace.Next() > TimeSpan.FromMilliseconds(30), "The frames catch up after a pause.");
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
        EngineChecks.Require(settings is { MeitouMainMenu: true, DiscordPresence: false }, "The menu or Discord is set otherwise.");

        File.WriteAllText(file, "{}");
        EngineChecks.Require(!FirstSettings.WriteIfMissing(file) && File.ReadAllText(file) == "{}", "The player's settings were replaced.");
    }
}
