using Meitou.Ios.Checks;

namespace Meitou.Ios.Start;

/// <summary>
/// Logs the memory use while the game runs, whenever it changed much, and iOS's warnings. iOS ends an app that uses too much without a word, so the log's
/// last lines have to tell.
/// </summary>
internal static class MemoryWatch
{
    /// <summary>
    /// How often the memory use is read.
    /// </summary>
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The change in bytes that is worth a line.
    /// </summary>
    private const long Step = 128 << 20;

    /// <summary>
    /// Watches until the app ends. Once, main thread.
    /// </summary>
    public static void Start()
    {
        UIApplication.Notifications.ObserveDidReceiveMemoryWarning((_, _) => Console.WriteLine($"phone     iOS warns: memory {MemoryUse.Describe()}"));

        Thread thread = new(Watch) { IsBackground = true, Name = "Memory watch" };
        thread.Start();
    }

    /// <summary>
    /// The thread.
    /// </summary>
    private static void Watch()
    {
        long logged = 0;
        while (true)
        {
            long used = MemoryUse.Used() ?? 0;
            if (Math.Abs(used - logged) >= Step)
            {
                logged = used;
                Console.WriteLine($"phone     memory {MemoryUse.Describe()}");
            }

            Thread.Sleep(Period);
        }
    }
}
