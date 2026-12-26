using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Ios.Input;
using Meitou.Ios.Touch;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that fingers give the game the right mouse and keys, in the right order, and that nothing stays held.
/// </summary>
internal static class TouchChecks
{
    /// <summary>
    /// Runs the checks in a folder of their own, deleted afterwards.
    /// </summary>
    public static void Run(CheckLog log)
    {
        using MadeUpKenshi made = new();
        string settings = Path.Combine(made.Documents, UserConfig.FileName);

        OneFingerClicksAndDrags();
        LongPressIsTheRightButton();
        ShortLongPressOpensTheMenu();
        RightClickButtonClicksAtOnce();
        TwoFingersNeverClick();
        NothingStaysHeld();
        MagnifiedTouchesLand();
        MenusScroll();
        PictureMovesOverTheKeyboard();
        NeedsAreToldOnce();
        log.Write("  gestures");

        StickMovesTheCamera();
        ButtonsFollowThePlayersKeys(made, settings);
        ScreenKeysAreHeld();
        CursorPadMovesAndClicks();
        log.Write("  stick and keys");

        InterfaceIsMadeLargerOnce(settings);
        log.Write("  larger interface");
    }

    #region Gestures

    /// <summary>
    /// A tap clicks where the finger came down, also when it slipped a little. A drag presses there too, and moves from the next frame on.
    /// </summary>
    private static void OneFingerClicksAndDrags()
    {
        Fingers fingers = new();
        fingers.Gestures.Begin(1, new Vector2(100, 100), 0);
        fingers.Move(1, new Vector2(105, 100), 0.05);
        fingers.Gestures.End(1, 0.1);
        fingers.Expect("placed 100 100, Left down 100 100, Left up 100 100");

        fingers.Gestures.Begin(1, new Vector2(100, 100), 1);
        fingers.Move(1, new Vector2(120, 100), 1.05);
        fingers.Expect("placed 100 100, Left down 100 100");
        fingers.Expect("", newFrame: false);
        fingers.Expect("moved 120 100");

        // A second finger changes nothing, and does not end the drag when it lifts.
        fingers.Gestures.Begin(2, new Vector2(300, 100), 1.1);
        fingers.Gestures.End(2, 1.2);
        fingers.Move(1, new Vector2(140, 100), 2);
        fingers.Gestures.End(1, 2.1);
        fingers.Expect("moved 140 100, Left up 140 100");
    }

    /// <summary>
    /// A resting finger holds the right button until it lifts, and at least until the game's order menu has opened.
    /// </summary>
    private static void LongPressIsTheRightButton()
    {
        Fingers fingers = new();
        fingers.Gestures.Begin(1, new Vector2(50, 60), 0);
        EngineChecks.Require(fingers.Gestures.NextTime == 0.35, "The long press waits until " + fingers.Gestures.NextTime + ".");
        fingers.Gestures.Elapsed(0.34);
        fingers.Expect("");
        fingers.Gestures.Elapsed(0.35);
        fingers.Expect("placed 50 60, Right down 50 60");

        fingers.Gestures.End(1, 2);
        EngineChecks.Require(fingers.Gestures.NextTime is null, "Something still waits after the long press.");
        fingers.Clock.Now = TimeSpan.FromSeconds(2);
        fingers.Expect("");
        fingers.Expect("");
        fingers.Expect("Right up 50 60");

        fingers.Gestures.Begin(1, new Vector2(50, 60), 3);
        fingers.Gestures.Elapsed(3.35);
        fingers.Move(1, new Vector2(80, 60), 4);
        fingers.Expect("placed 50 60, Right down 50 60");
        fingers.Expect("moved 80 60");
    }

    /// <summary>
    /// A finger that lifts just after the long press lets go only when the game has drawn a frame after the order menu's time, however slow the frames are
    /// and whatever comes next: sooner it would be a quick order.
    /// </summary>
    private static void ShortLongPressOpensTheMenu()
    {
        Fingers fingers = new();
        fingers.Gestures.Begin(1, new Vector2(50, 60), 0);
        fingers.Gestures.Elapsed(0.35);
        fingers.Gestures.End(1, 0.36);
        fingers.Gestures.Begin(1, new Vector2(10, 20), 0.4);
        fingers.Gestures.End(1, 0.45);
        fingers.Expect("placed 50 60, Right down 50 60");
        fingers.Expect("");

        fingers.Clock.Now = TimeSpan.FromSeconds(0.29);
        fingers.Expect("");
        fingers.Clock.Now = TimeSpan.FromSeconds(5);
        fingers.Expect("", newFrame: false);
        fingers.Expect("");
        fingers.Expect("", newFrame: false);
        fingers.Expect("Right up 50 60, placed 10 20, Left down 10 20, Left up 10 20");
    }

