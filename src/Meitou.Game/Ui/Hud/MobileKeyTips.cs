using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The tooltips of the phone layout's hold-down keys. A finger on one moves no pointer onto it
/// (<see cref="MobileKeys"/>), so beside hovering, a key held a moment with nothing done yet shows its tooltip; it goes away as soon as the
/// pointer moves or clicks, so that it is never in the way of what the key is held for.
/// </summary>
internal static class MobileKeyTips
{
    /// <summary>
    /// How long a key is held before its tooltip shows, and until when it stays, in seconds from the press.
    /// </summary>
    const float ShowAfter = 0.5f, HideAfter = 5f;

    /// <summary>
    /// How far the pointer may drift, in pixels, before the key counts as used.
    /// </summary>
    const float Drift = 4f;

    /// <summary>
    /// The number of the key held, -1 for none.
    /// </summary>
    static int s_key = -1;

    /// <summary>
    /// When the key went down (<see cref="KitMotion.Time"/>).
    /// </summary>
    static float s_since;

    /// <summary>
    /// Where the pointer was when the key went down.
    /// </summary>
    static Vector2 s_pointer;

    /// <summary>
    /// Whether the pointer has moved or clicked since the key went down.
    /// </summary>
    static bool s_used;

    /// <summary>
    /// A tooltip of <paramref name="title"/> over <paramref name="hint"/>.
    /// </summary>
    public static string Text(string title, string hint) => string.Concat(TooltipRuntime.TitleTag, title, "\n", TooltipRuntime.MainTag, hint);

    /// <summary>
    /// Shows <paramref name="key"/>'s tooltip beside <paramref name="r"/> while the pointer is on it or the key is held unused.
    /// </summary>
    public static void Show(KitCanvas canvas, UiRect r, int key, bool held, string title, string hint)
    {
        bool waiting = HeldUnused(canvas, key, held);
        if (waiting || canvas.Input.Hovers(r)) canvas.Input.SetTooltip(r, Text(title, hint));
    }

    /// <summary>
    /// Follows <paramref name="key"/>; whether it has been held for a moment, not for long, and nothing was done with it yet.
    /// </summary>
    static bool HeldUnused(KitCanvas canvas, int key, bool held)
    {
        if (!held)
        {
            if (s_key == key) s_key = -1;
            return false;
        }

        var input = canvas.Input;
        if (s_key != key) (s_key, s_since, s_pointer, s_used) = (key, canvas.Motion.Time, input.Pointer, false);

        s_used |= input.LeftDown || input.RightDown || Vector2.Distance(input.Pointer, s_pointer) > Drift;
        float time = canvas.Motion.Time - s_since;
        return !s_used && time is >= ShowAfter and < HideAfter;
    }
}
