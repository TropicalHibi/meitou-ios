using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Kit;
using Meitou.Localisation;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The phone layout of the Meitou HUD (<see cref="PlayerInterface.MobileHud"/>): instead of the bottom-right <see cref="CommandDock"/>, its utility
/// strip sits larger at the top right, left of the feedback button, with its floor stepper at the top left, both clear of the centred pause banner,
/// and a rail at the right opens the dock's parts one at a time, larger: the menus (<c>INV</c> .. <c>WIKI</c>), the orders (stances, run speed, jobs,
/// rescue, medic, prospect) and, in a town of the player's, the <see cref="OutpostDock"/> card; then Build, and zoom in and out (the camera's wheel).
/// The parts are the docks' own, drawn as they are: only where and how large changes. A panel closes with its cross, its rail button again, or Esc.
/// Everything stays in the part of the screen that nothing covers (<see cref="PhoneScreen.Room"/>). The arrow at a rail's
/// bottom folds the rail to a slim tab in the arrow's place, and opens it again. After KenshiDroid's fork of Meitou by udarmolota
/// (GPL-3.0, https://github.com/udarmolota/MeitouClient), whose sizes are fixed parts of the screen; here they are the device's
/// (<see cref="LeastScale"/>).
/// </summary>
internal sealed class MobileHud
{
    #region Constants & Fields

    /// <summary>
    /// How much larger than the docks the mobile parts are drawn, for fingers.
    /// </summary>
    public const float Enlarge = 1.4f;

    /// <summary>
    /// The least scale of the HUD in the phone layout for a screen whose point is <paramref name="point"/> pixels: a unit of the parts drawn
    /// <see cref="Enlarge"/> times larger is then a point, their text 11 to 13 points and the rails' buttons 28 to 50 on every device.
    /// </summary>
    internal static float LeastScale(float point) => point / Enlarge;

    /// <summary>
    /// How much larger the text of the full windows is drawn (stats, overview, inventories, trade, saves): they keep their size and lines.
    /// </summary>
    internal const float WindowText = 1.25f;

    /// <summary>
    /// How much larger the technology screen is drawn, its cards and buttons with the text: its lines have no room for larger text alone.
    /// </summary>
    internal const float TechEnlarge = 1.15f;

    /// <summary>
    /// The smallest zoom the technology tree opens at: a large category goes past the screen's edge rather than get too small to read.
    /// </summary>
    internal const float TechFitZoom = 0.7f;

    /// <summary>
    /// How much smaller the squad's portraits are drawn, so that a large squad keeps clear of the launcher's buttons, and the compact ones of a
    /// squad too large for two rows, already the smallest. Their names keep their size.
    /// </summary>
    internal const float PortraitScale = 0.85f, CompactPortraitScale = 0.9f;

    /// <summary>
    /// How much larger the smaller windows are drawn where the screen has room (dialogue, messages, the game menu, trade, prospecting).
    /// </summary>
    internal const float WindowEnlarge = 1.3f;

    /// <summary>
    /// The gap to the screen's edges and between the parts, in logical units.
    /// </summary>
    internal const float Margin = 8f;

    /// <summary>
    /// A rail's width, in logical units.
    /// </summary>
    internal const float RailWidth = 60f;

    /// <summary>
    /// A rail button's width, in logical units: wider than tall, so that a rail holds more of them.
    /// </summary>
    internal const float RailButton = 50f;

    /// <summary>
    /// A rail button's height where the screen has room, and the least it shrinks to where it has not, in logical units.
    /// </summary>
    const float ButtonHeight = 38f, MinButtonHeight = 26f;

    /// <summary>
    /// The space between rail buttons and around them, in logical units.
    /// </summary>
    internal const float RailGap = 5f;

    /// <summary>
    /// The width of a folded rail's tab and of its button, in logical units.
    /// </summary>
    const float TabWidth = 38f, TabButton = 30f;

    /// <summary>
    /// The buttons on the right rail, its arrow with them.
    /// </summary>
    const int RailButtons = 7;

    /// <summary>
    /// The extra space above the zoom buttons, which set them apart from the panels and Build, in logical units.
    /// </summary>
    const float ZoomGap = 12f;

