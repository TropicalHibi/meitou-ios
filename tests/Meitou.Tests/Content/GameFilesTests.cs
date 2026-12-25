using Meitou.Content;

namespace Meitou.Tests.Content;

public sealed class GameFilesTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "meitou-gamefiles-" + Guid.NewGuid().ToString("N"));

    public GameFilesTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Data", "Animal", "Meshes"));
        File.WriteAllText(Path.Combine(_root, "Data", "Animal", "Meshes", "Mammal_beak.skeleton"), "");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void A_file_or_folder_written_in_another_case_is_found()
    {
        var asked = Path.Combine(_root, "data", "animal", "meshes", "mammal_beak.skeleton");
        Assert.True(GameFiles.Exists(asked));
        Assert.Equal(
            Path.Combine(_root, "Data", "Animal", "Meshes", "Mammal_beak.skeleton"),
            GameFiles.Resolve(asked),
            ignoreCase: OperatingSystem.IsWindows());

        // A folder written in another case is found too.
        Assert.NotNull(GameFiles.ExistingDirectory(Path.Combine(_root, "data", "animal")));
    }

    [Fact]
    public void A_path_that_exists_nowhere_comes_back_unchanged()
    {
        var missing = Path.Combine(_root, "data", "animal", "nothing.skeleton");
        Assert.Equal(missing, GameFiles.Resolve(missing));
        Assert.False(GameFiles.Exists(missing));
        Assert.Null(GameFiles.ExistingDirectory(Path.Combine(_root, "data", "nowhere")));
    }

    /// <summary>
    /// A folder that may be entered but not listed does not hide the names below it: they are still found in another case.
    /// </summary>
    [Fact]
    public void Another_case_is_found_below_a_folder_that_cannot_be_listed()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows ignores case itself.");
            return;
        }

        const UnixFileMode enterOnly = UnixFileMode.UserExecute | UnixFileMode.UserWrite;
        var mode = File.GetUnixFileMode(_root);
        File.SetUnixFileMode(_root, enterOnly);

        try
        {
            Assert.SkipWhen(CanList(_root), "This user may list every folder (root).");

            Assert.Equal(
                Path.Combine(_root, "Data", "Animal", "Meshes", "Mammal_beak.skeleton"),
                GameFiles.Resolve(Path.Combine(_root, "Data", "animal", "meshes", "mammal_beak.skeleton")));
            Assert.False(GameFiles.Exists(Path.Combine(_root, "Data", "animal", "nothing.skeleton")));
            Assert.False(GameFiles.Exists(Path.Combine(_root, "nowhere", "nothing.skeleton")));
        }
        finally
        {
            File.SetUnixFileMode(_root, mode);
        }
    }

    /// <summary>
    /// Whether this process may list <paramref name="folder"/>.
    /// </summary>
    static bool CanList(string folder)
    {
        try
        {
            return Directory.GetFileSystemEntries(folder).Length >= 0;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
