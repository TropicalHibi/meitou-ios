using System.Globalization;
using System.Text.RegularExpressions;

namespace Meitou.Ios.Start;

/// <summary>
/// What was asked of this launch: a step to start by itself (<c>--start picture</c> among the app's own arguments, which the phone test script gives), and
/// the options and variables for the game from <see cref="FileName"/>.
/// </summary>
internal sealed partial class LaunchOptions
{
    /// <summary>
    /// The file in the app's Documents folder: the game's options as on a command line, over any number of lines. A word <c>MEITOU_...=value</c> is an
    /// environment variable, quotes hold a value with spaces, single ones also a value with double quotes, and a line that starts with # is left out.
    /// </summary>
    public const string FileName = "launch-options.txt";

    /// <summary>
    /// The argument that names a <see cref="StartStep"/>.
    /// </summary>
    private const string StartArgument = "--start";

    /// <summary>
    /// The option in the file for the app itself: the most frames a second. The game's own limit does nothing where the screen sets the pace.
    /// </summary>
    private const string FramesOption = "--phone-fps";

    /// <summary>
    /// The step to start as soon as the app is ready; null: the player chooses.
    /// </summary>
    public StartStep? Start { get; private init; }

    /// <summary>
    /// Options for the game, added after the app's own, so that they win.
    /// </summary>
    public IReadOnlyList<string> Game { get; private init; } = [];

    /// <summary>
    /// The most frames a second; null: as many as the screen shows.
    /// </summary>
    public int? FramesPerSecond { get; private init; }

    /// <summary>
    /// Environment variables for the game.
    /// </summary>
    public IReadOnlyList<(string Name, string Value)> Variables { get; private init; } = [];

    /// <summary>
    /// Reads the app's <paramref name="arguments"/> and the file in <paramref name="documents"/>, if it is there.
    /// </summary>
    public static LaunchOptions Read(IReadOnlyList<string> arguments, string documents)
    {
        string file = Path.Combine(documents, FileName);
        string[] words = File.Exists(file) ? [.. File.ReadLines(file).Where(line => !line.StartsWith('#')).SelectMany(Words)] : [];
        List<string> game = [.. words.Where(word => !IsVariable(word))];
        int? frames = TakeFrames(game);

        return new LaunchOptions
        {
            Start = StartOf(arguments),
            Game = game,
            FramesPerSecond = frames,
            Variables = [.. words.Where(IsVariable).Select(word => (word[..word.IndexOf('=')], word[(word.IndexOf('=') + 1)..]))],
        };
    }

    /// <summary>
    /// The step after <see cref="StartArgument"/>; null without one, or for a name that is none.
    /// </summary>
    private static StartStep? StartOf(IReadOnlyList<string> arguments)
    {
        for (int i = 0; i + 1 < arguments.Count; i++)
        {
            if (arguments[i] == StartArgument && Enum.TryParse(arguments[i + 1], ignoreCase: true, out StartStep step)) return step;
        }

        return null;
    }

    /// <summary>
    /// Takes <see cref="FramesOption"/> and its number out of <paramref name="words"/>; null without one. One without a usable number stays, and the game
    /// refuses it as an unknown option.
    /// </summary>
    private static int? TakeFrames(List<string> words)
    {
        int at = words.IndexOf(FramesOption);
        if (at < 0 || at + 1 >= words.Count) return null;
        if (!int.TryParse(words[at + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int frames) || frames == 0) return null;

        words.RemoveRange(at, 2);
        return frames;
    }

    /// <summary>
    /// The words of a line, without the quotes round them. Single quotes keep double ones inside them.
    /// </summary>
    private static IEnumerable<string> Words(string line) => Word().Matches(line).Select(word => Quoted().Replace(word.Value, "$1$2"));

    /// <summary>
    /// Whether a word sets one of the game's environment variables.
    /// </summary>
    private static bool IsVariable(string word) => word.StartsWith("MEITOU_", StringComparison.Ordinal) && word.Contains('=');

    /// <summary>
    /// A run of characters that are no spaces, or that stand in quotes.
    /// </summary>
    [GeneratedRegex("""(?:"[^"]*"|'[^']*'|[^\s"])+""")]
    private static partial Regex Word();

    /// <summary>
    /// A text in quotes, without them.
    /// </summary>
    [GeneratedRegex(""""(?:"([^"]*)"|'([^']*)')"""")]
    private static partial Regex Quoted();
}
