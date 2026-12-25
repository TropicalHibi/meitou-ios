using System.Reflection;
using Meitou.Game.Rendering.Foliage;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Rendering.Gi;
using Meitou.Game.Rendering.Impostors;
using Meitou.Game.Rendering.Objects;
using Meitou.Game.Rendering.Terrain;
using Meitou.Game.Rendering.Water;

namespace Meitou.Ios.Checks;

/// <summary>
/// The shaders whose static string is only the source of what the game compiles: the renderers port them to read their textures through the texture table.
/// As they stand they have more samplers than the 16 that Metal allows.
/// </summary>
internal static class PortedShaders
{
    /// <summary>
    /// The text the game compiles, by the "Type.Field" of its source.
    /// </summary>
    private static readonly Dictionary<string, Func<string>> Ports = new()
    {
        [Name(typeof(WaterRenderer), "MeitouFragment")] = Water,
        [Name(typeof(WaterRenderer), "UnderwaterFragment")] = Underwater,
        [Name(typeof(TerrainShaders), "Fragment")] = () => TerrainShaders.FragmentNative(),
        [Name(typeof(TerrainShaders), "MeshFragment")] = () => TerrainShaders.MeshFragmentNative(),
        [Name(typeof(TerrainShaders), "MeshFragmentSolid")] = () => TerrainShaders.MeshFragmentSolidNative(),
        [Name(typeof(DebrisRenderer), "Fragment")] = Debris,
        [Name(typeof(ImpostorShaders), "Fragment")] = ImpostorShaders.FragmentNative,
        [Name(typeof(ImpostorShaders), "FragmentAfterPrepass")] = ImpostorShaders.FragmentAfterPrepassNative,
        [Name(typeof(Shaders), "MeshFragment")] = () => BuildingLodShaders.FragmentNative(),
        [Name(typeof(FoliageShaders), "GrassFragment")] = FoliageGrassShaders.GrassFragmentGpu,
    };

    /// <summary>
    /// The text the game compiles for a static string: its port, or the string itself.
    /// </summary>
    public static string Compiled(string name, string glsl) => Ports.TryGetValue(name, out Func<string>? port) ? port() : glsl;

    /// <summary>
    /// The water with every feature on.
    /// </summary>
    private static string Water() =>
        WaterRenderer.MeitouSources(contact: true, shadows: true, pbr: true, clouds: true, optCaustics: true, scum: true, refract: true, lean: false).Fragment;

    /// <summary>
    /// The view under water, through the renderer's own port.
    /// </summary>
    private static string Underwater()
    {
        MethodInfo port = typeof(WaterRenderer).GetMethod("NativeFragment", BindingFlags.NonPublic | BindingFlags.Static)!;
        FieldInfo source = typeof(WaterRenderer).GetField("UnderwaterFragment", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (string)port.Invoke(null, [source.GetValue(null)])!;
    }

    /// <summary>
    /// The debris, ported as <see cref="DebrisRenderer"/>'s constructor does: it has no method for it.
    /// </summary>
    private static string Debris()
    {
        FieldInfo source = typeof(DebrisRenderer).GetField("Fragment", BindingFlags.NonPublic | BindingFlags.Static)!;
        FieldInfo own = typeof(DebrisRenderer).GetField("NativeOwn", BindingFlags.NonPublic | BindingFlags.Static)!;
        FieldInfo push = typeof(DebrisRenderer).GetField("PushMembers", BindingFlags.NonPublic | BindingFlags.Static)!;

        var map = NativeShaders.Map((Dictionary<string, string>)own.GetValue(null)!);
        return GiResolveShaders.WithAlbedo(NativeShaders.Port((string)source.GetValue(null)!, map, (string)push.GetValue(null)!));
    }

    /// <summary>
    /// A field's name as <see cref="GameShaders.All"/> gives it.
    /// </summary>
    private static string Name(Type type, string field) => type.FullName + "." + field;
}
