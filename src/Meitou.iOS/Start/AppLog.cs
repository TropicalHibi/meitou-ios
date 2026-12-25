using Meitou.Game.Host;

namespace Meitou.Ios.Start;

/// <summary>
/// The game's log file while the test screen runs, and its handover to the game, which opens the same file anew. Unix lets one app open it twice: two
/// writers would write over each other. <see cref="GameConsole.CloseLog"/> is no way out, since it reads the console again, which iOS does not have.
/// </summary>
internal static class AppLog
{
    /// <summary>
    /// The console's writers without the log.
    /// </summary>
    private static (TextWriter Output, TextWriter Error)? s_console;

    /// <summary>
    /// Opens the log: from now on the console's output goes to it as well.
    /// </summary>
    public static void Open()
    {
        s_console = (Console.Out, Console.Error);
        GameConsole.StartLog();
    }

    /// <summary>
    /// Takes the log off the console, right before the game opens it: nothing writes to the first one any more.
    /// </summary>
    public static void HandOver()
    {
        if (s_console is not { } console) return;

        Console.SetOut(console.Output);
        Console.SetError(console.Error);
    }
}
