using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks the player's own layout of the controls: its editor, its rules and its file, on a small iPhone, the iPhone 18 Pro and an iPad.
/// </summary>
internal static class ControlLayoutChecks
{
    /// <summary>
    /// A screen in points: its size, and what the Dynamic Island and the Home indicator take at the sides and at the bottom.
    /// </summary>
    private readonly record struct Screen(float Width, float Height, float Side, float Bottom)
    {
        /// <summary>
        /// The part for the controls.
        /// </summary>
        public UiRect Safe => new(Side, 0, Width - 2 * Side, Height - Bottom);

        /// <summary>
        /// What the game tells in play, with the sizes that its phone layout draws with twelve characters: the rails, the row along the top, the card and
        /// the portraits.
        /// </summary>
        public InterfaceNeeds Needs => new(false, false, null)
        {
            Parts =
            [
                Part(PartKind.Bar, new(Side, 8, 60, 346)), Part(PartKind.Bar, new(Width - Side - 60, 58, 60, 275)), Part(PartKind.Bar, new(0, 0, Width, 50)),
                Part(PartKind.Bar, new(Side + 68, Height - Bottom - 101, 236, 101)),
                Part(PartKind.Bar, new(Side + 310, Height - Bottom - 114, Width - 2 * Side - 394, 114)),
            ],
            Keys = [new ScreenKey(new UiRect(Side / Width, 0, 55 / Width, 0.1f), null, KeyModifiers.Shift)],
        };

        /// <summary>
        /// The room for the player's controls.
        /// </summary>
        public ControlRoom Room => RoomBeside(Needs);

        /// <summary>
        /// The usual places.
        /// </summary>
        public Dictionary<ControlKind, UiRect> Usual => UsualLayout.Places(Needs, Safe, Width, Height, Side >= 50, PartKind.Bar);

        /// <summary>
        /// Something the game draws at <paramref name="place"/>, in points.
        /// </summary>
        public DrawnPart Part(PartKind kind, UiRect place) =>
            new(new UiRect(place.X / Width, place.Y / Height, place.Width / Width, place.Height / Height), kind);

        /// <summary>
        /// The room beside the bars and plates of <paramref name="needs"/>.
        /// </summary>
        public ControlRoom RoomBeside(InterfaceNeeds needs) => new(Safe, [.. GameParts.Places(needs, Width, Height, PartKind.Bar, PartKind.Plate)]);

        /// <summary>
        /// An editor that starts with <paramref name="saved"/>.
        /// </summary>
        public LayoutEditing Edit(ControlLayout? saved = null) => new(Room, Usual, saved);
    }

    /// <summary>
    /// The iPhone 18 Pro, a small iPhone and an iPad.
    /// </summary>
    private static readonly Screen Pro = new(874, 402, 62, 21), Mini = new(812, 375, 50, 21), Pad = new(1194, 834, 0, 20);

    /// <summary>
    /// Runs the checks in a folder of their own, deleted afterwards.
    /// </summary>
    public static void Run(CheckLog log)
    {
        using MadeUpKenshi made = new();

        UsualPlacesAreFree();
        ControlsMove();
        ControlsChange();
        log.Write("  editor");

        LayoutFitsOtherScreens();
        log.Write("  other screens");

        LayoutIsKept(Path.Combine(made.Documents, ControlLayoutFile.Name));
        log.Write("  file");
    }

    /// <summary>
    /// The usual places are those the controls always had, and the player's rules allow them.
    /// </summary>
    private static void UsualPlacesAreFree()
    {
        Dictionary<ControlKind, UiRect> usual = Pro.Usual;
        Expect(usual[ControlKind.Hide], new(692, 62, 44, 44));
        Expect(usual[ControlKind.Keyboard], new(592, 62, 44, 44));
        Expect(usual[ControlKind.RightClick], new(676, 112, 60, 60));
        Expect(usual[ControlKind.Stop], new(576, 128, 44, 44));
        Expect(usual[ControlKind.Stick], new(138, 402 * 0.65f - 116, 116, 116));

        foreach (Screen screen in (Screen[])[Pro, Mini, Pad]) RequireFree(screen, screen.Usual);
    }

