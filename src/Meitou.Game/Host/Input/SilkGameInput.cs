using System.Numerics;
using Meitou.Game.Rendering.Upscalers;
using Silk.NET.Input;
using Silk.NET.Windowing;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Game.Host.Input;

/// <summary>
/// The desktop window's input: Silk.NET's keyboard and mouse with the host's own fixes (typed characters, layout names, clipboard, cursor).
/// </summary>
sealed class SilkGameInput : IGameInput
{
    /// <summary>
    /// The window the devices belong to.
    /// </summary>
    readonly IWindow _window;

    /// <summary>
    /// The window's devices, disposed with this.
    /// </summary>
    readonly IInputContext _context;

    /// <summary>
    /// The system cursor's shape.
    /// </summary>
    readonly FrameGenerationSetup.SystemPointer _cursor = new();

    /// <summary>
    /// The cursor mode the mouse was last given.
    /// </summary>
    CursorMode _cursorMode = CursorMode.Normal;

    /// <inheritdoc/>
    public event Action<SilkKey>? KeyDown;

    /// <inheritdoc/>
    public event Action<SilkKey>? KeyUp;

    /// <inheritdoc/>
    public event Action<char>? Typed;

    /// <inheritdoc/>
    public event Action<Vector2>? PointerMoved;

    /// <summary>
    /// Never raised: a mouse always travels.
    /// </summary>
    public event Action<Vector2>? PointerPlaced
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public event Action<SilkButton>? ButtonDown;

    /// <inheritdoc/>
    public event Action<SilkButton>? ButtonUp;

    /// <inheritdoc/>
    public event Action<float>? Scrolled;

    /// <inheritdoc/>
    public event Action<bool>? FocusChanged;

    /// <summary>
    /// Listens to every keyboard and mouse of <paramref name="context"/>, which it owns from here on, and to the window's focus.
    /// </summary>
    public SilkGameInput(IWindow window, IInputContext context)
    {
        _window = window;
        _context = context;

        foreach (var keyboard in context.Keyboards) Hook(keyboard);
        foreach (var mouse in context.Mice) Hook(mouse);
        window.FocusChanged += focused => FocusChanged?.Invoke(focused);
    }

    /// <inheritdoc/>
    public Vector2? Pointer
    {
        get => Mouse?.Position;
        set
        {
            if (Mouse is { } mouse && value is { } at) mouse.Position = at;
        }
    }

    /// <inheritdoc/>
    public Vector2? EdgePointer => WindowPointer.InWindow(_window);

    /// <inheritdoc/>
    public PointerKind PointerKind => Mouse is null ? PointerKind.None : PointerKind.System;

    /// <inheritdoc/>
    public string? Clipboard
    {
        get => Keyboard is { } keyboard ? ClipboardText.Read(keyboard) : null;
        set
        {
            if (Keyboard is { } keyboard && value is not null) keyboard.ClipboardText = value;
        }
    }

    /// <summary>
    /// The first keyboard, which the clipboard goes through.
    /// </summary>
    IKeyboard? Keyboard => _context.Keyboards.Count > 0 ? _context.Keyboards[0] : null;

    /// <summary>
    /// The first mouse, which the pointer is.
    /// </summary>
    IMouse? Mouse => _context.Mice.Count > 0 ? _context.Mice[0] : null;

    /// <inheritdoc/>
    public bool IsDown(SilkKey key) => _context.Keyboards.Any(k => k.IsKeyPressed(key));

    /// <inheritdoc/>
    public void SetCursor(bool visible, StandardCursor shape)
    {
        if (Mouse is not { } mouse) return;

        var mode = visible ? CursorMode.Normal : CursorMode.Hidden;
        if (mode != _cursorMode) mouse.Cursor.CursorMode = _cursorMode = mode;
        _cursor.Standard(_window, mouse.Cursor, shape);
    }

    /// <summary>
    /// Restores the cursor, then releases the devices it belongs to.
    /// </summary>
    public void Dispose()
    {
        _cursor.Dispose();
        _context.Dispose();
    }

    /// <summary>
    /// A keyboard's keys and text.
    /// </summary>
    void Hook(IKeyboard keyboard)
    {
        KeyboardLabels.Connect(_window);
        keyboard.KeyDown += (_, key, _) =>
        {
            KeyboardLabels.Refresh();
            KeyDown?.Invoke(key);
        };
        keyboard.KeyUp += (_, key, _) => KeyUp?.Invoke(key);
        TypedCharacters.Connect(_window, keyboard, value => Typed?.Invoke(value));
    }

    /// <summary>
    /// A mouse's pointer, buttons and wheel.
    /// </summary>
    void Hook(IMouse mouse)
    {
        mouse.MouseMove += (_, at) => PointerMoved?.Invoke(at);
        mouse.MouseDown += (_, button) => ButtonDown?.Invoke(button);
        mouse.MouseUp += (_, button) => ButtonUp?.Invoke(button);
        mouse.Scroll += (_, wheel) => Scrolled?.Invoke(wheel.Y);
    }
}
