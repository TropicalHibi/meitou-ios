# Silenced warnings

Every warning that the build is told not to show or not to stop at: those silenced for the iPhone app, and [upstream's own](#upstreams-own). How trimming
is set up: [iOS](ios-port.md#trimming).

- Any other warning still fails the build. Silencing a warning needs the project owner's OK and a row here.
- `run.sh silenced` of [the harness](../tools/ios-harness/README.md) compares this page with the repo: which warning is silenced in which file, and how
  often (a number in brackets when more than once). It knows the ways that `silenced.py` names, so a new way has to be added there. Run it after every
  change to a silenced warning and after every upstream sync.

## What the codes mean

- **IL2xxx (trimming).** To make the app smaller, the build removes parts of .NET that nothing seems to use. The warning says that code finds something by
  its name while it runs, so the build cannot tell whether that part is needed. If it were removed, the app would fail at that place.
- **CA1416 (platform).** The code calls something that is marked as made for another system.
- **IL2121.** An instruction to silence something was not needed.
- **CS8981.** A type's name has only small letters.

## Look at all trimming rows again when

- Meitou's own code or the packages are to be trimmed too (`TrimMode` other than `partial`). Nearly every reason below is that they are not.
- `JsonSerializerIsReflectionEnabledByDefault` is to be turned off: all JSON rows need it on.
- Upstream is merged. An entry also hides **new** warnings of the same code in the same place: compare `run.sh warnings` before and after. `run.sh unused`
  lists the entries that hide nothing any more; remove those.

## Trimming: Meitou's code

In `src/Meitou.iOS/Trimming/SilencedWarnings.xml`, one code in one class or method each.

| Where | Warning | What it does | Why it is safe | Look again |
| --- | --- | --- | --- | --- |
| `ContainerSave` | `IL2026` | Saves containers as JSON | Our own types, not trimmed; the app's JSON check runs it | |
| `HouseMarketFile.ReadLedger` `HouseMarketFile.ReadAccounts` `HouseMarketFile.WriteUpkeep` | `IL2026` | Property payments in a save, as JSON | Our own types, not trimmed; only a dedicated server fills them | |
| `DismantleStash.EncodeJson` `DismantleStash.DecodeJson` | `IL2026` | Materials of buildings that a server's admin removed, in a save, as JSON | Our own type, not trimmed; only a dedicated server fills it | |
| `ReplayReader.ReadMetadataJson` `ReplayReader.RewriteWithName` `ReplayWriter.Finish` | `IL2026` | A replay's name, date and length in its file, as JSON | Our own type, not trimmed | |
| `ClanProjects.Capture` `ClanProjects.Load` | `IL2026` | The clans' shared projects in a server's save, as JSON | Our own type, not trimmed; only a server fills it | |
| `TicketStore.Load` `TicketStore.Change` `ServerDatabase.Legacy` `DiscordAlerts.Post` | `IL2026` | A server's tickets, its older files and its messages to Discord, as JSON | Our own types, not trimmed; only a server uses them | |
| `FeedbackActivity.LoadUnlocked` `FeedbackActivity.SaveUnlocked` | `IL2026` | The list of feedback the player sent, as JSON | Our own type, not trimmed | |
| `EconomyMonitor.BuildJson` `GdpReport.Command` | `IL2026` | A dedicated server's economy report | Our own types, not trimmed; never made in singleplayer | |
| `ChatChannelsFile.Reload` `ChatChannelsFile.Save` `HubChatChannels.ListRcon` `ModerationFile` | `IL2026` | A server's chat channels and bans, as JSON | Our own types, not trimmed | |
| `UserConfig` `PhotoPresets` `WorldSettingsProfiles` `HudLayoutConfig` `Cinema` `HardwareProbe` | `IL2026` | The player's settings, layouts and presets, camera tours and hardware details, as JSON | Our own types, not trimmed | |
| `AgentChannel` `AgentGraphics` `AgentLatency` `AgentOrders` `AgentPlay` `AgentWorld` `BenchmarkSpec` `DevConsoleHost` `SweepFile` `BenchResult` | `IL2026` | Developer tools and benchmarks, as JSON | Our own types, not trimmed | |
| `PotTemplate` | `IL2026` | Translation texts, as JSON | Plain texts only | |
| `CommandWire` | `IL2026` | Lists the game's commands | Our own types, not trimmed | |
| `RecordCodecs` | `IL2026` `IL2072` `IL2075` | Packs commands and world state for sending | Our own types; the .NET types it needs are kept by `KeptTypes.xml` | A new kind of .NET type in a command |
| `RecordShapeReader` | `IL2075` `IL2080` | The same: lists what has to be packed | As above | As above |
| `WireCodecBuilder` | `IL2071` | The same: builds the packers | Only used with value types, which need nothing kept | As above |
| `WireLeaves` | `IL2026` `IL2070` `IL2071` `IL2075` | The same: single values, vectors and rotations | Vectors and rotations are kept by `KeptTypes.xml`, the rest is ours | As above |
| `WirePolymorphism` | `IL2060` | The same: types with variants | Our own types, not trimmed | As above |
| `WireSequences` | `IL2070` `IL2087` | The same: lists and dictionaries | The collections are kept by `KeptTypes.xml` | As above |
| `InteriorVolume.Warm` `BoundedLazyCache` | `IL2091` | Values that are made at first use | Each is given the function that makes it, so nothing is found by name | |
| `JitWarmup` | `IL2026` `IL2065` | Compiles the game's methods ahead of use | The app starts the game with `--no-precompile`; something trimmed is only left off its list | Before the first real game on the phone |
| `LuaJson` | `IL2026` | JSON for Lua scripts | Our own types, not trimmed | Before Lua runs |
| `LuaRuntime.PrivateField` | `IL2070` | Reads private fields of the Lua library | The library is not trimmed | Before Lua runs, or a new MoonSharp version |
| `LuaRuntime.ClearStacks` | `IL2075` | Clears that library's stacks after an error | The library is not trimmed | As above |
| `ModSetting` `ModSettingsGroup` | `IL2075` | Reads a mod's settings | Mods are not trimmed | Before mods |
| `ModHost` | `IL2026` `IL2072` `IL2075` | Loads mods that contain code | The app loads none yet | **Before mods**: one may need a part of .NET that was removed |
| `ModLoadContext` | `IL2026` | The same | The same | The same |

## Trimming: libraries

In the same file. Rows with a class hide one code there; the others hide each code in the **whole package**, so look again whenever its version changes too.

| Where | Warning | Package and version | Acceptable while | Look again at first use of |
| --- | --- | --- | --- | --- |
| `Solver` | `IL2072` | BepuPhysics 2.4.0 | it creates only types of its own, which are not trimmed | a new version |
| `UnknownNode` | `IL2026` | SharpGLTF.Core 1.0.7 | the package never calls the flagged methods, which are .NET's | a new version |
| `ModelException` | `IL2075` | SharpGLTF.Core 1.0.7 | it is only the text of an error about a broken 3D model | a new version |
| `0Harmony` | `IL2026` `IL2050` `IL2055` `IL2057` `IL2060` `IL2062` `IL2065` `IL2067` `IL2070` `IL2072` `IL2075` `IL2080` `IL2087` `IL2090` `IL2091` `IL2111` | Lib.Harmony 3.0.0-rc.7 | nothing is patched | mods |
| `MoonSharp.Interpreter` | `IL2026` `IL2055` `IL2060` `IL2067` `IL2070` `IL2072` `IL2075` | MoonSharp 3.0.0-beta.1 | no Lua runs | Lua, mods |
| `Newtonsoft.Json` | `IL2026` `IL2046` `IL2055` `IL2057` `IL2060` `IL2067` `IL2070` `IL2072` `IL2075` `IL2077` `IL2080` | Newtonsoft.Json 13.0.1 | only DiscordRPC uses it | Discord |
| `DiscordRPC` | `IL2070` `IL2075` | DiscordRichPresence 1.6.1.70 | Discord is not used | Discord |
| `Silk.NET.OpenAL` | `IL2087` `IL2090` | Silk.NET.OpenAL 2.23.0 | sound does not go through OpenAL | OpenAL |
| `Silk.NET.Input.Common` | `IL2072` | Silk.NET.Input.Common 2.23.0 | only its key and button names are used | its devices |
| `Silk.NET.Windowing.Common` | `IL2072` | Silk.NET.Windowing.Common 2.23.0 | Silk.NET opens no window | its windows |

## In the app's code and build files

| Where | Warning | What it hides | Why it is safe | Look again |
| --- | --- | --- | --- | --- |
| `src/Meitou.iOS/Checks/GameMetadata.cs` | `IL2026` | `Load` finds the game's types and fields by their number in the assembly | The game's assembly is not trimmed | The game's assembly is to be trimmed |
| `src/Meitou.iOS/Display/MetalCalls.cs` `src/Meitou.iOS/Display/PhoneDisplay.cs` | `CA1416` | SharpMetal marks its types as made for macOS only | Its calls go to Apple's Metal, which iOS has too. In these files the build does not notice a call that iOS really lacks | A new SharpMetal call in them |
| `src/Meitou.iOS/Trimming/Trimming.props` | `IL2121` | Silencings that are not needed, inside packages too | .NET's own default for a trimmed app; nothing is lost at run time. `run.sh unused` lists ours | |
| `src/Meitou.iOS/Meitou.iOS.csproj` `tools/ios-harness/checks/Harness.csproj` `tools/ios-harness/compile/Compile.csproj` | `ValidateExecutableReferencesMatchSelfContained` | An error when a program that brings .NET along uses one that does not: here the app and the game | The game is loaded as a library, not started as a program of its own | |
| `tools/ios-harness/compile/Compile.csproj` | `CS8981` | The name `nfloat`, which the iOS SDK uses | Only in the Linux check, not in the app | |
| `.github/workflows/ios.yml` `codemagic.yaml` `tools/ios-harness/run.sh` | `TreatWarningsAsErrors` | Nothing: the build goes on past a warning, so that one run shows them all | A later step fails the build if there was any. In `run.sh`, only the commands that list warnings do this | |

## Upstream's own

These came with Meitou and are not ours to change. The app contains the game's code, so those under `src` apply to it too.

| Where | Warning | What it hides |
| --- | --- | --- |
| `src/Meitou.Game/Meitou.Game.csproj` `src/Meitou.Game/DevTools/Benchmark/HardwareRecord.cs` `src/Meitou.Game/GameHost.Metal.cs` `src/Meitou.Game/Host/HardwareProbe.cs` `src/Meitou.Game/Host/MetalBenchmark.cs` `src/Meitou.Game/Host/MetalGameLoop.cs` `src/Meitou.Game/Host/MetalLoadingCanvas.cs` `src/Meitou.Game/Host/MetalPlayBench.cs` `src/Meitou.Game/Host/MetalUpscaling.cs` | `CA1416` | Calls made for macOS, in the whole game when it is built with Metal. **For the iPhone:** the build does not say when the game calls something that iOS lacks |
| `src/Meitou.Core/Content/CodeModManifest.cs` `src/Meitou.Game/Host/SplashWindow.cs` | `IDE1006` | Names that break the naming rules, kept for older mods and as Windows has them |
| `src/Meitou.Game/Mods/LuaHudOverlay.cs` | `MEI0002` | A text without a translation that no player sees |
| `src/Meitou.Simulation/Population/MapPlacePopulations.cs` | `CA1065` | An exception thrown where none is expected |
| `tests/Meitou.Tests/Meitou.Tests.csproj` `tools/Meitou.MetalHost/Meitou.MetalHost.csproj` | `CA1416` | Calls made for macOS, in the tests and a tool |
| `analyzers/Meitou.Analyzers/Meitou.Analyzers.csproj` | `RS2008` | Missing release notes of the code checks |
| `tools/reference-pack/Meitou.References.csproj` | `NU5100` | The place of files in a package for mod authors |

Upstream's `CompatibilitySuppressions.xml` files list the changes to the mod interface that it made on purpose; `run.sh silenced` does not read them.
