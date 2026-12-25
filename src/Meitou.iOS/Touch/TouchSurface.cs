using System.Numerics;
using CoreGraphics;
using Meitou.Ios.Display;

namespace Meitou.Ios.Touch;

/// <summary>
/// The whole screen: it holds the game's picture, enlarges it for <see cref="Magnifier"/> and gives the fingers on it to <see cref="ScreenKeys"/> where
/// the picture shows a key, else to <see cref="TouchGestures"/>. It takes the touches itself because it stays where it is while the picture moves. Main thread.
/// </summary>
internal sealed class TouchSurface : UIView
{
    /// <summary>
    /// The game's picture.
    /// </summary>
    private readonly GameView _picture;

    /// <summary>
    /// What the fingers do.
    /// </summary>
    private readonly TouchGestures _gestures;

    /// <summary>
    /// The keys drawn in the picture.
    /// </summary>
    private readonly ScreenKeys _keys;

    /// <summary>
    /// How the picture is enlarged.
    /// </summary>
    private readonly Magnifier _magnifier;

    /// <summary>
    /// Wakes the gestures when a finger has rested long enough; null while nothing waits.
    /// </summary>
    private NSTimer? _timer;

    /// <summary>
    /// Puts <paramref name="picture"/> on the screen.
    /// </summary>
    public TouchSurface(GameView picture, TouchGestures gestures, ScreenKeys keys, Magnifier magnifier)
    {
        (_picture, _gestures, _keys, _magnifier) = (picture, gestures, keys, magnifier);
        BackgroundColor = UIColor.Black;
        MultipleTouchEnabled = true;
        AddSubview(picture);
        gestures.PictureMoved = ShowPicture;
    }

    /// <summary>
    /// Shows the picture whole or enlarged.
    /// </summary>
    public void ToggleMagnifier()
    {
        LetGo();
        _magnifier.Toggle();
        ShowPicture();
    }

    /// <summary>
    /// Moves the picture up as far as a field that ends at <paramref name="fieldBottom"/> shows over a keyboard <paramref name="keyboard"/> high.
    /// </summary>
    public void LiftOver(float fieldBottom, float keyboard)
    {
        _magnifier.LiftOver(fieldBottom, keyboard);
        ShowPicture();
    }

    /// <summary>
    /// Lets go of what the fingers hold.
    /// </summary>
    public void LetGo()
    {
        _gestures.Cancel();
        _keys.LetGo();
        Wait();
    }

    /// <summary>
    /// Touches on the picture are this view's; other views over it keep theirs.
    /// </summary>
    public override UIView? HitTest(CGPoint point, UIEvent? uievent) =>
        base.HitTest(point, uievent) is { } hit ? hit.IsDescendantOfView(_picture) ? this : hit : null;

    /// <summary>
    /// The picture always has the screen's own size: only its transform makes it larger, so the game draws no more pixels.
    /// </summary>
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        _magnifier.Resize(new Vector2((float)Bounds.Width, (float)Bounds.Height));
        _picture.Bounds = new CGRect(CGPoint.Empty, Bounds.Size);
        ShowPicture();
    }

    #region Touches

    /// <inheritdoc/>
    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        foreach (UITouch touch in touches.ToArray<UITouch>())
        {
            Vector2 at = At(touch), size = new((float)Bounds.Width, (float)Bounds.Height);
            if (!_keys.Begin(touch.Handle, _magnifier.ToPicture(at) / size)) _gestures.Begin(touch.Handle, at, touch.Timestamp);
        }

        Wait();
    }

    /// <inheritdoc/>
    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
        UITouch[] moved = touches.ToArray<UITouch>();
        _gestures.Move(moved.Select(touch => ((nint)touch.Handle, At(touch))), moved.Max(touch => touch.Timestamp));
        Wait();
    }

    /// <inheritdoc/>
    public override void TouchesEnded(NSSet touches, UIEvent? evt)
    {
        foreach (UITouch touch in touches.ToArray<UITouch>())
        {
            if (!_keys.End(touch.Handle)) _gestures.End(touch.Handle, touch.Timestamp);
        }

        Wait();
    }

    /// <inheritdoc/>
    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => LetGo();

    /// <summary>
    /// Where a finger is on the screen.
    /// </summary>
    private Vector2 At(UITouch touch)
    {
        CGPoint at = touch.LocationInView(this);
        return new Vector2((float)at.X, (float)at.Y);
    }

    /// <summary>
    /// Sets the timer for what the gestures wait for. Touches carry the time since the phone started, and so does the timer's clock.
    /// </summary>
    private void Wait()
    {
        _timer?.Invalidate();
        _timer = null;
        if (_gestures.NextTime is not { } next) return;

        double wait = Math.Max(next - NSProcessInfo.ProcessInfo.SystemUptime, 0);
        _timer = NSTimer.CreateTimer(wait, _ =>
        {
            _gestures.Elapsed(NSProcessInfo.ProcessInfo.SystemUptime);
            Wait();
        });
        NSRunLoop.Main.AddTimer(_timer, NSRunLoopMode.Common);
    }

    #endregion

    /// <summary>
    /// Moves and enlarges the picture as the magnifier says.
    /// </summary>
    private void ShowPicture()
    {
        _picture.Center = new CGPoint(_magnifier.Middle.X, _magnifier.Middle.Y);
        _picture.Transform = CGAffineTransform.MakeScale(_magnifier.Scale, _magnifier.Scale);
    }
}
