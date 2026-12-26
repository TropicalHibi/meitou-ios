using System.Numerics;
using Meitou.Game.Host.Input;
using Meitou.Ios.Input;
using SilkButton = Silk.NET.Input.MouseButton;

namespace Meitou.Ios.Touch;

/// <summary>
/// Turns fingers on the picture into the mouse the game knows. One finger: a tap clicks, a drag holds the left button, and a long press holds the right
/// button until the finger lifts. In a menu a drag up or down scrolls, and one to the side still holds the left button, for sliders. Two fingers never
/// click: a pinch turns the wheel, and a drag turns the camera, in a menu holds the left button or, magnified, moves the picture.
/// The gestures and their times follow KenshiDroid by udarmolota (GPL-3.0, https://github.com/udarmolota/KenshiDroid). Main thread; positions are points
/// on the screen, times seconds of any clock.
/// </summary>
internal sealed class TouchGestures(PhoneInput input, PlayerKeys keys, Magnifier magnifier)
{
    /// <summary>
    /// How long a finger rests before it is the right button.
    /// </summary>
    private const double LongPress = 0.35;

    /// <summary>
    /// The least time a long press holds the right button. The game opens an order menu after up to 0.25 s, and takes an earlier release for a quick
    /// right click, which can be an attack.
    /// </summary>
    private static readonly TimeSpan LeastHold = TimeSpan.FromSeconds(0.3);

    /// <summary>
    /// How far one finger moves before it drags.
    /// </summary>
    private const float DragStart = 10;

    /// <summary>
    /// How far the middle between two fingers moves before they drag.
    /// </summary>
    private const float TurnStart = 8;

    /// <summary>
    /// How much the distance between two fingers changes before they pinch.
    /// </summary>
    private const float PinchStart = 16;

    /// <summary>
    /// How many times more that distance has to change than their middle moves for a pinch: 2 when one finger rests, and little in a drag whose fingers are
    /// not equally fast.
    /// </summary>
    private const float PinchShare = 1.4f;

    /// <summary>
    /// The change of that distance for one notch of the wheel. The game's lists take whole notches only.
    /// </summary>
    private const float Notch = 1.12f;

    /// <summary>
    /// How far a finger moves in a menu for one notch of the wheel: a list goes on by one row or a little more.
    /// </summary>
    private const float ScrollStep = 32;

    /// <summary>
    /// What the fingers are doing.
    /// </summary>
    private enum Gesture
    {
        /// <summary>
        /// Nothing: no finger is down.
        /// </summary>
        None,

        /// <summary>
        /// One finger is down, and nothing was sent yet.
        /// </summary>
        Deciding,

        /// <summary>
        /// One finger holds a button and has not moved since.
        /// </summary>
        Holding,

        /// <summary>
        /// One finger holds a button and moves the pointer.
        /// </summary>
        Dragging,

        /// <summary>
        /// One finger scrolls a menu.
        /// </summary>
        Scrolling,

        /// <summary>
        /// Two fingers drag a menu, such as a map, whichever way they go.
        /// </summary>
        DraggingTwo,

        /// <summary>
        /// Two fingers are down, and nothing was sent yet.
        /// </summary>
        DecidingTwo,

        /// <summary>
        /// Two fingers turn the wheel.
        /// </summary>
        Pinching,

        /// <summary>
        /// Two fingers turn the camera.
        /// </summary>
        Turning,

        /// <summary>
        /// Two fingers move the magnified picture.
        /// </summary>
        MovingPicture,

        /// <summary>
        /// The gesture is over, but a finger of it is still down.
        /// </summary>
        Spent,
    }

    /// <summary>
    /// The fingers that take part, and where each is.
    /// </summary>
    private readonly Dictionary<nint, Vector2> _fingers = [];

    /// <summary>
    /// What the fingers are doing.
    /// </summary>
    private Gesture _gesture;

    /// <summary>
    /// See <see cref="InMenu"/>.
    /// </summary>
    private bool _inMenu;

    /// <summary>
    /// Where the gesture began: the finger, or the middle between the two.
    /// </summary>
    private Vector2 _start;

    /// <summary>
    /// When the one finger came down.
    /// </summary>
    private double _startTime;

    /// <summary>
    /// The one finger clicks with the right button (<see cref="RightClick"/> when it came down).
    /// </summary>
    private bool _right;

    /// <summary>
    /// The mouse button the one finger holds.
    /// </summary>
    private SilkButton? _button;

