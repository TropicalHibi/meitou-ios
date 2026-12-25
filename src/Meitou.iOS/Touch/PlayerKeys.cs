using Meitou.Content;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Ios.Input;
using EngineButton = Meitou.Game.Host.Input.MouseButton;
using EngineKey = Meitou.Game.Host.Input.Key;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Ios.Touch;

/// <summary>
/// Presses the keys and buttons the player has bound to the game's actions: those of Kenshi's <c>controls.cfg</c> and of the saved settings, which are read
/// again after each change. Main thread.
/// </summary>
internal sealed class PlayerKeys(PhoneInput input)
{
    /// <summary>
    /// The keyboard's name for each key of the game.
    /// </summary>
    private static readonly Dictionary<EngineKey, SilkKey> KeyNames = NameKeys();

    /// <summary>
    /// What is pressed for each action that is held.
    /// </summary>
    private readonly Dictionary<InputAction, (SilkKey[] Keys, SilkButton? Button)> _held = [];

    /// <summary>
    /// The modifiers held by themselves.
    /// </summary>
    private readonly HashSet<KeyModifiers> _modifiers = [];

    /// <summary>
    /// The bindings as last read; the game's defaults until then.
    /// </summary>
    private InputBindings _bindings = new();

    /// <summary>
    /// The player's Kenshi folder; null until the game starts.
    /// </summary>
    private string? _kenshi;

    /// <summary>
    /// The settings file.
    /// </summary>
    private string _settings = "";

    /// <summary>
    /// When the settings read last were written.
    /// </summary>
    private DateTime _settingsWritten;

    #region Reading the bindings

    /// <summary>
    /// Takes the bindings of the Kenshi files in <paramref name="kenshi"/> and of the file <paramref name="settings"/>, which may not be there yet.
    /// </summary>
    public void Use(string kenshi, string settings)
    {
        (_kenshi, _settings) = (kenshi, settings);
        Read(File.GetLastWriteTimeUtc(settings));
    }

    /// <summary>
    /// Reads the bindings again if the settings were saved since.
    /// </summary>
    private void Refresh()
    {
        if (_kenshi is null) return;

        DateTime written = File.GetLastWriteTimeUtc(_settings);
        if (written != _settingsWritten) Read(written);
    }

    /// <summary>
    /// Reads the bindings as the game does when it starts. Files that cannot be read now leave the bindings as they are, and the log says so: a touch must
    /// not end the app, and the next one tries again.
    /// </summary>
    private void Read(DateTime written)
    {
        try
        {
            InputBindings read = new();
            GameBoot.UseSavedBindings(read, GameInstall.Open(_kenshi!), UserConfig.LoadFrom(_settings, [], readOnly: true), []);
            (_bindings, _settingsWritten) = (read, written);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Console.WriteLine($"touch     the player's keys could not be read: {error.Message}");
        }
    }

    #endregion

    #region Pressing

    /// <summary>
    /// Holds what the player has bound to <paramref name="action"/>, a key rather than a mouse button unless <paramref name="mouseFirst"/>. Does
    /// nothing while it is held or when nothing is bound to it.
    /// </summary>
    public void Press(InputAction action, bool mouseFirst = false)
    {
        if (_held.ContainsKey(action)) return;

        Refresh();
        if (Find(action, mouseFirst) is not { } found) return;

        _held.Add(action, found);
        foreach (SilkKey key in found.Keys) input.PressKey(key);
        if (found.Button is { } button) input.PressButton(button);
    }

    /// <summary>
    /// Lets go of what <see cref="Press(InputAction, bool)"/> holds for <paramref name="action"/>.
    /// </summary>
    public void Release(InputAction action)
    {
        if (!_held.Remove(action, out var held)) return;

        if (held.Button is { } button) input.ReleaseButton(button);
        foreach (SilkKey key in held.Keys.Reverse()) input.ReleaseKey(key);
    }

