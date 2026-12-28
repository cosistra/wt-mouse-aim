# Law ledger: what we are entitled to believe

One line per finding, grouped by subject. **Grep the ID** (`grep -n '`L16`' LAW-LEDGER.md`); IDs are permanent. The full evidence of every
finding up to `L89` is in git: `git show v1.3.0:LAW-LEDGER.md`. Batch verdicts since then are in `pipeline/queue.json`.

| mark | means |
|---|---|
| **E** | established: measured, and reproduced in a second batch or by a crossed design, neither railed nor confounded |
| **P** | plausible: measured once, or confounded, or on one airframe. Do not build on it alone |
| **X** | refuted: it was believed and acted on, and it is wrong. Do not propose it again |
| **O** | open: the question, and what would answer it |
| **C** | closed: answered or fixed |

**How a line changes:** a new finding *replaces* the line it corrects, in at most 400 characters. Never a second telling.
**Two narrow nulls can add up to a wrong belief** (it happened with `L16`): when you file a null, say what it does not cover.

## Before you quote a number
- **Which flight model flew?** Everything outside "The new flight model" was measured on the OLD one (`LiftVectorLaw` off). Players fly the new one since v1.1.0.
- **Before v0.99.1** `bankClampActivePct`, the wobble episodes and `authorityUsedFrac` were wrong (the last one is deleted). Do not quote them.
- **Batch R31's arm contrasts** (`I5`, `D11`, `D12`) are confounded with order, as is every multi-card A/B before v0.99.1. Re-fly, do not re-score.
- **Replicate 1 of a lane is not a replicate** (`X27`): exclude it, `entry_snapBackM <> 0`.
- **A railed segment is no signal.**
- **Frequencies are aliased.** Captures sample at about 16 Hz with no filter (three cards pin 60): content above 8 Hz folds down. Quote the coherence beside a frequency.
- **R55 (160 captures) flew the game's simple physics** and says nothing (`L20`).

## The new flight model (`LiftVectorLaw`, default on since v1.1.0)
One lift vector drives roll and pitch. Shipped v new, ten airframes unless noted; "build" = its versions before release.

- `L83` **P** The maintainer's blind comparison: 9 of 10 pairs for the new model (R154, `Fighter1`), the tenth called a slip.
- `L65` `L69` `L72` `L73` `L85` **E** On the standard cards it passes every clause in repeated batches: time to 2° on down-diagonals 0.35 to 0.5x on 7 of 10 airframes, up legs level, corner tracking 1.3-2.0° to 0.1-0.4° on 9 of 10, no added rocking. `Darkreach` is the weak one (about 1.05-1.1x down).
- `L56` `L57` `L58` `L59` `L60` `L61` `L62` `L63` **C** The first eight builds removed the below-nose stall at once (stalled time to a few %), and each fixed one kind of rocking: upright/rolled-over flips near 0.6 g of wanted lift, a bank target that jumped at 90°, a target far below, one passing behind.
- `L64` **C** Azimuth has a pole straight below, a turn choice survived from the last far turn, the push was over-estimated in a dive. Fixed in the ninth build.
- `L66` **P** `UCAV1` and `CargoJet1` fly it better than shipped, untuned. Heavy airframes break when the reset cuts their speed: `Darkreach` in 93 of 759 cuts of 50 m/s or more, `CargoJet1` at every reset, so fly it one fresh spawn per flight.
- `L67` `L68` **E** It holds at 0.78x corner on part throttle (0.60x the time) and at 1.4x on 30 % fuel (0.69x). Holding the marker's downward rate while rolled over removed the rocking on `hand-down2` (3.7 to 0.05 s).
- `L70` `L71` **C** Slow downward drifts sat too high because the coordinated-turn pull stayed on with the marker below the nose; letting it go within 1° cut the error to 0.63-0.98x on 10 of 10.
- `L74` **P** `CargoJet1` passes on every leg. After a fast steep dive the pull-out costs 415 to 650 m more than shipped: it follows the marker down further and starts rolled over. Scaling the sideways demand with the capped pull was rejected (rocking).
- `L75` `L76` `L77` `L81` **P** After a quick flick down it stays inverted about 1 s on the target (shipped 0). Shorter marker memory was tried over 120 simulated starts and loses `Fighter1`; rejected. Within 0.4° of the target `atan2(azErr, elevErr) - phi` means nothing: carry the bank there with `rollRate`.
- `L78` **C** No roll-over starts within `FineAngle`: `Fighter1`'s three wing reversals are gone.
- `L79` `L82` **P** The six-card battery still says FAIL (about 270 stability cells). Most are below feeling: 0.055° of azimuth, 0.047 g. Its clauses do not separate felt from unfelt, so the count will not reach zero. Real and recurring: `Darkreach` `obDR28`, a 4.6° nose dip in the turn.
- `L80` **E** Following a climbing marker works (vertical error 2.29 to 0.27°, 10 of 10); following a sinking one does not, so it follows climbs only. `bat-lvt-drift` down legs cannot be compared between builds that fly the leg before them differently.
- `L84` **C** Rudder damping 1.2 near the target was too much, 0.8 is right. The long way round after a flick is gone (284° to at most 159°).
- `L86` `L88` **P** `CargoJet1`'s ±5° swing at 100 m/s came from the unfaded rudder on a slow roller; fading it below 1.15 rad/s of roll per stick cured it (R165). The margin is thin: `Darkreach` rocks at 1.3, so the fade ends 8° off. `Darkreach` still swings 2.5 s in 2 of 4 `hand-steep` flights.
- `L87` **C** A height rule that never rolls past level low down worked and was rejected by the maintainer: low is not the same as about to crash.
- `L89` **P** `CrashProtection` puts the wings level when a crash is near and changes nothing else; it never pulls up. At 2 s: dives reaching the 20 m floor 14 to 2. It felt like fighting the pilot, so it ships OFF at 0.5 s, where the simulator hits 96 of 720 (192 without). Hills and buildings are simulated only.

