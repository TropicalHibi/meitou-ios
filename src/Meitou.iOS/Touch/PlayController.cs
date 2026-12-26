using System.Numerics;
using CoreGraphics;
using Meitou.Data.Ui;
using Meitou.Game.Host;
using Meitou.Game.Ui;
using Meitou.Ios.Display;

namespace Meitou.Ios.Touch;

/// <summary>
/// The window's one screen: the game's picture with its gestures and, while the game runs, the controls over it. Main thread.
/// </summary>
internal sealed class PlayController : UIViewController
{
    /// <summary>
    /// How the picture is enlarged.
    /// </summary>
    private readonly Magnifier _magnifier = new();

    /// <summary>
    /// The player's keys.
    /// </summary>
    private readonly PlayerKeys _keys;

    /// <summary>
    /// What the fingers do.
    /// </summary>
    private readonly TouchGestures _gestures;

    /// <summary>
    /// The keys that the game draws in its picture.
    /// </summary>
    private readonly ScreenKeys _screenKeys;

    /// <summary>
    /// The cursor pad.
    /// </summary>
    private readonly CursorPad _pad;

    /// <summary>
    /// What the game's interface needs.
    /// </summary>
    private InterfaceNeeds _needs;

    /// <summary>
    /// Where a finger tapped last, in the picture.
    /// </summary>
    private Vector2 _tap;

    /// <summary>
    /// The tap that began the typing: a text field the game has not placed is there.
    /// </summary>
    private Vector2 _fieldTap;

    /// <summary>
    /// How much of the screen's height iOS's keyboard takes.
    /// </summary>
    private float _keyboardHeight;

    /// <summary>
    /// The picture's place on the screen.
    /// </summary>
    private readonly TouchSurface _surface;

    /// <summary>
    /// The stick and buttons.
    /// </summary>
    private readonly TouchControls _controls;

    /// <summary>
    /// iOS's keyboard for the game.
    /// </summary>
    private readonly GameKeyboard _keyboard;

    /// <summary>
    /// Puts <paramref name="picture"/> on the screen, with its gestures and without the controls.
    /// </summary>
    public PlayController(GameView picture)
    {
        _keys = new PlayerKeys(picture.Input);
        TouchGestures gestures = _gestures = new(picture.Input, _keys, _magnifier) { Tapped = OnTap };
        CursorPad pad = _pad = new(picture.Input, _keys);
        KeyHolds holds = new(_keys);
        _screenKeys = new ScreenKeys(holds);
        _surface = new TouchSurface(picture, gestures, _screenKeys, _magnifier);
        _keyboard = new GameKeyboard(picture.Input) { Closed = () => picture.BecomeFirstResponder() };
        _controls = new TouchControls(_keys, holds, pad)
        {
            Hidden = true,
            RightClick = held => gestures.RightClick = pad.RightClick = held,
            Magnify = ToggleMagnifier,
            Keyboard = _keyboard.Toggle,
        };

        picture.Input.NeedsChanged += needs => BeginInvokeOnMainThread(() => ShowNeeds(needs));
        UIKeyboard.Notifications.ObserveWillChangeFrame((_, change) => ShowKeyboard(change.FrameEnd));
        UIKeyboard.Notifications.ObserveWillHide((_, _) => ShowKeyboard(CGRect.Empty));
    }

    /// <summary>
    /// iOS's own swipes from the edges need a second swipe, so that they do not interrupt the game.
    /// </summary>
    public override UIRectEdge PreferredScreenEdgesDeferringSystemGestures => UIRectEdge.All;

    /// <summary>
    /// The game fills the screen.
    /// </summary>
    public override bool PrefersStatusBarHidden() => true;

    /// <inheritdoc/>
    public override void LoadView()
    {
        View = _surface;
        _surface.AddSubview(_keyboard);

        _controls.TranslatesAutoresizingMaskIntoConstraints = false;
        _surface.AddSubview(_controls);
        NSLayoutConstraint.ActivateConstraints(
        [
            _controls.TopAnchor.ConstraintEqualTo(_surface.TopAnchor),
            _controls.BottomAnchor.ConstraintEqualTo(_surface.BottomAnchor),
            _controls.LeadingAnchor.ConstraintEqualTo(_surface.LeadingAnchor),
            _controls.TrailingAnchor.ConstraintEqualTo(_surface.TrailingAnchor),
        ]);
    }

