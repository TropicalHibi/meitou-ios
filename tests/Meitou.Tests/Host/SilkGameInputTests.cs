using System.Numerics;
using System.Reflection;
using Meitou.Game.Host.Input;
using Silk.NET.Input;
using Silk.NET.Windowing;
using Key = Silk.NET.Input.Key;
using MouseButton = Silk.NET.Input.MouseButton;

namespace Meitou.Tests.Host;

/// <summary>
/// The desktop window's input over devices without a window: every event passed on once and in order, and the state read live.
/// </summary>
public sealed class SilkGameInputTests : IDisposable
{
    /// <summary>
    /// The devices behind the input, whose events the tests raise.
    /// </summary>
    readonly Device _window, _keyboard, _mouse, _cursor, _context;

    /// <summary>
    /// The input under test.
    /// </summary>
    readonly SilkGameInput _input;

    /// <summary>
    /// The events the input raised, in order.
    /// </summary>
    readonly List<string> _events = [];

    public SilkGameInputTests()
    {
        var window = Device.Make<IWindow>(out _window);
        var keyboard = Device.Make<IKeyboard>(out _keyboard);
        var mouse = Device.Make<IMouse>(out _mouse);
        _mouse.Values["Cursor"] = Device.Make<ICursor>(out _cursor);
        var context = Device.Make<IInputContext>(out _context);
        _context.Values["Keyboards"] = new[] { keyboard };
        _context.Values["Mice"] = new[] { mouse };

        _input = new SilkGameInput(window, context);
        _input.KeyDown += key => _events.Add($"down {key}");
        _input.KeyUp += key => _events.Add($"up {key}");
        _input.Typed += value => _events.Add($"typed {value}");
        _input.PointerMoved += at => _events.Add($"moved {at.X} {at.Y}");
        _input.PointerPlaced += _ => _events.Add("placed");
        _input.ButtonDown += button => _events.Add($"pressed {button}");
        _input.ButtonUp += button => _events.Add($"released {button}");
        _input.Scrolled += notches => _events.Add($"scrolled {notches}");
        _input.FocusChanged += focused => _events.Add($"focus {focused}");
    }

    public void Dispose() => _input.Dispose();

    [Fact]
    public void Every_event_is_passed_on_once_and_in_order()
    {
        _keyboard.Raise("KeyDown", Key.SuperLeft, 0);
        _keyboard.Raise("KeyDown", Key.A, 0);
        _keyboard.Raise("KeyChar", 'a');
        _mouse.Raise("MouseMove", new Vector2(7, 8));
        _mouse.Raise("MouseDown", MouseButton.Middle);
        _mouse.Raise("Scroll", new ScrollWheel(5, -2));
        _mouse.Raise("MouseUp", MouseButton.Middle);
        _keyboard.Raise("KeyUp", Key.A, 0);
        _window.RaisePlain("FocusChanged", false);
        _window.RaisePlain("FocusChanged", true);

        string[] expected =
        [
            "down SuperLeft", "down A", "typed a", "moved 7 8", "pressed Middle", "scrolled -2", "released Middle", "up A",
            "focus False", "focus True",
        ];
        Assert.Equal(expected, _events);
    }

    [Fact]
    public void The_pointer_is_where_the_mouse_is_now()
    {
        _mouse.Values["Position"] = new Vector2(3, 4);
        Assert.Equal(new Vector2(3, 4), _input.Pointer);

        // Moved without an event, as while the window handles none.
        _mouse.Values["Position"] = new Vector2(30, 40);
        Assert.Equal(new Vector2(30, 40), _input.Pointer);

        _input.Pointer = new Vector2(9, 10);
        Assert.Equal(new Vector2(9, 10), _mouse.Values["Position"]);
        Assert.Equal(PointerKind.System, _input.PointerKind);
    }

    [Fact]
    public void A_key_is_down_only_while_it_is_held()
    {
        _keyboard.Held.Add(Key.ShiftLeft);
        Assert.True(_input.IsDown(Key.ShiftLeft));
        Assert.False(_input.IsDown(Key.ShiftRight));

        _keyboard.Held.Clear();
        Assert.False(_input.IsDown(Key.ShiftLeft));
    }

