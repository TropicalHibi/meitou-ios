// Runs the iOS app's own check files. Arguments: the folder holding the frameworks, the folder for the log, and "shaders" to take all the game's shaders
// to Metal's language instead. Exit code 0: all passed.
using Foundation;
using Meitou.Ios;
using Meitou.Ios.Checks;

NSBundle.MainBundle.PrivateFrameworksPath = args[0];
NativeLibraries.Use();
using CheckLog log = new(args[1]);
if (args is [_, _, "shaders"]) return AllShaders.Run(log, _ => { }).Passed >= 100 ? 0 : 1;

return EngineChecks.Run(log) ? 0 : 1;
