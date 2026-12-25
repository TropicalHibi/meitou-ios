using Meitou.Game.Rendering.Gpu.Shaders;
using Meitou.Game.Rendering.Metal;
using Silk.NET.SPIRV;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks the way of a shader on the phone: GLSL through the game's shaderc and SPIRV-Tools to SPIR-V, through SPIRV-Cross to Metal's language, and
/// Metal's own compiler.
/// </summary>
internal static class ShaderCheck
{
    /// <summary>
    /// A vertex shader of the kind the game has.
    /// </summary>
    private const string Vertex = """
        #version 330 core
        layout(location = 0) in vec3 aPosition;
        layout(location = 1) in vec2 aUv;
        uniform mat4 uTransform;
        out vec2 vUv;
        void main()
        {
            vUv = aUv;
            gl_Position = uTransform * vec4(aPosition, 1.0);
        }
        """;

    /// <summary>
    /// A fragment shader with a texture, and a value of half precision (<c>HALF</c>), which goes through the optimizer in shaderc's library.
    /// </summary>
    private const string Fragment = """
        #version 330 core
        in vec2 vUv;
        uniform sampler2D uTexture;
        uniform vec4 uTint;
        out vec4 oColour;
        void main()
        {
            HALF vec4 colour = texture(uTexture, vUv);
            colour *= colour;
            oColour = colour * uTint;
        }
        """;

    /// <summary>
    /// Metal's compiler: gives the error for a shader it refuses, null for one it takes. Null where there is no Metal (the Linux harness).
    /// </summary>
    public static Func<string, string?>? MetalCompiler { get; set; }

    /// <summary>
    /// Takes the two shaders all the way.
    /// </summary>
    public static void Compile(CheckLog log)
    {
        // The Metal backend's options (MetalShaders.Compiler), and nothing from a cache.
        GlslProgramCompiler compiler = new(new ShaderCompileOptions
        {
            FragmentBindingBase = 0,
            UseDiskCache = false,
            UseMemoryCache = false,
            HalfPrecision = true,
        });
        CompiledProgram program = null!;
        log.Write("  GLSL to SPIR-V " + Timing.Once(() => program = compiler.Compile(Vertex, Fragment)));

        string vertex = "", fragment = "";
        log.Write("  SPIR-V to Metal " + Timing.Once(() =>
        {
            vertex = MslTranslator.Translate(program.VertexSpirv, "vertex_main", ExecutionModel.Vertex);
            fragment = MslTranslator.Translate(program.FragmentSpirv, "fragment_main", ExecutionModel.Fragment);
        }));
        EngineChecks.Require(vertex.Contains("vertex_main"), "The vertex shader has no entry point:\n" + vertex);
        EngineChecks.Require(fragment.Contains("fragment_main"), "The fragment shader has no entry point:\n" + fragment);
        EngineChecks.Require(fragment.Contains("half4"), "The fragment shader has no 16-bit value:\n" + fragment);

        CompileWithMetal(log, vertex);
        CompileWithMetal(log, fragment);
    }

    /// <summary>
    /// Fails when Metal refuses the shader.
    /// </summary>
    private static void CompileWithMetal(CheckLog log, string shader)
    {
        if (MetalCompiler is not { } compile)
        {
            log.Write("  not compiled by Metal: there is none here");
            return;
        }

        string? error = null;
        log.Write("  Metal " + Timing.Once(() => error = compile(shader)));
        EngineChecks.Require(error is null, "Metal refused the shader: " + error + "\n" + shader);
    }
}
