using Meitou.Data.Ui;
using Meitou.Game.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// What the game's phone layout draws, in points on the screen.
/// </summary>
internal static class GameParts
{
    /// <summary>
    /// Where the parts of these <paramref name="kinds"/> are on a screen of <paramref name="width"/> x <paramref name="height"/> points.
    /// </summary>
    public static IEnumerable<UiRect> Places(InterfaceNeeds needs, float width, float height, params PartKind[] kinds) =>
        (needs.Parts ?? [])
            .Where(part => kinds.Contains(part.Kind))
            .Select(part => new UiRect(part.Part.X * width, part.Part.Y * height, part.Part.Width * width, part.Part.Height * height));
}
