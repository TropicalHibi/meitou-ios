using System.Text.Json;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks the JSON code that finds its types' members by reflection, which a trimmed app can have turned off
/// (JsonSerializerIsReflectionEnabledByDefault in the project).
/// </summary>
internal static class JsonCheck
{
    /// <summary>
    /// Saves a container with one made-up item, loads it and compares.
    /// </summary>
    public static void Container(CheckLog log)
    {
        log.Write("  reflection enabled " + JsonSerializer.IsReflectionEnabledByDefault);

        FcsFile mod = LibraryChecks.SampleMod();
        GameDatabase database = new();
        database.Apply(mod, "check.mod");
        ItemFactory factory = new(database, GameConstants.Default);
        ItemInstance item = factory.Create(mod.Records[0].StringId, quantity: 3)!;
        (item.X, item.Y, item.Level, item.ColourId) = (2, 1, 7, "3-check.mod");
        Inventory written = new();
        written.Items.Add(item);

        string text = "";
        Inventory read = new();
        log.Write("  write " + Timing.Once(() => text = ContainerSave.Write(written)!));
        log.Write("  " + text);
        log.Write("  read " + Timing.Once(() => ContainerSave.Read(text, read, factory)));

        EngineChecks.Require(read.Items.Count == 1, "The container read back holds " + read.Items.Count + " items.");
        Compare(item, read.Items[0]);
        EngineChecks.Require(ContainerSave.Write(read) == text, "The container read back does not write the same text.");
    }

    /// <summary>
    /// Fails the check when a saved value of the item changed.
    /// </summary>
    private static void Compare(ItemInstance expected, ItemInstance actual)
    {
        bool same = actual.Record == expected.Record && actual.Quantity == expected.Quantity && actual.X == expected.X && actual.Y == expected.Y
            && actual.Level == expected.Level && actual.ColourId == expected.ColourId;

        EngineChecks.Require(same, "A value of the item changed.");
    }
}
