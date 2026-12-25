namespace Meitou.Ios.Files;

/// <summary>
/// What <see cref="KenshiFolder"/> found.
/// </summary>
internal enum KenshiState
{
    /// <summary>
    /// There is no Kenshi folder.
    /// </summary>
    NoFolder,

    /// <summary>
    /// Kenshi is there, but one folder too high or too deep.
    /// </summary>
    WrongPlace,

    /// <summary>
    /// The number or the size of the files is still changing.
    /// </summary>
    Copying,

    /// <summary>
    /// Files the game cannot start without are not there.
    /// </summary>
    Incomplete,

    /// <summary>
    /// A game data file cannot be read, or not to its end.
    /// </summary>
    Damaged,

    /// <summary>
    /// The game data was read.
    /// </summary>
    Ready,
}

/// <summary>
/// The files of a folder and all folders below it.
/// </summary>
internal readonly record struct FileCount(int Files, long Bytes);

/// <summary>
/// The result of one check of the player's Kenshi folder.
/// </summary>
internal sealed record KenshiReport(KenshiState State)
{
    /// <summary>
    /// The Kenshi folder; null when there is none.
    /// </summary>
    public string? Folder { get; init; }

    /// <summary>
    /// What is in the folder.
    /// </summary>
    public FileCount Count { get; init; }

    /// <summary>
    /// The names a <see cref="KenshiState.WrongPlace"/>, <see cref="KenshiState.Incomplete"/> or <see cref="KenshiState.Damaged"/> is about.
    /// </summary>
    public IReadOnlyList<string> Names { get; init; } = [];

    /// <summary>
    /// What the game asks for and goes on without: folders that Kenshi's <c>resources.cfg</c> names, and names there with other capitals only.
    /// </summary>
    public IReadOnlyList<string> Absent { get; init; } = [];

    /// <summary>
    /// The records of the base game's data files together.
    /// </summary>
    public int Records { get; init; }
}
