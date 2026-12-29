# Known problems on the iPhone

This is an early test version of Meitou for the iPhone, based on Meitou v0.57.0. You can start, play, save and load a singleplayer game by touch, but expect rough edges. It has only been tested on one iPhone 18 Pro.

## Which iPhones work

The app is made for the iPhone 18 Pro and needs iOS 27. The rest is an estimate: the game uses 4.5 to 5.2 GB of memory, and iOS closes apps that use too much.

| iPhone | Memory | Will it work? |
| --- | --- | --- |
| 18 Pro | 12 GB | Yes, tested |
| 18 Pro Max, 17 Pro, 17 Pro Max, Air | 12 GB | Probably. The 17 series and the Air may be slower or get hotter |
| 17, 17e, all 16 models, 15 Pro, 15 Pro Max | 8 GB | Uncertain. It may close while loading or in busy towns |
| 15, 15 Plus and everything older | 6 GB or less | Most likely not |

If you try another iPhone, please [tell us how it runs](https://github.com/TropicalHibi/meitou-ios/issues), even if it works well.

### Tested on

| iPhone | iOS | App | What worked | Preset | Benchmark |
| --- | --- | --- | --- | --- | --- |
| 18 Pro | 27.3.1 | Test build of December 26, 2026, on Meitou v0.50.0 | New game, touch controls, saving, loading, frame limit up to 120 | Potato | 59 frames a second on average, longest stop 0.20 s, up to 4.7 of 6 GB |
| 18 Pro | 27.3.1 | Test build of December 27, 2026, on Meitou v0.52.0 | An hour of play by itself, with large fights, without a crash | Potato | Not measured |
| 18 Pro | 27.3.1 | First release, meitou-0.52.0-iOS-0.1 | Touch controls, saving, loading, folding side bars, pause when you leave the app | Potato | Not measured yet |

To add yours, tap Benchmark on the app's start screen, then Share result. The benchmark always draws 1920x1080 pixels, so your own game can run faster or slower.

## Seen on the iPhone

- **It can slow down in a long session with many fights.** In a test that played by itself for an hour in a busy town, on the charger, it ran at 58 to 59 frames a second for 20 minutes. Then large enemy squads kept coming, and it fell to 39. Most of the slowdown stayed between the fights. By then many bodies and much blood lay on the ground and the phone was hot; which of these slowed it is not known.
- **The phone gets hot.** In that test the battery reached 49 °C. Lower Settings > Display > Frame limit, or take a break.
- **Short stops at the fastest game speed.** On a hot phone, 5x speed near a town caused stops of up to 1.3 seconds. We don't know the cause yet. At 2x in that town there were none.
- **The graphics are basic.** The app starts on Potato, the lowest preset. That is the only one tested.
- **It uses a lot of memory.** Play has used up to 5.2 GB. iOS allowed 8 GB, but only 6 GB while a phone call covered the game. iOS can close an app that goes over the limit, so save often.
- **Odd shapes in Shark.** From one angle, a black shape and a white streak showed up in this swamp town.
- **Leaving the app on a loading screen doesn't pause the game.** At any other time in a game it does: tap Pause when you come back.
- **At Christmas, other notes can cover the OK button of the Christmas message** while the game is paused. Unpause to reach it.

## Doesn't work

- **Moving the touch buttons.** They stay in fixed places for now. An editor to move and resize them comes in a later version.
- **Use Metal upscaling (MetalFX)** in Settings > Display. It is greyed out, because it does nothing on the iPhone yet.
- **Rewinding live play.** Instant replay, in Settings > Advanced, is off at first, because it takes memory and work all the time. You can turn it on.
- **Multiplayer and voice chat.** Neither is supported yet. An iPhone can't host a game, and joining one was never tried.

## Never tried

These may work or not. If you try one, tell us how it went.

- **Mods.** Ordinary Kenshi mods should work, but mods that contain their own code probably won't. Start without mods.
- **Other iPhones and iPads.** See [Which iPhones work](#which-iphones-work).
- **Replays.** The new Replays window is made for a PC, so its text and buttons are small on the phone. Its Open folder button only shows a message, because the app can't open a folder.
- **Languages other than English.** The game uses the language set in the copy of Kenshi you put on the phone.
- **Long sessions by hand, and large bases.** An hour of play by itself had no crash. How long the battery lasts has not been measured.
- **Saves from your PC.**
- **Higher graphics presets, and any Render resolution but the default**, which is half the screen's.

## Protect your saves

- **Deleting the app deletes your saves and the Kenshi files.** Always install a new version over the old one, with the same Apple account.
- **All your games share one slot for the save made when you leave the app.** Before you start a new game, save the old one under a name.
- **With a free Apple account, the app stops opening after 7 days.** This is Apple's rule. Don't delete the app: install it again over itself, best a day early. Doing it after the 7 days was not tried yet.

## Report a problem

Please report iPhone problems [on our page](https://github.com/TropicalHibi/meitou-ios/issues), not to the MeitouClient team. The [install guide](ios-install.md#if-something-goes-wrong) says which files to send.
