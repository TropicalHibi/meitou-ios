namespace Meitou.Ios.Touch;

/// <summary>
/// The screen's size and what the Dynamic Island, the round corners and the Home indicator take of it, in points.
/// </summary>
internal readonly record struct HudRoom(float Width, float Height, float Side, float Bottom);
