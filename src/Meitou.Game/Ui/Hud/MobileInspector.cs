using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Building;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui.Kit;
using Meitou.Localisation;
using Meitou.Simulation;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The left half of the phone layout (<see cref="MobileHud"/>): instead of the <see cref="InspectorDock"/>, a rail at the left, and beside it at the
/// bottom a small card with the lead character's name, health word and State/Goal/Encumbrance rows. On top the rail has the keys Esc, Shift, Save, Alt,
/// Ctrl and X (<see cref="MobileKeys"/>), down while a finger is on them, then buttons that open the inspector's parts larger, one at a time: Body (the
/// medical column) and Stats (the stat rows with the Stats &amp; Vitals drawer's content), and an arrow that folds the rail
/// (<see cref="MobileHud.DrawFold"/>). A focused building shows the regular inspector's panel, its content larger. A panel closes with its cross, its
/// rail button again, or Esc. After KenshiDroid's fork of Meitou by udarmolota (GPL-3.0, https://github.com/udarmolota/MeitouClient).
/// </summary>
internal sealed class MobileInspector(MobileKeys keys)
{
    #region Constants & Fields

    /// <summary>
    /// The width of the card and of the Body panel in logical units, the inspector's medical column's.
    /// </summary>
    const float CardWidth = InspectorDock.LogicalWidth - InspectorDock.LeftColumnWidth;

    /// <summary>
    /// The card's header height in logical units, the inspector's.
    /// </summary>
    const float CardHead = 38f;

    /// <summary>
    /// The card's body height in logical units: three rows of 15 and their padding.
    /// </summary>
    const float CardBody = 57f;

    /// <summary>
    /// The Body panel's body height in logical units: the inspector's medical column's.
    /// </summary>
    const float BodyHeight = 204f;

    /// <summary>
    /// The Stats panel's width, its stat rows' height and its vitals' height (the inspector's drawer), in logical units.
    /// </summary>
    const float StatsWidth = 320f, StatsRows = 130f, StatsVitals = 114f;

    /// <summary>
    /// The space between the card's header and its body, in logical units.
    /// </summary>
    const float CardGap = 6f;

    /// <summary>
    /// The focused building's panel in the HUD's logical units: as high as the inspector's in the Compact layout.
    /// </summary>
    const float BuildingHeight = InspectorDock.LogicalHeight * 0.88f;

    /// <summary>
    /// How much larger than the HUD the building panel's content is drawn, and with it how wide the panel is: 1.275 times the Compact layout's.
    /// Larger, the panel took over two fifths of a phone's width from the portraits.
    /// </summary>
    const float BuildingContent = 0.88f * 1.275f;

    /// <summary>
    /// The buttons on the rail, its arrow with them, and on build mode's rail, which cannot be folded.
    /// </summary>
    const int RailButtons = 9, BuildRailButtons = 7;

    /// <summary>
    /// The panels the left rail opens.
    /// </summary>
    enum Panel
    {
        /// <summary>
        /// No panel open.
        /// </summary>
        None,

        /// <summary>
        /// The medical column.
        /// </summary>
        Body,

        /// <summary>
        /// The stat rows and the Stats &amp; Vitals content.
        /// </summary>
        Stats,
    }

    /// <summary>
    /// The open panel.
    /// </summary>
    Panel _open;

    /// <summary>
    /// The card's or the building panel's screen rectangle this frame, empty without either, so the squad dock keeps clear of it.
    /// </summary>
    public UiRect CardBounds { get; private set; }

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

    #endregion

    #region Entry Points

    /// <summary>
    /// Closes the open panel; false when none is open.
    /// </summary>
    public bool ClosePanel()
    {
        if (_open == Panel.None) return false;

        _open = Panel.None;
        return true;
    }

