using System.Globalization;

namespace Meitou.Ios.Start;

/// <summary>
/// Logs the battery's charge and how hot iOS says the phone is while the game runs. Main thread.
/// </summary>
internal static class PowerWatch
{
    /// <summary>
    /// How often both are logged without a change.
    /// </summary>
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Watches until the app ends. Once.
    /// </summary>
    public static void Start()
    {
        UIDevice.CurrentDevice.BatteryMonitoringEnabled = true;
        Log("at the start");

        NSNotificationCenter.DefaultCenter.AddObserver(NSProcessInfo.ThermalStateDidChangeNotification, null, NSOperationQueue.MainQueue,
            _ => Log("heat changed"));
        NSTimer.CreateRepeatingScheduledTimer(Period, _ => Log("still running"));
    }

    /// <summary>
    /// One line, with the reason for it. iOS gives the charge in steps, and -1 when it is unknown.
    /// </summary>
    public static void Log(string when)
    {
        UIDevice device = UIDevice.CurrentDevice;
        string charge = device.BatteryLevel < 0 ? "unknown" : device.BatteryLevel.ToString("P0", CultureInfo.InvariantCulture);
        Console.WriteLine($"phone     battery {charge} ({device.BatteryState}), heat {NSProcessInfo.ProcessInfo.ThermalState}, {when}");
    }
}
