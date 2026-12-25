using Meitou.Ios.Checks;

namespace Meitou.Ios.Files;

/// <summary>
/// Keeps the player's Kenshi folder out of the phone's backups: it can be copied again and is large. Copying the folder anew loses the mark, so it is
/// set at every check (https://developer.apple.com/documentation/foundation/urlresourcekey/isexcludedfrombackupkey).
/// </summary>
internal static class BackupMark
{
    /// <summary>
    /// Marks <paramref name="folder"/> and logs what iOS says it is marked as afterwards.
    /// </summary>
    public static void Exclude(string folder, CheckLog log)
    {
        NSError? error = NSFileManager.SetSkipBackupAttribute(folder, true);
        bool excluded = NSFileManager.GetSkipBackupAttribute(folder);

        log.Write("  left out of backups: " + excluded + (error is null ? "" : ", " + error.LocalizedDescription));
    }
}
