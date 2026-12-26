using Meitou.Data.Ui;

namespace Meitou.Game.Ui.Hud;

/// <summary>
/// Collects where the phone layout's parts are, for controls on the screen that keep clear of them (<see cref="InterfaceNeeds.Parts"/>).
/// </summary>
internal sealed class MobileParts
{
    /// <summary>
    /// The parts collected since <see cref="Begin"/>.
    /// </summary>
    readonly List<DrawnPart> _collected = [];

    /// <summary>
    /// The parts last told: the same object until one of them changes.
    /// </summary>
    IReadOnlyList<DrawnPart> _told = [];

    /// <summary>
    /// The picture's size in pixels.
    /// </summary>
    float _width, _height;

    /// <summary>
    /// Starts a new collection for a picture of <paramref name="width"/> x <paramref name="height"/> pixels.
    /// </summary>
    public void Begin(float width, float height)
    {
        (_width, _height) = (width, height);
        _collected.Clear();
    }

    /// <summary>
    /// Adds the parts at <paramref name="places"/>, in pixels; an empty one is not drawn.
    /// </summary>
    public void Add(PartKind kind, params ReadOnlySpan<UiRect> places)
    {
        if (_width <= 0f || _height <= 0f) return;

        foreach (var place in places)
        {
            if (place.Width <= 0f || place.Height <= 0f) continue;

            _collected.Add(new(new UiRect(place.X / _width, place.Y / _height, place.Width / _width, place.Height / _height), kind));
        }
    }

    /// <summary>
    /// The parts collected.
    /// </summary>
    public IReadOnlyList<DrawnPart> End()
    {
        if (!_collected.SequenceEqual(_told)) _told = [.. _collected];

        return _told;
    }
}