    /// <summary>
    /// A long press pressed it: it stays held for <see cref="LeastHold"/>.
    /// </summary>
    private bool _long;

    /// <summary>
    /// Where the middle between the two fingers was last.
    /// </summary>
    private Vector2 _middle;

    /// <summary>
    /// The distance between the two fingers at the last notch.
    /// </summary>
    private float _spread;

    /// <summary>
    /// The on-screen Right click button is held: a finger that comes down now is the right button.
    /// </summary>
    public bool RightClick { get; set; }

    /// <summary>
    /// A menu is open: there is no world, so a finger that moves up or down scrolls.
    /// </summary>
    public bool InMenu
    {
        get => _inMenu;
        set
        {
            // The rest of a scroll would zoom the camera.
            if (_inMenu && !value && _gesture == Gesture.Scrolling) _gesture = Gesture.Spent;
            _inMenu = value;
        }
    }

    /// <summary>
    /// Called with the place in the picture where a finger tapped.
    /// </summary>
    public Action<Vector2>? Tapped { get; set; }

    /// <summary>
    /// Called when two fingers moved the magnified picture.
    /// </summary>
    public Action? PictureMoved { get; set; }

    /// <summary>
    /// When <see cref="Elapsed"/> has to be called next; null while nothing waits.
    /// </summary>
    public double? NextTime => _gesture == Gesture.Deciding ? _startTime + LongPress : null;

    #region Fingers

    /// <summary>
    /// A finger came down. A second one makes the gesture one of two fingers, unless the first already holds a button; any other is left out.
    /// </summary>
    public void Begin(nint finger, Vector2 at, double time)
    {
        Elapsed(time);

        if (_gesture == Gesture.None)
        {
            _fingers.Add(finger, at);
            (_gesture, _start, _startTime, _right) = (Gesture.Deciding, at, time, RightClick);
        }
        else if (_gesture == Gesture.Deciding)
        {
            _fingers.Add(finger, at);
            _gesture = Gesture.DecidingTwo;
            (_start, _spread) = Pair();
        }
    }

    /// <summary>
    /// Fingers moved. Those that moved at once are taken together: one after the other, a drag of two would first look like a pinch.
    /// </summary>
    public void Move(IEnumerable<(nint Finger, Vector2 At)> moves, double time)
    {
        Elapsed(time);
        bool moved = false;
        foreach ((nint finger, Vector2 at) in moves)
        {
            if (!_fingers.ContainsKey(finger)) continue;

            _fingers[finger] = at;
            moved = true;
        }

        if (moved) Follow();
    }

    /// <summary>
    /// Goes on with the gesture where the fingers are now.
    /// </summary>
    private void Follow()
    {
        if (_gesture is Gesture.Deciding or Gesture.Holding && Vector2.Distance(_start, _fingers.Values.First()) >= DragStart) StartDrag();
        else if (_gesture == Gesture.DecidingTwo) DecideTwo();

        switch (_gesture)
        {
            case Gesture.Dragging:
                input.MovePointerTo(magnifier.ToPicture(_fingers.Values.First()));
                break;
            case Gesture.Scrolling:
                Scroll();
                break;
            case Gesture.Pinching:
                Pinch();
                break;
            case Gesture.Turning or Gesture.MovingPicture or Gesture.DraggingTwo:
                MoveTwo();
                break;
        }
    }

    /// <summary>
    /// A finger lifted.
    /// </summary>
    public void End(nint finger, double time)
    {
        Elapsed(time);
        if (!_fingers.Remove(finger)) return;

        if (_gesture == Gesture.Deciding) Tap();
        else if (_gesture == Gesture.Turning) keys.Release(InputAction.Orbit);
        else ReleaseButton();

        _gesture = _fingers.Count == 0 ? Gesture.None : Gesture.Spent;
    }

    /// <summary>
    /// The touches were taken away (a call, an edge swipe): what is held is let go, and nothing is clicked. A long press still lasts
    /// <see cref="LeastHold"/>, or it would be a quick order: at worst an order menu stays open.
    /// </summary>
    public void Cancel()
    {
        if (_gesture == Gesture.Turning) keys.Release(InputAction.Orbit);
        ReleaseButton();

        _fingers.Clear();
        _gesture = Gesture.None;
    }

    /// <summary>
    /// Time passed: a finger that rests becomes the right button.
    /// </summary>
    public void Elapsed(double time)
    {
        if (NextTime is not { } due || time < due) return;

        (_right, _long) = (true, true);
        PressButton();
        _gesture = Gesture.Holding;
    }

