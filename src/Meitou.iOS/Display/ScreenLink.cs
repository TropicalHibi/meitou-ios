using CoreAnimation;

namespace Meitou.Ios.Display;

/// <summary>
/// The screen's refresh: calls <paramref name="tick"/> on the main thread at the rate that was asked for, or the nearest that iOS gives. Made on the
/// main thread; it lives as long as the app.
/// </summary>
internal sealed class ScreenLink(Action tick)
{
    /// <summary>
    /// iOS's own link to the refresh, not yet running.
    /// </summary>
    private readonly CADisplayLink _link = Paused(tick);

    /// <summary>
    /// Asks for <paramref name="perSecond"/> ticks a second; 0 stops them. From any thread.
    /// </summary>
    public void Ask(int perSecond) => NSRunLoop.Main.BeginInvokeOnMainThread(() =>
    {
        if (perSecond > 0) _link.PreferredFrameRateRange = CAFrameRateRange.Create(FrameTicks.Least, perSecond, perSecond);
        _link.Paused = perSecond <= 0;
    });

    /// <summary>
    /// A link that waits for the first <see cref="Ask"/>. The common mode keeps it running while a finger moves.
    /// </summary>
    private static CADisplayLink Paused(Action tick)
    {
        CADisplayLink link = CADisplayLink.Create(tick);
        link.Paused = true;
        link.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
        return link;
    }
}
