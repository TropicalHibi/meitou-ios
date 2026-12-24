using Meitou.Game.Audio;
using Meitou.Game.Host;

namespace Meitou.Tests.Host;

/// <summary>
/// What the desktop game runs on when nothing replaced its platform.
/// </summary>
public class GamePlatformTests
{
    [Fact]
    public void The_logs_are_beside_the_executable()
    {
        Assert.Equal(AppContext.BaseDirectory, GamePlatform.Current.Folders.Logs);
    }

    [Fact]
    public void Screenshots_go_to_the_pictures_folder()
    {
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string? expected = pictures.Length > 0 ? Path.Combine(pictures, "Meitou")
            : home.Length > 0 ? Path.Combine(home, "Pictures", "Meitou")
            : null;

        Assert.Equal(expected, GamePlatform.Current.Folders.Pictures);
        Assert.Equal(expected, GameScreenshots.PicturesFolder());
    }

    [Fact]
    public void Sound_is_played_through_OpenAL()
    {
        Assert.Equal(AudioOutput.TryOpen, GamePlatform.Current.OpenAudio);
    }

#if MEITOU_METAL
    [Fact]
    public void The_Metal_path_opens_the_desktop_window()
    {
        Assert.Equal(Meitou.Game.Rendering.Metal.MetalDisplay.Open, GamePlatform.Current.OpenDisplay);
    }
#endif
}
