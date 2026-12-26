using System.Numerics;
using Meitou.Game.Host.Input;
using Meitou.Ios.Input;

namespace Meitou.Ios.Touch;

/// <summary>
/// A pad that moves a drawn pointer as a laptop's does, for what a fingertip covers; a tap on it clicks where the pointer is. After KenshiDroid's cursor
/// stick by udarmolota (GPL-3.0, https://github.com/udarmolota/KenshiDroid). Main thread; positions are points, times seconds of any clock.
/// </summary>
internal sealed class CursorPad(PhoneInput input, PlayerKeys keys)
{
    /// <summary>
    /// How far the pointer goes on the screen for each point of the finger's way.
    /// </summary>
    private const float Speed = 2;

    /// <summary>
    /// How far a finger may slip in a tap.
    /// </summary>
    private const float Slip = 6;

    /// <summary>
    /// The longest tap.
    /// </summary>
    private const double TapTime = 0.25;

    /// <summary>
    /// Where the finger was last; null while there is none.
    /// </summary>
    private Vector2? _last;

    /// <summary>
    /// When the finger came down.
    /// </summary>
    private double _startTime;

    /// <summary>
    /// The finger went too far for a tap: it moves the pointer.
    /// </summary>
    private bool _moving;

    /// <summary>
    /// The on-screen Right click button is held: a tap is the right button.
    /// </summary>
    public bool RightClick { get; set; }

    /// <summary>
    /// The screen's size, which the pointer stays inside.
    /// </summary>
    public Vector2 Screen { get; set; }

    /// <summary>
    /// How many times larger than the screen the picture is shown.
    /// </summary>
    public float Magnification { get; set; } = 1;

    /// <summary>
    /// The pad was switched on: the pointer shows where it is.
    /// </summary>
    public void Show() => input.MoveCursor(Vector2.Zero, Screen);

    /// <summary>
    /// The pad was switched off.
    /// </summary>
    public void Hide()
    {
        Cancel();
        input.HideCursor();
    }

    /// <summary>
    /// A finger came down on the pad.
    /// </summary>
    public void Begin(Vector2 at, double time) => (_last, _startTime, _moving) = (at, time, false);

    /// <summary>
    /// The finger moved, and the pointer with it once it is no tap.
    /// </summary>
    public void Move(Vector2 at)
    {
        if (_last is not { } from) return;
        if (!_moving && Vector2.Distance(from, at) <= Slip) return;

        // The slip itself does not count, or the pointer would jump.
        if (_moving) input.MoveCursor((at - from) * Speed / Magnification, Screen);
        (_last, _moving) = (at, true);
    }

    /// <summary>
    /// The finger lifted: a short touch that stayed in place clicks.
    /// </summary>
    public void End(double time)
    {
        if (_last is not null && !_moving && time - _startTime <= TapTime)
            input.Click(keys.Mouse(RightClick ? InputAction.Command : InputAction.Select));

        Cancel();
    }

    /// <summary>
    /// The touch was taken away: nothing is clicked.
    /// </summary>
    public void Cancel() => _last = null;
}
