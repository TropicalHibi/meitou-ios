using Meitou.Game.Audio;
#if MEITOU_METAL
using Meitou.Game.Rendering.Metal;
#endif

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
}