    /// <summary>
    /// With Right click held a tap is a right click, let go in the same frame, before a menu can open.
    /// </summary>
    private static void RightClickButtonClicksAtOnce()
    {
        Fingers fingers = new();
        fingers.Gestures.RightClick = true;
        fingers.Gestures.Begin(1, new Vector2(10, 20), 0);
        fingers.Gestures.RightClick = false;
        fingers.Gestures.End(1, 0.1);
        fingers.Expect("placed 10 20, Right down 10 20, Right up 10 20");
    }

    /// <summary>
    /// A pinch gives whole notches at the fingers, a drag turns with the middle button from one place, and neither clicks.
    /// </summary>
    private static void TwoFingersNeverClick()
    {
        Fingers fingers = new();
        fingers.Two(0);
        fingers.Gestures.End(1, 0.1);
        fingers.Gestures.End(2, 0.2);
        fingers.Expect("");

        fingers.Two(1);
        fingers.Move(2, new Vector2(230, 100), 1.1);
        fingers.Expect("placed 165 100, wheel 1, wheel 1");
        fingers.Move(2, new Vector2(198, 100), 1.2);
        fingers.Expect("placed 149 100, wheel -1, wheel -1");
        fingers.Gestures.End(1, 1.3);
        fingers.Move(2, new Vector2(400, 100), 1.4);
        fingers.Gestures.End(2, 5);
        fingers.Expect("");

        fingers.Two(6);
        fingers.Gestures.Move([(1, new Vector2(130, 100)), (2, new Vector2(220, 100))], 6.1);
        fingers.Gestures.Move([(1, new Vector2(150, 100)), (2, new Vector2(240, 100))], 6.2);
        fingers.Gestures.End(1, 6.3);
        fingers.Gestures.End(2, 6.4);
        fingers.Expect("placed 150 100, Middle down 150 100, moved 150 100, moved 170 100, Middle up 170 100");
    }

    /// <summary>
    /// When the touches are taken away, a held button is let go and nothing is clicked.
    /// </summary>
    private static void NothingStaysHeld()
    {
        Fingers fingers = new();
        fingers.Gestures.Begin(1, new Vector2(1, 1), 0);
        fingers.Gestures.Cancel();
        fingers.Gestures.End(1, 0.1);
        fingers.Expect("");

        fingers.Gestures.Begin(1, new Vector2(50, 60), 1);
        fingers.Gestures.Elapsed(1.35);
        fingers.Gestures.Cancel();
        fingers.Expect("placed 50 60, Right down 50 60");
        fingers.Expect("");
        fingers.Clock.Now = TimeSpan.FromSeconds(0.5);
        fingers.Expect("");
        fingers.Expect("Right up 50 60");

        fingers.Two(2);
        fingers.Move(1, new Vector2(100, 130), 2.1);
        fingers.Gestures.Cancel();
        fingers.Expect("placed 150 100, Middle down 150 100, moved 150 100, Middle up 150 100");
        EngineChecks.Require(fingers.Gestures.NextTime is null, "Something still waits after the touches were taken away.");
    }

    /// <summary>
    /// Magnified, a tap lands on what is under the finger, and two fingers move the picture, not past its edge.
    /// </summary>
    private static void MagnifiedTouchesLand()
    {
        Fingers fingers = new();
        fingers.Magnifier.Resize(new Vector2(800, 400));
        fingers.Magnifier.Toggle();
        fingers.Gestures.Begin(1, new Vector2(400, 200), 0);
        fingers.Gestures.End(1, 0.1);
        fingers.Gestures.Begin(1, new Vector2(0, 0), 1);
        fingers.Gestures.End(1, 1.1);
        fingers.Expect("placed 400 200, Left down 400 200, Left up 400 200, placed 200 100, Left down 200 100, Left up 200 100");

        fingers.Two(2);
        fingers.Move(1, new Vector2(100, 130), 2.1);
        fingers.Move(1, new Vector2(100, 2000), 2.2);
        fingers.Gestures.End(1, 2.3);
        fingers.Gestures.End(2, 2.3);
        fingers.Expect("");
        EngineChecks.Require(fingers.Magnifier.Corner == new Vector2(-400, 0), "The picture's corner is at " + fingers.Magnifier.Corner + ".");

        fingers.Magnifier.Toggle();
        EngineChecks.Require(fingers.Magnifier.ToPicture(new Vector2(7, 8)) == new Vector2(7, 8), "The whole picture is not where it was.");
    }

