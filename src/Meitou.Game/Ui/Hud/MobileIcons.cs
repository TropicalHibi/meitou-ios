using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Kit;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// The pictures on the phone layout's rail buttons (<see cref="MobileHud"/>, <see cref="MobileInspector"/>), drawn as lines and shapes in the button's ink.
/// Each is drawn in a square of 24 x 24 units with its origin in the middle.
/// </summary>
internal static class MobileIcons
{
    /// <summary>
    /// A picture's name.
    /// </summary>
    internal enum Icon
    {
        /// <summary>
        /// The windows' menu: three bars.
        /// </summary>
        Menus,

        /// <summary>
        /// The squad's orders: a flag.
        /// </summary>
        Orders,

        /// <summary>
        /// The outpost: a house.
        /// </summary>
        House,

        /// <summary>
        /// Build mode: a hammer.
        /// </summary>
        Hammer,

        /// <summary>
        /// Zoom in: a magnifier with a plus.
        /// </summary>
        ZoomIn,

        /// <summary>
        /// Zoom out: a magnifier with a minus.
        /// </summary>
        ZoomOut,

        /// <summary>
        /// The Body panel: a standing figure.
        /// </summary>
        Body,

        /// <summary>
        /// The Stats panel: three columns.
        /// </summary>
        Stats,

        /// <summary>
        /// Turn the building left: an arrow round to the left.
        /// </summary>
        TurnLeft,

        /// <summary>
        /// Turn the building right: an arrow round to the right.
        /// </summary>
        TurnRight,

        /// <summary>
        /// Fold or open a rail to the left: an arrow head to the left.
        /// </summary>
        ArrowLeft,

        /// <summary>
        /// Fold or open a rail to the right: an arrow head to the right.
        /// </summary>
        ArrowRight,
    }

    /// <summary>
    /// The side of the square a picture is drawn in, in its own units.
    /// </summary>
    const float Side = 24f;

    /// <summary>
    /// The width of a picture's lines, in its own units.
    /// </summary>
    const float Stroke = 2.4f;

    /// <summary>
    /// Draws <paramref name="icon"/> in the middle of <paramref name="r"/> in the colour <paramref name="ink"/>, one of its units <paramref name="s"/>
    /// pixels, or less where the button is lower.
    /// </summary>
    public static void Draw(KitCanvas canvas, UiRect r, Icon icon, Vector4 ink, float s)
    {
        var pen = new Pen(canvas, new Vector2(r.X + r.Width * 0.5f, r.Y + r.Height * 0.5f), MathF.Min(s, r.Height / Side), ink);
        switch (icon)
        {
            case Icon.Menus: Menus(pen); break;
            case Icon.Orders: Orders(pen); break;
            case Icon.House: House(pen); break;
            case Icon.Hammer: Hammer(pen); break;
            case Icon.ZoomIn: Zoom(pen, plus: true); break;
            case Icon.ZoomOut: Zoom(pen, plus: false); break;
            case Icon.Body: Body(pen); break;
            case Icon.Stats: Stats(pen); break;
            case Icon.TurnLeft: Turn(pen, -1f); break;
            case Icon.TurnRight: Turn(pen, 1f); break;
            case Icon.ArrowLeft: Arrow(pen, -1f); break;
            case Icon.ArrowRight: Arrow(pen, 1f); break;
        }
    }

    /// <summary>
    /// Three bars.
    /// </summary>
    static void Menus(Pen pen)
    {
        for (int i = -1; i <= 1; i++) pen.Box(-9f, i * 6.5f - 1.4f, 18f, 2.8f);
    }

    /// <summary>
    /// A flag on its pole.
    /// </summary>
    static void Orders(Pen pen)
    {
        pen.Line(-6f, -10f, -6f, 10f);
        pen.Triangle(new(-5f, -9.5f), new(9f, -4f), new(-5f, 1.5f));
    }

    /// <summary>
    /// A house with its door left open.
    /// </summary>
    static void House(Pen pen)
    {
        pen.Triangle(new(-11f, 0f), new(0f, -10f), new(11f, 0f));
        pen.Box(-7.5f, 0f, 5f, 9f);
        pen.Box(2.5f, 0f, 5f, 9f);
        pen.Box(-2.6f, 0f, 5.2f, 2.5f);
    }

    /// <summary>
    /// A hammer, its head at the top left.
    /// </summary>
    static void Hammer(Pen pen)
    {
        pen.Line(-3f, -3f, 9f, 9f, 3.2f);
        pen.Line(-9.5f, -1.5f, -0.5f, -10.5f, 6f);
    }

