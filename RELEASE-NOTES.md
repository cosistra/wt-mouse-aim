**Works better alongside other mods**
- Free look no longer goes dead when another mod breaks our camera hook. The mouse goes back to the game, and `BepInEx/LogOutput.log` names the other mods on the same spot, so you know what to update.
- Tanks and boats from other mods are left alone. Mouse aim used to work against you there. It now steers only what can fly.
- Same key as another mod? The on/off and recording messages now say which one, so you know why it went off. You can change our keys in F1.

**For those who share usage stats**
- Swinging past the target after a turn is now counted. Before, most of it was missed. Nothing new is sent.

How the plane flies is unchanged.

Requires BepInEx 5 and BepInEx.ConfigurationManager (F1). Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`. Full history: CHANGELOG.md.
