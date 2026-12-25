using System.Diagnostics;
using System.Globalization;
using Meitou.Content;
using Meitou.Game.Audio;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Rendering.Metal;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;

namespace Meitou.Ios.Trial;

/// <summary>
/// Stands in for the game until it can start on the phone: uses the phone's display, input, sound and folders the way the game does, on the game's own
/// thread. The screen pulses, blue while the checks run and then green or red; a tap or a key makes it flash. What happens goes to the game's log.
/// </summary>
internal sealed class TestScreen(PhoneDisplay display)
{
    /// <summary>
    /// The game thread's stack in bytes: iOS gives a new thread 512 KB, a desktop's main thread has 8 MB.
    /// </summary>
    private const int StackBytes = 8 << 20;

    /// <summary>
    /// The sound's sample rate in Hz, the game's.
    /// </summary>
    private const int SampleRate = 44100;

    /// <summary>
    /// Seconds from one brightest moment to the next, and seconds a flash takes to fade.
    /// </summary>
    private const double PulseSeconds = 4, FlashSeconds = 0.4;

    /// <summary>
    /// How the checks ended: 0 while they run, 1 passed, -1 failed. Written by their thread.
    /// </summary>
    private volatile int _result;

    /// <summary>
    /// When a tap or key last came (Stopwatch ticks); 0 before the first.
    /// </summary>
    private long _flashStamp;

    /// <summary>
    /// The frames' times, for the log.
    /// </summary>
    private readonly FrameTimes _times = new();

    /// <summary>
    /// Starts the thread. <paramref name="failed"/> gets the error that ended it, on that thread.
    /// </summary>
    public void Start(Action<Exception> failed)
    {
        Thread thread = new(() => Run(failed), StackBytes) { IsBackground = true, Name = "Game" };
        thread.Start();
    }

    /// <summary>
    /// Shows how the checks ended.
    /// </summary>
    public void ShowResult(bool passed) => _result = passed ? 1 : -1;

    /// <summary>
    /// The log, the parts one after the other, then frames for as long as the app runs.
    /// </summary>
    private void Run(Action<Exception> failed)
    {
        try
        {
            // Opening Metal leaves objects to a pool; each frame brings its own.
            using NSAutoreleasePool pool = new();
            GameConsole.StartLog();
            TryFolders();
            HookInput(display.OpenInput());
            StartSound();
            Console.WriteLine($"trial     a Metal call takes {MetalCalls.AverageTime(display)}");
            using MetalContext context = new(display);

            while (true)
            {
                display.HandleEvents("a frame");
                DrawFrame(context);
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"trial     ended: {e}");
            failed(e);
        }
        finally
        {
            display.EndGame();
        }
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
    /// Logs every event; a key or a click also flashes the screen. Typed text is counted, not logged.
    /// </summary>
    private void HookInput(IGameInput input)
    {
        input.KeyDown += key => Flash($"key {key} down");
        input.KeyUp += key => Console.WriteLine($"trial     key {key} up");
        input.Typed += _ => Console.WriteLine("trial     a character typed");
        input.PointerPlaced += at => Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"trial     pointer at {at.X:0}, {at.Y:0}"));
        input.ButtonDown += button => Flash($"button {button} down");
        input.ButtonUp += button => Console.WriteLine($"trial     button {button} up");
        input.FocusChanged += focused => Console.WriteLine($"trial     {(focused ? "in front" : "no longer in front")}");
    }

    /// <summary>
    /// Logs an event and starts a flash.
    /// </summary>
    private void Flash(string what)
    {
        _flashStamp = Stopwatch.GetTimestamp();
        Console.WriteLine($"trial     {what}");
    }

    /// <summary>
    /// Plays the test tone, or logs why there is no sound. It plays for as long as the app runs.
    /// </summary>
    private static void StartSound()
    {
        TestTone tone = new(SampleRate);
        IAudioOutput? sound = GamePlatform.Current.OpenAudio(SampleRate, tone.Fill, null, out string? error);
        if (sound is null) Console.Error.WriteLine($"audio     none: {error}");
    }

    /// <summary>
    /// Clears the screen to the moment's colour through the game's own Metal context.
    /// </summary>
    private void DrawFrame(MetalContext context)
    {
        if (!context.BeginFrame())
        {
            Thread.Sleep(1);
            return;
        }

        GpuTexture target = context.Backbuffer;
        RenderTarget colour = new(target.Attachment(), LoadOp.Clear, ColourNow());
        context.Frame.Commands.BeginRendering(new RenderingDesc(colour, default, target.Desc.Width, target.Desc.Height));
        context.Frame.Commands.EndRendering();
        context.EndFrame();

        _times.Add(context.LastGpuMilliseconds);
    }

    /// <summary>
    /// The pulsing colour of the checks' result, towards white while a flash fades.
    /// </summary>
    private ClearColour ColourNow()
    {
        double time = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        float pulse = (float)(0.7 + (0.3 * Math.Cos(time * Math.Tau / PulseSeconds)));
        double since = _flashStamp == 0 ? FlashSeconds : Stopwatch.GetElapsedTime(_flashStamp).TotalSeconds;
        float flash = (float)Math.Max(0, 1 - (since / FlashSeconds));

        (float red, float green, float blue) = _result switch
        {
            0 => (0.05f, 0.3f, 0.95f),
            > 0 => (0f, 0.6f, 0.2f),
            _ => (0.8f, 0f, 0f),
        };

        return new ClearColour(Lit(red), Lit(green), Lit(blue), 1);

        float Lit(float value) => float.Lerp(value * pulse, 1, flash);
    }
}
