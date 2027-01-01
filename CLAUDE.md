# Dev notes: WT Mouse Aim

A War Thunder-style mouse-aim mod for *Nuclear Option* (BepInEx 5 / HarmonyX). The player points a world-locked marker, a thin "instructor" flies the
aircraft onto it, and the game's own fly-by-wire still limits the aircraft. Players read [README.md](README.md). **This file is the map for a coding agent**:
where things are, how to build and test, and the rules. It is loaded at every start, so it stays short; the reasons live where the table below points.

## READ A SLICE, NOT A FILE
Read the top of a doc, then grep for the section or ID you need. Never read a large one end to end.

| doc | what it is the authority on | how to read it |
|---|---|---|
| [`ARCHITECTURE.md`](ARCHITECTURE.md) (240 KB) | how the system works and why | index at top, then one `L1.x` section |
| [`LAW-LEDGER.md`](LAW-LEDGER.md) | **what we may believe** about the flight models, one line per finding | whole, or grep an ID (`` `L16` ``) |
| [`LAW-CHARACTERIZATION.md`](LAW-CHARACTERIZATION.md) | rules for a batch (§6), the numbered backlog (§7) | whole |
| [`GENERALITY-REVIEW.md`](GENERALITY-REVIEW.md) | where the code still breaks the one-law rule | whole |
| [`pipeline/README.md`](pipeline/README.md) + `queue.json` | how batches are proposed, approved, flown and judged; every batch's verdict | README whole; grep the queue |
| [`cards/README.md`](cards/README.md) | the test cards: fields, rules, launch | before adding or flying a card |
| [`AIRFRAMES.md`](AIRFRAMES.md) | the 16 jsonKeys with speeds, g limits, mass, and six traps | before an `airframe` list or a `startSpeed` |
| [`debugtests/TOOLS.md`](debugtests/TOOLS.md) (54 KB) | every offline tool | its table, then one section |
| [`debugtests/CAPTURES-DB.md`](debugtests/CAPTURES-DB.md) | the flight database: tables, traps, queries | before any SQL |
| [`CHANGELOG.md`](CHANGELOG.md) (330 KB) | what shipped when | grep only |

**Do not build on a finding the ledger does not mark E**, and read its "Before you quote a number".

