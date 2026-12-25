using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Metal;

namespace Meitou.Ios.Checks;

/// <summary>
/// The checks of a launch: runs them on a thread of their own, with the log in the app's Documents folder, which the Files app shows.
/// </summary>
internal static class CheckRun
{
    /// <summary>
    /// Runs the checks in the background and gives the view the result on the main thread. Call once, on the main thread.
    /// </summary>
    public static void Start(MetalView view)
    {
        string metal = view.MetalDescription;
        Thread thread = new(() =>
        {
            bool passed = Run(metal);
            view.InvokeOnMainThread(() => view.ShowResult(passed));
        })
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
            using CheckLog log = new(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            Describe(log, metal);
            NativeLibraries.Use();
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
    /// Metal's error for a shader, compiled with the game's options (none); null when it takes it.
    /// </summary>
    private static string? MetalError(string shader)
    {
        IMTLDevice device = MTLDevice.SystemDefault ?? throw new InvalidOperationException("There is no Metal device.");
        using MTLCompileOptions options = new();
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
