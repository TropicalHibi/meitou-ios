using Meitou.Ios.Trial;

namespace Meitou.Ios.Start;

/// <summary>
/// The thread the game's work runs on, as iOS needs the main one: the test screen first, then what the player starts.
/// </summary>
internal sealed class GameThread(TestScreen screen)
{
    /// <summary>
    /// The thread's stack in bytes: iOS gives a new thread 512 KB, a desktop's main thread has 8 MB.
    /// </summary>
    private const int StackBytes = 8 << 20;

    /// <summary>
    /// What follows the test screen; set before it is stopped.
    /// </summary>
    private volatile Func<int>? _next;

    /// <summary>
    /// Starts with the test screen. On the thread, <paramref name="failed"/> gets the error that ended the test screen, and <paramref name="ended"/> how
    /// what came after it ended: the exit code or the error.
    /// </summary>
    public void Start(Action<Exception> failed, Action<int, Exception?> ended)
    {
        Thread thread = new(() => Run(failed, ended), StackBytes) { IsBackground = true, Name = "Game" };
        thread.Start();
    }

    /// <summary>
    /// Ends the test screen and runs <paramref name="next"/> in its place. Once.
    /// </summary>
    public void Follow(Func<int> next)
    {
        _next = next;
        screen.Stop();
    }

    /// <summary>
    /// The thread's work.
    /// </summary>
    private void Run(Action<Exception> failed, Action<int, Exception?> ended)
    {
        try
        {
            AppLog.Open();
            screen.Run();
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"trial     ended: {e}");
            failed(e);
            return;
        }

        RunNext(ended);
    }

    /// <summary>
    /// What the player started.
    /// </summary>
    private void RunNext(Action<int, Exception?> ended)
    {
        try
        {
            // Opening Metal leaves objects to a pool; each frame brings its own.
            using NSAutoreleasePool pool = new();
            int code = _next!();
            Console.WriteLine($"phone     the game ended with code {code}");
            ended(code, null);
        }
        catch (Exception e) when (Log(e))
        {
            // The filter logs before anything is released: an error in the middle of a frame leaves a Metal encoder open, and Metal closes the app when
            // MetalContext releases the frame's autorelease pool on the way out.
            ended(1, e);
        }
    }

    /// <summary>
    /// Logs the error that ends the game. Always true: it is called from a catch's filter, which runs before the error releases what it passes.
    /// </summary>
    private static bool Log(Exception error)
    {
        Console.Error.WriteLine($"phone     the game failed: {error}");
        return true;
    }
}
