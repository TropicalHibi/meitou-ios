using System.Reflection;
using Meitou.Game.Rendering.Frame;
using Meitou.Game.Rendering.Gpu.Shaders;
using Meitou.Game.Rendering.Metal;
using Silk.NET.SPIRV;

namespace Meitou.Ios.Compare;

/// <summary>
/// The SPIR-V and the Metal code of every whole shader the game keeps in a static string.
/// </summary>
internal static class ShaderOutput
{
    /// <summary>
    /// The Metal backend's compiler options (<c>MetalShaders.Compiler</c>), and nothing from a cache.
    /// </summary>
    private static readonly GlslProgramCompiler Compiler = new(new ShaderCompileOptions
    {
        FragmentBindingBase = 0,
        UseDiskCache = false,
        UseMemoryCache = false,
        HalfPrecision = true,
    });

    /// <summary>
    /// Writes each shader's results into <paramref name="folder"/>; the number of shaders that compiled. A shader that does not compile as it
    /// stands, such as a template, leaves the compiler's message instead.
    /// </summary>
    public static int Write(string folder)
    {
        Directory.CreateDirectory(folder);
        int compiled = 0;
        Parallel.ForEach(Shaders(), shader =>
        {
            string path = Path.Combine(folder, shader.Name);
            try
            {
                (byte[] spirv, string msl) = Translate(shader.Glsl);
                File.WriteAllBytes(path + ".spv", spirv);
                File.WriteAllText(path + ".metal", msl);
                Interlocked.Increment(ref compiled);
            }
            catch (Exception e) when (e is ShaderCompileException or InvalidOperationException or NotSupportedException)
            {
                File.WriteAllText(path + ".error", e.Message);
            }
        });

        return compiled;
    }

    /// <summary>
    /// One shader through both compilers, as its stage goes on Metal.
    /// </summary>
    private static (byte[] Spirv, string Msl) Translate(string glsl)
    {
        bool bindless = glsl.Contains($"layout(set = {NativeShaders.BindlessSet},");
        if (glsl.Contains("local_size_x"))
        {
            var kernel = MetalShaderLayout.TranslateCompute(Compiler, glsl, null, bindless);
            return (kernel.Code, kernel.Msl);
        }

        bool fragment = !glsl.Contains("gl_Position");
        byte[] spirv = glsl.Contains("layout(set =") ? Compiler.CompileNative(glsl, fragment) : CompileLegacy(glsl, fragment);
        string msl = MslTranslator.Translate(spirv, "stage_main", fragment ? ExecutionModel.Fragment : ExecutionModel.Vertex);
        return (spirv, msl);
    }

    /// <summary>
    /// A shader in the engine's OpenGL style, which is compiled as one of a pair: the other is an empty one.
    /// </summary>
    private static byte[] CompileLegacy(string glsl, bool fragment) => fragment
        ? Compiler.Compile("#version 330 core\nvoid main() { gl_Position = vec4(0.0); }", glsl).FragmentSpirv
        : Compiler.Compile(glsl, "#version 330 core\nvoid main() { }").VertexSpirv;

    /// <summary>
    /// The game assembly's static strings that hold a whole shader, by "Type.Field".
    /// </summary>
    private static IEnumerable<(string Name, string Glsl)> Shaders()
    {
        const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        foreach (var type in typeof(MetalShaderLayout).Assembly.GetTypes().Where(t => !t.ContainsGenericParameters))
        {
            foreach (var field in type.GetFields(statics).Where(f => f.FieldType == typeof(string)))
            {
                if (field.GetValue(null) is string s && s.Contains("#version") && s.Contains("void main"))
                    yield return (type.FullName + "." + field.Name, s);
            }
        }
    }
}
