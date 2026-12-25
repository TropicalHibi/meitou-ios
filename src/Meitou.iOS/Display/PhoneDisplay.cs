using System.Collections.Concurrent;
using System.Diagnostics;
using CoreAnimation;
using CoreGraphics;
using Meitou.Game.Host.Input;
using Meitou.Game.Rendering.Metal;
using Meitou.Ios.Input;
using Silk.NET.Maths;
using GameDrawable = SharpMetal.QuartzCore.CAMetalDrawable;
using GameLayer = SharpMetal.QuartzCore.CAMetalLayer;
using GamePixelFormat = SharpMetal.Metal.MTLPixelFormat;
using GamePool = SharpMetal.Foundation.NSAutoreleasePool;

// SharpMetal marks its types as macOS only. The Metal calls it makes are the same on iOS.
#pragma warning disable CA1416

namespace Meitou.Ios.Display;

/// <summary>
/// The phone's screen as the game's display. The game runs on a thread of its own, because iOS needs the main one: the main thread only posts what
/// happened (<see cref="PostSize"/>, <see cref="Leave"/>, <see cref="Return"/>, the input's posts), and the game thread takes it in
/// <see cref="HandleEvents"/>. The game thread never waits for the main one, which waits for it in <see cref="Leave"/>.
/// </summary>
internal sealed class PhoneDisplay : IMetalDisplay
{
    /// <summary>
    /// How often <see cref="KeepAlive"/> handles the events.
    /// </summary>
    private static readonly TimeSpan KeepAlivePeriod = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// How long <see cref="Leave"/> may hold the main thread: iOS ends an app that takes about five seconds to go to the background.
    /// </summary>
    private static readonly TimeSpan LeavePatience = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The view's layer.
    /// </summary>
    private readonly CAMetalLayer _layer;

    /// <summary>
    /// The phone's GPU, kept alive for <see cref="Device"/>.
    /// </summary>
    private readonly Metal.IMTLDevice _device;

    /// <summary>
    /// The command queue, kept alive for <see cref="Queue"/>.
    /// </summary>
    private readonly Metal.IMTLCommandQueue _queue;

    /// <summary>
    /// The screen's touches and keys.
    /// </summary>
    private readonly PhoneInput _input;

    /// <summary>
    /// Holds the game thread while the app is away.
    /// </summary>
    private readonly BackgroundGate _gate = new();

    /// <summary>
    /// The sizes the main thread posted, in points and pixels.
    /// </summary>
    private readonly ConcurrentQueue<(Vector2D<int> Points, Vector2D<int> Pixels)> _sizes = new();

    /// <summary>
    /// When the events were last handled (Stopwatch ticks).
    /// </summary>
    private long _eventsStamp;

    /// <summary>
    /// When the last drawable was taken to be presented (Stopwatch ticks).
    /// </summary>
    private long _presentStamp;

    /// <summary>
    /// Takes over the view's layer and the input that belongs to the same screen.
    /// </summary>
    public PhoneDisplay(CAMetalLayer layer, Metal.IMTLDevice device, Metal.IMTLCommandQueue queue, PhoneInput input)
    {
        _layer = layer;
        _device = device;
        _queue = queue;
        _input = input;
        Device = new SharpMetal.Metal.MTLDevice((nint)device.Handle);
        Queue = new SharpMetal.Metal.MTLCommandQueue((nint)queue.Handle);
    }

    /// <inheritdoc/>
    public SharpMetal.Metal.MTLDevice Device { get; }

    /// <inheritdoc/>
    public SharpMetal.Metal.MTLCommandQueue Queue { get; }

    /// <inheritdoc/>
    public GamePixelFormat PixelFormat => (GamePixelFormat)(ulong)_layer.PixelFormat;

    /// <inheritdoc/>
    public Vector2D<int> Size { get; private set; }

    /// <inheritdoc/>
    public Vector2D<int> FramebufferSize { get; private set; }

    /// <summary>
    /// The app always fills the screen.
    /// </summary>
    public (int Width, int Height)? ScreenPixels => FramebufferSize.X > 0 ? (FramebufferSize.X, FramebufferSize.Y) : null;

    /// <summary>
    /// iOS keeps an iPhone app at 60 unless Info.plist has CADisableMinimumFrameDurationOnPhone.
    /// </summary>
    public double RefreshRate => 60;

    /// <summary>
    /// Never: iOS ends the app, not the game.
    /// </summary>
    public bool IsClosing => false;

    /// <summary>
    /// Never, as seen from the game thread: it is held in <see cref="HandleEvents"/> while the app is away.
    /// </summary>
    public bool InBackground => false;