    /// <summary>
    /// Draws the rail and the lead character's card, or the focused building's panel (<see cref="DrawPanel"/> draws the open panel). Without
    /// <paramref name="drawRail"/> the rail is left out: build mode has its own (<see cref="DrawBuildRail"/>).
    /// </summary>
    public void Draw(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, HudDockPlacement placement, float baseScale,
        bool cleanBars, bool colourBars, bool katanaDecor, bool statHairlines, bool effectiveStats, Action<UiRect, bool>? modSections, bool drawRail)
    {
        CardBounds = default;
        var building = player.BuildingSelection.BuildingFocus();
        var lead = building is null ? player.Lead() : null;
        if (lead is null) _open = Panel.None;

        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;

        var (railR, buttonH) = RailLayout(player, RailButtons, s);
        if (drawRail) DrawRailOrTab(canvas, player, railR, buttonH, s);
        if (lead is not null) DrawCard(canvas, player, lead, railR, s, katanaDecor);

        canvas.Scale = prevScale;

        if (building is not null)
        {
            DrawBuilding(canvas, player, inspector, building, railR, baseScale, modSections);
        }
        else if (lead is null)
        {
            // Nothing to show: the dock forgets what it showed.
            inspector.Draw(canvas, player, placement, player.Width, player.Height, baseScale, cleanBars, katanaDecor, statHairlines, modSections,
                colourBars: colourBars, effectiveStats: effectiveStats);
        }
    }

    /// <summary>
    /// Draws the open panel for the lead character, over what was drawn before it.
    /// </summary>
    public void DrawPanel(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, float baseScale, bool cleanBars, bool colourBars,
        bool statHairlines, bool effectiveStats, Action<UiRect, bool>? modSections)
    {
        PanelBounds = default;
        if (!PanelOpen || player.Lead() is not { } lead) return;

        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;
        var railR = RailLayout(player, RailButtons, s).Rail;
        DrawOpenPanel(canvas, player, inspector, lead, railR, s, cleanBars, colourBars, statHairlines, effectiveStats, modSections);
        canvas.Scale = prevScale;
    }

    #endregion

    #region Rail

    /// <summary>
    /// The left rail's rectangle and its buttons' height, with <paramref name="buttons"/> of them: as high as the screen has room.
    /// </summary>
    static (UiRect Rail, float ButtonHeight) RailLayout(PlayerInterface player, int buttons, float s)
    {
        var room = MobileHud.Room(player);
        return MobileHud.RailLayout(room.X, room.Y, room.Y + room.Height, buttons, 0f, s);
    }

    /// <summary>
    /// Build mode's rail, where the rest of the HUD is away: the keys without the attack move, and under them the two that turn the building held.
    /// </summary>
    public void DrawBuildRail(KitCanvas canvas, PlayerInterface player, float baseScale)
    {
        float prevScale = canvas.Scale;
        float s = baseScale * MobileHud.Enlarge;
        canvas.Scale = s;

        var (railR, buttonH) = RailLayout(player, BuildRailButtons, s);
        float step = buttonH + MobileHud.RailGap * s;
        var r = DrawKeys(canvas, player, DrawRailPlate(canvas, railR, buttonH, s), step);
        DrawTurnKey(canvas, player, 5, r, right: false, s);
        DrawTurnKey(canvas, player, 6, r with { Y = r.Y + step }, right: true, s);

        canvas.Scale = prevScale;
    }

    /// <summary>
    /// Draws the rail, or only its tab while it is folded, and the arrow that changes between the two. A folded rail has no open panel.
    /// </summary>
    void DrawRailOrTab(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s)
    {
        if (!Folded) DrawRail(canvas, player, railR, buttonH, s, player.Lead() is not null);

        Folded = MobileHud.DrawFold(canvas, railR, buttonH, left: true, Folded, s);
        if (Folded) _open = Panel.None;
    }

    /// <summary>
    /// Draws the rail with its keys and its Body and Stats buttons, greyed only with no character to show: a focused building leaves them on.
    /// </summary>
    void DrawRail(KitCanvas canvas, PlayerInterface player, UiRect railR, float buttonH, float s, bool hasLead)
    {
        float step = buttonH + MobileHud.RailGap * s;
        var r = DrawKeys(canvas, player, DrawRailPlate(canvas, railR, buttonH, s), step);

        // Held, a right click on the ground is an attack move.
        DrawKey(canvas, 7, r, "X", InputAction.AttackMove, KeyModifiers.None, player.AttackMoveHeld, Loc.Tr("Attack move"),
            Loc.Tr("Hold and right click the ground: the selected characters walk there and attack the nearest enemy to that spot."));
        r = r with { Y = r.Y + step };

        DrawPanelButton(canvas, player, 0, r, Panel.Body, Loc.Tr("Body"), MobileIcons.Icon.Body, s, !hasLead);
        r = r with { Y = r.Y + step };
        DrawPanelButton(canvas, player, 1, r, Panel.Stats, Loc.Tr("Stats"), MobileIcons.Icon.Stats, s, !hasLead);
    }

