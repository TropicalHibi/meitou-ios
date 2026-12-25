using System.Numerics;
using Meitou.Game.Host.Input;

namespace Meitou.Ios.Touch;

/// <summary>
/// Turns the camera stick's position into the keys that move the camera, in eight directions.
/// </summary>
internal sealed class StickKeys(PlayerKeys keys)
{
    /// <summary>
    /// How far the stick has to be pushed, as a part of its way.
    /// </summary>
    private const float DeadZone = 0.3f;

    /// <summary>
    /// The least part of the push that goes a way for its key to be held: sin 22.5°, which makes all eight directions equally wide.
    /// </summary>
    private const float LeastShare = 0.3827f;

    /// <summary>
    /// The stick is pushed: right and down are positive, 1 is its whole way.
    /// </summary>
    public void Push(Vector2 push)
    {
        float length = push.Length();
        Vector2 way = length < DeadZone ? Vector2.Zero : push / length;

        Hold(InputAction.MoveLeft, way.X < -LeastShare);
        Hold(InputAction.MoveRight, way.X > LeastShare);
        Hold(InputAction.MoveForward, way.Y < -LeastShare);
        Hold(InputAction.MoveBack, way.Y > LeastShare);
    }

    /// <summary>
    /// Holds or lets go of an action's key.
    /// </summary>
    private void Hold(InputAction action, bool held)
    {
        if (held) keys.Press(action);
        else keys.Release(action);
    }
}
