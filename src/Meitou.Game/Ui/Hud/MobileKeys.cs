using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The keys on the phone layout's left rail. A finger holds one while another points at the world, which the game's one pointer cannot tell apart: the game
/// draws them and tells the input where they are (<see cref="InterfaceNeeds.Keys"/>), and the input holds a key for as long as a finger is on it. After
/// KenshiDroid's fork of Meitou by udarmolota (GPL-3.0, https://github.com/udarmolota/MeitouClient).
/// </summary>
internal sealed class MobileKeys
{
    /// <summary>
    /// The keys drawn in this frame: where each is, what it holds, and how many hit areas the interface had by then (later ones lie above it).
    /// </summary>
    readonly List<(UiRect Rect, ScreenKey Key, int HitAreas)> _drawn = [];

    /// <summary>
    /// The keys a finger can hold now. The list stays the same object until one of them changes.
    /// </summary>
    public IReadOnlyList<ScreenKey> Shown { get; private set; } = [];

    /// <summary>
    /// Forgets the keys drawn so far: the rail is about to be drawn.
    /// </summary>
    public void Begin() => _drawn.Clear();

    /// <summary>
    /// Adds a key drawn at <paramref name="rect"/> that holds <paramref name="action"/>'s key or <paramref name="modifier"/>; its rail's hit area is
    /// registered already.
    /// </summary>
    public void Add(KitInput input, UiRect rect, InputAction? action, KeyModifiers modifier) =>
        _drawn.Add((rect, new ScreenKey(rect, action, modifier), input.HitRects.Count));

    /// <summary>
    /// Takes over this frame's keys, without those that a window or the right-click menu (among <paramref name="controls"/>) covers; none while
    /// <paramref name="blocked"/>.
    /// </summary>
    public void Publish(PlayerInterface player, KitInput input, IReadOnlyList<UiControl> controls, bool blocked)
    {
        var keys = new List<ScreenKey>(_drawn.Count);
        foreach (var (rect, key, hitAreas) in _drawn)
        {
            var centre = new Vector2(rect.X + rect.Width * 0.5f, rect.Y + rect.Height * 0.5f);
            if (blocked || player.FaithfulScreens.Contains(centre) || CoveredSince(input, centre, hitAreas) || MeitouContextMenu.Covers(controls, rect))
                continue;

            var part = new UiRect(rect.X / player.Width, rect.Y / player.Height, rect.Width / player.Width, rect.Height / player.Height);
            keys.Add(key with { Part = part });
        }

        _drawn.Clear();
        if (!keys.SequenceEqual(Shown)) Shown = keys;
    }

    /// <summary>
    /// Whether a hit area registered after the first <paramref name="hitAreas"/> holds <paramref name="p"/>.
    /// </summary>
    static bool CoveredSince(KitInput input, Vector2 p, int hitAreas)
    {
        for (int i = hitAreas; i < input.HitRects.Count; i++)
            if (input.HitRects[i].Contains(p.X, p.Y)) return true;

        return false;
    }
}