    /// <summary>
    /// Draws the rail's plate, on which this frame's keys begin; returns the place of its first button.
    /// </summary>
    UiRect DrawRailPlate(KitCanvas canvas, UiRect railR, float buttonH, float s)
    {
        canvas.Plate(railR);
        canvas.Input.RegisterHitArea(railR);
        keys.Begin();

        float width = MobileHud.RailButton * s;
        return new UiRect(railR.X + (railR.Width - width) * 0.5f, railR.Y + MobileHud.RailGap * s, width, buttonH);
    }

    /// <summary>
    /// Draws the keys Esc, Shift, Save, Alt and Ctrl from <paramref name="r"/> down, one a <paramref name="step"/>; returns the place under them.
    /// </summary>
    UiRect DrawKeys(KitCanvas canvas, PlayerInterface player, UiRect r, float step)
    {
        var held = player.HeldModifiers;
        DrawKey(canvas, 0, r, "Esc", InputAction.Quit, KeyModifiers.None, false, Loc.Tr("Close"),
            Loc.Tr("Closes the open windows. With none open, opens the game menu."));
        r = r with { Y = r.Y + step };

        DrawKey(canvas, 1, r, "Shift", null, KeyModifiers.Shift, held.HasFlag(KeyModifiers.Shift), "Shift",
            Loc.Tr("Hold and right click to queue orders one after another. Hold and click a character to add them to the selection."));
        r = r with { Y = r.Y + step };

        DrawKey(canvas, 2, r, Loc.Tr("Save"), InputAction.QuickSave, KeyModifiers.None, false, Loc.Tr("Quick save"),
            Loc.Tr("Saves over the save you are playing, or into the quick save slot if it has none of its own."));
        r = r with { Y = r.Y + step };

        DrawKey(canvas, 3, r, "Alt", null, KeyModifiers.Alt, held.HasFlag(KeyModifiers.Alt), "Alt",
            Loc.Tr("Hold to show the names of the items on the ground, highlight building signs and outline the characters about."));
        r = r with { Y = r.Y + step };

        DrawKey(canvas, 4, r, "Ctrl", null, KeyModifiers.Ctrl, held.HasFlag(KeyModifiers.Ctrl), "Ctrl",
            Loc.Tr("Hold and move the pointer to turn the camera. Hold and right click a fallen character to pick them up or put them down."));
        return r with { Y = r.Y + step };
    }

    /// <summary>
    /// A key with its name, lit while it is <paramref name="held"/>, that holds <paramref name="action"/>'s key or <paramref name="modifier"/>
    /// (<see cref="MobileKeys"/>). Its tooltip is <paramref name="title"/> over <paramref name="hint"/>.
    /// </summary>
    void DrawKey(KitCanvas canvas, int index, UiRect r, string name, InputAction? action, KeyModifiers modifier, bool held, string title, string hint)
    {
        canvas.ForgedButton(KitMotion.Id(0x3F5u, index), r, name, selected: held);
        keys.Add(canvas.Input, r, action, modifier);
        MobileKeyTips.Show(canvas, r, index, held, title, hint);
    }

    /// <summary>
    /// The key that turns the building held to the <paramref name="right"/> or left, with its picture; held as <see cref="DrawKey"/>'s are.
    /// </summary>
    void DrawTurnKey(KitCanvas canvas, PlayerInterface player, int index, UiRect r, bool right, float s)
    {
        bool held = player.Build.TurnHeld(right);
        var (_, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F5u, index), r, selected: held);
        keys.Add(canvas.Input, r, right ? InputAction.BuildRotateRight : InputAction.BuildRotateLeft, KeyModifiers.None);

