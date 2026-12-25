using Meitou.Game.Host;

namespace Meitou.Ios.Touch;

/// <summary>
/// The Interface scale that fits the screen. It is written once, also into settings that an earlier version of the app left, so that what the player
/// chooses afterwards stays.
/// </summary>
internal static class TouchSettings
{
    /// <summary>
    /// The least size of a bar's unit in points: 1.5 on an iPhone 18 Pro. The phone layout takes a larger one itself where its keys need it.
    /// </summary>
    private const float LeastUnit = 0.62f;

    /// <summary>
    /// The largest Interface scale that the bars follow.
    /// </summary>
    private const float MostScale = 1.6f;

    /// <summary>
    /// What a file beside the settings is called once it was written.
    /// </summary>
    private const string DoneSuffix = ".touch2";

    /// <summary>
    /// The same of the app's first version with touch, which also moved the bars in from the edges: the phone layout keeps clear by itself.
    /// </summary>
    private const string FirstSuffix = ".touch";

    /// <summary>
    /// Writes it into the settings <paramref name="file"/> for a screen with <paramref name="room"/>; false when that was done before or could not be
    /// saved. A scale the player has already changed stays.
    /// </summary>
    public static bool WriteOnce(string file, HudRoom room)
    {
        string done = file + DoneSuffix;
        if (File.Exists(done)) return false;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        if (settings.InterfaceScale == 1) settings.InterfaceScale = Scale(room);
        if (File.Exists(file + FirstSuffix)) settings.HudLayout = null;
        settings.Save();
        if (!File.Exists(file))
        {
            Console.WriteLine($"touch     the Interface scale could not be saved to {file}; the next start tries again");
            return false;
        }

        try
        {
            File.WriteAllText(done, "The Interface scale was written into the settings once. Delete this file to have it written again.\n");
            File.Delete(file + FirstSuffix);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"touch     {done} could not be written, so the next start checks the settings again: {error.Message}");
        }

        return true;
    }

    /// <summary>
    /// The Interface scale at which a bar's unit has <see cref="LeastUnit"/>, in steps of a tenth: 1.5 on an iPhone 18 Pro, 1 on an iPad.
    /// </summary>
    private static float Scale(HudRoom room)
    {
        // The game's formula (HudComposer.ComputeBaseScale) without its limits, which a phone's picture does not reach.
        float unit = Math.Min(room.Width / 1920, room.Height / 1080) * 1.11f;
        return Math.Clamp(MathF.Round(LeastUnit / unit, 1), 1, MostScale);
    }
}
