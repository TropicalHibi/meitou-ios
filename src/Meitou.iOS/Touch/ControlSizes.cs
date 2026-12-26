namespace Meitou.Ios.Touch;

/// <summary>
/// How large the controls are, in points.
/// </summary>
internal static class ControlSizes
{
    /// <summary>
    /// A button's width and height: the least that Apple's guidelines ask for.
    /// </summary>
    public const float Button = 44;

    /// <summary>
    /// The width and height of the Right click button, which is held while the other hand taps.
    /// </summary>
    public const float LargeButton = 60;

    /// <summary>
    /// The camera stick's width and height.
    /// </summary>
    public const float Stick = 116;

    /// <summary>
    /// The largest button.
    /// </summary>
    private const float MostButton = 88;

    /// <summary>
    /// The smallest and the largest stick.
    /// </summary>
    private const float LeastStick = 88, MostStick = 176;

    /// <summary>
    /// The width and height of <paramref name="kind"/> before the player changes it.
    /// </summary>
    public static float Usual(ControlKind kind) => kind switch
    {
        ControlKind.Stick => Stick,
        ControlKind.RightClick => LargeButton,
        _ => Button,
    };

    /// <summary>
    /// The smallest and the largest that the player can make <paramref name="kind"/>.
    /// </summary>
    public static (float Least, float Most) Limits(ControlKind kind) => kind == ControlKind.Stick ? (LeastStick, MostStick) : (Button, MostButton);
}