    /// <summary>
    /// Holds a modifier's key by itself. Does nothing while it is held.
    /// </summary>
    public void Press(KeyModifiers modifier)
    {
        if (!_modifiers.Add(modifier)) return;

        foreach (SilkKey key in Modifiers(modifier)) input.PressKey(key);
    }

    /// <summary>
    /// Lets go of what <see cref="Press(KeyModifiers)"/> holds.
    /// </summary>
    public void Release(KeyModifiers modifier)
    {
        if (!_modifiers.Remove(modifier)) return;

        foreach (SilkKey key in Modifiers(modifier)) input.ReleaseKey(key);
    }

    /// <summary>
    /// Presses <paramref name="action"/> and lets go of it.
    /// </summary>
    public void Click(InputAction action)
    {
        Press(action);
        Release(action);
    }

    /// <summary>
    /// Lets go of everything.
    /// </summary>
    public void ReleaseAll()
    {
        foreach (InputAction action in _held.Keys.ToArray()) Release(action);
        foreach (KeyModifiers modifier in _modifiers.ToArray()) Release(modifier);
    }

    /// <summary>
    /// The mouse button that the game takes as the left one (<see cref="InputAction.Select"/>) or the right one (<see cref="InputAction.Command"/>). Like
    /// the game, it falls back to the usual button when none is bound.
    /// </summary>
    public SilkButton Mouse(InputAction action)
    {
        Refresh();
        return Bound(action, mouseFirst: true).Where(b => b.IsMouse).Select(b => Name(b.Button)).FirstOrDefault(b => b is not null)
            ?? Name(action == InputAction.Command ? EngineButton.Right : EngineButton.Left)!.Value;
    }

    /// <summary>
    /// The first thing bound to <paramref name="action"/> that can be pressed here; null for none.
    /// </summary>
    private (SilkKey[] Keys, SilkButton? Button)? Find(InputAction action, bool mouseFirst)
    {
        foreach (Binding binding in Bound(action, mouseFirst))
        {
            if (binding.IsMouse && Name(binding.Button) is { } button) return ([], button);
            if (!binding.IsMouse && KeyNames.TryGetValue(binding.Key, out SilkKey key)) return ([.. Modifiers(binding.Modifiers), key], null);
        }

        return null;
    }

    /// <summary>
    /// What is bound to <paramref name="action"/>, in the player's order, keys or mouse buttons first.
    /// </summary>
    private IEnumerable<Binding> Bound(InputAction action, bool mouseFirst) => _bindings.Get(action).OrderBy(binding => binding.IsMouse != mouseFirst);

    /// <summary>
    /// The keys that hold a chord's modifiers.
    /// </summary>
    private static IEnumerable<SilkKey> Modifiers(KeyModifiers modifiers)
    {
        if (modifiers.HasFlag(KeyModifiers.Ctrl)) yield return SilkKey.ControlLeft;
        if (modifiers.HasFlag(KeyModifiers.Shift)) yield return SilkKey.ShiftLeft;
        if (modifiers.HasFlag(KeyModifiers.Alt)) yield return SilkKey.AltLeft;
    }

    /// <summary>
    /// The mouse button the game knows as <paramref name="button"/>, with the player's swapped buttons; null for none.
    /// </summary>
    private static SilkButton? Name(EngineButton button)
    {
        foreach (SilkButton candidate in (ReadOnlySpan<SilkButton>)
            [SilkButton.Left, SilkButton.Right, SilkButton.Middle, SilkButton.Button4, SilkButton.Button5])
        {
            if (KeyMap.Map(candidate) == button) return candidate;
        }

        return null;
    }

    /// <summary>
    /// Turns the game's own table of keys round.
    /// </summary>
    private static Dictionary<EngineKey, SilkKey> NameKeys()
    {
        Dictionary<EngineKey, SilkKey> names = [];
        foreach (SilkKey key in Enum.GetValues<SilkKey>())
        {
            if (KeyMap.Map(key) is { } known) names.TryAdd(known, key);
        }

        return names;
    }

    #endregion
}