    /// <inheritdoc/>
    public bool FullScreen => true;

    /// <summary>
    /// Always: iOS shows a drawable at the screen's refresh.
    /// </summary>
    public bool VSync
    {
        get => true;
        set { }
    }

    /// <inheritdoc/>
    public double PresentPeriod { get; set; }

    /// <inheritdoc/>
    public double LastDrawableWaitMilliseconds { get; private set; }

    #region Main thread

    /// <summary>
    /// The view's size in points and its pixels per point.
    /// </summary>
    public void PostSize(CGSize points, double scale) =>
        _sizes.Enqueue((Whole(points.Width, points.Height), Whole(points.Width * scale, points.Height * scale)));

    /// <summary>
    /// The app goes to the background: returns once the game thread has handed over its GPU work and stopped, as iOS wants before the app is away.
    /// </summary>
    public void Leave()
    {
        if (!_gate.Close(LeavePatience))
            Console.Error.WriteLine($"display   the game did not stop within {LeavePatience.TotalSeconds:0} s of leaving the app: GPU work may be lost");
    }

    /// <summary>
    /// The app is back.
    /// </summary>
    public void Return() => _gate.Open();

    /// <summary>
    /// A size rounded to whole points or pixels.
    /// </summary>
    private static Vector2D<int> Whole(double width, double height) => new((int)Math.Round(width), (int)Math.Round(height));

    #endregion

    #region Game thread

    /// <inheritdoc/>
    public void HandleEvents(string during)
    {
        using GamePool pool = new();

        TakePosted();

        // What came while the app was away is taken before the next frame.
        if (_gate.Pass(HandOverGpuWork)) TakePosted();

        _eventsStamp = Stopwatch.GetTimestamp();
    }

    /// <inheritdoc/>
    public void KeepAlive()
    {
        if (Stopwatch.GetElapsedTime(_eventsStamp) >= KeepAlivePeriod) HandleEvents("a wait");
    }

    /// <inheritdoc/>
    public bool TryBeginFrame(out SharpMetal.Metal.MTLCommandBuffer command)
    {
        command = default;
        if (_gate.IsClosed || FramebufferSize.X <= 0 || FramebufferSize.Y <= 0) return false;

        command = Queue.CommandBuffer();
        return true;
    }

    /// <inheritdoc/>
    public bool TryNextDrawable(out GameDrawable drawable)
    {
        drawable = default;
        LastDrawableWaitMilliseconds = 0;
        if (_gate.IsClosed || !PresentDue()) return false;

        long started = Stopwatch.GetTimestamp();
        drawable = new GameLayer((nint)_layer.Handle).NextDrawable;
        LastDrawableWaitMilliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        // iOS gives up after a second, so this logs at most once a second.
        if (drawable.NativePtr == 0)
        {
            Console.WriteLine($"display   no drawable at {FramebufferSize.X}x{FramebufferSize.Y} pixels");
            return false;
        }

        _presentStamp = Stopwatch.GetTimestamp();
        return true;
    }

    /// <summary>
    /// The one input of the screen.
    /// </summary>
    public IGameInput OpenInput() => _input;

    /// <summary>
    /// The game thread ends, on an error: <see cref="Leave"/> no longer waits for it.
    /// </summary>
    public void EndGame() => _gate.End();

    /// <summary>
    /// Releases the queue and the device.
    /// </summary>
    public void Dispose()
    {
        _queue.Dispose();
        _device.Dispose();
    }

    /// <summary>
    /// Applies the newest size and raises the input's events. The drawables change size here, between two frames.
    /// </summary>
    private void TakePosted()
    {
        while (_sizes.TryDequeue(out var size))
        {
            (Size, FramebufferSize) = size;
            _layer.DrawableSize = new CGSize(FramebufferSize.X, FramebufferSize.Y);
        }

        _input.RaiseEvents();
    }

    /// <summary>
    /// Waits until everything committed so far is scheduled: iOS refuses what is not when the app is away. An empty command buffer is scheduled
    /// after all earlier ones of the queue.
    /// </summary>
    private void HandOverGpuWork()
    {
        var last = Queue.CommandBuffer();
        last.Commit();
        last.WaitUntilScheduled();
    }

    /// <summary>
    /// Whether this frame is presented under <see cref="PresentPeriod"/>. Presents fall on refreshes, so one half a refresh early is on time.
    /// </summary>
    private bool PresentDue() =>
        PresentPeriod <= 0 || Stopwatch.GetElapsedTime(_presentStamp).TotalSeconds >= PresentPeriod - (0.5 / RefreshRate);

    #endregion
}
