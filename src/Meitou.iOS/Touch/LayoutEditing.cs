using System.Numerics;
using Meitou.Data.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// The layout while the player changes it: a finger drags a control, and one dropped where there is no room goes back to its last free place. Main thread;
/// positions are points on the screen.
/// </summary>
internal sealed class LayoutEditing
{
    /// <summary>
    /// How far beside a control a finger may come down and still take it.
    /// </summary>
    private const float Reach = 6;

    /// <summary>
    /// The room for the controls.
    /// </summary>
    private readonly ControlRoom _room;

    /// <summary>
    /// The usual places, for <see cref="Reset"/>.
    /// </summary>
    private readonly IReadOnlyDictionary<ControlKind, UiRect> _usual;

    /// <summary>
    /// The controls and where each is, also where it cannot stay.
    /// </summary>
    private Dictionary<ControlKind, UiRect> _places;

    /// <summary>
    /// Where the dragged control goes back to.
    /// </summary>
    private UiRect _free;

    /// <summary>
    /// From the finger to the dragged control's corner; null while nothing is dragged.
    /// </summary>
    private Vector2? _grip;

    /// <summary>
    /// How much of the controls shows.
    /// </summary>
    private float _opacity;

    /// <summary>
    /// Starts with <paramref name="saved"/>, the player's layout, or without one with the <paramref name="usual"/> places.
    /// </summary>
    public LayoutEditing(ControlRoom room, IReadOnlyDictionary<ControlKind, UiRect> usual, ControlLayout? saved)
    {
        (_room, _usual) = (room, usual);
        _places = saved?.Arrange(room) ?? new(usual);
        _opacity = saved?.Opacity ?? 1;
        IsUsual = saved is null;
    }

    /// <summary>
    /// The controls and where each is.
    /// </summary>
    public IReadOnlyDictionary<ControlKind, UiRect> Places => _places;

    /// <summary>
    /// The control that was touched last; null when a finger came down beside them all.
    /// </summary>
    public ControlKind? Selected { get; private set; }

    /// <summary>
    /// Nothing was changed since the usual layout.
    /// </summary>
    public bool IsUsual { get; private set; }

    /// <summary>
    /// The dragged control cannot stay where it is.
    /// </summary>
    public bool Blocked => _grip is not null && Selected is { } kind && _places[kind] != _free;

    /// <summary>
    /// How much of the controls shows, from <see cref="ControlLayout.LeastOpacity"/> to 1.
    /// </summary>
    public float Opacity
    {
        get => _opacity;
        set => (_opacity, IsUsual) = (Math.Clamp(value, ControlLayout.LeastOpacity, 1), false);
    }

    /// <summary>
    /// The controls that can be added: those that are not on the screen, and Cursor only with the stick, whose place its pad takes.
    /// </summary>
    public IEnumerable<ControlKind> Missing => Enum.GetValues<ControlKind>()
        .Where(kind => !_places.ContainsKey(kind) && (kind != ControlKind.Cursor || _places.ContainsKey(ControlKind.Stick)));

    /// <summary>
    /// The layout to save; null for the usual one.
    /// </summary>
    public ControlLayout? Result() => IsUsual ? null : ControlLayout.From(_places, _room.Safe, _opacity);

    #region Dragging

    /// <summary>
    /// A finger came down: it takes the control there.
    /// </summary>
    public void Begin(Vector2 at)
    {
        End();
        Selected = Under(at);
        if (Selected is not { } kind) return;

        _free = _places[kind];
        _grip = new Vector2(_free.X, _free.Y) - at;
    }

    /// <summary>
    /// The finger moved, and the control with it, inside the safe part of the screen.
    /// </summary>
    public void Move(Vector2 at)
    {
        if (_grip is not { } grip || Selected is not { } kind) return;

        Vector2 corner = at + grip;
        UiRect place = _room.Clamp(_places[kind] with { X = corner.X, Y = corner.Y });
        if (place == _places[kind]) return;

        _places[kind] = place;
        if (IsFree(kind, place)) (_free, IsUsual) = (place, false);
    }

