# Test cards

Scripted flights for `ScenarioPlayer`. Plain JSON, no C#; **the file basename is the card id**. Each card's own story, results and
caveats are in its `note`. The 81 cards that are finished were deleted on 2026-12-25: `git show v1.3.0:cards/<name>.json`, and their
write-ups are in `git show v1.3.0:cards/README.md`.

`harness/autorun.ps1` copies the cards into `<game>\BepInEx\config\wtmouseaim-cards` and removes the ones that are gone from here. By
hand: copy them, then **restart the game**, cards bind at startup.

**Before flying anything: `python debugtests/check-card.py cards/*.json`.** It prices the card (minutes, lanes, captures) and refuses a
card that cannot measure what it says.

## The three angles every card is sized against

| angle | knob | what changes across it |
|---|---|---|
| 0.5° of \|azErr\| | the settle cone | below it no bank is commanded at all |
| 2.5° of \|azErr\| | `FineBankDeadzone` | the bank servo switches on; below it yaw does the whole capture |
| 5.0° of \|azAl\| | `EvolvedAlignHoldDeg` | `lateralHold` rails to 1 and disconnects the fine bank pipeline |

These belong to the **old** flight model. Between 2.5° and 5° both channels are live and neither is railed. A railed segment
(`blendRailPct` near 100) cannot show a gain change, so read that column first on any sustained card. The lag behind a steady sweep is
about rate / 1.28 per second, measured on one airframe: check it from the capture before you rely on a band.

## Sizing: throughput is `count`, never `repeat`

| field | buys | costs | limits |
|---|---|---|---|
| `repeat` | replicates in series on one aircraft; the A/B is inside a lane (ABBA) | the full card duration each | **4k+1** for an A/B: 5, 9, 13; at most 20 |
| `count` | lanes in parallel, the airframe list wraps | 3 s of stagger each, and ring radius | 1 to 16 |

- **`repeat: 1` scores nothing** (ledger X27): the first replicate of every lane flies from the spawn point, belongs to neither arm and
  is left out. Five is the least that scores.
- Wall clock is `repeat` × card length + stagger. Eight airframes take as long as one, so a short `airframe` list wastes flight time.
- More lanes means a wider ring and more position noise far from the origin (R35). That harms **G readouts** (`gJitterG`): hold `count`
  equal between arms. Pointing readouts and survive/die outcomes show no such effect.

## The grid

**Battery templates** (`pipeline/battery.json`). `harness/battery.py` copies these six and puts the switch under test in. A default flips
only on a full battery pass.

| card | role | what it flies |
|---|---|---|
| `e9v2-pitch-ff-sweep` | track | a steady turn at 250 m/s |
| `e9v2-pitch-ff-r45c` | corner | a 4.5°/s track at corner speed |
| `e9v2-pitch-ff` | step | the 6° oblique diamond |
| `oblique-28-bsg2` | ob28 | the 28° oblique diamond |
| `e9v2-pitch-ff-dw` | drift | four 20 s oblique drifts at 2.5°/s per axis |
| `e9v2-pitch-ff-lo28` | lo28 | the 28° diamond at 0.8x corner |

**New flight model against the old one** (`armToggle: Control/LiftVectorLaw`, unless noted).

| card | what it flies |
|---|---|
| `e17-lift-28`, `e17-lift-dw`, `e17-lift-r45c` | the 28° diamond, the oblique drift, the corner track |
| `e17-lift-wide` | azimuth steps of 60 to 150° to a target just under the horizon |
| `hand-down`, `hand-down2` | the maintainer's own snaps down and across (R100), five legs in two cards |
| `hand-track` | drags up-right and down-right |
| `hand-steep` | targets 60° below, swept round behind, and far to the side then low |
| `hand-roll` | changes of mind while rolled over; count rolls of more than 200° |
| `flick-down` | three flicks 12 to 30° almost straight down: seconds inverted, time to turn the pull upward |
| `lift-slow`, `lift-fast` | 0.78x corner on part throttle; 1.4x corner on 30% fuel |
| `new-lift` | `UCAV1` and `CargoJet1` on the same legs |
| `cargo-shipped`, `cargo-lift` | `CargoJet1` with the model pinned off and on; one flight per spawn, every reset breaks a part off it |
| `cargo-slow` | `CargoJet1` at 1.1x corner: want `azErr` swing under 0.5° |
| `cargo-climb`, `-sr` | #104, `SteadyRudder` off, on |

