using Meitou.Game.Host;
using Meitou.Ios.Bench;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Touch;
using Meitou.Localisation;
using Meitou.Simulation.Saving;

namespace Meitou.Ios.Start;

/// <summary>
/// Starts what the player chooses on the panel, or what this launch was asked for, once the Kenshi files are ready and the app's checks are over. It keeps
/// the screen on while the game is in front, and shows how the game ended. Main thread.
/// </summary>
internal sealed class GameLauncher
{
    /// <summary>
    /// The view the game draws into.
    /// </summary>
    private readonly GameView _view;

    /// <summary>
    /// The panel with the buttons.
    /// </summary>
    private readonly FilesPanel _panel;

    /// <summary>
    /// The hint before the benchmark and its result.
    /// </summary>
    private readonly BenchmarkScreen _benchmark;

    /// <summary>
    /// The thread the game runs on; null without Metal, when nothing can start.
    /// </summary>
    private readonly GameThread? _thread;

    /// <summary>
    /// What was asked of this launch.
    /// </summary>
    private readonly LaunchOptions _options;

    /// <summary>
    /// Saves the game when the app is left.
    /// </summary>
    private readonly LeaveSave _leaveSave;

    /// <summary>
    /// The folder of the newest save, which Continue loads; null without one.
    /// </summary>
    private string? _save;

    /// <summary>
    /// The player's Kenshi folder, once it is ready.
    /// </summary>
    private string? _kenshi;

    /// <summary>
    /// The app's checks are over.
    /// </summary>
    private bool _checked;

    /// <summary>
    /// The shader check runs.
    /// </summary>
    private bool _busy;

    /// <summary>
    /// The last step that was started, by the player or by what this launch was asked for.
    /// </summary>
    private StartStep? _started;

    /// <summary>
    /// The game thread is gone, since the test screen failed: nothing can start any more.
    /// </summary>
    private bool _failed;

    /// <summary>
    /// The game has the screen.
    /// </summary>
    private bool _playing;

    /// <summary>
    /// Connects the panel's buttons.
    /// </summary>
    public GameLauncher(GameView view, FilesPanel panel, BenchmarkScreen benchmark, GameThread? thread, LaunchOptions options)
    {
        (_view, _panel, _benchmark, _thread, _options) = (view, panel, benchmark, thread, options);
        _leaveSave = new LeaveSave(GamePlatform.Current, BackgroundTime.Begin, TimeProvider.System);
        TestStatus.Write(null, TestStatus.Waiting);
        panel.StartChosen = Choose;
        panel.KenshiReady = folder =>
        {
            _kenshi = folder;
            Update();
        };
    }

    /// <summary>
    /// Called with the player's Kenshi folder when the game takes the screen.
    /// </summary>
    public Action<string>? GameStarted { get; set; }

    /// <summary>
    /// Called when the game has the screen no more.
    /// </summary>
    public Action? GameEnded { get; set; }

    /// <summary>
    /// The app's checks are over, however they ended. The log is open by now, for what the saves need.
    /// </summary>
    public void ChecksEnded()
    {
        SaveFolders.Recover(QuickSave.DefaultRoot);
        SaveFolders.ForgetContinue(UserConfig.DefaultPath);
        _checked = true;
        if (_options.Start is null) _benchmark.ShowCutOff();
        Update();
    }

    /// <summary>
    /// The app came to the front or left it: the phone locks as usual unless the game is in front.
    /// </summary>
    public void InFront(bool inFront)
    {
        UIApplication.SharedApplication.IdleTimerDisabled = inFront && _playing;
        if (inFront) return;

        _leaveSave.Withdraw();
        if (_playing) _benchmark.Left();
    }

    /// <summary>
    /// Something covers the app, or it is about to leave: the game still runs for a moment and can save.
    /// </summary>
    public void Leaving()
    {
        if (_playing) _leaveSave.Ask();
    }

    /// <summary>
    /// The test screen failed, and the game thread with it, perhaps right after the player started a step.
    /// </summary>
    public void Failed(Exception error)
    {
        _failed = true;
        Stopped(_started ?? _options.Start);
        Update();
        _benchmark.Drop();
        _panel.Hidden = false;
        _view.ShowFailure(error.ToString());
    }

    /// <summary>
    /// The game thread ended.
    /// </summary>
    public void Ended(int code, Exception? error)
    {
        Stopped(_started);
        if (_benchmark.Ended(error is null ? code : null)) return;

        string what = error is null ? Loc.Tr("The game has ended (code {1}).", code) : Loc.Tr("The game stopped on an error: {1}", error.Message);
        _view.ShowMessage(what + "\n" + Loc.Tr("Close the app and open it again. The details are in Logs/log.txt."));
    }

    /// <summary>
    /// The game has the screen no more: the phone may lock again, and the test script need not wait for <paramref name="step"/>.
    /// </summary>
    private void Stopped(StartStep? step)
    {
        if (_playing) PowerWatch.Log("at the end");
        _playing = false;
        InFront(false);
        GameEnded?.Invoke();
        TestStatus.Write(step, TestStatus.Ended);
    }

    /// <summary>
    /// Turns the buttons on or off, and starts what this launch was asked for as soon as it can.
    /// </summary>
    private void Update()
    {
        bool ready = _thread is not null && !_failed && _kenshi is not null && _checked && !_busy && !_playing;
        _save = ready ? SaveFolders.Newest(_kenshi!) : null;
        _panel.AllowStart(ready, _save is not null);
        if (ready && _started is null && _options.Start is { } step) Begin(step, _options.Preset);
    }

    /// <summary>
    /// The player chose a step. The benchmark has a hint first; one that the test script asks for starts without.
    /// </summary>
    private void Choose(StartStep step)
    {
        if (step == StartStep.Benchmark) _benchmark.Ask(preset => Begin(step, preset));
        else Begin(step);
    }

    /// <summary>
    /// Starts a step; <paramref name="preset"/> is the benchmark's.
    /// </summary>
    private void Begin(StartStep step, BenchmarkPreset preset = BenchmarkPreset.Potato)
    {
        if (_thread is not { } thread || _kenshi is not { } kenshi || _view.Screen is not { } display) return;

        _started = step;
        if (step == StartStep.Continue && _save is null)
        {
            Console.WriteLine("phone     there is no save to continue");
            TestStatus.Write(step, TestStatus.Ended);
            return;
        }

        if (step == StartStep.Shaders)
        {
            CheckShaders();
            return;
        }

        string? save = _save;
        _playing = true;
        Update();
        InFront(true);
        _panel.Hidden = true;
        GameStarted?.Invoke(kenshi);
        if (step == StartStep.Benchmark) _benchmark.Started(preset);
        MemoryWatch.Start();
        PowerWatch.Start();

        HudRoom room = _view.Room;
        thread.Follow(() => GameStart.Run(step, preset, kenshi, save, _options, display, room));
    }

    /// <summary>
    /// Runs the shader check, with its progress on the panel.
    /// </summary>
    private void CheckShaders()
    {
        _busy = true;
        Update();
        ShaderRun.Start(_panel.ShowNote, () => _view.BeginInvokeOnMainThread(() =>
        {
            _busy = false;
            Update();
            TestStatus.Write(StartStep.Shaders, TestStatus.Done);
        }));
    }
}
