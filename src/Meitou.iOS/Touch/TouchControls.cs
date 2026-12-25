using CoreGraphics;
using Meitou.Game.Host.Input;
using Meitou.Localisation;

namespace Meitou.Ios.Touch;

/// <summary>
/// The stick and buttons over the game, inside the screen's safe area. Touches beside them go to the picture. The pictures on the buttons are iOS's own
/// (SF Symbols). The game's order menu keeps clear of them by constants of its own (<c>ContextMenuWindow.TouchLeft</c>), which fit an iPhone 18 Pro.
/// Main thread.
/// </summary>
internal sealed class TouchControls : UIView
{
    /// <summary>
    /// A button's width and height, in points: the least that Apple's guidelines ask for.
    /// </summary>
    private const float ButtonSide = 44;

    /// <summary>
    /// The width and height of the Right click button, which is held while the other hand taps.
    /// </summary>
    private const float LargeSide = 60;

    /// <summary>
    /// The space between two buttons, and between the top row and the screen's edge.
    /// </summary>
    private const float Space = 6;

    /// <summary>
    /// The width of the game's tutorial notes at the left edge, as a part of the screen's: the stick stands beside them.
    /// </summary>
    private const float NotesShare = 0.135f;

    /// <summary>
    /// How much of the screen's height below the controls belongs to the game's bars: 0.43 with the larger interface (<see cref="TouchSettings"/>).
    /// </summary>
    private const float BarsShare = 0.45f;

    /// <summary>
    /// The room at a side of the screen that a menu leaves free and that is wide enough for a button: beside the Dynamic Island.
    /// </summary>
    private const float SideRoom = 50;

    /// <summary>
    /// How far a button in that room is from the top or bottom edge, clear of the screen's round corners.
    /// </summary>
    private const float CornerRoom = 36;

    /// <summary>
    /// How long Menu and Load have to be held: a slip must not load an old game, or end the game on its title screen, where Esc quits.
    /// </summary>
    private const double SafeHold = 0.5;

    /// <summary>
    /// The player's keys.
    /// </summary>
    private readonly PlayerKeys _keys;

    /// <summary>
    /// The camera stick.
    /// </summary>
    private readonly StickView _stick = new();

    /// <summary>
    /// The rows of controls that the Hide controls button hides.
    /// </summary>
    private readonly UIView[] _hideable;

    /// <summary>
    /// The button that hides the controls and brings them back.
    /// </summary>
    private readonly UIButton _hide;

    /// <summary>
    /// The Magnify button.
    /// </summary>
    private readonly UIButton _magnify;

    /// <summary>
    /// The Magnify and Keyboard buttons beside a menu.
    /// </summary>
    private readonly UIButton _menuMagnify, _menuKeyboard;

    /// <summary>
    /// The player hid the controls.
    /// </summary>
    private bool _collapsed;

    /// <summary>
    /// A menu is open.
    /// </summary>
    private bool _inMenu;

    /// <summary>
    /// Builds the controls.
    /// </summary>
    public TouchControls(PlayerKeys keys)
    {
        _keys = keys;
        StickKeys stickKeys = new(keys);
        _stick.Pushed = stickKeys.Push;
        _hide = Button("eye.slash", Loc.Tr("Hide controls"), ToggleCollapsed);
        _magnify = Button("plus.magnifyingglass", Loc.Tr("Magnify"), () => Magnify?.Invoke());
        _menuMagnify = Button("plus.magnifyingglass", Loc.Tr("Magnify"), () => Magnify?.Invoke());
        _menuKeyboard = Button("keyboard", Loc.Tr("Keyboard"), () => Keyboard?.Invoke());

        UIView left = Stack(UILayoutConstraintAxis.Horizontal,
            HeldKey("line.3.horizontal", Loc.Tr("Menu"), InputAction.Quit), Key("pause.fill", Loc.Tr("Pause"), InputAction.Pause),
            Key("1.circle", Loc.Tr("Speed 1"), InputAction.Speed1), Key("2.circle", Loc.Tr("Speed 2"), InputAction.Speed2),
            Key("3.circle", Loc.Tr("Speed 3"), InputAction.Speed3));
        UIView right = Stack(UILayoutConstraintAxis.Horizontal,
            Key("bag", Loc.Tr("Inventory"), InputAction.ToggleInventory), Key("hand.raised", Loc.Tr("Stop"), InputAction.StopMovement),
            Key("square.and.arrow.down", Loc.Tr("Save"), InputAction.QuickSave),
            HeldKey("square.and.arrow.up", Loc.Tr("Load"), InputAction.QuickLoad));
        UIView column = Stack(UILayoutConstraintAxis.Vertical,
            _magnify, Button("keyboard", Loc.Tr("Keyboard"), () => Keyboard?.Invoke()), RightClickButton());

        _hideable = [left, right, _stick, column];
        Place(left, right, column);
        PlaceBesideMenu();
        ShowOrHide();
    }

