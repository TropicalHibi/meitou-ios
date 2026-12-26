using System.Numerics;
using CoreGraphics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Localisation;

namespace Meitou.Ios.Touch;

/// <summary>
/// The stick and buttons over the game, inside the screen's safe area. Touches beside them go to the picture. The game's phone layout has the keys of play
/// in rails at both sides, and these stand between them, where <see cref="UsualLayout"/> or the player's own layout says; the rows at the top are for a
/// layout without rails (the original look), which has no other. Main thread.
/// </summary>
internal sealed class TouchControls : UIView
{
    /// <summary>
    /// The room at a side of the screen that a menu leaves free and that is wide enough for a button: beside the Dynamic Island.
    /// </summary>
    private const float SideRoom = 50;

    /// <summary>
    /// How far a button in that room is from the top or bottom edge, clear of the screen's round corners.
    /// </summary>
    private const float CornerRoom = 36;

    /// <summary>
    /// Holds the keys that the buttons press.
    /// </summary>
    private readonly KeyHolds _holds;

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
    /// The button of every control but the stick, also of those that are not shown.
    /// </summary>
    private readonly Dictionary<ControlKind, UIButton> _buttons = [];

    /// <summary>
    /// The Magnify and Keyboard buttons at the screen's side, for a menu or a window.
    /// </summary>
    private readonly UIButton _menuMagnify, _menuKeyboard;

    /// <summary>
    /// The player hid the controls.
    /// </summary>
    private bool _collapsed;

    /// <summary>
    /// The cursor pad is on.
    /// </summary>
    private bool _cursorOn;

    /// <summary>
    /// The picture is magnified.
    /// </summary>
    private bool _magnified;

    /// <summary>
    /// What the game's interface needs.
    /// </summary>
    private InterfaceNeeds _needs;

    /// <summary>
    /// The needs last told in plain play. A building's panel also moves the portraits aside, so the layout editor goes by these.
    /// </summary>
    private InterfaceNeeds? _playNeeds;

    /// <summary>
    /// Builds the controls.
    /// </summary>
    public TouchControls(PlayerKeys keys, KeyHolds holds, CursorPad pad)
    {
        (_holds, _pad, _padView) = (holds, pad, new PadView(pad));
        _stick.Pushed = new StickKeys(keys).Push;
        TouchButtons make = new(keys, holds);
        _menuMagnify = TouchButtons.Tapped(Square(ControlKind.Magnify), () => Magnify?.Invoke());
        _menuKeyboard = TouchButtons.Tapped(Square(ControlKind.Keyboard), () => Keyboard?.Invoke());

        _leftRow = Row(make.HeldKey(TouchButtons.NewSquare("line.3.horizontal", Loc.Tr("Menu")), InputAction.Quit),
            RowKey(make, ControlKind.Pause), RowKey(make, ControlKind.Speed1), RowKey(make, ControlKind.Speed2), RowKey(make, ControlKind.Speed3));
        _rightRow = Row(RowKey(make, ControlKind.Inventory), RowKey(make, ControlKind.Save),
            make.HeldKey(TouchButtons.NewSquare("square.and.arrow.up", Loc.Tr("Load")), InputAction.QuickLoad));

        AddSubview(_stick);
        AddSubview(_padView);
        foreach (ControlKind kind in Enum.GetValues<ControlKind>().Where(kind => kind != ControlKind.Stick)) AddButton(make, kind);

        PlaceRows();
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
    public void ShowMagnified(bool on)
    {
        _magnified = on;
        _buttons[ControlKind.Magnify].TintColor = _menuMagnify.TintColor = on ? UIColor.SystemYellow : UIColor.White;
    }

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
        if (IsPlainPlay(needs)) _playNeeds = needs;

        if (menu) LetGo();
        ShowOrHide();
    }

