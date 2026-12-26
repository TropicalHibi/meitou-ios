using System.Numerics;

namespace Meitou.Ios.Touch;

/// <summary>
/// Enlarges the whole picture, for text and buttons that are too small on a phone, and says which point of the picture lies under a finger. All
/// positions are in points.
/// </summary>
internal sealed class Magnifier
{
    /// <summary>
    /// How much larger the magnified picture is.
    /// </summary>
    private const float Enlargement = 2;

    /// <summary>
    /// The space between a text field and the keyboard.
    /// </summary>
    private const float FieldSpace = 8;

    /// <summary>
    /// The screen's size.
    /// </summary>
    private Vector2 _screen;

    /// <summary>
    /// The picture is enlarged.
    /// </summary>
    public bool On { get; private set; }

    /// <summary>
    /// The picture's size, as a multiple of the screen's.
    /// </summary>
    public float Scale => On ? Enlargement : 1;

    /// <summary>
    /// Where the picture's top left corner lies on the screen: at or beyond the screen's own.
    /// </summary>
    public Vector2 Corner { get; private set; }

    /// <summary>
    /// How far the picture is moved up for the keyboard.
    /// </summary>
    public float Lift { get; private set; }

    /// <summary>
    /// The middle of the picture on the screen.
    /// </summary>
    public Vector2 Middle => Corner + _screen * Scale / 2 - new Vector2(0, Lift);

    /// <summary>
    /// Takes the screen's size.
    /// </summary>
    public void Resize(Vector2 screen)
    {
        _screen = screen;
        Move(Vector2.Zero);
    }

    /// <summary>
    /// Enlarges the picture around the middle of the screen, or shows it whole again.
    /// </summary>
    public void Toggle()
    {
        On = !On;
        Corner = _screen * (1 - Scale) / 2;
    }

    /// <summary>
    /// Moves the picture, as far as it still fills the screen.
    /// </summary>
    public void Move(Vector2 distance) => Corner = Vector2.Clamp(Corner + distance, _screen * (1 - Scale), Vector2.Zero);

    /// <summary>
    /// The point of the picture at a position on the screen, as the game counts it.
    /// </summary>
    public Vector2 ToPicture(Vector2 at) => (at + new Vector2(0, Lift) - Corner) / Scale;

    /// <summary>
    /// Moves the picture up just as far as a text field that ends at <paramref name="fieldBottom"/> in the picture shows over a keyboard
    /// <paramref name="keyboard"/> high (0: there is none).
    /// </summary>
    public void LiftOver(float fieldBottom, float keyboard)
    {
        float bottom = Corner.Y + fieldBottom * Scale + FieldSpace;
        Lift = Math.Clamp(bottom - (_screen.Y - keyboard), 0, keyboard);
    }
}
