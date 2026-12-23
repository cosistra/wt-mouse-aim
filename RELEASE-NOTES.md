## New flight model

The mod now flies your aircraft to the marker in a new way, and it is **on by default**.

- **Much quicker onto targets below you.** The old steering could work against itself there; the new one picks one direction to pull and rolls straight to it.
- **Less rocking**, above all on down-and-sideways turns and in tight dives.
- **Follows a climbing marker closely** instead of trailing behind it.
- **Tuned with thousands of automated test flights** on ten fixed-wing aircraft, then flown blind against the old steering by a human, who preferred it in 9 of 10 pairs.

**Prefer the old steering?** Press F1, open Flight, and turn off `New flight model`. It switches live, in the air. The old steering stays in the mod as a backup.

Helicopters and Fly Level are unchanged.

## Also in this release

- Fixed: looking around with the right mouse button in third person did not work on Nuclear Option 0.35.
- The mod lets go of the mouse cursor when you alt-tab out of the game.
- A tidier F1 menu, with a plain description for every setting.
- `ShowDebugHud` (F1, Diagnostics) now shows what the flight model is doing, with rings around the nose where its behaviour changes.

## New: an anonymous usage count

The mod now counts how many people fly with it, so I know it is worth keeping up. Once per game start it sends the mod version, which flight model is on, and the aircraft types you fly. **No name, no ID, no server, no IP address kept.**

- The first time you fly, a notice tells you, and nothing is sent until your next game start.
- To turn it off: F1, Mouse Aim, `Anonymous usage count`.
- Everything it sends is listed in the README, and the code is one short file, `UsageStats.cs`.

## Known issues

- The A-19 can rock for a second or two after several quick changes of direction.
- Helicopters can swing slowly from side to side in a very slow hover.

Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`.
