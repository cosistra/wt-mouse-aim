# Test plan: rules for a batch, and the backlog

What to fly is proposed in `pipeline/queue.json`; this file holds the rules every batch follows (§6) and the open items (§7).
Section numbers are kept because code and cards cite them. The older plan, with the evidence behind closed items:
`git show v1.3.0:LAW-CHARACTERIZATION.md`.

## 1. Where we are
- Players fly the lift-vector model (default on since v1.1.0). It passed its standard cards on ten airframes and the maintainer's blind test
  (`LAW-LEDGER.md`, "The new flight model"). Most of §7 below was written about the old model, which stays as the backup.
- The AoA guard does fire and does hold (`N3`). `alpha-pullup` is the card that reaches it; no azimuth demand can.
- Never measured: a hover on every rotorcraft, a loaded jet (a card cannot set stores), hills and buildings.

## 6. Standing rules for every batch
- **A refusal is always a log line.** After a batch: `grep '\[drone\]\|\[card\]' LogOutput.log`. `index-captures.py --check` flags a dead lane, which no average shows.
- **Never pool across airframes** or cards. `compare-runs.py` refuses; heed it.
- **Read `RAILED` first.** A railed segment is no signal, not a bad score.
- **The placement tick is noise with two modes** (#23): usually small, but in 19 of 58 captures a large `rollRate`, and in 15 of 58 a railed stick. Its size
  comes from the attitude the last replicate ended in. On a heavy airframe it does not always decay before the scored part.
- One card, one test. Tags are unique per card. A new tag means `ScenarioPlayer.cs` **and** `scorecard.py` in the same change.
- **Say what a null does not cover.** Two narrow, correct nulls made one wrong belief (`L16`).
- **Test a turn-rate lever on a sustained turn.** The `azTR` presence gate is shut on 84-100 % of rows on every fine-tracking card.
- **Check that the contrast flew on the card you compute power for** (`X36`).
- **Fly the condition the player reported** before arming a fix, and find design errors in the simulator before the flight.

### The bar a batch is scored against
`flightscore.py` compares the turn with what the airframe could do, from probed values and live state only:

```
q_ratio     = (rho/RHO0) * (V/cornerSpeed)^2        # cornerSpeed is a SEA-LEVEL number
n_avail     = max(1.05, aircraftGLimit * min(1, q_ratio))
omega_turn  = deg(9.81 * sqrt(n_avail^2 - 1) / V)
omega_avail = min(omega_turn, omega_pitch_cap)
omega_target = min(omega_avail, off / tau_feel)      # tau_feel = 0.25 s, the one human-anchored number
e            = edot / omega_target
```

- **The density term is needed:** without it, 180 m/s at 4 km claims 9.0 g where 6.4 is true, and law defects hide behind "the plane couldn't".
- **`maxPitchAngularVel` is the assist-OFF cap.** With assist on the game uses `gLimit * 9.81 / max(V, 0.75 * fbwCornerSpeed)`: the FBW's corner speed, not the AI's.
- A tick is `ON_TARGET` (off at most 1°, not scored), `AIRFRAME_LIMITED` (turn rate at least 0.85 of what is available: nothing to win), or `SCORED`.
- **What counts:** a segment averaging 0.7 or more with no `REGRESSING` flies well; no A/B claim below about `2.8 * sd / sqrt(n)`, with staggered replicates;
  a change must beat the best run of its (airframe, card) cell by more than that.
- **Sanity check of the metric:** a marker leading the nose by a steady 9.4° at 7.3° AoA and 5.7 of 9 g must read `SCORED` + `STALLED`, never airframe-limited.
- **The cone trap:** at the default 1° cone, `micro*` and `fine` read 100 % `ON_TARGET` and score nothing. Use `--cone 0.2`, and never quote a fine-aim result without its cone.

## 7. The backlog
Numbers are permanent: a new item takes the highest number plus one, retired numbers are not reused. One line per item; change the line, do not add to it.
`GENERALITY-REVIEW.md` findings are numbered separately.

### Open
| # | what | state |
|---|---|---|
| `#86` | Let the law predict its own airframe: a small live model of roll, pitch and push response, seeded by the probe and corrected by measurement, to choose between pushing and rolling over and to time the roll-out | Maintainer's idea, not started. First check whether `_rollAuth`'s estimate of the closing time matches the flown one; a better model pays only where it picks the slower way |
| `#87` | Crash protection that levels to the ground ahead, not the horizon | Built, ships off and experimental. It must stop feeling like it fights the pilot before it can be on. Needs a hand flight in hills and near buildings (the range is sea) |
| `#88` | Turrets follow the marker | Built in v1.2.0 and tested in single player. It sends to the network: needs one flight on a server |
| `#89` | `PilotThrottlePatch` is never registered, so on a card flown by HAND a zero throttle lever can open the airbrakes between steps | Small. Register it in the harness build, or delete it |
| `#90` | The steady 1.5-2.5° yaw offset of a helicopter above 40 m/s is the game's weathervane (`H7`) | Two candidate fixes; `rotor-weathervane-60` tells them apart, scored on a rebuilt sideslip |
| `#91` | A new baseline on the lift-vector model: the standing cards on ten airframes, so that players' flights have something to be compared with | Fly after the switches of failed experiments are out |
| `#19` | Stores on a drone: the `Spawn` parameter is a `Loadout` object | Needs one dump from the game; written up in the local `plans/drone-loadout-seam.md` |
| `#25` | `RecordKey` does not stop a capture when the aircraft is gone | Minor |
| `#38` | A card's altitude budget is not checked before it flies (`FastBomber1` sinks most) | `check-card.py` could do it, card against floor |
| `#92` | `dmgFrac` is 0 on every aborted capture (`P4`) | Write one row before the abort check, and index the detached ratio as a column |
| `#94` | The battery's clause (4) counts a harder first-second pull as a fault, so a more responsive law cannot pass it (`L79`) | The maintainer's decision: change the clause, or rely on the blind comparison. Not for an agent to loosen |
| `#93` | Roll has no measured effectiveness, unlike yaw and pitch | Measured only: the lift-vector model has `_rollAuth`. The old one has nothing, and no harm shown on the script (`O11`) |
| `#95` | Helicopters after `HeliPitchLaw`: the nose of `AttackHelo1` still climbs in a bank (B133), a hover turn swings 6-28 deg past (R230; `HeliYawBrake`, B139), and the pumping of a player's `QuadVTOL1` at 155 m/s was never shown by a drone (B137): that one answers the stick later | Look for the first in the bank lag; players' samples show it too. For the last, a loaded `QuadVTOL1` |
| `#96` | `CockpitCameraPatch` fails for players who also run the KAR mod, so the cockpit view and its mouse look stay the game's | Cause read in its public 1.1.2: a transpiler on `CameraCockpitState.UpdateState` looks for the `Switch View` check, which 0.35.4 keeps in `CameraStateManager.LateUpdate`, and inserts without a match. Harmony then fails every later patch on that method (`SelfTest` shows this). For any such mod: hang ours on the caller, a postfix on `CameraStateManager.LateUpdate` while `currentState` is the cockpit; nothing after `UpdateState` there reads the rotation |
| `#98` | Read the usage stats again from about 2027-01-08 | Early reading, 2026-12-28, `overshoot` on 1.2-1.3.3 against 1.4.2: `QuadVTOL1` 97 in 110 min against 11 in 86, `UtilityHelo1` 53 in 257 against 16 in 218, fewer per player too. It covers all flight, so it supports `HeliYawBrake` (B140) without testing it alone. `yaw-wag` rose on helicopters, but in the samples the pedal reverses while the nose keeps turning one way: the warning counts stick flips, not nose swings. Make it look at `yawRate`, in a version without a law change |
| `#99` | Jump jets on their nozzles (`VTOLTrainer1`, `SmallFighter1`): the alpha guard works against the marker | Both count as fixed-wing (`takeoffDistance` > 0), so `heliBlend` is 0 and the guard is on at any nozzle angle. Carried by the engines, alpha says nothing about a stall: climbing steeper than the nose it blocks nose-down and adds up to 0.5 nose-up, sinking it blocks the pull. Players' samples show it. Read `INozzleGauge.GetNozzleAngle` on every airframe and fade the guard by what the wing still carries. No drone ever flew with nozzles down (all 90 m/s and up): first cards at 20-70 m/s, both jets, both directions, old against new |

### Closed
| # | how |
|---|---|
| `#97` | Damage, not our law: a shortened rotor blade shakes the helicopter once per turn of the rotor at any speed. `UsageStats.Broken` sees blades and propellers since 1.4.3 |
| `#82` `#83` `#84` `#21` | The slow closure below the nose, the step kick of the feed-forward, the roll-in climb and the `lateralHold` rail are all properties of the old model; the lift-vector model has none of these terms |
| `#81` | A true yaw integral failed in four versions (`X44`); the lift-vector model holds the target without one |
| `#85` | `IntegralStallGate` off since v1.0.10 (`L46`) |
| `#45` | `AoaSchedFloorRelative` flew: no gain (`L50`) |
| `#14` | `LeadFloorContinuous` failed (`X40`); the clamp stays |
| `#20` | The comparison is `>` now, and reachable (`X5`) |
| `#23` | A property of the placement tick; see §6 |
| `#33` | `scorecard.retreat_metrics`, since v1.0.4 |
| `#36` | The slack detector is deleted; `flightscore.py` answers it with `omega_target` |
| `#39` | Since v1.0.0 a missing `startSpeed` is `Unset` and 0 is a hover |
| `#27` `#29` `#30` `#31` `#34` `#37` `#41` `#44` `#46` | Harness faults, fixed by v0.97 |
