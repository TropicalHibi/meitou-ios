using System.Collections.Concurrent;
using System.Diagnostics;
using CoreAnimation;
using CoreGraphics;
using Meitou.Game.Host.Input;
using Meitou.Game.Rendering.Metal;
using Meitou.Ios.Input;
using Meitou.Ios.Start;
using Silk.NET.Maths;
using GameDrawable = SharpMetal.QuartzCore.CAMetalDrawable;
using GameLayer = SharpMetal.QuartzCore.CAMetalLayer;
using GamePixelFormat = SharpMetal.Metal.MTLPixelFormat;
using GamePool = SharpMetal.Foundation.NSAutoreleasePool;
using MTLCommandBuffer = SharpMetal.Metal.MTLCommandBuffer;
using MTLCommandBufferStatus = SharpMetal.Metal.MTLCommandBufferStatus;

// SharpMetal marks its types as macOS only. The Metal calls it makes are the same on iOS.
#pragma warning disable CA1416

namespace Meitou.Ios.Display;

/// <summary>
/// The phone's screen as the game's display. The game runs on a thread of its own, because iOS needs the main one: the main thread only posts what
/// happened (<see cref="PostSize"/>, <see cref="Leave"/>, <see cref="Return"/>, the input's posts), and the game thread takes it in
/// <see cref="HandleEvents"/>. While the app is away the game thread rests there, or in <see cref="Commit"/> when it has GPU work.
/// </summary>
internal sealed class PhoneDisplay : IMetalDisplay
{
    /// <summary>
    /// How often <see cref="KeepAlive"/> handles the events.
    /// </summary>
    private static readonly TimeSpan KeepAlivePeriod = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// How long <see cref="Leave"/> may wait for the GPU's work to be scheduled: iOS ends an app that takes about five seconds to go to the background.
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
    /// Holds the game's GPU work while the app is away.
    /// </summary>
    private readonly BackgroundGate _gate = new();

    /// <summary>
    /// Starts the frames with the screen's refresh.
    /// </summary>
    private readonly FrameTicks _ticks = new();

    /// <summary>
    /// The screen's refresh, which gives <see cref="_ticks"/> its ticks.
    /// </summary>
    private readonly ScreenLink _link;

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
    /// Takes over the view's layer and the input that belongs to the same screen. Main thread.
    /// </summary>
    public PhoneDisplay(CAMetalLayer layer, Metal.IMTLDevice device, Metal.IMTLCommandQueue queue, PhoneInput input)
    {
        _layer = layer;
        _device = device;
        _queue = queue;
        _input = input;
        _link = new ScreenLink(_ticks.Tick);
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
    /// The rate that is asked of the screen. Without a limit nothing is asked, and it counts as 60, so that a benchmark presents as often on every phone.
    /// </summary>
    public double RefreshRate => _ticks.Limit > 0 ? _ticks.Limit : FrameTicks.Default;

    /// <summary>
    /// Whether the game has to end: only <see cref="DefaultsTest"/> asks for it. Else iOS ends the app, not the game.
    /// </summary>
    public bool IsClosing { get; set; }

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

    /// <summary>
    /// The memory in bytes that Metal recommends to stay under for the GPU's resources.
    /// </summary>
    public ulong RecommendedMemory => _device.RecommendedMaxWorkingSetSize;

    /// <summary>
    /// Follows what the game does, from the names it handles the events under; null while the test screen runs.
    /// </summary>
    public GameProgress? Progress { get; set; }

    #region Main thread

    /// <summary>
    /// The view's size in points and its pixels per point.
    /// </summary>
    public void PostSize(CGSize points, double scale) =>
        _sizes.Enqueue((Whole(points.Width, points.Height), Whole(points.Width * scale, points.Height * scale)));

    /// <summary>
    /// The app goes to the background: no GPU work is sent from now on, and all that was sent is scheduled when this returns. iOS refuses what is not
    /// when the app is away. An empty command buffer is scheduled after all earlier ones of the queue. The game may still be busy with other work.
    /// </summary>
    public void Leave()
    {
        _gate.Close();

        using GamePool pool = new();
        MTLCommandBuffer last = Queue.CommandBuffer();
        last.Commit();

        long started = Stopwatch.GetTimestamp();
        while (last.Status < MTLCommandBufferStatus.Scheduled && Stopwatch.GetElapsedTime(started) < LeavePatience) Thread.Sleep(1);

        if (last.Status < MTLCommandBufferStatus.Scheduled)
            Console.Error.WriteLine($"display   the GPU took over {LeavePatience.TotalSeconds:0} s to take its work on leaving the app: some may be lost");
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

    /// <summary>
    /// Asks the screen for the nearest rate it has. iOS may show fewer, as in Low Power Mode or when the phone is hot; the frames then follow that.
    /// </summary>
    public int LimitFrames(int perSecond)
    {
        int limit = FrameTicks.Nearest(perSecond);
        if (limit == _ticks.Limit) return limit;

        _ticks.Limit = limit;
        _link.Ask(limit);
        Console.WriteLine($"display   frame limit {limit} (0: none)");

        return limit;
    }

    /// <inheritdoc/>
    public void HandleEvents(string during) => HandleEvents(during, newFrame: true);

    /// <summary>
    /// Handles the events, at the beginning of a frame or in the middle of a slow one.
    /// </summary>
    private void HandleEvents(string during, bool newFrame)
    {
        using GamePool pool = new();

        // Before the input is taken, so that the frame has the newest. Loading screens are not held back.
        if (during == GameProgress.Frame) _ticks.Wait();

        TakePosted(newFrame);

        // What came while the app was away is taken before the next frame.
        if (_gate.Pass()) TakePosted(newFrame: false);

        Progress?.Note(during);
        _eventsStamp = Stopwatch.GetTimestamp();
    }

    /// <inheritdoc/>
    public void KeepAlive()
    {
        if (Stopwatch.GetElapsedTime(_eventsStamp) >= KeepAlivePeriod) HandleEvents("a wait", newFrame: false);
    }

    /// <inheritdoc/>
    public bool TryBeginFrame(out MTLCommandBuffer command)
    {
        command = default;
        if (_gate.IsClosed || FramebufferSize.X <= 0 || FramebufferSize.Y <= 0) return false;

        command = Queue.CommandBuffer();
        return true;
    }

    /// <inheritdoc/>
    public void Commit(MTLCommandBuffer command) => _gate.Send(command, static ready => ready.Commit());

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
    /// Nothing: the game's run is over, but the app goes on, and <see cref="Leave"/> needs the queue.
    /// </summary>
    public void Dispose()
    {
    }

    /// <summary>
    /// Applies the newest size and raises the input's events (<see cref="PhoneInput.RaiseEvents"/>). The drawables change size here, between two frames.
    /// </summary>
    private void TakePosted(bool newFrame)
    {
        while (_sizes.TryDequeue(out var size))
        {
            (Size, FramebufferSize) = size;
            _layer.DrawableSize = new CGSize(FramebufferSize.X, FramebufferSize.Y);
        }

        _input.RaiseEvents(newFrame);
    }

    /// <summary>
    /// Whether this frame is presented under <see cref="PresentPeriod"/>. Presents fall on refreshes, so one half a refresh early is on time.
    /// </summary>
    private bool PresentDue() =>
        PresentPeriod <= 0 || Stopwatch.GetElapsedTime(_presentStamp).TotalSeconds >= PresentPeriod - (0.5 / RefreshRate);

    #endregion
}
