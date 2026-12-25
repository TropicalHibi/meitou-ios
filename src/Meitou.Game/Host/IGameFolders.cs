namespace Meitou.Game.Host;

/// <summary>
/// The folders a system decides, apart from the data folder and the install.
/// </summary>
internal interface IGameFolders
{
    /// <summary>
    /// Where log.txt and the action and dialogue logs go.
    /// </summary>
    string Logs { get; }

    /// <summary>
    /// Where screenshots and photos go; null: there is no such folder, and the caller picks one.
    /// </summary>
    string? Pictures { get; }
}
