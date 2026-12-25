using Meitou.Content;
using Meitou.Data.Ogre;
using Meitou.Game.Host;
using Meitou.Game.Rendering.Metal;
using Meitou.Game.Rendering.Overlays;
using Meitou.Ios.Display;

namespace Meitou.Ios.Start;

/// <summary>
/// The first picture: the game's own loading screen with one of Kenshi's pictures and tips, and nothing loading behind it. It stays as long as the app runs.
/// </summary>
internal static class LoadingPicture
{
    /// <summary>
    /// Seconds the bar takes to fill.
    /// </summary>
    private const double BarSeconds = 60;

    /// <summary>
    /// The frames after which the picture counts as shown.
    /// </summary>
    private const int FramesToShow = 120;

    /// <summary>
    /// Draws the screen with the files of <paramref name="install"/>. Does not return.
    /// </summary>
    public static void Run(PhoneDisplay display, GameInstall install, Action shown)
    {
        AssetLocator assets = new(install);
        using MetalContext context = new(display);
        using DebugOverlay overlay = DebugOverlay.TryCreate(context, assets.Find) ?? throw new FileNotFoundException("Kenshi's font was not found.");

        LoadingPictures pictures = LoadingPictures.Find(assets.Find, [], []);
        Console.WriteLine($"phone     {pictures.Numbered.Count} loading pictures");
        using LoadingScreen screen = LoadingScreen.Create(overlay, assets.Find, install.DataDirectory, faithful: false, pictures, _ => false);
        screen.Step("first picture", 0, 1, BarSeconds);

        Draw(new MetalLoadingCanvas(context, display, overlay, () => "picture"), screen, shown);
    }

    /// <summary>
    /// Frame after frame.
    /// </summary>
    private static void Draw(MetalLoadingCanvas canvas, LoadingScreen screen, Action shown)
    {
        int frames = 0;
        while (true)
        {
            canvas.HandleEvents();
            var size = canvas.FramebufferSize;
            if (!canvas.BeginLoadingFrame(size.X, size.Y))
            {
                Thread.Sleep(1);
                continue;
            }

            screen.Draw(size.X, size.Y);
            canvas.PresentLoadingFrame();
            if (++frames == FramesToShow) shown();
        }
    }
}
