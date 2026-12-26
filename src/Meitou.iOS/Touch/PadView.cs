using System.Numerics;
using CoreGraphics;

namespace Meitou.Ios.Touch;

/// <summary>
/// The square on the screen that gives a finger to the <see cref="CursorPad"/>, in the camera stick's place. Main thread.
/// </summary>
internal sealed class PadView : UIView
{
    /// <summary>
    /// What the finger does.
    /// </summary>
    private readonly CursorPad _pad;

    /// <summary>
    /// Builds the square.
    /// </summary>
    public PadView(CursorPad pad)
    {
        _pad = pad;
        BackgroundColor = UIColor.Black.ColorWithAlpha(0.35f);
        Layer.CornerRadius = 16;
        Layer.BorderWidth = 1;
        Layer.BorderColor = UIColor.White.ColorWithAlpha(0.35f).CGColor;
    }

    /// <inheritdoc/>
    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        if (touches.AnyObject is UITouch touch) _pad.Begin(At(touch), touch.Timestamp);
    }

    /// <inheritdoc/>
    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
        if (touches.AnyObject is UITouch touch) _pad.Move(At(touch));
    }

    /// <inheritdoc/>
    public override void TouchesEnded(NSSet touches, UIEvent? evt)
    {
        if (touches.AnyObject is UITouch touch) _pad.End(touch.Timestamp);
    }

    /// <inheritdoc/>
    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => _pad.Cancel();

    /// <summary>
    /// Where a finger is on the pad.
    /// </summary>
    private Vector2 At(UITouch touch)
    {
        CGPoint at = touch.LocationInView(this);
        return new Vector2((float)at.X, (float)at.Y);
    }
}
