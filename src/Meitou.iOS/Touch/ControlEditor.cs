using System.Numerics;
using CoreAnimation;
using CoreGraphics;
using Meitou.Data.Ui;
using Meitou.Localisation;

namespace Meitou.Ios.Touch;

/// <summary>
/// The editor over the controls: it takes every touch, outlines the controls, and has a bar to add, reset, cancel and save, and a panel for the control
/// touched last. The controls themselves are moved by who shows it (<see cref="Changed"/>). Main thread.
/// </summary>
internal sealed class ControlEditor : UIView
{
    /// <summary>
    /// The height of a bar, and the space in and between them.
    /// </summary>
    private const float BarHeight = 40, Space = 8;

    /// <summary>
    /// The width of the slider.
    /// </summary>
    private const float SliderWidth = 180;

    /// <summary>
    /// What is changed.
    /// </summary>
    private readonly LayoutEditing _editing;

    /// <summary>
    /// The outlines of the controls.
    /// </summary>
    private readonly CAShapeLayer _outlines = Outline(UIColor.White, [6, 4]), _selected = Outline(UIColor.SystemYellow, null);

    /// <summary>
    /// Adds a control from its menu.
    /// </summary>
    private readonly UIButton _add = BarButton(Loc.Tr("Add"));

    /// <summary>
    /// Takes the selected control away.
    /// </summary>
    private readonly UIButton _remove = BarButton(Loc.Tr("Remove"));

    /// <summary>
    /// What to do, or what went wrong.
    /// </summary>
    private readonly UILabel _hint = Label();

    /// <summary>
    /// The selected control's name, or what the slider changes without one.
    /// </summary>
    private readonly UILabel _name = Label();

    /// <summary>
    /// The selected control's size, or without one how much of all controls shows.
    /// </summary>
    private readonly UISlider _slider = new();

    /// <summary>
    /// The controls in the menu of <see cref="_add"/>.
    /// </summary>
    private ControlKind[] _offered = [];

    /// <summary>
    /// Shows <paramref name="editing"/>.
    /// </summary>
    public ControlEditor(LayoutEditing editing)
    {
        _editing = editing;
        BackgroundColor = UIColor.Black.ColorWithAlpha(0.3f);
        Layer.AddSublayer(_outlines);
        Layer.AddSublayer(_selected);

        _add.ShowsMenuAsPrimaryAction = true;
        _remove.TouchUpInside += (_, _) => Change(_editing.Remove);
        _slider.ValueChanged += (_, _) => Slide();
        ShowHint(room: true);

        PlaceBars();
    }

    /// <summary>
    /// Called when a control has moved or changed.
    /// </summary>
    public Action? Changed { get; set; }

    /// <summary>
    /// Called when the player keeps the layout; false when it could not be saved.
    /// </summary>
    public Func<bool>? Done { get; set; }

    /// <summary>
    /// Called when the player gives the changes up.
    /// </summary>
    public Action? Cancelled { get; set; }

    /// <summary>
    /// Takes the editor off the screen. Its menu calls it back, and would keep it alive.
    /// </summary>
    public void Close()
    {
        _add.Menu = null;
        RemoveFromSuperview();
    }

    /// <summary>
    /// Shows the controls' outlines and the panel as they are now.
    /// </summary>
    public void Refresh()
    {
        _outlines.Path = Outlines(_editing.Places.Where(place => place.Key != _editing.Selected).Select(place => place.Value));
        _selected.Path = Outlines(_editing.Selected is { } shown ? [_editing.Places[shown]] : []);
        _selected.StrokeColor = (_editing.Blocked ? UIColor.SystemRed : UIColor.SystemYellow).CGColor;

        _remove.Hidden = _editing.Selected is null or ControlKind.Hide;
        ShowSlider();

        ControlKind[] missing = [.. _editing.Missing];
        if (missing.SequenceEqual(_offered)) return;

        _offered = missing;
        _add.Menu = AddMenu();
    }

    #region Touches

    /// <inheritdoc/>
    public override void TouchesBegan(NSSet touches, UIEvent? evt) => Follow(touches, _editing.Begin);

    /// <inheritdoc/>
    public override void TouchesMoved(NSSet touches, UIEvent? evt) => Follow(touches, _editing.Move);

    /// <inheritdoc/>
    public override void TouchesEnded(NSSet touches, UIEvent? evt) => Change(_editing.End);

    /// <inheritdoc/>
    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => Change(_editing.End);

    /// <summary>
    /// Gives the finger to <paramref name="step"/>, unless it is on a bar beside its buttons. The view takes one finger only, as any view does by default.
    /// </summary>
    private void Follow(NSSet touches, Action<Vector2> step)
    {
        if (touches.AnyObject is not UITouch touch || touch.View != this) return;

        CGPoint at = touch.LocationInView(this);
        Change(() => step(new Vector2((float)at.X, (float)at.Y)));
    }

    /// <summary>
    /// Does <paramref name="step"/> and shows the result.
    /// </summary>
    private void Change(Action step)
    {
        step();
        Refresh();
        Changed?.Invoke();
    }

    #endregion

    #region Bars

