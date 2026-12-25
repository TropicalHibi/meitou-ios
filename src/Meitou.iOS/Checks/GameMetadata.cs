using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Meitou.Ios.Checks;

/// <summary>
/// The game's types and fields as its assembly lists them, so that one that does not load on iOS can be left out.
/// </summary>
internal static unsafe class GameMetadata
{
    /// <summary>
    /// The assembly's own lists; null when it has none in memory.
    /// </summary>
    public static MetadataReader? Read(Assembly game) => game.TryGetRawMetadata(out byte* blob, out int length) ? new MetadataReader(blob, length) : null;

    /// <summary>
    /// Loads a listed type or field.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The game's assembly is not trimmed.")]
    public static MemberInfo Load(Assembly game, EntityHandle member) => game.ManifestModule.ResolveMember(MetadataTokens.GetToken(member))!;

    /// <summary>
    /// A type's name with its namespace and the types it is nested in.
    /// </summary>
    public static string FullName(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        TypeDefinition type = metadata.GetTypeDefinition(handle);
        string name = metadata.GetString(type.Name);
        if (!type.GetDeclaringType().IsNil) return FullName(metadata, type.GetDeclaringType()) + "+" + name;

        return metadata.GetString(type.Namespace) + "." + name;
    }
}
