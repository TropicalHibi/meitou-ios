using Meitou.Game.Host;

namespace Meitou.Ios.Files;

/// <summary>
/// The app's folders. Documents is in the Files app and in the phone's backups; the game's data folder is in it without help, since .NET's
/// per-user data folder on iOS is Documents.
/// </summary>
internal sealed class PhoneFolders : IGameFolders
{
    /// <summary>
    /// The app's Documents folder.
    /// </summary>
    public static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    /// <inheritdoc/>
    public string Logs => Path.Combine(Documents, "Logs");

    /// <inheritdoc/>
    public string Pictures => Path.Combine(Documents, "Screenshots");

    /// <summary>
    /// Where a benchmark's results go.
    /// </summary>
    public static string Benchmark => Path.Combine(Documents, "Benchmark");

    /// <summary>
    /// Where what the game can make again goes (its --cache-root option): not in the backups, and iOS may empty it when the phone is full.
    /// </summary>
    public static string Caches => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.InternetCache), "Meitou");
}
