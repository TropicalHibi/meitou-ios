namespace Meitou.Ios.Start;

/// <summary>
/// .NET's memory settings as the runtime took them (RuntimeMemory.props), since a setting that does not arrive in the app is not reported.
/// </summary>
internal static class RuntimeMemory
{
    /// <summary>
    /// How hard the garbage collector works against holes in the heap, 0 to 9; null when the runtime does not say.
    /// </summary>
    public static long? ConserveMemory => Value("GCConserveMem");

    /// <summary>
    /// The most bytes of new objects between two collections; null when the runtime does not say.
    /// </summary>
    public static long? NewObjects => Value("GCGen0MaxBudget");

    /// <summary>
    /// The settings for the log.
    /// </summary>
    public static string Describe() => $"conserve memory {ConserveMemory?.ToString() ?? "unknown"}, new objects {NewObjects?.ToString() ?? "unknown"} bytes";

    /// <summary>
    /// A setting of the garbage collector.
    /// </summary>
    private static long? Value(string name) => GC.GetConfigurationVariables().TryGetValue(name, out object? value) ? Convert.ToInt64(value) : null;
}
