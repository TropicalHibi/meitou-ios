using System.Text.Json;
using Meitou.Content;
using Meitou.Game;
using Meitou.Game.Host;
using Meitou.Game.Settings;

namespace Meitou.Ios.Start;

/// <summary>
/// Compares the settings of a first start with those that Restore defaults leaves (<see cref="StartStep.Defaults"/>). It works in a data folder of its own,
/// so the player's settings and saves are not touched.
/// </summary>
internal static class DefaultsTest
{
    /// <summary>
    /// The test's data folder, in the caches.
    /// </summary>
    private const string FolderName = "defaults-test";

    /// <summary>
    /// The running game's settings menu; null before it is made.
    /// </summary>
    private static SettingsMenu? s_menu;

    /// <summary>
    /// The settings that a first start writes without a value (null): they stand for their default, or for what Kenshi's own settings say.
    /// </summary>
    private static HashSet<string> s_unset = [];

    /// <summary>
    /// Keeps the game's settings menu for the test.
    /// </summary>
    public static void Take(SettingsMenu menu) => s_menu = menu;

    /// <summary>
    /// Makes an empty folder under <paramref name="caches"/> the game's data folder for the rest of this launch.
    /// </summary>
    public static void UseFreshFolder(string caches)
    {
        string folder = Path.Combine(caches, FolderName);
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);

        Directory.CreateDirectory(folder);
        DataFolder.Use(folder);
        Console.WriteLine($"defaults  a first start in {folder}");
    }

    /// <summary>
    /// Keeps which settings have no value in <paramref name="file"/>, just written by a first start: the game fills some in from Kenshi's own.
    /// </summary>
    public static void TakeFirst(string file) => s_unset = [.. Read(file).Where(value => value.Value == "null").Select(value => value.Key)];

    /// <summary>
    /// Runs the test on the running game, whose settings are those of a first start, and logs how it went. Game thread.
    /// </summary>
    public static void Run()
    {
        if (s_menu is not { } menu)
        {
            Console.WriteLine("defaults  FAILED: there is no settings menu");
            return;
        }

        List<string> wrong = Differences(menu, UserConfig.DefaultPath);
        foreach (string line in wrong) Console.WriteLine("defaults  FAILED: " + line);
        if (wrong.Count == 0) Console.WriteLine("defaults  the same after Restore defaults as after a first start");
    }

    /// <summary>
    /// What is wrong with the first start's settings in <paramref name="menu"/>, and how those after Restore defaults differ from them. The menu saves to
    /// <paramref name="file"/>.
    /// </summary>
    public static List<string> Differences(SettingsMenu menu, string file)
    {
        Dictionary<string, string> first = Saved(menu, file);
        List<string> wrong = NotFirst(menu.Config);

        ChangeSome(menu);
        if (Changed(first, Saved(menu, file)).Count < 5) wrong.Add("the settings did not change before the test");

        menu.Reset();
        wrong.AddRange(Changed(first, Saved(menu, file)));
        return wrong;
    }

    /// <summary>
    /// What in <paramref name="settings"/> is not as the app's first start has it.
    /// </summary>
    private static List<string> NotFirst(UserConfig settings)
    {
        UserConfig wanted = new();
        FirstSettings.Change(wanted);

        List<string> wrong = [];
        if (settings.GraphicsPreset != wanted.GraphicsPreset) wrong.Add($"a first start has the preset {settings.GraphicsPreset}");
        if (settings.FpsLimit != wanted.FpsLimit) wrong.Add($"a first start has the frame limit {settings.FpsLimit}");
        if (settings.InterfaceScale != wanted.InterfaceScale) wrong.Add($"a first start has the interface scale {settings.InterfaceScale}");
        if (settings.Tutorials != wanted.Tutorials) wrong.Add($"a first start has the tutorial hints {settings.Tutorials}");
        return wrong;
    }

    /// <summary>
    /// Changes what the phone's first start sets, and the size the game draws at.
    /// </summary>
    private static void ChangeSome(SettingsMenu menu)
    {
        menu.Tiers.PresetEntry.Choice!.Choose(QualityTiers.PotatoPreset + 1);
        menu.FrameLimit.Set(120);
        menu.Player.InterfaceScale = menu.Config.InterfaceScale = 1;
        menu.Config.Tutorials = true;
        menu.Config.MetalRenderDivisor = 3;
        menu.Config.MetalUiAtScreenResolution = false;
    }

    /// <summary>
    /// The settings as <paramref name="menu"/> saves them to <paramref name="file"/>: each value by its path.
    /// </summary>
    private static Dictionary<string, string> Saved(SettingsMenu menu, string file)
    {
        menu.SaveNow();
        return Read(file);
    }

    /// <summary>
    /// The values in <paramref name="file"/>, each by its path.
    /// </summary>
    private static Dictionary<string, string> Read(string file)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));
        Dictionary<string, string> values = [];
        Add(values, "", document.RootElement);
        return values;
    }

    /// <summary>
    /// Adds the values in <paramref name="element"/>, whose path is <paramref name="path"/>.
    /// </summary>
    private static void Add(Dictionary<string, string> values, string path, JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            values[path] = element.GetRawText();
            return;
        }

        foreach (JsonProperty property in element.EnumerateObject()) Add(values, $"{path}/{property.Name}", property.Value);
    }

    /// <summary>
    /// Every value that is not the same in <paramref name="after"/>, as a line for the log. Those in
    /// <see cref="s_unset"/> are left out: Restore defaults writes the game's default there, which can differ from what Kenshi's settings say.
    /// </summary>
    private static List<string> Changed(Dictionary<string, string> before, Dictionary<string, string> after) =>
    [
        .. before.Keys.Union(after.Keys)
            .Where(key => before.GetValueOrDefault(key) != after.GetValueOrDefault(key) && !IsUnset(key))
            .Select(key => $"{key} was {before.GetValueOrDefault(key, "not there")} and is {after.GetValueOrDefault(key, "not there")}"),
    ];

    /// <summary>
    /// Whether <paramref name="key"/>, or the group it is in, has no value at a first start.
    /// </summary>
    private static bool IsUnset(string key) => s_unset.Contains(key) || key.LastIndexOf('/') is > 0 and int end && IsUnset(key[..end]);
}
