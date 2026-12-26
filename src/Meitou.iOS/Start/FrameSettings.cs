using Meitou.Game.Host;
using Meitou.Ios.Display;

namespace Meitou.Ios.Start;

/// <summary>
/// The saved frame limit on the phone.
/// </summary>
internal static class FrameSettings
{
    /// <summary>
    /// Puts <see cref="FrameTicks.Default"/> into the settings <paramref name="file"/> when it has a limit that the phone's slider does not offer, such as
    /// the game's own default; true when it did.
    /// </summary>
    public static bool Correct(string file)
    {
        UserConfig settings = UserConfig.LoadFrom(file, []);
        if (settings.FpsLimit is >= FrameTicks.Least and <= FrameTicks.Most) return false;

        settings.FpsLimit = FrameTicks.Default;
        settings.Save();
        return true;
    }
}
