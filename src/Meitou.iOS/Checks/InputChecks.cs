using System.Numerics;
using Meitou.Ios.Input;
using SilkButton = Silk.NET.Input.MouseButton;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks the rules of <c>IGameInput</c> that <see cref="PhoneInput"/> has to keep: the order of the events, the state at each one, and nothing left
/// held when the app loses the focus.
/// </summary>
internal static class InputChecks
{
    /// <summary>
    /// Runs the checks.
    /// </summary>
    public static void Run(CheckLog log)
    {
        TapAndKeysInOrder();
        FocusLossReleasesAll();
        PointerMovesFromWhereTheGamePutIt();
        NextFrameWaits();
        log.Write("  order, focus and pointer");
    }

    /// <summary>
    /// Events come in the order they were posted, none before they are raised, a repeated press and a stray release not at all.
    /// </summary>
    private static void TapAndKeysInOrder()
    {
        (PhoneInput input, List<string> seen) = Recorded();
        input.PressKey(SilkKey.ShiftLeft);
        input.PressKey(SilkKey.ShiftLeft);
        input.TypeText("ab");
        input.Tap(new Vector2(10, 20));
        input.ReleaseKey(SilkKey.ShiftLeft);
        input.ReleaseKey(SilkKey.ShiftLeft);
        input.Scroll(1);
        Expect(seen, "");

        input.RaiseEvents();
        Expect(seen, "ShiftLeft down held, a, b, placed 10 20, Left down 10 20, Left up 10 20, ShiftLeft up free, wheel 1");
    }

    /// <summary>
    /// Every key and button is let go before the game hears that the focus is lost, and the release that comes later is not repeated.
    /// </summary>
    private static void FocusLossReleasesAll()
    {
        (PhoneInput input, List<string> seen) = Recorded();
        input.Pointer = new Vector2(1, 2);
        input.PressKey(SilkKey.W);
        input.PressButton(SilkButton.Right);
        input.ChangeFocus(false);
        input.ReleaseKey(SilkKey.W);
        input.ReleaseButton(SilkButton.Right);
        input.ChangeFocus(true);

        input.RaiseEvents();
        Expect(seen, "W down held, Right down 1 2, W up free, Right up 1 2, focus False, focus True");
    }

    /// <summary>
    /// The game holds the pointer in place by setting it: the next movement starts there. Without a pointer there is nothing to move.
    /// </summary>
    private static void PointerMovesFromWhereTheGamePutIt()
    {
        (PhoneInput input, List<string> seen) = Recorded();
        input.MovePointer(new Vector2(5, 5));
        input.Tap(new Vector2(100, 100));
        input.RaiseEvents();
        seen.Clear();

        input.MovePointer(new Vector2(3, 4));
        input.Pointer = new Vector2(50, 60);
        input.RaiseEvents();
        Expect(seen, "moved 53 64");
        EngineChecks.Require(input.Pointer == new Vector2(53, 64), "The pointer is at " + input.Pointer + ".");
    }

    /// <summary>
    /// What was posted after the end of a frame comes with the next one.
    /// </summary>
    private static void NextFrameWaits()
    {
        (PhoneInput input, List<string> seen) = Recorded();
        input.PlacePointer(new Vector2(1, 2));
        input.PressButton(SilkButton.Left);
        input.NextFrame();
        input.MovePointerTo(new Vector2(3, 4));

        input.RaiseEvents();
        Expect(seen, "placed 1 2, Left down 1 2");

        input.RaiseEvents();
        Expect(seen, "placed 1 2, Left down 1 2, moved 3 4");
    }

    /// <summary>
    /// An input whose events are written down with the state the game would see at each; <paramref name="clock"/> times its holds.
    /// </summary>
    internal static (PhoneInput Input, List<string> Seen) Recorded(TimeProvider? clock = null)
    {
        List<string> seen = [];
        PhoneInput input = new(() => null, _ => { }, clock);
        input.KeyDown += key => seen.Add(key + " down " + Held(key));
        input.KeyUp += key => seen.Add(key + " up " + Held(key));
        input.Typed += character => seen.Add(character.ToString());
        input.PointerMoved += at => seen.Add("moved " + Text(at));
        input.PointerPlaced += at => seen.Add("placed " + Text(at));
        input.ButtonDown += button => seen.Add(button + " down " + Text(input.Pointer!.Value));
        input.ButtonUp += button => seen.Add(button + " up " + Text(input.Pointer!.Value));
        input.Scrolled += notches => seen.Add("wheel " + notches);
        input.FocusChanged += focused => seen.Add("focus " + focused);
        return (input, seen);

        string Held(SilkKey key) => input.IsDown(key) ? "held" : "free";
    }

    /// <summary>
    /// A position of whole points.
    /// </summary>
    private static string Text(Vector2 at) => (int)at.X + " " + (int)at.Y;

    /// <summary>
    /// Fails unless exactly these events were seen.
    /// </summary>
    internal static void Expect(List<string> seen, string expected)
    {
        string got = string.Join(", ", seen);
        EngineChecks.Require(got == expected, "Expected \"" + expected + "\", got \"" + got + "\".");
    }
}
