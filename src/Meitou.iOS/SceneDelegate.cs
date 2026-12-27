using Meitou.Game.Host;
using Meitou.Ios.Audio;
using Meitou.Ios.Bench;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;
using Meitou.Ios.Start;
using Meitou.Ios.Touch;
using Meitou.Ios.Trial;

namespace Meitou.Ios;

/// <summary>
/// Owns the app's one window and tells its parts when the app comes and goes.
/// </summary>
[Register("SceneDelegate")]
public sealed class SceneDelegate : UIResponder, IUIWindowSceneDelegate
{
    /// <summary>
    /// The view that fills the window, once the scene is connected.
    /// </summary>
    private GameView? _view;

    /// <summary>
    /// The window's screen, with the touch controls over the view.
    /// </summary>
    private PlayController? _touch;

    /// <summary>
    /// The panel about the player's Kenshi files, over the view.
    /// </summary>
    private FilesPanel? _files;

    /// <summary>
    /// Starts the game.
    /// </summary>
    private GameLauncher? _launcher;

    /// <summary>
    /// The scene's window, which UIKit reads through this property.
    /// </summary>
    [Export("window")]
    public UIWindow? Window { get; set; }

    /// <summary>
    /// Builds the window when the scene appears, and starts the test screen and the checks the first time.
    /// </summary>
    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        if (scene is not UIWindowScene windowScene || _view is not null) return;

        _view = new GameView();
        _touch = new PlayController(_view);
        Window = new UIWindow(windowScene) { RootViewController = _touch };
        Window.MakeKeyAndVisible();
        _view.BecomeFirstResponder();

        StartPicture picture = new();
        if (_view.Screen is not null) picture.Place(_touch.View!);
        _files = new FilesPanel(_view.Input);
        _files.Place(_touch.View!);
        BenchmarkPanel benchmark = new();
        benchmark.Place(_touch.View!);

        _launcher = Start(_view, _files, benchmark);
        ConnectGame(_launcher, _touch, picture);
    }

    /// <summary>
    /// The touch controls come and go with the game; the start screen's picture makes room for it, or for a failure, and does not come back.
    /// </summary>
    private static void ConnectGame(GameLauncher launcher, PlayController touch, StartPicture picture)
    {
        launcher.GameStarted = kenshi =>
        {
            picture.Drop();
            touch.ShowControls(kenshi);
        };
        launcher.GameEnded = () =>
        {
            picture.Drop();
            touch.HideControls();
        };
    }

    /// <summary>
    /// Lets the game go on, at launch and on each return to the app.
    /// </summary>
    [Export("sceneWillEnterForeground:")]
    public void WillEnterForeground(UIScene scene)
    {
        _view?.Screen?.Return();
        _launcher?.InFront(true);
    }

    /// <summary>
    /// Stops the game before iOS allows no more GPU work.
    /// </summary>
    [Export("sceneDidEnterBackground:")]
    public void DidEnterBackground(UIScene scene)
    {
        _launcher?.InFront(false);
        _view?.Screen?.Leave();
    }

    /// <summary>
    /// The app is in front and nothing covers it: the player may have copied the Kenshi files meanwhile.
    /// </summary>
    [Export("sceneDidBecomeActive:")]
    public void DidBecomeActive(UIScene scene)
    {
        _view?.Input.ChangeFocus(true);
        _files?.AppInFront();
    }

    /// <summary>
    /// Something covers the app, or it is about to leave.
    /// </summary>
    [Export("sceneWillResignActive:")]
    public void WillResignActive(UIScene scene)
    {
        _touch?.LetGo();
        _view?.Input.ChangeFocus(false);
        _launcher?.Leaving();
    }

    /// <summary>
    /// Gives the game the phone's parts, then starts the test screen, when there is Metal, and the checks. What the launch asks for follows when they are
    /// over (<see cref="GameLauncher"/>).
    /// </summary>
    private static GameLauncher Start(GameView view, FilesPanel files, BenchmarkPanel benchmark)
    {
        // Before any thread: the packages are pointed at the libraries once, and the game reads some variables when a class is first used.
        NativeLibraries.Use();
        LaunchOptions options = LaunchOptions.Read(NSProcessInfo.ProcessInfo.Arguments, PhoneFolders.Documents);
        foreach ((string name, string value) in options.Variables) Environment.SetEnvironmentVariable(name, value);

        TestScreen? screen = view.Screen is { } display ? NewTestScreen(display) : null;
        GameThread? thread = screen is null ? null : new GameThread(screen);
        BenchmarkScreen bench = new(benchmark, files, changed: options.Game.Count > 0 || options.Variables.Count > 0);
        GameLauncher launcher = new(view, files, bench, thread, options);

        thread?.Start(
            error => view.BeginInvokeOnMainThread(() => launcher.Failed(error)),
            (code, error) => view.BeginInvokeOnMainThread(() => launcher.Ended(code, error)));
        CheckRun.Start(view.MetalDescription, passed => view.BeginInvokeOnMainThread(() =>
        {
            files.ShowChecks(passed);
            launcher.ChecksEnded();
        }));

        return launcher;
    }

    /// <summary>
    /// The test screen on <paramref name="display"/>, which the game gets as well.
    /// </summary>
    private static TestScreen NewTestScreen(PhoneDisplay display)
    {
        GamePlatform.Use(new GamePlatform
        {
            Folders = new PhoneFolders(),
            OpenAudio = PhoneAudio.TryOpen,
            OpenDisplay = (_, _, _) => display,
            OpenPage = WebPage.Open,
            FeedbackPage = ProblemReport.Page,
            FirstSettings = FirstSettings.Change,
            SettingsReady = DefaultsTest.Take,
            PausesWhenLeft = true,
        });

        return new TestScreen(display);
    }
}