    #endregion

    #region One finger

    /// <summary>
    /// The mouse button the finger stands for.
    /// </summary>
    private SilkButton Button() => keys.Mouse(_right ? InputAction.Command : InputAction.Select);

    /// <summary>
    /// The finger moved far enough to drag. The press goes where the finger came down, or it would miss a small thing, and the pointer follows from the
    /// next frame on.
    /// </summary>
    private void StartDrag()
    {
        if (_gesture == Gesture.Deciding)
        {
            Vector2 way = _fingers.Values.First() - _start;
            if (InMenu && Math.Abs(way.Y) > Math.Abs(way.X))
            {
                input.PlacePointer(magnifier.ToPicture(_start));
                _gesture = Gesture.Scrolling;
                return;
            }

            PressButton();
        }

        _gesture = Gesture.Dragging;
    }

    /// <summary>
    /// Turns the wheel by whole notches, the list following the finger.
    /// </summary>
    private void Scroll()
    {
        int notches = (int)((_fingers.Values.First().Y - _start.Y) / ScrollStep);
        _start.Y += notches * ScrollStep;
        for (int i = 0; i < Math.Abs(notches); i++) input.Scroll(Math.Sign(notches));
    }

    /// <summary>
    /// Clicks where the finger came down.
    /// </summary>
    private void Tap()
    {
        Vector2 at = magnifier.ToPicture(_start);
        input.Tap(at, Button());
        Tapped?.Invoke(at);
    }

    /// <summary>
    /// Holds the finger's button where the finger came down.
    /// </summary>
    private void PressButton()
    {
        _button = Button();
        input.PlacePointer(magnifier.ToPicture(_start));
        input.PressButton(_button.Value);
        input.NextFrame();
    }

    /// <summary>
    /// Lets go of the finger's button, if it holds one.
    /// </summary>
    private void ReleaseButton()
    {
        if (_button is { } button)
        {
            if (_long) input.Hold(LeastHold);
            input.ReleaseButton(button);
        }

        (_button, _long) = (null, false);
    }

    #endregion

    #region Two fingers

    /// <summary>
    /// The middle between the two fingers and their distance.
    /// </summary>
    private (Vector2 Middle, float Spread) Pair()
    {
        Vector2[] at = [.. _fingers.Values];
        return ((at[0] + at[1]) / 2, Math.Max(Vector2.Distance(at[0], at[1]), 1));
    }

    /// <summary>
    /// Decides between a pinch and a drag by what changed more, once either is clear. It stays decided until the fingers lift, so that a pinch does not
    /// turn the camera too.
    /// </summary>
    private void DecideTwo()
    {
        (Vector2 middle, float spread) = Pair();
        float moved = Vector2.Distance(middle, _start), pinched = Math.Abs(spread - _spread);
        if (moved < TurnStart && pinched < PinchStart) return;

        _middle = middle;
        if (pinched >= moved * PinchShare)
        {
            _gesture = Gesture.Pinching;
        }
        else if (magnifier.On)
        {
            _gesture = Gesture.MovingPicture;
        }
        else if (InMenu)
        {
            _gesture = Gesture.DraggingTwo;
            PressButton();
        }
        else
        {
            _gesture = Gesture.Turning;
            input.PlacePointer(magnifier.ToPicture(_start));
            keys.Press(InputAction.Orbit, mouseFirst: true);
        }
    }

    /// <summary>
    /// Turns the wheel by whole notches, at the fingers.
    /// </summary>
    private void Pinch()
    {
        (Vector2 middle, float spread) = Pair();
        int notches = (int)(Math.Log(spread / _spread) / Math.Log(Notch));
        if (notches == 0) return;

        _spread *= MathF.Pow(Notch, notches);
        input.PlacePointer(magnifier.ToPicture(middle));
        for (int i = 0; i < Math.Abs(notches); i++) input.Scroll(Math.Sign(notches));
    }

    /// <summary>
    /// Turns the camera or moves the picture by the way the fingers went. The game holds the pointer in place while the camera turns, so only the way
    /// counts.
    /// </summary>
    private void MoveTwo()
    {
        Vector2 middle = Pair().Middle, way = middle - _middle;
        _middle = middle;
        if (_gesture is Gesture.Turning or Gesture.DraggingTwo)
        {
            input.MovePointer(way);
            return;
        }

        magnifier.Move(way);
        PictureMoved?.Invoke();
    }

    #endregion
}
