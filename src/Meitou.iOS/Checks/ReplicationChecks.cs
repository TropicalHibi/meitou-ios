using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Replication;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks of Simulation's replication: its compiled codecs, its commands and its native compression.
/// </summary>
internal static class ReplicationChecks
{
    /// <summary>
    /// Writes and reads averaged for a time per call.
    /// </summary>
    private const int Calls = 10_000;

    /// <summary>
    /// Bytes in the segment that is packed.
    /// </summary>
    private const int SegmentLength = 256 * 1024;

    /// <summary>
    /// Builds the codec of a combat hit, then writes and reads one.
    /// </summary>
    public static void Codec(CheckLog log)
    {
        CombatHit hit = new(
            12, CombatHitSource.Projectile, new CharacterId(3, 1), new CharacterId(4, 2), 5, -1, 6, new HitDamage(7, 8, 9), new ArmourAbsorbed(1, 2, 3),
            new Vector3(10, 11, 12), Vector3.UnitX, 0.5f, -1, LowStrike: false, Intended: true, VictimWasAlive: true, VictimWasIncapacitated: false);
        WireCodec<CombatHit>? codec = null;
        using WireWriter writer = new();
        WireReader reader = new();

        log.Write("  build " + Timing.Once(() => codec = WireCodecs.For<CombatHit>()));
        log.Write("  first write " + Timing.Once(() => codec!.Write(writer, hit)));
        byte[] bytes = writer.ToArray();
        CombatHit read = default;
        reader.Reset(bytes);
        log.Write("  first read " + Timing.Once(() => read = codec!.Read(reader)));
        EngineChecks.Require(read == hit, "The hit read back is " + read + ".");

        log.Write("  per write " + Timing.Average(Calls, () => { writer.Reset(); codec!.Write(writer, hit); }));
        log.Write("  per read " + Timing.Average(Calls, () => { reader.Reset(bytes); codec!.Read(reader); }));
    }

    /// <summary>
    /// Builds the codecs of all built-in commands, then writes and reads one command.
    /// </summary>
    public static void Commands(CheckLog log)
    {
        FocusCommand command = new(new Vector3(1, 2, 3)) { Tick = 7 };
        CommandWire wire = new();
        using WireWriter writer = new();

        log.Write("  build of " + CommandTable.Entries.Count + " commands and first write " + Timing.Once(() => wire.Encode(writer, command)));

        WireReader reader = new();
        reader.Reset(writer.ToArray());
        bool decoded = wire.TryDecode(reader, seat: 0, out SimCommand? read, out string? error);
        EngineChecks.Require(decoded, "The command was refused: " + error);
        EngineChecks.Require(command.Equals(read), "The command read back is " + read + ".");
    }

    /// <summary>
    /// Packs a segment with the native Zstandard library, unpacks it and compares every byte.
    /// </summary>
    public static void Zstd(CheckLog log)
    {
        log.Write("  native library " + NativeLibraries.ZstandardVersion());

        byte[] segment = SampleSegment();
        PackedSegment? packed = null;
        byte[] unpacked = [];

        log.Write("  pack " + Timing.Once(() => packed = SegmentPacking.Pack(segment)));
        EngineChecks.Require(packed!.IsPacked, "The segment was left unpacked.");
        log.Write("  unpack " + Timing.Once(() => unpacked = SegmentPacking.Unpack(packed.Bytes.Span)));

        log.Write("  " + segment.Length + " bytes packed to " + packed.Bytes.Length);
        EngineChecks.Require(segment.AsSpan().SequenceEqual(unpacked), "The unpacked segment differs.");
    }

    /// <summary>
    /// A segment that packs well without being uniform: a counter's bits among repeated values.
    /// </summary>
    private static byte[] SampleSegment()
    {
        byte[] bytes = new byte[SegmentLength];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(i % 4 == 0 ? (i * 31) >> 7 : i % 16);

        return bytes;
    }
}
