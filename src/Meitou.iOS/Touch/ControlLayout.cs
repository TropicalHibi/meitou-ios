using Meitou.Data.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// A control in the player's layout: <paramref name="X"/> and <paramref name="Y"/> are the points between it and the safe part's edges that it is nearest
/// to, which are the right and the bottom one with <paramref name="FromRight"/> and <paramref name="FromBottom"/>, so that it stays there on another screen.
/// </summary>
internal sealed record PlacedControl(ControlKind Kind, float X, float Y, float Side, bool FromRight, bool FromBottom);

/// <summary>
/// The player's own layout of the controls, and how much of them shows (<paramref name="Opacity"/>, 1 is all).
/// </summary>
internal sealed record ControlLayout(float Opacity, IReadOnlyList<PlacedControl> Controls)
{
    /// <summary>
    /// The least of the controls that shows: fainter ones could not be found again.
    /// </summary>
    public const float LeastOpacity = 0.3f;

    /// <summary>
    /// The layout with each control at its place in <paramref name="places"/>, for any screen.
    /// </summary>
    public static ControlLayout From(IReadOnlyDictionary<ControlKind, UiRect> places, UiRect safe, float opacity) =>
        new(opacity, [.. places.OrderBy(place => place.Key).Select(place => Place(place.Key, place.Value, safe))]);

    /// <summary>
    /// Where each control goes in <paramref name="room"/>. One that has no room there moves to the nearest free place, and is left out when there is none.
    /// Hide comes first, since it opens the editor.
    /// </summary>
    public Dictionary<ControlKind, UiRect> Arrange(ControlRoom room)
    {
        Dictionary<ControlKind, UiRect> places = [];
        foreach (PlacedControl control in Controls.OrderBy(control => control.Kind))
        {
            if (room.Nearest(Find(control, room.Safe), places.Values) is { } place) places.Add(control.Kind, place);
        }

        return places;
    }

    /// <summary>
    /// A control's distances from the edges of <paramref name="safe"/> that it is nearest to.
    /// </summary>
    private static PlacedControl Place(ControlKind kind, UiRect at, UiRect safe)
    {
        float left = at.X - safe.X, right = safe.Width - left - at.Width;
        float top = at.Y - safe.Y, bottom = safe.Height - top - at.Height;
        return new(kind, Math.Min(left, right), Math.Min(top, bottom), at.Width, right < left, bottom < top);
    }

    /// <summary>
    /// Where a control is on a screen with the part <paramref name="safe"/>, whatever else is there.
    /// </summary>
    private static UiRect Find(PlacedControl control, UiRect safe) => new(
        control.FromRight ? safe.X + safe.Width - control.X - control.Side : safe.X + control.X,
        control.FromBottom ? safe.Y + safe.Height - control.Y - control.Side : safe.Y + control.Y,
        control.Side,
        control.Side);
}
