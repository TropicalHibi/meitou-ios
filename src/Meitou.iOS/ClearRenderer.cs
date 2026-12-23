using CoreAnimation;
using Metal;

namespace Meitou.Ios;

/// <summary>
/// Clears a Metal layer: to a blue that slowly pulses while the checks run, so that a running app can be told from a frozen one, then to their
/// result.
/// </summary>
internal sealed class ClearRenderer(CAMetalLayer layer, IMTLCommandQueue queue)
{
    /// <summary>
    /// Seconds from one brightest moment to the next.
    /// </summary>
    private const double PulseSeconds = 4;

    /// <summary>
    /// Whether the checks passed; null while they run.
    /// </summary>
    public bool? Result { get; set; }

    /// <summary>
    /// Submits one frame, for the given display time in seconds. A refresh without a free drawable is skipped.
    /// </summary>
    public void Draw(double time)
    {
        using ICAMetalDrawable? drawable = layer.NextDrawable();

        if (drawable is null) return;

        using MTLRenderPassDescriptor pass = new();
        MTLRenderPassColorAttachmentDescriptor target = pass.ColorAttachments[0];
        target.Texture = drawable.Texture;
        target.LoadAction = MTLLoadAction.Clear;
        target.StoreAction = MTLStoreAction.Store;
        target.ClearColor = ColorAt(time);

        using IMTLCommandBuffer? commands = queue.CommandBuffer();

        if (commands is null) return;

        using IMTLRenderCommandEncoder encoder = commands.CreateRenderCommandEncoder(pass);
        encoder.EndEncoding();
        commands.PresentDrawable(drawable);
        commands.Commit();
    }

    /// <summary>
    /// The clear colour at a time in seconds.
    /// </summary>
    private MTLClearColor ColorAt(double time)
    {
        if (Result is { } passed) return passed ? new MTLClearColor(0, 0.6, 0.2, 1) : new MTLClearColor(0.8, 0, 0, 1);

        double pulse = 0.5 + (0.5 * Math.Cos(time * Math.Tau / PulseSeconds));

        return new MTLClearColor(0.05, 0.15 + (0.15 * pulse), 0.35 + (0.6 * pulse), 1);
    }
}
