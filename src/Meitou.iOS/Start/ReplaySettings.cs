using System.Text.Json;
using Meitou.Game.Host;

namespace Meitou.Ios.Start;

/// <summary>
/// Meitou's Instant replay on the phone: off until the player turns it on, since it records every tick of the game into up to 256 MB of memory.
/// </summary>
internal static class ReplaySettings
{
    /// <summary>
    /// The setting's name in the file, as <see cref="UserConfig"/> saves it.
    /// </summary>
    private const string Key = "instantReplay";

    /// <summary>
    /// Turns it off in a settings <paramref name="file"/> from before Meitou had it, where the game would take its own default, on; true when it did.
    /// What the player chose stays. Before anything else saves the settings, which writes the name.
    /// </summary>
    public static bool TurnOffOnce(string file)
    {
        if (!File.Exists(file) || Names(file)) return false;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        settings.InstantReplay = false;
        settings.Save();
        return true;
    }

    /// <summary>
    /// Whether <paramref name="file"/> has the setting, or can't be read, which is left to the game.
    /// </summary>
    private static bool Names(string file)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));
            return document.RootElement.ValueKind != JsonValueKind.Object || document.RootElement.TryGetProperty(Key, out _);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"phone     could not look for {Key} in {file}: {error.Message}");
            return true;
        }
    }
}
