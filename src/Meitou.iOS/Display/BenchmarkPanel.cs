using Meitou.Ios.Bench;

namespace Meitou.Ios.Display;

/// <summary>
/// The panel before and after a benchmark: a title, a text, perhaps the choice of a preset, and a row of buttons. Hidden until <see cref="Show"/>.
/// </summary>
internal sealed class BenchmarkPanel : Panel
{
    /// <summary>
    /// The title.
    /// </summary>
    private readonly UILabel _title = NewLabel();

    /// <summary>
    /// The text under it.
    /// </summary>
    private readonly UILabel _text = NewLabel();

    /// <summary>
    /// The choice of a preset, in the order of <see cref="BenchmarkPreset"/>.
    /// </summary>
    private readonly UISegmentedControl _presets = new([.. Enum.GetValues<BenchmarkPreset>().Select(BenchmarkText.Name)])
    {
        SelectedSegment = (int)BenchmarkPreset.Potato,
        OverrideUserInterfaceStyle = UIUserInterfaceStyle.Dark,
    };

    /// <summary>
    /// The buttons.
    /// </summary>
    private readonly UIStackView _buttons = Stack(UILayoutConstraintAxis.Horizontal);

    /// <summary>
    /// Builds the panel.
    /// </summary>
    public BenchmarkPanel()
    {
        _title.Font = UIFont.PreferredHeadline!;
        Hidden = true;

        // With a large text size in iOS's settings, the text is cut before the buttons are.
        _text.SetContentCompressionResistancePriority((float)UILayoutPriority.DefaultLow, UILayoutConstraintAxis.Vertical);
        Fill(Stack(UILayoutConstraintAxis.Vertical, _title, _text, _presets, _buttons));
    }

    /// <summary>
    /// The preset chosen last, Potato at first.
    /// </summary>
    public BenchmarkPreset Preset => (BenchmarkPreset)(int)_presets.SelectedSegment;

    /// <summary>
    /// Shows the panel with <paramref name="buttons"/>, each with what it does, and with the presets when <paramref name="choosesPreset"/>.
    /// </summary>
    public void Show(string title, string text, IEnumerable<(string Title, Action Pressed)> buttons, bool choosesPreset = false)
    {
        _title.Text = title;
        _text.Text = text;
        _presets.Hidden = !choosesPreset;
        foreach (UIView old in _buttons.ArrangedSubviews) old.RemoveFromSuperview();
        foreach ((string name, Action pressed) in buttons) _buttons.AddArrangedSubview(Button(name, pressed));

        Hidden = false;
    }

    /// <summary>
    /// Replaces the text.
    /// </summary>
    public void Change(string text) => _text.Text = text;
}