    /// <summary>
    /// The wheel notches one press of a zoom button gives the camera.
    /// </summary>
    const float ZoomNotches = 2f;

    /// <summary>
    /// How much larger still the top strip and the floor stepper are drawn: their buttons are the docks' smallest.
    /// </summary>
    const float StripEnlarge = 1.1f;

    /// <summary>
    /// The top strip's width in its own logical units: the dock's strip without its 50-unit Build button and the gap before it. The floor
    /// stepper's place at its left stays empty.
    /// </summary>
    const float StripWidth = CommandDock.LogicalWidth - 56f;

    /// <summary>
    /// The most height the top strip and the floor stepper take, in logical units.
    /// </summary>
    const float StripHeight = CommandDock.StripHeight * StripEnlarge;

    /// <summary>
    /// The room the feedback button takes at the top right, in its own units (<see cref="PlayerInterface.UiScale"/>): 150 wide, 8 from the
    /// edge (<c>FeedbackPanel.AddFeedbackButton</c>), and a gap.
    /// </summary>
    const float FeedbackRoom = 166f;

    /// <summary>
    /// The height of a panel's title row, which holds its cross, in logical units.
    /// </summary>
    internal const float PanelHeader = 26f;

    /// <summary>
    /// How far down the screen the tutorial notes reach, as a part of its height, and a note's height in points.
    /// </summary>
    const float NotesBottom = 0.36f, NoteLine = 20f;

    /// <summary>
    /// The most of the screen's height build mode's plates take, so that the keys fit above them.
    /// </summary>
    const float BuildWindowShare = 0.45f;

    /// <summary>
    /// The panels the rail opens.
    /// </summary>
    enum Panel
    {
        /// <summary>
        /// No panel open.
        /// </summary>
        None,

        /// <summary>
        /// The navigation buttons (<c>INV</c> .. <c>WIKI</c>).
        /// </summary>
        Menus,

        /// <summary>
        /// The stances, the run speed, the jobs and the field actions.
        /// </summary>
        Orders,

        /// <summary>
        /// The outpost card of the town the camera is in (<see cref="OutpostDock"/>).
        /// </summary>
        Ownership,
    }

    /// <summary>
    /// The open panel.
    /// </summary>
    Panel _open;

    /// <summary>
    /// Where the Ownership panel puts the outpost card: next to the rail, larger, never collapsed (its toggle is left out).
    /// </summary>
    readonly HudDockPlacement _outpostPlacement = new() { Anchor = HudAnchor.TopRight, Scale = Enlarge };

    #endregion

    #region Entry Points

    /// <summary>
    /// The part of the picture the layout uses, in pixels.
    /// </summary>
    internal static UiRect Room(PlayerInterface player) =>
        player.PhoneScreen?.Room(player.Width, player.Height) ?? new UiRect(0f, 0f, player.Width, player.Height);

    /// <summary>
    /// The line the parts along the top hang from, in pixels.
    /// </summary>
    internal static float TopLine(PlayerInterface player) => Room(player).Y;

    /// <summary>
    /// Where what sits under the top strip begins, in pixels.
    /// </summary>
    internal static float UnderStrip(PlayerInterface player, float s) => TopLine(player) + (StripHeight + Margin) * s;

    /// <summary>
    /// Where the list of tutorial notes stands, in pixels: right of the left rail and above the camera stick, its lines <see cref="NoteLine"/> points
    /// high. It grows up from its bottom edge.
    /// </summary>
    internal static (float X, float Bottom, float Scale) NotesPlace(PlayerInterface player, float lineHeight)
    {
        var room = Room(player);
        float rail = RailWidth * Enlarge * HudComposer.ComputeBaseScale(player, player.Width, player.Height);
        float point = player.PhoneScreen!.Point(player.Width, player.Height);
        return (room.X + rail + Margin * 2f * point, player.Height * NotesBottom, MathF.Max(player.UiScale, NoteLine * point / lineHeight));
    }

