using System.Reflection;
using System.Runtime.InteropServices;
using ZstdNet;

namespace Meitou.Ios;

/// <summary>
/// The app's own Zstandard (tools/scripts/build-zstd-ios.sh). The ZstdNet package has no library for iOS, so its calls are pointed at this one.
/// </summary>
internal static unsafe class ZstdLibrary
{
    /// <summary>
    /// The name ZstdNet imports.
    /// </summary>
    private const string ImportName = "libzstd";

    /// <summary>
    /// The loaded library, once it was first needed.
    /// </summary>
    private static readonly Lazy<nint> Handle = new(Load);

    /// <summary>
    /// Points ZstdNet at the app's library. Once, before the first use of ZstdNet; nothing is loaded yet.
    /// </summary>
    public static void Use() => NativeLibrary.SetDllImportResolver(typeof(Compressor).Assembly, Resolve);

    /// <summary>
    /// The version the loaded library reports.
    /// </summary>
    public static string? Version()
    {
        delegate* unmanaged<nint> version = (delegate* unmanaged<nint>)NativeLibrary.GetExport(Handle.Value, "ZSTD_versionString");
        return Marshal.PtrToStringUTF8(version());
    }

    /// <summary>
    /// The library for an import of ZstdNet's; 0 leaves another name to the runtime.
    /// </summary>
    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath) => name == ImportName ? Handle.Value : 0;

    /// <summary>
    /// Loads the framework in the app bundle; throws when it is missing or iOS refuses it, as when it is not signed.
    /// </summary>
    private static nint Load() =>
        NativeLibrary.Load(Path.Combine(NSBundle.MainBundle.PrivateFrameworksPath!, "libzstd.framework", "libzstd"));
}
