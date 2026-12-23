using System.Numerics;
using Meitou.Data.Fcs;
using Meitou.Localisation;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that Core and Data load and do real work.
/// </summary>
internal static class LibraryChecks
{
    /// <summary>
    /// Core: loads the built-in German texts, an embedded resource, and looks one up.
    /// </summary>
    public static void Core(CheckLog log)
    {
        GettextCatalog german = MeitouTranslations.Load("de_DE", localeFolder: null);
        string? text = german.Find("Continue");

        log.Write("  " + german.Count + " German texts, Continue = " + text);
        EngineChecks.Require(text == "Weiter", "The German text of Continue is not Weiter.");
    }

    /// <summary>
    /// Data: writes a small made-up mod to memory, reads it back and compares.
    /// </summary>
    public static void Data(CheckLog log)
    {
        FcsFile written = SampleMod();
        using MemoryStream stream = new();
        FcsWriter.Write(written, stream);
        byte[] first = stream.ToArray();

        stream.Position = 0;
        FcsFile read = FcsReader.Read(stream);
        using MemoryStream again = new();
        FcsWriter.Write(read, again);

        log.Write("  " + first.Length + " bytes, " + read.Records.Count + " record");
        EngineChecks.Require(read.Author == written.Author && read.Records.Count == 1, "The mod read back is not the one written.");
        CompareRecords(written.Records[0], read.Records[0]);
        EngineChecks.Require(first.AsSpan().SequenceEqual(again.ToArray()), "The mod read back does not write the same bytes.");
    }

    /// <summary>
    /// A mod of one record with a value in several of its tables.
    /// </summary>
    public static FcsFile SampleMod()
    {
        FcsRecord record = new() { RecordType = FcsRecordType.Item, Name = "Check item", StringId = "1-check.mod", ByteSize = 1 };
        record.Ints["value"] = -42;
        record.Ints["stackable"] = 5;
        record.Floats["weight"] = 1.25f;
        record.Bools["trade"] = true;
        record.Strings["description"] = "Größe, 大きさ";
        record.Vector3S["offset"] = new Vector3(1, -2, 0.5f);
        record.References["parts"] = [new FcsReference("2-check.mod", 1, 2, 3)];

        return new FcsFile { Author = "Meitou", NextId = 2, Records = { record } };
    }

    /// <summary>
    /// Fails the check when a value of the record changed.
    /// </summary>
    private static void CompareRecords(FcsRecord expected, FcsRecord actual)
    {
        bool same = actual.RecordType == expected.RecordType && actual.Name == expected.Name && actual.StringId == expected.StringId
            && actual.Ints["value"] == expected.Ints["value"] && actual.Floats["weight"] == expected.Floats["weight"]
            && actual.Bools["trade"] == expected.Bools["trade"] && actual.Strings["description"] == expected.Strings["description"]
            && actual.Vector3S["offset"] == expected.Vector3S["offset"] && actual.References["parts"][0] == expected.References["parts"][0];

        EngineChecks.Require(same, "A value of the record changed.");
    }
}
