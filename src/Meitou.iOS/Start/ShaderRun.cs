using Meitou.Ios.Checks;
using Meitou.Ios.Files;
using Meitou.Localisation;

namespace Meitou.Ios.Start;

/// <summary>
/// Runs <see cref="AllShaders"/> on a thread of its own, with the log <c>shaders.log</c> beside the app's.
/// </summary>
internal static class ShaderRun
{
    /// <summary>
    /// Starts it. <paramref name="show"/> gets the texts for the player and <paramref name="finished"/> is called at the end, both on its thread.
    /// </summary>
    public static void Start(Action<string> show, Action finished)
    {
        Thread thread = new(() => Run(show, finished)) { IsBackground = true, Name = "Shader check" };
        thread.Start();
    }

    /// <summary>
    /// The thread.
    /// </summary>
    private static void Run(Action<string> show, Action finished)
    {
        try
        {
            using CheckLog log = new(PhoneFolders.Documents, "shaders");
            (int passed, int refused) = AllShaders.Run(log, done => show(Loc.Tr("Checking the shaders: {1}...", done)));
            show(refused == 0
                ? Loc.Tr("All {1} shaders passed.", passed)
                : Loc.Tr("{1} shaders passed, {2} did not. The details are in shaders.log.", passed, refused));
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"phone     shader check: {e}");
            show(Loc.Tr("The shader check failed: {1}", e.Message));
        }

        finished();
    }
}
