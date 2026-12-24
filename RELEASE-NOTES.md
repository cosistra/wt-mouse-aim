The aim display gets an overhaul, turrets listen to you in third person, and two old annoyances are gone.

**Fixed**
- **The aim circle no longer drifts by itself.** On some PCs it kept sliding to one side with the mouse untouched. Thanks to DamnGermanKraut for the video that showed why.
- **If a game update ever breaks the mod, you keep your controls.** The mod now steps aside after an error, tells you, and gives you the stock controls back. Before, the keys could go dead.

**New**
- **Aim circle in your size and colour** (F1, HUD). It also grows with your screen resolution, and is dashed while free-look has it frozen.
- **An arrow at the screen edge** when the circle is out of view, a **line** from the nose to the circle, and a small **plane symbol** that shows your bank. The line and the symbol can be switched off.
- **Slower mouse when zoomed in**, for finer gunnery. On by default.
- **Targets are selected at the aim circle.** The game's target reticle now sits on it, instead of at the screen centre. When the circle is out of view, the reticle is at the centre. On by default.
- **Turrets follow the aim circle in third person**, all of them on the selected weapon, with a dot where each one points. In the cockpit they follow your view, as before.
- **Brake key opens the airbrakes in the air.** Hold it and the throttle is cut and the airbrakes open; let go and your throttle comes back. The Cricket and the Medusa have no airbrakes, so there it only cuts the throttle. On by default. A second switch, Airbrakes without cutting the engine, leaves the engine running (off by default; other players then do not see the airbrakes open). Both are in F1, Flight.
- **Recentre key** to put the circle back on the nose. Pick a key in F1, Mouse Aim.

How the plane flies is unchanged.

Requires BepInEx 5 and BepInEx.ConfigurationManager (F1). Something feels wrong? Open an issue on GitHub with the aircraft, what you were doing, and your `BepInEx/LogOutput.log`. Full history: CHANGELOG.md.
