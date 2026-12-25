using System.Reflection;
using System.Reflection.Metadata;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Rendering.Gpu.Shaders;
using Meitou.Game.Rendering.Metal;
using Silk.NET.SPIRV;

namespace Meitou.Ios.Checks;

/// <summary>
/// The game's shaders on their way to Metal: every whole one that the game keeps in a static string.
/// </summary>
internal static class GameShaders
{
    /// <summary>
    /// The Metal backend's compiler options (<c>MetalShaders.Compiler</c>), and nothing from a cache.
    /// </summary>
    public static readonly GlslProgramCompiler Compiler = new(new ShaderCompileOptions
    {
        FragmentBindingBase = 0,
        UseDiskCache = false,
        UseMemoryCache = false,
        HalfPrecision = true,
    });

    /// <summary>
    /// The game assembly's static strings that hold a whole shader, by "Type.Field", as the game compiles them (<see cref="PortedShaders"/>).
    /// <paramref name="unread"/> gets each field that could not be read, and why.
    /// </summary>
    public static IEnumerable<(string Name, string Glsl)> All(Action<string> unread)
    {
        Assembly game = typeof(MetalShaderLayout).Assembly;
        MetadataReader metadata = GameMetadata.Read(game) ?? throw new InvalidOperationException("The game's assembly has no metadata.");

        foreach (TypeDefinitionHandle type in metadata.TypeDefinitions)
        {
            if (metadata.GetTypeDefinition(type).GetGenericParameters().Count > 0) continue;

            foreach (FieldDefinitionHandle field in metadata.GetTypeDefinition(type).GetFields())
            {
                if (!IsStaticString(metadata, field)) continue;

                string name = GameMetadata.FullName(metadata, type) + "." + metadata.GetString(metadata.GetFieldDefinition(field).Name);
                string? text = Text(game, field, name, unread);
                if (text is not null && text.Contains("#version") && text.Contains("void main"))
                    yield return (name, PortedShaders.Compiled(name, text));
            }
        }
    }

    /// <summary>
    /// One shader through both compilers, as its stage goes on Metal.
    /// </summary>
    public static (byte[] Spirv, string Msl) Translate(string glsl)
    {
        bool bindless = glsl.Contains($"layout(set = {NativeShaders.BindlessSet},");
        if (glsl.Contains("local_size_x"))
        {
            var kernel = MetalShaderLayout.TranslateCompute(Compiler, glsl, null, bindless);
            return (kernel.Code, kernel.Msl);
        }

        bool fragment = !glsl.Contains("gl_Position");
        byte[] spirv = !glsl.Contains("layout(set =") ? CompileLegacy(glsl, fragment)
            : bindless ? CompileBindless(glsl, fragment)
            : Compiler.CompileNative(glsl, fragment);
        string msl = MslTranslator.Translate(spirv, "stage_main", fragment ? ExecutionModel.Fragment : ExecutionModel.Vertex,
            argumentBufferSet: bindless ? NativeShaders.BindlessSet : null);
        return (spirv, msl);
    }

    /// <summary>
    /// Whether <see cref="Translate"/> threw this because a shader does not compile as it stands, such as a template.
    /// </summary>
    public static bool IsRefusal(Exception e) => e is ShaderCompileException or InvalidOperationException or NotSupportedException;

    /// <summary>
    /// A shader in the engine's OpenGL style, which is compiled as one of a pair: the other is an empty one.
    /// </summary>
    private static byte[] CompileLegacy(string glsl, bool fragment) => fragment
        ? Compiler.Compile("#version 330 core\nvoid main() { gl_Position = vec4(0.0); }", glsl).FragmentSpirv
        : Compiler.Compile(glsl, "#version 330 core\nvoid main() { }").VertexSpirv;

    /// <summary>
    /// A shader that reads the texture table, through the steps of <c>MetalShaders.Native</c>, which make the table one of Metal's argument buffers.
    /// </summary>
    private static byte[] CompileBindless(string glsl, bool fragment)
    {
        string located = fragment ? InterfaceLocations.Apply("", glsl).Fragment : InterfaceLocations.Apply(glsl, "").Vertex;
        byte[] spirv = Compiler.CompileNative(MetalShaderLayout.RewriteBindless(located), fragment);

        uint blockBase = fragment ? 0 : MetalShaderLayout.VertexBlockBase;
        byte[] flat = SpirvPatch.RemapBindings(spirv, blockBase, 0, MetalShaderLayout.SetStride);
        return SpirvPatch.BindlessFetchImages(flat, NativeShaders.BindlessSet, MetalShaderLayout.TableTotal);
    }

    /// <summary>
    /// Whether a field is a static or constant string.
    /// </summary>
    private static bool IsStaticString(MetadataReader metadata, FieldDefinitionHandle handle)
    {
        FieldDefinition field = metadata.GetFieldDefinition(handle);
        if (!field.Attributes.HasFlag(FieldAttributes.Static)) return false;

        BlobReader signature = metadata.GetBlobReader(field.Signature);
        signature.ReadSignatureHeader();
        return signature.ReadSignatureTypeCode() == SignatureTypeCode.String;
    }

    /// <summary>
    /// A field's text; null, with the reason to <paramref name="unread"/>, when its type cannot be set up here.
    /// </summary>
    private static string? Text(Assembly game, FieldDefinitionHandle field, string name, Action<string> unread)
    {
        try
        {
            return ((FieldInfo)GameMetadata.Load(game, field)).GetValue(null) as string;
        }
        catch (Exception e)
        {
            unread(name + ": " + e.GetBaseException().Message.ReplaceLineEndings(" "));
            return null;
        }
    }
}