    /// <summary>
    /// A finger drags a control. Dropped on the game's bars, on another control or beside the safe part it goes back to its last free place.
    /// </summary>
    private static void ControlsMove()
    {
        LayoutEditing editing = Pro.Edit();
        editing.Begin(new Vector2(400, 240));
        EngineChecks.Require(editing.Selected is null && editing.IsUsual && editing.Result() is null, "A finger beside the controls changed something.");

        Drag(editing, new Vector2(706, 142), new Vector2(456, 212));
        Expect(editing.Places[ControlKind.RightClick], new(426, 182, 60, 60));
        EngineChecks.Require(editing is { Selected: ControlKind.RightClick, IsUsual: false }, "The dragged control is not the selected one.");

        editing.Begin(new Vector2(456, 212));
        editing.Move(new Vector2(456, 390));
        EngineChecks.Require(editing.Blocked, "A control over the portraits does not count as blocked.");
        editing.End();
        Expect(editing.Places[ControlKind.RightClick], new(426, 182, 60, 60));

        Drag(editing, new Vector2(456, 212), new Vector2(200, 200));
        Drag(editing, new Vector2(456, 212), new Vector2(0, 0));
        Expect(editing.Places[ControlKind.RightClick], new(426, 182, 60, 60));
        RequireFree(Pro, editing.Places);
    }

    /// <summary>
    /// Controls change their size, go and come; Hide stays, and Cursor goes with the stick. Reset is the usual layout again.
    /// </summary>
    private static void ControlsChange()
    {
        LayoutEditing editing = Pro.Edit();
        editing.Begin(new Vector2(714, 84));
        editing.Remove();
        EngineChecks.Require(editing.Places.ContainsKey(ControlKind.Hide), "Hide was removed, which opens the editor.");

        Tap(editing, ControlKind.RightClick);
        EngineChecks.Require(editing.Resize(1000) && editing.Places[ControlKind.RightClick].Width == 88, "A button does not grow to its limit.");
        RequireFree(Pro, editing.Places);
        Tap(editing, ControlKind.Stick);
        editing.Remove();
        EngineChecks.Require(!editing.Places.ContainsKey(ControlKind.Cursor) && !editing.Missing.Contains(ControlKind.Cursor), "Cursor stays without the stick.");
        EngineChecks.Require(editing.Add(ControlKind.Stick) && editing.Add(ControlKind.Cursor), "The stick does not come back.");

        int added = editing.Missing.ToArray().Count(editing.Add);
        EngineChecks.Require(added > 6 && !editing.Add(ControlKind.Hide), $"Only {added} more controls have room.");
        Tap(editing, ControlKind.Hide);
        EngineChecks.Require(!editing.Resize(1000) && editing.Places[ControlKind.Hide].Width == 44, "A button grows on a full screen.");
        RequireFree(Pro, editing.Places);

        editing.Opacity = 0;
        EngineChecks.Require(editing.Result() is { Opacity: ControlLayout.LeastOpacity }, "The controls can become invisible.");
        editing.Reset();
        EngineChecks.Require(editing.Result() is null && editing.Places.Count == Pro.Usual.Count, "Reset does not bring the usual layout back.");
    }

    /// <summary>
    /// A layout from one screen has all its controls on another, on the same side; in build mode they keep clear of the plates.
    /// </summary>
    private static void LayoutFitsOtherScreens()
    {
        LayoutEditing editing = Pro.Edit();
        foreach (ControlKind kind in (ControlKind[])[ControlKind.Pause, ControlKind.Inventory, ControlKind.Shift]) editing.Add(kind);
        Drag(editing, new Vector2(706, 142), new Vector2(706, 222));
        ControlLayout layout = editing.Result()!;

        foreach (Screen screen in (Screen[])[Pro, Mini, Pad])
        {
            Dictionary<ControlKind, UiRect> places = layout.Arrange(screen.Room);
            EngineChecks.Require(places.Count == layout.Controls.Count, $"{places.Count} of {layout.Controls.Count} controls are on a screen {screen.Width} wide.");
            EngineChecks.Require(places[ControlKind.RightClick].X > screen.Width / 2 && places[ControlKind.Stick].X < screen.Width / 2, "A control changed sides.");
            RequireFree(screen, places);
        }

        Expect(layout.Arrange(Pro.Room)[ControlKind.RightClick], editing.Places[ControlKind.RightClick]);

        InterfaceNeeds building = Pro.Needs with { Building = true, Parts = [Pro.Part(PartKind.Plate, new(129, 201, 676, 180))] };
        EngineChecks.Require(layout.Arrange(Pro.RoomBeside(building)).Values.All(place => place.Y + place.Height <= 201.1f), "A control covers build mode's plates.");
        float stick = Bottom(UsualLayout.Places(building, Pro.Safe, Pro.Width, Pro.Height, true, PartKind.Bar, PartKind.Plate)[ControlKind.Stick]);
        EngineChecks.Require(Math.Abs(stick - 197) < 0.01f, $"The stick ends at {stick}, not above build mode's plates.");
    }

