using Meitou.Localisation;

namespace Meitou.Ios.Files;

/// <summary>
/// What the app tells the player about their Kenshi folder.
/// </summary>
internal static class KenshiMessage
{
    /// <summary>
    /// The most names a message lists; the log has them all.
    /// </summary>
    private const int NamesShown = 6;

    /// <summary>
    /// The first check has not ended yet.
    /// </summary>
    public static string Checking => Loc.Tr("Checking your Kenshi files...");

    /// <summary>
    /// The text for a report.
    /// </summary>
    public static string For(KenshiReport report) => report.State switch
    {
        KenshiState.NoFolder => Loc.Tr("Kenshi's files are not here yet. In the Files app, copy your Kenshi folder into On My iPhone > Meitou."),
        KenshiState.WrongPlace => Loc.Tr("Kenshi is in the wrong place: {1}. Its data folder has to be Meitou > Kenshi > data.", Names(report)),
        KenshiState.Copying => Loc.Tr("Kenshi's files are still being copied: {1}.", Amount(report)),
        KenshiState.Incomplete => Loc.Tr("Your Kenshi folder is not complete ({1}). Missing: {2}", Amount(report), Names(report)),
        KenshiState.Damaged => Loc.Tr("These Kenshi files are damaged or cut off. Copy them again: {1}", Names(report)),
        _ => Ready(report),
    };

    /// <summary>
    /// The check itself failed.
    /// </summary>
    public static string Failed(Exception error) => Loc.Tr("Kenshi's files could not be checked: {1}", error.Message);

    /// <summary>
    /// All was read, with a note about folders that are not there.
    /// </summary>
    private static string Ready(KenshiReport report)
    {
        string text = Loc.Tr("Kenshi's files are ready: {1}, {2} game records.", Amount(report), report.Records);
        if (report.AbsentFolders.Count == 0) return text;

        return text + "\n" + Loc.Tr("Folders that Kenshi's resources.cfg names and that are not there: {1}", Shown(report.AbsentFolders));
    }

    /// <summary>
    /// The number of files and their size, in the gigabytes and the bytes that Windows shows.
    /// </summary>
    private static string Amount(KenshiReport report) =>
        Loc.Tr("{1} files, {2} GB ({3} bytes)", report.Count.Files, Math.Round(report.Count.Bytes / (double)(1 << 30), 2), report.Count.Bytes);

    /// <summary>
    /// The names the report is about.
    /// </summary>
    private static string Names(KenshiReport report) => Shown(report.Names);

    /// <summary>
    /// The first names, and how many more there are.
    /// </summary>
    private static string Shown(IReadOnlyList<string> names)
    {
        string list = string.Join(", ", names.Take(NamesShown));
        return names.Count <= NamesShown ? list : Loc.Tr("{1} and {2} more", list, names.Count - NamesShown);
    }
}