## Old model: targets below the nose
- `L21` **P** Off 8-60° it closes at 2-4°/s below the nose against 13-23°/s above (R58, hand-flown). Two causes: (a) upright, `belowSuppress` hands roll to the wings-level servo; (b) rolled past 90°, horizon bank and body alignment oppose on 41 % of rows.
- `L22` `L23` **P** At corner speed (a) alone makes 28° down-diagonals about 3x slower on 6 of 10 airframes, and it is causal: releasing it closes 38-99 % of the gap, but costs `CAS1`/`COIN` and adds roll crossings on two fighters.
- `L25` **P** Below corner (b) is absent; `CAS1`/`COIN` are slowed by `pEff` x `qSched` instead (0.11-0.15).
- `L26` `L30` `L34` **X** `BelowSuppressClosureGate` (#82) failed three times: v1 never gates, v2 releases late, v3 classifies right but adds roll crossings.
- `L52` `L53` `L54` **X** The coordinating pull brakes the pushover, but removing it (`CoordPullLiftSide`) buys 1-28 %, not 30, and adds roll crossings. What is left of the error is sideways: no pitch-only lever can close it.
- `D1` `D2` `D3` `D4` `D5` `D6` **E** A 12° step down leaves 2.4-5.5x the error of its mirror up. It is direction, not order, speed, energy or elevation, and is absent below 6°. The size varies up to 7x between batches (`X13`).
- `D7` **E** `Fighter1` is the other way round: up is worse.
- `D8` `D9` `D10` **E** The penalty forms after roll has handed over, in the fine regime, and is almost pure azimuth. `belowSuppress` is out of the loop by then. Shown only between two non-zero forms of it (`O6`).
- `D11` `D12` **P** The v0.67 form changes the penalty little and rails the roll stick; the v0.85 form does not. (R31, order-confounded.)
- `D14` `L18` `L8` **E** A leg's score depends on the DIRECTION of the leg before it, not on position or energy. That filters carry over is only the likely mechanism.
- `S5` **P** Below the nose a sustained roll limit cycle (43° of bank) while the larger mirror step converges: 13 of 15 segments are `Multirole1`, and it does not reproduce at corner since v1.0.7 (`L22`).
- `A2` **E** The three `e1*` A/Bs of the below-nose levers are null, and two of them could not have shown anything on a 6° card.
- `X10` **X** "`bSup` is about 0, so belowness is excluded": that was a median of a lopsided distribution.
- `X12` **X** "`arm=0` on `BelowAlignSuppress` switches it off": it selects the v0.67 form. Truly off has never flown.
- `L2` **P** `pEff` as the cause of the penalty: its correlation flips sign with step size, and it acts on pitch while the residual is azimuth.
- `O1` `O6` **O** What stops the down leg in the fine regime, and does removing `belowSuppress` entirely cure the pure-down step? Moot for players: the new model has no such term.

## Old model: standing lag, feed-forwards and integrators
- `L51` **P** In a steady turn the error term alone holds the lag; damping takes 0.10-0.23 of it, the integrator cancels that, the coordinating pull is 0. The roll-in climb is that pull (0.85-0.98 of it).
- `D13` `A1` **E** A 4.5°/s sweep leaves about 3.5° of lag (rate / 1.28). `MarkerRateFeedForward` removes 48-75 % of it, paid in energy height (456 m).
- `S1` `S2` `S3` `X8` **E** The bank clamp is a bystander: in a sustained turn `lateralHold` rails and takes the bank path out (2 % weight), and `_iPitch` is dead outside the 6° cone.
- `L28` `L29` `L31` `L32` `L33` `L35` `L36` `L37` `L41` `L43` `L45` **P** `PitchRateFeedForward` nulls the banked-track sag (0.7-1.5° to 0) and, since v2, does nothing on steps. v1 asked for the elevation twice.
- `L42` `L44` `L48` **X** It fails the slow drift in every version: up-leg bank rocking grows (`Fighter1` 3.2 to 7.0°) and down legs get worse. The rocking is the feed-forward's own; projecting the rate on a slow body-up did not help, so that was not the cause.
- `L55` **X** `PitchTurnFeedForward` removes the lag (0.00-0.05°) but pulls whenever banked: down drifts up to 6x worse.
- `L39` `L40` `L38` **X** `CoordPullFlownBank` moves time from up legs to down legs (0.79-0.96x / 1.08-1.23x) and does not cut `EW1`'s roll-in climb, which is pull-driven, not roll-limited.
- `L24` `L27` `L47` `L49` **P** `PitchTrueIntegral` halves the sag with no hunt and carries nothing across a reversal, but on the drift it grows `Fighter1`'s rocking as much as the feed-forward for a third of the gain. Recipe: v4's held park gate (`X44`) on body pitch.
- `L46` **X** `IntegralStallGate`: down-leg error 0.79-0.95x, but bigger reversal overshoot on 7 airframes and about half of the up-leg rocking. Off since v1.0.10.
- `L19` `X38` `X41` `X42` `X44` **X** `YawTrueIntegral`, four versions: cuts the standing azimuth offset 56-90 % (v1), but each adds yaw crossings at `obUR6` on the light fighters and v1-v3 a hunt on `Darkreach`. On a banked track the lag is body PITCH, so it winds on the wrong axis. Recipe of the best one: park gate rising with 0.5 s and dropping at once, 10/s bleed when it opposes.
- `X22` **X** `RelativeTurnLead`: 0.2-3.8 %, inside the null contrast. Deleted.

## Old model: wobble and gates
- `X35` **X** "The wobble is the undamped azimuth-to-bank outer loop at speed", the first six weeks' diagnosis. Its instrument was wrong three ways and R43 flew its condition clean 12 of 12.
- `O11` `X39` `X43` **C** No roll limit cycle near 2 Hz from the script: clean at 231-505 m/s, 57-112 kPa, with the limiter at 6 or 20. It is the hand: a slow one moves the marker in steps, and speed turns its rate into bank. `SteadyMarkerRate` (1 s near the marker) cuts bank travel 22 to 36 % on 10 of 10 airframes at the same error (R223, two players' tracks).
- `L17` **P** `OutputSlew` 6 is the law's only nonlinearity. Varied once (6 v 20): no difference.
- `S4` `S6` `X9` **X** "Gates without hysteresis chatter and that is the fine-aim complaint": real gates score no better than sham ones. Regression in the fine cone follows step size.
- `L7` `X40` **X** `predFloor` 0.30 does bind, but smoothing its corner (`LeadFloorContinuous`) gains nothing. Keep the clamp.
- `X34` **X** "Roll constants not scaled by dynamic pressure give a visible q-dependence", measured by `outR` sd: the crossed pair (R44) says no.
- `L16` `X37` **P** `_pitchEff` is a latch: frozen about 95 % of a flight at a value taken from a lag transient, so pitch demand ran at 0.47-0.80. Releasing it (`PitchEffRelax`) makes nothing 10 % faster on the old model.
- `X5` **X** "`_pitchEff` never goes below 0.15": 4.5 % of rows do, on two airframes, rightly.
- `L12` **P** `_yawWeak` measures "the error did not close", not "the rudder is weak"; its 6°/s is an absolute constant.
- `L13` **P** `AlignRateLead` makes the roll damping depend on `blendWeight` (1.00 to 1.64x). Structural.
- `O17` **O** `eFine` has no equilibrium above about 18° of pitch (projected measurement against unprojected target). Needs a sustained bank at high pitch.
- `O3` `X6` **O** Does the `lateralHold` rail cost anything? The oblique cards never rail it, and where it rails everything else does too.

## One law for all airframes
- `G1` `G2` `G4` `G5` `G7` `G8` **E** The law is not tuned to the `Multirole1`: it sits mid-band. The ranking is stable (rho 0.90-0.97). The spread is 5.9x between small numbers: every airframe removes 94-99 % of a 6° step. About 40 % of the first spread was entry condition.
- `G3` `G6` **E** Entry speed, two-seat crew, the game's `assist=0` and distance above corner do not explain it.
- `G9` **E** No fixed-wing regression from v0.96.0 to v1.0.3; `oblique-6-c` repeats within 1-3 %, so it is the harness control.
- `G10` **E** Game 0.35 cut `Fighter1`'s `yawTightness` 4 to 1: its error doubled to tripled. The yaw axis has no true integral to remove the offset.
- `L1` `O2` **O** `aircraftGLimit` tracks the spread best (rho 0.87) but moves with mass and wing area. Separating them needs different loads on one airframe.
- `L10` **P** At the heavy end pitch authority runs out; a lower entry speed cures it.
- `L9` `X15` **P** `FastBomber1` repeats 5-10x worse than the rest (CV 30-74 %), perhaps its moving wing. A stressor, not a measurement. It is also the busiest in steady pitch in every batch since R28 (4-10x), cause unknown.

## Angle of attack
- `N1` **E** The guard switches on at 0.53 to 0.74 of an airframe's own ceiling, because of two clamps in absolute degrees (4° and 6°).
- `N2` `N3` **E** The law never backs off (it commands into the ceiling on 5,113 of 5,128 samples), and the guard holds: 0 crossings in 144 segments, peak 98.8 %.
- `N4` **E** On a jump jet standing on its engines alpha is no stall signal: the guard held the stick away from the marker 36-48 % of a slow steep climb and 8 of 8 flights sank to the floor (`VTOLTrainer1`, `EW1`; not `SmallFighter1`, limit 25°). `NozzleGuard` counts only what the wing carries: 0 of 8 (B143). Drones only.
- `K3` **E** Every term that reacts to a plant that does not respond REDUCES authority; nothing does anything else.
- `L50` `L3` **P** `AoaSchedFloorRelative` acts only on `Darkreach` and misses its bar (0.875x against 0.85x). The fixed 0.3 floor is reached at each airframe's own ceiling, so it is not a per-plane constant.
- `L11` `L14` **P** `trainer` on 12° obliques does use the guard. `pEff` and `qSched` can multiply to 0.09.
- `X7` `X23` `O4` **C** "The AoA limiter never fires": it does (66 cells). `alpha-sweep` cannot reach it, an azimuth demand gives 3.24 g at most; `alpha-pullup` does.

## Darkreach
- `K1` `K2` `K4` **E** On `darkreach-05` it first commands large bank at under 1° of error, then departs in AoA with the stick opposing: authority, not G. The placement transient has two modes, and one rails the stick (15 of 58).
- `K5` `K6` **E** What is special is 4 g, 0.3 rad/s of pitch and a 10° limit on 105 t. At its true corner (95 m/s) it flies the card.
- `K7` **E** Its 0.25-0.5 Hz azimuth mode is real, grows with speed (V^0.3) and is its alone. Lightly damped, not a limit cycle.
- `L4` `L5` `L6` `O5` `O7` `O8` **O** What starts it, why near replicate 32, does the reset teleport do damage, is `EW1` the same but slower? None isolated.
- `X11` `X17` `X26` **X** "The placement transient is harmless" (that was the lower mode), "only `Darkreach` has `flightAssist = 0`" (`EW1` too), "damage comes at placement 4-5" (32 clean ones since).

## Helicopters and tiltwings
- `H1` `H2` **E** The rotorcraft branch runs since v1.0.0, never before. `QuadVTOL1` hovers with 0.0004-0.013° of terminal error.
- `H8` **E** The nose bobs in forward flight because the mod divided the wanted pitch rate by the g-cap; the game's slope is `maxAngularVel.x`, the cap only a clamp, so the gain grew with speed (5 s^-1 at 120 m/s). The turn pull was 3-10x too strong. `HeliPitchLaw` fixes both: 12 of 12 cells, reversals x0.35, error x0.71 (R228); `UtilityHelo1` no longer pumps (R236). `QuadVTOL1`: modelled only.
- `H9` **E** In the hover every helicopter swung past the target (2-40 deg, `UtilityHelo1` without end): `kHelo` assumes the nose stops at once. Braking by the stopping distance ends it, 9 of 9 cells (R242). Peak yaw acceleration 0.36 rad/s^2 (`QuadVTOL1`, 38 t), 0.42 (53 t), 0.8 (`UtilityHelo1`), 1.3 (`AttackHelo1`), fitted: load is not the cause.
- `H4` `H6` `X29` `X31` **C** "`AttackHelo1` diverges" and "it can never leave the hover regime" were a stale local config (150/40 for 60/20), not the law.
- `H7` **E** A steady 1.5-2.5° offset above 40 m/s is the GAME's weathervane: yaw rate error += 0.1 x sideslip° x 0.4 x clamp01((V - 40)/20), against the mod's leaky integrator, which cannot null it. The formula repeats 5 of 5 tags (offset within 0.4 %). `heliBlend` does not select it. Not fixed.
- `H7` fix, two candidates: cancel the known bias in the helo yaw branch, or key `heliBlend` on the probed band (the three fields sit on `heloFlyByWire`). `rotor-weathervane-60` has no scored flight yet; score a rebuilt sideslip, not `off` alone: a small offset at 60 m/s fits both.
- `L15` **X** "Both turn channels are de-rated at once": the yaw one is bypassed on helicopters, and the most de-rated tag converges.
- `H3` `X30` `O12` `O13` **C** The tiltwing blend ran backwards: the branch lacked its `1 -`, and the game's hover end is 0.18. Fixed in code (`InverseLerp(1, 0.18, t)`); before it read 1.0 wing-borne. Not re-flown.
- `H5` `O9` **C** Two of three rotorcraft sank at a fixed 0.60 collective; `HoldCollective` owns it now. Still unmeasured: a hover on every rotorcraft and the loaded jet (a card cannot set stores).

## The game
- `P1` `P2` `X1` `X2` `X18` **E** The game has NO G governor (`GLimiter` is dead code), and over-G hurts the pilot (above 20 g), never the airframe. High G is the readout of a departed aircraft. Do not add a G limiter.
- `P3` **E** The game's alpha limiter is off above corner speed. The mod's guard is the only one there.
- `P4` `X24` **E** `aeroPartCount` never falls, and `dmgFrac` is 0 on every aborted capture. The damage signal is the abort line; the detach ratio is subtree size, not a count.
- `P5` **C** The canard remap that latched off after an engine failure is gone since game 0.35.

## The instrument
- `I1` `I2` `I3` **E** The rig does not drift, labels are right, arms alternate, and a drone flies the same law as the player.
- `I8` `I9` `I11` **E** Scatter grows with distance from the world origin (slope 0.88, 12 of 12 pairs). `terminalOffDeg` and the g metrics measure that; `fixedWindowOffDeg` and `rmsPointingErrorDeg` do not. The ring layout cut the spread between lanes 24x. Beyond about 50 km only those two and `aoaPeakDeg` survive.
- `I10` `I12` `O15` `X33` **C** Placement kills: large displacements (fixed in v0.97.2), then a non-zero FIRST placement on a moving-wing airframe (fixed in v1.0.4). Never speed: 440 m/s without a teleport survived 10 of 10.
- `I13` `I14` `L20` **C** Game 0.35 merges far aircraft into simple physics; `KeepComplex` holds at 10 and 16 lanes. R55 is void.
- `I4` `I5` `I6` `I7` **E** Three early instrument faults are fixed. Extra lanes cost frame time more than linearly (8 to 10 lanes: 13x the slow frames). Oblique cards are not saturated.
- `X27` **X** "Replicate 1 is a normal replicate": it flies from the spawn, and it once turned a null into a 30 % win.
- `X21` `X4` `X14` **X** "Wobble episodes count modes" (they were entry transients), "`iPitch` = 0 proves the reset" (it is 0 anyway), "33 ms frames are the stop signal" (they cannot occur here).
- `X19` `X20` **X** `oblique-6-dwell` ranks airframes: its four legs are four conditions. The drift follows Vmax/corner, not thrust.
- `X25` **X** R39's `stol-*` is STOL data: it flew 340-381 m/s.
- `X32` `X36` `O16` `X16` `X3` **X** The altitude deck is only the spawn height. "Every turn-rate A/B was diluted 4x" named a card that never flew one. Two early claims about coverage and an entry trim.
- `X28` `O14` **C** A player's file was unreadable on a comma-decimal system; fixed in v1.0.1 (`Inv`). The warm-up arm works.
- `O10` **O** Does the law ever move the nose AWAY from the demand? Derivable from `off` in the corpus, no flying.
- Blind spots: `off` is written in 0.02° steps, so accuracy below 0.04° cannot be compared; the law cannot see mass or inertia, only measure a roll lag.

## Do not propose again
Attacked and killed in the first review (reasons: `git show v1.3.0:LAW-WEAKNESS-MAP.md`, R1-R27).

- "Airframe identity sets the score", "no probed parameter explains the ranking", "pitch and yaw lack authority scaling": artefacts of a mid-transient metric and ten data points.
- "The ranking is not live speed", "the metric samples the transient, the 30 s order differs": the late numbers are below the resolution floor.
- "The envelope map is one point", "the worst regime is a big reorientation below the nose", "the 45° push": the demand was not what it was read as.
- "The `arm` window fails on 8 of 8": two different windows averaged.
- "A 15x down-step spread": censored values, 1.4x on a sound metric. "It rolls and pulls instead of pushing": not at 6°.
- "`Darkreach` sat off with g to spare": the filter selected exactly that.
- "The reversal gate fires on the wrong plant", "`PEffRevThresh` mixes two populations": sign error, and one mechanism.
- "`schedFloor` is a per-plane constant": it is the end of a schedule on each plane's own ceiling.
- "10 effects on a null A/B", "replicate scatter is not the noise floor": lanes had moved, distance explains it.
- "`settleTime95` is a noise gauge", "one universal azimuth closure", "a limit cycle on `Darkreach`", "a hunt that came and went on `FastBomber1`", "`gPeak` would flip a verdict": each half right, wrong cause.
- **"Cap the gain in the fine cone at high speed."** Built and replayed: it cut the bad file 3.9x and squashed healthy fast turns 2.1-5.2x.
- "The `iGate` sawtooth shows carry-over": any step makes it.
