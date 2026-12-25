// Writes down what one set of native libraries makes of the game's shaders and of fonts. Arguments: the folder with the libraries' frameworks, the
// folder to write into, then font files. The desktop's set and the app's own have to write the same files.
using Foundation;
using Meitou.Ios;
using Meitou.Ios.Compare;

NSBundle.MainBundle.PrivateFrameworksPath = args[0];
NativeLibraries.Use();

int shaders = ShaderOutput.Write(Path.Combine(args[1], "shaders"));
int glyphs = args.Skip(2).Sum(font => GlyphOutput.Write(font, Path.Combine(args[1], "glyphs")));
Console.WriteLine($"{shaders} shaders, {glyphs} glyphs");

// Too few shaders: the search no longer sees them. No glyphs: the fonts did not load.
return shaders >= 100 && glyphs > 0 ? 0 : 1;