The `hand-*` cards are **generated** by `debugtests/hand-card.py`: change its `CARDS` table, never the JSON. Their marker is replayed, the
attitude is not, so check the bank at a segment's start before calling it a banked entry.

**The ground** (`armToggle: Control/CrashProtection`, over the sea, own `floorAlt`, ledger L89).

| card | want |
|---|---|
| `crash-low` | low flying is untouched: error within 1.1x of the other arm, no floor abort |
| `crash-pull`, `crash-bank` | a straight and a banked dive with a late pull: lowest height, floor aborts |
| `crash-room` | the banked dive with room to spare is untouched |

**Regimes on the shipped model** (no switch).

| card | what it covers |
|---|---|
| `oblique-28` | 28° diamond; `obDL28` against `obUR28` is an exact mirror |
| `oblique-6-c` | 6° diamond at 0.95x corner, **the reproducibility control**: a valid re-fly of one build lands within 1 to 3% |
| `oblique-above-c` | the same diamond centred 20° above the horizon |
| `sweep-r25`, `sweep-r45`, `sweep-r45c` | 2.5 and 4.5°/s tracks, and 4.5°/s at corner; never pool them |
| `sweep-lowq` | the sustained turn at 150 m/s, 6000 m. Set `repeat` to 5 first |
| `slew-r06`, `slew-r20`, `slew-r06-hs` | a ±6° reversal each second with `OutputSlew` 6 and 20, and 6 at 2.2x corner. Score them as a pair |
| `alpha-pullup` | the AoA ceiling at 8000 m. `aoaLimiterActivePct` = 0 means the card missed the regime, not a good score |
| `stol-steps`, `stol-sweep` | steps and the sustained turn at 0.8x corner |
| `rotor-hover`, `rotor-bob`, `rotor-bistab` | hover: station keeping and pedal turns, vertical steps, does ~8° of disturbance start a yaw cycle |
| `rotor-transition`, `rotor-tilt-hold` | `QuadVTOL1`: the blend from hover to wing-borne; `heliBlend` must read 0 at speed |

**Old flight model only** (pins `LiftVectorLaw` false, open backlog items).

| card | switch |
|---|---|
| `e1-below-suppress` | `BelowAlignSuppress`, the 6° diamond 20° below the horizon |
| `e15-coord-lift-28` | `CoordPullLiftSide`, 28° diamond |
| `rotor-aim-70`, `rotor-aim-110` | `HeliYawTrim`: helicopters in fast flight, small steps and 45° turns |
| `rotor-laden-yaw` | `HeliYawBrake` with a full cargo bay |
| `jet-up`, `jet-steep`, `jet-sink` | `NozzleGuard`: jump jets (and nothing else) climbing on their engines, steeper than the nose points, and sinking |
| `jet-away` | a jump jet's nozzles from 45° to back |
| `level-jet`, `level-heli` | Fly Level from a climb; `-fast` cruise |
| `roll-learn`, `slow-heavy` | #104, `SteadyRudder` |
| `rotor-turn`, `-laden`, `rotor-track` | #103, `HeliBankLead` |

**The harness itself**: `place-440`, `place-anchor` (placement kills; want 30 of 30), `heavy-reset` (reset teleport on
the three heaviest; want no `airframe damage`), `diag-physlod` (full against simple physics).

**Players' flights:** `player-*.json` come from `debugtests/players.py`. They are git-ignored and private; see `pipeline/README.md`.

## Rules

