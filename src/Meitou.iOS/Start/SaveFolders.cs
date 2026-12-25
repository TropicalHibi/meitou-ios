using Meitou.Content;
using Meitou.Data.Save;
using Meitou.Game.Host;
using Meitou.Simulation.Saving;

namespace Meitou.Ios.Start;

/// <summary>
/// What the saves need before the game starts, because iOS ends apps at any moment and may move the app's folder with an update.
/// </summary>
internal static class SaveFolders
{
    /// <summary>
    /// What <see cref="SaveWriter"/> adds to a save's name while a newer one takes its place.
    /// </summary>
    private const string Replaced = ".old";

    /// <summary>
    /// Gives each save under <paramref name="root"/> its name back that was moved aside for a newer one which never came, also in the player's folders.
    /// Deletes nothing. Returns how many.
    /// </summary>
    public static int Recover(string root)
    {
        if (!Directory.Exists(root)) return 0;

        int recovered = 0;
        foreach (string folder in Directory.GetDirectories(root))
        {
            bool save = File.Exists(Path.Combine(folder, SaveFolder.QuickSaveName));
            if (save && folder.EndsWith(Replaced, StringComparison.Ordinal)) recovered += Restore(folder) ? 1 : 0;
            if (!save && !SaveCatalog.IsTempDirectory(Path.GetFileName(folder))) recovered += Recover(folder);
        }

        return recovered;
    }

    /// <summary>
    /// The newest whole save, Meitou's or one in the Kenshi folder; null without one.
    /// </summary>
    public static string? Newest(string kenshi) =>
        SaveCatalog.Scan(QuickSave.DefaultRoot, GameInstall.Open(kenshi).SaveDirectory).FirstOrDefault()?.Folder;

    /// <summary>
    /// Clears the save that the menu's Continue loads from the settings in <paramref name="file"/>: the game then takes the newest of its own. The kept path
    /// is wrong once iOS moved the app's folder, and older than a save written while the app was being left.
    /// </summary>
    public static void ForgetContinue(string file)
    {
        if (!File.Exists(file)) return;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        if (settings.ContinueSave is null) return;

        settings.ContinueSave = null;
        settings.Save();
    }

    /// <summary>
    /// Moves a save back to its name, unless the newer one is there; false when it stays.
    /// </summary>
    private static bool Restore(string folder)
    {
        string name = folder[..^Replaced.Length];
        if (Directory.Exists(name)) return false;

        try
        {
            Directory.Move(folder, name);
            Console.WriteLine($"phone     recovered the save {Path.GetFileName(name)}");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"phone     could not recover the save {Path.GetFileName(name)}: {e.Message}");
            return false;
        }
    }
}
