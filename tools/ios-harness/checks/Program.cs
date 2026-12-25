// Runs the iOS app's own check files. Arguments: the folder holding the frameworks, the folder for the log. Exit code 0: all passed.
using Foundation;
using Meitou.Ios;
using Meitou.Ios.Checks;

NSBundle.MainBundle.PrivateFrameworksPath = args[0];
NativeLibraries.Use();
using CheckLog log = new(args[1]);
return EngineChecks.Run(log) ? 0 : 1;
