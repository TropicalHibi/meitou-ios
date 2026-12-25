using System.Collections.Concurrent;
using System.Numerics;
using Meitou.Game.Host.Input;
using Silk.NET.Input;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Ios.Input;

/// <summary>
/// The game's input, made of what any number of senders post (the keyboard, a tap, a control on the screen): the posts are taken from any thread and
/// raised in their order on the game thread. It keeps the pointer's position itself, because an iPhone has no pointer.
/// </summary>
internal sealed class PhoneInput(Func<string?> readClipboard, Action<string> writeClipboard) : IGameInput
{
    /// <summary>
    /// What was posted and not raised yet.
    /// </summary>
    private readonly ConcurrentQueue<Action> _posted = new();

    /// <summary>
    /// The keys held as of the last event raised.
    /// </summary>
    private readonly HashSet<SilkKey> _keys = [];

    /// <summary>
    /// The buttons held as of the last event raised.
    /// </summary>
    private readonly HashSet<SilkButton> _buttons = [];

    /// <inheritdoc/>
    public event Action<SilkKey>? KeyDown;

    /// <inheritdoc/>
    public event Action<SilkKey>? KeyUp;

    /// <inheritdoc/>
    public event Action<char>? Typed;

    /// <inheritdoc/>
    public event Action<Vector2>? PointerMoved;

    /// <inheritdoc/>
    public event Action<Vector2>? PointerPlaced;

    /// <inheritdoc/>
    public event Action<SilkButton>? ButtonDown;

    /// <inheritdoc/>
    public event Action<SilkButton>? ButtonUp;

    /// <inheritdoc/>
    public event Action<float>? Scrolled;

    /// <inheritdoc/>
    public event Action<bool>? FocusChanged;

    /// <inheritdoc/>
    public Vector2? Pointer { get; set; }

    /// <summary>
    /// None: a finger does not scroll at the screen's edge.
    /// </summary>
    public Vector2? EdgePointer => null;

    /// <summary>
    /// None: a finger points.
    /// </summary>
    public PointerKind PointerKind => PointerKind.None;

    /// <inheritdoc/>
    public string? Clipboard
    {
        get => readClipboard();
        set
        {
            if (value is not null) writeClipboard(value);
        }
    }

    #region Posting, from any thread

    /// <summary>
    /// A key went down; ignored while it is held.
    /// </summary>
    public void PressKey(SilkKey key) => _posted.Enqueue(() =>
    {
        if (_keys.Add(key)) KeyDown?.Invoke(key);
    });

    /// <summary>
    /// A key went up; ignored when it is not held.
    /// </summary>
    public void ReleaseKey(SilkKey key) => _posted.Enqueue(() => RaiseKeyUp(key));

    /// <summary>
    /// Text was typed.
    /// </summary>
    public void TypeText(string text) => _posted.Enqueue(() =>
    {
        foreach (char unit in text) Typed?.Invoke(unit);
    });

    /// <summary>
    /// The pointer moves by a distance in points, from where it is by then. Without a pointer it does nothing.
    /// </summary>
    public void MovePointer(Vector2 distance) => _posted.Enqueue(() =>
    {
        if (Pointer is not { } from) return;

        Pointer = from + distance;
        PointerMoved?.Invoke(from + distance);
    });

    /// <summary>
    /// A button went down where the pointer is; ignored while it is held.
    /// </summary>
    public void PressButton(SilkButton button) => _posted.Enqueue(() => RaiseButtonDown(button));

    /// <summary>
    /// A button went up; ignored when it is not held.
    /// </summary>
    public void ReleaseButton(SilkButton button) => _posted.Enqueue(() => RaiseButtonUp(button));

    /// <summary>
    /// A finger tapped at a position in points: a click of the left button there.
    /// </summary>
    public void Tap(Vector2 at) => _posted.Enqueue(() =>
    {
        Pointer = at;
        PointerPlaced?.Invoke(at);
        RaiseButtonDown(SilkButton.Left);
        RaiseButtonUp(SilkButton.Left);
    });

    /// <summary>
    /// The wheel turned, in notches (positive: zoom in).
    /// </summary>
    public void Scroll(float notches) => _posted.Enqueue(() => Scrolled?.Invoke(notches));

    /// <summary>
    /// The app came to the front or something covers it (a call, the Control Centre, another app). What is held is released before the game hears
    /// that it lost the focus, since its release may never come.
    /// </summary>
    public void ChangeFocus(bool focused) => _posted.Enqueue(() =>
    {
        if (!focused) ReleaseAll();
        FocusChanged?.Invoke(focused);
    });

    #endregion

    #region On the game thread

    /// <summary>
    /// Raises what was posted, in order.
    /// </summary>
    public void RaiseEvents()
    {
        while (_posted.TryDequeue(out Action? raise)) raise();
    }

    /// <inheritdoc/>
    public bool IsDown(SilkKey key) => _keys.Contains(key);

    /// <summary>
    /// Nothing: there is no system cursor.
    /// </summary>
    public void SetCursor(bool visible, StandardCursor shape)
    {
    }

    /// <summary>
    /// Forgets who listens, so that the game can take the input over from the test screen. The input itself lasts as long as the app.
    /// </summary>
    public void Dispose()
    {
        (KeyDown, KeyUp, Typed, PointerMoved, PointerPlaced) = (null, null, null, null, null);
        (ButtonDown, ButtonUp, Scrolled, FocusChanged) = (null, null, null, null);
    }

    /// <summary>
    /// Lets go of every key and button.
    /// </summary>
    private void ReleaseAll()
    {
        foreach (SilkKey key in _keys.ToArray()) RaiseKeyUp(key);
        foreach (SilkButton button in _buttons.ToArray()) RaiseButtonUp(button);
    }

    /// <summary>
    /// Lets go of a held key.
    /// </summary>
    private void RaiseKeyUp(SilkKey key)
    {
        if (_keys.Remove(key)) KeyUp?.Invoke(key);
    }

    /// <summary>
    /// Presses a button that is not held.
    /// </summary>
    private void RaiseButtonDown(SilkButton button)
    {
        if (_buttons.Add(button)) ButtonDown?.Invoke(button);
    }

    /// <summary>
    /// Lets go of a held button.
    /// </summary>
    private void RaiseButtonUp(SilkButton button)
    {
        if (_buttons.Remove(button)) ButtonUp?.Invoke(button);
    }

    #endregion
}
