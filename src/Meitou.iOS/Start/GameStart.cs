using System.Reflection;
using Meitou.Content;
using Meitou.Game.Host;
using Meitou.Ios.Bench;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Start;

/// <summary>
/// Starts the game, or its loading screen alone, on the game thread.
/// </summary>
internal static class GameStart
{
    /// <summary>
    /// Runs <paramref name="step"/> with the Kenshi files in <paramref name="kenshi"/> until the game ends; its exit code. <paramref name="save"/>: the
    /// folder of the save to continue. <paramref name="preset"/>: the benchmark's. The first time, the game's interface is made to fit <paramref name="room"/>.
    /// </summary>
    public static int Run(StartStep step, BenchmarkPreset preset, string kenshi, string? save, LaunchOptions options, PhoneDisplay display, HudRoom room)
    {
        long? limit = MemoryUse.Limit();
        Console.WriteLine($"phone     starting {step}, memory {MemoryUse.Describe()}, limit {(limit is { } bytes ? bytes >> 20 : 0)} MB (0: unknown), "
            + $"the GPU recommends {display.RecommendedMemory >> 20} MB");
        Console.WriteLine($"phone     .NET's memory settings: {RuntimeMemory.Describe()}");
        Environment.SetEnvironmentVariable(GameInstall.EnvironmentVariable, kenshi);
        Action shown = () => Shown(step, display);
        display.Progress = new GameProgress(shown);

        if (step == StartStep.Picture)
        {
            LoadingPicture.Run(display, GameInstall.Open(kenshi), shown);
            return 0;
        }

        FirstSettings.Room = room;
        if (step == StartStep.Defaults) DefaultsTest.UseFreshFolder(PhoneFolders.Caches);
        if (FirstSettings.WriteIfMissing(UserConfig.DefaultPath)) Console.WriteLine($"phone     wrote the first settings to {UserConfig.DefaultPath}");
        if (ReplaySettings.TurnOffOnce(UserConfig.DefaultPath)) Console.WriteLine("phone     turned Instant replay off");
        if (TouchSettings.WriteOnce(UserConfig.DefaultPath, room)) Console.WriteLine($"phone     made the interface larger for {room}");
        if (FrameSettings.Correct(UserConfig.DefaultPath)) Console.WriteLine($"phone     set the frame limit to {FrameTicks.Default}");
        if (step == StartStep.Defaults) DefaultsTest.TakeFirst(UserConfig.DefaultPath);

        // The player's own options would change what a first start has.
        IReadOnlyList<string> added = step == StartStep.Defaults ? [] : options.Game;
        string[] arguments = GameArguments.For(step, preset, PhoneFolders.Caches, save, PhoneFolders.Benchmark, limit, room, added);
        Console.WriteLine($"phone     options {string.Join(' ', arguments)}");

        AppLog.HandOver();
        return GameEntry.Run(Assembly.Load(GameEntry.AssemblyName), arguments);
    }

    /// <summary>
    /// The picture is there. A benchmark is only over when the game ends. The settings test ends the game, so that nobody plays on in its folder.
    /// </summary>
    private static void Shown(StartStep step, PhoneDisplay display)
    {
        Console.WriteLine($"phone     shown, memory {MemoryUse.Describe()}");
        if (step == StartStep.Defaults)
        {
            DefaultsTest.Run();
            display.IsClosing = true;
        }
        else if (step != StartStep.Benchmark) TestStatus.Write(step, TestStatus.Done);
    }
}