    /// <summary>
    /// A rail's rectangle at <paramref name="x"/>, <paramref name="top"/> and its buttons' height, in pixels: <paramref name="buttons"/> of them and
    /// <paramref name="extra"/> logical units of space between its groups. The buttons get lower when the rail would reach past
    /// <paramref name="bottom"/> (a large interface scale, or a very small picture).
    /// </summary>
    internal static (UiRect Rail, float ButtonHeight) RailLayout(float x, float top, float bottom, int buttons, float extra, float s)
    {
        float spaces = RailGap * (buttons + 1) + extra;
        float height = Math.Clamp(((bottom - top) / s - spaces) / buttons, MinButtonHeight, ButtonHeight);
        return (new UiRect(x, top, RailWidth * s, (spaces + height * buttons) * s), height * s);
    }

    /// <summary>
    /// Draws the arrow at the bottom of the rail <paramref name="railR"/>, whose buttons are <paramref name="buttonH"/> pixels high: it folds the rail
    /// at the <paramref name="left"/> or right. Folded, only a slim tab at the screen's side is drawn, with the arrow at the same height; whether it is
    /// <paramref name="folded"/> after this frame.
    /// </summary>
    internal static bool DrawFold(KitCanvas canvas, UiRect railR, float buttonH, bool left, bool folded, float s)
    {
        float button = (folded ? TabButton : RailButton) * s, gap = RailGap * s;
        var barR = railR;
        if (folded)
        {
            float width = TabWidth * s, height = buttonH + gap * 2f;
            barR = new UiRect(left ? railR.X : railR.X + railR.Width - width, railR.Y + railR.Height - height, width, height);
            canvas.Plate(barR);
            canvas.Input.RegisterHitArea(barR);
        }

        var r = new UiRect(barR.X + (barR.Width - button) * 0.5f, railR.Y + railR.Height - gap - buttonH, button, buttonH);
        string? tip = canvas.Input.Hovers(r) ? TooltipRuntime.TitleTag + (folded ? Loc.Tr("Show") : Loc.Tr("Hide")) : null;
        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F7u, (left ? 0 : 2) + (folded ? 1 : 0)), r, tooltip: tip);
        MobileIcons.Draw(canvas, inner, left == folded ? MobileIcons.Icon.ArrowRight : MobileIcons.Icon.ArrowLeft, ink, s);

        return clicked ? !folded : folded;
    }

    /// <summary>
    /// The right side of the screen as far in as the rail reaches, over the screen's whole height: what the portraits keep clear of.
    /// </summary>
    internal static UiRect RailColumn(PlayerInterface player, float baseScale)
    {
        var room = Room(player);
        float left = room.X + room.Width - RailWidth * Enlarge * baseScale;
        return new UiRect(left, 0f, player.Width - left, player.Height);
    }

    /// <summary>
    /// The height of the picture for the portraits' dock at <paramref name="place"/>: the room's bottom edge is where it stands with the default
    /// layout's space below it, or with the less that a preset leaves.
    /// </summary>
    internal static float SquadBottom(PlayerInterface player, HudDockPlacement place, float baseScale)
    {
        var room = Room(player);
        float own = HudLayoutConfig.DefaultPlacementFor(HudLayoutConfig.SquadId).OffsetY;
        return room.Y + room.Height - Math.Clamp(place.OffsetY, own, 0f) * baseScale;
    }

    /// <summary>
    /// The part of the picture for build mode's plates, right of its rail (<see cref="MobileInspector.DrawBuildRail"/>), at the HUD's scale.
    /// </summary>
    internal static UiRect BuildRoom(PlayerInterface player, float baseScale)
    {
        var room = Room(player);
        float rail = RailWidth * Enlarge * baseScale;
        return room with { X = room.X + rail, Width = room.Width - rail };
    }

    /// <summary>
    /// The open panel's screen rectangle as last drawn, empty while none is open.
    /// </summary>
    public UiRect PanelBounds { get; private set; }

    /// <summary>
    /// Whether a panel is open.
    /// </summary>
    public bool PanelOpen => _open != Panel.None;

    /// <summary>
    /// Whether the rail is folded to its tab.
    /// </summary>
    public bool Folded { get; set; }

    /// <summary>
    /// The scale of build mode's window: <see cref="Enlarge"/> times the HUD's, less where its plates would take more than
    /// <see cref="BuildWindowShare"/> of the screen's height. The window itself shrinks to the screen's width.
    /// </summary>
    internal static float BuildWindowScale(float viewportH, float baseScale)
    {
        float most = viewportH * BuildWindowShare / (MeitouBuildWindow.SelectorHeight * baseScale);
        return baseScale * Math.Clamp(most, 1f, Enlarge);
    }

    /// <summary>
    /// Closes the open panel; false when none is open (Esc then goes on to the game).
    /// </summary>
    public bool ClosePanel()
    {
        if (_open == Panel.None) return false;

        _open = Panel.None;
        return true;
    }

    /// <summary>
    /// Draws the top strip, the rail and the open panel at the HUD's scale times <see cref="Enlarge"/>.
    /// </summary>
    public void Draw(KitCanvas canvas, PlayerInterface player, CommandDock command, OutpostDock outpost, float baseScale,
        RunSpeedLabelMode runSpeedLabels, in DockButtons mods)
    {
        var room = Room(player);
        float right = room.X + room.Width;
        float prevScale = canvas.Scale;
        float s = baseScale * Enlarge;
        canvas.Scale = s;

        float stripRight = MathF.Min(right, player.Width - FeedbackRoom * player.UiScale);
        float bannerRight = (player.Width + MeitouPauseMenu.TopBannerWidth * baseScale) * 0.5f;
        float stripS = MathF.Min(s * StripEnlarge, (stripRight - bannerRight - Margin * s) / CommandDock.MobileStripWidth(StripWidth));
        var stripR = new UiRect(stripRight - StripWidth * stripS, room.Y, StripWidth * stripS, CommandDock.StripHeight * stripS);
        canvas.Scale = stripS;
        command.DrawMobileStrip(canvas, player, stripR, stripS);

        // At the strip's scale, so that the two are the same height.
        CommandDock.DrawMobileFloor(canvas, player, room.X + (Margin + RailWidth) * s, room.Y, stripS);
        canvas.Scale = s;

        var (railR, buttonH) = RailLayout(right - RailWidth * s, UnderStrip(player, s), room.Y + room.Height, RailButtons, ZoomGap, s);
        if (!Folded) DrawRail(canvas, player, railR, buttonH, s);
        Folded = DrawFold(canvas, railR, buttonH, left: false, Folded, s);
        if (Folded) _open = Panel.None;
        PanelBounds = default;

        // The outpost card, which says whether the pointer is on it (the town's border shows then), is not drawn.
        if (_open != Panel.Ownership) player.TownPanel.PanelHovered = false;
        DrawOpenPanel(canvas, player, command, railR, s, runSpeedLabels, mods);

        canvas.Scale = prevScale;
        if (_open == Panel.Ownership) DrawOwnershipPanel(canvas, player, outpost, railR, baseScale);
    }

    #endregion

    #region Rail

    /// <summary>
    /// Draws the rail's plate and its buttons, top down: Menus, Orders and Ownership each open their panel, or close it when it is open;
    /// Build is the dock's; zoom in and out, set apart below. The place for the arrow (<see cref="DrawFold"/>) under them stays free.
    /// </summary>
    void DrawRail(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s)
    {
        canvas.Plate(railR);
        canvas.Input.RegisterHitArea(railR);

        float x = railR.X + (railR.Width - RailButton * s) * 0.5f;
        float step = buttonH + RailGap * s;
        var r = new UiRect(x, railR.Y + RailGap * s, RailButton * s, buttonH);

        DrawPanelButton(canvas, 0, r, Panel.Menus, MenusTip(canvas, r), MobileIcons.Icon.Menus, s);
        r = r with { Y = r.Y + step };
        string ordersTip = MobileKeyTips.Text(Loc.Tr("Command"), Loc.Tr("The stances, movement speed, jobs and actions of the selected characters."));
        DrawPanelButton(canvas, 1, r, Panel.Orders, ordersTip, MobileIcons.Icon.Orders, s);
        r = r with { Y = r.Y + step };
        DrawOwnershipButton(canvas, player, r, s);
        r = r with { Y = r.Y + step };
        DrawBuildButton(canvas, player, r, s);

        r = r with { Y = r.Y + step + ZoomGap * s };
        DrawZoomButton(canvas, player, r, zoomIn: true, s);
        r = r with { Y = r.Y + step };
        DrawZoomButton(canvas, player, r, zoomIn: false, s);
    }

    /// <summary>
    /// A rail button that opens <paramref name="panel"/>, or closes it when it is open, with its icon.
    /// </summary>
    void DrawPanelButton(KitCanvas canvas, int index, UiRect r, Panel panel, string? tooltip, MobileIcons.Icon icon, float s,
        bool disabled = false)
    {
        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F0u, index), r, selected: _open == panel,
            disabled: disabled, tooltip: tooltip);
        if (clicked) Toggle(panel);
        MobileIcons.Draw(canvas, inner, icon, ink, s);
    }

    /// <summary>
    /// The Ownership button: open only in a town of the player's (where the dock shows its card), else greyed; it closes its panel on
    /// leaving the town.
    /// </summary>
    void DrawOwnershipButton(KitCanvas canvas, PlayerInterface player, UiRect r, float s)
    {
        bool inTown = player.TownPanel.ActiveTown() is not null;
        if (!inTown && _open == Panel.Ownership) _open = Panel.None;

        string? tip = canvas.Input.Hovers(r) ? TooltipRuntime.TitleTag + Loc.Tr("Outpost") : null;
        DrawPanelButton(canvas, 2, r, Panel.Ownership, tip, MobileIcons.Icon.House, s, disabled: !inTown);
    }

    /// <summary>
    /// A zoom button: a press gives the strategy camera <see cref="ZoomNotches"/> of the wheel, as the launcher's zoom bar does; the
    /// tooltip is the zoom key's (its hint and binding).
    /// </summary>
    void DrawZoomButton(KitCanvas canvas, PlayerInterface player, UiRect r, bool zoomIn, float s)
    {
        var action = zoomIn ? InputAction.ZoomIn : InputAction.ZoomOut;
        string hint = zoomIn ? Loc.Tr("Move the view closer.") : Loc.Tr("Move the view farther away.");
        string? tip = canvas.Input.Hovers(r) ? HudHotkeyTips.Format(player.Session.Bindings, hint, action) : null;

        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F2u, zoomIn ? 0 : 1), r, tooltip: tip);
        if (clicked) player.Session.Input.AddWheel(zoomIn ? ZoomNotches : -ZoomNotches);
        MobileIcons.Draw(canvas, inner, zoomIn ? MobileIcons.Icon.ZoomIn : MobileIcons.Icon.ZoomOut, ink, s);
    }

    /// <summary>
    /// The Build button, drawn as the other rail buttons with a hammer (the atlas's Build plate is wider than tall): build mode on or off, lit
    /// while on, with the dock's tooltip.
    /// </summary>
    void DrawBuildButton(KitCanvas canvas, PlayerInterface player, UiRect r, float s)
    {
        string? tip = HudHotkeyTips.For(canvas, r, player, Loc.Tr("Build"), InputAction.ToggleBuild, hudWidget: "BuildButton");
        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F3u), r, selected: player.Build.Active, tooltip: tip);
        if (clicked) player.Build.ToggleBuildMode();
        MobileIcons.Draw(canvas, inner, MobileIcons.Icon.Hammer, ink, s);
    }

    /// <summary>
    /// The Menus button's tooltip: the names of the windows it lists, or null when the pointer is elsewhere.
    /// </summary>
    static string? MenusTip(KitCanvas canvas, UiRect r)
    {
        if (!canvas.Input.Hovers(r)) return null;

        string[] names = [Loc.Tr("Inventory"), Loc.Tr("Stats"), Loc.Tr("Map"), Loc.Tr("Technology"), Loc.Tr("Squads")];
        return TooltipRuntime.TitleTag + string.Join("\n" + TooltipRuntime.TitleTag, names);
    }

    /// <summary>
    /// Opens <paramref name="panel"/>, or closes it when it is the open one.
    /// </summary>
    void Toggle(Panel panel) => _open = _open == panel ? Panel.None : panel;

    #endregion

    #region Panels

    /// <summary>
    /// Draws the open panel left of the rail, its top level with the rail's.
    /// </summary>
    void DrawOpenPanel(KitCanvas canvas, PlayerInterface player, CommandDock command, UiRect railR, float s, RunSpeedLabelMode runSpeedLabels,
        in DockButtons mods)
    {
        if (_open is Panel.None or Panel.Ownership) return;

        var room = Room(player);
        float most = (room.Y + room.Height - railR.Y) / s - PanelHeader;
        var (width, bodyHeight) = _open == Panel.Menus ? (72f, MathF.Min(280f, most)) : (440f, MathF.Min(220f, most));
        var panelR = new UiRect(railR.X - (Margin + width) * s, railR.Y, width * s, (PanelHeader + bodyHeight) * s);
        canvas.Plate(panelR);
        canvas.Input.RegisterHitArea(panelR);
        PanelBounds = panelR;
        if (DrawPanelCross(canvas, panelR, s)) _open = Panel.None;

        var bodyR = new UiRect(panelR.X, panelR.Y + PanelHeader * s, panelR.Width, bodyHeight * s);
        if (_open == Panel.Menus) CommandDock.DrawMobileMenus(canvas, player, bodyR, s, mods);
        else command.DrawMobileOrders(canvas, player, bodyR, s, runSpeedLabels, mods);
    }

    /// <summary>
    /// Draws the outpost card left of the rail, its top level with the rail's, with the close cross where its collapse toggle was (the card's
    /// own header: 13 in from its side, 10 down, 22 square).
    /// </summary>
    void DrawOwnershipPanel(KitCanvas canvas, PlayerInterface player, OutpostDock outpost, UiRect railR, float baseScale)
    {
        float s = baseScale * Enlarge;
        _outpostPlacement.OffsetX = -(player.Width - railR.X + Margin * s) / baseScale;
        _outpostPlacement.OffsetY = railR.Y / baseScale;
        _outpostPlacement.Collapsed = false;
        outpost.Draw(canvas, player, _outpostPlacement, player.Width, player.Height, baseScale, noToggle: true);

        var card = outpost.LastBounds;
        if (card.Width <= 0f) return;

        PanelBounds = card;
        float prevScale = canvas.Scale;
        canvas.Scale = s;
        float side = 22f * s;
        if (DrawCloseCross(canvas, new UiRect(card.X + card.Width - 13f * s - side, card.Y + 10f * s, side, side), s)) _open = Panel.None;
        canvas.Scale = prevScale;
    }

    /// <summary>
    /// Draws the panel's close cross in its top-right corner; true when pressed.
    /// </summary>
    internal static bool DrawPanelCross(KitCanvas canvas, UiRect panelR, float s)
    {
        float side = 20f * s;
        return DrawCloseCross(canvas, new UiRect(panelR.X + panelR.Width - side - 4f * s, panelR.Y + 3f * s, side, side), s);
    }

    /// <summary>
    /// Draws a close cross in <paramref name="crossR"/>, which takes a finger 4 units around it too; true when pressed.
    /// </summary>
    static bool DrawCloseCross(KitCanvas canvas, UiRect crossR, float s)
    {
        float more = 4f * s;
        var fingerR = new UiRect(crossR.X - more, crossR.Y - more, crossR.Width + more * 2f, crossR.Height + more * 2f);
        var (hovered, _, clicked, _, _) = canvas.Input.Interact(KitMotion.Id(0x3F1u), fingerR, Loc.Tr("Close"));

        var atlas = canvas.Renderer.Atlas;
        if (atlas.HasAtlas && atlas.CloseNormal.Valid)
            canvas.Renderer.Sprite(hovered && atlas.CloseHover.Valid ? atlas.CloseHover : atlas.CloseNormal, crossR, Vector4.One, 3f * s);
        else
            canvas.DrawCenteredText("x", crossR, 12f * s, hovered ? canvas.Tokens.PaperLight : canvas.Tokens.GreyedBright);

        return clicked;
    }

    #endregion
}
