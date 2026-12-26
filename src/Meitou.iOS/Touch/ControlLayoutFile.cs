using System.Text.Json;
using System.Text.Json.Serialization;

namespace Meitou.Ios.Touch;

/// <summary>
/// The file with the player's layout, beside the game's settings. There is none until the player changes the layout.
/// </summary>
internal static class ControlLayoutFile
{
    /// <summary>
    /// The file's name.
    /// </summary>
    public const string Name = "touch-layout.json";

    /// <summary>
    /// Reads the layout in <paramref name="file"/>; null without one, or with one that cannot be used, which the log says.
    /// </summary>
    public static ControlLayout? Read(string file)
    {
        if (!File.Exists(file)) return null;

        try
        {
            ControlLayout? layout = JsonSerializer.Deserialize(File.ReadAllText(file), ControlLayoutJson.Default.ControlLayout);
            return Checked(layout);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.WriteLine($"touch     {file} cannot be used, so the controls stand where they usually do: {error.Message}");
            return null;
        }
    }

    /// <summary>
    /// Writes <paramref name="layout"/> to <paramref name="file"/>, or deletes that for the usual layout (null). False when it did not work, which the log
    /// says; an older file is then still whole.
    /// </summary>
    public static bool Write(string file, ControlLayout? layout)
    {
        string fresh = file + ".new";
        try
        {
            if (layout is null)
            {
                File.Delete(file);
                return true;
            }

            File.WriteAllText(fresh, JsonSerializer.Serialize(layout, ControlLayoutJson.Default.ControlLayout));
            File.Move(fresh, file, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"touch     the layout of the controls could not be saved to {file}: {error.Message}");
            return false;
        }
    }

    /// <summary>
    /// The layout, with sizes and opacity inside their limits; <see cref="JsonException"/> for one that makes no sense.
    /// </summary>
    private static ControlLayout Checked(ControlLayout? layout)
    {
        if (layout?.Controls is not { } controls || controls.Any(control => control is null || !Enum.IsDefined(control.Kind)))
            throw new JsonException("It has no list of known controls.");

        if (controls.DistinctBy(control => control.Kind).Count() != controls.Count) throw new JsonException("A control is in it twice.");
        if (controls.All(control => control.Kind != ControlKind.Hide)) throw new JsonException("The Hide button is missing, which opens the editor.");

        return new(Math.Clamp(layout.Opacity, ControlLayout.LeastOpacity, 1), [.. controls.Select(Limited)]);
    }

    /// <summary>
    /// A control with its size inside the limits.
    /// </summary>
    private static PlacedControl Limited(PlacedControl control)
    {
        (float least, float most) = ControlSizes.Limits(control.Kind);
        return control with { Side = Math.Clamp(control.Side, least, most) };
    }
}

/// <summary>
/// How the layout is written: by name, so that it can be read and changed by hand.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ControlLayout))]
internal sealed partial class ControlLayoutJson : JsonSerializerContext;
