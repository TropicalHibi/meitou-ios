using Meitou.Data.Ui;
using Meitou.Game.Host.Input;

namespace Meitou.Game.Ui;

/// <summary>
/// What the interface needs from controls on the screen: with a menu open (<paramref name="MenuOpen"/>) there is no world to play in, and while a text is
/// typed (<paramref name="Typing"/>) a keyboard. <paramref name="Field"/> is the text field as a part of the picture (0 to 1); null when it is not known.
/// </summary>
internal readonly record struct InterfaceNeeds(bool MenuOpen, bool Typing, UiRect? Field)
{
    /// <summary>
    /// Something the player opened over the world takes the left or the right half of the picture: controls there would cover it.
    /// </summary>
    public bool LeftTaken { get; init; }

    /// <inheritdoc cref="LeftTaken"/>
    public bool RightTaken { get; init; }

    /// <summary>
    /// The phone layout shows build mode: its plates are at the bottom, and the strip along the top is away.
    /// </summary>
    public bool Building { get; init; }

    /// <summary>
    /// What the phone layout draws over the world; null in another layout. The same object as long as nothing changes.
    /// </summary>
    public IReadOnlyList<DrawnPart>? Parts { get; init; }

    /// <summary>
    /// The keys drawn in the picture, which are held while a finger is on them; null in a layout without such keys. The same object as long as nothing changes.
    /// </summary>
    public IReadOnlyList<ScreenKey>? Keys { get; init; }

    /// <summary>
    /// The needs with a field given in pixels of a picture of <paramref name="width"/> x <paramref name="height"/>.
    /// </summary>
    internal static InterfaceNeeds At(bool menuOpen, bool typing, UiRect? field, float width, float height)
    {
        UiRect? part = typing && field is { Width: > 0 } at && width > 0 && height > 0
            ? new UiRect(at.X / width, at.Y / height, at.Width / width, at.Height / height)
            : null;
        return new(menuOpen, typing, part);
    }
}

/// <summary>
/// Something the phone layout draws at <paramref name="Part"/> of the picture (0 to 1).
/// </summary>
internal readonly record struct DrawnPart(UiRect Part, PartKind Kind);

/// <summary>
/// How long a part of the phone layout stays.
/// </summary>
internal enum PartKind
{
    /// <summary>
    /// All through play: the rails, the row along the top, the character's card and the portraits.
    /// </summary>
    Bar,

    /// <summary>
    /// For as long as a building is selected or build mode is on: its panel or plates.
    /// </summary>
    Plate,

    /// <summary>
    /// Until the player closes it: a panel that a rail's button opened.
    /// </summary>
    Panel,
}

/// <summary>
/// A key drawn in the picture at <paramref name="Part"/> of it (0 to 1): it holds what the player bound to <paramref name="Action"/>, or without one
/// <paramref name="Modifier"/>.
/// </summary>
internal readonly record struct ScreenKey(UiRect Part, InputAction? Action, KeyModifiers Modifier);
