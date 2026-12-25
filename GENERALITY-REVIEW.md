# One control law for all airframes: the audit

The rule (CLAUDE.md, Conventions): one algorithm for every airframe at every load and speed. Gains key off values probed from the game's own
components and off live state, never off a per-plane constant. This file lists where the code still breaks that rule. Numbers are permanent;
closed findings and all evidence: `git show v1.3.0:GENERALITY-REVIEW.md`.

**Two flight models.** Findings marked *old* are about the model with `LiftVectorLaw` off, which stays in the mod as the backup.

## The pattern to copy
- **Probes that fail softly** supply the airframe: pitch-rate limits, g and alpha limits, helicopter authority, tilt or nozzle gauge. A miss falls back to the behaviour without it.
- **Physics does the scaling:** `bank = atan(omega * V / g)` makes one gain right at every speed; `omegaMax = gLimit * 9.81 / V` caps demand at what the plane can fly.
- **Measured, not assumed:** effectiveness comes from commanded against achieved rate, so load, damage and air density show up for free.
- **Relative, not absolute:** AoA margins are fractions of the probed limiter.

## Four questions for every new gate or gain
1. Is it a constant that suits one airframe? Then probe it or measure it.
2. **Can the command this term gates move this term?** A live signal inside its own feedback path is a loop gain dressed as a measurement
   (finding 13; `debugtests/loopaudit.py` checks it).
3. **Is it expressed in the frame where the gated command acts?** A pull turns the nose about body-right, so "would pulling help" is a body-frame
   question. A roll gate on "is the target below" must not change when the aircraft rolls.
4. For a term that moves a *target*, do not judge it by the servo output that *holds* the target (finding 16: called inert, it was worth 55-58 % of the error).

## Live findings
| # | where | what is wrong | what would fix it |
|---|---|---|---|
| 1 | *old*, pitch | The error term is a raw stick command tuned by feel, with `qSched`, the AoA schedule and `_pitchEff` patching it at low speed and load | A desired rate divided by the probed `omegaMax`, as helicopters have |
| 2 | *old*, pitch | `_pitchEff` measures effectiveness but only scales that raw term, and it is a latch (`L16`) | As 1 |
| 3 | helicopter yaw | `ChaseDamping`, a fixed-wing constant, sits on top of the game's own rate loop (0.3 s of lag, so it adds phase lag). `_iYaw` leaks, so it cannot null a steady bias (`H7`) | Needs a recording of the reported rudder swing first |
| 4 | helicopters | `kHelo = 2.0` assumes about 0.3 s of inner-loop lag for every type; R225 fits 0.2-0.8 s, `QuadVTOL1` slowest. With `HeliPitchLaw` off the real pitch gain also grows with speed (`H8`) | Scale it by the lag measured from commanded against achieved rate |
| 5 | *old*, roll | No roll term knows the airframe's roll authority or the dynamic pressure. No harm shown: the 2 Hz roll cycle players reported did not come back in a script, and a crossed test found no speed dependence (`O11`, `X34`) | `_rollAuth`, which the lift-vector model already uses |
| 6 | helicopters | `HeliForwardSpeed` / `HeliHoverSpeed` (60 / 20 m/s) are the same for every type. What changes the behaviour is the game's weathervane starting at 40 m/s | Probe `yawWeathervaneMinSpeed` / `MaxSpeed` on the same object `ResolveHelo` reads, with today's numbers as the fallback |
| 10 | everywhere | Fixed time constants (`aoaLead`, `aoaRateTau`, `hrTau`, `predFloor`, slew limits). They shape the loop, not one plane | Watch only: scale one if an airframe misbehaves |
| 15 | *old*, yaw | `_yawWeak` means "the error did not close", not "the rudder is weak", and its 6 deg/s is absolute. It fades 57 % of the yaw command in a steady turn | Divide by `omegaMax` |
| 18 | AoA schedule | It starts at 0.6 of a ceiling that has two clamps in absolute degrees, so it bites at 5.1° on a 10° airframe and 13.8° on a 27° one (`N1`). Its floor is not the fault, and a relative floor gained nothing (`L50`) | Make the 4° and 6° clamps fractions of the limiter, after `alpha-pullup` has flown twice: the 4° one stops an AoA pump on the trainer |
| 19 | tiltwing | `heliBlend` follows the tilt command, which follows the throttle, so at 70 m/s and low throttle the bank channel can be fully off | Blend on dynamic pressure and measured effectiveness, with the tilt as one term |

## Closed
7 (fine boost is off by class for rotorcraft: left as it is), 8 and 9 (one speed floor, one law), 11 (`eAlign` slew sent the wrong sign across a reversal:
**limit the rate of a signal only where it really jumps**), 12 (turn-rate gate and lead floor), 13 (the below-nose gate keyed on signals its own output moves),
14 (`>=` against `>` at the `_pitchEff` threshold), 16 (`lateralHold` railing; the lift-vector model has no such hand-off), 17 (`AlignRateLead`: no effect in flight).
