namespace Meitou.Ios.Display;

/// <summary>
/// Web pages, in the phone's browser.
/// </summary>
internal static class WebPage
{
    /// <summary>
    /// Opens <paramref name="page"/>. From any thread.
    /// </summary>
    public static void Open(Uri page) => UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        UIApplication.SharedApplication.OpenUrl(new NSUrl(page.AbsoluteUri), new UIApplicationOpenUrlOptions(), opened =>
        {
            if (!opened) Console.WriteLine($"phone     iOS did not open {page.Host}");
        }));
}