    /// <summary>
    /// Shows the controls: the game started with the Kenshi files in <paramref name="kenshi"/>, whose keys they press.
    /// </summary>
    public void ShowControls(string kenshi)
    {
        _keys.Use(kenshi, UserConfig.DefaultPath);
        _controls.Use(Path.Combine(Path.GetDirectoryName(UserConfig.DefaultPath)!, ControlLayoutFile.Name));
        _controls.Hidden = false;
    }

    /// <summary>
    /// Takes the controls away: the game has ended.
    /// </summary>
    public void HideControls()
    {
        LetGo();
        _keyboard.Close();
        _controls.CloseEditor();
        _controls.Hidden = true;
        if (_magnifier.On) ToggleMagnifier();
    }

    /// <summary>
    /// Lets go of everything that is held: something covers the app, or it is about to leave.
    /// </summary>
    public void LetGo()
    {
        _surface.LetGo();
        _controls.LetGo();
    }

    #region Menus and typing

    /// <summary>
    /// Half the height of a text field that only the tap on it has placed.
    /// </summary>
    private const float HalfField = 16;

    /// <summary>
    /// A menu opened or closed, or a text field was entered or left. The keyboard opens with the field; when the player closes it, it stays closed.
    /// </summary>
    private void ShowNeeds(InterfaceNeeds needs)
    {
        InterfaceNeeds before = _needs;
        bool typed = before.Typing;
        _needs = needs;
        _gestures.InMenu = needs.MenuOpen;
        _screenKeys.Show(needs.Keys ?? []);
        _controls.Show(needs);

        // Without room at the side a menu or a window has no button that shows the picture whole again.
        if ((needs.MenuOpen || needs.RightTaken) && _magnifier.On && !_controls.HasSideRoom) ToggleMagnifier();

        if (needs.Typing && !typed) _fieldTap = _tap;
        if (needs.Typing && (!typed || Tapped(needs.Field) && !Tapped(before.Field))) _keyboard.Show();
        else if (!needs.Typing && typed) _keyboard.Close();
        Lift();
    }

    /// <summary>
    /// A finger tapped the picture. The field that is typed in brings the keyboard back.
    /// </summary>
    private void OnTap(Vector2 at)
    {
        _tap = at;
        if (_needs.Typing && (_needs.Field is null ? Math.Abs(at.Y - _fieldTap.Y) <= HalfField : Tapped(_needs.Field))) _keyboard.Show();
    }

    /// <summary>
    /// Whether the last tap was on <paramref name="field"/>.
    /// </summary>
    private bool Tapped(UiRect? field) =>
        field?.Contains(_tap.X / (float)_surface.Bounds.Width, _tap.Y / (float)_surface.Bounds.Height) == true;

    /// <summary>
    /// iOS's keyboard comes, goes or changes: <paramref name="frame"/> is what it covers of the screen.
    /// </summary>
    private void ShowKeyboard(CGRect frame)
    {
        CGRect covered = CGRect.Intersect(_surface.ConvertRectFromView(frame, null), _surface.Bounds);
        _keyboardHeight = covered.IsEmpty ? 0 : (float)covered.Height;
        Lift();
    }

    /// <summary>
    /// Moves the picture up as far as the text field shows over the keyboard.
    /// </summary>
    private void Lift()
    {
        float bottom = _needs.Field is { } field ? (field.Y + field.Height) * (float)_surface.Bounds.Height : _fieldTap.Y + HalfField;
        _surface.LiftOver(bottom, _needs.Typing ? _keyboardHeight : 0);
    }

    #endregion

    /// <summary>
    /// Enlarges the picture, or shows it whole again.
    /// </summary>
    private void ToggleMagnifier()
    {
        _surface.ToggleMagnifier();
        Lift();
        _pad.Magnification = _magnifier.Scale;
        _controls.ShowMagnified(_magnifier.On);
    }
}
