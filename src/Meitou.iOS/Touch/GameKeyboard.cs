using Meitou.Ios.Input;
using SilkKey = Silk.NET.Input.Key;

namespace Meitou.Ios.Touch;

/// <summary>
/// Shows iOS's keyboard and types into the game with it. An invisible view, since the game draws its own text fields. Main thread.
/// </summary>
internal sealed class GameKeyboard(PhoneInput input) : UIView, IUIKeyInput
{
    /// <summary>
    /// Called when the keyboard was closed: another view has to take a Bluetooth keyboard's keys again.
    /// </summary>
    public Action? Closed { get; set; }

    /// <summary>
    /// iOS shows its keyboard for a first responder that takes text.
    /// </summary>
    public override bool CanBecomeFirstResponder => true;

    /// <summary>
    /// Always: the delete key has to work, and the text is the game's.
    /// </summary>
    public bool HasText => true;

    /// <summary>
    /// Never corrects: names in the game are not in the dictionary.
    /// </summary>
    [Export("autocorrectionType")]
    public UITextAutocorrectionType AutocorrectionType { get; set; } = UITextAutocorrectionType.No;

    /// <summary>
    /// Never marks a word as misspelt.
    /// </summary>
    [Export("spellCheckingType")]
    public UITextSpellCheckingType SpellCheckingType { get; set; } = UITextSpellCheckingType.No;

    /// <summary>
    /// Leaves the capitals to the player.
    /// </summary>
    [Export("autocapitalizationType")]
    public UITextAutocapitalizationType AutocapitalizationType { get; set; } = UITextAutocapitalizationType.None;

    /// <summary>
    /// The return key says Done, since it closes the keyboard.
    /// </summary>
    [Export("returnKeyType")]
    public UIReturnKeyType ReturnKeyType { get; set; } = UIReturnKeyType.Done;

    /// <summary>
    /// Dark, like the game.
    /// </summary>
    [Export("keyboardAppearance")]
    public UIKeyboardAppearance KeyboardAppearance { get; set; } = UIKeyboardAppearance.Dark;

    /// <summary>
    /// Shows the keyboard, or closes it when it is there.
    /// </summary>
    public void Toggle()
    {
        if (IsFirstResponder) Close();
        else Show();
    }

    /// <summary>
    /// Shows the keyboard if it is not there.
    /// </summary>
    public void Show()
    {
        if (!IsFirstResponder) BecomeFirstResponder();
    }

    /// <summary>
    /// Closes the keyboard if it is there.
    /// </summary>
    public void Close()
    {
        if (IsFirstResponder && ResignFirstResponder()) Closed?.Invoke();
    }

    /// <summary>
    /// The player typed. Return is the Enter key, and the text is finished with it.
    /// </summary>
    public void InsertText(string text)
    {
        if (text == "\n")
        {
            Click(SilkKey.Enter);
            Close();
            return;
        }

        input.TypeText(text);
    }

    /// <summary>
    /// The player pressed delete.
    /// </summary>
    public void DeleteBackward() => Click(SilkKey.Backspace);

    /// <summary>
    /// Presses a key and lets go of it.
    /// </summary>
    private void Click(SilkKey key)
    {
        input.PressKey(key);
        input.ReleaseKey(key);
    }
}
