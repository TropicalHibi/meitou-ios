namespace Meitou.Ios.Display;

/// <summary>
/// A dark panel over the picture, in iOS's own text, so that it needs none of the game's fonts.
/// </summary>
internal abstract class Panel : UIView
{
    /// <summary>
    /// The space round the panel's contents and between them, in points.
    /// </summary>
    protected const float Space = 12;

    /// <summary>
    /// The panel's width where its buttons fit, in points, so that lines stay short enough to read, and its largest width.
    /// </summary>
    private const float UsualWidth = 500, LargestWidth = 560;

    /// <summary>
    /// How strongly the panel keeps to its usual width: more than its texts, which wrap, and less than its buttons.
    /// </summary>
    private const float WidthPriority = 500;

    /// <summary>
    /// The sand colour of the panel's buttons.
    /// </summary>
    private static readonly UIColor Sand = UIColor.FromRGB(224, 185, 112);

    /// <summary>
    /// Builds an empty panel.
    /// </summary>
    protected Panel()
    {
        BackgroundColor = UIColor.FromRGBA(28, 26, 28, 219);
        TintColor = Sand;
        Layer.CornerRadius = Space;
        Layer.BorderWidth = 1;
        Layer.BorderColor = UIColor.FromRGB(58, 53, 46).CGColor;
    }

    /// <summary>
    /// Whether the panel may always take its largest width, for a long text. Set before <see cref="Place"/>.
    /// </summary>
    protected bool Wide { get; set; }

    /// <summary>
    /// Puts the panel at the top left of <paramref name="view"/>, clear of the Dynamic Island and the round corners.
    /// </summary>
    public void Place(UIView view)
    {
        TranslatesAutoresizingMaskIntoConstraints = false;
        view.AddSubview(this);
        UILayoutGuide safe = view.SafeAreaLayoutGuide;
        NSLayoutConstraint usualWidth = WidthAnchor.ConstraintLessThanOrEqualTo(Wide ? LargestWidth : UsualWidth);
        usualWidth.Priority = WidthPriority;

        NSLayoutConstraint.ActivateConstraints(
        [
            TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor),
            TrailingAnchor.ConstraintLessThanOrEqualTo(safe.TrailingAnchor),
            usualWidth,
            WidthAnchor.ConstraintLessThanOrEqualTo(LargestWidth),
            BottomAnchor.ConstraintLessThanOrEqualTo(safe.BottomAnchor, -Space),
        ]);
    }

    /// <summary>
    /// Fills the panel with <paramref name="content"/>.
    /// </summary>
    protected void Fill(UIView content)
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
    protected static UIStackView Stack(UILayoutConstraintAxis axis, params UIView[] views) => new(views)
    {
        Axis = axis,
        Alignment = UIStackViewAlignment.Leading,
        Spacing = Space,
    };

    /// <summary>
    /// White text over as many lines as it takes.
    /// </summary>
    protected static UILabel NewLabel()
    {
        UILabel label = new()
        {
            Lines = 0,
            TextColor = UIColor.White,
            Font = UIFont.PreferredBody!,
        };
        label.SetContentCompressionResistancePriority((float)UILayoutPriority.DefaultLow, UILayoutConstraintAxis.Horizontal);

        return label;
    }

    /// <summary>
    /// Lets <paramref name="label"/> be cut before the panel's buttons and other texts are, such as with a large text size in iOS's settings.
    /// </summary>
    protected static void CutFirst(UILabel label) =>
        label.SetContentCompressionResistancePriority((float)UILayoutPriority.DefaultLow, UILayoutConstraintAxis.Vertical);

    /// <summary>
    /// A button that runs <paramref name="pressed"/> on the main thread.
    /// </summary>
    protected static UIButton Button(string title, Action pressed)
    {
        UIButton button = UIButton.FromType(UIButtonType.System);
        button.SetTitle(title, UIControlState.Normal);
        button.TouchUpInside += (_, _) => pressed();

        return button;
    }
}
