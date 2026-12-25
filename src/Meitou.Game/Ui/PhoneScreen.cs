using System.Globalization;
using Meitou.Data.Ui;

namespace Meitou.Game.Ui;

/// <summary>
/// The real size of a phone's or tablet's screen (<c>--phone-screen</c>), and from it the size of the menus: text and rows as large on every device,
/// and less of a window at once where the screen is small. Sizes are in points, the unit a device's
/// maker gives its screens in. <paramref name="Side"/> and <paramref name="Bottom"/> are what the screen's camera, round corners
/// and home bar take at both sides and at the bottom.
/// </summary>
internal sealed record PhoneScreen(float Width, float Height, float Side = 0, float Bottom = 0)
{
    /// <summary>
    /// The least space between a window and the screen's edge, in points.
    /// </summary>
    const float Margin = 8;

    /// <summary>
    /// The space at the top of a screen with less than <see cref="ButtonSide"/> at its sides, where the Feedback button would cover a window's corner.
    /// </summary>
    const float ButtonTop = 32, ButtonSide = 40;

    /// <summary>
    /// A window with less than this share of its full width or height gets its small arrangement.
    /// </summary>
    const float SmallShare = 0.8f;

    /// <summary>
    /// The size at which <c>--phone-screen</c> is written: width x height, then the side and the bottom, which may be left out.
    /// </summary>
    internal static PhoneScreen Parse(string text)
    {
        string[] parts = text.Split('x', ',');
        var numbers = new float[4];
        bool read = parts.Length is 2 or 4;
        for (int i = 0; i < parts.Length && read; i++)
            read = float.TryParse(parts[i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out numbers[i]);

        if (!read || numbers[0] - numbers[2] * 2 < 100 || numbers[1] - numbers[3] < 100)
            throw new ArgumentException($"--phone-screen must be <width>x<height>[,<side>,<bottom>] in points, such as 874x402,62,21, not '{text}'");

        return new(numbers[0], numbers[1], numbers[2], numbers[3]);
    }

    /// <summary>
    /// The size of one point in pixels of a picture of <paramref name="viewportW"/> x <paramref name="viewportH"/>.
    /// </summary>
    internal float Point(float viewportW, float viewportH) => MathF.Min(viewportW / Width, viewportH / Height);

    /// <summary>
    /// The part of the picture that nothing covers, in pixels.
    /// </summary>
    internal UiRect Room(float viewportW, float viewportH)
    {
        float point = Point(viewportW, viewportH);
        float side = MathF.Max(Side, Margin) * point, top = (Side < ButtonSide ? ButtonTop : Margin) * point, bottom = MathF.Max(Bottom, Margin) * point;
        return new(side, top, viewportW - side * 2, viewportH - top - bottom);
    }

    /// <summary>
    /// Places a window whose full size is <paramref name="fullW"/> x <paramref name="fullH"/> of its own units. A unit is a point (these windows are made
    /// of text of 11 to 16 units and rows of 24 to 34), or what it is on a PC (<paramref name="pcScale"/>) where that is larger. The window is as large as
    /// the room allows. Where even its least size (<paramref name="leastW"/> x <paramref name="leastH"/>) does not fit, the unit shrinks until it does.
    /// </summary>
    internal PhoneWindow Window(float viewportW, float viewportH, float pcScale, float fullW, float fullH, float leastW, float leastH)
    {
        var room = Room(viewportW, viewportH);
        float unit = MathF.Max(Point(viewportW, viewportH), pcScale);
        float scale = MathF.Min(unit, MathF.Min(room.Width / leastW, room.Height / leastH));
        float width = MathF.Min(fullW, room.Width / scale), height = MathF.Min(fullH, room.Height / scale);

        float w = MathF.Round(width * scale), h = MathF.Round(height * scale);
        var bounds = new UiRect(MathF.Round(room.X + (room.Width - w) / 2), MathF.Round(room.Y + (room.Height - h) / 2), w, h);
        return new(scale, width, height, bounds, width < fullW * SmallShare || height < fullH * SmallShare);
    }

    /// <summary>
    /// The unit, in pixels, of a column of rows <paramref name="rowHeight"/> units high and <paramref name="height"/> units in all, which shows whole: a
    /// row is <paramref name="rowPoints"/> points high where the room allows it, and never smaller than on a PC (<paramref name="pcScale"/>) unless it
    /// has to.
    /// </summary>
    internal float ColumnScale(float viewportW, float viewportH, float pcScale, float rowHeight, float rowPoints, float height)
    {
        float unit = MathF.Max(Point(viewportW, viewportH) * rowPoints / rowHeight, pcScale);
        return MathF.Min(unit, Room(viewportW, viewportH).Height / height);
    }
}

/// <summary>
/// Where <see cref="PhoneScreen"/> puts a window: the pixels of one of its units, its size in units, its place in pixels, and whether it is so much
/// smaller than on a PC that it needs its <paramref name="Small"/> arrangement.
/// </summary>
internal readonly record struct PhoneWindow(float Scale, float Width, float Height, UiRect Bounds, bool Small);
