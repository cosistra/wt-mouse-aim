**Fixed**
- **Mouse aim now also works on systems where a Windows library is missing.** The usage stats showed a player whose mouse did nothing at all. The mod now falls back to the mouse input of the game engine there.
- **An error in the mouse code gives you the stock controls back**, with a message, as it already did for the flight controls.
- **A game update that breaks one part of the mod no longer takes the other parts down with it.**

**Usage stats (only if you said yes)**
- They send less now: only the number of the game version, and rounded settings. The full version text could contain codes and names of other mods.
- They now also count when the mod cannot read an aircraft, or when a part of it fails to load.
- Why we ask, and what we promise: https://github.com/cosistra/wt-mouse-aim/blob/main/PRIVACY.md

How the plane flies is unchanged.

Requires BepInEx 5 and BepInEx.ConfigurationManager (F1). Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`. Full history: CHANGELOG.md.