    /// <summary>
    /// Whether the game draws its bars and nothing that moves them.
    /// </summary>
    private static bool IsPlainPlay(InterfaceNeeds needs) =>
        needs is { MenuOpen: false, Building: false, Parts.Count: > 0 } && needs.Parts.All(part => part.Kind != PartKind.Plate);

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
        ShowOrHide();
    }

    /// <summary>
    /// Lets go of everything the controls hold.
    /// </summary>
    public void LetGo()
    {
        LetGoOfStick();
        RightClick?.Invoke(false);
        _holds.LetGo();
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
    /// Only the controls take touches: what is between them belongs to the picture. The editor takes them all.
    /// </summary>
    public override UIView? HitTest(CGPoint point, UIEvent? uievent)
    {
        UIView? hit = base.HitTest(point, uievent);
        return hit is UIControl or StickView or PadView || _editor is { Hidden: false } ? hit : null;
    }

    #region Building

    /// <summary>
    /// Builds the button of <paramref name="kind"/> and what it does.
    /// </summary>
    private void AddButton(TouchButtons make, ControlKind kind)
    {
        UIButton button = TouchButtons.New(kind);
        if (ControlLook.Key(kind) is { } key) make.Key(button, key.Action, key.Modifier);
        else if (kind == ControlKind.RightClick) TouchButtons.OnHold(button, held => RightClick?.Invoke(held));
        else TouchButtons.Tapped(button, () => Press(kind));

        if (kind == ControlKind.Hide) TouchButtons.OnLongPress(button, Edit, () => CanEdit);
        _buttons.Add(kind, button);
        AddSubview(button);
    }

    /// <summary>
    /// Does what a button of the app's is for.
    /// </summary>
    private void Press(ControlKind kind)
    {
        switch (kind)
        {
            case ControlKind.Hide:
                ToggleCollapsed();
                break;
            case ControlKind.Keyboard:
                Keyboard?.Invoke();
                break;
            case ControlKind.Magnify:
                Magnify?.Invoke();
                break;
            case ControlKind.Cursor:
                ToggleCursor();
                break;
        }
    }

    /// <summary>
    /// A button of the usual size that looks like <paramref name="kind"/>.
    /// </summary>
    private static UIButton Square(ControlKind kind) => TouchButtons.NewSquare(ControlLook.Symbol(kind), ControlLook.Name(kind));

    /// <summary>
    /// A button in a row that holds the key of <paramref name="kind"/>.
    /// </summary>
    private static UIButton RowKey(TouchButtons make, ControlKind kind) => make.Key(Square(kind), ControlLook.Key(kind)!.Value.Action);

    /// <summary>
    /// Buttons in a row.
    /// </summary>
    private static UIStackView Row(params UIView[] buttons) => new(buttons)
    {
        Axis = UILayoutConstraintAxis.Horizontal,
        Spacing = UsualLayout.Space,
        TranslatesAutoresizingMaskIntoConstraints = false,
    };

    /// <summary>
    /// Puts the rows at the top.
    /// </summary>
    private void PlaceRows()
    {
        AddSubview(_leftRow);
        AddSubview(_rightRow);
        UILayoutGuide safe = SafeAreaLayoutGuide;
        NSLayoutConstraint.ActivateConstraints(
        [
            _leftRow.TopAnchor.ConstraintEqualTo(safe.TopAnchor, UsualLayout.Space),
            _leftRow.LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor),
            _rightRow.TopAnchor.ConstraintEqualTo(safe.TopAnchor, UsualLayout.Space),
            _rightRow.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor),
        ]);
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
            view.LeadingAnchor.ConstraintEqualTo(LeadingAnchor, UsualLayout.Space).Active = true;
        }

        _menuKeyboard.TopAnchor.ConstraintEqualTo(TopAnchor, CornerRoom).Active = true;
        _menuMagnify.BottomAnchor.ConstraintEqualTo(BottomAnchor, -CornerRoom).Active = true;
    }

    #endregion

    #region Showing

    /// <summary>
    /// Hides every control but the button that brings them back, or shows them.
    /// </summary>
    private void ToggleCollapsed()
    {
        _collapsed = !_collapsed;
        ShowOrHide();

        UIButton hide = _buttons[ControlKind.Hide];
        hide.SetImage(UIImage.GetSystemImage(_collapsed ? "eye" : ControlLook.Symbol(ControlKind.Hide)), UIControlState.Normal);
        hide.AccessibilityLabel = _collapsed ? Loc.Tr("Show controls") : ControlLook.Name(ControlKind.Hide);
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
        _buttons[ControlKind.Cursor].TintColor = _cursorOn ? UIColor.SystemYellow : UIColor.White;
        ShowOrHide();
    }

    /// <summary>
    /// Shows the controls that cover nothing the player opened, each at its place, or the two at the screen's side where there is room.
    /// </summary>
    private void ShowOrHide()
    {
        bool menu = _needs.MenuOpen;
        bool noRows = _collapsed || menu || _needs.Keys is not null;
        _leftRow.Hidden = noRows || _needs.LeftTaken;
        _rightRow.Hidden = noRows || _needs.RightTaken;
        _menuMagnify.Hidden = _menuKeyboard.Hidden = !menu && !_needs.RightTaken || !HasSideRoom;

        Dictionary<ControlKind, UiRect> places = ShownPlaces();
        ShowStick(places);
        foreach ((ControlKind kind, UIButton button) in _buttons) ShowButton(kind, button, places);

        if (_editor is not null) _editor.Hidden = menu;

        // Without a button for it, the player could not show the picture whole again. Hide brings back what it hid.
        if (_magnified && !_collapsed && _buttons[ControlKind.Magnify].Hidden && _menuMagnify.Hidden) Magnify?.Invoke();
    }

    /// <summary>
    /// Shows the stick, or the cursor pad in its place, or lets go of it and hides both.
    /// </summary>
    private void ShowStick(IReadOnlyDictionary<ControlKind, UiRect> places)
    {
        bool shown = places.TryGetValue(ControlKind.Stick, out UiRect place);
        if (!shown) LetGoOfStick();

        bool pad = _cursorOn && _editor is null;
        (_stick.Hidden, _padView.Hidden) = (!shown || pad, !shown || !pad);
        if (!shown) return;

        // Both are built for the usual size: only their transform makes them larger, and a finger's place on them is told in their own points.
        foreach (UIView view in (UIView[])[_stick, _padView])
        {
            view.Bounds = new CGRect(0, 0, ControlSizes.Stick, ControlSizes.Stick);
            view.Center = new CGPoint(place.X + place.Width / 2, place.Y + place.Height / 2);
            view.Transform = CGAffineTransform.MakeScale(place.Width / ControlSizes.Stick, place.Height / ControlSizes.Stick);
            view.Alpha = Opacity;
        }
    }

    /// <summary>
    /// Shows a button at its place, or lets go of it and hides it.
    /// </summary>
    private void ShowButton(ControlKind kind, UIButton button, IReadOnlyDictionary<ControlKind, UiRect> places)
    {
        bool shown = places.TryGetValue(kind, out UiRect place);
        button.Hidden = !shown;
        if (shown)
        {
            TouchButtons.Put(button, kind, new CGRect(place.X, place.Y, place.Width, place.Height));
            button.Alpha = Opacity;
            return;
        }

        _holds.Release(button.Handle);
        if (kind == ControlKind.RightClick) RightClick?.Invoke(false);
    }

    /// <summary>
    /// The controls to show and where: those that cover nothing the player opened and that the player did not hide. The editor shows them all.
    /// </summary>
    private Dictionary<ControlKind, UiRect> ShownPlaces()
    {
        if (_needs.MenuOpen) return [];
        if (_editing is not null) return new(_editing.Places);

        IReadOnlyDictionary<ControlKind, UiRect> home = Places(PartKind.Bar);
        UiRect[] panels = [.. GameParts.Places(_needs, (float)Bounds.Width, (float)Bounds.Height, PartKind.Panel)];
        return Places(PartKind.Bar, PartKind.Plate)
            .Where(place => !_collapsed || place.Key == ControlKind.Hide)
            .Where(place => !IsTaken(home.GetValueOrDefault(place.Key, place.Value)) && !panels.Any(panel => ControlRoom.Overlap(panel, place.Value)))
            .ToDictionary();
    }

    /// <summary>
    /// Whether what the player opened takes the half of the screen with <paramref name="place"/>. A control goes by its place without a building's panel:
    /// one that this moves over the middle does not appear there when its own half is taken.
    /// </summary>
    private bool IsTaken(UiRect place) => place.X + place.Width / 2 < Bounds.Width / 2 ? _needs.LeftTaken : _needs.RightTaken;

    #endregion

    #region The player's layout

    /// <summary>
    /// The file with the player's layout; null until the game starts.
    /// </summary>
    private string? _file;

    /// <summary>
    /// The player's layout; null for the usual one.
    /// </summary>
    private ControlLayout? _layout;

    /// <summary>
    /// What is being changed; null unless the editor is open.
    /// </summary>
    private LayoutEditing? _editing;

    /// <summary>
    /// The editor, over everything else; null unless it is open.
    /// </summary>
    private ControlEditor? _editor;

    /// <summary>
    /// How much of the controls shows.
    /// </summary>
    private float Opacity => _editing?.Opacity ?? OwnLayout?.Opacity ?? 1;

    /// <summary>
    /// The player's layout where it counts: beside the rails of the phone layout.
    /// </summary>
    private ControlLayout? OwnLayout => _needs.Keys is null ? null : _layout;

    /// <summary>
    /// Takes the layout in <paramref name="file"/>, if there is one, and saves there.
    /// </summary>
    public void Use(string file)
    {
        (_file, _layout) = (file, ControlLayoutFile.Read(file));
        ShowOrHide();
    }

    /// <summary>
    /// Closes the editor without keeping the changes.
    /// </summary>
    public void CloseEditor()
    {
        _editor?.Close();
        (_editor, _editing) = (null, null);
        ShowOrHide();
    }

    /// <summary>
    /// Whether the editor can open: in play, and not in build mode, whose plates leave less room than play does.
    /// </summary>
    private bool CanEdit => _file is not null && _editor is null && _needs is { Keys: not null, MenuOpen: false, Building: false };

    /// <summary>
    /// Opens the editor, with the places of plain play: what a building's panel moves for now must not be saved.
    /// </summary>
    private void Edit()
    {
        LetGo();
        if (_collapsed) ToggleCollapsed();
        InterfaceNeeds play = _playNeeds ?? _needs;
        _editing = new LayoutEditing(Room(play, PartKind.Bar), UsualPlaces(play, PartKind.Bar), _layout);
        _editor = new ControlEditor(_editing)
        {
            Frame = Bounds,
            AutoresizingMask = UIViewAutoresizing.FlexibleDimensions,
            Changed = ShowOrHide,
            Done = Save,
            Cancelled = CloseEditor,
        };
        AddSubview(_editor);
        _editor.Refresh();
        ShowOrHide();
    }

    /// <summary>
    /// Keeps the changes and closes the editor; false when they could not be saved.
    /// </summary>
    private bool Save()
    {
        ControlLayout? layout = _editing!.Result();
        if (!ControlLayoutFile.Write(_file!, layout)) return false;

        _layout = layout;
        CloseEditor();
        if (_cursorOn && !Places(PartKind.Bar).ContainsKey(ControlKind.Cursor)) ToggleCursor();
        return true;
    }

    /// <summary>
    /// Where the controls go beside the game's parts of these <paramref name="kinds"/>.
    /// </summary>
    private Dictionary<ControlKind, UiRect> Places(params PartKind[] kinds) => OwnLayout?.Arrange(Room(_needs, kinds)) ?? UsualPlaces(_needs, kinds);

    /// <summary>
    /// Where the controls go without a layout of the player's, beside the parts in <paramref name="needs"/>.
    /// </summary>
    private Dictionary<ControlKind, UiRect> UsualPlaces(InterfaceNeeds needs, params PartKind[] kinds) =>
        UsualLayout.Places(needs, Safe, (float)Bounds.Width, (float)Bounds.Height, HasSideRoom, kinds);

    /// <summary>
    /// The room for the player's controls beside the parts of these <paramref name="kinds"/> in <paramref name="needs"/>.
    /// </summary>
    private ControlRoom Room(InterfaceNeeds needs, params PartKind[] kinds) =>
        new(Safe, [.. GameParts.Places(needs, (float)Bounds.Width, (float)Bounds.Height, kinds)]);

    /// <summary>
    /// The part of the screen that the Dynamic Island, the round corners and the Home indicator leave.
    /// </summary>
    private UiRect Safe
    {
        get
        {
            UIEdgeInsets edges = SafeAreaInsets;
            return new((float)edges.Left, (float)edges.Top, (float)(Bounds.Width - edges.Left - edges.Right), (float)(Bounds.Height - edges.Top - edges.Bottom));
        }
    }

    #endregion
}
