# WT Mouse Aim — Nuclear Option

A War Thunder–style **mouse-aim** mod for [Nuclear Option](https://store.steampowered.com/app/2168680/Nuclear_Option/),
built as a BepInEx 5 / HarmonyX plugin.

You point a **world-locked aim marker** where you want the nose to go. A thin "instructor"
flies the aircraft onto that vector — it rolls the lift vector onto the marker, pulls up into
it, and levels out as the nose arrives. You stop flying the airframe and start flying the
*reticle*, the way you do in War Thunder's mouse-aim. The game's own fly-by-wire still governs
the flight envelope (stall, G, AoA, auto-trim), so the mod is a layer on top, not a replacement.

Works in both **cockpit** and **3rd-person** views, and on **every airframe** — fixed-wing
jets, helicopters, and VTOLs all fly off the same reticle.

---

## See it in action

**Cockpit gunnery** — point the reticle at a target and the instructor flies the guns onto it.

https://github.com/user-attachments/assets/e1ec4f22-4545-4636-aac7-f4b432983ea4

**Third-person gunnery** — the same point-and-shoot, now with the WT-style chase camera tracking the aim.

https://github.com/user-attachments/assets/445cf942-f47b-4fd4-85a4-887fec76c296

**Third-person combat** — maneuvering and firing in 3rd-person; the camera leads with the marker through the turns.

https://github.com/user-attachments/assets/9d779c48-f08e-4a09-bcf5-a8cdd02b59cd

> **Recommended with this mod:** [Third Person HUD - Standalone](https://github.com/HillMangYo/NuclearOption-Third-Person-HUD-Standalone) by HillMangYo and
> George Pied (yessidor), also in NOMM. The game hides its flight HUD in 3rd person; this mod shows it there too, and the two work well together.

**Target marking + missiles** — designating targets and sending missiles while the aim layer keeps the nose where you point.

https://github.com/user-attachments/assets/78deb5d6-fac2-4617-9171-f3c5fb8ce341

**Fly Level (F7)** — hands-off level flight holding heading and the velocity vector on the horizon, free-look panning around as the plane skims the water.

https://github.com/user-attachments/assets/00afefa5-f5c9-479c-9c92-4d6c2e1452b7

---

## What it does

- **Point-and-chase aiming.** Move the mouse to place a marker; the plane chases its nose onto
  it. It's a "turn once and arrive" follow-point, not a rate joystick — the marker stays put in
  the world until you move it, and the aircraft settles onto it.
- **Roll-then-pull turn law.** For anything but tiny corrections it banks first to put the lift
  vector on the target, *then* pulls — the efficient turn — instead of mushing across the wrong
  plane. No negative-G bunting.
- **Fine capture that actually centres.** A small integrator defeats the fly-by-wire's
  rate-command residual so the nose lands *on* the marker instead of parking a degree short.
- **Manual override — "my controls / your controls".** Touch the stick, keyboard, or rudder and the
  instructor hands you the plane: *any* input switches the whole instructor **off on every axis** so you
  fly it directly. What happens on release depends on what you were doing, WT-style:
  - **Aiming** (marker live under your mouse): your input is a *correction* — roll adjustments, a full
    elevator pull — and it **never moves your aim marker**. Let go and the instructor resumes flying
    toward the target you kept aimed (immediately by default; `ManualHandoffAimTime` adds a hands-off
    pause).
  - **Free-looking** (RMB / Free Look held): your input is *steering* — the marker is dragged onto the
    nose, and after release (`ManualHandoffTime`, 1 s after your last input) the instructor re-engages
    holding the new heading instead of pulling back to the old aim point.

  Set `ManualHandoffTime` to 0 for the classic **per-axis** blend instead (you own only the axis you
  touch; the mouse keeps aiming the rest).
- **Right-mouse free-look.** Hold RMB to freeze the reticle and look around (the plane keeps
  flying to the frozen point), then the view eases back when you let go.
- **Camera follow.** The cockpit view leans toward the marker; the 3rd-person orbit camera sits
  WT-style behind-and-above and tracks the aim, with pole-stable horizon leveling through loops.
- **Fly Level toggle (F7).** Locks the current heading and holds true level flight (velocity
  vector on the horizon, AoA-corrected) until you nudge the stick or toggle off.
- **Every airframe.** Fixed-wing, helicopters, and hover-VTOLs all fly off the same chase law
  (rotorcraft steer their cyclic + tail rotor; collective stays on your throttle). Helicopters can
  be opted out via the `ControlRotorcraft` setting if you prefer them on stock controls.
- **Aim display.** An aim circle in your own size and colour, a line to it from the nose, a small plane symbol that shows your bank,
  and an arrow at the screen edge when the circle is out of view. The circle is dashed while free-look has it frozen.
- **Zoom-aware aiming.** The mouse slows down as you zoom in, so fine corrections stay fine.
- **Select what you aim at.** The game's target reticle sits on the aim circle, so the select key takes the target you point at. While you
  hold free-look it stays where it is on your screen, so you select what you look at.
- **Turrets follow the aim.** In 3rd-person, every turret of the selected weapon points at the circle, with a dot where each one
  is aiming (green on target). In the cockpit they follow your view, as in the stock game.
- **Brake key in the air.** Hold the game's brake key to cut the throttle and open the airbrakes; let go and your throttle comes back.
  The Cricket and the Medusa have no airbrakes, so there it only cuts the throttle. F1 can turn it off (`BrakeKeyAirbrake`) or make it
  leave the engine running (`AirbrakeOnly`; other players then do not see the airbrakes open).
- **Recentre key (F1).** A key of your choice puts the circle back on the nose (`RecentreKey`, no key by default).
- **One-key master toggle (F10).** Flip the whole mod on/off in flight without opening the menu —
  a brief on-screen toast confirms the change, and tells you when another mod uses the same key.
- **Gets along with other mods.** If another mod breaks one of its hooks, only that feature goes back to the game. Tanks and
  boats from other mods are left alone: mouse aim steers only what can fly.
- **Clean HUD by default.** Out of the box you see just the reticle, the nose symbol, the line between them, and the
  Fly Level banner. The diagnostic readouts (status, live stick command, anomaly/phase) are hidden
  behind `ShowDebugHud` for tuning.
- **Live tuning (F1).** About 20 player settings (mouse, flight, camera, HUD), plus more under
  "Advanced settings". Each one has a plain one-line description, and the defaults work out of the box.

## How it works (under the hood)

The mouse drives a **world-space aim direction** via raw Win32 mouse input (so big sweeps
aren't clamped by the screen edge), clamped to a cone around the nose. Each physics tick the
mod hooks `PilotPlayerState.PlayerAxisControls` and writes stick commands from a small control
law: a bank-angle servo proportional to heading error, a gated pitch pull (the "roll-then-pull"
coordination), rate damping to kill wobble, and a leaky integrator for the final few degrees.
Because Nuclear Option's FBW reads pitch/yaw as a commanded **angular rate**, the law is tuned
around that rather than fighting it. Camera patches on the cockpit and orbit camera states make
the view follow the same marker. It's deliberately a *thin* instructor — the game still owns the
flight model.

> 📐 **[ARCHITECTURE.md](ARCHITECTURE.md) — the full system diagram.** An at-a-glance map of every
> subsystem with the mod / game / platform boundary drawn explicitly, then zoom-ins on the frame
> timeline, the aim rig, the control-law pipeline, the camera patches, and the telemetry loop.
> Start there if you want to understand or change how any of this works.

---

## What the mod counts

**Nothing, unless you say yes.** The main menu asks once, and No is a fine answer: the mod works the same. The stats show where the
mod fails, on which aircraft, and whether a fix helped, so that things get fixed even if nobody reports them.

It is one question, Yes or No, with two ticks for what a Yes includes: **more detail** and **flight samples**. Both start ticked; untick what you do
not want to send. All three are switches in F1 → Mouse Aim, too.

**1. Usage stats.** This is all of it. The fields marked * are the *more detail* tick:

| field | what it is | example |
|---|---|---|
| `modVersion`, `gameVersion` | the version numbers you run | `1.3.0`, `0.35.4` |
| `flightModel` | the new or the old flight model | `new` |
| `minutesFlown` | minutes the mod flew, per aircraft type, including aircraft from other mods | `Fighter1: 42` |
| `minutesOff` * | minutes you flew with the mod switched off | `12.5` |
| `changedSettings` | this mod's switches and numbers that are not at their default, rounded | `Aim/MouseSensitivity: 0.45` |
| `problems` | how often the mod wobbled, had an error or could not read an aircraft, by kind | `over-roll: 2` |
| `warnings` * | the wobbles again, per aircraft type; none once the plane has lost a part | `COIN: over-roll 2` |
| `turns` * | per aircraft type: how many turns onto the aim circle, how many swung past it, and the typical size and time | `Fighter1: 80 turns, 6 past, 45 degrees, 2.1 s` |
| `aircraftLimits` * | what the mod read from each aircraft type: its corner speed, g and angle-of-attack limits | `cornerSpeed=175 gLimit=9` |
| `system` * | the kind of system the game runs on | `Windows`, `Wine`, `Linux` |
| `mods` * | the IDs of your other BepInEx mods, because some change what the aircraft are | `com.example.tanks` |
| `cleanExit` | whether the game closed normally | `true` |

With *more detail*, the first mod error of a session is also sent right away as `error`: its kind, never its text, with the aircraft type and the
versions, system and mods from above.

If you said yes before 1.3.0, you only send what you agreed to then, without *more detail*, until you say yes to it.

**2. Flight samples.** Only with a Yes and its tick. When the plane wobbles, swings past the aim circle or cannot reach it, when you switch the
mod off in flight, or when you press the **that felt wrong** key (F9), the 15 seconds before and the 5 seconds after are kept, at most ten times per
session. A sample is a small table: stick, aim, bank, turn rates, speed, height, throttle, g, angle of attack, sideways slip, engine nozzle angle, weight and
frame rate, 20 times a second, with the aircraft type, the reason, and your versions and changed settings. With it, your exact wobble can be flown again and fixed. Directions count from where the nose
pointed at the start of the sample. It has no position, no compass heading, no clock time, no mission, and nothing about anyone else.

If you said yes to samples before 1.4.5, you only send what you agreed to then, until you say yes to the longer list: at most three per session, for wobbles,
F10 and F9 only, and without slip, nozzle angle, weight and frame rate. The menu asks once.

- **A random ID** comes with it, so that one player is not counted as many. It is made when you say yes and is linked to nothing else.
- **Never sent:** your name, Steam ID, servers, missions, chat, key bindings, files, F8 recordings, or where and when you fly.
- **When:** once per game start, about the session before; once right after you say yes; and at the first error of a session.
- **Turn it off:** F1 → Mouse Aim → `Share more detail` or `Share flight samples` for one of them, `Share usage stats` for everything. The last also deletes the ID
  from your computer. To have what was already sent deleted, open an issue with the ID from `BepInEx/config/wtmouseaim-usage-id.txt`
  before you turn it off.
- **Where it goes:** [PostHog](https://posthog.com/docs/privacy), in its EU region, kept for one year. It is set to discard IP
  addresses. Only the mod's author can read it. Totals over all players may be published ([USAGE-TALLY.md](USAGE-TALLY.md)).
- **What we promise about it:** [PRIVACY.md](PRIVACY.md).
- **Check it yourself:** every message is written to `BepInEx/LogOutput.log` as `[usage] sending ...`, followed by `delivered` or `not delivered`, and all of the code is in
  [`UsageStats.cs`](UsageStats.cs).

---

## Known limitations

Measured, not guessed — from the automated flight corpus (see `debugtests/`).

- **Rotorcraft in a low-speed hover are the weakest case.** Every airframe flies off the reticle, but
  in a near-zero-speed hover the yaw channel can fall into a slow side-to-side oscillation on some
  helicopters. Forward flight is unaffected. Being worked on; if you fly helos mostly in the hover,
  expect it to feel less settled than a jet does.
- **Very high speed, very small corrections** can leave a fraction of a degree of standing aim error
  rather than settling dead on. It is small enough to be a gunnery nicety, not a handling problem.

Neither is a safety or stability issue — the game's own fly-by-wire still governs the envelope
underneath the mod.

---

## Install

### Option A — via NOMM (recommended, easiest)

[**NOMM** (Nuclear Option Mod Manager)](https://github.com/Combat787/NOMM) installs and updates
this mod for you, including BepInEx and the ConfigurationManager dependency.

1. Download and run [NOMM](https://github.com/Combat787/NOMM/releases/latest).
2. Point it at your Nuclear Option install if it doesn't auto-detect it.
3. Search for **WT Mouse Aim**, click install. Done — NOMM handles BepInEx and dependencies.

NOMM sources its mod list from the community [**NOMNOM**](https://github.com/KopterBuzz/NOMNOM)
registry, where this mod is listed.

### Option B — manual

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (the **Mono x64** build) into
   your Nuclear Option folder and run the game once so it generates its folders.
2. Drop `NuclearOption-MouseAim.dll` (from the
   [latest release](https://github.com/cosistra/wt-mouse-aim/releases/latest)) into
   `<game>\BepInEx\plugins\WTMouseAim\`.
3. *(Recommended)* Install the BepInEx
   [**ConfigurationManager**](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases)
   plugin to tune everything live with **F1**.

First launch writes the config to `<game>\BepInEx\config\com.no.wtmouseaim.cfg`.

---

## Controls

| Input | Action |
|---|---|
| **Mouse** | Move the aim marker — the plane flies its nose onto it |
| **Stick / keyboard / pedals** | Per-axis manual override (take any axis instantly; release to hand it back) |
| **Right Mouse (hold)** | Freeze the marker and free-look the camera (War Thunder style) |
| **F7** | Toggle **Fly Level** — hold wings-level, velocity vector on the horizon |
| **F8** | Start and stop a flight recording. It begins 15 seconds before you press the key, and is saved as `mouseaim-rec-*.csv` in the `BepInEx` folder, for a bug report |
| **F9** | **That felt wrong**: sends the last 15 seconds to the author at the next game start, if you share [flight samples](#what-the-mod-counts) |
| **F10** | Toggle the whole mod **ON/OFF** (master switch). It is remembered between game starts |
| **F1** | Open the live config (requires ConfigurationManager) |

## Tuning

Everything is live-tunable via F1, in five groups: **Mouse Aim** (on/off, sensitivity, smoothing,
free look), **Flight** (responsiveness, helicopters, Fly Level, stick takeover), **Camera**, **HUD**
(overlay, G-LOC grey-out) and **Diagnostics** (logs and the recorder, under "Advanced settings").
A sixth group, **Developer internals**, also sits under "Advanced settings". It holds the control law's
tuned gains and test switches. Leave it alone; the reset button restores it if you changed something.
The `.cfg` file keeps its old section names, so updating never resets your settings. If a
command ever misbehaves, the mod writes a single compact `[anomaly]` line to the BepInEx log —
handy for bug reports.

---

## Build from source

Requires the .NET SDK. No paths to edit — the build finds your install automatically via Steam:

```
dotnet build NuclearOption-MouseAim.csproj -c Release
```

If auto-discovery can't find the game, set `NUCLEAR_OPTION_PATH=<folder with NuclearOption.exe>`
or build with `/p:GamePath="<folder with NuclearOption.exe>"`.

Then copy `bin\Release\NuclearOption-MouseAim.dll` into `<game>\BepInEx\plugins\WTMouseAim\`.

Contributors: [`CLAUDE.md`](CLAUDE.md) is the dev guide (layout, debugging, conventions) and
[`ARCHITECTURE.md`](ARCHITECTURE.md) is the system diagram — read the diagram before your first change.

Maintainers: [`release.ps1`](release.ps1) builds, tags, and publishes a GitHub release in one step.

## Requirements

- Nuclear Option
- BepInEx 5 (Mono x64)
- *(optional)* BepInEx.ConfigurationManager — for live F1 tuning

## License

MIT — see [LICENSE](LICENSE). Game code is **not** included or redistributed.
