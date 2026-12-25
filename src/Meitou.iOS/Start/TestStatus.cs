using Meitou.Ios.Files;

namespace Meitou.Ios.Start;

/// <summary>
/// One line in <c>Logs/test-status.txt</c> that tells the phone test script on the PC how far this launch is, such as "floor: shown".
/// </summary>
internal static class TestStatus
{
    /// <summary>
    /// Nothing is started yet; it replaces what the launch before left.
    /// </summary>
    public const string Waiting = "waiting";

    /// <summary>
    /// The picture asked for is on the screen, or the shader check is over.
    /// </summary>
    public const string Done = "done";

    /// <summary>
    /// The game ended, or failed.
    /// </summary>
    public const string Ended = "ended";

    /// <summary>
    /// Replaces the line by how far <paramref name="step"/> is. The log says so when that fails: the app goes on without.
    /// </summary>
    public static void Write(StartStep? step, string status)
    {
        string folder = new PhoneFolders().Logs;
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "test-status.txt"), (step is { } started ? $"{started}: " : "") + status + "\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"phone     no test status: {e.Message}");
        }
    }
}