    /// <summary>
    /// The lower edge of <paramref name="place"/>.
    /// </summary>
    private static float Bottom(UiRect place) => place.Y + place.Height;

    /// <summary>
    /// The file gives the same layout back. One that is damaged, or without Hide, is not used and stays; the usual layout has no file.
    /// </summary>
    private static void LayoutIsKept(string file)
    {
        EngineChecks.Require(ControlLayoutFile.Read(file) is null, "There is a layout before the first one was saved.");
        LayoutEditing editing = Pro.Edit();
        editing.Add(ControlKind.AttackMove);
        ControlLayout layout = editing.Result()!;
        EngineChecks.Require(ControlLayoutFile.Write(file, layout), "The layout was not saved.");

        ControlLayout? read = ControlLayoutFile.Read(file);
        EngineChecks.Require(read is not null && read.Opacity == layout.Opacity && read.Controls.SequenceEqual(layout.Controls), "The saved layout is another one.");
        EngineChecks.Require(Pro.Edit(read).Places.Count == editing.Places.Count, "The editor does not start with the saved layout.");

        string good = File.ReadAllText(file);
        foreach (string bad in (string[])["", "{", "null", "{}", good.Replace("\"hide\"", "\"map\"").Replace("\"Hide\"", "\"Map\""), good.Replace("ttackMove", "ide")])
        {
            File.WriteAllText(file, bad);
            EngineChecks.Require(ControlLayoutFile.Read(file) is null && File.ReadAllText(file) == bad, "A damaged layout was used or changed: " + bad);
        }

        EngineChecks.Require(ControlLayoutFile.Write(file, null) && !File.Exists(file), "The usual layout has a file.");
    }

    /// <summary>
    /// A finger on the middle of <paramref name="kind"/>.
    /// </summary>
    private static void Tap(LayoutEditing editing, ControlKind kind)
    {
        UiRect place = editing.Places[kind];
        Vector2 middle = new(place.X + place.Width / 2, place.Y + place.Height / 2);
        Drag(editing, middle, middle);
        EngineChecks.Require(editing.Selected == kind, $"A tap on {kind} selects {editing.Selected}.");
    }

    /// <summary>
    /// A finger goes from one place to another.
    /// </summary>
    private static void Drag(LayoutEditing editing, Vector2 from, Vector2 to)
    {
        editing.Begin(from);
        editing.Move(to);
        editing.End();
    }

    /// <summary>
    /// Every control is where the rules allow it.
    /// </summary>
    private static void RequireFree(Screen screen, IReadOnlyDictionary<ControlKind, UiRect> places)
    {
        foreach ((ControlKind kind, UiRect place) in places)
        {
            bool free = screen.Room.IsFree(place, places.Where(other => other.Key != kind).Select(other => other.Value));
            EngineChecks.Require(free, $"{kind} at {place} is not free on a screen {screen.Width} wide.");
        }
    }

    /// <summary>
    /// A place is the expected one, but for rounding.
    /// </summary>
    private static void Expect(UiRect place, UiRect expected)
    {
        bool same = Math.Abs(place.X - expected.X) < 0.01f && Math.Abs(place.Y - expected.Y) < 0.01f && place.Width == expected.Width;
        EngineChecks.Require(same, $"A control is at {place} instead of {expected}.");
    }
}
