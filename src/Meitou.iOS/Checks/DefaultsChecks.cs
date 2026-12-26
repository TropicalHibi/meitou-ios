using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Host;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Settings;
using Meitou.Game.Ui;
using Meitou.Ios.Start;
using Meitou.Settings;
using Meitou.Simulation;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that Restore defaults on the phone brings back the settings of a first start, also after a restart. The graphics settings are stand-ins with the
/// names, ranges and defaults of the game's catalogue; the phone test's step "defaults" does the same with the real ones.
/// </summary>
internal static class DefaultsChecks
{
    /// <summary>
    /// A first start, changed settings, Restore defaults and a second start.
    /// </summary>
    public static void Run(CheckLog log)
    {
        // On the phone the player may start the game meanwhile, and Restore defaults changes what a running game shares.
        if (OperatingSystem.IsIOS())
        {
            log.Write("  left to the phone test's step \"defaults\"");
            return;
        }

        string folder = Directory.CreateTempSubdirectory("defaults").FullName;
        (GamePlatform platform, bool tiers) = (GamePlatform.Current, QualityTiers.MetalTiers);
        try
        {
            GamePlatform.Use(new GamePlatform { FirstSettings = FirstSettings.Change });
            QualityTiers.MetalTiers = true;
            StaysAsAtFirst(Path.Combine(folder, UserConfig.FileName), log);
        }
        finally
        {
            GamePlatform.Use(platform);
            QualityTiers.MetalTiers = tiers;
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// The test itself, with the settings in <paramref name="file"/>.
    /// </summary>
    private static void StaysAsAtFirst(string file, CheckLog log)
    {
        FirstSettings.WriteIfMissing(file);
        DefaultsTest.TakeFirst(file);
        using WorldSession session = new(Vector3.Zero, (-100, -100, 100, 100), (_, _) => 0);
        List<string> wrong = DefaultsTest.Differences(Start(session, file), file);
        EngineChecks.Require(wrong.Count == 0, "Restore defaults differs from a first start: " + string.Join("; ", wrong));

        string restored = File.ReadAllText(file);
        Start(session, file).SaveNow();
        EngineChecks.Require(File.ReadAllText(file) == restored, "The restored settings are others after a restart.");
        log.Write("  " + restored.Split('\n').Length + " lines of settings are the same");
    }

    /// <summary>
    /// The settings menu as a start with the settings in <paramref name="file"/> makes it.
    /// </summary>
    private static SettingsMenu Start(WorldSession session, string file)
    {
        UserConfig config = UserConfig.LoadFrom(file, []);
        PlayerInterface player = new(session, (_, _) => 0, character => character.Position) { Width = 1748, Height = 804 };
        player.FaithfulScreens = new MyGuiScreenHost(new MyGuiResources());
        player.InterfaceScale = config.InterfaceScale;

        SettingsPanel values = StandIns();
        float limit = config.FpsLimit;
        SettingsMenu? menu = null;
        menu = new SettingsMenu(player, values, session.Bindings, Save, new Slider("Frame limit", 0, 360, () => limit, value => limit = value), config);

        foreach (Slider slider in values.Sliders)
        {
            if (config.Graphics.TryGetValue(slider.Label, out float value)) slider.Set(value);
        }

        foreach (Toggle toggle in values.Toggles)
        {
            if (config.Graphics.TryGetValue(SettingsMenu.SwitchKeyPrefix + toggle.Label, out float value)) toggle.Set(value >= 0.5f);
        }

        menu.Tiers.ApplySavedPreset();
        return menu;

        // What MetalGameLoop.SaveSettings writes.
        void Save()
        {
            config.FpsLimit = (int)limit;
            foreach (Slider slider in values.Sliders) config.Graphics[slider.Label] = slider.Get();
            foreach (Toggle toggle in values.Toggles) config.Graphics[SettingsMenu.SwitchKeyPrefix + toggle.Label] = toggle.Get() ? 1 : 0;
            menu!.Tiers.SavePreset();
            config.Save();
        }
    }

    /// <summary>
    /// The catalogue's graphics settings, which keep what they are set to.
    /// </summary>
    private static SettingsPanel StandIns()
    {
        List<Slider> sliders = [];
        List<Toggle> toggles = [];
        foreach (SettingDescription setting in LauncherSchema.Create().Sections.SelectMany(section => section.Settings).Where(setting => setting.Graphics))
        {
            float value = setting.Shown;
            if (setting.Key.StartsWith(SettingsMenu.SwitchKeyPrefix, StringComparison.Ordinal))
                toggles.Add(new Toggle(setting.Key[SettingsMenu.SwitchKeyPrefix.Length..], () => value >= 0.5f, on => value = on ? 1 : 0));
            else sliders.Add(new Slider(setting.Key, setting.Min, setting.Max, () => value, next => value = next));
        }

        WorldFrame.MarkFromCatalogue(toggles, [.. WorldFrame.LiveSwitches(new WorldOptions(), () => null, () => null, () => null)]);
        return new SettingsPanel(null!, "", sliders, toggles);
    }
}
