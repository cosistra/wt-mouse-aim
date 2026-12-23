A small follow-up to 1.1.0, all about looking around in the cockpit.

- **Fixed: the cockpit camera no longer jumps when you hold the right mouse button.** The view stays where it is and looks around from there. Thanks to oguzdeler for finding the cause.
- **Looking around in the cockpit is now as fast as steering.** Both use `MouseSensitivity` and `MouseSmoothing` (F1, Mouse Aim), as third person already did. Turn off `CameraFollow` if you want the game's own view sensitivity back.
- The mod's own warning count no longer mistakes you moving the marker for the plane overshooting. This also makes the optional usage stats more honest.

**New here since 1.0.6?** The big changes, a new flight model and a cleaned-up F1 menu, are in the 1.1.0 notes: https://github.com/cosistra/wt-mouse-aim/releases/tag/v1.1.0

Requires BepInEx 5 and BepInEx.ConfigurationManager (F1). Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`. Full history: CHANGELOG.md.
