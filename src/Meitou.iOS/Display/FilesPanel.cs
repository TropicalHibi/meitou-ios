using Meitou.Ios.Files;
using Meitou.Ios.Input;
using Meitou.Ios.Start;
using Meitou.Ios.Trial;
using Meitou.Localisation;

namespace Meitou.Ios.Display;

/// <summary>
/// The panel over the test screen: what the app found of the player's Kenshi files, a button to check again, a try of copy and paste,
/// and the buttons that start the game. In iOS's own text, so it needs none of the game's fonts.
/// </summary>
internal sealed class FilesPanel : UIView
{
    /// <summary>
    /// The space round the panel's contents and between them, in points.
    /// </summary>
    private const float Space = 12;

    /// <summary>
    /// The panel's largest width, in points, so that lines stay short enough to read.
    /// </summary>
    private const float LargestWidth = 560;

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

        BackgroundColor = UIColor.Black.ColorWithAlpha(0.65f);
        Layer.CornerRadius = Space;

        UIStackView buttons = Stack(UILayoutConstraintAxis.Horizontal,
            Button(Loc.Tr("Check again"), _check.Start), Button(Loc.Tr("Copy"), clipboard.Copy), Button(Loc.Tr("Paste"), clipboard.Paste));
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
        Fill(Stack(UILayoutConstraintAxis.Vertical, _files, buttons, Stack(UILayoutConstraintAxis.Horizontal, play),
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
    /// Puts the panel at the top of <paramref name="view"/>, clear of the Dynamic Island and the round corners.
    /// </summary>
    public void Place(UIView view)
    {
        TranslatesAutoresizingMaskIntoConstraints = false;
        view.AddSubview(this);
        UILayoutGuide safe = view.SafeAreaLayoutGuide;

        NSLayoutConstraint.ActivateConstraints(
        [
            TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            CenterXAnchor.ConstraintEqualTo(safe.CenterXAnchor),
            WidthAnchor.ConstraintLessThanOrEqualTo(safe.WidthAnchor, 1, -2 * Space),
            WidthAnchor.ConstraintLessThanOrEqualTo(LargestWidth),
            BottomAnchor.ConstraintLessThanOrEqualTo(safe.BottomAnchor, -Space),
        ]);
    }

    /// <summary>
    /// Checks the files when the app comes to the front, unless they were all found before.
    /// </summary>
    public void AppInFront() => _check.StartUnlessReady();

    /// <summary>
    /// Shows a text, from any thread.
    /// </summary>
    private void Show(UILabel label, string text) => BeginInvokeOnMainThread(() => label.Text = text);

    /// <summary>
    /// Fills the panel with <paramref name="content"/>.
    /// </summary>
    private void Fill(UIView content)
    {
        content.TranslatesAutoresizingMaskIntoConstraints = false;
        AddSubview(content);

        NSLayoutConstraint.ActivateConstraints(
        [
            content.TopAnchor.ConstraintEqualTo(TopAnchor, Space),
            content.LeadingAnchor.ConstraintEqualTo(LeadingAnchor, Space),
            content.TrailingAnchor.ConstraintEqualTo(TrailingAnchor, -Space),
            content.BottomAnchor.ConstraintEqualTo(BottomAnchor, -Space),
        ]);
    }

    /// <summary>
    /// Views in a row or a column.
    /// </summary>
    private static UIStackView Stack(UILayoutConstraintAxis axis, params UIView[] views) => new(views)
    {
        Axis = axis,
        Alignment = UIStackViewAlignment.Leading,
        Spacing = Space,
    };

    /// <summary>
    /// White text over as many lines as it takes.
    /// </summary>
    private static UILabel NewLabel() => new()
    {
        Lines = 0,
        TextColor = UIColor.White,
        Font = UIFont.PreferredBody!,
    };

    /// <summary>
    /// A button that starts <paramref name="step"/>.
    /// </summary>
    private UIButton StartButton(string title, StartStep step) => Button(title, () => StartChosen?.Invoke(step));

    /// <summary>
    /// A button that runs <paramref name="pressed"/> on the main thread.
    /// </summary>
    private static UIButton Button(string title, Action pressed)
    {
        UIButton button = UIButton.FromType(UIButtonType.System);
        button.SetTitle(title, UIControlState.Normal);
        button.TouchUpInside += (_, _) => pressed();

        return button;
    }
}