    /// <summary>
    /// A magnifier with a plus or a minus.
    /// </summary>
    static void Zoom(Pen pen, bool plus)
    {
        pen.Arc(new(-2f, -2f), 7.5f, 0f, MathF.Tau);
        pen.Line(3.8f, 3.8f, 10f, 10f, 3.4f);
        pen.Line(-5.5f, -2f, 1.5f, -2f, 2f);
        if (plus) pen.Line(-2f, -5.5f, -2f, 1.5f, 2f);
    }

    /// <summary>
    /// A standing figure.
    /// </summary>
    static void Body(Pen pen)
    {
        pen.Disc(new(0f, -7.6f), 3f);
        pen.Box(-3f, -3.6f, 6f, 7.6f);
        pen.Line(-3f, -2.4f, -6.5f, 3.4f);
        pen.Line(3f, -2.4f, 6.5f, 3.4f);
        pen.Line(-1.7f, 4f, -2.7f, 11f);
        pen.Line(1.7f, 4f, 2.7f, 11f);
    }

    /// <summary>
    /// Three columns, each higher than the one before.
    /// </summary>
    static void Stats(Pen pen)
    {
        pen.Box(-9f, 1f, 4.6f, 8f);
        pen.Box(-2.3f, -4f, 4.6f, 13f);
        pen.Box(4.4f, -9f, 4.6f, 18f);
    }

    /// <summary>
    /// Part of a ring with an arrow head at its end, clockwise for a <paramref name="direction"/> of 1, mirrored for -1.
    /// </summary>
    static void Turn(Pen pen, float direction)
    {
        const float radius = 8f, start = MathF.PI * 0.75f, sweep = MathF.PI * 1.25f;
        pen.Arc(Vector2.Zero, radius, start, sweep, direction);
        pen.Triangle(new((radius - 5f) * direction, 0f), new((radius + 5f) * direction, 0f), new(radius * direction, 7f));
    }

    /// <summary>
    /// An arrow head to the right for a <paramref name="direction"/> of 1, to the left for -1.
    /// </summary>
    static void Arrow(Pen pen, float direction)
    {
        pen.Line(-3.5f * direction, -7f, 3.5f * direction, 0f, 3f);
        pen.Line(3.5f * direction, 0f, -3.5f * direction, 7f, 3f);
    }

    /// <summary>
    /// Draws in a picture's own units around <paramref name="Centre"/>.
    /// </summary>
    readonly record struct Pen(KitCanvas Canvas, Vector2 Centre, float Scale, Vector4 Ink)
    {
        /// <summary>
        /// How many straight pieces make a whole ring.
        /// </summary>
        const int RingPieces = 24;

        /// <summary>
        /// The pixel of a point.
        /// </summary>
        Vector2 At(Vector2 p) => Centre + p * Scale;

        /// <summary>
        /// A line.
        /// </summary>
        public void Line(float x0, float y0, float x1, float y1, float width = Stroke) =>
            Canvas.Renderer.Line(At(new(x0, y0)), At(new(x1, y1)), width * Scale, Ink);

        /// <summary>
        /// A filled box.
        /// </summary>
        public void Box(float x, float y, float width, float height)
        {
            var at = At(new(x, y));
            Canvas.Renderer.Rect(new UiRect(at.X, at.Y, width * Scale, height * Scale), Ink, 0.8f * Scale);
        }

        /// <summary>
        /// A filled circle.
        /// </summary>
        public void Disc(Vector2 centre, float radius)
        {
            var at = At(centre - new Vector2(radius));
            Canvas.Renderer.Rect(new UiRect(at.X, at.Y, radius * 2f * Scale, radius * 2f * Scale), Ink, radius * Scale);
        }

        /// <summary>
        /// A filled triangle.
        /// </summary>
        public void Triangle(Vector2 a, Vector2 b, Vector2 c) => Canvas.Renderer.Triangle(At(a), At(b), At(c), Ink);

        /// <summary>
        /// A part of a ring from the angle <paramref name="start"/> on, mirrored left and right for a <paramref name="direction"/> of -1.
        /// </summary>
        public void Arc(Vector2 centre, float radius, float start, float sweep, float direction = 1f)
        {
            int pieces = (int)MathF.Ceiling(RingPieces * sweep / MathF.Tau);
            for (int i = 0; i < pieces; i++)
            {
                var (from, to) = (Point(i), Point(i + 1));
                Line(from.X, from.Y, to.X, to.Y);
            }

            Vector2 Point(int i)
            {
                float angle = start + sweep * i / pieces;
                return centre + new Vector2(MathF.Cos(angle) * direction, MathF.Sin(angle)) * radius;
            }
        }
    }
}
