using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;
using Meitou.Ios.Start;
using Meitou.Localisation;

namespace Meitou.Ios.Bench;

/// <summary>
/// What surrounds the game's benchmark: the hint before it, the readings during it, and the result after it, or at the next start when the app closed
/// meanwhile. It takes the place of the panel <paramref name="files"/>. Main thread.
/// </summary>
internal sealed class BenchmarkScreen(BenchmarkPanel panel, UIView files, bool changed)
{
    /// <summary>
    /// How often the heat and the memory use are read, and the hint is brought up to date.
    /// </summary>
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The run that goes on, with its last readings, and as it is on disk; null when none does.
    /// </summary>
    private (BenchmarkRun Now, BenchmarkRun Saved)? _run;

    /// <summary>
    /// Repeats what the panel or the run needs; null when nothing does.
    /// </summary>
    private NSTimer? _timer;

    /// <summary>
    /// How hot iOS says the phone is.
    /// </summary>
    private static HeatLevel HeatNow => (HeatLevel)(int)NSProcessInfo.ProcessInfo.ThermalState;

    /// <summary>
    /// Whether the phone is on the cable; the system tells once battery monitoring is on.
    /// </summary>
    private static bool PluggedInNow => UIDevice.CurrentDevice.BatteryState is UIDeviceBatteryState.Charging or UIDeviceBatteryState.Full;

    /// <summary>
    /// Whether Low Power Mode is on.
    /// </summary>
    private static bool LowPowerNow => NSProcessInfo.ProcessInfo.LowPowerModeEnabled;

    #region Before the run

    /// <summary>
    /// Shows the hint; <paramref name="start"/> follows with the preset chosen when the player goes on.
    /// </summary>
    public void Ask(Action<BenchmarkPreset> start)
    {
        UIDevice.CurrentDevice.BatteryMonitoringEnabled = true;
        List<(string, Action)> buttons = [(Loc.Tr("Start"), () => start(panel.Preset)), (Loc.Tr("Cancel"), Close)];
        if (BenchmarkFiles.Read(PhoneFolders.Benchmark) is { Result: { } result } last)
            buttons.Add((Loc.Tr("Last result"), () => ShowResult(last, result, Close)));

        files.Hidden = true;
        panel.Show(Loc.Tr("Benchmark"), HintNow(), buttons, choosesPreset: true);
        Repeat(() => panel.Change(HintNow()));
    }

    /// <summary>
    /// The hint for the phone as it is now.
    /// </summary>
    private string HintNow() => BenchmarkText.Hint(LowPowerNow, PluggedInNow, HeatNow, changed);

    /// <summary>
    /// Back to the start screen.
    /// </summary>
    private void Close()
    {
        Repeat(null);
        panel.Hidden = true;
        files.Hidden = false;
    }

    #endregion

    #region The run

    /// <summary>
    /// The benchmark starts with <paramref name="preset"/>.
    /// </summary>
    public void Started(BenchmarkPreset preset)
    {
        UIDevice.CurrentDevice.BatteryMonitoringEnabled = true;
        panel.Hidden = true;
        BenchmarkRun run = new(preset, ProblemReport.AppVersion(ProblemReport.InformationalVersion), Environment.OSVersion.Version.ToString(), HeatNow,
            HeatNow, MemoryUse.Used() ?? 0, MemoryUse.Limit(), changed, PluggedInNow, LowPower: LowPowerNow);
        BenchmarkFiles.Begin(PhoneFolders.Benchmark, run);
        _run = (run, run);
        Repeat(Sample);
    }

    /// <summary>
    /// The app went to the background.
    /// </summary>
    public void Left()
    {
        if (_run is { } run) Save(run.Now with { Left = true });
    }

    /// <summary>
    /// The game ended with <paramref name="code"/>, or on an error (null). True when the result is on the screen; false when there is none.
    /// </summary>
    public bool Ended(int? code)
    {
        if (_run is not { } run) return false;

        FlightResult? result = code == 0 ? BenchmarkFiles.ReadResult(PhoneFolders.Benchmark) : null;
        if (result is null)
        {
            Drop();
            return false;
        }

        Repeat(null);
        BenchmarkRun done = run.Now with { Result = result };
        Save(done);
        _run = null;
        ShowResult(done, result, close: null);
        return true;
    }

    /// <summary>
    /// Forgets the run that goes on, and takes the panel away: something else has gone wrong, which is told elsewhere.
    /// </summary>
    public void Drop()
    {
        Repeat(null);
        panel.Hidden = true;
        if (_run is not null) BenchmarkFiles.Write(PhoneFolders.Benchmark, null);
        _run = null;
    }

    /// <summary>
    /// Reads the heat, the memory use, whether the phone is on the cable and Low Power Mode.
    /// </summary>
    private void Sample()
    {
        if (_run is not { } run) return;

        BenchmarkRun now = run.Now.With(HeatNow, MemoryUse.Used() ?? 0, PluggedInNow, LowPowerNow);
        if (now.IsNews(run.Saved)) Save(now);
        else _run = (now, run.Saved);
    }

    /// <summary>
    /// Keeps <paramref name="run"/>, here and on disk.
    /// </summary>
    private void Save(BenchmarkRun run)
    {
        _run = (run, run);
        BenchmarkFiles.Write(PhoneFolders.Benchmark, run);
    }

    #endregion

    #region After the run

    /// <summary>
    /// Tells of a run during which the app closed, once. One that the player left may have been closed by hand, so that is no news.
    /// </summary>
    public void ShowCutOff()
    {
        if (BenchmarkFiles.Read(PhoneFolders.Benchmark) is not { Result: null } run) return;

        BenchmarkFiles.Write(PhoneFolders.Benchmark, null);
        if (!run.Comparable) return;

        files.Hidden = true;
        panel.Show(Loc.Tr("The benchmark did not finish"), BenchmarkText.CutOff(run), [ShareButton(run), (Loc.Tr("Close"), Close)]);
    }

    /// <summary>
    /// Shows a finished run. Without <paramref name="close"/> the game has just ended, and only a new start of the app brings the start screen back.
    /// </summary>
    private void ShowResult(BenchmarkRun run, FlightResult result, Action? close)
    {
        Repeat(null);
        List<(string, Action)> buttons = [];
        if (run.Comparable) buttons.Add(ShareButton(run));
        if (close is not null) buttons.Add((Loc.Tr("Close"), close));

        string text = BenchmarkText.Finished(run, result);
        if (close is null) text += "\n" + Loc.Tr("To play, close the app and open it again.");
        panel.Show(Loc.Tr("Benchmark result"), text, buttons);
    }

    /// <summary>
    /// The button that opens the form for <paramref name="run"/>.
    /// </summary>
    private static (string, Action) ShareButton(BenchmarkRun run) => (Loc.Tr("Share result"), () => WebPage.Open(BenchmarkReport.Page(run)));

    #endregion

    /// <summary>
    /// Does <paramref name="work"/> once every <see cref="Period"/> from now on, in place of what was repeated before; nothing for null.
    /// </summary>
    private void Repeat(Action? work)
    {
        _timer?.Invalidate();
        _timer = work is null ? null : NSTimer.CreateRepeatingScheduledTimer(Period, _ => work());
    }
}
