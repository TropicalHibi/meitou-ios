using Meitou.Ios.Files;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks what <see cref="KenshiFolder"/> says about a folder in every state the player can leave it in, with a small made-up Kenshi.
/// </summary>
internal static class KenshiFolderChecks
{
    /// <summary>
    /// Runs the checks one after another.
    /// </summary>
    public static void Run(CheckLog log)
    {
        NoFolderOrMisplaced(log);
        WholeFolder(log);
        MissingFile(log);
        CutOffFile(log);
        GrowingFile(log);
    }

    /// <summary>
    /// Nothing copied yet, then what is in the Kenshi folder without the folder, then a Kenshi folder in a Kenshi folder.
    /// </summary>
    private static void NoFolderOrMisplaced(CheckLog log)
    {
        using MadeUpKenshi loose = new(), nested = new();
        Expect(loose, log, KenshiState.NoFolder);

        loose.Fill("");
        Expect(loose, log, KenshiState.WrongPlace, "data");

        string inner = Path.Combine("Kenshi", "Kenshi");
        nested.Fill(inner);
        Expect(nested, log, KenshiState.WrongPlace, inner);
    }

    /// <summary>
    /// A whole folder is read, also when it is written <c>kenshi</c>, and nothing in it changes.
    /// </summary>
    private static void WholeFolder(CheckLog log)
    {
        using MadeUpKenshi kenshi = new();
        kenshi.Fill("kenshi");
        string[] before = kenshi.Describe();

        KenshiReport report = Expect(kenshi, log, KenshiState.Ready);
        EngineChecks.Require(report.Count.Files == before.Length, "Counted " + report.Count.Files + " files instead of " + before.Length + ".");
        EngineChecks.Require(report.Records >= MadeUpKenshi.Records, "Only " + report.Records + " records were read.");
        EngineChecks.Require(report.AbsentFolders.SequenceEqual([MadeUpKenshi.AbsentFolder]), "The folder that is not there was not named.");
        EngineChecks.Require(before.SequenceEqual(kenshi.Describe()), "The check changed the Kenshi folder.");
    }

    /// <summary>
    /// A missing file is named, and one with other capitals than the game's with both names.
    /// </summary>
    private static void MissingFile(CheckLog log)
    {
        using MadeUpKenshi kenshi = new();
        string root = kenshi.Fill("Kenshi");
        string wanted = Path.Combine("data", "rebirth.mod"), there = Path.Combine("data", "Rebirth.mod");
        File.Move(Path.Combine(root, wanted), Path.Combine(root, there));
        Expect(kenshi, log, KenshiState.Incomplete, wanted + " (" + there + ")");

        File.Delete(Path.Combine(root, there));
        Expect(kenshi, log, KenshiState.Incomplete, wanted);
    }

    /// <summary>
    /// A data file that ends too early is named, whether it is the first or a later one.
    /// </summary>
    private static void CutOffFile(CheckLog log)
    {
        foreach (string name in new[] { "gamedata.base", "Dialogue.mod" })
        {
            using MadeUpKenshi kenshi = new();
            string root = kenshi.Fill("Kenshi");
            using (FileStream file = new(Path.Combine(root, "data", name), FileMode.Open)) file.SetLength(file.Length / 2);

            Expect(kenshi, log, KenshiState.Damaged, name);
        }
    }

    /// <summary>
    /// Files that grow between the two counts are still being copied.
    /// </summary>
    private static void GrowingFile(CheckLog log)
    {
        using MadeUpKenshi kenshi = new();
        string growing = Path.Combine(kenshi.Fill("Kenshi"), "data", "sound.bnk");
        bool stop = false;
        Thread copy = new(() =>
        {
            while (!Volatile.Read(ref stop))
            {
                File.AppendAllText(growing, "more");
                Thread.Sleep(1);
            }
        })
        {
            IsBackground = true,
            Name = "Kenshi copy check",
        };
        copy.Start();

        try
        {
            Expect(new KenshiFolder(kenshi.Documents, TimeSpan.FromMilliseconds(200)), log, KenshiState.Copying, []);
        }
        finally
        {
            Volatile.Write(ref stop, true);
            copy.Join();
        }
    }

    /// <summary>
    /// Checks a folder that nobody changes meanwhile.
    /// </summary>
    private static KenshiReport Expect(MadeUpKenshi kenshi, CheckLog log, KenshiState state, params string[] names) =>
        Expect(new KenshiFolder(kenshi.Documents, TimeSpan.Zero), log, state, names);

    /// <summary>
    /// Checks the folder and fails unless it is in <paramref name="state"/>, about <paramref name="names"/>, with a text for the player.
    /// </summary>
    private static KenshiReport Expect(KenshiFolder folder, CheckLog log, KenshiState state, string[] names)
    {
        KenshiReport report = folder.Check(log);
        string text = KenshiMessage.For(report);
        log.Write("  " + text.ReplaceLineEndings(" "));

        EngineChecks.Require(report.State == state, "The folder is " + report.State + " instead of " + state + ".");
        EngineChecks.Require(report.Names.SequenceEqual(names), "The check names " + string.Join(", ", report.Names) + ".");
        EngineChecks.Require(names.All(text.Contains), "The text does not name " + string.Join(", ", names) + ".");
        return report;
    }
}