        string hint = right ? Loc.Tr("While building: turn the held building right.") : Loc.Tr("While building: turn the held building left.");
        MobileKeyTips.Show(canvas, r, index, held, Loc.Tr("Build"), hint);
        MobileIcons.Draw(canvas, inner, right ? MobileIcons.Icon.TurnRight : MobileIcons.Icon.TurnLeft, ink, s);
    }

    /// <summary>
    /// A rail button that opens <paramref name="panel"/>, or closes it when it is open, with its icon and its title as the tooltip. The character's
    /// card and panels take the focused building's place, so a press ends the building's selection.
    /// </summary>
    void DrawPanelButton(KitCanvas canvas, PlayerInterface player, int index, UiRect r, Panel panel, string title, MobileIcons.Icon icon,
        float s, bool disabled)
    {
        string? tip = canvas.Input.Hovers(r) ? TooltipRuntime.TitleTag + title : null;
        var (clicked, _, _, inner, ink) = canvas.ForgedButtonFrame(KitMotion.Id(0x3F4u, index), r, selected: _open == panel,
            disabled: disabled, tooltip: tip);
        if (clicked)
        {
            _open = _open == panel ? Panel.None : panel;
            player.BuildingSelection.SetBuilding(null);
        }

        MobileIcons.Draw(canvas, inner, icon, ink, s);
    }

    #endregion

    #region Card and panels

    /// <summary>
    /// Draws the small card at the bottom, right of the rail.
    /// </summary>
    void DrawCard(KitCanvas canvas, PlayerInterface player, CharacterSnapshot lead, UiRect railR, float s, bool katanaDecor)
    {
        var room = MobileHud.Room(player);
        float gap = CardGap * s;
        float height = (CardHead + CardBody) * s + gap;
        var bounds = new UiRect(railR.X + railR.Width + MobileHud.Margin * s, room.Y + room.Height - height, CardWidth * s, height);
        CardBounds = bounds;
        canvas.Input.RegisterHitArea(bounds);

        var headR = bounds with { Height = CardHead * s };
        var bodyR = new UiRect(bounds.X, headR.Y + headR.Height + gap, bounds.Width, CardBody * s);
        InspectorDock.DrawMobileCard(canvas, player, lead, headR, bodyR, s, katanaDecor);
    }

    /// <summary>
    /// Draws the focused building's panel in the card's place.
    /// </summary>
    void DrawBuilding(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, BuildingSelection.SelectedBuilding building,
        UiRect railR, float baseScale, Action<UiRect, bool>? modSections)
    {
        float prevScale = canvas.Scale;
        float s = baseScale * BuildingContent;
        var room = MobileHud.Room(player);
        float left = railR.X + railR.Width + MobileHud.Margin * MobileHud.Enlarge * baseScale;
        float height = BuildingHeight * baseScale;
        CardBounds = new UiRect(left, room.Y + room.Height - height, InspectorDock.LogicalWidth * s, height);

        canvas.Scale = s;
        inspector.DrawMobileBuilding(canvas, player, building, CardBounds, s, modSections);
        canvas.Scale = prevScale;
    }

    /// <summary>
    /// Draws the open panel right of the rail, under the floor stepper.
    /// </summary>
    void DrawOpenPanel(KitCanvas canvas, PlayerInterface player, InspectorDock inspector, CharacterSnapshot lead, UiRect railR, float s,
        bool cleanBars, bool colourBars, bool statHairlines, bool effectiveStats, Action<UiRect, bool>? modSections)
    {
        var (width, bodyHeight) = _open == Panel.Body ? (CardWidth, BodyHeight) : (StatsWidth, StatsRows + StatsVitals);
        float header = MobileHud.PanelHeader * s;
        var panelR = new UiRect(railR.X + railR.Width + MobileHud.Margin * s, MobileHud.UnderStrip(player, s), width * s,
            header + bodyHeight * s);
        canvas.Plate(panelR);
        canvas.Input.RegisterHitArea(panelR);
        PanelBounds = panelR;
        if (MobileHud.DrawPanelCross(canvas, panelR, s)) _open = Panel.None;

        var bodyR = new UiRect(panelR.X, panelR.Y + header, panelR.Width, bodyHeight * s);
        if (_open == Panel.Body)
        {
            inspector.DrawMobileBody(canvas, player, lead, bodyR, s, cleanBars, colourBars);
            return;
        }

        var statsR = bodyR with { Height = StatsRows * s };
        var vitalsR = new UiRect(bodyR.X, statsR.Y + statsR.Height, bodyR.Width, StatsVitals * s);
        canvas.Rule(bodyR.X + 12f * s, vitalsR.Y, bodyR.Width - 24f * s, soft: true);
        inspector.DrawMobileStats(canvas, player, lead, statsR, vitalsR, s, statHairlines, effectiveStats, modSections);
    }

    #endregion
}
