using System.Numerics;
using Meitou.Game.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// The keys that the game draws in its picture (<see cref="InterfaceNeeds.Keys"/>): each is held while a finger is on it, so that another finger can
/// tap with Shift or Ctrl held. Main thread.
/// </summary>
internal sealed class ScreenKeys(PlayerKeys keys)
{
    /// <summary>
    /// The fingers on keys, and the key each came down on.
    /// </summary>
    private readonly Dictionary<nint, ScreenKey> _fingers = [];

    /// <summary>
    /// The keys drawn now.
    /// </summary>
    private IReadOnlyList<ScreenKey> _shown = [];

    /// <summary>
    /// Takes the keys that are drawn now, and lets go of those that are gone.
    /// </summary>
    public void Show(IReadOnlyList<ScreenKey> shown)
    {
        _shown = shown;
        foreach ((nint finger, ScreenKey held) in _fingers.ToArray())
        {
            if (!shown.Any(key => Same(key, held))) Release(finger);
        }
    }

    /// <summary>
    /// A finger came down at a <paramref name="part"/> of the picture (0 to 1); false when there is no key.
    /// </summary>
    public bool Begin(nint finger, Vector2 part)
    {
        foreach (ScreenKey key in _shown)
        {
            if (!key.Part.Contains(part.X, part.Y)) continue;

            _fingers[finger] = key;
            if (key.Action is { } action) keys.Press(action);
            else keys.Press(key.Modifier);
            return true;
        }

        return false;
    }

    /// <summary>
    /// A finger lifted; false when it came down beside the keys.
    /// </summary>
    public bool End(nint finger)
    {
        if (!_fingers.ContainsKey(finger)) return false;

        Release(finger);
        return true;
    }

    /// <summary>
    /// Lets go of every key.
    /// </summary>
    public void LetGo()
    {
        foreach (nint finger in _fingers.Keys.ToArray()) Release(finger);
    }

    /// <summary>
    /// Lets go of a finger's key, unless another finger is on it too.
    /// </summary>
    private void Release(nint finger)
    {
        _fingers.Remove(finger, out ScreenKey held);
        if (_fingers.Values.Any(key => Same(key, held))) return;

        if (held.Action is { } action) keys.Release(action);
        else keys.Release(held.Modifier);
    }

    /// <summary>
    /// Whether two are the same key, wherever it is drawn.
    /// </summary>
    private static bool Same(ScreenKey one, ScreenKey other) => (one.Action, one.Modifier) == (other.Action, other.Modifier);
}
