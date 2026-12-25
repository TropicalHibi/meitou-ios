# iOS check harness

Checks the iOS app (`src/Meitou.iOS`) on Linux, without a Mac, before a push uses a macOS runner. Uses no Kenshi files.

```
./setup.sh                 # once: SDK, Zstandard and the iOS reference assembly, outside the repo
./run.sh compile           # compiles all of the app's code against Microsoft's iOS reference assembly
./run.sh checks            # the app's own checks, trimmed and precompiled like the app; exit code 0: all passed
./run.sh checks false      # the same with reflection-based JSON off: the JSON check must fail
./run.sh warnings          # every trimming warning, those of Trimming/SilencedWarnings.xml too (614, of which 514 inside packages)
./run.sh unused            # the entries of Trimming/SilencedWarnings.xml that hide nothing any more; run it after each upstream sync
./run.sh files             # fails on every file of the game that the iOS SDK would leave out of the app; run it after each upstream sync
```

- Everything goes into `~/.cache/meitou-ios`, or `$MEITOU_IOS_TOOLS`. Needs gcc, curl, unzip and access to builds.dotnet.microsoft.com,
  api.nuget.org and GitHub.
- The app's files are linked, not copied. `checks/NSBundle.cs` is the only stand-in for iOS. A new check that needs UIKit or Metal cannot run here:
  `checks/Harness.csproj` lists the app's other files that need neither.
- The trimmer gets the settings and the attribute list of the iOS SDK. `setup.sh` downloads that SDK package (76 MB, its hash pinned) and keeps only
  the list and its build tasks. A warning that comes from the iOS build of a library still shows only on a Mac.
- The game is referenced as in the app, with the Metal backend compiled in and without Silk.NET's GLFW packages, which iOS does not get.
- `checks` fails on any trimming warning that is not silenced, as the Mac build does.
- `files` runs the iOS SDK's own placing step (`ComputeBundleLocation`) with `src/Meitou.iOS/GameFiles.targets`, which the app uses too.
- `checks`, `warnings`, `unused` and `files` share their output folders: don't run them at the same time in one checkout.
- Not covered: running without a JIT, signing, the real iOS build and `tools/scripts/build-zstd-ios.sh`. Only a Mac run and the phone show those.
- Pinned versions and hashes are in `setup.sh`; change them with `.github/workflows/ios.yml`, `codemagic.yaml` and
  `tools/scripts/build-zstd-ios.sh`.
