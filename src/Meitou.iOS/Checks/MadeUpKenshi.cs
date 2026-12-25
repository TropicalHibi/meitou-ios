using Meitou.Data;
using Meitou.Data.Fcs;

namespace Meitou.Ios.Checks;

/// <summary>
/// A small made-up Kenshi folder in the app's temporary files, deleted afterwards. Nothing in it is from the game. The capitals of some names differ
/// from those that ask for them, as in the real game (docs/formats/overview.md, "Resource lookup and mod overrides").
/// </summary>
internal sealed class MadeUpKenshi : IDisposable
{
    /// <summary>
    /// The records of the four data files together.
    /// </summary>
    public const int Records = 4;

    /// <summary>
    /// The folder that <c>resources.cfg</c> names and that is not there.
    /// </summary>
    public static readonly string AbsentFolder = Path.Combine("data", "nowhere");

    /// <summary>
    /// The folder that stands for the app's Documents.
    /// </summary>
    public string Documents { get; } = Path.Combine(Path.GetTempPath(), "meitou-kenshi-check-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Makes the empty Documents folder.
    /// </summary>
    public MadeUpKenshi() => Directory.CreateDirectory(Documents);

    /// <summary>
    /// Writes a whole Kenshi into <paramref name="folder"/> of Documents; returns its path.
    /// </summary>
    public string Fill(string folder)
    {
        string root = Path.Combine(Documents, folder), data = Path.Combine(root, "data");
        Directory.CreateDirectory(data);
        foreach (string name in LoadOrder.BaseFiles) FcsWriter.WriteFile(DataFile(name), Path.Combine(data, name));

        Write(root, "resources.cfg", "[General]\nFileSystem=./data/particles/textures\nFileSystem=./data/nowhere\n");
        Write(root, "data/particles/Textures/Smoke_A.dds", "smoke");
        Write(root, "data/Buildings/Parts/automine.XML", "<mine/>");
        return root;
    }

    /// <summary>
    /// Every file with its size and the time it was last written.
    /// </summary>
    public string[] Describe() =>
    [
        .. new DirectoryInfo(Documents).EnumerateFiles("*", SearchOption.AllDirectories)
            .Select(file => file.FullName + " " + file.Length + " " + file.LastWriteTimeUtc.Ticks)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>
    /// Deletes everything.
    /// </summary>
    public void Dispose() => Directory.Delete(Documents, recursive: true);

    /// <summary>
    /// A data file of one record.
    /// </summary>
    private static FcsFile DataFile(string name)
    {
        FcsFile file = new() { Author = "Meitou", NextId = 2 };
        file.Records.Add(new FcsRecord { RecordType = FcsRecordType.Item, Name = "Check item", StringId = "1-" + name, ByteSize = 1 });
        return file;
    }

    /// <summary>
    /// Writes a text file, with the folders above it.
    /// </summary>
    private static void Write(string root, string name, string text)
    {
        string path = Path.Combine(root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
