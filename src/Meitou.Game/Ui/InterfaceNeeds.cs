using Meitou.Data.Ui;

namespace Meitou.Game.Ui;

/// <summary>
/// What the interface needs from controls on the screen: with a menu open (<paramref name="MenuOpen"/>) there is no world to play in, and while a text is
/// typed (<paramref name="Typing"/>) a keyboard. <paramref name="Field"/> is the text field as a part of the picture (0 to 1); null when it is not known.
/// </summary>
internal readonly record struct InterfaceNeeds(bool MenuOpen, bool Typing, UiRect? Field)
{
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