    [Fact]
    public void The_clipboard_is_the_keyboards()
    {
        _keyboard.Values["ClipboardText"] = "copied";
        Assert.Equal("copied", _input.Clipboard);

        _input.Clipboard = "written";
        _input.Clipboard = null;
        Assert.Equal("written", _keyboard.Values["ClipboardText"]);
    }

    [Fact]
    public void The_cursor_mode_is_set_only_when_it_changes()
    {
        _input.SetCursor(true, StandardCursor.Default);
        Assert.Equal(0, _cursor.TimesSet("CursorMode"));

        _input.SetCursor(false, StandardCursor.Default);
        _input.SetCursor(false, StandardCursor.Default);
        Assert.Equal(1, _cursor.TimesSet("CursorMode"));
        Assert.Equal(CursorMode.Hidden, _cursor.Values["CursorMode"]);
    }

    [Fact]
    public void Without_a_mouse_there_is_no_pointer()
    {
        var context = Device.Make<IInputContext>(out var devices);
        devices.Values["Keyboards"] = Array.Empty<IKeyboard>();
        devices.Values["Mice"] = Array.Empty<IMouse>();
        using var input = new SilkGameInput(Device.Make<IWindow>(out _), context);

        input.Pointer = Vector2.One;
        input.Clipboard = "lost";
        input.SetCursor(false, StandardCursor.Default);

        Assert.Null(input.Pointer);
        Assert.Null(input.Clipboard);
        Assert.Equal(PointerKind.None, input.PointerKind);
    }

    /// <summary>
    /// Any Silk.NET device or window: keeps what is set, answers what a test put in, and raises the events it is told to.
    /// </summary>
    class Device : DispatchProxy
    {
        /// <summary>
        /// The properties' values by name; a property not in it reads as its type's default.
        /// </summary>
        public Dictionary<string, object?> Values { get; } = [];

        /// <summary>
        /// The keys held down.
        /// </summary>
        public HashSet<Key> Held { get; } = [];

        /// <summary>
        /// The listeners by the event's name.
        /// </summary>
        readonly Dictionary<string, Delegate?> _listeners = [];

        /// <summary>
        /// The names of the properties set, in order.
        /// </summary>
        readonly List<string> _sets = [];

        /// <summary>
        /// The device as Silk.NET's interface.
        /// </summary>
        object _self = null!;

        /// <summary>
        /// A device of interface <typeparamref name="T"/>, and the hand that works it.
        /// </summary>
        public static T Make<T>(out Device device) where T : class
        {
            var made = Create<T, Device>();
            device = (Device)(object)made;
            device._self = made;
            return made;
        }

        /// <summary>
        /// Raises a device's event, whose first argument is the device.
        /// </summary>
        public void Raise(string name, params object[] arguments) => RaisePlain(name, [_self, .. arguments]);

        /// <summary>
        /// Raises an event with exactly these arguments.
        /// </summary>
        public void RaisePlain(string name, params object[] arguments) => _listeners[name]!.DynamicInvoke(arguments);

        /// <summary>
        /// How often a property was set.
        /// </summary>
        public int TimesSet(string name) => _sets.Count(set => set == name);

        /// <inheritdoc/>
        protected override object? Invoke(MethodInfo? method, object?[]? arguments)
        {
            string name = method!.Name;
            if (name == "IsKeyPressed") return Held.Contains((Key)arguments![0]!);
            if (name.StartsWith("get_", StringComparison.Ordinal) && Values.TryGetValue(name[4..], out object? value)) return value;

            if (name.StartsWith("add_", StringComparison.Ordinal))
                _listeners[name[4..]] = Delegate.Combine(_listeners.GetValueOrDefault(name[4..]), (Delegate)arguments![0]!);
            if (name.StartsWith("set_", StringComparison.Ordinal))
            {
                Values[name[4..]] = arguments![0];
                _sets.Add(name[4..]);
            }

            var result = method.ReturnType;
            return result.IsValueType && result != typeof(void) ? Activator.CreateInstance(result) : null;
        }
    }
}
