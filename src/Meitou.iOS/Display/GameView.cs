using CoreAnimation;
using CoreFoundation;
using Meitou.Ios.Input;
using Meitou.Ios.Touch;
using Metal;
using ObjCRuntime;
using SystemLog = CoreFoundation.OSLog;

namespace Meitou.Ios.Display;

/// <summary>
/// The view the game draws into. It tells <see cref="Screen"/> its size and the input its keys, and draws nothing itself. Without Metal it is
/// solid orange.
/// </summary>
public sealed class GameView : UIView
{
    /// <summary>
    /// Where the touches and keys go.
    /// </summary>
    internal PhoneInput Input { get; } = new(PhoneClipboard.Read, PhoneClipboard.Write);

    /// <summary>
    /// The view as the game's display; null when Metal is unavailable.
    /// </summary>
    internal PhoneDisplay? Screen { get; }

    /// <summary>
    /// The room the screen leaves for the game's interface. The phone is held either way round, so both sides count as the wider one.
    /// </summary>
    internal HudRoom Room
    {
        get
        {
            UIEdgeInsets taken = SafeAreaInsets;
            return new HudRoom((float)Bounds.Width, (float)Bounds.Height, (float)Math.Max(taken.Left, taken.Right), (float)taken.Bottom);
        }
    }

    /// <summary>
    /// The phone's GPU, or why there is no Metal, for the log.
    /// </summary>
    public string MetalDescription { get; }

    /// <summary>
    /// Sets Metal up.
    /// </summary>
    public GameView()
    {
        IMTLDevice? device = MTLDevice.SystemDefault;
        IMTLCommandQueue? queue = device?.CreateCommandQueue();

        if (device is null || queue is null)
        {
            MetalDescription = device is null ? "No Metal device" : "Metal gave no command queue";
            ShowFailure(MetalDescription);
            return;
        }

        MetalDescription = "Metal on " + device.Name + ", BC textures supported " + device.SupportsBCTextureCompression;

        CAMetalLayer layer = (CAMetalLayer)Layer;
        layer.Device = device;
        layer.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        layer.FramebufferOnly = true;

        Screen = new PhoneDisplay(layer, device, queue, Input);
    }

    /// <summary>
    /// The layer class UIKit creates for this view.
    /// </summary>
    [Export("layerClass")]
    public static Class GetLayerClass() => new(typeof(CAMetalLayer));

    /// <summary>
    /// UIKit sends a keyboard's keys to the first responder.
    /// </summary>
    public override bool CanBecomeFirstResponder => true;

    /// <summary>
    /// Shows that there is no picture and why, on the screen in orange and in the system log. Main thread. The orange is a view of its own, since the
    /// layer's last picture covers this view's background; the Kenshi files' panel stays above it.
    /// </summary>
    public void ShowFailure(string reason)
    {
        InsertSubview(new UIView(Bounds) { BackgroundColor = UIColor.Orange, AutoresizingMask = UIViewAutoresizing.FlexibleDimensions }, 0);

        using SystemLog log = new("com.tropicalhibi.meitou", "display");
        log.Log(OSLogLevel.Error, reason);
    }

    /// <summary>
    /// Shows a text over the last picture, in the middle of the screen. Main thread.
    /// </summary>
    public void ShowMessage(string text)
    {
        UILabel label = new()
        {
            Text = text,
            Lines = 0,
            Font = UIFont.PreferredBody!,
            TextColor = UIColor.White,
            TextAlignment = UITextAlignment.Center,
            BackgroundColor = UIColor.Black.ColorWithAlpha(0.8f),
            TranslatesAutoresizingMaskIntoConstraints = false,
        };
        AddSubview(label);

        NSLayoutConstraint.ActivateConstraints(
        [
            label.CenterXAnchor.ConstraintEqualTo(CenterXAnchor),
            label.CenterYAnchor.ConstraintEqualTo(CenterYAnchor),
            label.WidthAnchor.ConstraintLessThanOrEqualTo(SafeAreaLayoutGuide.WidthAnchor),
            label.HeightAnchor.ConstraintLessThanOrEqualTo(SafeAreaLayoutGuide.HeightAnchor),
        ]);
    }

    /// <summary>
    /// Keeps the drawables at the screen's own resolution; a Metal layer does not follow its view's size by itself.
    /// </summary>
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        nfloat scale = TraitCollection.DisplayScale;

        if (Screen is null || Bounds.IsEmpty || scale <= 0) return;

        ContentScaleFactor = scale;
        Screen.PostSize(Bounds.Size, scale);
    }

    /// <inheritdoc/>
    public override void PressesBegan(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        if (!PostKeys(presses, down: true)) base.PressesBegan(presses, evt);
    }

    /// <inheritdoc/>
    public override void PressesEnded(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        if (!PostKeys(presses, down: false)) base.PressesEnded(presses, evt);
    }

    /// <inheritdoc/>
    public override void PressesCancelled(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        if (!PostKeys(presses, down: false)) base.PressesCancelled(presses, evt);
    }

    /// <summary>
    /// Posts the keys that went down or up; false when none of them is one the game knows.
    /// </summary>
    private bool PostKeys(NSSet<UIPress> presses, bool down)
    {
        bool any = false;
        foreach (UIPress press in presses)
        {
            if (press.Key is not { } key) continue;

            if (KeyboardKeys.Map(key.KeyCode) is { } mapped)
            {
                any = true;
                if (down) Input.PressKey(mapped);
                else Input.ReleaseKey(mapped);
            }

            if (down) Input.TypeText(KeyboardKeys.Text(key));
        }

        return any;
    }
}
