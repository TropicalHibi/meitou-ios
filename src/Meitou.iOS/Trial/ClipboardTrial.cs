using Meitou.Game.Host.Input;
using Meitou.Localisation;

namespace Meitou.Ios.Trial;

/// <summary>
/// Tries the clipboard the way the game uses it: through its input, away from the main thread. The log gets the length of a pasted text, never the text.
/// </summary>
internal sealed class ClipboardTrial(IGameInput input, Action<string> show)
{
    /// <summary>
    /// Puts a sentence on the clipboard, for the player to paste into another app.
    /// </summary>
    public void Copy() => Run(() =>
    {
        input.Clipboard = Loc.Tr("Copied from Meitou.");
        Console.WriteLine("trial     copied a sentence");
        return Loc.Tr("Copied. Paste it into another app.");
    });

    /// <summary>
    /// Shows the text the player copied in another app.
    /// </summary>
    public void Paste() => Run(() =>
    {
        string? text = input.Clipboard;
        Console.WriteLine($"trial     pasted {text?.Length ?? 0} characters");
        return string.IsNullOrEmpty(text) ? Loc.Tr("The clipboard has no text.") : Loc.Tr("Pasted: {1}", text);
    });

    /// <summary>
    /// Runs one try on a thread of its own, since iOS may ask the player first, and shows what came of it.
    /// </summary>
    private void Run(Func<string> attempt)
    {
        Thread thread = new(() =>
        {
            try
            {
                show(attempt());
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"trial     clipboard: {e}");
                show(Loc.Tr("Copy and paste failed: {1}", e.Message));
            }
        })
        {
            IsBackground = true,
            Name = "Clipboard trial",
        };
        thread.Start();
    }
}
