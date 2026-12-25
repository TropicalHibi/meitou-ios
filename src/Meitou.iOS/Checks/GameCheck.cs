using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using Meitou.Settings;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the game's own assembly loads and runs code, by its mode that describes the settings to the launcher: it needs no window, GPU or
/// game files. Calling the game through its entry point follows KenshiDroid by udarmolota (GPL-3.0, https://github.com/udarmolota/KenshiDroid).
/// </summary>
internal static class GameCheck
{
    /// <summary>
    /// The game's assembly.
    /// </summary>
    private const string AssemblyName = "MeitouClient";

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
        log.Write("  load " + Timing.Once(() => game = Assembly.Load(AssemblyName)));

        string? tag = game.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "GitTag")?.Value;
        log.Write("  " + AssemblyName + " " + game.GetName().Version + ", tag " + tag);

        return game;
    }

    /// <summary>
    /// Logs each of the game's types that does not load, and why. Information only: it never fails the check.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The game's assembly is not trimmed.")]
    private static unsafe void LogUnloadableTypes(Assembly game, CheckLog log)
    {
        if (!game.TryGetRawMetadata(out byte* blob, out int length))
        {
            log.Write("  types not listed: no metadata");
            return;
        }

        MetadataReader metadata = new(blob, length);
        int failed = 0;
        // The first entry stands for the module itself, not for a type.
        foreach (TypeDefinitionHandle type in metadata.TypeDefinitions.Skip(1))
        {
            try
            {
                game.ManifestModule.ResolveType(MetadataTokens.GetToken(type));
            }
            catch (Exception e)
            {
                failed++;
                log.Write("  type " + FullName(metadata, type) + " does not load: " + e.GetType().Name + ", " + e.Message.ReplaceLineEndings(" "));
            }
        }

        log.Write("  types " + (metadata.TypeDefinitions.Count - 1) + ", not loaded " + failed);
    }

    /// <summary>
    /// A type's name with its namespace and the types it is nested in.
    /// </summary>
    private static string FullName(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        TypeDefinition type = metadata.GetTypeDefinition(handle);
        string name = metadata.GetString(type.Name);
        if (!type.GetDeclaringType().IsNil) return FullName(metadata, type.GetDeclaringType()) + "+" + name;

        return metadata.GetString(type.Namespace) + "." + name;
    }

    /// <summary>
    /// Has the game write its settings description to a temporary file, and reads the file back.
    /// </summary>
    private static void RunEntryPoint(Assembly game, CheckLog log)
    {
        string path = Path.Combine(Path.GetTempPath(), SettingsSchema.FileName);
        File.Delete(path);
        string[] arguments = ["--settings-schema", path];

        object? exitCode = null;
        log.Write("  entry point " + Timing.Once(() => exitCode = game.EntryPoint!.Invoke(null, [arguments])));
        EngineChecks.Require(exitCode is 0, "The game's entry point returned " + exitCode + ".");

        SettingsSchema? schema = null;
        log.Write("  read " + Timing.Once(() => schema = SettingsSchema.Read(path)));
        int settings = schema?.Sections.Sum(section => section.Settings.Count) ?? 0;
        log.Write("  " + schema?.Sections.Count + " sections, " + settings + " settings");
        EngineChecks.Require(settings > 0, "The settings description has no setting.");
    }
}
