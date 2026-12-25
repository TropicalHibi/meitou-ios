using System.Collections.Concurrent;
using System.Numerics;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Silk.NET.Input;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Ios.Input;

/// <summary>
/// The game's input, made of what any number of senders post (the keyboard, a tap, a control on the screen): the posts are taken from any thread and
/// raised in their order on the game thread. It keeps the pointer's position itself, because an iPhone has no pointer.
/// </summary>
internal sealed class PhoneInput(Func<string?> readClipboard, Action<string> writeClipboard, TimeProvider? clock = null) : IGameInput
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

    /// <summary>
    /// The clock that times how long a button is held.
    /// </summary>
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>
    /// When the last button press was raised.
    /// </summary>
    private long _pressed;

    /// <summary>
    /// How long that button stays down before what is posted next is raised; null while nothing waits (<see cref="Hold"/>).
    /// </summary>
    private TimeSpan? _hold;

    /// <summary>
    /// The events of this frame are over: what is posted next waits until the game begins another.
    /// </summary>
    private bool _frameEnded;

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

    /// <summary>
    /// What the game's interface needs has changed. Raised on the game thread.
    /// </summary>
    public event Action<InterfaceNeeds>? NeedsChanged;

    /// <summary>
    /// What the interface needed last. Game thread.
    /// </summary>
    private InterfaceNeeds _needs;

    /// <inheritdoc/>
    public Vector2? Pointer { get; set; }

    /// <summary>
    /// None: a finger does not scroll at the screen's edge.
    /// </summary>
    public Vector2? EdgePointer => null;

    /// <summary>
    /// None while a finger points; the game draws the pointer once the cursor pad has moved it.
    /// </summary>
    public PointerKind PointerKind { get; private set; } = PointerKind.None;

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
    /// The pointer moves to a position in points, by the way in between: what is held is dragged there.
    /// </summary>
    public void MovePointerTo(Vector2 at) => _posted.Enqueue(() =>
    {
        (Pointer, PointerKind) = (at, PointerKind.None);
        PointerMoved?.Invoke(at);
    });

    /// <summary>
    /// The cursor pad moves the pointer by a distance in points, from where it is by then or else from the middle, and as far as the edges of a
    /// <paramref name="screen"/> of that size. It is drawn from then on, until a finger points.
    /// </summary>
    public void MoveCursor(Vector2 distance, Vector2 screen) => _posted.Enqueue(() =>
    {
        Vector2 at = Vector2.Clamp((Pointer ?? screen / 2) + distance, Vector2.Zero, screen);
        (Pointer, PointerKind) = (at, PointerKind.Drawn);
        PointerMoved?.Invoke(at);
    });

    /// <summary>
    /// The pointer is no longer drawn, and stays where it is.
    /// </summary>
    public void HideCursor() => _posted.Enqueue(() => PointerKind = PointerKind.None);

    /// <summary>
    /// A finger points at a position in points, without the way from where the pointer was.
    /// </summary>
    public void PlacePointer(Vector2 at) => _posted.Enqueue(() => RaisePlaced(at));

    /// <summary>
    /// What is posted from here on is raised with the next frame's events: the game's interface looks at the pointer once a frame, so a press has to be
    /// drawn before the pointer moves on.
    /// </summary>
    public void NextFrame() => _posted.Enqueue(() => _frameEnded = true);

    /// <summary>
    /// A button went down where the pointer is; ignored while it is held.
    /// </summary>
    public void PressButton(SilkButton button) => _posted.Enqueue(() => RaiseButtonDown(button));

    /// <summary>
    /// A button went up; ignored when it is not held.
    /// </summary>
    public void ReleaseButton(SilkButton button) => _posted.Enqueue(() => RaiseButtonUp(button));

    /// <summary>
    /// What is posted from here on waits until the button pressed last was down for <paramref name="time"/> and the game has drawn a frame after that. The
    /// game times how long a button is held itself, so only its own thread can tell that a slow frame did not swallow the hold.
    /// </summary>
    public void Hold(TimeSpan time) => _posted.Enqueue(() => _hold = time);

    /// <summary>
    /// A finger tapped at a position in points: a click there.
    /// </summary>
    public void Tap(Vector2 at, SilkButton button = SilkButton.Left) => _posted.Enqueue(() =>
    {
        RaisePlaced(at);
        RaiseButtonDown(button);
        RaiseButtonUp(button);
    });

    /// <summary>
    /// A click where the pointer is.
    /// </summary>
    public void Click(SilkButton button) => _posted.Enqueue(() =>
    {
        RaiseButtonDown(button);
        RaiseButtonUp(button);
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
    /// Raises what was posted, in order, up to the next <see cref="NextFrame"/> or <see cref="Hold"/>. Only a call that begins a frame
    /// (<paramref name="newFrame"/>) goes on after one of those: the game also takes events in the middle of a slow frame, before its interface has seen
    /// the earlier ones.
    /// </summary>
    public void RaiseEvents(bool newFrame = true)
    {
        if (newFrame) _frameEnded = false;

        if (newFrame && _hold is { } time && _clock.GetElapsedTime(_pressed) >= time)
        {
            // The time is over, but the game sees that in the course of this frame only.
            _hold = null;
            _frameEnded = true;
        }

        while (!_frameEnded && _hold is null && _posted.TryDequeue(out Action? raise)) raise();
    }

    /// <inheritdoc/>
    public bool IsDown(SilkKey key) => _keys.Contains(key);

    /// <summary>
    /// Nothing: there is no system cursor.
    /// </summary>
    public void SetCursor(bool visible, StandardCursor shape)
    {
    }

    /// <inheritdoc/>
    public void ShowNeeds(InterfaceNeeds needs)
    {
        // The game does not draw its text field in every frame.
        if (needs.Typing && needs.Field is null && _needs.Typing) needs = needs with { Field = _needs.Field };
        if (needs == _needs) return;

        _needs = needs;
        NeedsChanged?.Invoke(needs);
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
    /// Puts the pointer somewhere.
    /// </summary>
    private void RaisePlaced(Vector2 at)
    {
        (Pointer, PointerKind) = (at, PointerKind.None);
        PointerPlaced?.Invoke(at);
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
        if (!_buttons.Add(button)) return;

        _pressed = _clock.GetTimestamp();
        ButtonDown?.Invoke(button);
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