    /// <summary>
    /// In a menu a finger that moves up or down turns the wheel under where it came down, one that moves to the side drags, and a tap still clicks.
    /// </summary>
    private static void MenusScroll()
    {
        Fingers fingers = new();
        List<Vector2> tapped = [];
        fingers.Gestures.InMenu = true;
        fingers.Gestures.Tapped = tapped.Add;
        fingers.Gestures.Begin(1, new Vector2(100, 200), 0);
        fingers.Move(1, new Vector2(102, 130), 0.1);
        fingers.Move(1, new Vector2(102, 170), 0.2);
        fingers.Gestures.End(1, 0.3);
        fingers.Expect("placed 100 200, wheel -1, wheel -1, wheel 1");

        fingers.Gestures.Begin(1, new Vector2(100, 200), 1);
        fingers.Move(1, new Vector2(130, 205), 1.1);
        fingers.Gestures.End(1, 1.2);
        fingers.Expect("placed 100 200, Left down 100 200");
        fingers.Expect("moved 130 205, Left up 130 205");
        EngineChecks.Require(tapped.Count == 0, "A drag counted as a tap.");

        // Two fingers drag a map in any direction.
        fingers.Two(1.5);
        fingers.Gestures.Move([(1, new Vector2(100, 130)), (2, new Vector2(200, 130))], 1.6);
        fingers.Gestures.Move([(1, new Vector2(100, 150)), (2, new Vector2(200, 150))], 1.7);
        fingers.Gestures.End(1, 1.8);
        fingers.Gestures.End(2, 1.8);
        fingers.Expect("placed 150 100, Left down 150 100");
        fingers.Expect("moved 150 100, moved 150 120, Left up 150 120");

        // A menu that closes ends the scroll with it.
        fingers.Gestures.Begin(1, new Vector2(100, 200), 1.9);
        fingers.Move(1, new Vector2(100, 160), 1.91);
        fingers.Gestures.InMenu = false;
        fingers.Move(1, new Vector2(100, 40), 1.92);
        fingers.Gestures.End(1, 1.93);
        fingers.Expect("placed 100 200, wheel -1");
        fingers.Gestures.InMenu = true;

        fingers.Gestures.Begin(1, new Vector2(7, 8), 2);
        fingers.Gestures.End(1, 2.1);
        fingers.Expect("placed 7 8, Left down 7 8, Left up 7 8");
        EngineChecks.Require(tapped.SequenceEqual([new Vector2(7, 8)]), "The tap was not told.");
    }

    /// <summary>
    /// The picture moves up only as far as the text field needs, a touch still lands on what is under it, and the picture comes back.
    /// </summary>
    private static void PictureMovesOverTheKeyboard()
    {
        Magnifier magnifier = new();
        magnifier.Resize(new Vector2(800, 400));
        magnifier.LiftOver(100, 220);
        EngineChecks.Require(magnifier.Lift == 0, "The picture moved up by " + magnifier.Lift + " for a field that showed.");

        magnifier.LiftOver(300, 220);
        EngineChecks.Require(magnifier.Lift == 128, "The picture moved up by " + magnifier.Lift + ".");
        EngineChecks.Require(magnifier.ToPicture(new Vector2(10, 172)) == new Vector2(10, 300), "A touch lands beside the lifted field.");

        magnifier.LiftOver(300, 0);
        EngineChecks.Require(magnifier.Lift == 0, "The picture did not come back.");
    }

    /// <summary>
    /// The app hears of a change once, and a frame without the text field's place keeps the last one.
    /// </summary>
    private static void NeedsAreToldOnce()
    {
        PhoneInput input = new(() => null, _ => { });
        List<InterfaceNeeds> told = [];
        input.NeedsChanged += told.Add;
        InterfaceNeeds field = new(true, true, new UiRect(0.1f, 0.2f, 0.3f, 0.1f));
        input.ShowNeeds(field);
        input.ShowNeeds(field);
        input.ShowNeeds(field with { Field = null });
        input.ShowNeeds(default);

        EngineChecks.Require(told.SequenceEqual([field, default]), "The app was told " + string.Join(" | ", told) + ".");
    }

