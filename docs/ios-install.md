# Meitou on an iPhone: install guide

**This is an early version.** Singleplayer runs with touch controls, saves and the lowest graphics preset. In busy towns the game can stop for a moment
now and then, and the phone gets warm. What works so far is on the [progress page](https://github.com/TropicalHibi/meitou-ios/issues/18).

## What you need

- An iPhone 18 Pro or later with iOS 27, with about 14 GB free. Other iPhones are not tested.
- A Windows PC and a cable. The PC needs about 14 GB free for a clean copy of Kenshi.
- Your own copy of Kenshi. The app brings no game files.
- An unsigned `.ipa` of the app. There is no release yet; [developers can build one](ios-port.md).

## 1. Install the app

1. Connect the iPhone and open [iloader](https://github.com/nab138/iloader) on the PC.
2. Sign in with your Apple account, select the iPhone, choose Import IPA and pick the file.
3. If the sign-in fails with error -29004: in iloader's settings, set the anisette server to "SideStore (.io)", choose Reset Anisette State, sign in again.

## 2. Copy Kenshi to the phone

This only reads your Steam folder and deletes nothing. Never delete files in the Steam folder itself.

**Make a clean copy on the PC, without mods.** If Kenshi is not in Steam's usual folder, change the first line (Steam: right-click Kenshi > Manage >
Browse local files). Paste into PowerShell:

```powershell
$kenshi = "C:\Program Files (x86)\Steam\steamapps\common\Kenshi"
robocopy $kenshi C:\KenshiPhone\Kenshi /E /XD "$kenshi\mods" "$kenshi\save" /XF "$kenshi\data\mods.cfg"
Get-ChildItem C:\KenshiPhone\Kenshi -Recurse -File -Force | Measure-Object Length -Sum | Format-List Count, Sum
```

Keep the last two numbers: `Count` is the number of files, `Sum` the bytes.

**Copy over the cable**, with [pymobiledevice3](https://github.com/doronz88/pymobiledevice3) run by [uv](https://docs.astral.sh/uv/):

1. Unlock the iPhone, tap Trust if it asks, and keep it unlocked during the copy.
2. In PowerShell, run `winget install --id=astral-sh.uv -e`, then close PowerShell and open it again.
3. Find the app's name on your phone, to which iloader adds your team's ID. It should print a name that starts with `com.tropicalhibi.meitou`:

   ```powershell
   $app = (uvx --managed-python pymobiledevice3@11.84.0 apps list --type User | Select-String 'com\.tropicalhibi\.meitou[\w.]*').Matches.Value | Select-Object -First 1
   $app
   ```

4. Copy, in the same window. It takes about 20 minutes and can look quiet. If it stops with an error, run the line again:

   ```powershell
   uvx --managed-python pymobiledevice3@11.84.0 apps push --documents $app C:\KenshiPhone\Kenshi /Documents
   ```

**Without the cable tool** (not tested): copy `C:\KenshiPhone\Kenshi` to a USB drive formatted as exFAT, connect it to the phone, and copy the `Kenshi`
folder into On My iPhone > Meitou with the Files app.

**Check it:** open the app and tap Check again. Its number of files and bytes must be `Count` and `Sum`. Then `C:\KenshiPhone` is no longer needed. Once
the game itself has run, the bytes can differ: it may change `settings.cfg` in the phone's copy.

## 3. Play with touch

To turn the camera, slide two fingers together over the world.

[![All touch buttons and finger moves, with what each one does](images/touch-controls.svg)](images/touch-controls.svg)

| Do this | For |
| --- | --- |
| Tap; double tap a portrait | Select or press a button; go to that character |
| Drag with one finger | Select several, move items and windows, scroll bars |
| Press for about half a second, then lift | Walk there, or open the order menu; then tap an order, or beside the menu to close it |
| Hold Right click (at the right) and tap | Quick order: attack, talk, open, trade |
| Stick (left) | Move the camera |
| Drag with two fingers | Turn the camera; with Magnify on, move the picture |
| Pinch over the world or a list | Zoom, or scroll the list |
| Hold Shift (left edge) and tap a character, or press for an order | Add to the selection; queue the order |
| Hold X, Ctrl or Alt (left edge) | With an order: attack on the way, pick someone up. Alt shows names |
| Cursor (at the right), then slide on the pad | Move a pointer to something small; tap the pad to click |
| Rest a finger on a button | Its description |

In a menu, Keyboard and Magnify move to the left edge and the other dark buttons are away.

For smoother motion, raise Settings > Display > Frame limit: 60 frames a second at first, 120 at most. Lower it, down to 30, if the phone gets hot.
Close the settings window before you close the app, or the change is lost.

To build, choose a building, tap where it goes, turn it with the two arrows at the left, and tap the building itself or Confirm.

## 4. Update without losing files

- **Deleting the app deletes the Kenshi files and your saves with it.** Install a newer build over the old one instead.
- Use the same Apple account. Another account makes a second, separate app without your files.

## 5. Keep your saves safe

- Leaving the app saves your game into the slot `autosave-left`. The game's own autosaves and your named saves are not touched.
- **All your games share that slot.** Before you start a new game, save the old one under a name, or leaving the new one writes over it.
- To copy your saves out, open the Files app, go to On My iPhone > Meitou > Meitou, hold the `save` folder and copy it, for example into iCloud Drive.
  To bring one back, copy its folder into that `save` folder while Meitou is closed.

## If something goes wrong

| What you see | What to do |
| --- | --- |
| "not here yet" or "wrong place" | The folder must be On My iPhone > Meitou > Kenshi, with `data` in it |
| "not complete" or "damaged" | Copy again; the panel names the files |
| The game stopped, or the app closed by itself | Close the app, open it again and send the logs |

With a report, send your iPhone and iOS version, what the panel says, and from On My iPhone > Meitou in the Files app: `meitou-ios.log`,
`kenshi-files.log` and `Logs/log.txt`. Report iPhone problems [here](https://github.com/TropicalHibi/meitou-ios/issues), not to the MeitouClient team,
which the Feedback button in the game writes to.
