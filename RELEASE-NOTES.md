## New flight model

The mod now flies your aircraft to the marker in a new way, and it is **on by default**.

- **Much quicker onto targets below you.** The old steering could work against itself there; the new one picks one direction to pull and rolls straight to it.
- **Less rocking**, above all on down-and-sideways turns and in tight dives.
- **Follows a climbing marker closely** instead of trailing behind it.
- **Crash protection.** When you are about to fly into the ground or a hill, it rolls your wings level with the ground, tilted if it is a slope, so you can pull straight away from it. Pulling up is still your job, and if you steer around a building or a hill it lets you. Ordinary low flying is left alone. It is on by default: F1, Flight has a switch, and a margin that sets how early it steps in.
- **You have the last word.** Roll it upside down yourself and let go, and it stays that way until you aim well above the nose or far to the side.
- **Tuned with thousands of automated test flights** on ten fixed-wing aircraft, then flown blind against the old steering by a human, who preferred it in 9 of 10 pairs.

**Prefer the old steering?** Press F1, open Flight, and turn off `New flight model`. It switches live, in the air. The old steering stays in the mod as a backup.

Helicopters and Fly Level are unchanged.

## Also in this release

- Fixed: looking around with the right mouse button in third person did not work on Nuclear Option 0.35.
- The mod lets go of the mouse cursor when you alt-tab out of the game.
- A tidier F1 menu, with a plain description for every setting.
- `ShowDebugHud` (F1, Diagnostics) now shows what the flight model is doing, with rings around the nose where its behaviour changes.

## New: usage stats, only if you say yes

The main menu asks once whether the mod may count how it is used: minutes flown per aircraft, which flight model, changed mod settings, mod errors and versions, under a random ID. Never your name, Steam ID, servers or missions. Say no and nothing is ever sent. You can change your mind in F1, Mouse Aim, `Share usage stats`. The README lists every field, and the code is one short file, `UsageStats.cs`.

## Known issues

- A few aircraft can rock for a second or two after several quick changes of direction.
- Helicopters can swing slowly from side to side in a very slow hover.

Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`.