    #endregion

    #region Stick and keys

    /// <summary>
    /// The stick holds one key or two next to each other, and none in the middle.
    /// </summary>
    private static void StickMovesTheCamera()
    {
        (PhoneInput input, List<string> seen) = InputChecks.Recorded();
        StickKeys stick = new(new PlayerKeys(input));
        stick.Push(new Vector2(0.1f, 0));
        stick.Push(new Vector2(0, -1));
        stick.Push(new Vector2(0.7f, -0.7f));
        stick.Push(new Vector2(1, 0.1f));
        stick.Push(Vector2.Zero);

        input.RaiseEvents();
        InputChecks.Expect(seen, "W down held, D down held, W up free, D up free");
    }

    /// <summary>
    /// A button presses the key in the player's <c>controls.cfg</c>, then the one from the settings as soon as they are saved, and lets go of the key it
    /// pressed. An action without a key does nothing.
    /// </summary>
    private static void ButtonsFollowThePlayersKeys(MadeUpKenshi made, string settings)
    {
        string kenshi = made.Fill("Kenshi");
        File.WriteAllText(Path.Combine(kenshi, "controls.cfg"), "1\npause=P\nmouse_rotate=Mouse4\n");
        (PhoneInput input, List<string> seen) = InputChecks.Recorded();
        input.Pointer = Vector2.Zero;
        PlayerKeys keys = new(input);
        keys.Click(InputAction.Pause);
        keys.Use(kenshi, settings);
        keys.Click(InputAction.Pause);
        keys.Press(InputAction.Orbit, mouseFirst: true);
        keys.ReleaseAll();

        keys.Press(InputAction.Pause);
        UserConfig saved = UserConfig.LoadFrom(settings, []);
        saved.Bindings = new Dictionary<string, string> { ["Pause"] = "K", ["QuickLoad"] = "", ["Select"] = "Mouse:Middle" };
        saved.Save();
        keys.Release(InputAction.Pause);
        keys.Click(InputAction.Pause);
        keys.Click(InputAction.QuickLoad);

        input.RaiseEvents();
        InputChecks.Expect(seen, "Space down held, Space up free, P down held, P up free, Button4 down 0 0, Button4 up 0 0, "
            + "P down held, P up free, K down held, K up free");
        EngineChecks.Require(keys.Mouse(InputAction.Select) == Silk.NET.Input.MouseButton.Middle, "A tap does not follow the player's Select button.");
        File.Delete(settings);
    }

    /// <summary>
    /// A finger holds a key drawn in the picture until it lifts, the last finger lifts, or the key goes away.
    /// </summary>
    private static void ScreenKeysAreHeld()
    {
        (PhoneInput input, List<string> seen) = InputChecks.Recorded();
        ScreenKey shift = new(new UiRect(0, 0, 0.1f, 0.1f), null, KeyModifiers.Shift), save = new(new UiRect(0, 0.1f, 0.1f, 0.1f), InputAction.QuickSave, 0);
        KeyHolds holds = new(new PlayerKeys(input));
        ScreenKeys keys = new(holds);
        keys.Show([shift, save]);

        EngineChecks.Require(!keys.Begin(1, new Vector2(0.5f, 0.05f)) && !keys.End(1), "A finger beside the keys counts as one on a key.");
        EngineChecks.Require(keys.Begin(1, new Vector2(0.05f, 0.05f)), "A finger on Shift does not count.");
        keys.Begin(2, new Vector2(0.05f, 0.05f));
        keys.Begin(3, new Vector2(0.05f, 0.15f));
        keys.End(3);
        keys.End(1);
        input.RaiseEvents();
        InputChecks.Expect(seen, "ShiftLeft down held, F5 down held, F5 up free");
        seen.Clear();

        // A button of the player's holds the same key, and goes on holding it.
        holds.Hold(100, null, KeyModifiers.Shift);
        keys.End(2);
        input.RaiseEvents();
        InputChecks.Expect(seen, "");
        keys.Begin(2, new Vector2(0.05f, 0.05f));
        holds.Release(100);

        // The key moved on the screen, and then went away.
        keys.Show([shift with { Part = new UiRect(0.5f, 0, 0.1f, 0.1f) }]);
        input.RaiseEvents();
        InputChecks.Expect(seen, "");
        keys.Show([]);
        input.RaiseEvents();
        InputChecks.Expect(seen, "ShiftLeft up free");
    }

