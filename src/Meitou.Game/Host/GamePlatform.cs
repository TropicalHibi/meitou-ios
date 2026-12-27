using Meitou.Game.Audio;
#if MEITOU_METAL
using Meitou.Game.Rendering.Metal;
#endif
using Meitou.Simulation.Saving;

namespace Meitou.Game.Host;

/// <summary>
/// What the system the game runs on supplies: the desktop's, unless <see cref="Use"/> replaced it.
/// </summary>
internal sealed class GamePlatform
{
    /// <summary>
    /// The platform in use.
    /// </summary>
    public static GamePlatform Current { get; private set; } = new();

    /// <summary>
    /// Where the logs and the pictures go.
    /// </summary>
    public IGameFolders Folders { get; init; } = new DesktopFolders();

    /// <summary>
    /// Opens the sound output.
    /// </summary>
    public OpenAudioOutput OpenAudio { get; init; } = AudioOutput.TryOpen;

    /// <summary>
    /// Opens a web page; null where the system opens one by its address alone, as the desktop does.
    /// </summary>
    public Action<Uri>? OpenPage { get; init; }

    /// <summary>
    /// The page the Feedback button opens instead of Meitou's own form; null for the form.
    /// </summary>
    public Func<Uri>? FeedbackPage { get; init; }

    /// <summary>
    /// Changes the game's default settings to those a first start has here, which Restore defaults then brings back; null where they are the game's own,
    /// as on the desktop.
    /// </summary>
    public Action<UserConfig>? FirstSettings { get; init; }

    /// <summary>
    /// Told of the settings menu once it is made and has the saved settings; null: nobody.
    /// </summary>
    public Action<SettingsMenu>? SettingsReady { get; init; }

    /// <summary>
    /// A game played alone pauses when it loses the focus, as if the player had paused it (a phone's app that is left). Not on the desktop.
    /// </summary>
    public bool PausesWhenLeft { get; init; }

#if MEITOU_METAL
    /// <summary>
    /// Opens the display of a run on the Metal path.
    /// </summary>
    public OpenMetalDisplay OpenDisplay { get; init; } = MetalDisplay.Open;
#endif

    /// <summary>
    /// Replaces the desktop's platform. Called before the game's entry point, which opens the log first of all.
    /// </summary>
    public static void Use(GamePlatform platform) => Current = platform;

    #region Saving when the game is left

    /// <summary>
    /// The slot of the saves a platform asks for: none of the autosaves, the quicksave or the player's own.
    /// </summary>
    private const string LeaveSlot = "autosave-left";

    /// <summary>
    /// Who asked for a save that the game has not taken yet; null: nobody.
    /// </summary>
    private Action<bool>? _saveAsked;

    /// <summary>
    /// The folder of the saves a platform asks for, under <paramref name="root"/> (default <see cref="QuickSave.DefaultRoot"/>).
    /// </summary>
    public static string LeaveFolder(string? root = null) => Path.Combine(root ?? QuickSave.DefaultRoot, LeaveSlot);

    /// <summary>
    /// Asks the game to save into <see cref="LeaveFolder"/> between two of its next ticks, since the system may end the game soon (a phone's app that is
    /// left). From any thread. <paramref name="finished"/> is called once, on any thread: true when the save is on disk, false when there is none. The
    /// desktop never asks.
    /// </summary>
    public void AskForSave(Action<bool> finished) => Interlocked.Exchange(ref _saveAsked, finished)?.Invoke(false);

    /// <summary>
    /// Takes the save that was asked for: who takes it tells the one who asked how it went. Null when nothing is asked for.
    /// </summary>
    public Action<bool>? TakeSaveAsked() => Interlocked.Exchange(ref _saveAsked, null);

    #endregion
}
