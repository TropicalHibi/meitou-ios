# iOS check harness

Checks the iOS app (`src/Meitou.iOS`) on Linux, without a Mac, before a push uses a macOS runner. Uses no Kenshi files.

```
./setup.sh                 # once: SDK, the native libraries (minutes: shaderc) and the iOS reference assembly, outside the repo
./run.sh compile           # compiles all of the app's code against Microsoft's iOS reference assembly, with its platform warnings
./run.sh checks            # the app's own checks, trimmed and precompiled like the app; exit code 0: all passed
./run.sh checks false      # the same with reflection-based JSON off: "JSON" and "Game start", which write it, must fail
./run.sh shaders           # the app's "Check all shaders" in the same program, without Metal's compiler
./run.sh warnings          # every trimming warning, those of Trimming/SilencedWarnings.xml too (627, of which 514 inside packages)
./run.sh unused            # the entries of Trimming/SilencedWarnings.xml that hide nothing any more; run it after each upstream sync
./run.sh silenced          # fails when docs/ios-silenced-warnings.md misses a silenced warning; run it after each upstream sync (needs no setup)
./run.sh files             # fails on every file of the game that the iOS SDK would leave out of the app; run it after each upstream sync
./run.sh compare <fonts>   # the app's native libraries against the desktop's: same shaders, same glyphs; run it when a version changes
```

- Everything goes into `~/.cache/meitou-ios`, or `$MEITOU_IOS_TOOLS`. Needs gcc, CMake, Python 3, curl, unzip and access to builds.dotnet.microsoft.com,
  api.nuget.org, SourceForge and GitHub.
- The app's files are linked, not copied. `checks/NSBundle.cs` is the only stand-in for iOS. A new check that needs UIKit or Metal cannot run here:
  `checks/Harness.csproj` lists the app's other files that need neither.
- The trimmer gets the settings and the attribute list of the iOS SDK. `setup.sh` downloads that SDK package (76 MB, its hash pinned) and keeps only
  the list and its build tasks. A warning that comes from the iOS build of a library still shows only on a Mac.
- The game is referenced as in the app, with the Metal backend compiled in and without Silk.NET's GLFW packages, which iOS does not get.
- `checks` fails on any trimming warning that is not silenced, as the Mac build does.
- `compare` writes both results to `compare/bin/output`, where a difference can be looked at.
- `files` runs the iOS SDK's own placing step (`ComputeBundleLocation`) with `src/Meitou.iOS/GameFiles.targets`, which the app uses too.
- `checks`, `shaders`, `warnings`, `unused` and `files` share their output folders: don't run them at the same time in one checkout.
- Not covered: running without a JIT, signing, Metal's own compiler, the real iOS build and the iOS side of the `tools/scripts/build-*-ios.sh` scripts, whose
  Linux side `setup.sh` runs. Only a Mac run and the phone show those.
- Pinned versions and hashes are in `setup.sh`; change them with `.github/workflows/ios.yml`, `codemagic.yaml` and
  those scripts.