    /// <summary>
    /// The pad moves the pointer from the middle by twice the finger's way, inside the screen, and a tap on it clicks there. A finger on the picture takes
    /// the drawn pointer away.
    /// </summary>
    private static void CursorPadMovesAndClicks()
    {
        (PhoneInput input, List<string> seen) = InputChecks.Recorded();
        CursorPad pad = new(input, new PlayerKeys(input)) { Screen = new Vector2(800, 400) };
        pad.Show();
        pad.Begin(new Vector2(50, 50), 0);
        pad.Move(new Vector2(60, 50));
        pad.Move(new Vector2(70, 45));
        pad.End(0.1);
        pad.Begin(new Vector2(50, 50), 1);
        pad.Move(new Vector2(53, 50));
        pad.End(1.1);
        input.RaiseEvents();
        InputChecks.Expect(seen, "moved 400 200, moved 420 190, Left down 420 190, Left up 420 190");
        EngineChecks.Require(input.PointerKind == PointerKind.Drawn, "The pad's pointer is not drawn.");
        seen.Clear();

        pad.RightClick = true;
        pad.Magnification = 2;
        pad.Begin(new Vector2(50, 50), 2);
        pad.End(2.1);
        pad.Begin(new Vector2(50, 50), 3);
        pad.Move(new Vector2(100, 50));
        pad.Move(new Vector2(110, 50));
        pad.Move(new Vector2(900, 50));
        pad.End(4);
        input.PlacePointer(new Vector2(10, 20));
        input.RaiseEvents();
        InputChecks.Expect(seen, "Right down 420 190, Right up 420 190, moved 430 190, moved 800 190, placed 10 20");
        EngineChecks.Require(input.PointerKind == PointerKind.None, "The pointer is still drawn after a finger pointed.");
    }

    #endregion

    /// <summary>
    /// The larger interface is written once, also into settings that are there already, and keeps what the player chose.
    /// </summary>
    private static void InterfaceIsMadeLargerOnce(string settings)
    {
        HudRoom room = new(874, 402, 62, 21);
        EngineChecks.Require(TouchSettings.WriteOnce(settings, room), "The larger interface was not written.");

        UserConfig written = UserConfig.LoadFrom(settings, []);
        EngineChecks.Require(written.InterfaceScale == 1.5f, "The interface scale is " + written.InterfaceScale + ".");

        written.InterfaceScale = 1;
        written.Save();
        EngineChecks.Require(!TouchSettings.WriteOnce(settings, room), "The larger interface was written again.");
        EngineChecks.Require(UserConfig.LoadFrom(settings, []).InterfaceScale == 1, "The player's interface scale was replaced.");
    }

    /// <summary>
    /// Gestures on an input whose events are written down.
    /// </summary>
    private sealed class Fingers
    {
        /// <summary>
        /// The input the gestures post to.
        /// </summary>
        private readonly PhoneInput _input;

        /// <summary>
        /// What the game saw.
        /// </summary>
        private readonly List<string> _seen;

        /// <summary>
        /// Makes them, with the game's default keys.
        /// </summary>
        public Fingers()
        {
            (_input, _seen) = InputChecks.Recorded(Clock);
            Gestures = new TouchGestures(_input, new PlayerKeys(_input), Magnifier);
        }

        /// <summary>
        /// The gestures.
        /// </summary>
        public TouchGestures Gestures { get; }

        /// <summary>
        /// The magnifier they ask.
        /// </summary>
        public Magnifier Magnifier { get; } = new();

        /// <summary>
        /// The game thread's clock.
        /// </summary>
        public HandClock Clock { get; } = new();

        /// <summary>
        /// Moves one finger.
        /// </summary>
        public void Move(nint finger, Vector2 at, double time) => Gestures.Move([(finger, at)], time);

        /// <summary>
        /// Puts two fingers down, 100 points apart, finger 1 at the left.
        /// </summary>
        public void Two(double time)
        {
            Gestures.Begin(1, new Vector2(100, 100), time);
            Gestures.Begin(2, new Vector2(200, 100), time);
        }

        /// <summary>
        /// Draws a frame, or only waits in the middle of one, and fails unless the game saw exactly this in it.
        /// </summary>
        public void Expect(string expected, bool newFrame = true)
        {
            _seen.Clear();
            _input.RaiseEvents(newFrame);
            InputChecks.Expect(_seen, expected);
        }
    }
}
