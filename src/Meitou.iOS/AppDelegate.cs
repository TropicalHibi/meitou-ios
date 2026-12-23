namespace Meitou.Ios;

/// <summary>
/// The application object's delegate. The window belongs to <see cref="SceneDelegate"/>, which Info.plist names.
/// </summary>
[Register("AppDelegate")]
public sealed class AppDelegate : UIApplicationDelegate
{
    /// <summary>
    /// Accepts the launch; the scene builds the window afterwards.
    /// </summary>
    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions) => true;
}
