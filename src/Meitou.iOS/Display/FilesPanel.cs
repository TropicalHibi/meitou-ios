using Meitou.Ios.Checks;
using Meitou.Ios.Files;
using Meitou.Ios.Input;
using Meitou.Ios.Start;
using Meitou.Ios.Trial;
using Meitou.Localisation;

namespace Meitou.Ios.Display;

/// <summary>
/// The panel over the test screen: how the app's checks ended, a warning when there is too little memory, what the app found of the player's Kenshi
/// files, a button to check again, a try of copy and paste, and the buttons that start the game.
/// </summary>
internal sealed class FilesPanel : Panel
{
    /// <summary>
    /// The space round the text in the red bar, in points.
    /// </summary>
    private const float BarSpace = 8;

    /// <summary>
    /// The red of a failed check.
    /// </summary>
    private static readonly UIColor Red = UIColor.FromRGB(163, 42, 32);

    /// <summary>
    /// How the app's checks ended.
    /// </summary>
    private readonly UILabel _checks = NewLabel();

    /// <summary>
    /// The bar round it, which is red after a failure.
    /// </summary>
    private readonly UIStackView _checksBar;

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
        _checks.Text = Loc.Tr("Checking the app...");
        _checks.TextColor = UIColor.LightGray;
        _checks.Font = UIFont.PreferredFootnote!;
        _checksBar = Stack(UILayoutConstraintAxis.Vertical, _checks);

        string? warning = MemoryWarning.For(MemoryUse.Limit());
        UIButton phones = Button(Loc.Tr("Which iPhones work"), () => WebPage.Open(MemoryWarning.PhonesPage));
        phones.Hidden = warning is null;
        Wide = warning is not null;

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
        Fill(Stack(UILayoutConstraintAxis.Vertical, _checksBar, WarningLabel(warning), _files, buttons, Stack(UILayoutConstraintAxis.Horizontal, play),
            Stack(UILayoutConstraintAxis.Horizontal, tests), _note));
        _checksBar.WidthAnchor.ConstraintEqualTo(WidthAnchor, 1, -2 * Space).Active = true;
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
    /// Shows how the app's checks ended: a quiet line when all passed, a red bar when one failed. Beside the memory warning the quiet
    /// line makes room for the text about the Kenshi files. Main thread.
    /// </summary>
    public void ShowChecks(bool passed)
    {
        if (passed)
        {
            _checks.Text = "\u2713 " + Loc.Tr("All checks passed");
            _checksBar.Hidden = Wide;
            return;
        }

        _checks.Text = Loc.Tr("A check of the app failed. The details are in meitou-ios.log.");
        _checks.TextColor = UIColor.White;
        _checksBar.BackgroundColor = Red;
        _checksBar.Layer.CornerRadius = BarSpace;
        _checksBar.LayoutMarginsRelativeArrangement = true;
        _checksBar.LayoutMargins = new UIEdgeInsets(BarSpace, BarSpace, BarSpace, BarSpace);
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
