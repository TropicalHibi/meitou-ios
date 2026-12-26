using Meitou.Ios.Checks;
using Meitou.Ios.Files;
using Meitou.Ios.Input;
using Meitou.Ios.Start;
using Meitou.Ios.Trial;
using Meitou.Localisation;

namespace Meitou.Ios.Display;

/// <summary>
/// The panel over the test screen: a warning when there is too little memory, what the app found of the player's Kenshi files, a button to check
/// again, a try of copy and paste, and the buttons that start the game.
/// </summary>
internal sealed class FilesPanel : Panel
{
    /// <summary>
    /// The text about the Kenshi files.
    /// </summary>
    private readonly UILabel _files = NewLabel();

    /// <summary>
    /// What came of the last button.
    /// </summary>
    private readonly UILabel _note = NewLabel();

    /// <summary>
    /// The buttons that start something.
    /// </summary>
    private readonly UIButton[] _starts;

    /// <summary>
    /// The one of them that needs a save.
    /// </summary>
    private readonly UIButton _continue;

    /// <summary>
    /// The check behind the text and the button.
    /// </summary>
    private readonly KenshiCheck _check;

    /// <summary>
    /// Builds the panel.
    /// </summary>
    public FilesPanel(PhoneInput input)
    {
        _check = new KenshiCheck(text => Show(_files, text), folder => BeginInvokeOnMainThread(() => KenshiReady?.Invoke(folder)));
        ClipboardTrial clipboard = new(input, ShowNote);

        string? warning = MemoryWarning.For(MemoryUse.Limit());
        UIButton phones = Button(Loc.Tr("Which iPhones work"), () => WebPage.Open(MemoryWarning.PhonesPage));
        phones.Hidden = warning is null;

        UIStackView buttons = Stack(UILayoutConstraintAxis.Horizontal,
            Button(Loc.Tr("Check again"), _check.Start), Button(Loc.Tr("Copy"), clipboard.Copy), Button(Loc.Tr("Paste"), clipboard.Paste), phones);
        _continue = StartButton(Loc.Tr("Continue"), StartStep.Continue);
        UIButton[] play =
        [
            _continue,
            StartButton(Loc.Tr("New game"), StartStep.NewGame),
            StartButton(Loc.Tr("Main menu"), StartStep.Menu),
        ];
        UIButton[] tests =
        [
            StartButton(Loc.Tr("Check all shaders"), StartStep.Shaders),
            StartButton(Loc.Tr("First picture"), StartStep.Picture),
            StartButton(Loc.Tr("Test floor"), StartStep.Floor),
            StartButton(Loc.Tr("Benchmark"), StartStep.Benchmark),
        ];
        _starts = [.. play, .. tests];
        AllowStart(false, hasSave: false);
        CutFirst(_files);
        Fill(Stack(UILayoutConstraintAxis.Vertical, WarningLabel(warning), _files, buttons, Stack(UILayoutConstraintAxis.Horizontal, play),
            Stack(UILayoutConstraintAxis.Horizontal, tests), _note));
    }

    /// <summary>
    /// Called with the step whose button was pressed.
    /// </summary>
    public Action<StartStep>? StartChosen { get; set; }

    /// <summary>
    /// Called with the player's Kenshi folder each time a check found it whole.
    /// </summary>
    public Action<string>? KenshiReady { get; set; }

    /// <summary>
    /// Turns the buttons that start something on or off; Continue is only on when there is a save.
    /// </summary>
    public void AllowStart(bool allowed, bool hasSave)
    {
        foreach (UIButton start in _starts) start.Enabled = allowed && (start != _continue || hasSave);
    }

    /// <summary>
    /// Shows a text under the buttons, from any thread.
    /// </summary>
    public void ShowNote(string text) => Show(_note, text);

    /// <summary>
    /// Checks the files when the app comes to the front, unless they were all found before.
    /// </summary>
    public void AppInFront() => _check.StartUnlessReady();

    /// <summary>
    /// Shows a text, from any thread.
    /// </summary>
    private void Show(UILabel label, string text) => BeginInvokeOnMainThread(() => label.Text = text);

    /// <summary>
    /// The warning in small yellow text, so that the rest still fits below it; without one it takes no room.
    /// </summary>
    private static UILabel WarningLabel(string? warning)
    {
        UILabel label = NewLabel();
        label.Text = warning;
        label.TextColor = UIColor.SystemYellow;
        label.Font = UIFont.PreferredFootnote!;
        label.Hidden = warning is null;

        return label;
    }

    /// <summary>
    /// A button that starts <paramref name="step"/>.
    /// </summary>
    private UIButton StartButton(string title, StartStep step) => Button(title, () => StartChosen?.Invoke(step));
}
