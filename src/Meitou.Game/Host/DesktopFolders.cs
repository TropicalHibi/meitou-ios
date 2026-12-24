namespace Meitou.Game.Host;

/// <summary>
/// The desktop's folders: logs beside the executable, pictures in the OS pictures folder.
/// </summary>
sealed class DesktopFolders : IGameFolders
{
    /// <inheritdoc/>
    public string Logs => AppContext.BaseDirectory;

    /// <inheritdoc/>
    public string? Pictures
    {
        get
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (pictures.Length == 0)
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (home.Length == 0) return null;

                pictures = Path.Combine(home, "Pictures");
            }

            return Path.Combine(pictures, "Meitou");
        }
    }
}
