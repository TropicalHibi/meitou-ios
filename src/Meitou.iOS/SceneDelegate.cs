using Meitou.Ios.Checks;

namespace Meitou.Ios;

/// <summary>
/// Owns the app's one window and stops drawing while the app is in the background, where iOS does not allow GPU work.
/// </summary>
[Register("SceneDelegate")]
public sealed class SceneDelegate : UIResponder, IUIWindowSceneDelegate
{
    /// <summary>
    /// The view that fills the window, once the scene is connected.
    /// </summary>
    private MetalView? _view;

    /// <summary>
    /// The scene's window, which UIKit reads through this property.
    /// </summary>
    [Export("window")]
    public UIWindow? Window { get; set; }

    /// <summary>
    /// Builds the window when the scene appears, and starts the checks the first time.
    /// </summary>
    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        if (scene is not UIWindowScene windowScene || _view is not null) return;

        _view = new MetalView();
        Window = new UIWindow(windowScene) { RootViewController = new UIViewController { View = _view } };
        Window.MakeKeyAndVisible();

        CheckRun.Start(_view);
    }

    /// <summary>
    /// Starts drawing, at launch and on each return to the app.
    /// </summary>
    [Export("sceneWillEnterForeground:")]
    public void WillEnterForeground(UIScene scene) => _view?.SetDrawing(true);

    /// <summary>
    /// Stops drawing.
    /// </summary>
    [Export("sceneDidEnterBackground:")]
    public void DidEnterBackground(UIScene scene) => _view?.SetDrawing(false);
}
