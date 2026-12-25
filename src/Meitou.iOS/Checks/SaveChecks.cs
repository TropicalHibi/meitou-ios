using Meitou.Data.Save;
using Meitou.Game.Host;
using Meitou.Ios.Start;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks what keeps a game safe when iOS ends the app: a save moved aside gets its name back, and leaving the app asks for one save at a time.
/// </summary>
internal static class SaveChecks
{
    /// <summary>
    /// Runs the checks in a folder of their own, deleted afterwards.
    /// </summary>
    public static void Run(CheckLog log)
    {
        string folder = Path.Combine(Path.GetTempPath(), "meitou-save-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            RecoversTheOldSave(folder);
            ContinueIsForgotten(Path.Combine(folder, UserConfig.FileName));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        AsksOnceAMinute();
        WithdrawsWhatWasNotTaken();
    }

    /// <summary>
    /// The states a write leaves behind when it is cut off: before the renames, between them and after them.
    /// </summary>
    private static void RecoversTheOldSave(string root)
    {
        MakeSave(root, "before", "old");
        MakeSave(root, "_current1", "half");
        MakeSave(root, "between.old", "old");
        MakeSave(root, "after", "new");
        MakeSave(root, "after.old", "old");
        MakeSave(root, Path.Combine("run", "nested.old"), "old");
        Directory.CreateDirectory(Path.Combine(root, "empty.old"));

        EngineChecks.Require(SaveFolders.Recover(root) == 2, "Not two saves were recovered.");
        EngineChecks.Require(ReadSave(root, "between") == "old", "The save between the renames is not back.");
        EngineChecks.Require(ReadSave(root, Path.Combine("run", "nested")) == "old", "The save in a folder is not back.");
        EngineChecks.Require(ReadSave(root, "before") == "old" && ReadSave(root, "after") == "new", "A whole save was changed.");
        EngineChecks.Require(ReadSave(root, "after.old") == "old" && ReadSave(root, "_current1") == "half", "Something was deleted.");
        EngineChecks.Require(SaveFolders.Recover(root) == 0, "A second start recovers again.");
    }

    /// <summary>
    /// The menu's Continue has no path of its own any more, and the other settings stay.
    /// </summary>
    private static void ContinueIsForgotten(string file)
    {
        FirstSettings.WriteIfMissing(file);
        UserConfig settings = UserConfig.LoadFrom(file, []);
        settings.ContinueSave = "/an/older/place";
        settings.Save();

        SaveFolders.ForgetContinue(file);
        UserConfig read = UserConfig.LoadFrom(file, []);
        EngineChecks.Require(read is { ContinueSave: null, MeitouMainMenu: true }, "The settings are not as before without the path.");
    }

    /// <summary>
    /// A second save comes a minute after the last one that was written; one that failed does not count. iOS gets each time back.
    /// </summary>
    private static void AsksOnceAMinute()
    {
        HandClock clock = new();
        GamePlatform platform = new();
        int awake = 0;
        LeaveSave save = new(platform, () =>
        {
            awake++;
            return () => awake--;
        }, clock);

        save.Ask();
        Action<bool>? first = platform.TakeSaveAsked();
        save.Ask();
        EngineChecks.Require(first is not null && platform.TakeSaveAsked() is null, "A save under way is asked for again.");
        first!(false);
        EngineChecks.Require(awake == 0, "The time from iOS was not given back.");

        save.Ask();
        Action<bool>? second = platform.TakeSaveAsked();
        EngineChecks.Require(second is not null && awake == 1, "A save that failed is not tried again.");
        second!(true);

        clock.Now += TimeSpan.FromSeconds(59);
        save.Ask();
        EngineChecks.Require(platform.TakeSaveAsked() is null, "The game saves again within a minute.");

        clock.Now += TimeSpan.FromSeconds(1);
        save.Ask();
        EngineChecks.Require(platform.TakeSaveAsked() is not null, "The game does not save again after a minute.");
    }

    /// <summary>
    /// What the game did not take before it had to rest is off, and iOS gets its time back.
    /// </summary>
    private static void WithdrawsWhatWasNotTaken()
    {
        GamePlatform platform = new();
        bool rested = false;
        LeaveSave save = new(platform, () => () => rested = true, new HandClock());
        save.Ask();
        save.Withdraw();

        EngineChecks.Require(rested && platform.TakeSaveAsked() is null, "The save stays asked for.");
    }

    /// <summary>
    /// Makes a save's folder with <paramref name="text"/> in it.
    /// </summary>
    private static void MakeSave(string root, string name, string text)
    {
        string folder = Path.Combine(root, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, SaveFolder.QuickSaveName), text);
    }

    /// <summary>
    /// The text in a save's folder; empty when it is not there.
    /// </summary>
    private static string ReadSave(string root, string name)
    {
        string file = Path.Combine(root, name, SaveFolder.QuickSaveName);
        return File.Exists(file) ? File.ReadAllText(file) : "";
    }
}
