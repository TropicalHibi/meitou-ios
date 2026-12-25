using Meitou.Game.Host;
using Meitou.Game.Ui.Hud;

namespace Meitou.Ios.Touch;

/// <summary>
/// The settings that make the game's interface fit a phone: larger, and clear of the Dynamic Island, the round corners and the app's own buttons. They are
/// written once, also into settings that an earlier version of the app left, so that what the player chooses afterwards stays.
/// </summary>
internal static class TouchSettings
{
    /// <summary>
    /// The Interface scale. At 100% the bars' text is 4 to 5 points high.
    /// </summary>
    private const float InterfaceScale = 1.5f;

    /// <summary>
    /// What a file beside the settings is called once they were written.
    /// </summary>
    private const string DoneSuffix = ".touch";

    /// <summary>
    /// The space the game leaves between a bar and the screen's edge, in the bars' units: that much of the room is there already.
    /// </summary>
    private const float OwnSpace = 14;

    /// <summary>
    /// The width of the app's buttons at the right edge, in points: the outpost's card moves aside for them.
    /// </summary>
    private const float ButtonColumn = 72;

    /// <summary>
    /// The height of the app's buttons at the top edge, in points: the chat, the banners and the pause sign move below them.
    /// </summary>
    private const float ButtonRow = 56;

    /// <summary>
    /// The game's bars, which <see cref="HudLayoutConfig"/> places.
    /// </summary>
    private static readonly string[] Bars =
    [
        HudLayoutConfig.LeftInspectorId, HudLayoutConfig.SquadId, HudLayoutConfig.RightCommandId, HudLayoutConfig.OutpostId, HudLayoutConfig.BannersId,
        HudLayoutConfig.PausedBannerId, HudLayoutConfig.BuildSelectorId, HudLayoutConfig.BuildDetailsId, HudLayoutConfig.BuildActionsId,
        HudLayoutConfig.ChatId,
    ];

    /// <summary>
    /// Writes them into the settings <paramref name="file"/> for a screen with <paramref name="room"/>; false when that was done before or
    /// could not be saved. What the player has already changed stays.
    /// </summary>
    public static bool WriteOnce(string file, HudRoom room)
    {
        string done = file + DoneSuffix;
        if (File.Exists(done)) return false;

        UserConfig settings = UserConfig.LoadFrom(file, []);
        if (settings.InterfaceScale == 1) settings.InterfaceScale = InterfaceScale;
        settings.HudLayout ??= Layout(room, settings.InterfaceScale);
        settings.Save();
        if (UserConfig.LoadFrom(file, [], readOnly: true).HudLayout is null)
        {
            Console.WriteLine($"touch     the larger interface could not be saved to {file}; the next start tries again");
            return false;
        }

        try
        {
            File.WriteAllText(done, "The larger interface was written into the settings once. Delete this file to have it written again.\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"touch     {done} could not be written, so the next start checks the settings again: {error.Message}");
        }

        return true;
    }

    /// <summary>
    /// The game's own layout, moved in from the edges.
    /// </summary>
    private static HudLayoutConfig Layout(HudRoom room, float interfaceScale)
    {
        // A bar's unit in points: the game's formula (HudComposer.ComputeBaseScale, which it keeps to itself) without its limits, which a picture of
        // 2622 x 1206 pixels does not reach at 100% to 160%.
        float unit = Math.Min(room.Width / 1920, room.Height / 1080) * 1.11f * interfaceScale;
        float side = Math.Max(room.Side / unit - OwnSpace, 0), bottom = Math.Max(room.Bottom / unit - OwnSpace, 0);

        HudLayoutConfig layout = new();
        foreach (string bar in Bars)
        {
            HudDockPlacement place = layout.GetOrCreate(bar);
            place.OffsetX += place.Anchor switch
            {
                HudAnchor.TopLeft or HudAnchor.BottomLeft => side,
                HudAnchor.TopRight or HudAnchor.BottomRight or HudAnchor.RightBottom => -side,
                _ => 0,
            };
            if (place.Anchor is HudAnchor.BottomLeft or HudAnchor.BottomCenter or HudAnchor.BottomRight or HudAnchor.RightBottom) place.OffsetY -= bottom;
        }

        layout.GetOrCreate(HudLayoutConfig.OutpostId).OffsetX -= ButtonColumn / unit;
        foreach (string bar in (string[])[HudLayoutConfig.ChatId, HudLayoutConfig.BannersId, HudLayoutConfig.PausedBannerId])
            layout.GetOrCreate(bar).OffsetY += ButtonRow / unit;

        return layout;
    }
}
