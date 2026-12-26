# Known problems on the iPhone

This is an early test version of Meitou for the iPhone, based on Meitou v0.52.0. You can start, play, save and load a singleplayer game by touch, but expect rough edges. It has only been tested on one iPhone 18 Pro, in short sessions.

## Seen on the iPhone

- **It slows down when the phone gets hot.** In a busy town, Meitou's benchmark ran at 61 frames a second on a cool phone and 39 on a hot one. If the phone gets hot, lower Settings > Display > Frame limit, or take a break.
- **Short stops at the fastest game speed.** On a hot phone, 5x speed near a town caused stops of up to about a second. We don't know the cause yet. At 2x in that town there were none.
- **The graphics are basic.** The app starts on Potato, the lowest preset. That is the only one tested.
- **It uses a lot of memory.** Play has used up to 5 of the 6 GB that iOS allows. iOS can close an app that goes over the limit, so save often.
- **Odd shapes in Shark.** From one angle, a black shape and a white streak showed up in this swamp town.
- **The game runs on as soon as you come back to the app.** Pause before you leave if you're in danger.
- **At Christmas, a message can hide its own OK button** while the game is paused. Unpause to reach it.

## Doesn't work

- **Multiplayer and voice chat.** Neither is supported yet. An iPhone can't host a game, and joining one was never tried.
- **Some Display settings do nothing:** Frame generation and the HDR settings have no effect, and Use Metal upscaling turns itself off again.
- **Web links in the menus** do nothing. Only the Feedback button opens Safari, with a report for this project.

## Never tried

These may work or not. If you try one, tell us how it went.

- **Mods.** Ordinary Kenshi mods should work, but mods that contain their own code probably won't. Start without mods.
- **Other iPhones and iPads.** Older iPhones have less memory and may not be able to run the game.
- **Languages other than English.** The game uses the language set in the copy of Kenshi you put on the phone.
- **Long sessions and large bases.** The longest measured session was 12 minutes. Battery use has not been measured.
- **Saves from your PC.**
- **Higher graphics presets, and any Render resolution but the default**, which is half the screen's.

## Protect your saves

- **Deleting the app deletes your saves and the Kenshi files.** Always install a new version over the old one, with the same Apple account.
- **All your games share one slot for the save made when you leave the app.** Before you start a new game, save the old one under a name.
- **With a free Apple account, the app stops opening after 7 days.** This is Apple's rule. Don't delete the app: install it again over itself.

## Report a problem

Please report iPhone problems [on our page](https://github.com/TropicalHibi/meitou-ios/issues), not to the MeitouClient team. The [install guide](ios-install.md#if-something-goes-wrong) says which files to send.
