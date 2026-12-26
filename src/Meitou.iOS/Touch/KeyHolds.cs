using Meitou.Game.Host.Input;

namespace Meitou.Ios.Touch;

/// <summary>
/// Holds a key for as long as anything on the screen holds it: the same key can be in the game's picture and among the player's own buttons. Main thread.
/// </summary>
internal sealed class KeyHolds(PlayerKeys keys)
{
    /// <summary>
    /// What holds a key (a finger or a button), and which.
    /// </summary>
    private readonly Dictionary<nint, (InputAction? Action, KeyModifiers Modifier)> _held = [];

    /// <summary>
    /// <paramref name="holder"/> holds the key of <paramref name="action"/>, or without one <paramref name="modifier"/>, instead of what it held before.
    /// </summary>
    public void Hold(nint holder, InputAction? action, KeyModifiers modifier = KeyModifiers.None)
    {
        Release(holder);
        _held[holder] = (action, modifier);
        if (action is { } known) keys.Press(known);
        else keys.Press(modifier);
    }

    /// <summary>
    /// <paramref name="holder"/> lets go of its key, which stays held while something else holds it too.
    /// </summary>
    public void Release(nint holder)
    {
        if (!_held.Remove(holder, out var key) || _held.ContainsValue(key)) return;

        if (key.Action is { } action) keys.Release(action);
        else keys.Release(key.Modifier);
    }

    /// <summary>
    /// Lets go of everything.
    /// </summary>
    public void LetGo()
    {
        foreach (nint holder in _held.Keys.ToArray()) Release(holder);
        keys.ReleaseAll();
    }
}
