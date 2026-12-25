using Meitou.Game.Host;
using Meitou.Ios.Display;

namespace Meitou.Ios.Touch;

/// <summary>
/// The window's one screen: the game's picture with its gestures and, while the game runs, the controls over it. Main thread.
/// </summary>
internal sealed class PlayController : UIViewController
{
    /// <summary>
    /// The game's picture.
    /// </summary>
    private readonly GameView _picture;

    /// <summary>
    /// How the picture is enlarged.
    /// </summary>
    private readonly Magnifier _magnifier = new();

    /// <summary>
    /// The player's keys.
    /// </summary>
    private readonly PlayerKeys _keys;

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
        _picture = picture;
        _keys = new PlayerKeys(picture.Input, UserConfig.DefaultPath);
        TouchGestures gestures = new(picture.Input, _keys, _magnifier);
        _surface = new TouchSurface(picture, gestures, _magnifier);
        _keyboard = new GameKeyboard(picture.Input) { Closed = () => picture.BecomeFirstResponder() };
        _controls = new TouchControls(_keys)
        {
            Hidden = true,
            RightClick = held => gestures.RightClick = held,
            Magnify = ToggleMagnifier,
            Keyboard = _keyboard.Toggle,
        };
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
        _keys.Use(kenshi);
        _controls.Hidden = false;
    }

    /// <summary>
    /// Takes the controls away: the game has ended.
    /// </summary>
    public void HideControls()
    {
        LetGo();
        _keyboard.Close();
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

    /// <summary>
    /// Enlarges the picture, or shows it whole again.
    /// </summary>
    private void ToggleMagnifier()
    {
        _surface.ToggleMagnifier();
        _controls.ShowMagnified(_magnifier.On);
    }
}
