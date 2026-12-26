using Meitou.Game.Host.Input;
using Meitou.Localisation;

namespace Meitou.Ios.Touch;

/// <summary>
/// What each control is called, shows and holds.
/// </summary>
internal static class ControlLook
{
    /// <summary>
    /// The control's name, for the editor and for VoiceOver.
    /// </summary>
    public static string Name(ControlKind kind) => kind switch
    {
        ControlKind.Hide => Loc.Tr("Hide controls"),
        ControlKind.Stick => Loc.Tr("Camera stick"),
        ControlKind.Keyboard => Loc.Tr("Keyboard"),
        ControlKind.Magnify => Loc.Tr("Magnify"),
        ControlKind.Stop => Loc.Tr("Stop"),
        ControlKind.Cursor => Loc.Tr("Cursor"),
        ControlKind.RightClick => Loc.Tr("Right click"),
        ControlKind.Pause => Loc.Tr("Pause"),
        ControlKind.Speed1 => Loc.Tr("Speed 1"),
        ControlKind.Speed2 => Loc.Tr("Speed 2"),
        ControlKind.Speed3 => Loc.Tr("Speed 3"),
        ControlKind.Inventory => Loc.Tr("Inventory"),
        ControlKind.Map => Loc.Tr("Map"),
        ControlKind.Save => Loc.Tr("Save"),
        ControlKind.AttackMove => Loc.Tr("Attack move"),
        ControlKind.TurnLeft => Loc.Tr("Turn the camera left"),
        ControlKind.TurnRight => Loc.Tr("Turn the camera right"),
        _ => KeyName(kind)!,
    };

    /// <summary>
    /// What is printed on a control that is a key of the keyboard, as on the game's own; null for one with a picture.
    /// </summary>
    public static string? KeyName(ControlKind kind) => kind switch
    {
        ControlKind.Shift => "Shift",
        ControlKind.Ctrl => "Ctrl",
        ControlKind.Alt => "Alt",
        ControlKind.AttackMove => "X",
        _ => null,
    };

    /// <summary>
    /// iOS's own picture (SF Symbols) for a button that is no key.
    /// </summary>
    public static string Symbol(ControlKind kind) => kind switch
    {
        ControlKind.Hide => "eye.slash",
        ControlKind.Stick => "dpad",
        ControlKind.Keyboard => "keyboard",
        ControlKind.Magnify => "plus.magnifyingglass",
        ControlKind.Stop => "hand.raised",
        ControlKind.Cursor => "cursorarrow.motionlines",
        ControlKind.RightClick => "cursorarrow.click.2",
        ControlKind.Pause => "pause.fill",
        ControlKind.Speed1 => "1.circle",
        ControlKind.Speed2 => "2.circle",
        ControlKind.Speed3 => "3.circle",
        ControlKind.Inventory => "bag",
        ControlKind.Map => "map",
        ControlKind.Save => "square.and.arrow.down",
        ControlKind.TurnLeft => "arrow.counterclockwise",
        ControlKind.TurnRight => "arrow.clockwise",
        _ => "keyboard",
    };

    /// <summary>
    /// The game's action, or the modifier, that a control holds while a finger is on it; null for one that does something of the app's.
    /// </summary>
    public static (InputAction? Action, KeyModifiers Modifier)? Key(ControlKind kind) => kind switch
    {
        ControlKind.Stop => (InputAction.StopMovement, KeyModifiers.None),
        ControlKind.Pause => (InputAction.Pause, KeyModifiers.None),
        ControlKind.Speed1 => (InputAction.Speed1, KeyModifiers.None),
        ControlKind.Speed2 => (InputAction.Speed2, KeyModifiers.None),
        ControlKind.Speed3 => (InputAction.Speed3, KeyModifiers.None),
        ControlKind.Inventory => (InputAction.ToggleInventory, KeyModifiers.None),
        ControlKind.Map => (InputAction.ToggleMap, KeyModifiers.None),
        ControlKind.Save => (InputAction.QuickSave, KeyModifiers.None),
        ControlKind.AttackMove => (InputAction.AttackMove, KeyModifiers.None),
        ControlKind.TurnLeft => (InputAction.RotateLeft, KeyModifiers.None),
        ControlKind.TurnRight => (InputAction.RotateRight, KeyModifiers.None),
        ControlKind.Shift => (null, KeyModifiers.Shift),
        ControlKind.Ctrl => (null, KeyModifiers.Ctrl),
        ControlKind.Alt => (null, KeyModifiers.Alt),
        _ => null,
    };
}
