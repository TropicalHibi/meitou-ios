namespace Meitou.Ios.Start;

/// <summary>
/// What the app can do with the player's Kenshi files. The last three take the screen for the rest of the launch.
/// </summary>
internal enum StartStep
{
    /// <summary>
    /// Has Metal compile the game's shaders.
    /// </summary>
    Shaders,

    /// <summary>
    /// The game's loading screen alone.
    /// </summary>
    Picture,

    /// <summary>
    /// The game with one character on a flat floor.
    /// </summary>
    Floor,

    /// <summary>
    /// The game's normal start, to its main menu.
    /// </summary>
    Menu,
}
