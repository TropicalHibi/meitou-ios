namespace Meitou.Ios.Input;

/// <summary>
/// The phone's clipboard, for the game thread.
/// </summary>
internal static class PhoneClipboard
{
    /// <summary>
    /// The clipboard's text; null when it holds none. iOS may first ask the player whether to allow the paste, and the caller waits for the answer.
    /// </summary>
    public static string? Read() => UIPasteboard.General.HasStrings ? UIPasteboard.General.String : null;

    /// <summary>
    /// Replaces the clipboard's text.
    /// </summary>
    public static void Write(string text) => UIPasteboard.General.String = text;
}