    /// <summary>
    /// The finger lifted, or was taken away.
    /// </summary>
    public void End()
    {
        if (_grip is not null && Selected is { } kind) _places[kind] = _free;
        _grip = null;
    }

    /// <summary>
    /// The control at <paramref name="at"/>, the nearest of several; null for none.
    /// </summary>
    private ControlKind? Under(Vector2 at)
    {
        var near = _places.Where(place => new UiRect(place.Value.X - Reach, place.Value.Y - Reach, place.Value.Width + 2 * Reach,
            place.Value.Height + 2 * Reach).Contains(at.X, at.Y));
        return near.OrderBy(place => Vector2.Distance(Middle(place.Value), at)).Select(place => (ControlKind?)place.Key).FirstOrDefault();
    }

    #endregion

    #region Changing

    /// <summary>
    /// Makes the selected control <paramref name="side"/> points wide and high around its middle, or beside that where its neighbours need it. False when it
    /// has no room: it stays as it is.
    /// </summary>
    public bool Resize(float side)
    {
        if (Selected is not { } kind) return false;

        End();
        (float least, float most) = ControlSizes.Limits(kind);
        side = Math.Clamp(side, least, most);
        Vector2 middle = Middle(_places[kind]);
        if (_room.Nearest(Around(middle, side), Others(kind)) is not { } place) return false;

        // A place far away would make the control jump from under the player's eyes.
        if (Vector2.Distance(Middle(place), middle) > side) return false;

        (_places[kind], IsUsual) = (place, false);
        return true;
    }

    /// <summary>
    /// Takes the selected control away, and with the stick Cursor. Hide stays: it opens the editor.
    /// </summary>
    public void Remove()
    {
        if (Selected is not { } kind || kind == ControlKind.Hide) return;

        End();
        _places.Remove(kind);
        if (kind == ControlKind.Stick) _places.Remove(ControlKind.Cursor);
        (Selected, IsUsual) = (null, false);
    }

    /// <summary>
    /// Puts <paramref name="kind"/> at the free place nearest to its usual one, or to the middle of the screen, and selects it. False without room.
    /// </summary>
    public bool Add(ControlKind kind)
    {
        End();
        if (_places.ContainsKey(kind)) return false;

        UiRect safe = _room.Safe;
        UiRect wanted = _usual.TryGetValue(kind, out UiRect usual) ? usual : Around(Middle(safe), ControlSizes.Usual(kind));
        if (_room.Nearest(wanted, _places.Values) is not { } place) return false;

        _places.Add(kind, place);
        (Selected, IsUsual) = (kind, false);
        return true;
    }

    /// <summary>
    /// Goes back to the usual layout.
    /// </summary>
    public void Reset()
    {
        _grip = null;
        (_places, _opacity, Selected, IsUsual) = (new(_usual), 1, null, true);
    }

    /// <summary>
    /// Whether <paramref name="kind"/> can stay at <paramref name="place"/>.
    /// </summary>
    private bool IsFree(ControlKind kind, UiRect place) => _room.IsFree(place, Others(kind));

    /// <summary>
    /// Where the other controls are.
    /// </summary>
    private UiRect[] Others(ControlKind kind) => [.. _places.Where(place => place.Key != kind).Select(place => place.Value)];

    /// <summary>
    /// The middle of <paramref name="place"/>.
    /// </summary>
    private static Vector2 Middle(UiRect place) => new(place.X + place.Width / 2, place.Y + place.Height / 2);

    /// <summary>
    /// A square of <paramref name="side"/> points around <paramref name="middle"/>.
    /// </summary>
    private static UiRect Around(Vector2 middle, float side) => new(middle.X - side / 2, middle.Y - side / 2, side, side);

    #endregion
}
