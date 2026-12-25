using System.Diagnostics;

namespace Meitou.Ios.Checks;

/// <summary>
/// Takes every whole shader of the game to Metal's compiler, so that one launch shows all that it refuses. Shaders the game puts together while it runs are
/// not among them.
/// </summary>
internal static class AllShaders
{
    /// <summary>
    /// Compiles them one after the other and logs each that is refused. <paramref name="progress"/> gets the number done so far. Returns how many passed
    /// and how many did not.
    /// </summary>
    public static (int Passed, int Refused) Run(CheckLog log, Action<int> progress)
    {
        int passed = 0, refused = 0, templates = 0;
        long start = Stopwatch.GetTimestamp();

        foreach ((string name, string glsl) in GameShaders.All(unread => log.Write("not read: " + unread)))
        {
            progress(passed + refused);
            if (Translate(name, glsl, log) is not { } msl)
            {
                templates++;
                continue;
            }

            string? error = null;
            string time = Timing.Once(() => error = ShaderCheck.MetalCompiler?.Invoke(msl));
            log.Write((error is null ? "PASS " : "FAIL ") + name + ", Metal " + time + (error is null ? "" : "\n" + error));
            if (error is null) passed++;
            else refused++;
        }

        log.Write($"RESULT {passed} passed, {refused} refused by Metal, {templates} not whole shaders, {Timing.Since(start)}");
        return (passed, refused);
    }

    /// <summary>
    /// The shader in Metal's language; null when it does not compile as it stands, such as a template, with the first line of the reason in the log.
    /// </summary>
    private static string? Translate(string name, string glsl, CheckLog log)
    {
        try
        {
            return GameShaders.Translate(glsl).Msl;
        }
        catch (Exception e) when (GameShaders.IsRefusal(e))
        {
            log.Write("not whole: " + name + ", " + e.Message.Split('\n')[0]);
            return null;
        }
    }
}
