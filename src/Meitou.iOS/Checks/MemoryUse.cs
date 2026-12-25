using System.Globalization;
using System.Runtime.InteropServices;

namespace Meitou.Ios.Checks;

/// <summary>
/// The app's memory use for the log.
/// </summary>
internal static unsafe partial class MemoryUse
{
    /// <summary>
    /// iOS's system library.
    /// </summary>
    private const string SystemLibrary = "/usr/lib/libSystem.dylib";

    /// <summary>
    /// TASK_VM_INFO of mach/task_info.h.
    /// </summary>
    private const int VirtualMemoryInfo = 22;

    /// <summary>
    /// The place of phys_footprint in task_vm_info, in 64-bit words.
    /// </summary>
    private const int FootprintWord = 18;

    /// <summary>
    /// The memory iOS counts against the app's limit (elsewhere, as in the Linux harness, the working set) and the managed heap's part of it.
    /// </summary>
    public static string Describe()
    {
        string used = Used() is { } bytes ? Megabytes(bytes) : "unknown";
        string left = Available() is { } free ? ", " + Megabytes(free) + " left" : "";

        return used + left + ", managed heap " + Megabytes(GC.GetTotalMemory(forceFullCollection: false));
    }

    /// <summary>
    /// The memory in use, in bytes; null when unknown.
    /// </summary>
    public static long? Used() => OperatingSystem.IsIOS() ? Footprint() : Environment.WorkingSet;

    /// <summary>
    /// The memory in bytes at which iOS ends the app; null when unknown.
    /// </summary>
    public static long? Limit() => Used() is { } used && Available() is { } free ? used + free : null;

    /// <summary>
    /// What iOS lets the app still take, in bytes; null when unknown.
    /// </summary>
    private static long? Available()
    {
        if (!OperatingSystem.IsIOS()) return null;

        try
        {
            return (long)AvailableMemory() is > 0 and var free ? free : null;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// The app's physical footprint in bytes; null when iOS does not give it.
    /// </summary>
    private static long? Footprint()
    {
        const int words = FootprintWord + 1;
        long* info = stackalloc long[words];
        uint count = words * sizeof(long) / sizeof(int);

        try
        {
            return TaskInfo(CurrentTask(), VirtualMemoryInfo, info, &count) == 0 ? info[FootprintWord] : null;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// A byte count in MB.
    /// </summary>
    private static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";

    /// <summary>
    /// This process's task port.
    /// </summary>
    [LibraryImport(SystemLibrary, EntryPoint = "mach_task_self")]
    private static partial uint CurrentTask();

    /// <summary>
    /// The bytes the app can take before it reaches its limit; 0 when there is none (os/proc.h).
    /// </summary>
    [LibraryImport(SystemLibrary, EntryPoint = "os_proc_available_memory")]
    private static partial nuint AvailableMemory();

    /// <summary>
    /// Fills <paramref name="info"/> with facts of a task, <paramref name="count"/> 32-bit words long; 0 on success.
    /// </summary>
    [LibraryImport(SystemLibrary, EntryPoint = "task_info")]
    private static partial int TaskInfo(uint task, int flavor, long* info, uint* count);
}
