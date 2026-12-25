using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Ogre;
using Meitou.Ios.Checks;

namespace Meitou.Ios.Files;

/// <summary>
/// The player's own copy of Kenshi, <c>Kenshi</c> in the app's Documents folder: finds it, checks that it is whole and reads the base game's data.
/// It only reads. A check takes at least <paramref name="settle"/>, the time between two counts of the files, and then what reading the data takes.
/// </summary>
internal sealed class KenshiFolder(string documents, TimeSpan settle)
{
    /// <summary>
    /// The folder the player copies.
    /// </summary>
    public const string Name = "Kenshi";

    /// <summary>
    /// The files the game cannot start without, with the path in the folder.
    /// </summary>
    private static readonly string[] Needed = [.. LoadOrder.BaseFiles.Select(file => Path.Combine("data", file)), "resources.cfg"];

    /// <summary>
    /// What the game opens under exactly this name, and goes on without: with other capitals it would be missed without a word.
    /// </summary>
    private static readonly string[] Optional = [Path.Combine("data", "mods.cfg"), Path.Combine("data", "particles")];

    /// <summary>
    /// How a name is looked for in any capitals. Not through <see cref="GameFiles"/>, which remembers a folder's names: the player may rename them.
    /// </summary>
    private static readonly EnumerationOptions AnyCapitals = new() { MatchCasing = MatchCasing.CaseInsensitive };

    /// <summary>
    /// Checks the folder, and writes what it does to <paramref name="log"/>.
    /// </summary>
    public KenshiReport Check(CheckLog log)
    {
        KenshiReport report = Look(log);
        log.Write("  Kenshi folder: " + report.State + (report.Names.Count == 0 ? "" : ": " + string.Join(", ", report.Names)));

        return report;
    }

    /// <summary>
    /// The steps of a check, up to the first that settles it.
    /// </summary>
    private KenshiReport Look(CheckLog log)
    {
        log.Write("  checking " + Path.Combine(documents, Name));
        if (Misplaced() is { } misplaced) return misplaced;
        if (FindKenshi(documents) is not { } root) return new KenshiReport(KenshiState.NoFolder);

        KenshiReport found = new(KenshiState.Ready) { Folder = root };
        FileCount? before = Count(root);
        Thread.Sleep(settle);
        FileCount? after = Count(root);
        found = found with { Count = after ?? before ?? default };
        log.Write("  " + found.Count.Files + " files, " + found.Count.Bytes + " bytes");
        if (after is null || after != before) return found with { State = KenshiState.Copying };

        string[] missing =
        [
            .. Needed.Where(file => !File.Exists(Path.Combine(root, file)))
                .Select(file => OtherCapitals(root, file) ?? file)
                .Distinct(),
        ];
        if (missing.Length > 0) return found with { State = KenshiState.Incomplete, Names = missing };

        return Read(found, GameInstall.Open(root), log);
    }

    /// <summary>
    /// The report when the player copied what is in the Kenshi folder instead of the folder, or the folder into another of the same name.
    /// </summary>
    private KenshiReport? Misplaced()
    {
        if (GameInstall.IsValid(documents)) return new KenshiReport(KenshiState.WrongPlace) { Names = ["data"] };

        if (FindKenshi(documents) is not { } root || GameInstall.IsValid(root)) return null;
        if (FindKenshi(root) is not { } inner || !GameInstall.IsValid(inner)) return null;

        return new KenshiReport(KenshiState.WrongPlace) { Folder = root, Names = [Path.GetRelativePath(documents, inner)] };
    }

    /// <summary>
    /// The folder <c>Kenshi</c> in <paramref name="parent"/>, else one that differs only in capitals, else null.
    /// </summary>
    private static string? FindKenshi(string parent)
    {
        string exact = Path.Combine(parent, Name);
        return Directory.Exists(exact) ? exact : Directory.EnumerateDirectories(parent, Name, AnyCapitals).FirstOrDefault();
    }

    /// <summary>
    /// Counts the files; null when one went away meanwhile.
    /// </summary>
    private static FileCount? Count(string root)
    {
        int files = 0;
        long bytes = 0;

        try
        {
            foreach (FileInfo file in new DirectoryInfo(root).EnumerateFiles("*", SearchOption.AllDirectories))
            {
                files++;
                bytes += file.Length;
            }
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }

        return new FileCount(files, bytes);
    }

    /// <summary>
    /// The first part of the path <paramref name="name"/> that is there with other capitals only, as <c>data (Data)</c>; null when there is none.
    /// </summary>
    private static string? OtherCapitals(string root, string name)
    {
        string path = "";
        foreach (string part in name.Split(Path.DirectorySeparatorChar))
        {
            string parent = Path.Combine(root, path);
            path = Path.Combine(path, part);
            if (Path.Exists(Path.Combine(root, path))) continue;

            string? found = Directory.EnumerateFileSystemEntries(parent, part, AnyCapitals).FirstOrDefault();
            return found is null ? null : path + " (" + Path.GetRelativePath(root, found) + ")";
        }

        return null;
    }

    /// <summary>
    /// Reads the base game's data as the game does, without mods.
    /// </summary>
    private static KenshiReport Read(KenshiReport found, GameInstall install, CheckLog log)
    {
        string[] absent =
        [
            .. OgreScriptResources.ReadConfig(Path.Combine(install.Root, "resources.cfg"), install.Root).Skipped
                .Where(location => location.Type == "FileSystem")
                .Select(location => Path.GetRelativePath(install.Root, location.Path)),
            .. Optional.Select(name => OtherCapitals(install.Root, name)).OfType<string>(),
        ];
        log.Write("  not there, but not needed: " + (absent.Length == 0 ? "nothing" : string.Join(", ", absent)));

        LoadOrder first = LoadOrder.BaseGame(install);
        first.Entries.RemoveRange(1, first.Entries.Count - 1);
        GameDatabase game = Load(first, log);
        if (!DamagedFiles(game).Any()) game = Load(LoadOrder.BaseGame(install), log);

        string[] damaged = [.. DamagedFiles(game)];
        KenshiReport report = found with { Absent = absent, Records = game.Records.Count };
        return damaged.Length == 0 ? report : report with { State = KenshiState.Damaged, Names = damaged };
    }

    /// <summary>
    /// Loads the files of <paramref name="order"/> and logs the records, the time, the memory use and the problems.
    /// </summary>
    private static GameDatabase Load(LoadOrder order, CheckLog log)
    {
        log.Write("  reading " + string.Join(", ", order.Entries.Select(entry => entry.Name)) + ", memory " + MemoryUse.Describe());
        GameDatabase? game = null;
        string time = Timing.Once(() => game = GameDatabase.Load(order));

        log.Write("  " + game!.Records.Count + " records (" + game.BuiltInRecords.Count + " added or completed by Meitou), " + time
            + ", memory " + MemoryUse.Describe());
        foreach (GameDataIssue issue in game.Issues.Where(issue => issue.IsProblem)) log.Write("  " + issue.Kind + ": " + issue);

        return game;
    }

    /// <summary>
    /// The data files that were not read, or not to their end, by their name.
    /// </summary>
    private static IEnumerable<string> DamagedFiles(GameDatabase game) =>
        game.Issues
            .Where(issue => issue.Kind is GameDataIssueKind.DataFileNotLoaded or GameDataIssueKind.DataFileDamaged)
            .Select(issue => issue.File)
            .Distinct();
}