- **One card, one test.** The aircraft is placed once per card, so segment 15 of a long card measures what segment 3 left behind.
- **Mirror every maneuver.**
- **Tags are unique per card.** `compare-runs.py` pools by tag alone: add a suffix (`az30Rxx`). `scorecard.py` finds the metric type by
  prefix, and its selftest fails an unknown one. Only `ob*` tags get the wobble and allocation metrics.
- **Thresholds are ratios** (against probed capability, the demand, or the mirror), never degrees or °/s that suit one airframe.
- **Never compare a card across a change of entry condition** (`# entry` in the capture).
- **Floor:** a card aborts below 500 m MSL unless it sets `floorAlt`. A truncated run is left out, not averaged in.
- **Check the speed against [`AIRFRAMES.md`](../AIRFRAMES.md).** An airframe that cannot fly the entry speed is refused before it spawns.
  `startSpeedCorner` (of the **fly-by-wire's** corner speed, trap 6) is usually what you want.

## The card owns the run

Every parameter that decides what a run measures is declared on the card, and wins over F1. `check-card.py` fails a card that leaves one out.

| must be declared | as |
|---|---|
| `airframe`, `count` or a list to count, `repeat`, `armToggle` (`"none"` = no A/B), `startSpeed` / `startSpeedCorner`, `startAlt`, `nozzles` (jump jets: 1 = back, 0 = down, held; lifts the stall floor; a segment's own `nozzles` moves them, its `level` turns Fly Level on), `cargo` (drones: share of the cargo bay's weight limit) | fields |
| **`Control/LiftVectorLaw`** (which flight model flies), unless it is the switch under test | `config[]` |
| `Scenario/ScenarioThrottle`, `ScenarioEntryFuel` (the mass), `ScenarioForceEntry` | `config[]` |
| `Drone/DroneAltDeckM`, `Drone/DroneStaggerSec` | `config[]` |
| `Control/HeliForwardSpeed`, `Control/HeliHoverSpeed` | `config[]`, rotorcraft only |

| field | notes |
|---|---|
| `airframe` | comma list of jsonKeys, one per lane, wrapping. Never prose: that goes in `note` |
| `startSpeedCorner` | 0.5 to 3.0 times each lane's own corner speed; wins over `startSpeed`, which stays as the fallback |
| `armToggle` | an on/off setting that exists in `Cfg.cs`, swept ABBA per aircraft. One that only the old model reads needs `LiftVectorLaw` pinned false |
| `config[]` | `"Section/Key"` pins, applied at card start and restored at its end. May not pin the switch under test |
| `trackAz` / `trackEl` | one value per `step` (0.02 s), at least as long as the segment: a short one silently freezes the marker |
| `deriveAzRate` | a turn at a fraction of the airframe's own G limit |

A `rotor-*` hover declares `startSpeed: 0`; the harness then does not own the collective, so a throttle pin does nothing and some
helicopters sink onto the floor (ledger H5).

### The `sel[0]` rule

Several ticked cards fly one after another, but airframe, count, repeat, switch and entry all come from the **first** one, and the three
built-in cards are ticked by default and come first. So name the card in `Scenario/ScenarioCardSet`, or give each card its own
`;`-separated entry in `Scenario/ScenarioBatchQueue` (what `autorun.ps1 -Queue` fills in).

## Launch by hand

`autorun.ps1` does all of this. By hand, in a harness build:

1. `LogOutput.log` must say `[card] N card(s) bound (3 built-in, M from disk)` with M above 0, and `[session] run R<N>`. The run number
   only goes up when the game restarts.
2. `Drone/DroneEnabled`, `Control/Enabled` and `Control/WriteControl` on, `Recording/DebugLogging` off, `ScenarioCardSet` = the card.
3. Read the PREFLIGHT board before you press the spawn key: it shows which card, airframes and switch will fly.
4. Index and archive before the next game start overwrites the log:
   `python debugtests/index-captures.py "<game>/BepInEx" --archive debugtests/archive --run R<N>`
