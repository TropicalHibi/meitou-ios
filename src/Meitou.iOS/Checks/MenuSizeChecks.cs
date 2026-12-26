using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Settings;
using Meitou.Game.Title;
using Meitou.Game.Ui;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the menus fit, and are large enough to read and touch, on every size of phone and tablet.
/// </summary>
internal static class MenuSizeChecks
{
    /// <summary>
    /// Screens from the smallest iPhone to an iPad, on their side, with the pixels of one point.
    /// </summary>
    private static readonly (string Name, PhoneScreen Screen, int Pixels)[] Devices =
    [
        ("iPhone mini", new(812, 375, 50, 21), 3), ("iPhone 18 Pro", new(874, 402, 62, 21), 3), ("iPhone Pro Max", new(956, 440, 62, 21), 3),
        ("iPad", new(1194, 834, 0, 20), 2),
    ];

    /// <summary>
    /// The windows and their full and least sizes, in their own units.
    /// </summary>
    private static readonly (string Name, float Width, float Height, float LeastWidth, float LeastHeight)[] Windows =
    [
        ("New Game", MeitouNewGameDialog.LogicalWidth, MeitouNewGameDialog.LogicalHeight, MeitouDialogWidgets.LeastWidth, MeitouDialogWidgets.LeastHeight),
        ("Load", MeitouLoadDialog.LogicalWidth, MeitouLoadDialog.LogicalHeight, MeitouDialogWidgets.LeastWidth, MeitouDialogWidgets.LeastHeight),
        ("Import", MeitouImportModal.LogicalWidth, MeitouImportModal.LogicalHeight, MeitouDialogWidgets.LeastWidth, MeitouDialogWidgets.LeastHeight),
        ("Settings", SettingsMenu.FullWidth, SettingsMenu.FullHeight, SettingsMenu.LeastWidth, SettingsMenu.LeastHeight),
    ];

    /// <summary>
    /// Runs the checks.
    /// </summary>
    public static void Run(CheckLog log)
    {
        foreach ((string name, PhoneScreen screen, int pixels) in Devices)
        {
            WindowsFit(name, screen, pixels);
            float row = MainMenuFits(name, screen, pixels);
            log.Write("  " + name + ": main menu rows " + row.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " points");
        }

        LargeScreensKeepThePcSize();
        WrongSizesAreRefused();
    }

    /// <summary>
    /// Every window is inside the part of the screen that nothing covers, with a unit of a point, or at most 6 % less on the smallest phone.
    /// </summary>
    private static void WindowsFit(string device, PhoneScreen screen, int pixels)
    {
        float width = screen.Width * pixels, height = screen.Height * pixels;
        UiRect room = screen.Room(width, height);
        foreach (var window in Windows)
        {
            float pc = MeitouDialogWidgets.ComputeScale(width, height, window.Width, window.Height);
            PhoneWindow at = screen.Window(width, height, pc, window.Width, window.Height, window.LeastWidth, window.LeastHeight);
            string what = window.Name + " on the " + device;
            EngineChecks.Require(Inside(at.Bounds, room), what + " is at " + at.Bounds + ", outside " + room + ".");
            EngineChecks.Require(at.Scale >= pixels * 0.94f, what + " has a unit of " + at.Scale / pixels + " points.");
            EngineChecks.Require(at.Width >= window.LeastWidth - 0.1f && at.Height >= window.LeastHeight - 0.1f, what + " is smaller than its least size.");
            EngineChecks.Require(at.Width <= window.Width && at.Height <= window.Height, what + " is larger than on a PC.");
        }
    }

    /// <summary>
    /// The whole main menu fits, and its rows are large enough for a finger. Returns a row's height in points.
    /// </summary>
    private static float MainMenuFits(string device, PhoneScreen screen, int pixels)
    {
        float width = screen.Width * pixels, height = screen.Height * pixels;
        float scale = screen.ColumnScale(width, height, height / 900, TitleMenu.MenuButton, TitleMenu.PhoneButton, TitleMenu.PhoneHeight);
        EngineChecks.Require(scale * TitleMenu.PhoneHeight <= screen.Room(width, height).Height + 0.1f, "The main menu does not fit the " + device + ".");

        float row = scale * TitleMenu.MenuButton / pixels;
        EngineChecks.Require(row >= 26, "The main menu's rows are " + row + " points high on the " + device + ".");

        return row;
    }

    /// <summary>
    /// Where the PC's scale is the larger one, a window is as large as on a PC, and in its full arrangement.
    /// </summary>
    private static void LargeScreensKeepThePcSize()
    {
        PhoneScreen screen = new(3840, 2160);
        PhoneWindow at = screen.Window(3840, 2160, 2.2f, 1440, 810, 730, 340);
        EngineChecks.Require(at is { Scale: 2.2f, Width: 1440, Height: 810, Small: false }, "A window on a large screen is " + at + ".");
    }

    /// <summary>
    /// A size the game cannot read ends its start with a message, and one without side and bottom is taken.
    /// </summary>
    private static void WrongSizesAreRefused()
    {
        EngineChecks.Require(PhoneScreen.Parse("812x375") == new PhoneScreen(812, 375), "A size without a side was not taken.");
        foreach (string wrong in (string[])["", "874", "874x402,62", "874xhigh", "-874x402", "150x402,62,21", "874x402,62,21,1"])
        {
            try
            {
                PhoneScreen.Parse(wrong);
            }
            catch (ArgumentException)
            {
                continue;
            }

            EngineChecks.Require(false, "The screen size '" + wrong + "' was taken.");
        }
    }

    /// <summary>
    /// Whether a rectangle is inside another, but for rounding to whole pixels.
    /// </summary>
    private static bool Inside(UiRect inner, UiRect outer) =>
        inner.X >= outer.X - 1 && inner.Y >= outer.Y - 1 && inner.X + inner.Width <= outer.X + outer.Width + 1
        && inner.Y + inner.Height <= outer.Y + outer.Height + 1;
}
