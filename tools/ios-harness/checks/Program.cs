// Runs the iOS app's own check files. Arguments: the folder holding libzstd.framework, the folder for the log. Exit code 0: all passed.
using Foundation;
using Meitou.Ios;
using Meitou.Ios.Checks;

NSBundle.MainBundle.PrivateFrameworksPath = args[0];
ZstdLibrary.Use();
using CheckLog log = new(args[1]);
return EngineChecks.Run(log) ? 0 : 1;
