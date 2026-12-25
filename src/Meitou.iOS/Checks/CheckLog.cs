using System.Globalization;

namespace Meitou.Ios.Checks;

/// <summary>
/// A log file of the app. Each line is on disk before <see cref="Write"/> returns, so the last line of a launch that iOS killed names what was running.
/// </summary>
internal sealed class CheckLog : IDisposable
{
    /// <summary>
    /// The open file.
    /// </summary>
    private readonly FileStream _file;

    /// <summary>
    /// Starts the log <paramref name="name"/> in <paramref name="folder"/>. The launch before is kept as <c>name-previous.log</c>, so that reopening the
    /// app after a crash does not lose it.
    /// </summary>
    public CheckLog(string folder, string name = "meitou-ios")
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name + ".log");
        if (File.Exists(path)) File.Move(path, Path.Combine(folder, name + "-previous.log"), overwrite: true);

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
