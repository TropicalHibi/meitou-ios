namespace Meitou.Ios.Touch;

/// <summary>
/// The controls that can stand over the picture. The layout file holds their names: renaming one makes the player's file unreadable.
/// </summary>
internal enum ControlKind
{
    /// <summary>
    /// The button that hides the others and, held, opens the editor.
    /// </summary>
    Hide,

    /// <summary>
    /// The camera stick, whose place the cursor pad takes.
    /// </summary>
    Stick,

    /// <summary>
    /// Opens or closes iOS's keyboard.
    /// </summary>
    Keyboard,

    /// <summary>
    /// Enlarges the picture.
    /// </summary>
    Magnify,

    /// <summary>
    /// The selected characters stop.
    /// </summary>
    Stop,

    /// <summary>
    /// Turns the stick into the cursor pad.
    /// </summary>
    Cursor,

    /// <summary>
    /// Held, a tap is the right mouse button.
    /// </summary>
    RightClick,

    /// <summary>
    /// Pauses the game, or lets it run.
    /// </summary>
    Pause,

    /// <summary>
    /// The first of the game's three speeds.
    /// </summary>
    Speed1,

    /// <summary>
    /// The second speed.
    /// </summary>
    Speed2,

    /// <summary>
    /// The third speed.
    /// </summary>
    Speed3,

    /// <summary>
    /// The selected character's inventory.
    /// </summary>
    Inventory,

    /// <summary>
    /// The map.
    /// </summary>
    Map,

    /// <summary>
    /// Saves over the save being played.
    /// </summary>
    Save,

    /// <summary>
    /// Holds the Shift key.
    /// </summary>
    Shift,

    /// <summary>
    /// Holds the Ctrl key.
    /// </summary>
    Ctrl,

    /// <summary>
    /// Holds the Alt key.
    /// </summary>
    Alt,

    /// <summary>
    /// Held, an order is an attack move.
    /// </summary>
    AttackMove,

    /// <summary>
    /// Turns the camera to the left.
    /// </summary>
    TurnLeft,

    /// <summary>
    /// Turns the camera to the right.
    /// </summary>
    TurnRight,
}
