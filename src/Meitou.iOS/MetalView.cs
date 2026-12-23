using CoreAnimation;
using CoreFoundation;
using CoreGraphics;
using Metal;
using ObjCRuntime;
using SystemLog = CoreFoundation.OSLog;

namespace Meitou.Ios;

/// <summary>
/// A view backed by a <see cref="CAMetalLayer"/> and drawn once per display refresh. Without Metal it stays solid orange,
/// whatever the checks found.
/// </summary>
public sealed class MetalView : UIView
{
    /// <summary>
    /// Clears the layer; null when Metal is unavailable.
    /// </summary>
    private readonly ClearRenderer? _renderer;

    /// <summary>
    /// Calls the renderer each display refresh; null when Metal is unavailable.
    /// </summary>
    private readonly CADisplayLink? _displayLink;

    /// <summary>
    /// The phone's GPU, or why there is no Metal, for the log.
    /// </summary>
    public string MetalDescription { get; }

    /// <summary>
    /// Sets Metal up, paused until <see cref="SetDrawing"/>.
    /// </summary>
    public MetalView()
    {
        IMTLDevice? device = MTLDevice.SystemDefault;
        IMTLCommandQueue? queue = device?.CreateCommandQueue();

        if (device is null || queue is null)
        {
            BackgroundColor = UIColor.Orange;
            MetalDescription = device is null ? "No Metal device" : "Metal gave no command queue";
            LogError(MetalDescription);
            return;
        }

        MetalDescription = "Metal on " + device.Name + ", BC textures supported " + device.SupportsBCTextureCompression;

        CAMetalLayer layer = (CAMetalLayer)Layer;
        layer.Device = device;
        layer.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        layer.FramebufferOnly = true;

        _renderer = new ClearRenderer(layer, queue);
        _displayLink = CADisplayLink.Create(DrawFrame);
        _displayLink.Paused = true;
        _displayLink.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
    }

    /// <summary>
    /// The layer class UIKit creates for this view.
    /// </summary>
    [Export("layerClass")]
    public static Class GetLayerClass() => new(typeof(CAMetalLayer));

    /// <summary>
    /// Starts or pauses drawing.
    /// </summary>
    public void SetDrawing(bool drawing)
    {
        if (_displayLink is not null) _displayLink.Paused = !drawing;
    }

    /// <summary>
    /// Shows how the checks ended: solid green or red instead of the pulse.
    /// </summary>
    public void ShowResult(bool passed)
    {
        if (_renderer is not null) _renderer.Result = passed;
    }

    /// <summary>
    /// Keeps the drawable at the screen's own resolution; a Metal layer does not follow its view's size by itself.
    /// </summary>
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();

        if (_renderer is null) return;

        nfloat scale = TraitCollection.DisplayScale;

        if (Bounds.IsEmpty || scale <= 0) return;

        ContentScaleFactor = scale;
        ((CAMetalLayer)Layer).DrawableSize = new CGSize(Bounds.Width * scale, Bounds.Height * scale);
    }

    /// <summary>
    /// Draws the refresh the display link announces.
    /// </summary>
    private void DrawFrame()
    {
        if (_renderer is not null && _displayLink is not null) _renderer.Draw(_displayLink.TargetTimestamp);
    }

    /// <summary>
    /// Writes an error to the system log.
    /// </summary>
    private static void LogError(string message)
    {
        using SystemLog log = new("com.tropicalhibi.meitou", "metal");
        log.Log(OSLogLevel.Error, message);
    }
}
