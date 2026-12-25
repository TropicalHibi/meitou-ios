using Meitou.Content;
using Meitou.Data.Ogre;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the game finds Kenshi's files when it asks with other capitals than the file's: Windows does not care, an iPhone does.
/// </summary>
internal static class FileNameChecks
{
    /// <summary>
    /// Looks files of a made-up Kenshi up through the classes the game uses: by name, by a record's path and by a full path.
    /// </summary>
    public static void Run(CheckLog log)
    {
        using MadeUpKenshi kenshi = new();
        string root = kenshi.Fill("Kenshi");
        AssetLocator assets = new(GameInstall.Open(root));

        Expect(root, "data/particles/Textures/Smoke_A.dds", assets.Find("smoke_a.DDS"));
        Expect(root, "data/particles/Textures/Smoke_A.dds", assets.Find(@".\data\particles\textures\smoke_a.dds"));
        Expect(root, "data/Buildings/Parts/automine.XML", assets.Find(@".\data\buildings\parts\automine.xml"));
        Expect(root, "data/Buildings/Parts/automine.XML", GameFiles.Resolve(Path.Combine(root, "DATA", "buildings", "parts", "Automine.xml")));
        EngineChecks.Require(assets.Find("nothing.dds") is null, "A file was found that is not there.");

        log.Write("  4 names found in other capitals");
    }

    /// <summary>
    /// Fails unless the file at <paramref name="expected"/> was found.
    /// </summary>
    private static void Expect(string root, string expected, string? found) =>
        EngineChecks.Require(found == Path.Combine(root, expected), "Instead of " + expected + " the game finds " + (found ?? "nothing") + ".");
}
