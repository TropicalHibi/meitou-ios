using System.Globalization;
using Meitou.Content;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Rendering.Metal;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;

namespace Meitou.Ios.Trial;

/// <summary>
/// Stands in for the game until the player starts it: uses the phone's display, input and folders the way the game does, on the game's own
/// thread. The screen is dark, for the start screen's picture and panels. What happens, taps and keys too, goes to the game's log.
/// </summary>
internal sealed class TestScreen(PhoneDisplay display)
{
    /// <summary>
    /// The dark round the planets on the app's icon.
    /// </summary>
    private static readonly ClearColour Dark = new(14 / 255f, 13 / 255f, 16 / 255f, 1);

    /// <summary>
    /// The game takes over.
    /// </summary>
    private volatile bool _stopped;

    /// <summary>
    /// The frames' times, for the log.
    /// </summary>
    private readonly FrameTimes _times = new("trial");

    /// <summary>
    /// Ends <see cref="Run"/> after the running frame.
    /// </summary>
    public void Stop() => _stopped = true;

    /// <summary>
    /// The parts one after the other, then frames until <see cref="Stop"/>. On the game thread, with the log open. It gives everything back at the end,
    /// for the game to take.
    /// </summary>
    public void Run()
    {
        // Opening Metal leaves objects to a pool; each frame brings its own.
        using NSAutoreleasePool pool = new();
        TryFolders();
        using IGameInput input = display.OpenInput();
        HookInput(input);
        Console.WriteLine($"trial     a Metal call takes {MetalCalls.AverageTime(display)}");
        using MetalContext context = new(display);

        while (!_stopped)
        {
            display.HandleEvents("a frame");
            DrawFrame(context);
        }

        context.Finish();
    }

    /// <summary>
    /// Writes a file into each folder the game writes to and deletes it again; throws when one cannot be written.
    /// </summary>
    private static void TryFolders()
    {
        IGameFolders folders = GamePlatform.Current.Folders;
        foreach (string folder in new[] { DataFolder.Root, folders.Logs, folders.Pictures!, PhoneFolders.Caches })
        {
            string file = Path.Combine(folder, "write-test.tmp");
            Directory.CreateDirectory(folder);
            File.WriteAllText(file, "test");
            File.Delete(file);
            Console.WriteLine($"trial     can write to {folder}");
        }
    }

    /// <summary>
    /// Logs every event. Typed text is counted, not logged.
    /// </summary>
    private void HookInput(IGameInput input)
    {
        input.KeyDown += key => Console.WriteLine($"trial     key {key} down");
        input.KeyUp += key => Console.WriteLine($"trial     key {key} up");
        input.Typed += _ => Console.WriteLine("trial     a character typed");
        input.PointerPlaced += at => Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"trial     pointer at {at.X:0}, {at.Y:0}"));
        input.ButtonDown += button => Console.WriteLine($"trial     button {button} down");
        input.ButtonUp += button => Console.WriteLine($"trial     button {button} up");
        input.FocusChanged += focused => Console.WriteLine($"trial     {(focused ? "in front" : "no longer in front")}");
    }

    /// <summary>
    /// Clears the screen through the game's own Metal context.
    /// </summary>
    private void DrawFrame(MetalContext context)
    {
        if (!context.BeginFrame())
        {
            Thread.Sleep(1);
            return;
        }

        GpuTexture target = context.Backbuffer;
        RenderTarget colour = new(target.Attachment(), LoadOp.Clear, Dark);
        context.Frame.Commands.BeginRendering(new RenderingDesc(colour, default, target.Desc.Width, target.Desc.Height));
        context.Frame.Commands.EndRendering();
        context.EndFrame();

        _times.Add(context.LastGpuMilliseconds);
    }
}
