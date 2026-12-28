# Meitou on an iPhone: install guide

**This is an early version.** Singleplayer runs with touch controls, saves and the lowest graphics preset. In busy towns the game can stop for a moment
now and then, and the phone gets hot. Read the [known problems](ios-known-problems.md) first. What works so far is on the
[progress page](https://github.com/TropicalHibi/meitou-ios/issues/18).

## What you need

- An iPhone with iOS 27 or later. Only the iPhone 18 Pro is tested. Others with 12 GB of memory probably work, those with 8 GB may not, and those with
  less most likely won't: see [supported devices](ios-known-problems.md#which-iphones-work).
- About 14 GB free on the iPhone: Kenshi takes 12.3 GB, and the app and your saves need some too.
- A Windows PC with [iTunes](https://apps.microsoft.com/detail/9pb2mz1zmb1s), which iloader needs to reach the iPhone, and a cable.
  The PC needs about 14 GB free for a clean copy of Kenshi.
- Your own copy of Kenshi. The app brings no game files.
- The app: on the PC, open the [releases page](https://github.com/TropicalHibi/meitou-ios/releases) and download the file ending in `.ipa` under Assets.
- [iloader 2.4.5](https://github.com/nab138/iloader/releases/tag/v2.4.5), the free program that puts the app on the iPhone. The app was tested with this
  version. Newer ones should work too, but whether they give the app enough memory is not tested yet. Get iloader only from that GitHub page: its maker
  [warns](https://github.com/nab138/iloader) against other download sites.
- An Apple account; a free one is enough.

## 1. Install the app

1. On the PC, install iTunes and open it once. Then install iloader: under Assets on its page, take the Windows installer (`.exe`).
2. Connect the iPhone to the PC, unlock it and tap Trust if it asks. Open iloader.
3. Sign in with your Apple account, select the iPhone, choose Import IPA and pick the `.ipa` file.
4. If the sign-in fails, for example with error -29004: iloader signs in through a so-called anisette server, and these are down at times. In iloader's
   settings, choose another anisette server from the list, then Reset Anisette State, and sign in again. "SideStore (.io)" worked for us, but was down on
   December 28, 2026. Others are "iloader", "StikStore" and "Jkcoxson (Mac)"; the names can differ between versions. If none works, try again later.
   With error -20970, use iloader 2.4.8 or later, which [fixes it](https://github.com/nab138/iloader/releases/tag/v2.4.8).
5. Turn on Developer Mode on the iPhone, or the app does not open: Settings > Privacy & Security > Developer Mode, Restart, then after the
   restart Enable and your passcode ([Apple](https://developer.apple.com/documentation/xcode/enabling-developer-mode-on-a-device)). The switch is there only once a computer has
   connected to the phone for this.
6. Open Meitou. If iOS says that the developer is not trusted, see [below](#if-something-goes-wrong). You should see a dark screen with planets, and
   "Kenshi's files are not here yet". If yellow text says that iOS gives too little memory, solve that first ([below](#if-something-goes-wrong)).

**With a free Apple account the app stops opening after 7 days** ([Apple](https://developer.apple.com/support/compare-memberships/)). Install the same
file again over it with the same account. Your Kenshi files and saves should stay: they did whenever the app was installed again before the 7 days were over,
afterwards it was not tried yet. Do it a day early, and [copy out your saves](#5-keep-your-saves-safe) now and then. A free account also allows only 3 such
apps on a phone at a time.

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

On the start screen, tap New game, or Main menu for everything else. Loading takes about a minute. Later, Continue loads your newest save.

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
| Tap the arrow at the bottom of a side bar | Fold the bar away; tap the arrow again to bring it back |
| Rest a finger on a button | Its description |

In a menu, Keyboard and Magnify move to the left edge and the other dark buttons are away.

For smoother motion, raise Settings > Display > Frame limit: 60 frames a second at first, 120 at most. Lower it, down to 30, if the phone gets hot.
Close the settings window before you close the app, or the change is lost.

Kenshi's tutorial hints are off at first. To see them, turn on Settings > Gameplay > Tutorials.

To build, choose a building, tap where it goes, turn it with the two arrows at the left, and tap the building itself or Confirm.

To see how fast your iPhone is, close the app, open it again and tap Benchmark on the start screen. Afterwards, Share result opens a form on GitHub with the
numbers filled in. If the app closes during the run, open it again: it offers to share that too.

## 4. Update without losing files

- **Deleting the app deletes the Kenshi files and your saves with it.** Install a newer build over the old one instead.
- Use the same Apple account. Another account makes a second, separate app without your files.

## 5. Keep your saves safe

- Leaving the app, locking the phone or opening Control Center pauses your game. Unpause it yourself when you are back.
- Leaving the app saves your game into the slot `autosave-left`. The game's own autosaves and your named saves are not touched.
- **All your games share that slot.** Before you start a new game, save the old one under a name, or leaving the new one writes over it.
- To copy your saves out, open the Files app, go to On My iPhone > Meitou > Meitou, hold the `save` folder and copy it, for example into iCloud Drive.
  To bring one back, copy its folder into that `save` folder while Meitou is closed.

## If something goes wrong

What is known not to work yet is in [known problems](ios-known-problems.md).

| What you see | What to do |
| --- | --- |
| "not here yet" or "wrong place" | The folder must be On My iPhone > Meitou > Kenshi, with `data` in it |
| "not complete" or "damaged" | Copy again; the panel names the files |
| iOS says the developer is not trusted | Settings > General > VPN & Device Management: tap your Apple account, then Trust or Allow & Restart ([Apple](https://support.apple.com/118254)) |
| The app does not open any more, a week after you installed it | Install it again over the old one (section 1); don't delete it |
| The start screen says iOS gives too little memory | Install it again over the old one, with the same Apple account and iloader 2.4.5. If you used 2.4.5 already, try the newest one. If the text stays, see [which iPhones work](ios-known-problems.md#which-iphones-work) |
| The game stopped, or the app closed by itself | Close the app, open it again and send the logs |

**To report a problem,** tap Feedback in the game. It opens a [form on GitHub](https://github.com/TropicalHibi/meitou-ios/issues/new?template=bug.yml) with
the app's version, your iPhone and your iOS version filled in; you need a GitHub account, and the report is public. Attach `Logs/log.txt` from On My
iPhone > Meitou in the Files app, and if the panel shows an error, `meitou-ios.log` and `kenshi-files.log` too. Please don't report iPhone problems to
the MeitouClient team.
