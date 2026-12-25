using Meitou.Game.Host;
using Meitou.Ios.Audio;
using Meitou.Ios.Checks;
using Meitou.Ios.Display;
using Meitou.Ios.Files;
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
    /// The panel about the player's Kenshi files, over the view.
    /// </summary>
    private FilesPanel? _files;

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
        Window = new UIWindow(windowScene) { RootViewController = new UIViewController { View = _view } };
        Window.MakeKeyAndVisible();
        _view.BecomeFirstResponder();

        _files = new FilesPanel(_view.Input);
        _files.Place(_view);

        Start(_view);
    }

    /// <summary>
    /// Lets the game go on, at launch and on each return to the app.
    /// </summary>
    [Export("sceneWillEnterForeground:")]
    public void WillEnterForeground(UIScene scene) => _view?.Screen?.Return();

    /// <summary>
    /// Stops the game before iOS allows no more GPU work.
    /// </summary>
    [Export("sceneDidEnterBackground:")]
    public void DidEnterBackground(UIScene scene) => _view?.Screen?.Leave();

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
    public void WillResignActive(UIScene scene) => _view?.Input.ChangeFocus(false);

    /// <summary>
    /// Gives the game the phone's parts, then starts the test screen, when there is Metal, and the checks.
    /// </summary>
    private static void Start(GameView view)
    {
        TestScreen? screen = null;
        if (view.Screen is { } display)
        {
            GamePlatform.Use(new GamePlatform
            {
                Folders = new PhoneFolders(),
                OpenAudio = PhoneAudio.TryOpen,
                OpenDisplay = (_, _, _) => display,
            });
            screen = new TestScreen(display);
            screen.Start(error => view.BeginInvokeOnMainThread(() => view.ShowFailure(error.ToString())));
        }

        CheckRun.Start(view.MetalDescription, passed => screen?.ShowResult(passed));
    }
}
