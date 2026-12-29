using Meitou.Game.Host;
using Meitou.Game.Settings;
using Meitou.Ios.Display;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Start;

/// <summary>
/// The settings a first start on the phone finds, and that Restore defaults brings back. The game's own have its High preset, which is too much.
/// </summary>
internal static class FirstSettings
{
    /// <summary>
    /// The screen the settings are for, known when the game starts.
    /// </summary>
    public static HudRoom Room { get; set; } = new(874, 402, 62, 21);

    /// <summary>
    /// Changes the game's default <paramref name="settings"/> to the phone's.
    /// </summary>
    public static void Change(UserConfig settings)
    {
        settings.GraphicsPreset = QualityTiers.PresetNames[QualityTiers.PotatoPreset];
        settings.FpsLimit = FrameTicks.Default;
        settings.InterfaceScale = TouchSettings.Scale(Room);
        settings.Tutorials = false;
        settings.MeitouMainMenu = true;
        settings.DiscordPresence = false;
        settings.InstantReplay = false;
    }

    /// <summary>
    /// Writes <paramref name="file"/> unless it is there; true when it was written.
    /// </summary>
    public static bool WriteIfMissing(string file)
    {
        if (File.Exists(file)) return false;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        Change(settings);
        settings.Save();

        return true;
    }
}
