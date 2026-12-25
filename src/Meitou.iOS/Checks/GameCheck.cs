using System.Reflection;
using System.Reflection.Metadata;
using Meitou.Ios.Start;
using Meitou.Settings;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the game's own assembly loads and runs code, by its mode that describes the settings to the launcher: it needs no window, GPU or
/// game files.
/// </summary>
internal static class GameCheck
{
    /// <summary>
    /// Runs the check, with the memory use before and after it, also when it fails.
    /// </summary>
    public static void SettingsSchemaMode(CheckLog log)
    {
        log.Write("  memory before " + MemoryUse.Describe());

        try
        {
            Assembly game = Load(log);
            LogUnloadableTypes(game, log);
            RunEntryPoint(game, log);
        }
        finally
        {
            log.Write("  memory after " + MemoryUse.Describe());
        }
    }

    /// <summary>
    /// Loads the game's assembly and logs its version and release tag.
    /// </summary>
    private static Assembly Load(CheckLog log)
    {
        Assembly game = null!;
        log.Write("  load " + Timing.Once(() => game = Assembly.Load(GameEntry.AssemblyName)));

        string? tag = game.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "GitTag")?.Value;
        log.Write("  " + GameEntry.AssemblyName + " " + game.GetName().Version + ", tag " + tag);

        return game;
    }

    /// <summary>
    /// Logs each of the game's types that does not load, and why. Information only: it never fails the check.
    /// </summary>
    private static void LogUnloadableTypes(Assembly game, CheckLog log)
    {
        if (GameMetadata.Read(game) is not { } metadata)
        {
            log.Write("  types not listed: no metadata");
            return;
        }

        int failed = 0;
        // The first entry stands for the module itself, not for a type.
        foreach (TypeDefinitionHandle type in metadata.TypeDefinitions.Skip(1))
        {
            try
            {
                GameMetadata.Load(game, type);
            }
            catch (Exception e)
            {
                failed++;
                string reason = e.GetType().Name + ", " + e.Message.ReplaceLineEndings(" ");
                log.Write("  type " + GameMetadata.FullName(metadata, type) + " does not load: " + reason);
            }
        }

        log.Write("  types " + (metadata.TypeDefinitions.Count - 1) + ", not loaded " + failed);
    }

    /// <summary>
    /// Has the game write its settings description to a temporary file, and reads the file back.
    /// </summary>
    private static void RunEntryPoint(Assembly game, CheckLog log)
    {
        string path = Path.Combine(Path.GetTempPath(), SettingsSchema.FileName);
        File.Delete(path);
        string[] arguments = ["--settings-schema", path];

        int exitCode = 1;
        log.Write("  entry point " + Timing.Once(() => exitCode = GameEntry.Run(game, arguments)));
        EngineChecks.Require(exitCode == 0, "The game's entry point returned " + exitCode + ".");

        SettingsSchema? schema = null;
        log.Write("  read " + Timing.Once(() => schema = SettingsSchema.Read(path)));
        int settings = schema?.Sections.Sum(section => section.Settings.Count) ?? 0;
        log.Write("  " + schema?.Sections.Count + " sections, " + settings + " settings");
        EngineChecks.Require(settings > 0, "The settings description has no setting.");
    }
}
