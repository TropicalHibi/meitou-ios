using Meitou.Data.Save;
using Meitou.Game.Audio;
using Meitou.Game.Host;
using Meitou.Simulation.Saving;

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

    [Fact]
    public void The_game_runs_on_when_its_window_loses_the_focus()
    {
        Assert.False(GamePlatform.Current.PausesWhenLeft);
    }

    [Fact]
    public void A_save_the_platform_asks_for_has_its_own_slot_and_is_taken_once()
    {
        string root = Path.Combine(Path.GetTempPath(), "saves");
        string[] others = [QuickSave.Folder(root), QuickSave.PlayerFolder(root),
            .. Enumerable.Range(0, QuickSave.AutosaveSlots).Select(slot => QuickSave.AutosaveFolder(slot, root))];
        Assert.DoesNotContain(GamePlatform.LeaveFolder(root), others);
        Assert.False(SaveCatalog.IsTempDirectory(Path.GetFileName(GamePlatform.LeaveFolder(root))));

        var platform = new GamePlatform();
        Assert.Null(platform.TakeSaveAsked());

        var answers = new List<string>();
        platform.AskForSave(written => answers.Add($"first {written}"));
        platform.AskForSave(written => answers.Add($"second {written}"));
        platform.TakeSaveAsked()!(true);

        Assert.Equal(["first False", "second True"], answers);
        Assert.Null(platform.TakeSaveAsked());
    }

#if MEITOU_METAL
    [Fact]
    public void The_Metal_path_opens_the_desktop_window()
    {
        Assert.Equal(Meitou.Game.Rendering.Metal.MetalDisplay.Open, GamePlatform.Current.OpenDisplay);
    }
#endif
}
