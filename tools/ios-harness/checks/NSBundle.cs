namespace Foundation;

/// <summary>
/// Stands in for iOS's NSBundle, of which NativeLibraries only needs the frameworks folder.
/// </summary>
internal sealed class NSBundle
{
    /// <summary>
    /// The app's bundle.
    /// </summary>
    public static NSBundle MainBundle { get; } = new();

    /// <summary>
    /// The folder holding the frameworks.
    /// </summary>
    public string? PrivateFrameworksPath { get; set; }
}
