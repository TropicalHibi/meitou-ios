using Meitou.Data.Ui;
using Meitou.Game.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// Where the controls stand until the player moves them: the stick at the left above the game's card, the buttons at the right under its strip.
/// </summary>
internal static class UsualLayout
{
    /// <summary>
    /// The space between two buttons, and between the buttons and the screen's edge.
    /// </summary>
    public const float Space = 6;

    /// <summary>
    /// The least room for a rail of the game's phone layout at the safe area's edge: 60 points on an iPhone 18 Pro, and some space.
    /// </summary>
    private const float RailRoom = 76;

    /// <summary>
    /// The space from a rail's key to the controls: the rail's own edge is 5 points or a little more from its keys.
    /// </summary>
    private const float KeySpace = 21;

    /// <summary>
    /// The height of the game's strip, or of the app's rows in the original look, at the top edge.
    /// </summary>
    private const float TopRoom = 62;

    /// <summary>
    /// How much of the screen's height below the stick belongs to the game's card and portraits.
    /// </summary>
    private const float BarsShare = 0.35f;

    /// <summary>
    /// The least space between the stick and a building's panel or build mode's plates, which are higher than the card.
    /// </summary>
    private const float PanelSpace = 4;

    /// <summary>
    /// The buttons' two rows, from the right.
    /// </summary>
    private static readonly ControlKind[][] Rows =
    [
        [ControlKind.Hide, ControlKind.Magnify, ControlKind.Keyboard],
        [ControlKind.RightClick, ControlKind.Cursor, ControlKind.Stop],
    ];

    /// <summary>
    /// The places on a screen <paramref name="height"/> high with the safe part <paramref name="safe"/>: clear of the rails, whose width follows the
    /// Interface scale, and of what stands at the bottom. <paramref name="sideRoom"/>: the room beside the safe part has space for a button.
    /// </summary>
    public static Dictionary<ControlKind, UiRect> Places(InterfaceNeeds needs, UiRect safe, float width, float height, bool sideRoom)
    {
        float side = RailWidth(needs, safe, width);
        float stickBottom = Math.Min(height * (1 - BarsShare), needs.LeftTop > 0 ? height * needs.LeftTop - PanelSpace : height);

        // Without room at the side, the game's Feedback button is in the way at the top.
        float top = safe.Y + (needs.Building && sideRoom ? Space : TopRoom);

        Dictionary<ControlKind, UiRect> places = [];
        places.Add(ControlKind.Stick, new(safe.X + side, stickBottom - ControlSizes.Stick, ControlSizes.Stick, ControlSizes.Stick));
        foreach (ControlKind[] row in Rows) top = AddRow(places, row, safe.X + safe.Width - side, top) + Space;

        return places;
    }

    /// <summary>
    /// What the game's phone layout draws at the edges and at the bottom: controls of the player's keep clear of it.
    /// </summary>
    public static List<UiRect> Taken(InterfaceNeeds needs, UiRect safe, float width, float height)
    {
        float side = RailWidth(needs, safe, width);
        float bars = Math.Min(height * (1 - BarsShare), needs.LeftTop > 0 ? height * needs.LeftTop : height);
        List<UiRect> taken = [new(0, 0, safe.X + side, height), new(safe.X + safe.Width - side, 0, width, height), new(0, bars, width, height)];
        if (!needs.Building) taken.Add(new(0, 0, width, safe.Y + TopRoom));

        return taken;
    }

    /// <summary>
    /// How much of the safe part a rail takes, with the space beside it.
    /// </summary>
    private static float RailWidth(InterfaceNeeds needs, UiRect safe, float width)
    {
        float keys = needs.Keys is { Count: > 0 } shown ? shown.Max(key => key.Part.X + key.Part.Width) * width - safe.X : 0;
        return Math.Max(keys + KeySpace, RailRoom);
    }

    /// <summary>
    /// Puts <paramref name="row"/> left of <paramref name="right"/>, its lower edges level; returns the row's lower edge.
    /// </summary>
    private static float AddRow(Dictionary<ControlKind, UiRect> places, ControlKind[] row, float right, float top)
    {
        float bottom = top + row.Max(ControlSizes.Usual);
        foreach (ControlKind kind in row)
        {
            float side = ControlSizes.Usual(kind);
            right -= side;
            places.Add(kind, new(right, bottom - side, side, side));
            right -= Space;
        }

        return bottom;
    }
}