    /// <summary>
    /// Called when the Right click button is held (true) or let go.
    /// </summary>
    public Action<bool>? RightClick { get; set; }

    /// <summary>
    /// Called when the Magnify button was pressed.
    /// </summary>
    public Action? Magnify { get; set; }

    /// <summary>
    /// Called when the Keyboard button was pressed.
    /// </summary>
    public Action? Keyboard { get; set; }

    /// <summary>
    /// Shows on its button whether the picture is magnified.
    /// </summary>
    public void ShowMagnified(bool on) => _magnify.TintColor = _menuMagnify.TintColor = on ? UIColor.SystemYellow : UIColor.White;

    /// <summary>
    /// There is room for Magnify and Keyboard beside a menu.
    /// </summary>
    public bool HasSideRoom => SafeAreaInsets.Left >= SideRoom;

    /// <summary>
    /// Takes the controls away while a menu is open, which they would cover, and brings them back after it.
    /// </summary>
    public void ShowMenu(bool open)
    {
        if (open == _inMenu) return;

        LetGo();
        _inMenu = open;
        ShowOrHide();
    }

    /// <summary>
    /// The room at the side depends on the way round the phone is held, and is not known at first.
    /// </summary>
    public override void SafeAreaInsetsDidChange()
    {
        base.SafeAreaInsetsDidChange();
        ShowOrHide();
    }

    /// <summary>
    /// Lets go of everything the controls hold.
    /// </summary>
    public void LetGo()
    {
        _stick.LetGo();
        RightClick?.Invoke(false);
        _keys.ReleaseAll();
    }

    /// <summary>
    /// Only the controls take touches: what is between them belongs to the picture.
    /// </summary>
    public override UIView? HitTest(CGPoint point, UIEvent? uievent) => base.HitTest(point, uievent) is { } hit and (UIControl or StickView) ? hit : null;

    #region Building

    /// <summary>
    /// A button that holds a key of the game while it is held.
    /// </summary>
    private UIButton Key(string symbol, string name, InputAction action)
    {
        UIButton button = NewButton(symbol, name);
        OnHold(button, held =>
        {
            if (held) _keys.Press(action);
            else _keys.Release(action);
        });
        return button;
    }

    /// <summary>
    /// A button that does something of the app's when it was tapped.
    /// </summary>
    private static UIButton Button(string symbol, string name, Action pressed)
    {
        UIButton button = NewButton(symbol, name);
        button.TouchUpInside += (_, _) => pressed();
        return button;
    }

    /// <summary>
    /// A button that presses a key of the game once it was held for a moment.
    /// </summary>
    private UIButton HeldKey(string symbol, string name, InputAction action)
    {
        UIButton button = NewButton(symbol, name);
        button.AddGestureRecognizer(new UILongPressGestureRecognizer(press =>
        {
            if (press.State == UIGestureRecognizerState.Began) _keys.Click(action);
        })
        {
            MinimumPressDuration = SafeHold,
        });
        return button;
    }

    /// <summary>
    /// The Right click button, held while the other hand taps.
    /// </summary>
    private UIButton RightClickButton()
    {
        UIButton button = NewButton("cursorarrow.click.2", Loc.Tr("Right click"), LargeSide);
        OnHold(button, held => RightClick?.Invoke(held));
        return button;
    }

    /// <summary>
    /// Calls <paramref name="changed"/> with true when a finger comes down on the button and with false when it lifts, wherever that is.
    /// </summary>
    private static void OnHold(UIButton button, Action<bool> changed)
    {
        button.AddTarget((_, _) => changed(true), UIControlEvent.TouchDown);
        button.AddTarget((_, _) => changed(false), UIControlEvent.TouchUpInside | UIControlEvent.TouchUpOutside | UIControlEvent.TouchCancel);
    }

