using CoreGraphics;
using Meitou.Game.Host.Input;

namespace Meitou.Ios.Touch;

/// <summary>
/// Builds the buttons over the picture. The pictures on them are iOS's own (SF Symbols). Main thread.
/// </summary>
internal sealed class TouchButtons(PlayerKeys keys, KeyHolds holds)
{
    /// <summary>
    /// How long Menu, Load and the editor's button have to be held: a slip must not load an old game, or end the game on its title screen, where Esc quits.
    /// </summary>
    private const double SafeHold = 0.5;

    /// <summary>
    /// The size of the letters on a key, and of the picture on a button of <see cref="ControlSizes.Button"/> points that the player made larger.
    /// </summary>
    private const float Letters = 14, Picture = 17;

    /// <summary>
    /// A button that holds a key of the game, or a modifier, while a finger is on it.
    /// </summary>
    public UIButton Key(UIButton button, InputAction? action, KeyModifiers modifier = KeyModifiers.None)
    {
        OnHold(button, held =>
        {
            if (held) holds.Hold(button.Handle, action, modifier);
            else holds.Release(button.Handle);
        });
        return button;
    }

    /// <summary>
    /// A button that presses a key of the game once it was held for a moment.
    /// </summary>
    public UIButton HeldKey(UIButton button, InputAction action)
    {
        OnLongPress(button, () => keys.Click(action));
        return button;
    }

    /// <summary>
    /// A button that does something of the app's when it was tapped.
    /// </summary>
    public static UIButton Tapped(UIButton button, Action pressed)
    {
        button.TouchUpInside += (_, _) => pressed();
        return button;
    }

    /// <summary>
    /// Calls <paramref name="pressed"/> once a finger has rested on the button for a moment; lifting it is then no tap. While <paramref name="can"/> says
    /// no, a long press is a tap like any other.
    /// </summary>
    public static void OnLongPress(UIButton button, Action pressed, Func<bool>? can = null) => button.AddGestureRecognizer(new UILongPressGestureRecognizer(press =>
    {
        if (press.State == UIGestureRecognizerState.Began) pressed();
    })
    {
        MinimumPressDuration = SafeHold,
        ShouldBegin = _ => can?.Invoke() != false,
    });

    /// <summary>
    /// Calls <paramref name="changed"/> with true when a finger comes down on the button and with false when it lifts, wherever that is.
    /// </summary>
    public static void OnHold(UIButton button, Action<bool> changed)
    {
        button.AddTarget((_, _) => changed(true), UIControlEvent.TouchDown);
        button.AddTarget((_, _) => changed(false), UIControlEvent.TouchUpInside | UIControlEvent.TouchUpOutside | UIControlEvent.TouchCancel);
    }

    /// <summary>
    /// A button for <paramref name="kind"/>, whose place and size <see cref="Put"/> sets.
    /// </summary>
    public static UIButton New(ControlKind kind)
    {
        string? key = ControlLook.KeyName(kind);
        UIButton button = NewButton(key is null ? ControlLook.Symbol(kind) : null, ControlLook.Name(kind));
        if (key is null) return button;

        button.SetTitle(key, UIControlState.Normal);
        button.TitleLabel.AdjustsFontSizeToFitWidth = true;
        return button;
    }

    /// <summary>
    /// A square button of the usual size, for a row.
    /// </summary>
    public static UIButton NewSquare(string symbol, string name)
    {
        UIButton button = NewButton(symbol, name);
        NSLayoutConstraint.ActivateConstraints(
        [
            button.WidthAnchor.ConstraintEqualTo(ControlSizes.Button),
            button.HeightAnchor.ConstraintEqualTo(ControlSizes.Button),
        ]);
        return button;
    }

    /// <summary>
    /// Puts a button at <paramref name="place"/>. What is on it grows with the size the player gave it.
    /// </summary>
    public static void Put(UIButton button, ControlKind kind, CGRect place)
    {
        button.Frame = place;
        float larger = (float)place.Width / ControlSizes.Usual(kind);
        if (ControlLook.KeyName(kind) is not null) button.TitleLabel.Font = UIFont.BoldSystemFontOfSize(Letters * larger)!;
        else button.SetPreferredSymbolConfiguration(larger == 1 ? null : UIImageSymbolConfiguration.Create(Picture * larger), UIControlState.Normal);
    }

    /// <summary>
    /// A dark button with a picture or without one.
    /// </summary>
    private static UIButton NewButton(string? symbol, string name)
    {
        UIButton button = UIButton.FromType(UIButtonType.System);
        if (symbol is not null) button.SetImage(UIImage.GetSystemImage(symbol), UIControlState.Normal);
        button.TintColor = UIColor.White;
        button.BackgroundColor = UIColor.Black.ColorWithAlpha(0.45f);
        button.Layer.CornerRadius = 10;
        button.AccessibilityLabel = name;
        return button;
    }
}
