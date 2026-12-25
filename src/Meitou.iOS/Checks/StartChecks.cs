using Meitou.Game.Host;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Settings;
using Meitou.Ios.Start;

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
            OptionsFileIsRead(folder);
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

        (GameOptions menu, WorldOptions world) = Parse(StartStep.Menu, folder, ["--metal-gpu-budget", "900"]);
        EngineChecks.Require(menu.Sandbox == 0, "The menu starts a sandbox.");
        EngineChecks.Require(menu.MetalGpuBudgetMb == 900, "The added option did not win.");
        EngineChecks.Require(!world.Gi, "Ray-traced light is on.");
    }

    /// <summary>
    /// The app's options through the game's parser, for an app that may use 6000 MB.
    /// </summary>
    private static (GameOptions Game, WorldOptions World) Parse(StartStep step, string folder, string[] added)
    {
        (GameOptions game, string[] rest) = GameOptions.Split(GameArguments.For(step, folder, 6000L << 20, added));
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
