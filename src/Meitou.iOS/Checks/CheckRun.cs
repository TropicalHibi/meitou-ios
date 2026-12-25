using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Meitou.Ios.Files;
using Metal;

namespace Meitou.Ios.Checks;

/// <summary>
/// The checks of a launch: runs them on a thread of their own, with the log in the app's Documents folder, which the Files app shows.
/// </summary>
internal static class CheckRun
{
    /// <summary>
    /// Runs the checks in the background and hands their result to <paramref name="finished"/> on their thread. Call once.
    /// </summary>
    public static void Start(string metal, Action<bool> finished)
    {
        Thread thread = new(() => finished(Run(metal)))
        {
            IsBackground = true,
            Name = "Engine checks",
        };
        thread.Start();
    }

    /// <summary>
    /// Opens the log, describes the phone and the runtime in it and runs the checks; false when one failed or there was no log to write.
    /// </summary>
    private static bool Run(string metal)
    {
        try
        {
            using CheckLog log = new(PhoneFolders.Documents);
            Describe(log, metal);
            ShaderCheck.MetalCompiler = MetalError;

            return EngineChecks.Run(log);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return false;
        }
    }

    /// <summary>
    /// Metal's error for a shader, compiled with the game's options (<c>MetalStage</c>); null when it takes it.
    /// </summary>
    private static string? MetalError(string shader)
    {
        IMTLDevice device = MTLDevice.SystemDefault ?? throw new InvalidOperationException("There is no Metal device.");
        using MTLCompileOptions options = new() { PreserveInvariance = shader.Contains("invariant]]", StringComparison.Ordinal) };
        using IMTLLibrary? library = device.CreateLibrary(shader, options, out NSError? error);
        return library is null ? error?.LocalizedDescription ?? "no reason given" : null;
    }

    /// <summary>
    /// Logs what the checks run on. Information only.
    /// </summary>
    private static void Describe(CheckLog log, string metal)
    {
        log.Write("Meitou " + NSBundle.MainBundle.InfoDictionary?["CFBundleShortVersionString"] + ", " + DateTime.UtcNow.ToString("yyyy-MM-dd") + " UTC");
        log.Write("iOS " + Environment.OSVersion.Version + ", " + RuntimeInformation.FrameworkDescription + ", " + RuntimeInformation.RuntimeIdentifier);
        log.Write("Dynamic code supported " + RuntimeFeature.IsDynamicCodeSupported + ", compiled " + RuntimeFeature.IsDynamicCodeCompiled);
        log.Write(metal);
    }
}
