using Meitou.Ios.Checks;

namespace Meitou.Ios.Compare;

/// <summary>
/// The SPIR-V and the Metal code of every whole shader the game keeps in a static string (<see cref="GameShaders"/>).
/// </summary>
internal static class ShaderOutput
{
    /// <summary>
    /// Writes each shader's results into <paramref name="folder"/>; the number of shaders that compiled. A shader that does not compile as it
    /// stands, such as a template, leaves the compiler's message instead.
    /// </summary>
    public static int Write(string folder)
    {
        Directory.CreateDirectory(folder);
        int compiled = 0;
        Parallel.ForEach(GameShaders.All(unread => throw new InvalidOperationException("Not read: " + unread)), shader =>
        {
            string path = Path.Combine(folder, shader.Name);
            try
            {
                (byte[] spirv, string msl) = GameShaders.Translate(shader.Glsl);
                File.WriteAllBytes(path + ".spv", spirv);
                File.WriteAllText(path + ".metal", msl);
                Interlocked.Increment(ref compiled);
            }
            catch (Exception e) when (GameShaders.IsRefusal(e))
            {
                File.WriteAllText(path + ".error", e.Message);
            }
        });

        return compiled;
    }
}
