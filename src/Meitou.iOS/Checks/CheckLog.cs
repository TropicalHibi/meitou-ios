using System.Globalization;

namespace Meitou.Ios.Checks;

/// <summary>
/// The app's log file. Each line is on disk before <see cref="Write"/> returns, so the last line of a launch that iOS killed names what was running.
/// </summary>
internal sealed class CheckLog : IDisposable
{
    /// <summary>
    /// The log of this launch.
    /// </summary>
    private const string FileName = "meitou-ios.log";

    /// <summary>
    /// The log of the launch before, kept so that reopening the app after a crash does not lose it.
    /// </summary>
    private const string PreviousFileName = "meitou-ios-previous.log";

    /// <summary>
    /// The open file.
    /// </summary>
    private readonly FileStream _file;

    /// <summary>
    /// Starts a new log in <paramref name="folder"/>; the one already there becomes the previous launch's.
    /// </summary>
    public CheckLog(string folder)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, FileName);
        if (File.Exists(path)) File.Move(path, Path.Combine(folder, PreviousFileName), overwrite: true);

        _file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
    }

    /// <summary>
    /// Adds a line with the time (UTC) and flushes it to disk.
    /// </summary>
    public void Write(string message)
    {
        string time = DateTime.UtcNow.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        _file.Write(System.Text.Encoding.UTF8.GetBytes(time + "  " + message + "\n"));
        _file.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Closes the file.
    /// </summary>
    public void Dispose() => _file.Dispose();
}
