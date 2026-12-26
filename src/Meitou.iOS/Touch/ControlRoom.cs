using Meitou.Data.Ui;

namespace Meitou.Ios.Touch;

/// <summary>
/// The part of the screen for the controls, in points: <paramref name="Safe"/> is what the Dynamic Island, the round corners and the Home indicator leave,
/// and <paramref name="Taken"/> what the game draws there.
/// </summary>
internal sealed record ControlRoom(UiRect Safe, IReadOnlyList<UiRect> Taken)
{
    /// <summary>
    /// How finely a free place is looked for.
    /// </summary>
    private const float Step = 4;

    /// <summary>
    /// The least space between two controls.
    /// </summary>
    private const float Space = 4;

    /// <summary>
    /// Whether a control can be at <paramref name="place"/>, with <paramref name="others"/> there already.
    /// </summary>
    public bool IsFree(UiRect place, IEnumerable<UiRect> others) =>
        Clamp(place) == place && !Taken.Any(taken => Overlap(place, taken)) && !others.Any(other => Overlap(Grown(place), other));

    /// <summary>
    /// <paramref name="place"/> moved into the safe part of the screen.
    /// </summary>
    public UiRect Clamp(UiRect place) => place with
    {
        X = Math.Max(Math.Min(place.X, Safe.X + Safe.Width - place.Width), Safe.X),
        Y = Math.Max(Math.Min(place.Y, Safe.Y + Safe.Height - place.Height), Safe.Y),
    };

    /// <summary>
    /// The free place nearest to <paramref name="place"/>, which is that itself where it is free; null when the screen is full.
    /// </summary>
    public UiRect? Nearest(UiRect place, IReadOnlyCollection<UiRect> others)
    {
        UiRect wanted = Clamp(place);
        if (IsFree(wanted, others)) return wanted;

        UiRect? best = null;
        float least = float.MaxValue;
        for (float y = Safe.Y; y <= Safe.Y + Safe.Height - place.Height; y += Step)
        {
            for (float x = Safe.X; x <= Safe.X + Safe.Width - place.Width; x += Step)
            {
                float distance = (x - wanted.X) * (x - wanted.X) + (y - wanted.Y) * (y - wanted.Y);
                UiRect at = wanted with { X = x, Y = y };
                if (distance < least && IsFree(at, others)) (best, least) = (at, distance);
            }
        }

        return best;
    }

    /// <summary>
    /// <paramref name="place"/> with the space around it that belongs to no other control.
    /// </summary>
    private static UiRect Grown(UiRect place) => new(place.X - Space, place.Y - Space, place.Width + 2 * Space, place.Height + 2 * Space);

    /// <summary>
    /// Whether two rectangles share more than an edge.
    /// </summary>
    private static bool Overlap(UiRect one, UiRect other) => one.Intersect(other) is { Width: > 0.01f, Height: > 0.01f };
}
