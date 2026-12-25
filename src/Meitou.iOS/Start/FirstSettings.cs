using Meitou.Game.Host;
using Meitou.Game.Settings;

namespace Meitou.Ios.Start;

/// <summary>
/// The settings a first start on the phone finds. Without a settings file the game takes its High preset, which is too much to begin with.
/// </summary>
internal static class FirstSettings
{
    /// <summary>
    /// Writes <paramref name="file"/> unless it is there; true when it was written.
    /// </summary>
    public static bool WriteIfMissing(string file)
    {
        if (File.Exists(file)) return false;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        settings.GraphicsPreset = QualityTiers.PresetNames[QualityTiers.PotatoPreset];
        settings.MeitouMainMenu = true;
        settings.DiscordPresence = false;
        settings.Save();

        return true;
    }
}
