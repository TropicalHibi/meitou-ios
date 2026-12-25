using SilkKey = Silk.NET.Input.Key;
using Usage = UIKit.UIKeyboardHidUsage;

namespace Meitou.Ios.Input;

/// <summary>
/// A Bluetooth keyboard's keys under the names the game uses.
/// </summary>
internal static class KeyboardKeys
{
    /// <summary>
    /// How the text of a key without a character starts, as in "UIKeyInputUpArrow".
    /// </summary>
    private const string NamedInput = "UIKeyInput";

    /// <summary>
    /// The game's key at a place on the keyboard; null for one the game has no name for. Runs that both sides number alike are counted off.
    /// </summary>
    public static SilkKey? Map(Usage usage) => usage switch
    {
        >= Usage.KeyboardA and <= Usage.KeyboardZ => SilkKey.A + (int)(usage - Usage.KeyboardA),
        >= Usage.Keyboard1 and <= Usage.Keyboard9 => SilkKey.Number1 + (int)(usage - Usage.Keyboard1),
        Usage.Keyboard0 => SilkKey.Number0,
        >= Usage.KeyboardF1 and <= Usage.KeyboardF12 => SilkKey.F1 + (int)(usage - Usage.KeyboardF1),
        >= Usage.KeyboardF13 and <= Usage.KeyboardF24 => SilkKey.F13 + (int)(usage - Usage.KeyboardF13),
        >= Usage.Keypad1 and <= Usage.KeypadPeriod or >= Usage.KeypadNumLock and <= Usage.KeypadEnter or Usage.KeypadEqualSign => MapKeypad(usage),
        >= Usage.KeyboardLeftControl and <= Usage.KeyboardRightGui => MapModifier(usage),
        _ => MapNamed(usage),
    };

    /// <summary>
    /// The characters the key types with the modifiers held; none for a key without a character and for a shortcut (Command, Control).
    /// </summary>
    public static string Text(UIKey key)
    {
        if ((key.ModifierFlags & (UIKeyModifierFlags.Command | UIKeyModifierFlags.Control)) != 0) return "";

        string text = key.Characters;
        return text.StartsWith(NamedInput, StringComparison.Ordinal) || text.Any(char.IsControl) ? "" : text;
    }

    /// <summary>
    /// The number block's keys.
    /// </summary>
    private static SilkKey? MapKeypad(Usage usage) => usage switch
    {
        >= Usage.Keypad1 and <= Usage.Keypad9 => SilkKey.Keypad1 + (int)(usage - Usage.Keypad1),
        Usage.Keypad0 => SilkKey.Keypad0,
        Usage.KeypadPeriod => SilkKey.KeypadDecimal,
        Usage.KeypadSlash => SilkKey.KeypadDivide,
        Usage.KeypadAsterisk => SilkKey.KeypadMultiply,
        Usage.KeypadHyphen => SilkKey.KeypadSubtract,
        Usage.KeypadPlus => SilkKey.KeypadAdd,
        Usage.KeypadEnter => SilkKey.KeypadEnter,
        Usage.KeypadEqualSign => SilkKey.KeypadEqual,
        Usage.KeypadNumLock => SilkKey.NumLock,
        _ => null,
    };

    /// <summary>
    /// Control, Shift, Alt (Option) and Command, left and right.
    /// </summary>
    private static SilkKey? MapModifier(Usage usage) => usage switch
    {
        Usage.KeyboardLeftControl => SilkKey.ControlLeft,
        Usage.KeyboardLeftShift => SilkKey.ShiftLeft,
        Usage.KeyboardLeftAlt => SilkKey.AltLeft,
        Usage.KeyboardLeftGui => SilkKey.SuperLeft,
        Usage.KeyboardRightControl => SilkKey.ControlRight,
        Usage.KeyboardRightShift => SilkKey.ShiftRight,
        Usage.KeyboardRightAlt => SilkKey.AltRight,
        Usage.KeyboardRightGui => SilkKey.SuperRight,
        _ => null,
    };

    /// <summary>
    /// The punctuation, editing and movement keys. The two extra keys of non-US keyboards are named as GLFW names them.
    /// </summary>
    private static SilkKey? MapNamed(Usage usage) => usage switch
    {
        Usage.KeyboardReturnOrEnter => SilkKey.Enter,
        Usage.KeyboardEscape => SilkKey.Escape,
        Usage.KeyboardDeleteOrBackspace => SilkKey.Backspace,
        Usage.KeyboardTab => SilkKey.Tab,
        Usage.KeyboardSpacebar => SilkKey.Space,
        Usage.KeyboardHyphen => SilkKey.Minus,
        Usage.KeyboardEqualSign => SilkKey.Equal,
        Usage.KeyboardOpenBracket => SilkKey.LeftBracket,
        Usage.KeyboardCloseBracket => SilkKey.RightBracket,
        Usage.KeyboardBackslash => SilkKey.BackSlash,
        Usage.KeyboardNonUSPound => SilkKey.BackSlash,
        Usage.KeyboardNonUSBackslash => SilkKey.World1,
        Usage.KeyboardSemicolon => SilkKey.Semicolon,
        Usage.KeyboardQuote => SilkKey.Apostrophe,
        Usage.KeyboardGraveAccentAndTilde => SilkKey.GraveAccent,
        Usage.KeyboardComma => SilkKey.Comma,
        Usage.KeyboardPeriod => SilkKey.Period,
        Usage.KeyboardSlash => SilkKey.Slash,
        Usage.KeyboardCapsLock => SilkKey.CapsLock,
        Usage.KeyboardPrintScreen => SilkKey.PrintScreen,
        Usage.KeyboardScrollLock => SilkKey.ScrollLock,
        Usage.KeyboardPause => SilkKey.Pause,
        Usage.KeyboardInsert => SilkKey.Insert,
        Usage.KeyboardHome => SilkKey.Home,
        Usage.KeyboardPageUp => SilkKey.PageUp,
        Usage.KeyboardDeleteForward => SilkKey.Delete,
        Usage.KeyboardEnd => SilkKey.End,
        Usage.KeyboardPageDown => SilkKey.PageDown,
        Usage.KeyboardRightArrow => SilkKey.Right,
        Usage.KeyboardLeftArrow => SilkKey.Left,
        Usage.KeyboardDownArrow => SilkKey.Down,
        Usage.KeyboardUpArrow => SilkKey.Up,
        Usage.KeyboardApplication => SilkKey.Menu,
        _ => null,
    };
}
