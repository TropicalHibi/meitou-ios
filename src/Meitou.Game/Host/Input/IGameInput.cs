using System.Numerics;
using Meitou.Game.Ui;
using Silk.NET.Input;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Game.Host.Input;

/// <summary>
/// The display's keys, text and pointer. Keys and buttons keep Silk.NET's names: the engine's own lack some the loop uses (Command, keypad
/// Enter). Positions are in points. Every event is raised on the loop's thread, from inside the display's HandleEvents, in the order it happened;
/// <see cref="IsDown"/> and <see cref="Pointer"/> then show the state at that event. An input made of controls on the screen releases every key and
/// button it holds before it raises <see cref="FocusChanged"/> with false.
/// </summary>
internal interface IGameInput : IDisposable
{
    /// <summary>
    /// A key went down, once a press.
    /// </summary>
    event Action<SilkKey>? KeyDown;

    /// <summary>
    /// A key went up.
    /// </summary>
    event Action<SilkKey>? KeyUp;

    /// <summary>
    /// Typed text, one UTF-16 code unit at a time.
    /// </summary>
    event Action<char>? Typed;

    /// <summary>
    /// The pointer moved to a position.
    /// </summary>
    event Action<Vector2>? PointerMoved;

    /// <summary>
    /// The pointer was put somewhere without travelling there (a finger came down): it hovers there, and the camera does not turn by the distance.
    /// </summary>
    event Action<Vector2>? PointerPlaced;

    /// <summary>
    /// A button went down at <see cref="Pointer"/>.
    /// </summary>
    event Action<SilkButton>? ButtonDown;

    /// <summary>
    /// A button went up at <see cref="Pointer"/>.
    /// </summary>
    event Action<SilkButton>? ButtonUp;

    /// <summary>
    /// The wheel turned, in notches (positive: zoom in).
    /// </summary>
    event Action<float>? Scrolled;

    /// <summary>
    /// The game came to the front (true) or left it (false).
    /// </summary>
    event Action<bool>? FocusChanged;

    /// <summary>
    /// The key is held now.
    /// </summary>
    bool IsDown(SilkKey key);

    /// <summary>
    /// Where the pointer is now; null: there is no pointer. Set to hold it in place while the camera turns: the next movement starts from there.
    /// </summary>
    Vector2? Pointer { get; set; }

    /// <summary>
    /// The pointer as a fraction (0 to 1) of the window for edge scrolling; null outside it, unfocused, or without a mouse.
    /// </summary>
    Vector2? EdgePointer { get; }

    /// <summary>
    /// How the pointer is shown now.
    /// </summary>
    PointerKind PointerKind { get; }

    /// <summary>
    /// Shows or hides the system cursor and sets its shape; repeated calls with the same values do nothing.
    /// </summary>
    void SetCursor(bool visible, StandardCursor shape);

    /// <summary>
    /// The clipboard's text; null when it holds none. Setting null changes nothing.
    /// </summary>
    string? Clipboard { get; set; }

    /// <summary>
    /// What the interface needs now, told once a frame. An input made of controls on the screen shows and hides them by it; others need nothing.
    /// </summary>
    void ShowNeeds(InterfaceNeeds needs)
    {
    }
}

/// <summary>
/// How a pointer is shown.
/// </summary>
internal enum PointerKind
{
    /// <summary>
    /// Not at all: there is no mouse, or a finger points.
    /// </summary>
    None,

    /// <summary>
    /// By the system, or by the game when Hardware mouse is off.
    /// </summary>
    System,

    /// <summary>
    /// Always by the game: the system has no cursor to show.
    /// </summary>
    Drawn,
}
