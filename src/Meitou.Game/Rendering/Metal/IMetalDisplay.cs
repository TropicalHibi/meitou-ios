using Meitou.Game.Host.Input;
using SharpMetal.Metal;
using SharpMetal.QuartzCore;
using Silk.NET.Maths;

namespace Meitou.Game.Rendering.Metal;

/// <summary>
/// Where the Metal path shows its frames. Used from the loop's thread only, but for <see cref="Commit"/>.
/// </summary>
internal interface IMetalDisplay : IDisposable
{
    /// <summary>
    /// The Metal device.
    /// </summary>
    MTLDevice Device { get; }

    /// <summary>
    /// The queue the frames are committed to.
    /// </summary>
    MTLCommandQueue Queue { get; }

    /// <summary>
    /// The format of the drawables.
    /// </summary>
    MTLPixelFormat PixelFormat { get; }

    /// <summary>
    /// The size in points. It changes together with <see cref="FramebufferSize"/>, and only in <see cref="HandleEvents"/> or
    /// <see cref="TryBeginFrame"/>.
    /// </summary>
    Vector2D<int> Size { get; }

    /// <summary>
    /// The size in pixels; none: nothing can be drawn now.
    /// </summary>
    Vector2D<int> FramebufferSize { get; }

    /// <summary>
    /// The whole screen's size in pixels, null when unknown.
    /// </summary>
    (int Width, int Height)? ScreenPixels { get; }

    /// <summary>
    /// The screen's highest refresh rate in Hz, 0 when unknown.
    /// </summary>
    double RefreshRate { get; }

    /// <summary>
    /// The run is to end.
    /// </summary>
    bool IsClosing { get; }

    /// <summary>
    /// The display is not in front, so the system does not pace its presents.
    /// </summary>
    bool InBackground { get; }

    /// <summary>
    /// The display covers the screen.
    /// </summary>
    bool FullScreen { get; }

    /// <summary>
    /// Presents wait for the display's refresh. Where the system always does, setting it changes nothing and it reads true.
    /// </summary>
    bool VSync { get; set; }

    /// <summary>
    /// The least seconds between two presents: 0 every frame, infinity none.
    /// </summary>
    double PresentPeriod { get; set; }

    /// <summary>
    /// Asks for at most <paramref name="perSecond"/> frames a second (0: no limit); the limit that applies. A display that paces the frames itself holds
    /// them in <see cref="HandleEvents"/> and may take the nearest rate its screen has. The others leave the limit to the loop.
    /// </summary>
    int LimitFrames(int perSecond) => perSecond;

    /// <summary>
    /// How long the last <see cref="TryNextDrawable"/> waited, in ms.
    /// </summary>
    double LastDrawableWaitMilliseconds { get; }

    /// <summary>
    /// Handles what happened since the last call and raises the input's events. May hold the caller while the system allows no GPU work.
    /// </summary>
    void HandleEvents(string during);

    /// <summary>
    /// <see cref="HandleEvents"/> for a wait that calls every round; paces itself.
    /// </summary>
    void KeepAlive();

    /// <summary>
    /// The frame's command buffer; false: skip the frame.
    /// </summary>
    bool TryBeginFrame(out MTLCommandBuffer command);

    /// <summary>
    /// Commits a command buffer. Holds the caller while the system allows no GPU work, so that the work is late instead of lost. From any thread.
    /// </summary>
    void Commit(MTLCommandBuffer command);

    /// <summary>
    /// The drawable to present to; false: do not present this frame.
    /// </summary>
    bool TryNextDrawable(out CAMetalDrawable drawable);

    /// <summary>
    /// The display's input, opened once, after the start has loaded. The caller disposes it.
    /// </summary>
    IGameInput OpenInput();
}

/// <summary>
/// What a display adds when it is a window on a desktop.
/// </summary>
internal interface IDesktopWindow
{
    /// <summary>
    /// The title bar's text.
    /// </summary>
    string Title { set; }

    /// <summary>
    /// The full-screen state the player has chosen, which the setting saves; it may not be on screen yet.
    /// </summary>
    bool FullScreenChosen { get; }

    /// <summary>
    /// The fraction (0 to 1) of the load running, null when none is; asked whenever the events are handled.
    /// </summary>
    Func<double?>? LoadProgress { get; set; }

    /// <summary>
    /// Puts the window on screen, in front or behind the other windows, and full screen when asked.
    /// </summary>
    void Show(bool behind, bool fullScreen);

    /// <summary>
    /// Sizes the window so that its picture is at least this many pixels.
    /// </summary>
    void SizeInPixels(int width, int height);

    /// <summary>
    /// Enters or leaves full screen.
    /// </summary>
    void SetFullScreen(bool on);

    /// <summary>
    /// What the system says of the window now, for the trace.
    /// </summary>
    string NativeWindowState();
}

/// <summary>
/// Opens the display of a run, not yet shown.
/// </summary>
internal delegate IMetalDisplay OpenMetalDisplay(int width, int height, bool vsync);
