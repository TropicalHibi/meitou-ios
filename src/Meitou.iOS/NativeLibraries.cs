using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using FreeTypeSharp;
using Silk.NET.Core.Loader;
using Silk.NET.Shaderc;
using ZstdNet;

namespace Meitou.Ios;

/// <summary>
/// The app's own native libraries, each a framework in the app bundle (tools/scripts/build-*-ios.sh). The packages that call them have none for iOS, so
/// their calls are pointed at these. Why each package needs its own way: docs/ios-port.md "Native libraries".
/// </summary>
internal static class NativeLibraries
{
    /// <summary>
    /// The frameworks, by the name the package's calls import or look for.
    /// </summary>
    private const string Zstandard = "libzstd", FreeType = "freetype", Shaderc = "shaderc_shared", SpirvCross = "libspirv-cross";

    /// <summary>
    /// Points the packages at the app's libraries. Once, before the first use of any of them; nothing is loaded yet.
    /// </summary>
    public static void Use()
    {
        NativeLibrary.SetDllImportResolver(typeof(Compressor).Assembly, (name, _, _) => name == Zstandard ? Load(Zstandard) : 0);
        NativeLibrary.SetDllImportResolver(typeof(FT).Assembly, (name, _, _) => name == FreeType ? Load(FreeType) : 0);
        AssemblyLoadContext.Default.ResolvingUnmanagedDll += ResolveShaderc;
        UseSpirvCross();
    }

    /// <summary>
    /// The version the loaded Zstandard reports.
    /// </summary>
    public static unsafe string? ZstandardVersion()
    {
        delegate* unmanaged<nint> version = (delegate* unmanaged<nint>)NativeLibrary.GetExport(Load(Zstandard), "ZSTD_versionString");
        return Marshal.PtrToStringUTF8(version());
    }

    /// <summary>
    /// The library for the game's lookup of shaderc, which .NET passes on when it finds none itself; 0 leaves another name to the runtime.
    /// </summary>
    private static nint ResolveShaderc(Assembly assembly, string name) =>
        name == Shaderc && assembly == typeof(Shaderc).Assembly ? Load(Shaderc) : 0;

    /// <summary>
    /// Has Silk.NET look for SPIRV-Cross in the framework. For iOS it would look among the functions linked into the app, and its loader throws
    /// on that; so it is told to use the Mac's file names, and where that file is.
    /// </summary>
    private static void UseSpirvCross()
    {
        SearchPathContainer.Platform = UnderlyingPlatform.MacOS;
        var resolvers = ((DefaultPathResolver)PathResolver.Default).Resolvers;
        resolvers.Insert(0, name => Path.GetFileNameWithoutExtension(name) == SpirvCross ? [PathOf(SpirvCross)] : []);
    }

    /// <summary>
    /// Loads a framework of the app bundle, once however often it is asked for; throws when it is missing or iOS refuses it, as when it is not signed.
    /// </summary>
    private static nint Load(string library) => NativeLibrary.Load(PathOf(library));

    /// <summary>
    /// The path of a framework's library.
    /// </summary>
    private static string PathOf(string library) => Path.Combine(NSBundle.MainBundle.PrivateFrameworksPath!, library + ".framework", library);
}
