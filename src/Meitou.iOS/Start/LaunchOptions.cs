using System.Text.RegularExpressions;
using Meitou.Ios.Bench;

namespace Meitou.Ios.Start;

/// <summary>
/// What was asked of this launch: a step to start by itself (<c>--start picture</c> among the app's own arguments, which the phone test script gives, with
/// <c>--preset low</c> for a benchmark), and the options and variables for the game from <see cref="FileName"/>.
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
    /// The argument that names the <see cref="BenchmarkPreset"/> of a benchmark that starts by itself.
    /// </summary>
    private const string PresetArgument = "--preset";

    /// <summary>
    /// The step to start as soon as the app is ready; null: the player chooses.
    /// </summary>
    public StartStep? Start { get; private init; }

    /// <summary>
    /// The preset of a benchmark that starts by itself: Potato unless another is asked for.
    /// </summary>
    public BenchmarkPreset Preset { get; private init; }

    /// <summary>
    /// Options for the game, added after the app's own, so that they win.
    /// </summary>
    public IReadOnlyList<string> Game { get; private init; } = [];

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

        return new LaunchOptions
        {
            Start = Named<StartStep>(arguments, StartArgument),
            Preset = Named<BenchmarkPreset>(arguments, PresetArgument) ?? BenchmarkPreset.Potato,
            Game = [.. words.Where(word => !IsVariable(word))],
            Variables = [.. words.Where(IsVariable).Select(word => (word[..word.IndexOf('=')], word[(word.IndexOf('=') + 1)..]))],
        };
    }

    /// <summary>
    /// The value named after <paramref name="argument"/>; null without one, or for a name that is none.
    /// </summary>
    private static T? Named<T>(IReadOnlyList<string> arguments, string argument) where T : struct, Enum
    {
        for (int i = 0; i + 1 < arguments.Count; i++)
        {
            if (arguments[i] == argument && Enum.TryParse(arguments[i + 1], ignoreCase: true, out T value)) return value;
        }

        return null;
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