    /// <summary>
    /// A square button with one of iOS's own pictures.
    /// </summary>
    private static UIButton NewButton(string symbol, string name, float side = ButtonSide)
    {
        UIButton button = UIButton.FromType(UIButtonType.System);
        button.SetImage(UIImage.GetSystemImage(symbol), UIControlState.Normal);
        button.TintColor = UIColor.White;
        button.BackgroundColor = UIColor.Black.ColorWithAlpha(0.45f);
        button.Layer.CornerRadius = 10;
        button.AccessibilityLabel = name;

        NSLayoutConstraint.ActivateConstraints([button.WidthAnchor.ConstraintEqualTo(side), button.HeightAnchor.ConstraintEqualTo(side)]);
        return button;
    }

    /// <summary>
    /// Buttons in a row or a column.
    /// </summary>
    private static UIStackView Stack(UILayoutConstraintAxis axis, params UIView[] buttons) => new(buttons)
    {
        Axis = axis,
        Alignment = UIStackViewAlignment.Trailing,
        Spacing = Space,
    };

    /// <summary>
    /// Puts the rows at the top, and the stick and the column at the sides above the game's bars.
    /// </summary>
    private void Place(UIView left, UIView right, UIView column)
    {
        foreach (UIView view in (UIView[])[left, right, column, _stick, _hide])
        {
            view.TranslatesAutoresizingMaskIntoConstraints = false;
            AddSubview(view);
        }

        UILayoutGuide safe = SafeAreaLayoutGuide;
        UILayoutGuide bars = new(), notes = new();
        AddLayoutGuide(bars);
        AddLayoutGuide(notes);
        NSLayoutConstraint.ActivateConstraints(
        [
            bars.BottomAnchor.ConstraintEqualTo(BottomAnchor),
            bars.HeightAnchor.ConstraintEqualTo(HeightAnchor, BarsShare),

            left.TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            left.LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor),
            _hide.TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            _hide.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor),
            right.TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            right.TrailingAnchor.ConstraintEqualTo(_hide.LeadingAnchor, -Space),

            _stick.WidthAnchor.ConstraintEqualTo(StickView.Side),
            _stick.HeightAnchor.ConstraintEqualTo(StickView.Side),
            notes.LeadingAnchor.ConstraintEqualTo(LeadingAnchor),
            notes.WidthAnchor.ConstraintEqualTo(WidthAnchor, NotesShare),
            _stick.LeadingAnchor.ConstraintEqualTo(notes.TrailingAnchor),
            _stick.BottomAnchor.ConstraintEqualTo(bars.TopAnchor),
            column.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor),
            column.BottomAnchor.ConstraintEqualTo(bars.TopAnchor),
        ]);
    }

    /// <summary>
    /// Hides every control but the button that brings them back, or shows them.
    /// </summary>
    private void ToggleCollapsed()
    {
        LetGo();
        _collapsed = !_collapsed;
        ShowOrHide();

        _hide.SetImage(UIImage.GetSystemImage(_collapsed ? "eye" : "eye.slash"), UIControlState.Normal);
        _hide.AccessibilityLabel = _collapsed ? Loc.Tr("Show controls") : Loc.Tr("Hide controls");
    }

    /// <summary>
    /// Shows the controls for the world, or the two beside a menu where there is room.
    /// </summary>
    private void ShowOrHide()
    {
        foreach (UIView view in _hideable) view.Hidden = _collapsed || _inMenu;
        _hide.Hidden = _inMenu;
        _menuMagnify.Hidden = _menuKeyboard.Hidden = !_inMenu || !HasSideRoom;
    }

    /// <summary>
    /// Puts the two buttons beside a menu at the left edge, over and under the Dynamic Island.
    /// </summary>
    private void PlaceBesideMenu()
    {
        foreach (UIView view in (UIView[])[_menuMagnify, _menuKeyboard])
        {
            view.TranslatesAutoresizingMaskIntoConstraints = false;
            AddSubview(view);
            view.LeadingAnchor.ConstraintEqualTo(LeadingAnchor, Space).Active = true;
        }

        _menuKeyboard.TopAnchor.ConstraintEqualTo(TopAnchor, CornerRoom).Active = true;
        _menuMagnify.BottomAnchor.ConstraintEqualTo(BottomAnchor, -CornerRoom).Active = true;
    }

    #endregion
}
