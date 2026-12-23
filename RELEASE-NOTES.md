The biggest update to how the mod flies so far. Most of the work since 1.0.6 went into one thing: rebuilding how your aircraft gets to where you point. It took more than 20,000 automated test flights, a flight simulator built just for this, and a lot of flying by hand.

## New flight model

It is **on by default**.

- **Much quicker onto targets below you**, in about half the time. The old steering could work against itself there. The new one picks one direction to pull and rolls straight to it.
- **Less rocking**, above all on down-and-sideways turns and in tight dives.
- **Follows a climbing marker closely** instead of trailing behind it.
- **Steadier heavy aircraft.** The C-75 Mercator no longer swings its nose from side to side around the marker.
- **You have the last word.** Roll it upside down yourself and let go, and it stays that way until you aim well above the nose or far to the side.
- **One flight model for every plane.** It reads each aircraft's own limits and has no per-plane tuning. I flew it blind against the old steering, not knowing which was which, and picked the new one in 9 of 10 rounds.

**Prefer the old steering?** Press F1, open Flight, and turn off `New flight model`. It switches live, in the air. The old steering stays in the mod as a backup.

Helicopters and Fly Level are unchanged.

## Cleaned-up F1 menu

- Five clear groups: Mouse Aim, Flight, Camera, HUD and Diagnostics.
- Every setting has a short, plain description.
- Rarely needed settings sit under Advanced settings, and developer internals are folded away.
- Your saved settings carry over.

## Fixes

- Looking around with the right mouse button in third person works again on Nuclear Option 0.35.
- The mod lets go of the mouse cursor when you alt-tab out of the game.

## New extras

- **See what the flight model is doing.** Turn on `ShowDebugHud` (F1, Diagnostics) for a live status line, and rings around the nose where its behaviour changes.
- **Crash protection, experimental and off by default.** When you are about to fly into the ground, it rolls your wings level with it so you can pull straight away. It never pulls up for you. It can still get in the way of what you want to do, so it stays off until it is better. To try it: F1, Flight, `Crash protection`. Feedback is very welcome.
- **Usage stats, only if you say yes.** The main menu asks once whether the mod may count how it is used: minutes flown per aircraft, which flight model, changed mod settings, mod errors and versions, under a random ID. Never your name, Steam ID, servers or missions. Say no and nothing is ever sent. You can change your mind in F1, Mouse Aim, `Share usage stats`. The README lists every field, and the code is one short file, `UsageStats.cs`.

## Known issues

- A few aircraft can rock for a second or two after several quick changes of direction.
- Close to the ground, the new flight model may still roll over to dive at a target below you. Aim gently down there, or try crash protection.
- Helicopters can swing slowly from side to side in a very slow hover.

Requires BepInEx 5 and BepInEx.ConfigurationManager (F1). Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`. Full history: CHANGELOG.md.
