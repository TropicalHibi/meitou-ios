using System.Reflection;

namespace Meitou.Ios.Start;

/// <summary>
/// The game's own entry point. Calling the game through it follows KenshiDroid by udarmolota (GPL-3.0, https://github.com/udarmolota/KenshiDroid).
/// </summary>
internal static class GameEntry
{
    /// <summary>
    /// The game's assembly.
    /// </summary>
    public const string AssemblyName = "MeitouClient";

    /// <summary>
    /// Runs the game with a command line; its exit code. An error comes as the game threw it.
    /// </summary>
    public static int Run(Assembly game, string[] arguments) =>
        (int)game.EntryPoint!.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [arguments], null)!;
}