## Setup, build, test
`<game>` is the Nuclear Option folder; the build finds it through Steam (`build/locate-game.ps1`) and fetches the BepInEx references itself. Override with the
environment variable `NUCLEAR_OPTION_PATH` or `/p:GamePath=`. Needs the .NET 8 SDK. To run the mod, `<game>` needs [BepInEx 5 Mono x64](https://github.com/BepInEx/BepInEx/releases).

```
dotnet build NuclearOption-MouseAim.csproj -c Release                    # PUBLIC build: 0 errors (MSB3277 and CS0618 warnings are harmless)
dotnet build NuclearOption-MouseAim.csproj -c Release -p:Harness=true    # OUR build: + drones, cards, sandbox, self-test
cp bin/Release/NuclearOption-MouseAim.dll "<game>/BepInEx/plugins/WTMouseAim/"    # game closed
python debugtests/check.py                                               # every offline check, about 25 s
```

- **Two builds, one tree.** The public one compiles `TestDrone.cs`, `ScenarioPlayer.cs`, `PlayerSpawn.cs`, `BlindTest.cs` and `SelfTest.cs` out, so players cannot reach
  spawning or teleporting in any form. A harness call outside those files goes under `#if HARNESS`. Build BOTH before handing back.
- **Without a person:** `harness/autorun.ps1 -Queue "<cards>"` deploys, flies, quits, indexes and archives a batch; `-SelfTest` tries the player's side with made-up input.
  Never start the game in an ordinary window while the maintainer is at the PC: it takes the mouse.
- **A law change is not confirmed until it is flown.** End your answer with the few tests that would prove or break it: airframe, speed, manoeuvre, and what pass and fail look like.
- Do not build or scan the database while a batch is flying: the load shows up in its clock.

Paths under `<game>`: log `BepInEx\LogOutput.log`, settings `BepInEx\config\com.no.wtmouseaim.cfg`, cards `BepInEx\config\wtmouseaim-cards\` (autorun copies them; by hand:
`Copy-Item cards\*.json` there, then restart the game).

## Layout
One file per concern, all in the root, one namespace, every `*.cs` compiled automatically.

| file | owns | in `ARCHITECTURE.md` |
|---|---|---|
| `WTMouseAimPlugin.cs` | entry point, overlay, hotkeys, `PluginVersion`, `FixedUpdate` for the drones | [L1.6 `plugin`](ARCHITECTURE.md#plugin--the-harness-run-board) |
| `Cfg.cs` | every setting. **The list of hotkeys and knobs is here** (grep `ConfigEntry<KeyCode>`). A player's knob binds with `Ui(category, position)` and one or two plain sentences, above the first `Dev` bind; a law, lever or log knob with `Internal + "..."` and `Dev` (`test-f1-menu.py`) | [L1.7](ARCHITECTURE.md#l17--cfg-configuration--live-tuning) |
| `AimRig.cs` | the marker and raw mouse; `Guards`: should the mod be passive now? | [L1.2](ARCHITECTURE.md#l12--aim_rig-the-world-locked-marker) |
| `ChaseController.cs` | **the control law** (`Apply`, `LiftVector`), the airframe probes, crash protection, the A/B arms, the patches on `PilotPlayerState`. One per aircraft: `ChaseController.For(ac)`, never `new` | [L1.3](ARCHITECTURE.md#l13--chase-the-instructor-the-heart-of-the-mod) |
| `Recording.cs` | the flight recording (CSV) and the anomaly log | [L1.5](ARCHITECTURE.md#l15--telem-the-instrumentation-loop) |
| `ScenarioPlayer.cs` | flying a test card: placement, config pins, arm schedule | [L1.6 `scenario`](ARCHITECTURE.md#scenario--playback-placement-cards-and-arms) |
| `TestDrone.cs` | the uncrewed drones: spawn, lanes, entry gates | [L1.6 `drone`](ARCHITECTURE.md#drone--spawn-lanes-and-the-entry-gates) |
| `PlayerSpawn.cs` | one key puts the player in the air | [L1.6 `sandbox`](ARCHITECTURE.md#sandbox--hand-flying-the-law) |
| `BlindTest.cs` | the hand-flown blind comparison of the two flight models | [L1.6 `blind`](ARCHITECTURE.md#blind--which-law-does-the-pilot-prefer) |
| `SelfTest.cs` | the player-side self-test; never touches the real pointer | [L1.6 `selftest`](ARCHITECTURE.md#selftest--the-players-side) |
| `UsageStats.cs` | the opt-in usage stats, the only network code. README and `PRIVACY.md` are promises to players: change them together with it, a new field needs a new yes (`test-usage.py`) | [Node index](ARCHITECTURE.md#game-types-we-patch-or-read) |
| `CameraPatches.cs` | the view and the target reticle follow the marker | [L1.4](ARCHITECTURE.md#l14--campatch-camera-follow) |

Beside the code: `cards/` (the test cards), `harness/` (autorun, pipeline runner, the empty range `WTM-Range`), `pipeline/` (queue and rules), `debugtests/` (tools and the
database), `.claude/agents/` (planner and analyst).

**Before touching aircraft placement** read the `MoveAssembly` [graveyard](ARCHITECTURE.md#v0972--moveassembly-is-a-rigid-transform-and-nothing-else-the-graveyard): two fixes were
tried there and reverted, one destroyed the aircraft on 32 of 32 placements.

## Looking at a flight
- `LogOutput.log`: grep `[anomaly]`, `[maneuver]`, `[drone]`, `[card]`. `AnomalyLogging` stays on; `DebugLogging` is per tick and noisy.
- `python debugtests/analyze-wobble.py --digest <rec.csv>` first; open raw rows only for a segment it flags. `scorecard.py <rec.csv>` for metrics, `check-card.py cards/*.json` before
  flying, `sim/moves.py` before any `LiftVector` change.
- In the game, `ShowDebugHud` shows the law live and F1 (ConfigurationManager) edits every setting.

## Decompiling the game (read-only reference)
Read the real source before you guess at an API. The live game is **0.35.4**: `~/decompiled/decompiled-0354/Assembly-CSharp.decompiled.cs`. Keep it outside the repo (`LICENSE`). To make one:
`dotnet tool install -g ilspycmd --version 8.2.0.7535`, then `DOTNET_ROLL_FORWARD=Major ilspycmd "<game>/NuclearOption_Data/Managed/Assembly-CSharp.dll" -r "<game>/NuclearOption_Data/Managed" > out.cs`.

Navigate with `python debugtests/index-decompiled.py <file> --type X | --member Y | --at LINE`; `--member` finds inherited fields. **Cite game members by name** (`` `Aircraft.partDamageTracker` ``).
Old `:NNNNN` citations are lines of the 0.34.1 file, which is the tool's default and what its `--selftest` checks.

## Releasing
`PluginVersion` in `WTMouseAimPlugin.cs` is the only version number; bump it on every shipped change. `RELEASE-NOTES.md` is for players: plain words, ASCII, no double quotes. Then
`./release.ps1 -Notes (Get-Content -Raw RELEASE-NOTES.md)` checks, commits, builds, tags, pushes, makes the GitHub release and refreshes the NOMNOM manifest.

- **An agent runs it only after the maintainer's clear yes for that one release.**
- **Commit, then build, then tag**: the compiler stamps the commit into the DLL, and NOMNOM's rule is that rebuilding the tag gives the same file.
- Refresh [`USAGE-TALLY.md`](USAGE-TALLY.md) with each release: PostHog deletes events after a year.
- History goes in `CHANGELOG.md` only, never into the startup log line. Commit messages: `vX.Y.Z — short summary`.

## Keeping the diagram current
`ARCHITECTURE.md` is treated as code. A structural change updates it **in the same change**: a file, type or Harmony patch added, removed or renamed; a stage of `ChaseController.Apply` moved; a
new game type read by reflection; a new sink or tool. `check-architecture.py` (part of `check.py`, and the Stop hook) checks files, types, patches, the CSV header against its rows, segment
tags, about a dozen source rules that compile fine when broken, and the docs' size limits. It cannot see a wrong sentence: after touching a subsystem, re-read its section.
The same goes for this file.

## Conventions
- **ONE control law for ALL airframes, at all loads and speeds. No per-plane tuning.** Every gain and gate keys off values probed from the game's own components (always failing softly:
  "could not read it" is never "it is zero") or off live state. A fix that works because a constant suits one plane is wrong even if it fixes the report. Check a law change against a light
  jet at high speed, a loaded jet near its alpha limit, a low-limit trainer and a hovering helicopter.
- **A good neighbour among other mods.** Never code for a named mod; behave so that any reasonable mod works beside this one.
  1. Watch, do not rewrite: prefix or postfix, never a transpiler. Skip the game's own code only for the local player, only while the mod is really doing that job.
  2. Every hook stands alone. When one is missing, that feature is the game's again, mouse included.
  3. Trust what just ran, not what was asked for: Harmony builds one method out of everybody's patches, so another mod's broken patch takes ours with it (`OwnsView`, `CameraOrbitPatch.Runs`).
  4. Steer only what can fly, asked of its own parts (`Guards.CanFly`). What cannot be read counts as an aircraft.
  5. Keys get shared and pressed by accident: say so (`AlsoOn`), change nothing of theirs, and read a switch-off in the usage stats as *unknown*, not as a complaint.
- **The goal: the most responsive aircraft that never wobbles.** Hard manoeuvres are the manual override's job.
- **New law by default, old law as backup.** A new flight law ships ON, and the one it replaces stays behind a plain switch in F1 (today `LiftVectorLaw`, `SteadyMarkerRate`, `HeliPitchLaw`, `HeliYawBrake`, `HeliYawTrim`, `NozzleGuard`, `RollLearnPeak`, `HeliBankLead` and `SteadyRudder`, all in `Control`).
- **The test card owns every run parameter; F1 owns the operator.** What decides what a run measures is declared on the card. A new such knob binds with `Cfg.CardOwned`, joins `PINS_REQUIRED` /
  `PINS_ROTOR` in `check-card.py`, and is read through `ScenarioPlayer.DeclaredFloat` / `DeclaredBool` (`test-card-owns.py`). Declare what a card flew, not the default.
- **One home per finding, and docs that do not grow.**
  1. A batch's verdict lives in `pipeline/queue.json` and nowhere else. `LAW-LEDGER.md` changes only when a belief changes, and one line of at most 400 characters **replaces** the old one. A
     todo is one line in `LAW-CHARACTERIZATION.md` §7, a one-law violation one in `GENERALITY-REVIEW.md`, a database trap one in `CAPTURES-DB.md`. Never a new findings file.
  2. Every doc has a size limit that only goes down (`LIMITS` in `check-architecture.py`). Full means something leaves.
  3. Present tense: say what is and why. What was is in git and `CHANGELOG.md`.
  4. A failed experiment takes its switch and its cards with it. Move the only record of a *why* before you delete it.
- **Before you believe a zero, a null or a clean pass, prove the instrument could have shown something else.** The most expensive mistake here, many times: a dead column, a branch that never ran, a
  card that could not reach its condition.
- **Say about the code only what you have read this session**, with `file:line`.
- **Never change the law, the harness and a metric in one version**: nothing before it can be compared with anything after.
- **Work on a short branch from `main`.** Commit only your own paths. Pushing, merging and releasing need the maintainer's yes.
- **Signs in `Apply`:** `local = InverseTransformDirection(aimDir)`, x right, y up, z forward. Nose up = **negative** `ci.pitch`; `ci.roll` + = right; `ci.yaw` + = right; `azErr` + = marker to the
  right; `t.right.y` < 0 = right wing down.
- **The game's fly-by-wire reads pitch and yaw as a commanded rate**, scaled by a g limit, with no feedback on the g reached. **There is no g governor**, in the mod or the game, and none is wanted:
  over-g hurts the pilot (above 20 g), never the airframe, and a huge g is the readout of a departed aircraft. The game's alpha limiter is off above corner speed, so the mod's is the only one there.

## Only on the maintainer's PC (git-ignored)
- **`debugtests/captures.db`** (13 GB): the evidence behind the ledger. **Not rebuildable. Never delete it.**
- `debugtests/archive/` (11 GB, raw CSVs), `pipeline/players/` and `cards/player-*.json` (players' data: never commit or quote it), `plans/` (ideas agreed but not built), `dll-history/`.
- `.claude/hooks/`: a compile check on every `*.cs` edit. It does not deploy.

A new machine: clone, then copy `captures.db` and `plans/`. The rest is found or built.
