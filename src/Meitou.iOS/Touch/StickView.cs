using System.Numerics;
using CoreGraphics;

namespace Meitou.Ios.Touch;

/// <summary>
/// The camera stick: a round pad whose knob follows a finger and goes back to the middle when it lifts. Main thread.
/// </summary>
internal sealed class StickView : UIView
{
    /// <summary>
    /// The pad's width and height, in points.
    /// </summary>
    private const float Side = ControlSizes.Stick;

    /// <summary>
    /// The knob's width and height, in points.
    /// </summary>
    private const float KnobSide = 48;

    /// <summary>
    /// How far the knob goes from the middle, in points.
    /// </summary>
    private const float Reach = (Side - KnobSide) / 2;

    /// <summary>
    /// What follows the finger.
    /// </summary>
    private readonly UIView _knob = new(new CGRect((Side - KnobSide) / 2, (Side - KnobSide) / 2, KnobSide, KnobSide))
    {
        BackgroundColor = UIColor.White.ColorWithAlpha(0.5f),
        UserInteractionEnabled = false,
    };

    /// <summary>
    /// A finger holds the stick. Once it was let go, the rest of that finger's way does nothing.
    /// </summary>
    private bool _held;

    /// <summary>
    /// Builds the pad.
    /// </summary>
    public StickView()
    {
        BackgroundColor = UIColor.Black.ColorWithAlpha(0.35f);
        Layer.CornerRadius = Side / 2;
        Layer.BorderWidth = 1;
        Layer.BorderColor = UIColor.White.ColorWithAlpha(0.35f).CGColor;
        _knob.Layer.CornerRadius = KnobSide / 2;
        AddSubview(_knob);
    }

    /// <summary>
    /// Called with how far the stick is pushed: right and down are positive, 1 is its whole way.
    /// </summary>
    public Action<Vector2>? Pushed { get; set; }

    /// <summary>
    /// Lets go of the stick.
    /// </summary>
    public void LetGo()
    {
        _held = false;
        Push(Vector2.Zero);
    }

    /// <inheritdoc/>
    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        _held = true;
        Follow(touches);
    }

    /// <inheritdoc/>
    public override void TouchesMoved(NSSet touches, UIEvent? evt) => Follow(touches);

    /// <inheritdoc/>
    public override void TouchesEnded(NSSet touches, UIEvent? evt) => LetGo();

    /// <inheritdoc/>
    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => LetGo();

    /// <summary>
    /// Pushes the stick to the finger. The view takes one finger only, as any view does by default.
    /// </summary>
    private void Follow(NSSet touches)
    {
        if (!_held || touches.AnyObject is not UITouch touch) return;

        CGPoint at = touch.LocationInView(this);
        Vector2 push = new Vector2((float)at.X - Side / 2, (float)at.Y - Side / 2) / Reach;
        Push(push.Length() > 1 ? Vector2.Normalize(push) : push);
    }

    /// <summary>
    /// Moves the knob and tells the listener.
    /// </summary>
    private void Push(Vector2 push)
    {
        _knob.Center = new CGPoint(Side / 2 + push.X * Reach, Side / 2 + push.Y * Reach);
        Pushed?.Invoke(push);
    }
}
