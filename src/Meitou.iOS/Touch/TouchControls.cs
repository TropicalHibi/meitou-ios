using System.Numerics;
using CoreGraphics;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Localisation;

namespace Meitou.Ios.Touch;

/// <summary>
/// The stick and buttons over the game, inside the screen's safe area. Touches beside them go to the picture. The pictures on the buttons are iOS's own
/// (SF Symbols). The game's phone layout has the keys of play in rails at both sides, and these stand between them; the rows at the top are for a layout
/// without rails (the original look). Main thread.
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
    /// The least room for a rail of the game's phone layout at the safe area's edge: 60 points on an iPhone 18 Pro, and some space.
    /// </summary>
    private const float RailRoom = 76;

    /// <summary>
    /// The space from a rail's key to the controls: the rail's own edge is 5 points or a little more from its keys.
    /// </summary>
    private const float KeySpace = 21;

    /// <summary>
    /// The height of the game's strip, or of the rows here, at the top edge.
    /// </summary>
    private const float TopRoom = 62;

    /// <summary>
    /// How much of the screen's height below the stick belongs to the game's card and portraits.
    /// </summary>
    private const float BarsShare = 0.35f;

    /// <summary>
    /// The least space between the stick and a building's panel or build mode's plates, which are higher than the card.
    /// </summary>
    private const float PanelSpace = 4;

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
    /// The cursor pad, in the stick's place while it is on.
    /// </summary>
    private readonly PadView _padView;

    /// <summary>
    /// What the cursor pad does.
    /// </summary>
    private readonly CursorPad _pad;

    /// <summary>
    /// The rows at the top left and right.
    /// </summary>
    private readonly UIView _leftRow, _rightRow;

    /// <summary>
    /// What the Hide controls button hides of the buttons at the right.
    /// </summary>
    private readonly UIView[] _buttons;

    /// <summary>
    /// The buttons at the right.
    /// </summary>
    private readonly UIView _grid;

    /// <summary>
    /// The button that hides the controls and brings them back.
    /// </summary>
    private readonly UIButton _hide;

    /// <summary>
    /// The Magnify button, and the one that turns the stick into the cursor pad.
    /// </summary>
    private readonly UIButton _magnify, _cursor;

    /// <summary>
    /// The Magnify and Keyboard buttons at the screen's side, for a menu or a window.
    /// </summary>
    private readonly UIButton _menuMagnify, _menuKeyboard;

    /// <summary>
    /// The distances that follow the game's layout: of the stick and the buttons from the sides, and of both from the top and the bottom.
    /// </summary>
    private NSLayoutConstraint? _stickSide, _gridSide, _stickBottom, _gridTop;

    /// <summary>
    /// The player hid the controls.
    /// </summary>
    private bool _collapsed;

    /// <summary>
    /// The cursor pad is on.
    /// </summary>
    private bool _cursorOn;

    /// <summary>
    /// What the game's interface needs.
    /// </summary>
    private InterfaceNeeds _needs;

    /// <summary>
    /// Builds the controls.
    /// </summary>
    public TouchControls(PlayerKeys keys, CursorPad pad)
    {
        (_keys, _pad, _padView) = (keys, pad, new PadView(pad));
        StickKeys stickKeys = new(keys);
        _stick.Pushed = stickKeys.Push;
        _hide = Button("eye.slash", Loc.Tr("Hide controls"), ToggleCollapsed);
        _magnify = Button("plus.magnifyingglass", Loc.Tr("Magnify"), () => Magnify?.Invoke());
        _cursor = Button("cursorarrow.motionlines", Loc.Tr("Cursor"), ToggleCursor);
        _menuMagnify = Button("plus.magnifyingglass", Loc.Tr("Magnify"), () => Magnify?.Invoke());
        _menuKeyboard = Button("keyboard", Loc.Tr("Keyboard"), () => Keyboard?.Invoke());

        UIView left = Stack(UILayoutConstraintAxis.Horizontal,
            HeldKey("line.3.horizontal", Loc.Tr("Menu"), InputAction.Quit), Key("pause.fill", Loc.Tr("Pause"), InputAction.Pause),
            Key("1.circle", Loc.Tr("Speed 1"), InputAction.Speed1), Key("2.circle", Loc.Tr("Speed 2"), InputAction.Speed2),
            Key("3.circle", Loc.Tr("Speed 3"), InputAction.Speed3));
        UIView right = Stack(UILayoutConstraintAxis.Horizontal,
            Key("bag", Loc.Tr("Inventory"), InputAction.ToggleInventory), Key("square.and.arrow.down", Loc.Tr("Save"), InputAction.QuickSave),
            HeldKey("square.and.arrow.up", Loc.Tr("Load"), InputAction.QuickLoad));
        UIView keyboard = Button("keyboard", Loc.Tr("Keyboard"), () => Keyboard?.Invoke());
        UIView below = Stack(UILayoutConstraintAxis.Horizontal,
            Key("hand.raised", Loc.Tr("Stop"), InputAction.StopMovement), _cursor, RightClickButton());

        (_leftRow, _rightRow, _buttons) = (left, right, [keyboard, _magnify, below]);
        _grid = Stack(UILayoutConstraintAxis.Vertical, Stack(UILayoutConstraintAxis.Horizontal, keyboard, _magnify, _hide), below);
        Place(left, right);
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
    /// Takes the controls away that would cover a menu, or a panel or window the player opened over the world, and brings them back after it.
    /// </summary>
    public void Show(InterfaceNeeds needs)
    {
        bool menu = needs.MenuOpen != _needs.MenuOpen;
        _needs = needs;

        if (menu) LetGo();
        if (needs.LeftTaken) LetGoOfStick();
        if (needs.RightTaken) RightClick?.Invoke(false);
        KeepClear();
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
    /// The cursor pad's pointer stays on the screen, and the controls beside the rails.
    /// </summary>
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        _pad.Screen = new Vector2((float)Bounds.Width, (float)Bounds.Height);
        KeepClear();
    }

    /// <summary>
    /// Lets go of everything the controls hold.
    /// </summary>
    public void LetGo()
    {
        LetGoOfStick();
        RightClick?.Invoke(false);
        _keys.ReleaseAll();
    }

    /// <summary>
    /// Lets go of the stick, or of the pad in its place.
    /// </summary>
    private void LetGoOfStick()
    {
        _stick.LetGo();
        _pad.Cancel();
    }

    /// <summary>
    /// Only the controls take touches: what is between them belongs to the picture.
    /// </summary>
    public override UIView? HitTest(CGPoint point, UIEvent? uievent) => base.HitTest(point, uievent) is { } hit and (UIControl or StickView or PadView) ? hit : null;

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
    /// Puts the rows at the top, the stick at the left above the game's card, and the other buttons at the right under its strip.
    /// </summary>
    private void Place(UIView left, UIView right)
    {
        foreach (UIView view in (UIView[])[left, right, _grid, _stick, _padView])
        {
            view.TranslatesAutoresizingMaskIntoConstraints = false;
            AddSubview(view);
        }

        UILayoutGuide safe = SafeAreaLayoutGuide;
        UILayoutGuide bars = new();
        AddLayoutGuide(bars);
        NSLayoutConstraint.ActivateConstraints(
        [
            bars.BottomAnchor.ConstraintEqualTo(BottomAnchor),
            bars.HeightAnchor.ConstraintEqualTo(HeightAnchor, BarsShare),

            left.TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            left.LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor),
            right.TopAnchor.ConstraintEqualTo(safe.TopAnchor, Space),
            right.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor),

            _stick.WidthAnchor.ConstraintEqualTo(StickView.Side),
            _stick.HeightAnchor.ConstraintEqualTo(StickView.Side),
            _stickSide = _stick.LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor, RailRoom),
            _stickBottom = _stick.BottomAnchor.ConstraintEqualTo(bars.TopAnchor),
            _padView.LeadingAnchor.ConstraintEqualTo(_stick.LeadingAnchor),
            _padView.TrailingAnchor.ConstraintEqualTo(_stick.TrailingAnchor),
            _padView.TopAnchor.ConstraintEqualTo(_stick.TopAnchor),
            _padView.BottomAnchor.ConstraintEqualTo(_stick.BottomAnchor),
            _gridSide = _grid.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor, -RailRoom),
            _gridTop = _grid.TopAnchor.ConstraintEqualTo(safe.TopAnchor, TopRoom),
        ]);
    }

    /// <summary>
    /// Moves the stick and the buttons clear of the rails, whose width follows the Interface scale, and of what stands at the bottom.
    /// </summary>
    private void KeepClear()
    {
        double keys = _needs.Keys is { Count: > 0 } shown ? shown.Max(key => key.Part.X + key.Part.Width) * Bounds.Width - SafeAreaInsets.Left : 0;
        nfloat side = (nfloat)Math.Max(keys + KeySpace, RailRoom);
        (_stickSide!.Constant, _gridSide!.Constant) = (side, -side);

        double over = _needs.LeftTop > 0 ? (1 - BarsShare - _needs.LeftTop) * Bounds.Height + PanelSpace : 0;
        _stickBottom!.Constant = -(nfloat)Math.Max(over, 0);

        // Without room at the side, the game's Feedback button is in the way at the top.
        _gridTop!.Constant = _needs.Building && HasSideRoom ? Space : TopRoom;
    }

    /// <summary>
    /// Hides every control but the button that brings them back, or shows them.
    /// </summary>
    private void ToggleCollapsed()
    {
        // Not the keys: another finger may hold Shift.
        LetGoOfStick();
        RightClick?.Invoke(false);
        _collapsed = !_collapsed;
        ShowOrHide();

        _hide.SetImage(UIImage.GetSystemImage(_collapsed ? "eye" : "eye.slash"), UIControlState.Normal);
        _hide.AccessibilityLabel = _collapsed ? Loc.Tr("Show controls") : Loc.Tr("Hide controls");
    }

    /// <summary>
    /// Turns the stick into the cursor pad, or back.
    /// </summary>
    private void ToggleCursor()
    {
        LetGoOfStick();
        _cursorOn = !_cursorOn;
        if (_cursorOn) _pad.Show();
        else _pad.Hide();

        _cursor.TintColor = _cursorOn ? UIColor.SystemYellow : UIColor.White;
        ShowOrHide();
    }

    /// <summary>
    /// Shows the controls that cover nothing the player opened, or the two at the screen's side where there is room.
    /// </summary>
    private void ShowOrHide()
    {
        bool menu = _needs.MenuOpen, noStick = _collapsed || menu || _needs.LeftTaken, noButtons = menu || _needs.RightTaken;
        bool noRows = _collapsed || menu || _needs.Keys is not null;
        _leftRow.Hidden = noRows || _needs.LeftTaken;
        _rightRow.Hidden = noRows || _needs.RightTaken;
        foreach (UIView view in _buttons) view.Hidden = _collapsed;

        _grid.Hidden = noButtons;
        _stick.Hidden = noStick || _cursorOn;
        _padView.Hidden = noStick || !_cursorOn;
        _menuMagnify.Hidden = _menuKeyboard.Hidden = !noButtons || !HasSideRoom;
    }

    /// <summary>
    /// Puts the two buttons for a menu or a window at the left edge, over and under the Dynamic Island.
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