    /// <summary>
    /// Puts the bar at the top, with the hint under it, and the panel at the bottom: the places that no control can take.
    /// </summary>
    private void PlaceBars()
    {
        UIButton reset = BarButton(Loc.Tr("Reset")), cancel = BarButton(Loc.Tr("Cancel")), done = BarButton(Loc.Tr("Done"));
        reset.TouchUpInside += (_, _) => Change(_editing.Reset);
        cancel.TouchUpInside += (_, _) => Cancelled?.Invoke();
        done.TouchUpInside += (_, _) => Save();

        UIView bar = Bar(_add, reset, cancel, done), panel = Bar(_name, _slider, _remove);
        foreach (UIView view in (UIView[])[bar, _hint, panel])
        {
            view.TranslatesAutoresizingMaskIntoConstraints = false;
            AddSubview(view);
            view.CenterXAnchor.ConstraintEqualTo(CenterXAnchor).Active = true;
        }

        UILayoutGuide safe = SafeAreaLayoutGuide;
        NSLayoutConstraint.ActivateConstraints(
        [
            bar.TopAnchor.ConstraintEqualTo(safe.TopAnchor, 2),
            _hint.TopAnchor.ConstraintEqualTo(bar.BottomAnchor, 2),
            panel.BottomAnchor.ConstraintEqualTo(safe.BottomAnchor, -Space),
            _slider.WidthAnchor.ConstraintEqualTo(SliderWidth),
        ]);
    }

    /// <summary>
    /// Keeps the layout. When that fails, the editor stays open and says so.
    /// </summary>
    private void Save()
    {
        if (Done?.Invoke() != false) return;

        _hint.Text = Loc.Tr("The layout could not be saved. The log says why.");
        _hint.TextColor = UIColor.SystemRed;
    }

    /// <summary>
    /// The slider for the selected control's size, or without one for how much of all controls shows.
    /// </summary>
    private void ShowSlider()
    {
        if (_editing.Selected is { } kind)
        {
            _name.Text = ControlLook.Name(kind);
            (_slider.MinValue, _slider.MaxValue) = ControlSizes.Limits(kind);
            _slider.Value = _editing.Places[kind].Width;
        }
        else
        {
            _name.Text = Loc.Tr("Opacity");
            (_slider.MinValue, _slider.MaxValue) = (ControlLayout.LeastOpacity, 1);
            _slider.Value = _editing.Opacity;
        }
    }

    /// <summary>
    /// The slider moved.
    /// </summary>
    private void Slide()
    {
        float value = _slider.Value;
        bool room = true;
        Change(() =>
        {
            if (_editing.Selected is null) _editing.Opacity = value;
            else room = _editing.Resize(value);
        });
        ShowHint(room);
    }

    /// <summary>
    /// The controls that can be added, by name.
    /// </summary>
    private UIMenu AddMenu() => UIMenu.Create([.. _offered.Select(kind =>
        (UIMenuElement)UIAction.Create(ControlLook.Name(kind), UIImage.GetSystemImage(ControlLook.Symbol(kind)), null, _ => Add(kind)))]);

    /// <summary>
    /// Adds a control, or says that there is no room.
    /// </summary>
    private void Add(ControlKind kind)
    {
        bool added = false;
        Change(() => added = _editing.Add(kind));
        ShowHint(added);
    }

    /// <summary>
    /// Says what to do, or that a control had no <paramref name="room"/>.
    /// </summary>
    private void ShowHint(bool room)
    {
        _hint.Text = room ? Loc.Tr("Pause the game first: the world goes on. Drag a control to move it.")
            : Loc.Tr("There is no room here. Move a control, or make one smaller.");
        _hint.TextColor = room ? UIColor.White : UIColor.SystemYellow;
    }

    #endregion

    #region Looks

    /// <summary>
    /// A button in a bar.
    /// </summary>
    private static UIButton BarButton(string title)
    {
        UIButton button = UIButton.FromType(UIButtonType.System);
        button.SetTitle(title, UIControlState.Normal);
        button.TintColor = UIColor.White;
        button.TitleLabel.Font = UIFont.BoldSystemFontOfSize(16)!;
        button.WidthAnchor.ConstraintGreaterThanOrEqualTo(ControlSizes.Button * 1.5f).Active = true;
        return button;
    }

    /// <summary>
    /// A text beside the controls.
    /// </summary>
    private static UILabel Label() => new() { TextColor = UIColor.White, Font = UIFont.SystemFontOfSize(13)! };

    /// <summary>
    /// A dark bar with <paramref name="parts"/> side by side.
    /// </summary>
    private static UIStackView Bar(params UIView[] parts)
    {
        UIStackView bar = new(parts)
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Alignment = UIStackViewAlignment.Center,
            Spacing = Space,
            BackgroundColor = UIColor.Black.ColorWithAlpha(0.8f),
            LayoutMarginsRelativeArrangement = true,
            DirectionalLayoutMargins = new NSDirectionalEdgeInsets(0, Space * 2, 0, Space * 2),
        };
        bar.Layer.CornerRadius = 10;
        bar.HeightAnchor.ConstraintEqualTo(BarHeight).Active = true;
        return bar;
    }

    /// <summary>
    /// A layer that draws outlines, dashed with <paramref name="dashes"/>.
    /// </summary>
    private static CAShapeLayer Outline(UIColor colour, NSNumber[]? dashes) => new()
    {
        FillColor = null,
        StrokeColor = colour.CGColor,
        LineWidth = 2,
        LineDashPattern = dashes,
    };

    /// <summary>
    /// Rounded frames just outside <paramref name="places"/>.
    /// </summary>
    private static CGPath Outlines(IEnumerable<UiRect> places)
    {
        CGPath path = new();
        foreach (UiRect place in places)
            path.AddRoundedRect(new CGRect(place.X - 2, place.Y - 2, place.Width + 4, place.Height + 4), 11, 11);

        return path;
    }

    #endregion
}
