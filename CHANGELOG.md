# Changelog

All notable changes to WT Mouse Aim. Versions are the `PluginVersion` in `WTMouseAimPlugin.cs`
(the single source of truth); each release is published via `release.ps1`.

## 1.4.16 (2027-01-01)

- New switch, on by default: `SteadyRudder`, "Steady rudder in heavy aircraft" (#104). Players' samples show a loaded `CargoJet1` swinging its nose 3 degrees to both sides of a still target. The rudder should fade out on an
  aircraft that rolls this slowly, but the measured roll response also read a stick that was coming off, far too high, so after every turn the rudder came back. It now learns from a held stick only. Drones show no cost on seven other aircraft (B156), but none ever swung (B153): the gain is unproven.
- `HeliBankLead` is on by default, the maintainer's decision over two small misses in B155 (a loaded `QuadVTOL1` settles 0.5 s later after 20 degrees, 7 degree steps of `UtilityHelo1` hardly change). It eases the pull while the bank of a turn comes off (it held the angle of attack where the roll stick does nothing), its lead is exact at steep bank, and it leaves a moving aim circle alone. Flown by drones
  (B155): 45 degree turns end 1 degree past the target instead of 4-10 on `UtilityHelo1`, empty or loaded, and 4.5 instead of 10 on `AttackHelo1`. Following a moving target is unchanged, replays of players' aim are equal or better.

## 1.4.15 (not released, part of 1.4.16)

- New switch, off by default: `HeliBankLead`, "Helicopters stop their turns on target". A helicopter in fast flight rolls out of a turn as early as its own measured roll response needs. Flown by drones (B152): steps of 20 degrees
  go 0.5-1.8 degrees past instead of 2.5-4 on `UtilityHelo1` and `AttackHelo1`. Off because `QuadVTOL1` settles up to 1.3 s later and 45 degree turns are not better everywhere.

## 1.4.14 (2026-12-30)

- Shared flight samples: one that ends with parts of the aircraft shot off is no longer sent, unless the player marked it. Damage shows up to a second after the warning.

## 1.4.13 (2026-12-30, went out as part of 1.4.14)

- **An aircraft that starts rocking from wing to wing on a still target settles again** (`RollLearnPeak`, "Steady wings on target"). The mod learns how quickly an aircraft rolls and steers
  harder when it is slow. In a quick rocking the roll lags the stick, so it read as far too slow, the steering went to its hardest and kept the rocking going. It now compares the recent
  peaks of stick and roll. Replayed on players' samples the reading recovers within seconds of the rocking. Drones show no harm (B151), but none of them rocked before either: not proven in flight.

## 1.4.12 (2026-12-30, went out as part of 1.4.14)

- **Fly Level is gentle in a helicopter, and in a jump jet on its nozzles.** Switched on in a climb it threw the nose 20 degrees down within two seconds. It now lowers the nose by at most
  6 degrees a second and still ends in level flight. Aircraft that fly on their wings level off as before. Flown by drones (R264): the nose drops half as fast, the climb still stops. Two other ways (1.4.9, 1.4.11) were flown and dropped (B149).

## 1.4.10 (2026-12-30, went out as part of 1.4.14)

- The self-test can take off from a runway (`autorun.ps1 -SelfTest -Takeoff`). Only in our own build.

## 1.4.8 (2026-12-30, went out as part of 1.4.14)

- Test drones can move the nozzles of a jump jet during a card and use Fly Level. The mod itself is the same as 1.4.7.

## 1.4.7 (2026-12-28)

- Test drones can carry cargo, so the hover brake of 1.4.2 is now tested loaded (B147): with 54 tonnes the VL-49 swings 5 degrees past a 45 degree turn instead of 22, the UH-90 stops on it
  instead of 47 past. The mod itself is the same as 1.4.6.

## 1.4.6 (2026-12-28, went out as part of 1.4.7)

- **Helicopters in fast flight point at the target, not beside it** (`HeliYawTrim`, "Helicopters aim true in fast flight"). Above 40 m/s the game turns a helicopter's nose into the airflow, and
  the nose came to rest 0.3 to 1.4 degrees to the side of a still target. The mod knows the size of that pull from the aircraft itself and now holds against it. Flown by drones (B146):
  the SAH-46 stops 0.1 to 0.9 degrees from the target instead of 0.4 to 2.4, the VL-49 gets closer too, the UH-90 is unchanged. Hard turns are as before.

## 1.4.5 (2026-12-28, went out as part of 1.4.7)

Only what the mod notes about a flight; the steering is unchanged.

- **More flight samples, after a new yes.** Up to 10 per session instead of 3, and up to 3 of the same kind instead of 1. Also when the nose swings past the aim circle or cannot reach it, and
  with slip, engine nozzle angle, weight and frame rate. Whoever shares samples already is asked once, and keeps the old limits until they agree.
- The low-speed "yaw-wag" warning counts swings of the nose, not of the pedals. A helicopter's pedals reverse while its nose turns smoothly: of 20 samples with this warning one was a real wag.
- The "persistent-miss" warning no longer counts a plane that stands on the ground or already turns as hard as it can. Both counts are lower from here on for that reason alone.

## 1.4.4 (2026-12-28)

- **Jump jets follow the target while they stand on their engines** (`NozzleGuard`). The stall protection compares the nose with the flight path. That says nothing when the engines carry the
  plane, but it still blocked the way to the target, and in a steep climb on the engines it pulled the nose the other way. It now counts only what the wing can carry at that speed. Flown by drones
  (B141 to B143): in a slow steep climb the VT-7 and the EW-25 sank to the height floor on all eight flights with the old steering, on none with the new. The FS-20 barely changes: its stall limit is
  higher. With the nozzles back the steering is the same as before. Not flown by hand yet.

## 1.4.3 (2026-12-28, went out as part of 1.4.4)

- **The cockpit view follows the marker again next to mods with an outdated camera patch.** One mod's patch for an older game version made ours fail too, and the cockpit view stayed the
  game's. Ours now sits one step earlier, on the function that calls it.
- A modded helicopter without a flight computer can no longer be mistaken for a ground vehicle: rotors are also looked for in the aircraft's engine list.
- Usage stats: an aircraft with a broken rotor or propeller blade no longer counts as wobbling or turning slowly either. The game does not count blades as parts, so 1.4.2 missed them, and
  an unbalanced rotor shakes the aircraft several times a second whatever the steering does. Helicopter wobble counts are lower from here on for that reason alone.

## 1.4.2 (2026-12-26)

- **Helicopters and tiltwings stop a hover turn at the target** (`HeliYawBrake`, "Hover turns stop on target"). They swung past it and back: 28 degrees on a 45 degree turn with the
  VL-49, 22 with the UH-90, 6 with the attack helicopter (R230). The mod asked for a turn it could not stop in time. It now aims at where the nose would come to rest, with the turning
  strength the aircraft has shown, so load is covered. Fast flight is unchanged. Flown by drones (B140): under 1 degree past the target on all nine
  pairs of aircraft and turn, where the old steering went 2 to 40 past and the UH-90 never settled. All three settle sooner. A loaded VL-49 is only modelled.
- Usage stats: an aircraft that has lost a part no longer counts as wobbling or turning slowly, and sends no flight sample for it. Most samples of the CI-22 and one of the T/A-30
  were aircraft tumbling after a hit. Wobble counts from here on are lower than before for that reason alone.

## 1.4.0 (2026-12-26)

Two steering fixes found in players' flight samples. Both are on, each with its own switch in F1.

- **Helicopters and tiltwings stop bobbing** (`HeliPitchLaw`, "Calmer helicopters"). The mod turned the wanted pitch rate into stick with the game's g limit, which is only a cap; the
  real scale is the rate a full stick stands for. So the pitch gain grew with speed and passed the point where it swings by itself. In turns it also pulled 3 to 10 times what the turn
  needs. Twelve pairs of helicopter and recorded aim: the nose changes direction 65 % less and stays 29 % closer to the target, on all twelve (B130). No harm in slow flight or the hover (B132).
  Fast and with a still aim, the UH-90 pumped by itself about twice a second and now stays still; a small step takes 0.9 s instead of 0.45 (B137). The VL-49 of the player who reported it is
  calmer on replays, but its own pumping was only reproduced in a model. Not flown by hand yet.
- **Steadier wings near the target** (`SteadyMarkerRate`). A slow hand moves the marker in small steps, and at speed each one became bank. Within 3 degrees of the target, fading out to 8,
  the marker's speed is now smoothed over 1 s instead of 0.35 s: 22 to 36 % less rocking on ten planes, with the same accuracy (B125),
  and 21 % less on six recordings of players who got the wobble warning (B136).

## 1.3.3 (2026-12-25)

Getting along with other mods, found through the usage stats. Nothing here knows any mod by name.

- **Free-look keeps working when another mod breaks our camera hook.** One outdated patch on the same game function makes every later one fail too. The mod then still took the mouse
  for a view it could not turn. It now takes the mouse only while its own camera code really runs, and the log names the mods that patch the same function.
- **The mod leaves vehicles alone.** Tanks and boats from other mods use the aircraft controls, so mouse aim worked against their driver. It now steers only what can fly: a flight
  computer, a rotor, or enough wing to carry the weight. Anything it cannot read counts as an aircraft.
- **Shared keys are pointed out.** When another mod uses the same key, the on/off and recording messages say which one, and the log lists all of them at start.
- Usage stats: a turn is counted 3 seconds after it ends, so swinging past the target can be seen. Before, most of it came too late to be counted.

## 1.3.2 (2026-12-25)

- The two ticks in the usage stats question are drawn as [X], because the game's own tick is a grey dot that hardly shows whether it is on.

## 1.3.1 (2026-12-25)

- **One question about usage stats instead of up to three:** Yes or No, with two ticks for more detail and flight samples, both ticked at first. Players who share already see only
  the ticks they have not answered, and No keeps things as they are. `Share more detail` is now a switch in F1.
- Turning the stats off also forgets the answer about flight samples, so turning them on again asks again. It did not when samples were on.

## 1.3.0 (2026-12-25)

- **F8 recordings start 15 seconds before you press the key**, so you can record something after it happened.
- **"That felt wrong" key (F9) and flight samples**, only after a yes of their own. The 15 seconds before and 5 seconds after a wobble, a mid-flight switch-off or the key are sent at the
  next game start, at most three per session, without position, heading or time. They can be flown again by the test drones.
- **A longer list of usage stats**, only after a new yes: minutes with the mod off, warnings and turn results per aircraft type, the limits the mod read from each type, the kind of system, the IDs
  of other BepInEx mods, and a session's first mod error right away. Players who agreed before 1.3.0 keep sending the old list until they answer. README and `PRIVACY.md` list all of it.
- Turning the stats off forgets every yes. The reset button leaves all privacy settings alone.

## 1.2.3 (2026-12-25)

- **Fix: mouse aim on systems without `user32.dll`** (found through the usage stats, one player on 1.1.1). The mod reads the pointer through that Windows library; when it cannot be
  loaded, every frame failed and the mouse did nothing. It now falls back to the game engine's own mouse axis, with the cursor locked, and counts it once per session.
- **An error in the mouse code also gives you the stock controls back.** The safety net of 1.2.0 only covered the flight controls.
- **The usage stats send less.** `gameVersion` is the number only: mod loaders add codes and mod names to the text, and most codes came from a single player. Settings are rounded to two digits.
  They now count what only went to the log: an aircraft the mod cannot read, and the name of a patch that failed. One failed patch no longer stops the ones after it.
- **`PRIVACY.md`**: why the mod asks for stats and what is promised about them. `USAGE-TALLY.md`: the public totals.

## 1.2.2 (2026-12-24)

- **In free-look, the target reticle stays where it was on your screen** and moves with your view. In 1.2.1 it jumped to the screen centre, which in third person is on your own plane.
  In third person, turrets point at it too while you look around.

## 1.2.1 (2026-12-24)

- **In free-look, the target reticle is in the middle of your view**, so you select what you look at. In 1.2.0 it stayed on the aim circle as long as the circle was in view.
  It keeps its full colour there; the game fades its own near the gunsight.

## 1.2.0 (2026-12-24) — aim circle, airbrake key, turrets, and two fixes

- **Fix: the aim circle no longer drifts by itself** (issue #5). The mod puts the mouse pointer back in the middle of the screen every frame and
  read the distance from the point it asked for. On some PCs, probably through display scaling, the pointer lands a pixel beside it, which
  read as mouse movement on every frame: 1.8 deg/s at 60 fps and default sensitivity, the rate in the player's video. It now measures from where the pointer landed.
  If the pointer may not reach the middle of the main screen, it uses the middle of the area it may move in.
- **If the mod breaks, you get the stock controls back.** In the cockpit the mod switches the game's own controls off, so an error on every tick
  left no controls at all (0.68 on game 0.35, most likely issue #8). After 10 failed ticks in a row (0.2 s) it stands down, says so, and the on/off key tries again.
- **Aim circle:** size and colour are settings now, it grows with the screen resolution (it was 26 px everywhere), and it is dashed while frozen in free-look.
- **An arrow at the screen edge** shows where the circle is when it is off the screen or behind you.
- **A line from the nose to the circle** (`HUD/AimLine`), and **the nose cross is a small plane** with wings and a fin that banks with yours (`HUD/PlaneSymbol`). Both on by default, each with its own switch.
- **Slower aim when zoomed in** (`Aim/ZoomSlowdown`, default ON): the circle crosses the screen at the same speed at any zoom.
- **Recentre key** (`Aim/RecentreKey`, no key by default) puts the circle back on the nose.
- **Targets are selected at the aim circle** (`Aim/TargetReticleFollowsAim`, default ON). The game selects what is within 100 px of its own reticle, which sat at the
  screen centre, away from the circle. The reticle is now on the circle and no longer fades out near the gunsight; when the circle is out of view it is at the centre.
- **Turrets follow the aim in third person** (`Aim/TurretsFollowAim`, default ON; backlog #88, idea from oguzdeler, PR #10): every turret of the selected weapon,
  with a dot where each one points, green on target. The game only did this in the cockpit, and still does it there with your view.
- **The brake key opens the airbrakes in the air** (`Control/BrakeKeyAirbrake`, default ON). The game opens them at zero throttle, so holding the key cuts the
  throttle and letting go gives it back. Not on helicopters, in auto-hover, or below takeoff speed. `COIN` and `EW1` have neither airbrakes nor split surfaces: there it only cuts the throttle.
  `Control/AirbrakeOnly` (default OFF) opens them with the engine running: only the airbrakes and split surfaces read a zero throttle. Other players do not see them open then.
- The flight law is unchanged.

## 1.1.1

- **Fix: in cockpit view, holding the right mouse button no longer makes the camera jump** (issue #6). The game kept adding mouse
  movement to its own view angles while the mod steered the view; they are now kept on the view shown. Found by oguzdeler (PR #10).
- **Looking around in the cockpit is as fast as aiming**: both use `Aim/MouseSensitivity` and `MouseSmoothing`, as in third person already. The
  game's own view sensitivity no longer applies to the mouse there while `CameraFollow` is on. Look sticks and hats, the Center key,
  target padlock and head tracking are still the game's.
- **`overshoot` in the anomaly log and the usage stats counts only while the marker is still.** It also fired whenever the pilot moved
  the marker away: all 10 in one hand-flown recording (R181). Counts from 1.1.0 and older are not comparable.

## 1.1.0 — new flight model

- **The aircraft flies to the marker in a new way, on by default** (`Control/LiftVectorLaw`, "New flight model" in F1).
  Instead of separate bank, pull and push rules that could work against each other, it works out one direction to pull in
  and rolls to it. Targets below the nose are reached in about half the time and the old rocking there is gone. In the
  maintainer's blind comparison it won 9 of 10 pairs, the tenth a slip of the vote key. The old law is one switch away.
  Helicopters and Fly Level are unchanged. Everything since 1.0.6 ships with it; the sections below have the details.
- `IntegralStallGate` is ignored while the new flight model flies: settings files from 1.0.6 still have it on, and the two
  were never flown together.
- **Usage stats, only after a yes** (`Privacy/UsageStats`, default OFF, asked once in the main menu). One message per game start
  about the session before: minutes per aircraft type, flight model, changed player settings, anomaly and error counts, versions,
  clean exit, under a random ID. README, "What the mod counts", lists every field.

## 1.0.14 (unreleased) — lever: one lift vector instead of competing channels (default OFF)

- **Fix: 3rd-person free-look with the right mouse button on Nuclear Option 0.35** (player report). The game now re-locks the
  cursor on every frame RMB is held, which zeroed the mouse movement the mod's camera reads. The mod skips that refresh while
  it is reading the mouse and no menu is open. The "Free Look" key was not affected.

- **New A/B lever `Control/LiftVectorLaw`, default OFF (law unchanged).** Replaces the bank target, coordinating pull,
  below-nose suppressor and roll-to-align blend with one wanted lift vector, `L = V·w + g·up`. Roll puts body-up on `L`;
  below the nose it pushes wings-level or rolls over and pulls, whichever is faster by a live time-to-close estimate.
  Pitch closes the error in the plane of symmetry and is fed the flown turn's own pitch rate. Pitch P/I/damping, the AoA
  gates, `qSched`, yaw and the output slew are unchanged. Rotorcraft, Fly Level and airframes without a fly-by-wire
  probe keep the shipped law. Why: hand-flown R100 parked ~10° above a target below the nose with push and coordinating
  pull equal and opposite, and B48 (`LAW-LEDGER.md` L53) showed that removing one term only moves the balance point.
- Second pass, from two adversarial reviews and the 10-airframe sim (after B51 took off): a target far to the side and
  slightly low no longer leaves the aircraft wings-level (the two modes now cover every demand); the lateral demand is not
  capped by the shipped 72° bank clamp and closes as fast as the vertical one on large errors; no turn pull while
  inverted, and it fades near the alpha limit; the roll-response measurement is bounded and ignores manual roll. While the law flies, the measured
  pitch effectiveness relaxes toward 1 when there is no command to measure (as `PitchEffRelax`): in R103 the latch held
  it at 0.15–0.5 on `FastBomber1`, `COIN`, `CAS1` and `trainer` and cut the pull the law relies on.
- Third pass, after B53/B52 (`LAW-LEDGER.md` L57): when the alpha limit cuts the pull, a mostly sideways error is turned onto
  before it is climbed onto (`Darkreach` fell behind in a steady turn).
- Fourth pass, after B54/B55 (L58): in a real turn the bank target runs smoothly through 90° instead of being held shallow and
  then jumping (slow wallow on `Fighter1` and `COIN` behind a target drifting down and sideways); near the target bank and roll
  react more gently (`Darkreach` rocked at 0.35 Hz); the turn's pull gives way to a target sinking away.
- Fifth pass, after the maintainer's own flight (R108, L59): with the target mostly below, the law chooses between pushing and
  rolling over once and keeps to it, instead of swinging the bank between +135° and -135°; with the target far to the side or
  behind it no longer pushes nose-down while it is still rolling toward it.
- Sixth pass, after B58 (L60): with the target more than 100° off the nose it rolls straight to the pull plane and holds that
  until within 45°, without holding height (a weak turner would level out and lose its speed), instead of following a slowly moving bank target that turned back when the marker passed behind.
- Seventh pass, after B60 (L61): while the target is mostly below, the marker's own downward speed counts, so the aircraft no
  longer starts to roll upright each time it catches up with a target that keeps sinking.
  **Ninth build**, from an adversarial review: a target just past straight down no longer flips the wings from side to
  side; the next far turn starts the short way round instead of repeating the last one's direction; it stops pushing
  at a target that rolling reaches sooner; with flight assist off the turn's own pull uses the right stick scale.
  **Tenth build**: it stays rolled through the short pauses of a hand dragging the marker down in bursts.
  **Eleventh build**: the turn's own pull lets go when the marker is a degree below the nose, so slow downward drifts
  no longer leave the nose sitting high. **Twelfth build**: only close to the marker, so big moves keep the pull; and the
  bank target moves no faster than 70 % of the aircraft's own roll rate (120 deg/s at most). **Thirteenth build**: it
  rolls upright sooner after a quick flick down, and the pitch stick no longer chatters in hard, fast turns.
  **Fourteenth build**: near the target it still rolls at full speed while far from upright.
  **Fifteenth build**: it no longer starts a roll-over for a target less than 6 deg away.
  **Sixteenth build**: it follows a climbing marker instead of trailing it by 2 to 4 deg (up legs 2.3 to 0.3 deg in flight).
  **Seventeenth build**: a sinking one is no longer followed, that push cost `FastBomber1` and `Darkreach`.
  **Eighteenth build**: it no longer rolls the long way round (284 deg for 67) when the marker is flicked across while
  inverted, and the rudder is damped near the target, where `CargoJet1` swung 5 deg side to side on a still marker.
  **Nineteenth build**: a little less of that damping, it cost slow and heavy aircraft up to 0.7 s. It does not stop the
  `CargoJet1` swing at 95 to 108 m/s (R162).
  **Twentieth build**: on an aircraft that rolls slowly, the rudder eases off when it is not closing the error, as in the old
  law. That stops the `CargoJet1` swing: 5 to 7 deg before, under 0.15 deg now (R165).
  **Twenty-first and twenty-second build**: it eases off only near the target, within 15 and then 8 deg. Further out the rudder
  helps, and without it `Darkreach` was slower onto targets below and rocked for 2 to 3 s on one hand card (R169, R171, R173). At 8 deg that rocking is gone and `CargoJet1` still settles (R174, R175).
- **Crash protection** (`Control/CrashProtection`, F1 Flight, **experimental, default off**: the maintainer still felt it work against the pilot, 2026-12-23): when the flight path leads into the ground or a hill, it rolls
  the wings level with that ground, so the pilot can pull straight away from it: over a slope that falls to the left it tilts left. A building, or a hill you are already steering clear of, does not hold the wings: you can turn away from it (R181). It never pulls up by itself. `Control/CrashProtectionSeconds` (default 0.5, 0.5 to 6) sets
  how early. Worked out for each aircraft from its speed, g limit and measured roll rate. It never starts a roll-over that has no room below, and
  rolls an aircraft left upside down upright. Ordinary low flying is untouched. Off with the gear down. It replaces the height rule of the
  seventeenth build (never released), which kept the wings level whenever it was low. Header `crash=`, `crashSec=`, and a 79th recording column `crash`.
- **Left upside down, it stays upside down.** Let go of the stick past 120 deg of bank and it flies on inverted, at any height, until
  the marker is well above the nose or far to the side, or you roll it back. The `ShowDebugHud` line names both modes.
- `ShowDebugHud` also names what `LiftVectorLaw` is doing and draws rings around the nose where its rules change.
- Harness build only: a blind comparison of `LiftVectorLaw` with the shipped law (Home starts and swaps, PageUp / PageDown / End vote).
- **`Control/LiftVectorPushG` (default 2)**: its negative-g limit. No effect while the lever is off.
- Header `liftVec=`, `liftPushG=`. While armed, `bWt` = 1 means rolled over and pulling, `coordPull` and `bSup` read 0,
  and `ffP` carries the turn's own pitch rate. No new columns.

## 1.0.13 (unreleased) — lever: turn feed-forward from the bank flown (default OFF)

- **New A/B lever `Control/PitchTurnFeedForward`, default OFF (law unchanged).** Adds the stick for a level turn's body
  pitch rate at the bank flown, `w = g(n - 1/n)/V`, `n = 1/cos(bank)`, scaled by the probed rate-per-stick
  (`_rpsRefNow`), and damps `pitchRate - w`. Reads no marker motion (the L48/L49 objection to PitchRateFeedForward).
  Gated off past the probed g-limit's bank, inverted, on rotorcraft, without a probe, in Fly Level, and when
  PitchRateFeedForward is armed. Why: R95 (`LAW-LEDGER.md` L51) showed the steady banked-track lag is held by the error
  term alone. Header `pitchTurnFF=`; the `ffP` column records it. Row B50.

## 1.0.12 (unreleased) — lever: no coordinating pull below the wing plane (default OFF)

- **New A/B lever `Control/CoordPullLiftSide`, default OFF (law unchanged).** Scales the turn's coordinating pull by
  `clamp01(1 + asin(local.y)/1°)`: full pull with the target at or above the wing plane, none once it is 1° below.
  Why: the v1.0.11 columns showed the pull, not a starved error term, brakes the pushover on 28° down-diagonals
  (R96, `LAW-LEDGER.md` L52, backlog #82) and carries the slow-roller roll-in climb (R95, L51, #84). Header `pullLift=`;
  the `coordPull` column records the faded pull on both arms.

## 1.0.11 (unreleased) — the capture records why the stick moved

- **Four new CSV columns (74 → 78):** `pErrTerm`, `coordPull`, `ffP`, `yawAssistW`, the parts of the pitch command
  (`pipeline/IMPROVEMENTS.md` #3). Recorder only: the law is unchanged, and the public build writes the same columns.
- Tooling, no DLL change: `debugtests/clauses.py` (the standard A/B verdict), `harness/battery.py` (the six-card
  ship gate), `pipeline/qedit.py` (atomic queue writes), and `index-captures.py --check` no longer flags clock stalls
  on A/B warm-up replicates.

## 1.0.10 (unreleased) — less overshoot when a long descent turns into a climb

- **`IntegralStallGate` is OFF by default** (ON since v0.83). It was measured A/B on fixed-wing for the first time
  (R91, `LAW-LEDGER.md` L46): on a long below-nose leg it cuts the standing error by 5–21 %, but it winds up a nose-down
  push and carries it into the next climb — the overshoot at the reversal grows on 7 of 10 airframes (CAS1 0.63 → 2.15°)
  and it accounts for about half of the bank rocking on the climbing legs (Fighter1 2.9 → 5.1°). It only acts on that
  kind of manoeuvre. Maintainer decision, 2026-12-22.

## 1.0.9 (unreleased) — the pitch feed-forward is off again

- **`PitchRateFeedForward` is back OFF by default** (it was ON in 1.0.8, never released). On the oblique drift card,
  the most player-like stimulus in the grid, it enlarges the existing ~5° bank oscillation on the climbing legs (Fighter1
  5.3 → 7.8°, the 0.2–0.5 Hz bank share 0.13 → 0.57) and worsens the descending leg on three airframes, separated on
  4 of 4 replicates (R86, `LAW-LEDGER.md` L42). Its gains on a steady banked track (L31) are real; the likely cause is
  that it reads the marker's motion against the aircraft's live up-axis, so the aircraft's own rocking feeds back into
  pitch. The lever stays for a v3. The 1.0.8 law is otherwise unchanged.
- **`PitchRateFeedForward` v3 (lever, still OFF).** Reads the marker's motion against a slowly filtered up-axis (1 s)
  instead of the live one, so the aircraft's own rocking stops feeding back into pitch. Cards `e9v3-*`.

## 1.0.8 (unreleased) — the nose keeps up with a moving target in a turn

- **`CoordPullFlownBank` (A/B lever, default OFF).** Sizes the turn's coordinating pull from the bank actually
  reached instead of the bank being rolled toward, so a slow roll into a turn no longer climbs ~2° above the target
  (R81/R83, `LAW-LEDGER.md` L35/L38, §7 #84). OFF is bit-identical.
- **`PitchRateFeedForward` is ON by default.** In a banked turn tracking a moving marker the nose used to trail
  the target by 0.7–1.45° (body-vertical), because the only source of the turn's pitch rate was the error itself and
  the pitch damping resisted the very rate the turn needs. The law now asks the pitch FBW directly for the marker's
  pitch rate (v2: marker jumps ignored, rate smoothed twice). Measured on 8 airframes at 0.95× corner (R76,
  `LAW-LEDGER.md` L31): the vertical lag goes to ~0 and the azimuth lag to ×0.22, with no stick reversals, no added
  stick noise and no change in g. On 6° marker steps it does nothing (R79, L33: 6 v 6 replicates, every metric
  within arm A's spread). Not yet flown: below corner speed. Set it OFF in F1 for the pre-1.0.8 law.

## 1.0.7 (unreleased) — the harness runs itself; the cursor is left alone when the game is not focused

- **`PitchRateFeedForward` v2 (A/B lever, default OFF).** v1 took the banked-track lag to ~0 (R73, L28) but added 2 Hz
  stick noise and a Darkreach roll-in over-pull, and on steps the marker jump kicked the stick 0.35–0.55 and doubled
  the elevation (R74, L29). v2 drops any raw marker-rate sample faster than the aircraft's full-stick pitch rate and
  low-passes the FF rate a second time (0.3 s). Cards `e9v2-pitch-ff-sweep`, `e9v2-pitch-ff`. OFF is bit-identical.
- **`PitchRateFeedForward` (A/B lever, default OFF).** The pitch twin of the shipped marker-rate feed-forward: ON
  asks the pitch FBW directly for the marker's body-pitch rate (`rate / rpsRef` of stick) and damps only the nose's
  rate relative to the marker. Target: the 0.7–1.5° banked-track lag (R57), without integrator state (L24).
  Cards `e9-pitch-ff-sweep`, `e9-pitch-ff`. OFF is bit-identical.
- **`BelowSuppressClosureGate` v3 (A/B lever, default OFF).** v2 released late and partly (R75, `LAW-LEDGER.md` L30).
  v3 decides once, when a manoeuvre starts, from how much of the error is sideways: a diagonal below-nose target is
  released from the first frame, a target straight below keeps the shipped suppression. Card `oblique-28-bsg3`.
  OFF is bit-identical.
- **`BelowSuppressClosureGate` v2 (A/B lever, default OFF).** v1 failed (R71, `LAW-LEDGER.md` L26): it armed during
  holds, so every step started with the suppressor already released, and the pure-down step rolled to ~80° and
  retreated. v2 builds the release only outside the fine cone, after 1 s there, resets it inside the cone, and
  releases only on a clear stall (health < 0.5). Card `oblique-28-bsg2`. OFF is bit-identical.
- **`BelowSuppressClosureGate` (A/B lever, default OFF, backlog #82).** R66 (`LAW-LEDGER.md` L23) showed the
  below-nose roll suppression causes the ~3× slower close on below-nose targets (time to 2° ×0.42–0.74 without it,
  7 lanes), but removing it costs roll crossings on two airframes and slows two others. ON keeps the suppression
  while its pushover is closing and releases it, once per manoeuvre, when the error would take longer than ~3 s.
  Card `oblique-28-bsg`. OFF is bit-identical.
- **`PitchTrueIntegral` (A/B lever, default OFF).** `YawTrueIntegral` v4 on the pitch fine integrator, body frame
  (held park gate, wind boost and leak fade, 10/s opposing bleed). Target: the banked-track lag, which R65 (`X42`)
  showed is body-vertical, where no yaw integrator can reach. Card `e8-pitch-int-sweep`. OFF is bit-identical.
- **`YawTrueIntegral` v4 (A/B lever, default OFF).** v3 failed too (R64, `LAW-LEDGER.md` X41: responsiveness ×0.75,
  still 2 yaw stick crossings on `obUR6` for Fighter1/SmallFighter1). Two leftovers fixed: the park test is held
  ~0.5 s before it opens (it read ~1 at every hunt turning point), and the opposing-error bleed is 10/s, so the
  bias carried from the previous leg is gone before the nose moves. Card `e7v4-yaw-int`. OFF is bit-identical.
- **`YawTrueIntegral` v3 (A/B lever, default OFF).** v2 kept the offset cut (R60: ×0.56) but still added
  yaw stick crossings on `obUR6` and a `Darkreach` hunt (`LAW-LEDGER.md` X38): the 4× fine-cone wind fired on
  the entry overshoot. ON now applies the wind boost and leak fade only while the error is parked
  (`|d|azErr|/dt|·1 s < max(|azErr|, 0.1°)`). Card `e7v3-yaw-int`. OFF is bit-identical.
- **`YawTrueIntegral` v2 (A/B lever, default OFF).** v1 cut the standing azimuth offset 56–90 % but
  failed its stability gate (`LAW-LEDGER.md` L19): integrator carry-over after an azimuth reversal, and a
  decaying hunt on `Darkreach`. ON now also bleeds `_iYaw` at 2/s while it opposes an error above 0.5°,
  the state both failures share. A `yawEff`-scheduled wind rate was considered and dropped: R54 puts
  `Darkreach` 5th of 10 on `yawEff`, speed and closure rate. OFF is bit-identical.
- **Drone ring at 5 km for every fleet size (harness).** `LaneM` 6000 → 1950 m, so 16 lanes sit on the
  5 km floor instead of a 15.4 km ring: about 3× less float-grain noise at spawn (R35: `gJitterG` tracks
  origin distance at r = 0.948). Neighbours can now overlap turn circles; `nearM` flags a near pass.
- **Two capture columns, 72 → 74:** `yawCapped` (the yaw demand hit `omegaMax`, freezing `_iYaw`) and
  `nearM` (metres to the nearest other harness drone, −1 = none or the public build).
- **Harness drones stay on full physics at any distance (harness build only).** NO 0.35 merges an
  uncrewed aircraft into simplified physics past 22 km from the camera, and re-placing a merged
  aircraft loses it. R54 lost every lane placed past 22 km (58 of 58), which voided the `ob-dwell`
  cards on 8 of 10 lanes. `DronePhysicsLodPatch` refuses the switch for drones only, which is what
  0.34.1 did for every local aircraft (`LAW-LEDGER.md` L19). The game also only un-merges a freshly
  spawned aircraft within 15 km of the camera, and a 16-lane ring sits at 15.4 km, so R55 flew all
  160 captures merged (L20). `TestDrone.KeepComplex` now un-merges every drone after its first step.

- **Two spent A/B switches deleted, one new one armed (harness-facing; the public law is unchanged).**
  `MarkerRateFeedForward` and `AlignRateLead` are gone from the cfg and hard-wired ON, which is what
  every release since v0.78/v0.85 flew; an old cfg line with either key is ignored. Their cards
  `e1b-align-lead` and `e3-marker-ff` are deleted with them. New `YawTrueIntegral` (default OFF,
  backlog #81): the yaw axis has no true integral, so the nose parks 0.07–0.41° short on a hold, and
  NO 0.35's softer FS-12 yaw (FBW `yawTightness` 4 → 1) made that 2.6× worse on `Fighter1`
  (`LAW-LEDGER.md` G10). Cards `e7-yaw-int`, `e7b-yaw-int-dwell`.

- **Player-facing: the F1 menu is regrouped (display only).** The public build shows five categories in
  menu order: Mouse Aim, Flight, Camera, HUD, and Diagnostics (advanced). That is 21 rows by default
  and 18 more under "Advanced settings" (`FlyLevel/Enabled` stays, as an advanced Flight row; the plan's merge was skipped). Each visible tooltip is now one or two plain sentences. The
  history several of them carried was never in this file, so here it is:
  - **v0.48 / v0.50 `ManualReorients`:** while free-look (RMB) is held *and* a manual axis is past
    `ManualDeadzone`, the marker is dragged onto the nose, so releasing holds the new heading instead of
    pulling back to the old aim point. While aiming (no free-look), manual input never moves the marker.
  - **v0.49 `ManualHandoffTime`:** a global hard handoff. Any input on any axis turns the whole
    instructor off until this long after the last input, so a stick-stir can't be grabbed back between
    nudges. 0 restores the per-axis blend.
  - **v0.50 `ManualHandoffAimTime`:** the hold used instead while aiming. Default 0, so steering resumes
    on release and still eases in over `ManualReturnTime`.
  - `GLocFadeEnabled` exists because controls die at `pilotStrength < 0.2` in every view, while the
    game's own blackout effect is first-person only. `CursorLogging` prints our `Cursor.visible`/
    `lockState` beside `CursorManager`'s cache on each regime change. `MaxAimAngle` hides the cone ring
    above 89°. `ControlRotorcraft` covers collective aircraft (`takeoffDistance == 0`): the mod flies
    cyclic and tail rotor, and the collective stays on the throttle.
  - The mouse ×0.1 normalisation is documented at `AimRig.PixelToAxis`.

  The 38 rewritten player tooltips are shared by both builds, so the harness build shows them too.
  The 49 law gains, A/B levers and log thresholds sit in one folded category, "6 · Developer internals
  (leave alone)", and their tooltips open with a leave-it-at-default notice. **No Section or Key
  changed**, so no saved value resets and no card pin or arm breaks. The harness build has null tags:
  its menu keeps today's sections and the internals keep their full text. Only the section order
  follows the regrouped binds. `debugtests/test-f1-menu.py` asserts the tagging and the category order.

- **Law (refactor, bit-identical by construction):** `ApplyEvolvedLegacy` no longer recomputes the
  turn-rate demand (settle-exit ramp → marker-rate feed-forward → achievability cap → atan bank) from
  `azErrPred`/`omegaMax`; it receives Apply's `bankTR`, the only copy now. Same float ops in the same
  order, so nothing flown changes; the "LOCKSTEP" comments that kept the two copies equal are gone, and
  `MarkerRateFeedForward` is read at one site (lever sites 8 → 7, `test-arm-schedule.py`).
- **Harness: time scale + clock check.** `autorun.ps1 -TimeScale k` (1–8) runs the game clock at k×,
  sidecars record `timeScale`/`fixedDeltaTime`, and `index-captures --check` flags a capture that ran off
  the requested speed or stalled. **2× (R50) and 3× (R52) are certified** against the R48+R49 baseline.
  4× (R53) matches too, but it runs the main thread at 85–92% with 10 lanes and its frames slow to
  18–27 ms, so it fails the check. Each CLOCK row is now a flag, and a sped-up capture fails if its
  median frame exceeds 18 ms. `--check` exits 1 on any flag, and autorun then reports `status: flagged`
  and exits 1.
- **Player-facing:** mouse-aim now only captures the cursor while the game window has focus.
  `SetCursorPos` warps the OS pointer regardless of focus, so a game that keeps updating in the
  background pins the desktop pointer to screen centre after an alt-tab. **Seen only in the harness**
  (R45, `runInBackground` forced on); whether stock play updates while unfocused is unverified, so the
  edit is defensive. Needs a hand-flight before release: alt-tab out and back, cockpit and orbit. Unfocused now uses the
  visible-pointer regime, the same rule the game's own `CursorManager` applies (`AimRig.Update`).
- **Harness only (compiled out of the public DLL):** `harness/autorun.ps1` + `TestDrone.AutorunInit/Tick`:
  boot into WTM-Range via the game's `-autoHost`, fly a `ScenarioBatchQueue`, write
  `BepInEx/wtm-autorun.done`, quit, then index and archive. Gated on the `WTM_AUTORUN` env var.
  The script keeps `mouseaim-run.txt` past the corpus maximum: the 0.35 reinstall had reset it to 1,
  which would have filed new batches under old run tags (R2, R3).
- Autorun hands the host's own `-autoHost` jet wholly to the game (`PilotPlayerStatePatch.HostIdle`):
  no chase, no cursor, no anomaly lines from a seat nobody is in.
- **Harness: NO 0.35's physics LOD.** Uncrewed aircraft now spawn merged and flip complex/simple by
  distance from the camera (15/22 km). Autorun's camera rode the host's unflown jet off the ring, so
  R46/R47 mostly flew the merged model, which departs. `FreezeHost` pins the camera at the ring centre.
  Every flip is now logged, and `simple=`/`camM=` are stamped on each `# entry` line. Autorun also
  stops drawing the world (`cullingMask = 0`) and uses a 640x360 window.
- First harness flight on 0.35.3 (R45, interrupted, archived as `R45-partial`): 10/10 drones spawned,
  0 refused, 0 exceptions.

## 1.0.6 — Nuclear Option 0.35 (Unity 6), and the first public release since 0.68

> **Public release.** Builds and loads on Nuclear Option **0.35.3** (Unity 6000.3, BepInEx 5.4.23.4,
> ConfigurationManager 18.4.1). The test harness is **compiled out** of the shipped DLL. No gain, gate
> or schedule changed; the one law change is forced by the game (the canard inversion, below).

**What 0.35 broke, and the fixes.** Checked against a fresh 0.35.3 decompile, every type and field the
mod reaches by reflection, and the bodies of the six patched methods. Two breaks:
- **`RelaxedStabilityController` is gone.** The game deleted the KR-67 Ifrit's relaxed-stability pitch
  remap: `Aircraft.FilterInputs` now hands the stick straight to `ControlsFilter.Filter`. The mod's v0.57
  canard probe and `InvertCanardRemap` undid that remap, so with it gone they had nothing to undo. Both
  are **deleted**. The CSV keeps its `canOk` column, written as a constant 0, so it is still 72 columns
  and `captures.db` keeps its schema. Ledger `P5` is moot.
- **`Loadout.weapons` → `Loadout.mounts`.** A loadout station can now carry cargo, so each `Mount`
  wraps either a `WeaponMount` or a cargo load. The recorder's loadout sidecar reads `.mounts[i].WeaponMount`,
  and skips cargo stations as it skips empty ones.

Unchanged and verified: `ControlsFilter.FlyByWire`, which only gained a controls-lock multiplier and a
public `Get/SetGLimit` (`gLimitPositive`, `alphaLimiter` and `alphaLimiterStrength` are still the
reflected names). `HeloControlsFilter` is byte-identical. Every camera field the mod reaches through
`Traverse` is still declared on its own class. `PilotPlayerState` now pins `pilotStrength` to 1 for
non-living pilots. 0.35.0 → 0.35.3 changed none of the classes the mod touches. Unity 6 marks
`Rigidbody.velocity` obsolete, which costs warnings only: the property still forwards to
`linearVelocity`.

**The harness is not in the public DLL.** `TestDrone`, `ScenarioPlayer` and `PlayerSpawn` are excluded
unless the build passes `-p:Harness=true` (the csproj), and every call site elsewhere sits under
`#if HARNESS`. That covers the hotkeys, the run board, the `Drone`/`Sandbox`/`Scenario` config sections,
the card checkboxes, `TestDronePatch` and `PilotThrottlePatch`. Players cannot spawn or teleport anything
in any form (NOMNOM §4). `release.ps1` refuses a DLL that names any of the three types, and finds the
user-local .NET SDK when the `dotnet` on PATH has none. The recorder's `frameMs` now reads
`WTMouseAimPlugin.FrameDt`, sampled in `Update` in both builds, and gives the same value as before.

**For players coming from 0.68.0** (everything below shipped in between; see each version's entry):
- **Rotorcraft:** the v0.58 helicopter rate normalisation never actually ran until 1.0.0 (ledger `H1`).
  1.0.5 fixed an inverted tilt-wing blend that zeroed bank authority in forward flight (`O13`).
- **Fixed-wing:** the below-the-nose roll-to-align loop was positive feedback (0.85). The two defects
  behind the sustained-turn lag were fixed (0.83). A `>=` boundary in the pitch-effectiveness floor was
  corrected (1.0.5, `#20`).
- **Bug reports:** captures and logs are written in invariant culture, so a comma-decimal locale no
  longer produces unreadable files (1.0.1).
- Several A/B levers exist in F1 with defaults that reproduce the shipped law exactly. Leave them alone
  unless you are testing.

## 1.0.5 — two confirmed bugs shipped, four hypotheses armed, and the wobble finally gets a card

> **Control-law change.** Two default-behaviour fixes (both provable bugs), four A/B levers whose
> defaults reproduce v1.0.4 bit-for-bit, one CSV column **renamed** (8: `targetBank` →
> `targetBankDead`; count stays 72), and six recorder-derived metrics withdrawn as unresolvable.
> Nine new cards. Nothing speculative changes what the aircraft feels like unless a card asks.

**The framing this release exists to fix.** `LAW-LEDGER.md` `G9` reports no fixed-wing regression
across eleven releases, v0.96.0 → v1.0.3. Read honestly that also says **no fixed-wing improvement**:
every batch since R41 was a diagnostic or a self-audit, and the maintainer's two actual complaints —
it *wobbles*, and it feels *less responsive and accurate than it should be* — had never been put on
the rig. This release ships the two bugs we can prove, arms the four hypotheses we cannot yet, and
writes the first cards in the grid aimed at the complaints rather than at a corpus artefact.

### Shipped as default behaviour — both provable bugs

- **O13 — the tiltwing blend was inverted.** `tiltFrac` read the game's *already-blended*
  `Lerp(0.18, 1, tiltAtSpeed)` output raw, so `heliBlend` measured **1.0000 sd 0.0000** wing-borne
  (9,602/9,602 rows) and **0.1820 ± 0.0002** at hover — backwards. `tBankE *= (1 − heliBlend)` was
  therefore exactly **0**: bank-to-turn was deleted in forward flight and fully active in the hover.
  Now `Mathf.InverseLerp(1f, 0.18f, ·)`, which inverts precisely that range — the endpoints are the
  game's own constants, not tuned values. Pre-registered prediction, recorded **before** the fix:
  **0.000 / 0.998**; the change computes 0.0000 / 0.9976.
- **The placement kill (`I12`).** R44 established the predictor as a non-zero **anchor** placement on
  a variable-geometry airframe — `dz = 0` anchors **0/32** fatal, `dz = ±1500` **31/31**, Fisher
  p = 4.1e−5 — not speed (`X33` refuted; 440 m/s gave 10/10 clean with the deck at zero). Spawn
  *already* used the card's `startAlt`, so `DroneAltDeckM` was the sole manufacturer of the
  displacement. New `TestDrone.DeckSpreadFlown` collapses the deck to 0 whenever a card declares a
  `startAlt`, feeding the deck count, `RingRadius`, `DeckOf`, `deckOff` and `DeckText` from one
  resolver so it cannot be half-applied. The ring geometry gets *more* honest: a two-deck fleet was
  being charged for a 3-D separation the placement then deleted, leaving cross-deck neighbours 5.20 km
  apart against a 6 km `LaneM`. `MoveAssembly` untouched.
- **#20 hygiene** — `>=` → `>` on the `PEffRevThresh` floor branch (`X5`). Moves 0.45% of corpus
  rows, all at the boundary; cannot regress anything.

### Armed, defaults unchanged — four A/B levers

All are `ConfigEntry<bool>` in `Control`, default `false` = v1.0.4 bit-for-bit, swept via a card's
`armToggle`, and printed into the capture's `# config` header so a capture states its own arm.

- **`PitchEffRelax`** — *the largest live defect found this cycle.* `_pitchEff`'s else-branch is a
  hard **latch**, not a floor: `Max(_pitchEff, PEffRevThresh)` returns *exactly* `_pitchEff` above the
  threshold, so the filter update becomes `+= k·0`. The measuring gate (`|cmd| > 0.05`) is open on
  only **5.3%** of rows, so the estimator freezes a **lag** sample — `ach/cmd` starts near 0 on any
  step and climbs to 1 on a *healthy* airframe — and holds it for ~95% of the flight. `pEff < 0.95`
  on **97.4%** of 48,085 rows across 10 airframes; one leg freezes at **0.606 while the plant
  delivers 1.048 of commanded rate**. Downstream `pErrTerm *= _pitchEff`, so pitch demand runs at
  **0.47–0.80 permanently**. Arm B relaxes toward 1 while the gate is closed — *no command, no
  evidence of weakness*. Handing the filter `1f` selects the existing release branch, so the decay is
  the filter's own tau: no new constant, no new state, measuring branch byte-identical. Verified not
  to restore authority in a departure (a departure is a large-command regime, so the gate is open and
  the 0.10 s attack tau is live: a reversed plant drops `_pitchEff` 1.0 → 0.026 in 0.4 s on **both**
  arms).
- **`AoaSchedFloorRelative`** (#45) — `schedFloor` as `Clamp01(aoaFade / aoaCeil)` instead of an
  absolute 0.3. Direction deliberately left open: the relative form gives a lim-10 `Darkreach` 0.47
  against a lim-27 `Fighter1`'s 0.26, so arm B gives the *departing* airframe more residual demand.
  Consistent with `K3`, against R32's reading — both outcomes are pre-registered as informative.
- **`LeadFloorContinuous`** (#14) — the `predFloor` clamp corner as a smooth asymptote. Bounds, sign
  and the v0.52 relay guarantee verified numerically across a grid; `f'(0) = −0.9999993`, so small
  leads are unchanged to first order.
- **#21 needed no knob** — the rail point already *is* `Control/EvolvedAlignHoldDeg`
  (`lateralHold = clamp01((|azErr| − 2.5)/5.0)`, i.e. `S2`'s measured 7.5° rail). Note
  `ScenarioPlayer.ResolveArm` casts to `ConfigEntry<bool>`, so **only bools are ABBA-sweepable**; a
  float lever is varied by pinning it in two cards flown as one selection.

### Instruments — six metrics withdrawn, one built, one column renamed

- **`outR` was measuring the quantiser.** At `{0.000}`, its settled-window sd is **1.18 print steps**
  with a median of **6 distinct codes**, and 83.9% of windows span under 3 steps — yet it published a
  confident `wobbleFreqHz` on **15.1%** of segments. `wobble{Episodes,FreqHz,Coherence}Out{R,P}` stop
  being written; `outR`'s are re-expressed on **`rollRate`** (4.88 steps, 21 codes) and `outP` is
  **deleted with no replacement** — its rate twin `pitchRate` measures worse. The guard is
  root-cause, not a hand-picked list: `WOBBLE_MIN_QUANTA = 3` withholds any frequency/coherence
  metric whose settled window spans under 3 print steps of that column.
- **#33, the retreat integral, shipped** — `retreatDeg`, `retreatEpisodes`, `monotonicityIndex`,
  derived from `off` alone with no CSV change. The entry transient is excluded by dropping the
  leading run of *shrinking* rises (a transient is by definition a decay), reusing `OFF_FLOOR_DEG`
  rather than a tuned constant. Validated on the `S5` pair: `elDn` **3.09 ± 3.12°** against `elUp`
  **exactly 0.000 on 15 of 15**; independently on `rotor-bistab`, where `monotonicityIndex` reads
  −0.061 vs +0.411 while `settleTime95` reads exactly backwards.
- **CSV column 8 renamed `targetBank` → `targetBankDead`.** No live law has written it since v0.60,
  yet it was still the `over-roll` anomaly's reference and the `[anomaly:trail]` dump's `tgtBank`
  field. On `place-390`, **17.6%** of rows read < 0.05° there while the live `tBankE` reads > 2°.
  `DetectAnomalies` no longer takes the parameter at all, so it cannot be handed the wrong bank.
  Renamed rather than deleted: dropping it would shift every column index in 3,098 archived captures,
  whereas a rename makes stale offline code fail loudly.
- **The recorder is a 16 Hz decimation of a ~60 Hz loop with no anti-alias filter**, and the gap is
  not uniform (a 3-sample cycle). Because the autocorrelation lag is an integer, reportable
  frequencies land on a comb of `1/(k·0.0625)` — the corpus's 2,706 published values pile onto
  2.29 / 2.67 / 3.20 Hz **with empty bins between**. The default stays 20 Hz (`FlushRows = 50` counts
  *rows*, so a global raise would triple main-thread flushes and re-create the freeze `AutoFlush =
  false` exists to prevent); the two `slew-*` cards pin `Recorder/RecordRateHz = 60`, and the F1
  description now carries the trap.

### Cards — nine new, and the first ones aimed at the complaints

`e6-pitch-eff` (the `PitchEffRelax` A/B), `ob-dwell-2` (the hold-band instrument — a constant-rate
oblique drift that *parks* `|azErr|` at ~2.25° instead of stepping through it), `oblique-28` (the
`S5` below-nose limit cycle against an exact within-card mirror), `slew-r06`/`slew-r20`
(`OutputSlew` 6.0 vs 20.0), `sweep-r25`/`sweep-r45`/`sweep-r45c` (the responsiveness ladder), and
`place-anchor` (the placement regression card). 56.8 min of flyable batch.

### Docs — three standalone files deleted after their live content was moved

`WOBBLE-FINDINGS.md`, `INSTRUCTOR-LOOP.md` and their references. `X35` records why: the wobble doc's
central artifact was the dead `targetBank` column, its episode counts came from the detector that was
counting entry transients (318 → 5), and its authority readings were `authorityUsedFrac`-class —
all three corpus-wide invalidations landing on one document. Its conclusion fails independently too:
*"unstable at every speed 70–390 m/s"* against R43 flying **407–505 m/s clean 12/12**.

## 1.0.4 — the run board counts the whole batch, not just the fleet in the sky

> Harness only. **No control-law change, no recorder columns added, moved or removed.** Board and
> log text only; nothing that decides what a run measures moved.

`Scenario/ScenarioBatchQueue` has been able to fly N fleets off one key press since v1.0.0, but the
run board only ever knew about the fleet currently airborne. On R44's 14-entry queue that meant the
header read `38s left` while ninety minutes of flying was still queued behind it — the operator's
only progress instrument was reporting 1/14th of the run and saying nothing about the rest.

Three places now carry the batch, all off one new resolver:

* **`ScenarioPlayer.SecondsOf(cardSet)`** — per-drone seconds for a card-set *string*, with no
  aircraft in hand and no config write. Same two inputs `Preview` uses (`Card.Duration` summed over
  the selection × `ResolveRepeat` of `sel[0]`), so the pre-launch panel and the queue estimate cannot
  disagree about an entry. An unknown card name contributes 0 — `SelectRaw` already warns about
  those, and a panel that throws while it is being read is worse than one that under-reports.
* **The run board header** gains `fleet k/N   ~M:SS batch` whenever a queue is armed: the *measured*
  clock for the fleet flying plus an estimate for the entries behind it (`TestDrone.BatchAheadSeconds`,
  which adds each fleet's `max(3 s, stagger)` gap).
* **The pre-launch panel** gains an amber row — `queue N fleets  ~M:SS per drone total  entry 1 'x'
  flies first`. That last clause is a standing lie the panel had been telling: with a queue armed, the
  four rows above it preview `Scenario/ScenarioCardSet`, which `RequestLaunch` overwrites with the
  queue's first entry a moment later. The row now names what actually flies first.

The launch log prints the same total before the first fleet spawns, for the reason it already prints
the entry list: nobody watches an unattended queue, so a wildly wrong estimate is only findable if it
sits in the log beside the elapsed time that disproves it.

Estimates are **per drone** throughout — lanes fly in parallel, so an entry's wall clock is one
drone's plus the spawn stagger, and every caller says so rather than quietly padding.

## 1.0.3 — the test card is the single source of truth for every run parameter

> Harness only. **No control-law change, no recorder columns added, moved or removed.** Builds on
> v1.0.2's collective hold and dead-lane respawn; the run board fix matters more with respawn,
> since the row that shows a lane coming back is the row that was not drawn.


**A card whose meaning depends on unstated F1 state is not a repeatable experiment.** Two failures in
one week, the same shape:

* **`hs-hold`** was designed around `Drone/DroneAltDeckM = 3000` for its dynamic-pressure contrast.
  The live config held `0`. Nothing refused — the operator had to be told to hand-edit F1, and had he
  not been, the batch would have measured a different experiment and scored fine.
* **Batch R41's entire rotorcraft verdict was withdrawn** because `Control/HeliForwardSpeed` and
  `Control/HeliHoverSpeed` sat at stale v0.43 values that no card declared and no artifact recorded.

### The card owns every run parameter, and wins

The mechanism is the **existing** `config[]` array — no second schema, no new card grammar. What
changed is that it had only ever reached half the run:

| read | resolved by | why |
|---|---|---|
| per tick (`Control` levers, `ScenarioThrottle`, `ScenarioEntryFuel`) | `ApplyOverrides` **pins** the entry at card start | unchanged since v0.90 |
| **pre-spawn** (`DroneAltDeckM`, `DroneStaggerSec`, the `ScenarioForceEntry` entry gate) | new `ScenarioPlayer.DeclaredFloat`/`DeclaredBool` read the card's array **directly** | the fleet is laid out *before* any card starts, so there is no pin to read — exactly where `hs-hold` fell through |

Both share one grammar (`SplitSpec`), so `HeliHoverSpeed` and `Control/HeliHoverSpeed` are the same
key; both are fail-soft, falling back to the live value on an unparseable literal rather than throwing
on a hotkey path. `TestDrone.DeckSpreadM`/`StaggerSec` take the `Preflight` as an argument now, the
same rule `AirframeOf`/`AltOf`/`SpeedOf` have followed since v0.90.

`armToggle: "none"` is new and is not decoration: an absent `armToggle` and an empty one were the same
string, so a card that is simply not an A/B inherited whatever `ScenarioArmToggle` was left holding.
That is the R41 failure one field over.

### All 39 shipped cards migrated — to what they FLEW, not to the shipped default

Each now declares what it used to inherit: roster (the four `sweep-*` cards were falling through to
`DroneAirframe`), `repeat`, `armToggle`, and `config[]` pins for `ScenarioThrottle`,
`ScenarioEntryFuel`, `ScenarioForceEntry`, `DroneAltDeckM` and `DroneStaggerSec` — plus the
`HeliForwardSpeed`/`HeliHoverSpeed` pair on the four rotorcraft cards.

**The value is the one the corpus shows the card flew.** Declaring the shipped default everywhere was
the first attempt and it was wrong in exactly the way this release exists to prevent: the shipped
`DroneAltDeckM` is 3000, the live config held **0**, and a uniform 3000 would have split 35 fleets
over two decks and broken comparability with their own archived captures — silently, scoring fine.
`captures.db` (3083 captures, 33 batches) answers it directly: `entry_alt_from` on a run's **first**
placement is the spawn altitude, `SpawnAlt() + deckOff`. (`entry_alt_to` cannot answer it —
`PlaceOnCondition` snaps every lane to the card's own `startAlt`, so it is the declared number by
construction.) One altitude across lanes = deck 0; a symmetric ±N/2 split = deck N; and the knob did
not exist before v0.99, so any batch at v0.98.1 or earlier flew one deck whatever it reads today.

| declared | cards | evidence |
|---|---|---|
| **3000** | `alpha-pullup`, `place-noop`, `place-deflect` | corpus — R40 (v0.99.1): 10 lanes 6500…9500 about 8000 m; 2500…5500 about 4000 m; and `place-deflect`'s single lane at 2500 against `startAlt` 4000, the lower deck of a 3000 spread, pinned by its same-batch sibling |
| **3000** | `hs-hold` | design — never flown, and its own note requires the spread for its q-contrast factor (2500/5500 m, 59.5 vs 43.5 kPa, crossed with airframe) |
| **0** | the other 35 | corpus — R41/R42 flew every lane at exactly `startAlt` (spread 0); everything else last flew at v0.98.1 or earlier. `oblique-above-c` has never flown and takes 0 by design: it exists to match `oblique-below-c`'s **mean** altitude for a comparable mean q. `rotor-hover`'s and both `stol-*` notes already said *"SET `Drone/DroneAltDeckM` = 0"* — the corpus agrees with the card authors, and the shipped default disagreed with both |

The same test on the other knobs, from the `thr` recorder column over every capture of each card's
newest batch, `entry_fuel_to`, and the `# override` header:

* **throttle** — `alpha-sweep` flew `thr` 1.000 on every row of R39, not the 0.70 default:
  **corrected to 1.00**. Every other card matches what it already declared. The three declared hovers
  read 0.600, which is `TestDrone.HoldThrottle` and **not** evidence about `ScenarioThrottle` — a
  declared hover never applies it (`OwnInputs` bails at `EntrySpeed <= 0`). They keep 0.70 and their
  notes now say it is inert.
* **fuel** — all 2872 captures carrying an `# entry` line flew 1.0. Corpus-confirmed, not assumed.
* **ForceEntry** — every drone capture has an `# entry` line (so the placement ran) except the two
  R39 declared-hover captures, which skip placement by design. `true` stands.
* **stagger** — no header records it. The shipped 3 s stands; it is the one value in the inventory
  with no corpus evidence behind it, and this line is the record of that.
* **`HeliForwardSpeed`/`HeliHoverSpeed`** — the corpus flew **150/40**, the stale v0.43 pair, on every
  batch through R41, and 60/20 only in R42, after R41's verdict was withdrawn. The rotor cards keep
  **60/20**: declaring what the corpus shows would re-enshrine the configuration that killed the batch.

Every card whose declared value differs from the shipped default carries one sentence in its `note`
naming the value and the evidence, so nobody has to re-derive it from a 563 MB database.

`check-card.py` gained **CHECK 6**, which **FAILS** (not warns) a card that leaves any inventory
parameter undeclared; its lane/cost model reads the card's declared deck and stagger rather than the
globals, and the run-level "`DroneAltDeckM` applies to every card below" banner is gone, because it is
no longer true of a card that declares its own.

### F1 is the operator's panel again

Demoted to `IsAdvanced` with the description prefix `DEFAULT ONLY — THE TEST CARD OWNS THIS`:
`DroneAirframe`, `DroneSpawnAlt`, `DroneAltDeckM`, `DroneSpawnSpeed`, `DroneCount`, `DroneStaggerSec`,
`ScenarioRepeat`, `ScenarioArmToggle`, `ScenarioThrottle`, `ScenarioEntryFuel`, `ScenarioForceEntry`.
**Demoted, not deleted** — the bind is what a `config[]` pin resolves against, it is still the
fallback for a spawn with no card, and it is still the default the migrated cards declare verbatim.
Kept at eye level: master enables, hotkeys, logging/HUD, and `ScenarioCardSet`/`ScenarioBatchQueue`
plus the per-card checkboxes, which choose *which* card runs.

**Cards are browsable in F1.** Each card's enable checkbox now carries its whole definition — roster,
entry condition, replicate/arm schedule, every pin, and the segment layout — as hover text, built from
the card itself by `ScenarioPlayer.Describe`. Read-only by construction, and no new UI: it is a
`ConfigDescription`, which ConfigurationManager already renders.

### The run board shows every lane

`BoardMaxRows = 8` is gone. A 16-lane batch — the size `CountOf` clamps to and the size the shipped
fleet cards fly — showed half its lanes and hid the rest behind "…and N more", on the only instrument
that says whether a lane has silently stopped flying. `ScenarioPlayer.BoardRows` fits rows to the
**screen** instead; a degenerate row height shows everything rather than nothing, because a progress
instrument may fail long but never silently short.

### Checks

* **`debugtests/test-card-owns.py`** (new) compiles `CARD-OWNS` + `SPEC-GRAMMAR` and
  `CARD-OWNS-SPAWN` verbatim: declared beats F1 at every site, silence does not, both spellings
  resolve, unparseable falls back, null config/entry is skipped. Runs under `de-DE` on purpose — a
  card file travels, and `"0.40"` must not become 40.
* **`debugtests/test-board-math.py`** extended with `ROWS_CASES`: no truncation at 16 lanes on 720p,
  1080p or 1440p; the screen is still a limit on a short viewport; never 0 rows with lanes flying.
* **`check-card.py --selftest`** asserts CHECK 6 in **both** directions, and that a declared value
  beats the shipped default in every value the checker models.

## 1.0.2

**Two harness features that each recover a batch the old harness threw away — and one interaction
between them that would have quietly undone v1.0.1.** No control-law change: `ChaseController` is
untouched, no CSV column was added or moved, and a lane that never respawns flies byte-identical arms.

### The COLLECTIVE — a rotorcraft hover card gets its own throttle (R41 §5a)

`ScenarioPlayer.OwnInputs` *declines* the throttle when a card declares a zero entry speed, and that
is right: on a rotorcraft the throttle **is** the collective, so pinning one number at a hover
commands a climb or a descent rather than an entry condition. But declining left the axis holding
whatever the level-hold last wrote — `HoldThrottle`, **0.60** — and **one fixed collective is not a
hover for more than one airframe.** R41 measured the three-way split at exactly that value:
`QuadVTOL1` and `AttackHelo1` climbed at **+2.2…+5.7 m/s** while `UtilityHelo1` sank at **−25 m/s**,
lost 1.9 km in 78 s and aborted **16 of 16** replicates on the 500 m floor — leaving the whole
`rotor-hover` verdict resting on the one airframe that happened to hover. A card cannot fix it: the
throttle pin is read *after* that early return.

So `TestDrone.OnPilotStep` now reads the return — `if (!sp.OwnInputs(ac)) HoldCollective(d, sp)` —
and `HoldCollective` runs a **PI on the throttle axis**: altitude error → commanded climb rate
(through the level-hold's own `VsPerAltErr`/`VsMax`), then P for damping and **I for the trim**.

**The integrator is the design, not an embellishment.** The collective that holds a given rotorcraft
level is a different number for every airframe, and the ONE-LAW rule forbids writing those numbers
down — so the loop **measures** it. `Drone.Collective` is per drone, its steady state *is* that
lane's hover collective, learned from live vertical speed and re-learned as fuel burns off. Nothing
keys off a `jsonKey`, a mass or a rotor count. A P-only loop structurally cannot do this: it holds
altitude only where its fixed trim happens to *be* the hover value and droops everywhere else —
**89–282 m** off target with the integrator deleted, measured in `test-collective-hold.py`.

Three gates, and one of them is a deliberate rejection: a card is running; the card did **not** take
the throttle (which confines this to *declared-hover* cards — `rotor-transition` and every
forward-entry card keep their pinned throttle and are byte-identical); and the airframe is
collective-classed (`ChaseController._collective`). Gating on the live `_heliBlend` instead was
considered and **rejected**: it falls as forward speed builds, and a forward-speed runaway is exactly
the failure R41 §2 measured, so the hold would cut out precisely when the aircraft is diverging.
A card's declared hover does not move.

The target is the new `ScenarioPlayer.CardAltM` — the altitude the placement **actually wrote**, not
`startAlt`, which is optional and would disagree the moment a card omits it — falling back to the
drone's spawn altitude when no placement has landed. Fixed-wing lanes and crewed flight are
unaffected by construction: the only caller is the drone seam and the write sits past `!_collective`.
**No new CSV column** — `thr` already records the commanded throttle.

Guarded by **`debugtests/test-collective-hold.py`**, which compiles the `COLLECTIVE-HOLD` region
verbatim: 11 one-step cases pin the **sign** and the shipped gains (an inverted collective term does
not wobble, it flies the aircraft into the ground), and 6 closed-loop cases fly a first-order
rotorcraft for 120 s whose hover collective the loop is **never told**, over 0.35–0.90 — the ONE-LAW
property asserted rather than argued.

### A lane that loses its AIRCRAFT is respawned for the rest of its replicates (#51)

v0.99.1 made an abort end the **replicate**, but only where the airframe survives (the altitude
floor). Where it does not — a part fell off, the pilot was killed, the game removed the unit — the
lane still ended, because there was nothing left to fly the queue with. R41 lost **6 captures** that
way (5 `Darkreach` + 1 `EW1`).

**The lost data is the smaller half.** Replicates are armed ABBA and indexed by the lane's own
position in its own queue, and that sequence is balanced only when the lane flies **all** of it. A
lane of 9 that dies during replicate 3 stops there — and nothing warns, because `SetUpArmSchedule`
prints the schedule the lane *intended* to fly and `compare-runs.py` pools whatever arrived. That is
the R21 confound ABBA exists to kill, reintroduced by one airframe losing a wing.

Three pieces, and the seams are chosen so neither file learns the other's job:

- **The question lives in the card player.** `OwedFrom(qi, queueLen)` is the resume index — always the
  replicate *after* the one that died, so the dead replicate stays an abort with its own truncated
  capture and nothing is flown twice or skipped. `OwedBy(aircraftId)` answers from the **live cursor**
  when the suite is still nominally running, and from a stashed `_owed` when a fatal abort already
  nulled `_queue` — which the damage abort does `IdleDespawnSec` before anything despawns the drone.
- **The answer is PULLED by the harness**, at the instant a drone leaves the registry.
  `TestDrone.LaneLost` is called from **both** removal paths and, in both, **before `ForgetState`** —
  which is what destroys the answer. It refuses outright for anything reporting a `Player`.
- **The respawn reuses the lane path, whole.** `LaunchLane(slot, resumeAt, respawns)` is `LaunchDue`'s
  body split out and given the slot as a parameter, so a replacement returns on its own azimuth, deck,
  airframe and per-lane entry speed, through the same envelope gate. A second spawn site is the one
  thing that would make the resumed capture non-comparable with the ones the lost aircraft wrote.

**Bounded, and loudly.** `MaxLaneRespawns = 2`: R41's `UtilityHelo1` sank on 16 of 16 replicates and
an uncapped rule would have relaunched it sixteen times for nothing. At the cap the lane is declared
**OUT** in a warning naming the shortfall. `DespawnAll` sets `_cancelling` around its teardown loop —
the panic key is an abort, not a pause, and without it clearing the sky would be followed one fixed
step later by the fleet respawning itself. Captures self-identify with **`respawn=N`** on the
`# entry` line, emitted only when non-zero, so undamaged captures stay byte-identical and
`index-captures.py` simply grows an `entry_respawn` column on the ones that need it.

### The interaction: a resumed replicate is anchor-capturing, and v1.0.1 would have scored it (X27)

**This is what integrating the two features actually cost, and it is the reason for the release
note.** v1.0.1 closed #55b by making replicate 0 a warm-up armed as neither — it is the placement
that **captures** the run anchor, so it flies from the spawn state with `snapBackM = 0` while every
sibling arrives teleported. A respawned lane resumes on **fresh metal**, and `StartSuite` sets
`_anchorSet = false` on every suite — so the resumed replicate is anchor-capturing too, in exactly
the same way, at **replicate 3 of 9**, where an index test cannot see it. Merged as written, the two
features would have restored #55b on a new path in the same release that closed it.

So the property is restated index-free, which is the form that survives:

> **No SCORED replicate may be ANCHOR-CAPTURING.**

```
ArmOf(i):            i == 0 ? -1 : (i >> 1) & 1
ArmOfRun(i, resume): i == resume ? -1 : ArmOf(i)          # resume == 0  =>  ArmOf, verbatim

fresh lane,   9 replicates:      . A B B A A B B A
respawn resuming at replicate 4: . A B B . A B B A        <- one scored replicate spent
```

`ApplyArm` indexes through `ArmOfRun` and **`SetUpArmSchedule` tallies through it**, so the schedule
printed before the resumed queue flies is the one the lane will actually fly, its `.` marks both
warm-ups, and the existing `UNBALANCED` warning fires on the shortfall. The suite-start line names
the resumed replicate as a warm-up in the same breath as the resume. **A shortened scored sequence is
never silent** — that was the constraint, not a nicety.

**The cost, stated because it is real:** a respawn spends one more scored replicate — a 9-replicate
lane that dies twice scores 6 of 8 rather than 8 of 8, against R41's actual alternative of **0**.
`compare-runs.py._anchor_replicate_filter` is unchanged and stays what it was: the analysis-side
**backstop** for the paths no arm reaches — an ungated card, a hand-flown capture, the pre-v1.0.1
corpus. The rejected alternatives (transfer the old anchor, fly the replicate twice, restart the lane,
gate on `!_anchorSet`) are recorded with their disproofs in `LAW-LEDGER.md` **X27** — the anchor
transfer is the one worth knowing about, because it is the obvious fix and it is *arithmetically
empty*: a respawn spawns on the same deterministic ring slot, so the new anchor lands where the old
one was and `snapBackM` reads ~0 either way.

Guarded by **`debugtests/test-lane-respawn.py`**, which compiles `LANE-CONTINUITY` and `ARM-SCHEDULE`
together and asserts the composed property: every queue index re-flown, **no scored row is the first
placement of its suite**, the cost is exactly one replicate per respawn (so a fix that unscored the
whole resumed tail fails too), and a lane that dies every replicate relaunches exactly twice.
`test-arm-schedule.py` gains the generalised stratum property and two source asserts — `ApplyArm`
must index through `ArmOfRun`, `SetUpArmSchedule` must tally through it.

## 1.0.1

**The mod has never been able to accept a bug report from most of Europe, and nobody noticed because
the failure looks like the user posting nothing.** Triage of the v0.68.0 Discord bundle
(`debugtests/DISCORD-V68-TRIAGE.md`) found five of six posted files unreadable for one reason:
**every number the mod writes was formatted in the ambient culture.** Instrumentation only — no
control-law change, no recorder columns added or moved, no behaviour difference on a dot-decimal
machine.

### Culture-invariant artifacts (#72)

String interpolation renders through `CultureInfo.CurrentCulture`, and nothing in this mod ever set
one — `grep -rn CultureInfo *.cs` returned exactly **two** hits before this release, both inside the
`.airframe.json` sidecar writer, which is precisely why the sidecar was the one artifact that
survived. So on `ro-RO`/`de-DE`/`fr-FR`/`es-ES`/… `ManeuverRecorder.Sample` wrote a **comma decimal
into a comma-delimited CSV**:

```
116,217,0,22,0,24,0,08,74,0,0,000,-4,1,…      # t=116.217 off=0.22 azErr=0.24 elevErr=0.08 phi=74.0 …
```

`analyze-wobble.py --digest` drops **1652/1652** and **849/849** rows — *"no data rows"*. Three
fields become six; the row count survives and the data does not. The same bug hit the `# config`
header every offline tool parses (`sens=3,0 chaseDamp=0,25`), the `# fbw` header
(`maxPitchAngVel=0,9`), and **every `[anomaly]`/`[anomaly:trail]`/`[maneuver]` line**
(`t=134,883 g=9,3`), so the affected user could hand in neither a capture nor a greppable anomaly log.

**Fixed at the write paths, in two mechanisms, each chosen for what the site looks like** — and
*not* by setting `CultureInfo.DefaultThreadCurrentCulture` in `Awake`, which is the tempting one-line
version: that culture belongs to the whole Unity process, so it would restyle the **game's** own
HUD and menu numbers for every non-English player. A mod does not mutate process state it does not own.

- **`WTMouseAimPlugin.Inv(FormattableString)`** — one line, no new type — wraps sites with a fixed,
  countable set of pieces: the `# started`/`# stop`/`# cfg`/`# opened` header lines, `FbwHeader`
  (the `# fbw` header), the `[anomaly]` line, `[anomaly:trail]`, `[maneuver]`, and the
  `[fbw]`/`[canard]`/`[helofbw]`/`[seam]` probe lines.
- **A scoped `CurrentCulture` swap restored in `finally`** at the three sites where a wrap-per-piece
  would be a standing trap: `ManeuverRecorder.Sample` (the CSV row — **72 columns, was 45, and it
  will grow again**; enclosing the write covers the columns that do not exist yet, where twelve
  `Inv(` wraps would leave every future column one omission away from silently re-breaking the file),
  `Cfg.SnapshotString` (one return expression of a dozen concatenated pieces), and the verbose
  `[chase]` trace — that last one *only* works as a swap, because it mixes interpolation holes with a
  dozen bare `.ToString(f)` calls that render **before** interpolation and which `Inv()` therefore
  cannot reach.

**`ChaseController.Anomaly`'s `detail` parameter is now a `FormattableString`, not a `string`, and
that single word fixes all eight detectors with zero call-site edits.** An interpolated literal binds
to whichever type the parameter asks for, so `Anomaly("over-roll", $"bank={bank:0.0} …")` now arrives
**unformatted** and is rendered invariantly inside. This is the root-cause shape: a `string`
parameter could not have been fixed at `Anomaly` at all — by then the caller has already baked in the
ambient culture, and the fix would have had to be repeated at every detector and remembered at the
ninth.

Verified by reproducing the corruption under a forced `ro-RO`: pre-fix the three-field row splits
into **six**, both mechanisms emit `116.217,0.22,0.24`, the swap covers a bare `.ToString()`, and
`finally` restores `ro-RO` — so the invariant culture cannot leak into the game's formatting.

### The recorder no longer writes header-only files silently (#73)

Four captures in the same bundle had **zero data rows**. Three stamped the *same* `t=134,579` three
wall-clock seconds apart — `Time.time` frozen (paused / a menu open) — so `Sample`'s
`now - _lastSample < minDt` rate limiter never passed and the recorder wrote a header and nothing
else, three times in four seconds, while `[rec] done` cheerfully named a file that exists and has a
size. `Stop` now logs one **warning** when `_samples == 0`, naming the likely cause. The user finds
out at the moment of recording instead of when the analyzer says "no data rows".

**Not fixed here, and deliberately:** the `# entry`/`# override` header notes are built in
`ScenarioPlayer`/`TestDrone` and still format in the ambient culture. They are maintainer-side
harness provenance, they are `#` comment lines no parser reads as numbers, and they are outside the
files this change audited. Worth a sweep if the harness is ever run on a comma-decimal machine.

### Replicate 0 is a WARM-UP and is on neither arm (#55b)

`ArmOf(0)` returned **0**, so the first replicate of every lane flew arm A — on every ABBA card ever
flown. That replicate is not exchangeable with the others: **its placement is the one that CAPTURES
the run anchor**, so it cannot snap back to it. It flies from the spawn state while every later
replicate arrives teleported, decelerated and one card lighter on fuel. Measured on R41
`e1-below-suppress` / `FastBomber1` — replicate 1 entered `v=250→250 alt=6000→6000 snapBackM=0`
against `v≈352→250 alt≈2180→6000 snapBackM≈11000` for replicates 2–8, and scored **5.495°**
`terminalOffDeg` against **0.252–0.268°** for every other capture in that lane. Pooled, that one
capture read as a **30% effect** on a knob whose true effect is **0.2%** (`debugtests/R41-fixedwing.md`
§2). 12.5% of one arm, 0% of the other, and nothing warned.

```
ArmOf(i):  ((i + 1) >> 1) & 1        →  i == 0 ? -1 : (i >> 1) & 1
schedule:  A B B A A B B A           →  . A B B A A B B A
```

**Excluded, not balanced, and the alternative is not a preference — it is arithmetically
unavailable.** The anchor stratum is exactly **one** replicate per lane per run, and
`compare-runs.py` groups by (airframe, card, arm), so the lane *is* the unit of analysis. One capture
cannot be split across two arms, and alternating which arm receives it across *lanes* or *runs*
balances a pool nothing ever compares. Anything that leaves it armed leaves an unmatched flight
condition inside one arm. So it is armed as **neither**: `ArmOf` returns `-1`, `ApplyArm` assigns
nothing (the knob keeps its live value), and the capture self-labels `arm=-1` — which is what keeps
it out of a pool, since `compare-runs.py` only ever diffs 0 against 1 and `-1` is a third group.

**Consequence a card author must act on: it is `repeat − 1` that has to divide by 4 now.** A card at
`repeat: 8` scores seven replicates and cannot balance; cards want **5, 9, 13**. `SetUpArmSchedule`
tallies the warm-up on neither side, prints it as `.` in the `ARMS` line, and says so in the
`UNBALANCED` warning. **No shipped card was changed** — every `e*` card still declares `repeat: 8`
and will now warn rather than silently confound, which is the correct order of operations.

Guarded by **`debugtests/test-arm-schedule.py`**, which asserts the *stratum property* — "no scored
arm may ever contain replicate 0" — rather than the pattern, so a future rewrite of the sequence
cannot quietly reintroduce it; the pre-v1.0.1 form is carried as a counterfactual that must fail.
The analysis-side guard added the same day (`compare-runs.py._anchor_replicate_filter`, which
retro-fixes R41 and every earlier batch) is asserted to become a **no-op** on post-fix data, so the
two do not double-count.

## 1.0.0

**Four defects, and the first one is the reason for the version number: a whole branch of the control
law had never executed.** The v0.58 rotorcraft path was dead from the day it shipped, silently, for 40
versions and every rotorcraft capture in the corpus. The other three are the same shape one layer out —
a probe that fails soft, a sentinel that collides with a real value, and a column written after the
abort that would have made it non-zero. **Fixed-wing flight behaviour is byte-identical to v0.99.1.**

The unifying lesson, and it is the one to carry forward: **every one of these produced a plausible
artifact.** Nothing threw, nothing refused, nothing scored badly. A fail-soft probe that misses, a
declared zero read as a blank, and a damage column that is always 0 all print exactly like success.
That is why three of the four fixes ship with a *liveness* mechanism beside them rather than only a
repair.

### The v0.58 rotorcraft law had never executed. Not once. (#77)

`ResolveHelo` reads `_collective`, which `BeginFrame` latches — but it was reachable only from
`ResolveFbw`'s **aircraft-change edge**. On the drone path that edge fires from the recorder's `# fbw`
header write (`ScenarioPlayer.StartCard` → `Toggle` → `FbwHeader` → `ResolveFbw`), which runs **before**
that aircraft's first `BeginFrame`. So the probe hit `if (!_collective) return;` — and the edge was
**consumed**. `_heloOk` stayed false for the life of the aircraft, and the rate normalisation, the
authority bound and the tilt-angle hover regime never ran: rotorcraft flew the pre-v0.58 direct-P path.

It was the wrong edge for an input written after it, so the probe now carries its own trigger.
`ResolveHelo` records the `_collective` it ran under (`_heloProbedAs`, set as its **first** statement on
**every** path, including the early return and ahead of the `try`), and `ResolveFbw` re-probes when that
answer has changed. One bool compare on the hot path; it fires **at most once per aircraft**.

**Fixed-wing is byte-identical** — `_collective` is false at the edge and stays false, so the retry
never fires — and **the fixed-wing early return is kept deliberately.** `VTOLTrainer1` is a fixed-wing
VTOL; removing that return would start moving `heliBlend` on an airframe that has always flown with it
at 0. This is not dead code to be tidied away.

> **Data impact, and it is total. Every rotorcraft capture on disk measures the PRE-v0.58 law and must
> not be quoted as evidence about the shipped one.** All 48 in the corpus — proven by row-by-row
> reconstruction of `outY` against both candidate formulas (median 0.0005 stick units from the
> pre-v0.58 form) and by **zero** `[helofbw]` lines against 12 `[canard]` ones. See
> `debugtests/R39-rotor.md` §1a. Rotorcraft data starts over from here.

Checked offline by **`debugtests/test-helo-probe-order.py`** — two halves, the same shape as
`test-lane-frame.py`: the retry structure must be present in the source, and the trigger is transcribed
to Python and run over all three real call orders, **with the pre-fix trigger as a counterfactual that
must fail the drone case.** Without that counterfactual the test would pass against the bug it exists
to catch. No compiler sees a call order.

### Probe liveness — three new CSV columns, 69 → 72 (`fbwOk`, `canOk`, `heloOk`)

Every probe fails soft. That is the right contract and it is non-negotiable — but it is *exactly* why a
silent miss looks like nothing: the law falls back to the previous version's path and writes a perfectly
plausible capture. Establishing #77 took a row-by-row reconstruction plus a grep of `LogOutput.log`,
which is **overwritten every session**, and the probe's own log line sits *after* the early return that
was firing — so its absence was the only evidence, and absence is not greppable per capture.

Three bits at the end of the row turn that into `select heloOk from rows limit 1`:

| column | is | reads |
|---|---|---|
| `fbwOk` | `ResolveFbw()`'s **return** — the probe itself | 1 = the FBW block was readable, nothing more |
| `canOk` | the canard probe bound a `RelaxedStabilityController` (the `[canard]` line's `field=`) | 1 on the Ifrit only; **not** "the remap is live this frame" (that also needs engine-on and V > 30 m/s) |
| `heloOk` | the helo FBW resolved, Enabled and sane | **0 on a rotorcraft ⇒ that capture measures the pre-v0.58 law** |

`fbwOk` is deliberately **not** `Apply`'s narrower local of the same name, which is `this AND
!_collective` and therefore reads 0 on every rotorcraft. Two different quantities that happened to share
a spelling; the column is the probe.

Constant for a whole capture in every normal case, and that is fine — R40's dead-column invariant
withdraws an identically-zero column, and **an all-zero `heloOk` being withdrawn IS the finding.**

### Card entry conditions: zero is a value, not a blank (#80)

`startSpeed` and `startAlt` are the only two card fields whose physical range **includes** zero — 0 m/s
is a hover, 0 m MSL is the deck — and JSON's default 0 was indistinguishable from an absent key. Every
consumer resolved it as `v > 0f ? v : Cfg.Whatever.Value`, i.e. *"0 means the card doesn't say"*. So
`rotor-hover` declared `"startSpeed": 0`, `TestDrone.SpeedOf` read that as unset, and the fleet spawned
at `DroneSpawnSpeed`: **48 captures flown at 6–110 m/s in forward flight, climbing 80–1500 m, while the
card, the log and the header all said hover.** Nothing refused.

The fix is the sentinel, not the card. `Card.Unset = -1f` and `Card.Declared(v) => v >= 0f`; both fields
initialise to `Unset`. **Newtonsoft assigns only the keys the JSON carries, so the field initializer *is*
the absent value** — a missing `startSpeed` stays `Unset`, an explicit `0` stays 0, and the two are
finally different numbers. **15 sites converted.** Negative rather than NaN, because this model is
written back to disk by the card recorder and NaN round-trips as a non-standard JSON literal.

Three consequences worth naming, because each one is a place a declared zero would otherwise still break:

- **`EntrySpeedFlyable` now exempts a declared zero.** Its floor is `1.10 × Vstall` — a *wing's* number —
  and applying it to a hover would refuse every rotorcraft lane before it spawned. The exemption lives
  **inside the shared gate**, not at either call site, because the spawn velocity and `PlaceOnCondition`
  are the two writes of a speed to an aircraft and a copy of the rule is how they come to disagree.
- **Both entry tolerances gained a 3 m/s floor** (`SpeedTolMinMS`). A fraction-of-target tolerance
  collapses to ±0 at a hover, so a rotorcraft drifting the 1–2 m/s a hover always drifts would fail the
  gate on every check and log `ENTRY CONDITION NOT HELD` for a hover that is holding. 3 m/s is under the
  15% fraction from 20 m/s up, so no fixed-wing card moves.
- **`Preview` seeds its `Preflight` struct explicitly.** A struct's fields default to 0 regardless of
  what the *class* initializer says, so with no card selected — and on the catch path — 0 would have read
  as a declared hover at sea level and placed the fleet there.

**One marked exception**, `declared-zero-ok:` at `OwnInputs`, and the distinction is worth the line.
Everywhere else the question is "did the card **say**?", where a declared 0 is a real condition. There
the question is "is there a cruise for a fixed throttle to be the trim **of**?" — and at zero commanded
airspeed there is not: on a rotorcraft the throttle *is* the collective, so pinning it at a hover
commands a climb or a descent, which is the opposite of an entry condition.

Enforced by **`debugtests/test-card-declared.py`**, and it is a **scan, not a case table** — it fails on
any comparison-against-zero of the four names anywhere in the two files that own them. Sentinels rot the
moment someone writes one more `p.StartSpeed > 0f`, which compiles, flies and scores.

The two rotor cards are updated to match: `rotor-hover` and `rotor-bob` now name their three airframes
outright (an empty list fell through to `Drone/DroneAirframe`, a fixed-wing jet, and `cls` then refused
the card on every lane) and carry `startAlt: 1000` so the `-25°` leg has room above the 500 m card floor.

> **The rule for the next field, because this is a class and not an instance.** A card field whose zero
> is *meaningful* takes `= Unset` and `Declared`. One whose zero is meaningless — `startSpeedCorner` (a
> 0× corner speed is not a condition), `repeat`, `count`, `step` — keeps the plain default and the `> 0`
> test. That asymmetry is deliberate, not an oversight.

### The damage abort no longer guarantees `dmgFrac = 0` (#75)

`ScenarioPlayer.Tick` runs in the Harmony **prefix**; `rec.Sample` runs in the **postfix of the same
invocation**. So aborting the instant the detached ratio went non-zero closed the CSV *before the row
carrying it existed* — the one column that says "this airframe was damaged" read 0.000, **intact**, on
precisely the captures that were not. Measured across the corpus: **641,555 rows, zero non-zero, against
8 known damage aborts**, which then trips R40's dead-column invariant and withdraws the column outright.

The abort now waits for one row to **land**: it records `_rec.Samples` at first sight of damage and fires
once that count has moved. **Not "one fixed step"** — the recorder throttles to `RecordRateHz`, so a step
is not a row, and the sample count moving is the only proof a row exists. Capped at **0.5 s**, which is
also what ends the wait when there is no open capture to wait for. The held tick falls *through* rather
than early-returning, so it is an ordinary flown row and not a frozen one; `_dmgSeenAt` is re-armed in
both `Finish` and `NextCard`, per-card state like `_placed`.

### A batch queue hands `ScenarioCardSet` back (#73)

`ArmBatchEntry`'s write to `Cfg.ScenarioCardSet` is a **loan, not a handover**, and nothing was giving
it back. After the last fleet the setting still read the final entry, so the F1 panel, the run board and
the next un-queued launch all quietly flew whatever the queue happened to end on — forever, with the
operator's own selection gone and nothing in the log saying it had been touched. `EndBatch` restores it
on **both** ways out (queue exhausted, and the despawn key cancelling), compares before writing so an
operator who edited the setting mid-queue is not silently overwritten a second time, and is idempotent.

Placement is load-bearing in both callers: it runs **after** `CancelAll`'s despawn loop, because
restoring writes a `ConfigEntry`, which fires `SettingChanged`, which stamps a `# cfg` line into every
capture still open — the same sky-empty window `ArmBatchEntry` already argues from.

Two smaller defects fell out of the same read. **`AdvanceBatch`'s exhausted arm was a bare `return`**,
which left the queue armed and re-entered every fixed step for the rest of the session. And `FixedTick`
gated on `_batch.Length > 1`, so a **one-entry queue** — which also overwrote the setting — was the one
case that could never reach `AdvanceBatch` and therefore never hand it back; it is `> 0` now.
`AdvanceBatch`'s own first line still refuses to launch past the end of the queue.

### Offline tools

- **A three-state exposure mechanism in `scorecard.py`, and it is the generalisation of a rule already
  in the file.** A metric whose *exposure precondition* is unmet is now **withdrawn** — deleted from
  `metrics`, with the reason recorded in `skipped` under a greppable `NOT EXPOSED: ` prefix. It is
  therefore **NULL in SQL and unrankable by construction**, not `0.0`. That matters because a 0.0 from
  "the law behaved" and a 0.0 from "the condition was never created" print the same character, sort the
  same way and average the same way — and every analysis so far read the zero as a pass. Five documented
  cases across four documents. Preconditions added for `gateMinUp`/`gateMinDn`, `qSchedMin`,
  `commandIntoCeilingPct`, `aoaRecoverActivePct`/`aoaRecoverPeak`, `wobbleEpisodesAoa`, and
  `bankClampActivePct`/`bankDemandExcessDeg`. The rule is that `exposed` must be **false when it cannot
  be evaluated** — "we could not check whether we looked" is not a pass either.
- **`wobble_scan` now reaches the `hover_hold` and `bobup` branches.** `infer_type` has resolved
  hover/hoveryaw/bobup/bobdn correctly since v0.71, but `compute_segment`'s type gate only ever called
  the oscillation detector for fine_track / reversal / astern_wrap / oblique_step / alpha_*. So the one
  batch in the corpus carrying a measured rail-to-rail limit cycle is the one batch the detector never
  ran on, and it had to be measured by hand.
- **New `stickRailPct{P,R,Y}`** — % of samples with that control channel on its stop. The fourth limit,
  and it was not a metric at all: a bang-bang pedal moves none of the three existing occupancy metrics,
  which are all demand-side or roll-side. All three axes are published because *which* axis rails is the
  finding; only **`stickRailPctY`** joins `RAIL_METRICS`, because a pitch rail is a normal part of a
  large step's transient and thresholding it would need a corpus measurement nobody has made.
- **New `debugtests/check-card.py`** — the card preflight, and the cheapest check in the repo. It refuses
  a card that cannot fly its own experiment: segment tags against `scorecard.py`'s table, envelope and
  **density-corrected** stall at the card's own altitude, the FBW authority knee, the throttle floor,
  alpha reachability, wall-clock. It exists because three cards in two days did not fly the test they
  were named for, each failing on arithmetic computable without launching the game. Every constant is
  **parsed** from `Cfg.cs` / `ScenarioPlayer.cs` / `TestDrone.cs` / `AIRFRAMES.md` at runtime and it
  hard-errors if a regex stops matching — a hardcoded copy would be exactly the drift it exists to catch.

> **A scorer change needs `python debugtests/index-captures.py --rebuild`, not a re-run.** The warm path
> skips captures whose `(mtime, size)` are unchanged, and editing `scorecard.py` moves neither — so
> `no such column` on `stickRailPctY` means "rebuild", never "never flown", and an un-rebuilt index will
> keep serving the pre-exposure values it already holds.

### Docs

`debugtests/R40-rotor.md` and `R40-stol.md` were **renamed to `R39-*`** — those captures carry run tag
R39 (v0.98.1); R40 is the v0.99.1 batch. All 44 inbound references were repointed and the interim
redirect stubs deleted. Most were prose citations of the form `R40-rotor 1d`, which no link checker
would have caught. Two factual corrections landed in `debugtests/SESSION-2026-08-02.md` §F2 — see
`debugtests/R40-alpha.md` for the measured basis.

## 0.99.1

**Five harness defects, all of the same kind: the rig quietly wrote a capture that scores fine and
answers a different question — plus the first two verdicts the rig was built to deliver.** The
harness half is the instrument only. The law half (#70, #71) changes **nothing** about what the
aircraft flies: one default was already correct and is now backed by evidence, one spent A/B lever is
deleted and collapses to that same default. Net flight behaviour is byte-identical to v0.99.0.

### The card's config pins were process-global, applied per aircraft (#63)

A `Cfg` entry is one per process; `ScenarioPlayer` is one per **aircraft**. So a 16-lane fleet ran
`ApplyOverrides` sixteen times over the same entries and `RestoreOverrides` sixteen times — and the
**first lane to finish its card un-pinned them while the other fifteen were still flying**. Lanes
2..N had also "saved" the already-pinned value, so their own restores later re-pinned it: the
corruption is a square wave, not a step. Measured on one batch: **1469 rows across 61 of 512 legs
flew at the wrong `ScenarioThrottle`**, stepping in exactly the 3 s launch stagger.

Pins are now **refcounted** in one static table keyed by the entry (`PinShared`/`UnpinShared`): the
first holder saves and writes, later holders increment, the value goes back when the last releases.
`_ovSaved` is deleted — a per-aircraft copy of a shared value *was* the defect. Two concurrently
flying cards pinning one knob to **different** values is the case a refcount cannot resolve (a
global has room for one answer); the first value stands and the second is refused by name.

`check-architecture.py` gains the invariant: only `PinShared`/`UnpinShared` may write a pinned
entry's `BoxedValue`, `ApplyOverrides` keeps its acquire-once re-entry guard, `RestoreOverrides`
keeps the two lines that make a double release a no-op, and `Forget(int)` still aborts **before**
dropping the registry entry — the only thing that releases a drone that dies mid-card.

### An abort killed the whole lane, not the replicate (#new, from the STOL batch)

`Finish` nulls `_queue`, and `_queue` **is** the replicate expansion. So one abort discarded every
remaining replicate for that lane. Measured: a 10-airframe fleet at `ScenarioRepeat` 4 expected 40
captures and wrote **13** — nine lanes hit the altitude floor 19–26 s into replicate 1 and each
took its other three with it; the one lane that stayed up wrote its full 4. No airframe missing,
nothing damaged.

`Abort(reason, fatal = true)` now distinguishes. The altitude floor is the one non-fatal case — the
airframe is intact and the next replicate's placement lifts it back to the entry condition and drops
the controller, i.e. exactly a fresh lane's state. Recovery routes through `NextCard` rather than a
second teardown, so the per-replicate reset is the one that already exists; `_anchorSet` and the A/B
schedule are deliberately **not** reset (both are per RUN). Damage, a lost aircraft and the
operator's keys all stay fatal, each for its own reason. The suite now reports its abort tally at
the end, so a lane that aborted every replicate is distinguishable from one that never ran.

Backed by a second invariant: **every field `Finish` resets must also be reset by `NextCard`**,
minus an explicit per-run allowlist. That is ledger #12's shape (a per-replicate reset that did not
happen), and it does not fail to compile.

### ABBA was unbalanced within each card (#61 P4)

`ApplyArm` used `ArmOf(_qi)` while the queue is **blocked** (c1,c2,c1,c2…). With 2 cards × repeat 4,
card c1 sat at queue indices 0,2,4,6 → arms A,B,A,B → mean position **1 vs 2 inside c1's own
sequence**. `SetUpArmSchedule`'s balance check ran over the whole queue (A at 0,3,4,7 and B at
1,2,5,6, both summing 14), so it printed *balanced* and warned about nothing — while
`compare-runs.py` groups by (airframe, **card**, arm), slicing along exactly the confounded axis.
That is the R21 confound ABBA exists to kill, reintroduced by ticking a second checkbox.

`ApplyArm` now indexes by **replicate**, `ArmOf(_qi / _block)`, and the balance tally is per card,
over the replicate index. `ArmOf` itself is unchanged. **`_block == 1` makes every single-card
selection byte-identical to v0.99** — and single-card batches carry no `arm` anyway.

> **Data impact.** Every **multi-card A/B batch on disk carries this**, and re-analysis cannot fix
> it: within each card one arm systematically flew earlier than the other. Those batches need
> re-flying, not re-scoring. Single-card batches are unaffected.

### A later card's entry speed was never envelope-checked (#61 P1)

`EntrySpeedFlyable` had exactly one call site — the **spawn** velocity, i.e. `sel[0]`'s speed, once.
`PlaceOnCondition` writes a speed too, once per card per replicate, and had no check at all, so card
2 of a multi-card selection could ask 250 m/s of a `CAS1` (Vmax 205.6): the placement writes it, the
capture measures the decay, and it scores fine. The gate now guards the write, which is where it
belongs (`EntrySpeedFlyable` is `internal`). `PlaceOnCondition` returns a three-state `Placement`
because the two failures need opposite degradations — an **infeasible** entry wrote nothing, so that
card is `SKIPPING`-ed and the rest of the queue flies; a **failed** one may be half-written, so the
suite still ends.

Same root cause one level on: **a declared entry condition is written once and held by nothing.** A
card declaring `startSpeed: 90` with the throttle pinned at 1.00 was doing 144–147 m/s by the end of
its 6 s `arm` and 340–381 m/s by the last scored segment, with nothing saying so. `EntryConditionError`
already answers "is this aircraft on the card's declared condition?" and also had one call site — the
pre-flight refusal that `ScenarioForceEntry` (default ON) skips. It is now re-asked at the
`arm` → first-scored-segment boundary and logs **`ENTRY CONDITION NOT HELD`**. Instrument only: the
harness must not close a speed loop around the thing it is measuring, and the fix is card-side.

### The derived sweep rate was clipped silently (#new)

`SustainableTurnRate` clamps to 3..30 deg/s, which breaks a `deriveAzRate` card's whole premise —
that every airframe flies the same *fraction of its own* structural g — for any airframe outside the
band (4 of 10 on the STOL roster). The clamp stays; it now logs **`SWEEP RATE CLIPPED`** at card
start with the wanted rate, the flown rate and the state it was derived from.

### The multi-card warning fired on the correct case (#61 P3)

`SelectRaw` warned whenever `sel.Count > 1` — the recommended shape — and was silent on the real
mistake. Replaced with a **disagreement** warning: a non-first card is named only when it declares an
`airframe`/`count`/`repeat`/`armToggle` that *differs* from `sel[0]`'s, i.e. only when something is
actually being dropped on the floor.

### `MarkerRateFeedForward` stays ON — and its mechanism is now measured, not assumed (#70)

The default has been `true` since v0.78. R39-D (`debugtests/R39-D-sustained-ab.md`, 8 lanes × n=8 per
arm, 119 scorable captures) is the evidence that should have been there for it, and it is not close:
the lever is worth **55–58% of the standing azimuth error** on 7 of 8 lanes — `fixedWindowOffDeg`
5.08–6.38° → 1.46–2.18°, `rmsPointingErrorDeg` down 8/8, effect/replicate-SD −10 to −960 — with
`aimRate` non-zero and identical on both arms, so this is the law consuming the marker rate rather
than the stimulus changing. **No code change; the flip had already happened.**

What *did* need fixing is where everyone was looking. **It acts through TARGET BANK, not roll
stick:** `bankTR` +10.4 to +15.4°, achieved bank +4 to +14°, while mean `|outR|` is 0.0068–0.0109 on
*both* arms — and with `bWt` at 0.000–0.040, i.e. nowhere near the `lateralHold` rail, so the "no
roll stick" observation reproduces cleanly. Roll stick is the servo term that *holds* a trimmed bank;
it is the wrong observable for a term that moves the bank **target**, and reading it as one is what
made GENERALITY-REVIEW finding 16 call this inert. With it OFF the aircraft **skids**: mean `|outY|`
0.090–0.208 against 0.031–0.105, and `|iYaw|` 0.062–0.110 against 0.002–0.014 — the fine yaw
integrator saturating against a deficit the bank channel should have supplied. The code comment and
the config description now both say so, because the wrong mental model is what mis-sized the original
acceptance band.

### `Cfg.RelativeTurnLead` DELETED — knob and branch, not defaulted off (#71)

R39-D §5: the lever does its declared job — `|leadDeg|` 2.845–2.848° → 0.075–0.262°, predFloor
binding 95–99% → 55–65% — and the standing error **does not move**. Mean `|azErr|` shifts 0.2–3.8%,
which is inside the batch's own **null contrast**: `e3` arm 1 and `e2` arm 1 flew byte-identical
lever settings twelve minutes apart and reproduce at 0.1–4.7% (§6a). On EW1 the null difference
(−0.064) and the arm difference (−0.067) are the same number. `rmsPointingErrorDeg` is meanwhile
**up** on 7 of 8 lanes. The A/B is spent, so the lever goes.

It collapses to its shipped **default** (the relative, true-derivative rate), *not* to the absolute
form, and that direction is the decision worth recording. R39-D §8 disclaims itself on exactly this
question: the card held `bankTR` at or over the 72° `MaxBankAngle` wall on 94–100% of settled samples
on the fast lanes, so the lever's 3.33× larger error term had nowhere to go — a 3.33× P-term buys
**+0.6 to +2.0°** of bank when the command is already against the wall. A rail-purchased null is a
verdict on the *knob*, not on the term. Against that, the absolute form is the wrong derivative by
construction (`d(azErr)/dt = markerRate − noseRate`) and eats `TurnLeadTime × AssistTurnRateGain =
0.60` of the unit-gain feed-forward #70 just measured at 57% of the standing error — algebraically,
on every card, not just this one. Off the rail it would also re-bind `predFloor` at ~98%, holding the
effective proportional gain at 0.30 of a configured 0.92 (R21's measurement), which is precisely what
v0.83 existed to stop.

`leadDeg` **stays** a recorder column — still "the lead actually applied", now unconditionally the
relative form; archived captures identify which form they flew via `relLead=0/1` on their own
`# config` line. `relLead=` leaves that header with the knob, deliberately not replaced by a constant
`1`. An old cfg line with the deleted key is ignored, exactly as `BankToTurnVmin`'s was in v0.60.
**Four A/B levers, five `Arm()` sites** (was five and six); `debugtests/test-arm-schedule.py` moved in
the same change, since its `LEVERS` assertion is what makes a stale lever set a red gate. The
`cards/e2-rel-turn-lead.json` card must be deleted with it — its `armToggle` no longer resolves, and
a card that names a missing knob flies every replicate on one arm while each capture still labels
itself `arm=0`/`arm=1`.

**Known and NOT fixed:** the shipped default sits on the bank rail on the fast lanes, and #70 is what
puts it there — `MarkerRateFeedForward` ON raises `bankTR` from 61.6° to 73.6° on Fighter1 against a
72° clamp, i.e. the law commands 1.6–3.1° of bank it cannot have. `bankClampActivePct` read 0.0% on
those exact rows because it keyed `targetBank` (fixed this release; see the R40 note in
`scorecard.py`). `segments.railed = 0` is not evidence the bank axis was free.

## 0.99.0

**The drone fleet no longer flies in a line. Lanes sit on a RING around the observer, each heading
outward along its own radius — because distance to the world origin was a measurement noise axis the
old layout maximised across exactly the lanes a batch compares.**

### The measurement

`TestDrone.LaunchDue` laid the fleet out abeam: `AbeamM + LaneM*k`, so lane 0 sat 8 km out and lane
15 at 98 km. The game's floating origin follows the operator's camera (`FloatingOrigin.OriginShift`,
`:19365`), so that spread *is* `origDist`, and float32 grain at distance *d* is ~`d·1.2e-7` m —
which `Aircraft.gForce`, a finite difference off a rigidbody, multiplies by 60.

- R35: r(`origDist`, `gJitterG`) = **0.948** across 16 lanes, log-log slope **0.885** — the grain
  prediction almost exactly.
- R39: far-lane replicate σ at **1.50×** near-lane on `fixedWindowOffDeg`.

`AbeamM`/`LaneM` were sized for collision avoidance only (the sustained-turn cards sweep a 4.1 km
circle at the 72° bank clamp and 250 m/s, hence the 6 km gap). Distance to the origin simply was not
known to matter when the layout was written. That constraint is unchanged — it is now the **chord**
`2R·sin(π/M)`, which `RingRadius` solves for.

### Radial, not one shared heading — the non-obvious half

A card translates 250 m/s × 126 s ≈ 31 km. A ring flown on one shared heading smears straight back
into a distance spread mid-card (16 → 47 km), i.e. it buys a matched origin distance for one instant
and throws it away over the run. Flying each lane out along **its own radius** makes `|pos|` a
function of *t* alone and not of θ, so distances stay matched at every instant and lane separation
*grows* on diverging rays instead of shrinking. Absolute heading is not a confound in exchange: the
control law reads no absolute heading, and the range mission pins the wind.

### Altitude decks (`Cfg.DroneAltDeckM`, default **3000**)

The fleet splits over two decks at `startAlt ± spread/2` — 3000 m against a card declaring 4500 m
puts them at **3000 and 6000 m**, the band the roster is characterised over. Set it to 0 for the
plain single ring, which is reproduced exactly. Two returns:

- **Packing.** The in-deck chord constraint then only spans half the lanes, so at N=16 the ring falls
  from 15.4 km to 7.8 km — vertical separation buying horizontal packing on the axis measured above.
- **Altitude as a BALANCED experimental factor**, crossed with airframe rather than confounded with
  it. ρ(3 km)/ρ(6 km) = **1.38**, which makes it a far cleaner dynamic-pressure lever than throttle —
  R39 measured one throttle setting straddling the fleet, CAS1 decelerating while Darkreach gained
  1.67×.

`AbeamM` drops **8 km → 5 km** in the same change: with every lane now flying *away* from the
observer from t=0, the only thing that can bring a drone back is its own 4.14 km turn circle, so 5 km
is a bound with a derivation where 8 km was a round number. It matters — at N=8 with decks the chord
only asks 4.24 km, so the floor is what binds.

**One correction to the design as drafted, found by the new test.** The half-step azimuth offset that
stops the decks stacking also puts a lane of one deck *between* two lanes of the other, so cross-deck
neighbours are half a step apart, not a full one — the cross-deck horizontal gap is the **half**-chord
(~3.06 km at N=16, whatever the radius). `RingRadius` therefore carries a third term charging the
radius for `sqrt(LaneM² − spread²)` of horizontal gap. The consequence is worth knowing before
setting the knob: **the packing scales with the spread.** N=16 goes 15.38 km at one deck → 15.32 km at
a 500 m spread → 13.32 km at 3 km → 7.84 km at 6 km, where the term vanishes.

### Analysis consequence — read this before comparing batches

**Lane geometry changed, so cross-batch per-lane `origDist` comparisons against R39 and earlier are
NOT valid.** A pre-0.99 "lane 7" is a point on a line 50 km out; a post-0.99 one is a bearing on a
ring. Batches before and after are comparable **in aggregate** — that is the entire point, the noise
floor is now matched instead of spread — but **not lane for lane**, and any covariate built on lane
index as a proxy for distance is void.

### Recorded, not fixed

**Expected effect of the shipped default** (16 lanes, `DroneAltDeckM = 3000`): ring radius 13.32 km,
uniform. Against a prior mean `origDist` of ~53 km spanning 8–98 km, that is roughly a **3.4× jitter
reduction** with the between-lane spread going to **exactly zero**.

`EntrySpeedFlyable` is **density-blind**: `aircraftInfo`'s Vstall/Vmax are sea-level figures and the
placement writes a TAS, so true stall TAS at 6 km is ~`sqrt(ρ0/ρ6000)` = **1.36×** the number checked.
Shipped cards already fly 6000 m (`oblique-below-c`) and 8000 m (`alpha-sweep`) without trouble, so no
pairing in use is near it — but altitude decks put half a fleet above the card's own altitude on the
operator's say-so, which makes it reachable. Commented at the gate.

### The deck rule is a Latin-square diagonal, and the obvious version was wrong

`deck = k % 2` balances altitude against airframe only when the airframe list has an **odd** number of
keys: the airframe of lane *k* is `k % A`, so for even *A* the parity of *k* is constant within an
airframe and every airframe lands entirely on one deck — deck and airframe 100% confounded, which is
the artifact the feature exists to remove. No function of *k* alone with period *p* fixes it; it fails
at `A = p`. The assignment does not have to be a function of *k* alone:

```
a = k % A            the airframe (AirframeForLane wraps, so this IS the airframe)
c = k / A            which pass through the roster this lane is
deck = (c + a) & 1
```

Airframe *a* occupies lanes `a, a+A, a+2A, …`, so its decks run `a, a+1, a+2, …` mod 2 — strictly
alternating, for every airframe, at every roster length and both parities of *A*. Not `(k / A) & 1`,
which is also balanced per airframe but assigns decks in **contiguous blocks of A lanes**, putting one
deck on one arc of the ring and the other opposite — trading the airframe confound for an azimuth one.
The diagonal scatters both decks around the ring. Because the diagonal is not `k / 2`, the lane's
index *within its own deck* is counted rather than derived (k < 16, once per launched lane).

At `A = 2` the deck sequence is `0,1,1,0,0,1,1,0` — the same **shape** as `ScenarioPlayer.ArmOf`'s
ABBA. That is a coincidence of shape, not a confound: deck is indexed by **lane within a fleet**, arm
by **replicate index across a run**, and the two indices are independent. The test asserts the full
2×2 stays balanced so nobody "fixes" it on sight.

`test-lane-frame.py` asserts the **property** (every airframe's deck counts differ by at most one;
both decks carry the full roster whenever `N ≥ 2A`) rather than a pinned set, plus both rejected rules
as counterfactuals.

### Also

- `debugtests/test-lane-frame.py` keeps every historical assertion — the R35 `origDist` replay that
  validates the v0.97.1 datum fix now runs against a frozen `LEGACY_ABEAM_M = 8000`, the constant
  those batches were actually flown at.
- The launch log line and the run board's preflight panel both describe the ring and the decks
  truthfully (lanes/ring, radius, neighbour chord, both deck altitudes). A deck spread applied on top
  of a card's own `startAlt` gets its own warning line: legal, but no lane then flies the altitude the
  card declares.

## 0.98.1

**The batch queue could hang the whole night on one stuck drone.** Found by the overnight analysis
pass reviewing 0.98.0, before it ever flew.

`PruneDead`'s `if (!d.CardStarted) continue;` was an unbounded early-out: a drone whose pilot never
takes a fixed step is never despawnable, so `_live.Count` never falls to 0. Pre-0.98 that cost one
aircraft circling for the rest of the session. `AdvanceBatch` waits on exactly that counter, so the
same stuck drone now stalls the **entire queue** — a ten-fleet unattended night silently flies one
fleet and then sits there, with no crash and no warning.

Bounded rather than deleted: new `Drone.SpawnedAt` and `StartGraceSec = 30 s` (6× `IdleDespawnSec`).
The normal path clears `CardStarted` on the very next fixed step after the spawn, so a healthy drone
never comes near the deadline, while deleting the guard outright would race a slow spawn and despawn
healthy drones — the opposite failure and a worse one. Firing logs a warning naming the stall.

## 0.98.0

**`Cfg.ScenarioBatchQueue` — one press of the launch key flies N fleets, unattended.** Purely
additive: leave it empty (the default) and nothing changes.

### The limitation was mis-stated, and that is why it lasted

A multi-card selection was believed to be one experiment with extra segments bolted on — the warning
`SelectRaw` printed said so in as many words ("the others only add segments"), and that warning was
wrong. Each card in a queue already carries **its own entry condition and its own config overrides**,
re-applied at every card boundary: `NextCard` resets `_placed` and calls `RestoreOverrides`, and
`Tick` places on `_card`, not on `sel[0]`. Cards 2..N have been full independent experiments since
v0.90. The comment and the warning are corrected in this release.

What a selection genuinely **cannot** vary is the fleet — airframe roster, drone count, replicate
count and the A/B knob all come from `sel[0]` and are fixed the instant the metal is spawned, because
one drone is one airframe for its whole life. So the missing capability was never *more cards*; it
was *more fleets*, back to back, with nobody watching.

### What shipped

- **`Cfg.ScenarioBatchQueue`** — a `;`-separated list of `ScenarioCardSet` values, each flown as a
  complete normal launch (own preview, own log lines, own captures). So an entry **can** change the
  airframe roster, the count, the replicates and the A/B knob.
- **`RequestLaunch` split.** The hotkey entry now parses the queue, prints the whole schedule, arms
  entry 0 and calls the new private `LaunchFleet` — the old body. Queue state resets on the *key
  press*, not on every fleet, which is the whole reason for the split.
- **The interlock.** `FixedTick` advances only when `_pending == 0 && _live.Count == 0` — nothing
  alive, nothing still staggering in — plus a settle gap of `max(3 s, DroneStaggerSec)` so the last
  capture closes and flushes before the next fleet spawns on top of it. A new
  `check-architecture.py` invariant fails the build if that call is ever hoisted out of the
  sky-empty `else`, because the hoisted version reads like a harmless tidy-up and silently launches a
  fleet into occupied lanes.
- **`ArmBatchEntry` writes the real `Cfg.ScenarioCardSet`**, not a private field, so `Preview`,
  `SelectRaw` and every capture's `# config` header name the entry that produced them with no new
  column. It only ever runs with the sky empty, which is what stops `SettingChanged` stamping a
  `# cfg` line into another batch's open capture.
- **The despawn key cancels the queue** and says how many fleets were dropped. It is an abort, not a
  pause.

## 0.97.2

**Revert of 0.97.0's `AeroPart.Repair` call. It destroyed the aircraft on every placement.** Nothing
else changes; the lane-frame fix and the scorer metrics from 0.97.1 stand.

### What happened

R36 was the first batch flown with 0.97.x. It lost **32 of 32 placements — 100%, every airframe**, in a
signature clean enough to be worth recording verbatim:

- replicate 1 of every lane completed normally (`dur=126.0s samples=2017`) — replicate 1 flies from the
  **spawn** and never goes through `PlaceOnCondition`;
- the **first** placement killed the aircraft, always at `segment arm at 0.0s`;
- speed went from ~150 m/s to **40,000–68,000 m/s in one 0.02 s fixed step**, then
  `ABORT (aircraft gone)` / `despawned (pilot killed)`.

```
492.23: off=4  spd=152  ->  492.25: off=53  spd=60147   (CAS1)
489.23: off=4  spd=152  ->  489.25: off=70  spd=65344   (VTOLTrainer1)
486.23: off=4  spd=124  ->  486.25: off=79  spd=42470   (Trainer)
```

**The mechanism, and it is not a small displacement.** `Rigidbody.position` writes the PhysX pose
and leaves the `Transform` holding its **old** value until the next simulation step; nothing flushes
the other way on demand, and `Physics.SyncTransforms()` copies Transform → PhysX, never the reverse
(it is the direction the game's own `FloatingOrigin.OriginShift` `:19380-19384` depends on). So by
the time the `Repair` loop ran, every part transform still held the **pre-teleport** pose.
`AeroPart.Repair` (`:74231`) reads one (`attachInfo.parentPart.xform`) and writes another
(`xform.position/rotation`) — both pre-teleport, so the value it computed was near-correct and
entirely beside the point. The write **dirties** the transform, and since `AeroPart.CreateRB`
(`:74418`) unparents every part it bodies, a dirty transform plus a sync **is** a body teleport: the
parts went back to the old lane position. `Aircraft.rb` was untouched — the root part has
`attachInfo == null`, so `Repair` no-ops on it — and stayed at the anchor. `Physics.Simulate` then
ran on an assembly whose root was **13.8–41 km from its own parts**, every `FixedJoint` stretched by
the full snapback. Deleting only the second `SyncTransforms` would not have saved it; the physics
step syncs dirty transforms before simulating anyway. **The lethal act is writing a `Transform`
inside `MoveAssembly` at all.**

**The natural experiment is in the same log, 64 placements, and it is clean.** R36's 32 `snapped
back 0 m` placements — still a full `MoveAssembly` call, `Repair` loop included, since the call is
unconditional — were **32/32 clean**. Its 32 placements of 13.8–41 km were **32/32 fatal**. Same
session, same build, same fleet, same card. The fault scales with the size of the **move**, which is
the one quantity a mis-restored part cannot be off by for any other reason: a stale attach baseline,
non-topological `partLookup` order, negative scale in a gear chain, or a gear leg that had genuinely
swung since `Awake` are all bounded by `CheckAttachment`'s own 0.5 m — about 475 m/s at 19× err,
three orders short of the 10,602–172,586 m/s recorded across the 32. **The response is saturated,
not linear:** CAS1's 20,415 m at 19× err predicts ~388,000 m/s and read 60,147, because `breakForce`
and the solver's clamps cap the impulse. Do not read these numbers as `err/dt`.

**And it is not the game update.** `ilspycmd` on the *installed* 0.34.1 `Assembly-CSharp.dll`
against the 0.34 decompile: `AeroPart`, `UnitPart`, `Pilot`, `FloatingOrigin` and `PartJoint` are
**byte-identical**, and `Aircraft` differs by exactly one line (`NetworkunitName`,
`GetCensoredName()` → `GetDisplayName(PlayerNameContext.Other)`). Every method in the causal chain —
`Repair`, `CheckAttachment`, `CreateAttachInfo`, `CreateRB`, `SetComplexPhysics`,
`TakeGForceDamage`, `OriginShift` — is unchanged. (Its own changelog agrees — navlights, casings,
missile drag, camera smoothing, VT-7 nozzles, mission-editor UI, nothing in the
part/joint/attachment/physics surface — but that reading is superseded by the byte-level diff.)

### What this leaves

Ledger **#51 is open, and 0.97.2 also downgrades it.** `MoveAssembly` is an **exact rigid
transform** — substituting the root into the part formula reproduces the root write identically, so
every pairwise relative pose survives to float32 grain, ~0.004 m at the 60–100 km world coordinates
a lane flies, some 125× under the 0.5 m `CheckAttachment` threshold. **The placement cannot
arithmetically produce an attach failure.** With L6's own caveat ("during rec 50" is not "at the
placement tick"), the honest reading is that parts occasionally exceed 0.5 m under load and the
placement is merely *when we happen to be looking*: `PartChecker` samples one part per fixed step,
so detection is a lottery whose ticket count is proportional to how long you watch, and the
post-placement 1 g catch (velocity written at exactly AoA 0, lift building from zero) is a credible
real load. So #51 is now **instrumented rather than fixed**, and its premise is itself under
suspicion — observed at 1/35 (R33 Darkreach), 4/35 and 2/35 (R35), 1/38 (R35 EW1); `dmgFrac` (column
65) records it per row and the 0.96 damage abort ends the run. An intermittent 1-in-35 shed is
enormously cheaper than a 100% kill, and that is the bar a third attempt has to clear. The half of
0.97.0 that did work is also gone with it: `UnitPart.Repair`'s `hitPoints = 100f` side effect is no
longer applied, so airframe damage is once again fully unresettable between replicates.

`MoveAssembly` is back to a rigid transform and one `Physics.SyncTransforms` as its last statement. The
method comment is now a **graveyard** naming both failed attempts and why neither may be retried, and
`check-architecture.py`'s invariant is **inverted to match** — and drawn around the CLASS, not
around `Repair`. **Any `Transform` write inside `MoveAssembly` is a checker FAILURE** carrying the
R36 numbers: `.position`/`.rotation`/`.eulerAngles` on an `xform`/`transform`,
`.localPosition`/`.localRotation`, `SetPositionAndRotation`, `.Repair()`, or more than one
`Physics.SyncTransforms`. Rigidbody writes (`rb.position`, `pr.rotation`) deliberately do **not**
match — moving bodies is what the function is for, and mixing the two schemes is the defect itself.
`Repair` was one spelling of "write a `Transform` in a function that moves bodies"; banning the
spelling would have left the sentence sayable. Both previous attempts compiled, passed
every offline gate, and looked obviously correct until a batch was flown; the anti-invariant is the only
thing that catches the third one.

## 0.97.1

**The lane base stops going stale mid-stagger.** No control-law change; captures stay comparable with
0.96.x, but the *noise floor* of every multi-lane batch before this one was split in two.

### `_laneBase` is a `GlobalPosition`, converted at the launch instant

`TestDrone._laneBase` was a raw Unity **world** `Vector3`, captured once in `RequestLaunch` and then
spent one lane at a time in `LaunchDue` across the whole stagger (up to 16 lanes × `DroneStaggerSec`).
`FloatingOrigin.OriginShift` (`:19365`) re-centres the world on the **operator's camera** whenever it
drifts past 1024 m, translating every root GameObject by `-round(cam/64)*64` and moving
`Datum.originPosition` with them. A world coordinate cached before such a shift keeps its numbers and
stops naming the same place, so every lane launched afterwards was laid out from a base the world had
already slid out from under.

`_laneBase` is now datum-relative — the frame `ScenarioPlayer`'s run anchor (`ScenarioPlayer.cs:1866`)
and every card's `startAlt` already use — and `LaunchDue` converts it back with `.ToLocalPosition()`
at each lane's own launch instant. `_laneRight`/`_laneRot` are untouched: an origin shift is a pure
translation, so directions and rotations are invariant under it. No layout change, no new constant, no
per-lane case, and a complete no-op when the camera is parked.

**Measured twice, at the same boundary.** R33's spawn log already recorded the datum jumping mid-launch
between lane 6 and lane 7 (`local y` 2400 → −32, i.e. the camera had moved onto a drone at ~4 km MSL and
~32 km abeam); R29 shows the same step at the same boundary. R35's `origDist` column then measured the
consequence: lanes 1–6 at 24.0/18.5/12.8/6.2/0.6/7.4 km — **carried** by the shift, hence running
*backwards* through the new origin, with lane 5 reading ~0 because the camera landed on it — and lanes
7–16 at 44.0…98.5 km, **re-laid** from the stale base. One fleet split by a 32 km rift, on two different
measurement-noise floors, at r(`origDist`, `gJitterG`) = 0.948.

**Why 30 batches missed it:** every lane reads a clean `7.709 + 6.000k` km at its *own* spawn instant.
The error is in the frame, not in the number, and only a cross-lane comparison later in the batch shows
it. This is also why "something re-anchors the drones later" is refuted rather than untested —
`_anchorPos` is already datum-relative, so each drone stays pinned to its spawn point forever, and no
single camera position fits all 16 lanes on one 6 km line.

### `debugtests/index-decompiled.py`, and four citations it caught being wrong

A type/member index over the 0.34 decompile, so navigating a 182k-line single file stops being a grep.
Stdlib only; cold 1.15 s, warm **0.03 s** off a cache keyed on `(path, mtime, size, PARSER_VERSION)` and
written **beside the decompile, never in the repo** (`--json` warns if aimed inside; game source is not
redistributable). `--at NNNNN` reverses a `:NNNNN` citation, which is how this repo cites; `--type` is
fuzzy and lists candidates rather than guessing; `--member` is exact with a substring fallback. Coverage
is **1,647 types / 22,893 members / 0 skipped declarations**, braces balanced and frame stack empty.

`--selftest` re-derives **16 known-good citations**, and building it turned up four of ours that were
wrong — all now corrected tree-wide, in code comments and docs alike:

| cited | actual |
|---|---|
| `OriginShift` `:19364` | **`:19365`** — 19361 is blank, and it is on **`FloatingOrigin`** (`:19317`), with `Datum.AfterOriginShift()` merely *called* at `:19383` |
| the floating origin's write-then-sync `:19381-19384` | **`:19380-19384`** — 19378 closes the `foreach`, it does not write |
| `Aircraft.PartChecker` `:60157-60178` | **`:60157-60180`** — 60005 is the `if`'s brace inside `Check()` |
| `Aircraft.partLookup` `:87740` | line is right, **owner is not**: declared on the base `Unit` (`:87531`) and inherited, so `--type Aircraft` will never list it — this is the case `--member` exists for |

`AeroPart.CreateRB` `:74418`, `Aircraft.gForce` `:61977`, `LocalSimFixedUpdate` `:61976` and
`UnitPart.Awake` `:84155` are body lines rather than declarations (`:74403`, `:61971`, `:84118`); those
are deliberate — the selftest asserts *containment* for them and exact ranges for the rest.

Four parser constructs had to be learned, each a real skip bucket before it was: the un-comma'd last
enum value, `: base(x)` on its own line, a ValueTuple inside a generic (`List<(Key k, string v)> f` is a
field), and ~170 Mirage codegen members with non-C# names. Rough on purpose and documented as such:
base-vs-interface is an `^I[A-Z]` heuristic, explicit impls keep their qualifier, field `type` is
head-minus-modifiers.

**Also: the per-class tree at `E:/Downloads/modNO/decompiled/` is confirmed stale and should be
deleted.** Of its 27 classes, 14 still match 0.34 exactly, **12 have drifted** (`Aircraft` alone is
+10/−18 members) and **`CameraManager` no longer exists as a type**. Half-right is the worst state for a
reference, because the half that is right is what earns trust for the half that isn't.

### `scorecard.py`: stop ranking airframes on `terminalOffDeg`

Offline only; no mod change, and `terminalOffDeg` keeps its raw value so archived scores stay
comparable. It is unreliable in **both** directions and the two failures compound:

- **End-anchored.** R35's 30 s legs have a median `settleTime95` of **15.5 s**, and *not one leg in the
  batch settled before 9.0 s*. Every 8 s `oblique_step` in the corpus therefore ends mid-transient — its
  terminal sample is a point on a decay curve, not a steady state.
- **Floored, and it reports zero rather than small.** `off` is `Vector3.Angle` in float32, so the
  smallest nonzero value it can express is `sqrt(2·5.96e-8)` rad = **0.0198°**. (Proof: across 279k R35
  rows the printed value `0.01` never occurs, while `0.00` and `0.02` occur tens of thousands of times.)
  **94 of 192** near-lane terminal windows read exactly 0.0000.

Three replacements, all inside `pointing_metrics`, so every non-`arm` segment type gets them and
`index-captures.py` picks them up with no change:

| column | definition | `None` when |
|---|---|---|
| `fixedWindowOffDeg` | mean `off` over a **fixed** 7–8 s window from segment start | segment under 8 s, or the mean lands under the floor — both with a reason in `skipped` |
| `settleTime95` | seconds to the **last** band exit, band = `max(0.05°, 1.05 × terminalOffDeg)`, tail held ≥ 1 s | never settles — an outcome, not a failed measurement, so no `skipped` entry |
| `offFloorPct` | % of samples under `OFF_FLOOR_DEG` (2× the quantum) | only if `off` is missing |

`settleTime95` scans **backward** from the end, the conservative twin of the "last index of the
minimum" convention: an early dip cannot fake a settle. `fixedWindowOffDeg` is `None`d below the floor
so `count()` beside `avg()` catches it; a numeric `offFloorPct` plus a new **AT THE RESOLUTION FLOOR**
warning — third member of the RAILED/SLACK family, not mutually exclusive with either — is what a
reader filters on. Prose is never the flag.

**Validation, R35 archive** (96 captures, 384 unrailed 30 s legs, six wrapped airframes, near lanes
d1–d6 at 0.6–24 km against far lanes d11–d16 at 68–98 km, 32 legs per cell): near-vs-far Spearman is
`terminalOffDeg` **+0.029** (nothing — it reproduces the reported −0.030), `rmsPointingErrorDeg`
**+1.000**, `fixedWindowOffDeg` **+1.000**. Not a null result: the new metric behaves like RMS, which
is the intent. Median `fixedWindowOffDeg / terminalOffDeg` = 10.05×.

**`settleTime95` is censored, and not at random.** 192/192 near-lane legs settle against 26/192 far-lane
ones, so ranking airframes on its *mean* returns −0.600 from survivorship alone. Read `count()` beside
`avg()`, or treat the settle **rate** as the score. Footnoted in `debugtests/CAPTURES-DB.md`.

**Re-indexing requires `--rebuild`.** The warm path skips captures whose `(mtime, size)` are unchanged
and a scorer edit moves neither, so a plain re-run adds nothing:
`python debugtests/index-captures.py "<game>/BepInEx" debugtests/archive --rebuild` (~30 s). Until then
`no such column` on the three new names means "rebuild", not "never flown".

### `debugtests/test-lane-frame.py`

Stdlib, assert-based; extract-and-compile does not suit a one-line expression over Unity types. Two
halves: **source invariants** (`_laneBase` is a `GlobalPosition`, every write converts, the read
converts at the launch instant, `AbeamM`/`LaneM` unchanged) and a **frame model** asserting that the
pre-fix formula reproduces R35's measured `origDist` medians — within 1.40 km on all 16 lanes, from one
32 km shift after lane 6 — and that the fixed one gives a uniform 6 km ladder. Negative-tested:
reverting the fix fails it. Reverting to a `Vector3` compiles fine and writes a batch that *scores*
fine, which is the whole reason this check exists.

**Reading `origDist` on the next batch.** Do not check `origDist ≈ 7.709 + 6.000k` — that reads clean
either way at each lane's replicate 1, and after the fix the origin is still wherever the camera is.
The test is **cross-lane at one instant**: sort by lane index, take first differences, and every
adjacent pair must differ by exactly 6.0 km with at most **one** sign change (the origin passing through
the lane line) — a single unbroken V. R35's `7.4 → 44.0` (36.6 km) at the 6→7 boundary is the failure
signature. Cheaper cross-check now that 0.97.0 records `datumX/Y/Z`: consecutive lanes' `posX/posZ` at
their spawn rows must be 6000 m apart with no exception, independent of where the camera is.

## 0.97.0

**The placement stops guessing at the game's attachment test and calls the game's own restore.** No
control-law change; captures stay comparable with 0.96.x.

### `MoveAssembly` re-baselines every part instead of auditing itself

0.96.1 added a self-audit to the safe teleport, on the theory that a part the move loop failed to
reach would be detached one fixed step later. R35 flew 186 placements and logged **zero** `[place]`
lines. That was not the fix working — **the audit was a tautology and could never fire.** Both call
sites pass `pivot = rb.position` and `dRot = rot1 * Inverse(rb.rotation)`, so the move's
`pivot + dRot*(p₀−pivot) + dPos` and the audit's `(pivot+dPos) + rot1*inv0*(p₀−pivot)` are the same
expression; `err` was float noise by construction. It also iterated the same list with the same
`pr == rb` skip as the move loop, so it never examined the shared-body parts it was written to check.

Meanwhile the aircraft kept shedding parts. Three R35 captures aborted on damage, and two of them
fired at **tSeg 0.20 s** with every row still `dmgFrac = 0`, at 1.06 g and 0.50 g — inside the
placement window, not in flight. `Aircraft.PartChecker` walks one part per fixed step, so a 35-part
sweep takes 0.58 s and physically cannot report a detach sooner. The detached ratios are integers
over the part count (0.114 = 4/35, 0.057 = 2/35, 0.026 ≈ 1/38).

So: stop re-deriving the test. `AeroPart.Repair` (`:74231`) writes
`xform.position = attachInfo.parentPart.xform.TransformPoint(attachInfo.localPosition)` — the exact
quantity `AeroPart.CheckAttachment` (`:74349`) compares, in its frame, against its `Awake` baseline
(`:84155`). Calling it after the move leaves a float round-trip of error, with no mod-side tolerance
to tune and no second definition of "did it follow" that can drift from the game's. Net −70 / +12
lines; `PartSnapTol` is gone.

Both `Physics.SyncTransforms` calls are load-bearing and the order is the fix: the first because
`Repair` **reads** the parent part's transform (without it, every part is restored onto the parent's
pre-teleport pose), the second because `Repair` **writes** transforms and a bodied part is a scene
root, so only that call reaches PhysX. The architecture checker enforces the four-step order.

Already-detached parts are skipped deliberately. `Repair` clears `detachedFromUnit` but not
`attachInfo.detachedFromParentPart`, so resurrecting a shed part would leave it flying formation
with no joint while `GetDetachedRatio` reported an intact airframe — silencing the `dmgFrac` column
and the damage abort that reads it.

**Side effect, and an improvement:** `UnitPart.Repair` also sets `hitPoints = 100f`, which drives
`wingEffectiveness`. Airframe damage was previously listed as unresettable between replicates, so a
bent replicate silently handed a degraded wing to the next one. The non-detached half is now reset.

**Honest limit:** this makes the placement instant clean *by construction* — it was never proven
that the excursion happens at the placement. If damage aborts survive this, the placement is
exonerated and the next suspect is post-solve joint compliance, which the old audit could not have
seen either way since it ran before `Physics.Simulate`.

### `datumX/Y/Z` — columns 67–69, so "the lane moved" and "the origin moved" stop being the same reading

`origDist` (0.96.2) says an origin shift **happened**. It cannot say whether the aircraft moved or the
world did. R35 needed that distinction 237 times in a single card — routine ~1.2 km camera-leash
shifts every ~4.2 s, plus 8 large 8–32 km shifts spaced exactly 126.0 s apart, which is the replicate
cycle, i.e. `PlaceOnCondition` teleporting the camera-followed aircraft and dragging the origin with
it — and could only reconstruct it by grepping spawn lines out of a log that gets overwritten.

`Datum.originPosition` (`:19234`) is exactly what the game subtracts to produce the `GlobalPosition`
that `posX/Y/Z` already record, so logging the vector makes the frame recoverable: world = `pos` +
`datum`. A step in `datum` with none in `pos` is an `OriginShift`; the reverse is the aircraft
actually moving. **No failure sentinel, and it cannot have one** — `Vector3.zero` is a real reading
before the first shift and after a reset (`:19267`). That costs nothing, since `origDist` failing to
0 beside a plausible datum already reads as a failed probe.

### `check-architecture.py` was silently undercounting columns

The header/row column check extracts its two blocks with a regex that terminates on `;` at end of
line, and the column lists are interleaved with paragraphs of prose. **A comment sentence ending in
a semicolon truncated the capture mid-block**, so the gate whose entire job is catching column drift
reported a plausible undercount instead — it lost two of this release's three new columns. Comments
are now stripped before extraction, and the selftest has a case for it.

### Correction to 0.96.2

That entry concluded "the driver is the datum, not the geometry — and the lane layout does not need
changing." The first half stands; the second is **wrong**, and R35's `origDist` column is what
showed it. Distance *is* the driver — distance to the **world origin**, which is not where the lanes
are laid out from. Across 16 lanes, r(`origDist`, `gJitterG`) = 0.948 with a log-log slope of 0.885,
matching the ∝*d* float32-grain prediction. The R29/R33 "inversion" that ruled distance out was
measuring the wrong radius: within R35's near six lanes, nominal lane distance correlates −0.810
with jitter while flown origin distance correlates +0.962. Lane layout is now a live issue.

## 0.96.2

**One column, so the measurement noise stops being archaeology.** No control-law change; captures
stay comparable with 0.96.0/0.96.1.

### `origDist` — column 66, metres from the Unity world origin

R33 found that replicate scatter in `terminalOffDeg` is dominated by `gJitterG`, the frame-to-frame
noise in `Aircraft.gForce` (r = 0.886) — and that the game re-centres the world origin on the
**operator's camera** (`OriginShift`, `:19365`), so an operator moving mid-batch re-bands every lane
at once. The corpus now shows the sharper version of that: **R29 and R33 have the per-lane jitter
ordering inverted** across the same ten lanes at the same distances (R29 lanes 1–6 quiet / 7–10
noisy; R33 the reverse). So the driver is the datum, not the geometry — and the lane layout does not
need changing.

What *did* need changing is that the datum was unrecordable. `posX/Y/Z` are DATUM-relative by
design, precisely so a floating-origin rebase leaves no step in them, which also makes the rebase
invisible. It survived R33 only as spawn lines in `LogOutput.log`, a file overwritten every session.
`origDist` is the same position measured in the frame the physics solver runs in: per-row, archived
with the capture, and **a step in it is an origin shift** with no log to consult. Fail-soft to 0 —
the opposite of `dmgFrac`'s −1 sentinel, and right here, because a lane spawns 8–68 km out so 0 m
cannot be mistaken for a reading.

## 0.96.1

**The placement now checks that the whole aircraft came with it.** One file, one method, **no
control-law change** — captures stay comparable with 0.96.0.

### The reset was shedding parts (backlog #51)

R33 aborted a Darkreach replicate on its **first sample** with `airframe damage (detached ratio
0.029)` = **1 part of 35**, two fixed steps after `PlaceOnCondition`, off four byte-identical
replicates that flew clean at 1.0–2.1 g and 7.8° AoA. The user's in-game report is the same event seen
from the cockpit: *"they're dropping out of the sky like flies… their engines are kind of falling
out."*

**What the mechanism is, from the decompile.** For an aircraft, everything in `partLookup` is an
`AeroPart` (only `AeroPart` and `ShipPart` derive from `UnitPart` — `:74091`/`:81321` — and
`SetComplexPhysics` casts every entry unconditionally, `:61451`), and an `AeroPart` has exactly **one**
way to detach: `AeroPart.CheckAttachment` (`:74349-74365`), a **purely geometric** test — 0.5 m between
the part's transform and the pose recorded at `Awake`, measured in its parent part's frame. No force,
no damage, no joint break is involved. The damage route is closed to it by construction:
`UnitPart.TakeDamage`'s detach clause reads `&& !(this is AeroPart)` (`:84304`). So this class of
failure is **not** an over-G, a stall, or a joint spike — it is one part being in the wrong *place*.

**Why it looked intermittent.** `Aircraft.PartChecker` (`:60157-60180`, driven from
`LocalSimFixedUpdate` `:61976`) checks **one part per fixed step, round-robin**. It is a sampler: an
excursion lasting *k* steps is caught with probability ≈ *k*/N and missed otherwise. Four identical
placements producing exactly one abort is that distribution, not four different placements. It also
explains 30 batches of silence — nothing read the detached ratio before 0.96.0 added `dmgFrac`, and a
drone that shed a part simply kept flying and wrote a capture that scored fine.

**The change.** `MoveAssembly` now **audits itself**. It snapshots every part's pose in the **root
body's frame** before the move — a frame the rigid map leaves unchanged *by definition*, so this is the
same definition of the move rather than a second one — and afterwards puts back anything that did not
follow, above `PartSnapTol` = 0.10 m (5× inside the game's 0.5 m, ~4× above the float grain at the
60–100 km world coordinates a drone lane flies at). It covers the case the skip below it cannot see:
a part that shares the root rigidbody (zero mass, or merged in simple physics) is skipped on the
assumption that it rides the root's *transform*, which holds only while it is still a descendant of it
— and `AeroPart.CreateRB` (`:74418`) unparents every part it hands a body to. That is prefab-shape
data the mod cannot read, so the fix is outcome-based instead of structural. Fail-soft: the audit is
wrapped, and a throw leaves the placement itself standing.

**The warning line is the measurement.** `[place] N of M part(s) did not follow the assembly move
(worst X.XX m) — snapped back.` If it never fires, nothing is being left behind and the excursion has
another source; if it fires, it names how many parts and how far. Both callers of the safe-teleport
pair get it — it lives in the shared primitive, not in either caller.

**Not changed, deliberately:** the pre-existing joint stretch is still carried through the move (it is
millimetres in level flight against a 0.5 m threshold); no per-airframe anything; no G-limiter (see
Conventions — over-G damages the pilot, never the airframe, so it cannot produce a detached ratio at
all: `Pilot` is not a `UnitPart` (`:85619`) and is not in `partLookup`).

- `check-architecture.py` gains the invariant: `MoveAssembly` must contain the `PartSnapTol` pass, and
  it must sit **after** the root `rb.position` write (the pose it measures against) and **before**
  `Physics.SyncTransforms` (so a healed part reaches PhysX in the same call). Both orderings compile
  fine when broken and neither shows up in a capture. `--selftest` covers removal and reordering.

## 0.96.0

**The harness can now tell a broken airframe from a broken control law, the corner-relative entry
condition finally means what it says, and the standing claim that "the game governs G" turns out to be
false.** **No control-law change** — no gain, gate, schedule or blend moved, so every capture taken
since 0.87 stays comparable *except* corner-relative ones (see the breaking note below).

### Damage is now recorded, and it ends the replicate (backlog #44)

v0.84 named damage as one of the two things the per-replicate reset **cannot undo** and must therefore
be recorded instead. It never was. A drone that lost a control surface kept flying the card, wrote a
capture that segmented cleanly and scored fine, and got pooled by `compare-runs.py` with the replicates
that flew an intact aircraft.

- **New CSV column 65, `dmgFrac`** — the fraction of this aircraft's parts currently **detached**,
  straight off the game's own `Aircraft.partDamageTracker.GetDetachedRatio()` (public field `:60561`,
  class `:79416`, getter `:79443`). The getter is event-driven and self-throttled to 1 Hz, so it hands
  back a cached float and is free to read on every row. Read off the **recorder's own** aircraft, not
  `GetLocalAircraft`'s. **−1 means "could not read it", never 0** — 0 is the perfectly ordinary
  *intact* reading, which is also why this is not folded into the M0 state block, whose catch leaves
  zeros behind. `aeroPartCount` was not an option: nothing on the detach path calls `RemoveFromUnit()`,
  the only caller of `DeregisterAeroPart` (`AeroPart:74749-74755`), so it never decreases.
- **A second safety abort in `ScenarioPlayer.Tick`**, one clause beside the altitude floor, same
  `_frameSet` gate, threshold **`> 0f`** — *any* detachment. Deliberately **not** the game AI's `> 0.12`
  (`:12206`/`:13466`): that number asks whether the aircraft can still fight, and this is a measurement
  rig, where an aircraft with a part missing is not the same airframe the previous replicate flew. The
  reason names the ratio and lands in the CSV's `# stop` line through the existing `Abort`→`Finish`
  path. One placement covers drones and the player.
- The two reads are fail-soft in **opposite directions on purpose, and must stay that way**: the
  recorder writes −1 when it cannot read the tracker, so the artifact never claims "intact"; the abort
  treats unreadable as *not* damaged, so a failed probe can never kill a good run.
- **New sidecar field `detachedRatioAtStart`** — did this replicate *start* bent? The column only
  reports *now*. Fail-soft to **absent**, not 0.
- `scorecard.py` flags any capture whose `dmgFrac` exceeds 0 as **DAMAGED**, whole-capture rather than
  per-segment (detachment is permanent, so a per-segment form would just repeat itself), naming the max
  ratio, the first segment and the `t`. Same `warnings` channel, roll-up and dedup as RAILED. An absent
  column (every capture on disk predates this) and the −1 sentinel never warn.

Expect a visible consequence in the next batch: a lane that was quietly flying bent now **truncates**
instead of finishing, with `reason=abort: airframe damage (…)`. That is the feature — `compare-runs.py`
already excludes truncated segments.

### `startSpeedCorner` was resolving against the wrong corner speed (backlog #41)

v0.93's whole claim is that a corner-relative card enters **every** airframe at the same aerodynamic
state. It did not. `TestDrone.TryEnvelope`'s `Corner` came from `aircraftParameters.cornerSpeed`
(`:63097`), which is read only by AI code — throttle policy `:12996`, glideslope `:13627`, effort
scaling `:15776` — and never by the flight model. The number the flight model actually uses is
`ControlsFilter.FlyByWire.cornerSpeed` (`:64877`): the pitch-rate demand's saturation speed (`:65032`)
and the G-limit knee (`:64845`). Measured over **1604 archived sidecars** the two differ by **0.556×**
(Darkreach 100 vs 180) to **1.417×** (AttackHelo1 170 vs 120) — a **2.2× spread** across the roster,
against a card whose entire point is uniformity.

`TryEnvelope` now reads the FBW value. **No reflection was needed**:
`ControlsFilter.GetFlyByWireParameters()` is public (`:65710`) and packs `cornerSpeed` at index 2
(`FlyByWire.GetParameters()`, `:64959`) — the same public accessor `ChaseController`'s v0.55 in-flight
probe already uses, here simply asked of a **prefab**: `Encyclopedia.i.TryGetPrefab` →
`GetComponentInChildren<ControlsFilter>(true)` (which also catches `HeloControlsFilter : ControlsFilter`,
`:36005`) → `p[2]`. Pre-spawn, no aircraft instance, one place — `ScenarioPlayer.cs:1623` is the only
downstream consumer, so this is a root-cause fix rather than a per-caller patch. Fail-soft on a **NaN
sentinel** (0 is a real speed and would silently become an entry condition), falling back to the
encyclopedia value with a named warning; cached per jsonKey, and the cache **is** the once-per-airframe
warning mechanism. In-game confirmation is the *absence* of that warning — if it fires for every
airframe the prefab read failed and the fix is silently a no-op, so grep for it first.

**BREAKING FOR ANALYSIS, NOT FOR FLIGHT.** No shipped card becomes unflyable: all ten lanes of the six
`-c` cards pass the v0.92 gate under both the old and the new value, and `CAS1` now *passes* at `1.0x`
corner (FBW corner 160, under its 195.3 ceiling — it used to refuse on the AI's 200). But **every
corner-relative capture from R29 and earlier is not comparable with a later one.** Per-lane change at
`0.95x`: Darkreach 171→95, trainer 152→123.5, CAS1 190→152, Fighter1/Multirole1 171→152, SmallFighter1
171→147.2, EW1 114→123.5, COIN 85.5→104.5, FastBomber1 171→190, VTOLTrainer1 unchanged. No new sidecar
field was needed — the sidecar already carried **both** `cornerSpeed` and `fbwCornerSpeed`, which is
what let this be verified against 1604 real captures instead of argued from the decompile.
`cards/darkreach-05.json` deliberately keeps its **absolute** 171 m/s: it is an R29 reproduction card,
and converting it would place Darkreach at 95 m/s and break the reproduction.

### Correction: the game has no G governor, and the FBW's alpha limiter is off where we fly

CLAUDE.md's Conventions said *"No mod-side G-limiter — the game's stability control governs."* **The
second half was false**, and it had been steering diagnoses. `ControlsFilter.GLimiter` is **dead
code**: the identifier occurs exactly **once** in the 181,878-line 0.34 decompile (`:65242`), as its own
`protected class` declaration — no field of that type exists, nothing instantiates it, and `LimitG(…)`
(`:65277`) has zero call sites. What exists is a rate command *scaled by* a g-limit
(`targetPitchAngVel = pitch · gLimitPositive · 9.81 / max(V, 0.75·Vc)`, `:65032`) with **no feedback on
achieved G**. The mod reconstructs exactly that as `rpsRef`/`omegaMax` — a feed-forward cap on *demand*,
never a governor on *outcome*.

Two consequences, both of which had already cost a batch:

- **The FBW's alpha limiter is gated `if (num2 < 1f)` (`:65033`) and is therefore inactive above corner
  q** — which is where every shipped card flies (97.7% of R32's rows). The mod's own AoA block is the
  only alpha protection in the loop at card speeds.
- **Over-G damages the PILOT, never the airframe.** `Pilot.TakeGForceDamage` (`:85989`) fires above 20 g
  and applies `(sqrG − 400)·0.007` as `impactDamage` to one part index — the pilot's own. There is no
  structural-G path anywhere in the decompile. So *"the law bent an airframe"* is not a possible
  diagnosis, and a high-G row is a **departed airframe's readout**, not a cause.

The standing decision is unchanged — **still no mod-side G-limiter** — but the justification is now the
opposite of what it was: not "something else has it covered" but "there is nothing to protect, and the
number is evidence." Clipping it would delete the most legible failure signal the corpus has. Written up
in `debugtests/R32-FINDINGS.md` §1–§2; `GENERALITY-REVIEW.md` and `ROADMAP.md` carry the retractions.

### The checks now cover things that compile fine when broken

`check-architecture.py` stopped being only a diagram checker.

- **The built-in segment-tag vocabulary is checked.** Every tag `ScenarioPlayer.cs` can emit (`tag = "…"`
  initialisers, `Hold(…)`/`Walk(…)` first args, and the two **concatenated** sites `"seg" + i` and
  `"micro" + (i+1)`, probed with a `"1"` suffix) is resolved through `scorecard.infer_type`; the
  `private static Seg X(…)` factory set is asserted to still be exactly `{Hold, Walk}`, since a third
  factory would carry tags the scan cannot see. This is the half `scorecard.py --selftest` could never
  cover — that one scans `cards/*.json` only, so a tag existing solely in C# was invisible to it, which
  is the v0.71 outage's shape one level up. **It found two on its first run** and both are fixed:
  `rec` (`StopRecord`'s recorded-demand track) now maps to `fine_track`, and `seg\d+` (`Validate`'s
  fallback for a disk card whose author left `tag` empty) maps to `untagged` — generic metrics and
  **deliberately no warning**, because the *card* is what is underspecified, not the table.
- **Seven source invariants**, each message naming the invariant and the measurement that forced it:
  `SampleFrameTime` called from `Update()` and **not** `FixedUpdate` (v0.92.1, R27's 223,899 identical
  rows); `OnPilotStep`'s `d.LastStep == Time.fixedTime` guard existing **and** sitting after the
  `p.dead || p.ejected` despawn (v0.90.1, R26); no file calling `MoveAssembly` without
  `ResetGLoadTrackers`; `ApplyOverrides → ApplyArm → StartCard` in `Tick` plus `RestoreOverrides` after
  `_rec.Stop` in both `Finish` and `NextCard`; every `.startSpeed` read routing through
  `ResolveStartSpeed` (v0.93); `ForgetState` called from both `Despawn` and `PruneDead`; and `Spawn`
  still asserting `ac.Player == null`. Every one of them compiles perfectly when broken and produces a
  batch that scores fine and answers a different question.
- **`test-arm-schedule.py` makes a fifth source assertion**: `LEVERS` must equal exactly the set of
  `ConfigEntry<bool>` declarations `Cfg.cs` marks `(A/B lever)`, so adding a sixth lever now fails here
  until `LEVERS`/`LEVER_SITES` are updated with it.
- **New `debugtests/test-spec-grammar.py`** — extracts `SplitSpec` from new `SPEC-GRAMMAR` markers,
  compiles it, and runs 16 cases against **both** it and `scorecard.py`'s `split_spec` copy from one
  shared table. It immediately found that the two **disagree**: the C# splits on the first slash and
  accepts `"A/B/C"` as section `A` / key `B/C`, while the Python copy refuses more than one slash —
  and scorecard's docstring claimed it "mirrors `ScenarioPlayer.SplitSpec` exactly", which was false.
  The docstring is corrected; the divergence is **pinned as a third column in the shared case table
  rather than silently reconciled**, because neither side is dangerous (the mod's lookup then finds no
  such entry and warns by name) and the stricter offline side is the more useful one — it says so
  before the batch flies. The one-line C# tightening is on the `LAW-CHARACTERIZATION.md` §7 backlog.
- **New `debugtests/test-fleet-resolve.py`** — compiles `ResolveCount`+`CountKeys` (`FLEET-RESOLVE` in
  `ScenarioPlayer.cs`) and `AirframeList`+`AirframeForLane` (`FLEET-RESOLVE`) + `StallMargin`/
  `VMaxMargin` (`ENTRY-MARGINS`, both `TestDrone.cs`) verbatim, then asserts the pair invariant
  `CountKeys(s) == len(AirframeList(s))`, lane wrapping, all three `ResolveCount` sources *with their
  `src` labels*, both `1..16` clamps, the card-list-beats-`Cfg`-wholesale rule, and the v0.92 margins
  against `AIRFRAMES.md`'s roster — including that `StallMargin` stays **below 1.20**, because
  `stol-*` at 90 m/s on `SmallFighter1` is a ratio of exactly 1.200 (`270/3.6 == 75.0` exactly).

### `captures.db` is readable by someone who has never seen it

- **New `debugtests/CAPTURES-DB.md`** — every table and column with its type *and provenance* (scorecard
  metric / CSV header line / sidecar / filename / computed), the metric × segment-type matrix with live
  counts, the "always `select count(metric)` beside `avg(metric)`" idiom, the three NULL idioms
  (sparse-by-type, the `n_cols` era staircase, `json_extract` on `segments.skipped`), the six `sc_*`
  raw-sidecar twins and which to join on, **13 cookbook queries each run against the live index** and
  marked works-today / needs-`--cards` / needs-`--with-rows`, and a ten-item gotcha list. It exists
  because every trap in this schema returns a **plausible number rather than an error**.
- **`--stats`** — totals, per-batch table (mod version, captures, airframes, cards, aborts, `n_cols`,
  materialized rows), `n_cols` era histogram, per-airframe counts, parse failures. Run it first.
- **`--check [RUNTAG]`** — completeness: per-(run, airframe) capture counts with outlier and
  **STOPPED EARLY** flags, `rec` gaps **per session** (`rec` is a per-*process* counter), aborted
  captures with their stop reasons, parse warnings, unknown tags. With no RUNTAG it scans all 26
  batches and prints only the flagged lanes. It catches a dead lane: **R29's Darkreach flew 9 captures
  against 48 for every other lane**, which is invisible in every aggregate view.
- **`--diff RUNA RUNB [--metric M] [--tag T]`** — per (airframe, card, tag) `mean ± stdev%` in both
  batches and the B/A ratio, railed and `arm` segments excluded, grouped the way `compare-runs.py`
  groups and never pooled across airframes.
- **`--cards <dir>`** — `cards`/`card_airframes` dimension tables from `cards/*.json` (card id = file
  basename, so it joins straight to `captures.card`), which turns "which grid cells have we NEVER
  flown?" into a `LEFT JOIN`. Lanes expand only for real jsonKey lists, and
  `scorecard.card_setup_problems()` is the arbiter rather than a second copy of the rule.
- **`stdev()` / `median()` registered as SQL aggregates** (SQLite ships neither). `stdev` is the
  **sample** (n−1) form, matched deliberately to `compare-runs.py`'s `statistics.stdev` so a SQL noise
  floor and a compare-runs table cannot disagree — the population form is 6.9% smaller at the n=8 the
  shipped grid flies, which would read as "the noise floor moved".
- **`--query` is read-only by default** (`file:…?mode=ro`; `--write` opts out — the db costs ~30 s over
  344 MB to rebuild and a mistyped query should not be able to spend that), with `--format
  table|csv|json` and `--limit` (default 1000, `0` = uncapped) whose truncation is a **loud stderr
  line**. A write attempt becomes a one-line refusal naming `--write`, not a traceback.
- The selftest now also exercises the **`# override` header path**, which had never run on real data —
  no shipped card uses `config` — plus the aggregates, `--stats`/`--check`/`--diff` smoke runs, the
  repo's own `cards/` grid (asserting 0 `card_setup_problems`), and that the read-only handle refuses a
  `DELETE`.

### Cards: the attribution set flies a fleet, and the belowness axis has a third arm

- **New `cards/oblique-above-c.json`** — the 6° diamond centred **20° above** the horizon, so
  `alignFracH` becomes a 3-point line (−20 / 0 / +20) with `oblique-6-c` and `oblique-below-c` instead
  of a pair. It is an **offset** of `oblique-below-c`, not a negation of its elevations: negating flips
  the diamond, so the arm would start at the bottom and `obDR` would move up. Entry is 3000 m rather
  than 6000 so the climb gives comparable *mean* altitude and q to below-c's 3.3 km descent (the
  finite-thrust shortfall is documented in the card as a read-the-capture caveat). `-c` only, no
  absolute twin, `startSpeedCorner` 0.95 like the rest of the family.
- **The five `e*` attribution cards no longer pin `"count": 1`**, and they plus both `alpha-*` cards now
  name the **eight fixed-wing keys that clear the v0.92 gate at their absolute 250 m/s entry** —
  Fighter1, Multirole1, SmallFighter1, trainer, VTOLTrainer1, EW1, FastBomber1, Darkreach. `CAS1`,
  `COIN` and all three rotorcraft are excluded **by arithmetic**, not shipped as guaranteed pre-spawn
  refusals. This is free twice over: v0.94 removed the arm scheduler's concurrency stand-down, and
  **wall clock is set by replicates per lane, not by lane count** — lanes fly concurrently, so eight
  airframes cost what one does (R28: 384 captures across 8 lanes in 30m14s). A card with a short
  airframe list is leaving measurement on the floor. Their entry stays **absolute** on purpose:
  converting to `startSpeedCorner` would change what each card measures, and `e1-below-control` only
  works as a control if it matches `e1-below-suppress` exactly.
- **New `cards/TOMORROW.md`** — the campaign runbook: 8 ordered batches (5× `e*`, 2× `alpha-*`,
  `oblique-above-c`), ~46 min, ~528 captures, each with its lane count, airframes, wall clock and the
  question it answers; plus the install command, the F1 knob table, the checkbox-OFF list led by the
  three built-ins, and the two globals that still matter (`ScenarioRepeat` = 8 for the `alpha` batches,
  and `ScenarioArmToggle` **empty** for batches 6–8, which is the sharpest remaining foot-gun).
- **`cards/README.md` documents the `sel[0]` rule** — multi-card selection is supported and each drone
  flies the whole queue round-robin, but `airframe`, `count`, `repeat`, `armToggle`, `startAlt` and
  `startSpeed` all come from the **first selected card** and apply to the whole launch. The trap:
  `Register` binds each card's checkbox with `builtIn` as its default value (`ScenarioPlayer.cs:497`)
  and the built-ins register **before** disk is scanned, so on a fresh config `sel[0]` is
  `fixedwing-v2`, which declares none of those — the batch silently becomes one `Multirole1`, one
  replicate, no A/B, with the card you ticked flying second as a stimulus only. Nothing refuses.
  `Scenario/ScenarioCardSet` is the reliable selector.

### Tool hygiene

- **Deleted `debugtests/replay-pitcheff.py`** — dead since v0.67: its question (the v0.63/v0.64/v0.67
  pitch-effectiveness estimator A/B) is closed, its dataset no longer exists, its column header still
  labelled the **losing** variant "shipped", and `pEff` is a recorded CSV column `loopaudit.py` reads
  directly. `.gitignore` and `ARCHITECTURE.md` no longer name it.
- **`WOBBLE_SIGNALS` has one definition**, promoted to module level in `analyze-wobble.py` and consumed
  by `scorecard.py`. The import direction is the non-obvious part and is now written down: `scorecard`
  `exec_module()`s analyze-wobble (hyphenated filename ⇒ no plain `import`), so anything shared between
  the two must live on the **analyze-wobble** side; defining it in scorecard would close a cycle.
- **`flightscore.opposed(r, y)` is the one definition of a roll/yaw cross-fight** (both channels clear
  of `STICK_DEADBAND`, opposite signs). `gatechatter.rollYawAnti` and `scorecard.rollYawOpposedPct` call
  it. The predicate previously existed inline in three files against two spellings of the same 0.02 —
  three answers waiting to diverge on the next threshold tweak. Behaviour is byte-identical, so nothing
  rescores.
- Removed the dead `DERIVED_GATES` constant from `gatechatter.py`; documented its always-handled
  `--perm`/`--skip`/`--bytag` flags; and marked it a **closed investigation** in its docstring (answered
  in v0.85, `GATE-CHATTER-FINDINGS.md` §5a; the durable half is `flightscore`'s `xfightPct`).
- **Removed dead code in the mod**, no behaviour change: `ApplyEvolvedLegacy`'s unused `off`/`targetBank`
  parameters (dead since v0.60 removed `Legacy`; `Apply` still holds both as locals for
  `DetectAnomalies`' over-roll check and the `tBankE` column), the dead `_tBankFlown = targetBank` store,
  and `TestDrone.Live` (zero consumers).

### New findings write-up

**`debugtests/R32-FINDINGS.md`** — 63 captures / 37,868 rows / Darkreach × 5 lanes on `darkreach-05` /
18 departures / 3 pilots killed. Beyond the two G facts above: the R29 precursor **reproduced**
(34–56° of `targetBank` at |`azErr`| < 5° on a card whose largest step is 0.35°, on 0 of recs 01–31 and
12 of recs 32–63, appearing 1–2 replicates before the departure in every lane); a full-resolution
departure trace; and the **AoA-schedule authority failure** — `schedFloor = 0.3f` terminates the
utilization schedule at the same absolute place for a 27° ceiling on an 8.7 t Fighter1 and a 10° ceiling
on a 105 t Darkreach, i.e. a hardcoded constant deciding an outcome, which is the one-law smell.
`qSched` reads exactly 0.300 on **100.0%** of the 2,314 rows past |AoA| 20° against **0.0%** on 31 clean
replicates of the same card and airframe, while the law still commits 30% of its P demand into a plant
delivering **7.7×** the commanded rate in the *opposite* direction. Logged as `GENERALITY-REVIEW.md`
finding 18 (HIGH) and a new `LAW-CHARACTERIZATION.md` §7 item — **not** fixed here, and deliberately
sequenced *after* the roll-to-align precursor, because fixing the stand-down first would make some
departures survivable, which is worse than a departure that is legible.

R32 also retires the "harmless to results so far" note on the placement-tick reset defect (§7 #23):
R28's clean median was the **lower mode of a bimodal distribution**, and `|outP|` rails at 1.000 on 15
of 58 placement ticks — which on a 105 t airframe departs it *inside* the 6 s `arm`. Still deliberately
unfixed, for the unchanged reason that a discontinuity guard would clean the symptom and hide the cause.

## 0.95.0

**One key puts the OPERATOR airborne, so the control law can be hand-flown without building a
mission first.** **No control-law change** — no gain, gate, schedule or CSV column moved, no card
field was added, and nothing in the drone harness was touched, so every capture taken since 0.87
stays comparable.

The gap this closes is entirely about the human side of the loop. The harness has been able to put
*itself* at 4000 m and 250 m/s since v0.84 — that is what `ScenarioPlayer.PlaceOnCondition` does at
the start of every replicate — but the only way for a person to fly the same entry condition was to
load a mission, take off, climb, accelerate and eyeball it. Every "does this feel different?" pass on
a law change paid that toll, and paid it at an entry condition that was approximate anyway.

**Two cases behind one key** (`Sandbox/SandboxKey`, default **F4**), and the split is the design:

- **Already in an aircraft → it is PLACED.** `SandboxAlt` / `SandboxSpeed`, wings level, **current
  position and current heading kept**. Nothing spawns, so no aircraft is lost and no game state is
  rebuilt. This is `PlaceOnCondition` minus the card and minus the run anchor: a card needs every
  replicate to start in the same place, whereas a pilot pressing this wants to be where he was
  pointing, higher and faster. It also skips the fuel write and the entry audit — neither is a
  measurement here — and it does call `ChaseController.Forget(ac)`, for the same reason the card
  placement does: the integrators, rate filters and finite differences all straddle a teleport.
- **Not in one (spectating, ejected, on the ramp) → one is SPAWNED around you.** 500 m ahead of
  `Camera.main` on its flattened heading, at `SandboxAlt` / `SandboxSpeed`, and the game seats you.
  The camera is the only thing that reliably exists in this case — the same reason v0.90's drone lanes
  fall back to it rather than to the world origin.

**The safe-teleport primitive is now SHARED, not copied.** `ScenarioPlayer.ResetGLoadTrackers` and
`MoveAssembly` went `private static` → `internal static`, and `PlayerSpawn` calls both. This is the
single most important thing to know before writing anything else that moves an aircraft: **both
halves were learned by destroying the airframe.** Zero `Pilot.velocityPrev` before the velocity write
or the game differences velocity across fixed steps, reads ~870 g and applies four figures of damage
(v0.73); move every `partLookup[].rb` with the same rigid transform or PhysX pays back the stretched
`FixedJoint`s as ~`err/dt` of velocity (measured 19× err, R15). A second copy of that pair is a
second chance to ship one half of it, which is why the fix was `internal` rather than a new
implementation next door.

**Case B is `TestDrone.Spawn` with two arguments changed** — `player` and `HQ` filled in where the
drone call passes `null` for both — and everything downstream is deliberately the game's own doing:
`Player.SetAircraft`, the pilot's player state (`SetStartingAiState` is skipped precisely *because*
`player != null`, the mirror of what turns the drone AI off), the cockpit camera, the HUD, the map
icon, throttle and gear. None of it is reimplemented. Swapping airframes while alive is supported
because the game ejects the old one itself, so there is no despawn-first dance.

**It is not in `TestDrone.cs`, and that is not filing preference.** That file's load-bearing invariant
is that an aircraft can only enter its dictionary through `Spawn`, which asserts `ac.Player == null`.
A `player != null` spawn path sitting beside that assertion is a trap for the next reader. `PlayerSpawn`
is its own file and never touches the drone registry.

**New `Sandbox` config section**, four knobs, deliberately none of them shared with `Drone`:
`SandboxKey`, `SandboxAirframe`, `SandboxAlt` (4000), `SandboxSpeed` (250). Overloading
`DroneSpawnKey` would fire the batch launcher and "put me in the air" on the same press; reusing
`DroneSpawnAlt`/`DroneSpawnSpeed` would mean setting up a hand-flight silently re-bands the next drone
batch — a mismatch that never refuses and simply answers a different question, the failure mode v0.90
and v0.91 spent two releases removing.

**`SandboxAirframe` is the mod's first `AcceptableValueList`**, which ConfigurationManager renders as
a **dropdown** rather than a free-text box. It carries **13** keys: the 14 in
[`AIRFRAMES.md`](AIRFRAMES.md) minus `UFO`, which is event-only content gated by
`MissionManager.AllowEventContent` and would refuse in a normal mission. A single key, not a comma
list — one aircraft for one pilot, unlike `DroneAirframe`, which is a per-lane list for a fleet.

**Read OUTSIDE the `DroneEnabled` gate**, unlike every other spawn key in the mod. This is for
hand-flying, not for the harness, and requiring the drone subsystem to be armed before you could use
it would be a lie about what it does.

**`SandboxSpeed` is not envelope-checked**, unlike a drone lane (v0.92 gates those pre-spawn). A pilot
is not a batch: an out-of-envelope number decays or overspeeds within seconds and the operator sees it
happen, whereas refusing to place him would be more annoying than the acceleration. Check
`AIRFRAMES.md` if the number matters.

**Every refusal is a log line under a new `[sandbox]` prefix**, the same doctrine as `[drone]` and
`[card]`: no active server (single player is a host, so SP and hosting work and an MP client does
not), no `Spawner` in the scene, the `Encyclopedia` not loaded yet, no local player, no faction HQ
yet (the HQ is passed through from the player's own faction — `SetFaction(null)` would drop him out of
his faction entirely, which is a far more confusing outcome than a refusal), an unresolvable prefab
key, and `SpawnAircraft` returning nothing. The whole subsystem is one `grep` for `[sandbox]`, and the
success line names the airframe, altitude, speed, heading and crew count.

## 0.94.0

**Concurrent A/B: the swept arm knob moved off `Cfg` and onto the aircraft, so a whole fleet can fly
an attribution batch at once.** **No control-law change** — no gain, gate or schedule moved, and with
no sweep running every one of the five levers reads exactly the config value it read in 0.93, so
every capture taken since 0.87 stays comparable.

The limitation this removes: `Cfg.ScenarioArmToggle` named a `ConfigEntry<bool>` that the control law
read **globally**, so N aircraft physically could not fly different arms in the same instant.
`ScenarioPlayer.ApplyArm` therefore **stood the whole schedule down** the moment a second aircraft was
mid-card. Every A/B was a one-drone serial run — which is why all five `e*` attribution cards pin
`"count": 1` — and with a 10-airframe roster at ~30 min a card set, attribution was a 10× grind.

**The law reads the lever through the controller.** `ChaseController` gained an `Arm(ConfigEntry<bool>)`
seam: it returns this aircraft's assigned value when the assignment names that entry, and the live
config value otherwise. Exactly the **six** sites reading the five `(A/B lever)` bools were converted
(`RelativeTurnLead`, `IntegralStallGate`, `BelowAlignSuppress`, `AlignRateLead`, and
`MarkerRateFeedForward` at **both** of its lockstep sites). Nothing else was converted: this is the
sweep seam, not a general config indirection layer. **A new A/B lever must be read through `Arm()` to
be sweepable** — reading it as `Cfg.X.Value` still compiles and still flies, it is simply invisible to
the schedule, and `debugtests/test-arm-schedule.py` now fails on exactly that.

**The assignment lives in the registry, keyed by aircraft — not in the controller instance.**
`ScenarioPlayer.PlaceOnCondition` calls `ChaseController.Forget(ac)` on **every replicate** (the v0.84
per-replicate reset), so a plain instance field would be wiped at the start of every single replicate
and the sweep would silently do nothing while each capture still labelled itself `arm=0`/`arm=1`. It
is also the right home semantically: the arm is a property of *the aircraft's current test
assignment*, not of the controller's integrator state. `For(ac)` seeds a freshly built controller from
the map; **`Forget` deliberately does not clear it**. Exactly two things do: the suite's own `Finish`,
and `TestDrone.ForgetState` on despawn.

**The scheduler shrank.** `_armEntry`/`_armIdx` are per-instance; `_armSaved`, `_armOwner`, the
save/restore dance, the "another aircraft owns the schedule" refusal and the stand-down warning are
all **gone**, because nothing writes the global knob any more — so there is nothing to restore and
nothing for two suites to fight over. The `SettingChanged` re-entrancy guard around the arm write went
with them. `ScenarioPlayer.cs` is net shorter.

**Each aircraft runs its own ABBA off its own queue index** (`((i+1)>>1)&1`, unchanged). What that
buys: the drift-cancelling invariant — both arms at the same mean position in the batch — holds
*within every lane*, which is the correct unit of analysis, because `compare-runs.py` groups by
(airframe, card, arm) and never pools across airframes anyway. A 4-lane fleet card is four independent
A/Bs. What it does **not** buy, deliberately: the arms are not balanced across aircraft at a given
wall-clock instant.

**The capture cannot lie about which arm it flew.** `# config` now prints the five levers **as flown**
— through the same `Arm()` the law used — instead of the operator's F1 value, which would otherwise
sit on the same line as `arm=1` and contradict it. `arm=`/`armKnob=` are per-aircraft too
(`ScenarioPlayer.ArmTagFor`), and the run board's `ArmLabel` is now legitimately different per line:
four drones mid-ABBA read A/B/B/A.

**A card pinning the swept knob is still refused, for the mirror-image reason.** The arm now *wins*, so
the pin would change nothing about what flew while `# config` and `# override` both advertised it.

**New check: `python debugtests/test-arm-schedule.py`.** Same extract-compile-run trick as
`test-board-math.py`: it pulls the `ARM-SCHEDULE` region out of `ScenarioPlayer.cs` and the `ARM-SEAM`
region out of `ChaseController.cs` **verbatim**, compiles them with the .NET SDK and asserts the ABBA
sequence, the equal-mean-position invariant at every multiple of 4, the arm surviving a rebuilt
controller, two aircraft on opposite arms at once, and per-aircraft clearing. Plus four source
assertions the regions cannot make about themselves — `Forget` does not clear the arm, `For` seeds it,
`ApplyArm` writes no global, and all six lever sites go through `Arm()`.

**The `e*` cards' `"count": 1` is no longer required.** The JSON is unchanged (the pin is now a
choice, and a one-airframe attribution card is still a reasonable one), but the constraint that forced
it is gone — see `cards/README.md`.

## 0.93.0

**A card can now declare its entry speed as a multiple of the lane airframe's own corner speed:
`"startSpeedCorner": 1.0`.** **No control-law change** — no gain, gate or schedule moved, so every
capture taken since 0.87 stays comparable.

`startSpeed` is one absolute number for every lane. That is what makes the shipped 250 m/s grid
unflyable by `CAS1` (Vmax 205.6) and `COIN` (141.7): v0.92's pre-spawn gate refuses those two lanes,
correctly, so a card naming the whole 10-airframe fixed-wing roster flies 8 of it. The obvious
workaround — lower the number until everyone fits — re-bands every other lane at once and the
comparison stops being between airframes.

`startSpeedCorner` says it relative to the airframe instead, and the *coverage* is the lesser half of
the reason: at `1.0x` every lane enters at its own best-turn-rate point, i.e. the same **aerodynamic
state**, rather than at the same number. At `1.0x` the roster resolves to:

| airframes | entry at `1.0x` |
|---|---|
| `Fighter1`, `Multirole1`, `SmallFighter1`, `FastBomber1`, `Darkreach` | 180 m/s |
| `trainer`, `VTOLTrainer1` | 160 m/s |
| `EW1` | 120 m/s |
| `COIN` | 90 m/s |
| `CAS1` | 200 m/s — **still refused**, see below |

**`CAS1` is the one that does not come free**, and it is worth knowing before writing a roster card.
Its published corner speed (200 m/s) is *above* 0.95 × its Vmax (195.3), so `1.0x` clears the stall
floor and fails the v0.92 ceiling — the gate is right and the game's own numbers are simply tight for
that airframe. `0.95x` (190 m/s on `CAS1`) flies all ten fixed-wing keys.

**Resolution order** (`ScenarioPlayer.ResolveStartSpeed`): `startSpeedCorner <= 0` → `startSpeed`,
byte-identical to before this release. Else the lane airframe's `cornerSpeed` off
`TestDrone.TryEnvelope` × the multiple. Else — the envelope could not be read — **fail-soft back to
`startSpeed` with a named warning**, the same doctrine as the FBW/canard/helo probes: "could not read
it" is never "the corner speed is zero". A card with neither field is ungated, exactly as the
`rotor-*` cards already are.

**One resolver, and that is the whole job.** `startSpeed` was read on the placement, by the
entry-condition gate, by the force-entry key, by the throttle-ownership test and by three notices.
Converting only the spawn would have placed the aircraft at 180 m/s while `EntryConditionError` still
demanded 250 and refused the run forever. Everything now routes through one function; the instance
form caches on a reference compare (one Encyclopedia lookup per aircraft per card) because one of its
callers runs every fixed step.

**Per-lane, pre-spawn.** `TestDrone.SpeedOfLane(Preflight, jsonKey)` is the answer for the lane about
to launch, and `LaunchDue` resolves it once for both the spawn velocity and **v0.92's envelope gate**
— which is still live and now catches a card declaring a bad multiple (`2.0x` is over Vmax on most of
the roster). The batch-wide `SpeedOf` stays, for the callers that have no lane in hand, and
deliberately answers the absolute form only.

**The operator-facing numbers stay honest.** With a corner-relative card there is no single entry
speed, so the launch log and the run board print `1.00x corner (per airframe)` instead of a number no
lane will be placed at; the per-drone spawn line already carries each lane's actual m/s, and the
`[card] entry condition set:` line now names the multiple beside the resolved speed. No new CSV
column and no new `# entry` key: the resolved speed is already in that header and the sidecar already
records this airframe's `cornerSpeed`, so the multiple is recoverable from any capture.

No shipped card uses the field — the grid in `cards/` is untouched and every batch flown against it
remains comparable. `scorecard.py` bounds it offline at 0 or 0.5–3.0 (nothing at runtime does; an
out-of-range multiple surfaces as *refused lanes*, i.e. an empty batch), and
`test-card-model.py`'s synthetic card round-trips it as a fractional float.

## 0.92.1

**`frameMs` was measuring the fixed timestep and calling it frame time.** The column exists to show
that a frame hitch landed on one replicate's segment and not another's — that is the entire
justification for the launch stagger, and until now it was an assumption backed by a column that
could not test it.

`Time.unscaledDeltaTime` returns the rendered-frame delta only when read from a per-frame callback.
Read from inside `FixedUpdate` — which is where `TestDrone.SampleFrameTime` was called from since
the column was added in v0.86 — Unity substitutes `fixedUnscaledDeltaTime`, a constant. So the
column recorded the fixed step, every row, forever.

Measured on R27 (352 captures, 4 concurrent drones, 58.5 minutes): `frameMs` read **exactly 16.70 ms
on all 223,899 rows**. One distinct value, zero variance. It also missed a **119 ms hitch** that the
log caught while four recorders were open and sampling straight through it — the value only ever
moved when Unity's catch-up machinery engaged, making it a coarse stall flag masquerading as a frame
budget meter. The practical cost was that the harness could not answer "is there headroom for more
drones?", which is precisely what the column was added for.

The fix is a call-site move, not new machinery: `SampleFrameTime` is now called from `Update()`. The
hitch warning is unchanged in kind but becomes far more sensitive, since it now sees actual frame
times rather than only the ones large enough to distort the fixed clock. No CSV column was added or
removed — the contract stays at 64, and `frameMs` finally holds what its name says.

## 0.92.0

**A lane whose airframe physically cannot fly the card's entry condition is now REFUSED before it
spawns, with the numbers in the log line.** **No control-law change** — no gain, gate or schedule
moved, so every capture taken since 0.87 stays comparable.

The defect is one the harness has had since the card started picking the metal, and it is the same
shape as the one 0.90/0.91 removed from the `Drone*` knobs: *a wrong setting never refuses, it writes
a capture that scores fine and answers a different question.* Only this one cannot be fixed by
choosing better, because the setting is not wrong — it is impossible. Every `oblique-*`, `sweep-*` and
`e1`–`e3` card in the shipped grid declares a 250 m/s entry, and `CAS1` tops out at 205.6 m/s, `COIN`
at 141.7, the three rotorcraft lower still (`AIRFRAMES.md`). Put one of those in a card's `airframe`
list — which 0.91 made the natural way to fly a fleet — and the lane spawns, the placement writes a
speed the aircraft cannot hold, and the capture measures the decay back to whatever it *can* hold. It
segments cleanly, it scores, `compare-runs.py` pools it with the airframes that flew the real
condition, and nothing anywhere says the entry condition never happened. An unattended ten-airframe
batch is exactly where nobody is watching for it.

- **`TestDrone.TryEnvelope(jsonKey, out Envelope)`** reads Vstall / Vmax / corner speed / g-limit
  from `Encyclopedia.Lookup` — a public static `Dictionary<string, UnitDefinition>` filled by
  `AfterLoad` (decompile `:9718`) — so the question is answerable with **no aircraft instance**,
  which is the whole point: refusing after the spawn would already have created the unit. It reuses
  the spawn's own `Encyclopedia.i == null` readiness test rather than inventing a second one.
  Vstall/Vmax come from **`aircraftInfo`, converted from km/h**; the obvious
  `aircraftParameters.maxSpeed` is a *normalizer* (`aircraft.speed / maxSpeed`, `:15557`) that reads
  a flat 600 for every fast jet, and a check built on it concludes the Cricket can do 250 m/s.
- **Fail-soft, like every other probe here.** `false` means "could not read it", never "the bounds
  are zero" — the out-value is untouched, so there is no zero for a caller to mistake for a real
  bound, and an unknown envelope **never refuses a launch**. A probe that cancels a batch because a
  field was missing is worse than no probe.
- **The margins are `1.10 x Vstall` and `0.95 x Vmax`, and the floor is not the suggested 1.20 for a
  measured reason.** 1.10 Vs leaves 1.21 g before the stall (~34° of sustained bank), the least that
  lets a card measure a control law rather than a stall. But the shipped grid's tightest legitimate
  pairing is `stol-*` at 90 m/s on `SmallFighter1`, whose Vstall is exactly 75.0 — a ratio of exactly
  1.200. A 1.2 floor would therefore decide a card `AIRFRAMES.md` explicitly calls flyable by the
  float rounding of `stallSpeed / 3.6`. The ceiling stayed at 0.95: an airframe pinned at Vmax has no
  energy to manoeuvre and cannot hold the condition either, and the 250 m/s family clears it on every
  airframe that can fly it at all (tightest `Darkreach`, 0.895) while failing exactly the three the
  roster names.
- **One log line, and one lane.** The refusal names the airframe, the requested speed, the bound it
  violated and that bound's value, plus corner speed and g-limit so the operator can pick a workable
  number — then it flows into the *same* skip-or-cancel decision an unknown `jsonKey` already takes:
  with a multi-key list only that lane is skipped and the batch flies on; with a single key the
  launch is cancelled, because the next lane would fail identically. A refusal is always a log line,
  never a silent no-op.
- **The `.airframe.json` sidecar gained `infoStallSpeed` / `infoMaxSpeed` / `infoMaxWeight`**, so a
  capture is self-contained on the same question the gate asks — it recorded the whole capability
  block and not the two numbers a flyability check needs. Distinct key names from the existing
  `maxSpeed`, which is the `aircraftParameters` normalizer above and a different quantity.
  `infoMaxWeight` is advisory: its sibling `emptyWeight` is documented template junk (`AIRFRAMES.md`
  trap 3), so keep normalising by `massKg`. **No CSV column changed — still 64.**

**Known consequence, deliberately left loud.** `rotor-hover` and `rotor-bob` declare `startSpeed: 0`
meaning *hover*, but `SpeedOf` reads 0 as "the card doesn't say" and falls back to `DroneSpawnSpeed`
(250 m/s). A rotorcraft lane therefore now refuses on the Vmax ceiling instead of spawning at 250 m/s
and decelerating. That is the gate working: the mismatch was always there and always invisible. The
fix belongs in how the entry condition is *expressed* (a card needs to be able to ask for a real
0 m/s), not in the gate.

## 0.91.0

**A card is now the entire test, including which aircraft fly it and how many — so a batch needs no
F1 configuration at all.** Tick `Drone/DroneEnabled`, tick one card, press the spawn key. Everything
else the run needs is in the card file, which is the only place it can be reviewed before it flies,
committed to the repo, and read back off the capture afterwards. **No control-law change** — no gain,
gate or schedule moved, so every capture taken since 0.87 stays comparable.

The two fields that were still globals were the last of a specific failure. A `Drone*` knob that does
not match the ticked card **never refuses**: it spawns, it flies, it writes a capture that scores
perfectly well and answers a different question. v0.90 moved the airframe, altitude, speed, replicate
count and A/B knob into the card for that reason. What was left was *which* airframes and *how many*,
and those two are worse than the rest, because getting them wrong changes the population the batch
sampled rather than the conditions it sampled under.

- **`Card.airframe` is a comma list**, one jsonKey per drone lane, wrapping — exactly what
  `Cfg.DroneAirframe` has been since 0.86, and read by the same splitter. `"Fighter1, Multirole1"`
  with four drones is two of each. The plumbing already handled this; the only thing blocking it was
  v0.90's prose detector, which blanked any `airframe` containing whitespace. That test is now per
  **token** — split on comma, trim, then look for whitespace *inside* a token — so a fleet is a fleet
  and `"any jet at the fixedwing-v2 entry condition"` is still caught and still blanked with the same
  named warning. A jsonKey never contains whitespace, so a token that does is unambiguous.
- **New `Card.count`**, resolved in three steps by `ScenarioPlayer.ResolveCount`: the card's own
  `count` if it declares one; **else the number of airframes its list names**; else `Cfg.DroneCount`,
  i.e. exactly the pre-0.91 behaviour for a card that says nothing. The middle rule is the point of
  the field. A card whose airframe list *is* the fleet it wants tested has already said how many
  drones it needs, and taking the number from a global instead means twelve keys against
  `DroneCount = 4` flies the first four lanes and silently answers a different question. Set `count`
  explicitly only to fly a multiple of the list (8 over a 4-key list = two per airframe, lanes wrap).
  Clamped 1..16 wherever it came from, so a card cannot reach a fleet size the operator could not have
  set by hand.
- **`Preflight` carries `Count`/`CountSrc`**, `TestDrone.CountOf` is the accessor beside
  `AirframeOf`/`AltOf`/`SpeedOf`, and the launch log gained `N drone(s) [<source>]`. One ordering fix
  came with it: `RequestLaunch` now resolves `_plan` **before** setting `_pending`. It was the other
  way round — correct while the count could only come from `Cfg`, and a silent pin of every batch to
  the global the moment it could come from the card. The run board's PREFLIGHT header and `plant` line
  report the resolved count and its source too, for the same reason every other value there is marked
  `[from card]` / `[from F1]`: "4 drones" reads identically whichever decided it.

The five `e*` attribution cards now pin `"count": 1` themselves. That was previously a `DroneCount`
the operator had to set by hand and, worse, set *back* after any other batch — and forgetting it does
not refuse either. With more than one drone the arm scheduler stands down (the swept knob is one
process-global `Cfg` entry, so N aircraft cannot fly different arms in the same instant), the whole
batch flies one arm, and every capture still labels itself `arm=0`/`arm=1`. The A/B then reads as "no
difference" with nothing in the artifacts to say why.

**Documentation of the roster, which turned out not to exist anywhere.** New
[`AIRFRAMES.md`](AIRFRAMES.md): all 14 real jsonKeys with Vstall / Vmax / corner / gLimit / turn radius
/ dry mass, which have two seats, the pre-spawn `Encyclopedia.Lookup` query, and five traps in the
underlying fields — `aircraftParameters.maxSpeed` is a *normalizer* reading a flat 600 for every fast
jet rather than a Vmax, `aircraftInfo` is km/h where `aircraftParameters` is m/s, `emptyWeight` is
template junk shared across unrelated airframes, `mass` is dry, and **no service ceiling exists** in
the game at all. The data lives in Unity ScriptableObjects inside `resources.assets` with no text file
anywhere, so it was expensive to obtain and nothing in the repo recorded it. Now that a card names its
own fleet, it is the difference between a list that flies and a list that quietly does not.

Two things it immediately settles. **`Attacker1` does not exist** — an invented key that had
propagated through this repo's docs as the comma-list example for years, costing a refused lane to
anyone who copied it; the real attacker is `CAS1`. And the 250 m/s entry condition in every
`oblique-*`, `sweep-*` and `e1`–`e3` card is **unflyable by `CAS1` (Vmax 205.6), `COIN` (141.7) and
all three rotorcraft** — the placement writes the speed regardless and the capture measures the decay,
which is exactly the kind of quietly-wrong run this release is about.

**Also fixed:** `Cfg.DroneSpawnKey`'s description still said "2 km between lanes", drift from
0.90.1's `LaneM` change. It now says 6 km and why — the sustained-turn cards fly a 4.1 km circle.

Offline checks extended in the same change: `debugtests/test-card-model.py`'s synthetic card now
carries a comma-list `airframe` and a non-zero `count` and asserts both survive the Newtonsoft
round-trip (the airframe string byte-for-byte — `AirframeList` splits it per lane and `CountKeys`
counts the same tokens, so a serializer that reformatted it would change both the fleet size and which
lane flies what). `scorecard.py`'s `card_setup_problems` learned the per-token airframe rule — it
still had v0.90's whole-string one and would have rejected every valid fleet card — plus a `count`
0..16 range check, on the same rationale as `repeat`: the C# clamps, so a card asking for 40 would
silently fly 16 and no artifact would say so.

## 0.90.1

**No card file on disk has ever loaded.** Not one, from v0.71 to v0.90 — the entire `cards/` grid,
every card recorded from a human flight, all of it. R26 is the run that finally showed it: four
drones were pointed at an eleven-card `ScenarioCardSet` and flew the one built-in in it, eight times
each, because the other ten names resolved to nothing.

The cause is `UnityEngine.JsonUtility`, which **silently drops the `Seg[] segments` field in both
directions**. Every card the mod wrote came out with no `segments` key at all (look at any
pre-0.90.1 `rec-*.json`: it stops after `startAlt`), and every card it read came back with
`segments == null`, which `Validate` correctly rejected as `no segments — skipped`. Both halves of
the round trip failed the same way, so the two symptoms hid each other, and the startup line said
`0 from disk` every launch for nine versions.

What made it survivable for that long is the same thing that made it invisible: **the built-in cards
are constructed in C# and never touch a serializer**. Every gate, every A/B and every batch this
project has flown went through the one card path that could not fail — which is exactly why
`LAW-CHARACTERIZATION.md` could truthfully say "one card has ever been flown" without anyone reading
it as a bug report.

- **Both call sites now use `Newtonsoft.Json`**, which ships in the game's `Managed` folder — so this
  is still no JSON library of our own, just one that serializes the model as written. Unknown keys
  are still ignored (that is what `note` relies on) and a malformed file still throws where `Load`
  catches it, so the fail-soft contract is unchanged.
- **`debugtests/test-card-model.py`** is the check that would have caught it: it extracts the
  `CARD-MODEL` region of `ScenarioPlayer.cs` verbatim, compiles it against the game's Newtonsoft, and
  round-trips every file in `cards/`. A model or serializer change that drops a field fails offline
  now, with no game launch and no batch flown against it.
- **The three `rec-*.json` cards in the config folder are unrecoverable** — their samples were never
  written to disk. They will keep being skipped, correctly, until deleted.

**A two-seat drone flew everything at double rate — including the control law.** The second defect
R26 turned up, and the more damaging one. `Aircraft.pilots` is an **array**; every `Pilot` registers
itself with `JobManager` in its own `Awake`, and `JobManager.PilotAeroInputs` walks that flat list
calling `Pilot_OnAeroInputsApplied` on each. The harness's seam is a postfix on that method, so a
**two-seat airframe ran the entire per-aircraft step twice per fixed step**.

Measured: `trainer` and `FastBomber1` flew a 6 s segment in 2.97 s and a 30 s segment in 14.95 s,
against 5.97 / 29.95 for the single-seat `Fighter1` and `Multirole1`. That alone would only mean a
2× stimulus, but the control law was double-stepped inside one physics step as well — integrators
and rate filters advanced twice per `dt`, and every finite difference taken against a cached previous
attitude (`rollRate = (t.up − _prevUp)/dt`) read **zero** on the second call, because nothing had
moved between them. Those two airframes were not measuring the law at all.

The guard is a `Time.fixedTime` stamp per drone, placed *after* the dead/ejected despawn check so any
seat's death still despawns. Deliberately **not** the game's own `aircraft.pilots[0] == p` identity
idiom: a pilot that dies returns `PartResult.Remove` and is dropped from `JobManager`'s list, so
keying on seat 0 would silently stop ticking a drone whose front-seater was killed — and it could
never reach the despawn either, since that check sits on the invoking pilot. The spawn line now
reports the crew count, because seat count is prefab data with no code-side definition anywhere in
the game (there is no `crew` field to read); the log is the only place an operator can find out that
`trainer` has two seats.

Nothing on the crewed path was affected: the player's seam is `PilotPlayerState.PlayerAxisControls`,
and there is one player state per player.

**Lane spacing 2 km → 6 km.** Sized by the cards rather than by taste: a 360 at the 72° bank clamp
and the 250 m/s entry condition has radius `v²/(g·tan φ)` = 2.07 km, so neighbouring lanes flying the
sustained-turn family swept **overlapping ground tracks** and only ever missed because the launch
stagger put them at different points on the circle.

## 0.90.0

**The harness runs itself: the sky empties when a batch finishes, and a card now carries the whole
test rather than half of it.** Four changes, all in the uncrewed rig. **No control-law change
whatsoever** — no gain, gate or schedule moved, so every capture taken since 0.87 stays comparable.
The through-line is the same in each: an unattended batch is only worth flying if a setup mistake is
visible *before* the launch and nothing is left circling *after* it.

**1. A drone that has finished its card despawns itself.** The only automatic despawn was the
exception path, so a drone whose suite completed fell back to the built-in level-hold and orbited
until the despawn key or the mission end. `PruneDead` now also despawns any drone that has had **no
card running** for `IdleDespawnSec` (5 s, a const) — ONE rule, which is why it covers suite-complete,
aborted, refused *and* never-started with no path left over. The grace window is sized by what it has
to clear, not by taste: the gap between `NextCard` closing one recorder and `StartCard` opening the
next is a placement tick plus a frame, and anything shorter would despawn a drone between its own
replicates. This is not tidiness — a live drone keeps a full complex-physics aero job and all three
of its per-aircraft registries alive, which is the same frame budget the launch stagger exists to
protect and that `frameMs` was added to measure. Every despawn line now carries its reason.

**2. A shot-down drone is noticed.** Measured in R25: the operator destroyed a drone that had
finished its card and it stayed registered until the mission quit. `PruneDead`'s predicate is
`Aircraft == null || Aircraft.disabled`, and the game **never self-disables an `Aircraft` on damage** —
`Unit.disabled` is written only by `ServerDisableUnit` / `ReturnToInventory` / `OnDestroy`, and
`WaitRemoveAircraft` is fired *from* the disabled hook, so a shot-down aircraft keeps a live
GameObject reading `disabled == false` indefinitely. The check therefore moved to
`TestDrone.OnPilotStep`, the one place holding the `Pilot` the damage actually lands on: `p.dead ||
p.ejected` now despawns with the reason instead of early-returning. An airframe destroyed *without*
killing the pilot is covered one layer out — the card's own altitude floor aborts it on the way down
and the idle rule then despawns it — so there is no third case to add.

**3. Lanes key off the camera, not the scene origin.** With no local aircraft (ejected, dead,
spectating — which is what an operator watching a batch usually is) the lane fallback was
`Vector3.zero`. That is not merely invisible: it is the **same point on every press**, so a second
launch put lane *k* exactly where the first one did, while each drone's card anchor is its own spawn
point. `Camera.main` is both visible and observer-dependent. `_slot` also starts at `_live.Count`
rather than 0, so "press it twice" is safe even when nothing has moved.

**4. Cards are self-describing — the operator ticks ONE checkbox and presses the spawn key.** A card
already knew the airframe it was designed on and the speed and altitude it intends; `DroneAirframe`,
`DroneSpawnAlt`, `DroneSpawnSpeed`, `ScenarioRepeat` and `ScenarioArmToggle` had to be matched to it
by hand, five per batch, and a mismatch does not refuse — it produces a capture that scores fine and
answers a different question (R18's "energy failure" was exactly that). So:

- **`repeat`, `armToggle` and a generic `config` override list** are now card fields. `config` is a
  list of `{key, value}` pairs in the `"Section/Key"` grammar (bare key ⇒ section `Control`), with the
  value parsed by BepInEx's own `TomlTypeConverter` — one path covers bool/int/float/string/KeyCode,
  instead of a hand-rolled parser that would be a second, subtly different definition of what a config
  value is. That grammar now has **one** implementation (`SplitSpec`), shared by `ScenarioArmToggle`,
  a card's `armToggle` and every `config[].key`, so the three cannot drift into three spellings.
- **The drone spawn reads the card's `airframe`/`startAlt`/`startSpeed` in preference to the `Drone*`
  knobs**, resolved once per batch (not per lane — a checkbox ticked mid-stagger would otherwise change
  the airframe half way through), and the launch log names **which source won for each value**. That
  line is the operator's only confirmation: "4000 m" reads identically whether the card asked for it or
  a knob was just left there, and telling those apart is the whole point of the feature.
- **Every field falls back to its global when absent**, so a card that declares nothing behaves exactly
  as it did in 0.89 — which is what keeps the shipped grid and every ad-hoc recording valid.
- **Overrides apply BEFORE `ApplyArm` and BEFORE the recorder opens, and restore AFTER it closes.**
  Both halves are load-bearing. `ConfigFile.SettingChanged` drives `ManeuverRecorder.NoteConfigChange`,
  which stamps a `# cfg` line into every OPEN capture — so writing a card's own setup after its own
  recorder opened would record the card configuring itself as a mid-run config *change*, which is
  precisely the signal those lines exist to flag. Arm-after-overrides guarantees the swept arm wins
  even if the refusal below were ever bypassed.
- **A card that pins the very knob the A/B schedule is sweeping is REFUSED, loudly.** Pinning it flies
  every replicate on one arm while each capture still carries an honest-looking `arm=0`/`arm=1` label,
  so the A/B reads as "no measurable difference" and nothing in the artifacts says why. That is worse
  than a run that refuses and worse than one that visibly breaks, so it is the one override failure
  that is named and skipped rather than silently won by either side.
- **New `# override Section/Key=value …` header line** in the CSV, written directly under `# card`.
  It is a **header line, not a column** — the CSV stays at **64 columns** — because the value is
  constant for the whole capture by construction, and because `# config` already shows the *values*
  but cannot say the **card** chose them, which is the distinction a batch needs.
- **All 16 shipped cards migrated.** `airframe` held PROSE in every one of them ("any jet at the
  fixedwing-v2 entry condition") because nothing read it before this release gave it behaviour; the
  prose moved into `note` and `airframe` is now `""`. A jsonKey never contains whitespace, so
  `Validate` **blanks** any `airframe` that does, with a named warning — a hand-written card degrades
  to the pre-0.90 behaviour instead of failing a launch or trying to spawn a sentence.
- **`scorecard.py --selftest` enforces four card-setup rules offline**, because nothing at runtime
  will: `JsonUtility` ignores what it cannot parse and the apply path is fail-soft by design. It checks
  the jsonKey rule, the swept-knob conflict (compared *after* the grammar split, so `Knob` and
  `Control/Knob` are recognised as the same entry — a raw string compare is exactly how this would
  sneak through), the key grammar and non-empty values, and `repeat` in 0..20 (the mod clamps, so `40`
  would silently fly 20).

**5. An on-screen harness run board.** An unattended batch is 20+ minutes of wall clock whose only
progress signal was `[card]` lines in a text file. Top-left, drawn in `OnGUI`'s **pre-gate** band —
before `ShowOverlay`/`Enabled` and before the local-aircraft resolve, because the operator watching a
batch is usually in no aircraft at all, which is exactly when every gate below has already returned.
Two states: **FLYING** (one line per aircraft — drone number or `YOU`, card, run *x*/*y*, arm, segment
*x*/*y* and tag, seconds left in the segment, time left in the card, recorder sample count; the header
aggregates over the **max**, since the batch ends when the slowest lane does and the leader's ETA would
read as nearly-done with a full card still to fly) and **PREFLIGHT** (what WILL fly: card, replicate
count, per-drone total, and airframe/altitude/speed each marked `[from card]` or `[from F1]`), plus an
amber **NO CARD SELECTED** line for the commonest setup mistake — until now it surfaced only as a log
warning *after* the launch, by which point N drones are airborne measuring nothing. The preflight
values come from `ScenarioPlayer.Preview()` and `TestDrone`'s own three resolvers — the same pair the
launch itself uses — so the board physically cannot promise something the spawn will not do. It draws
nothing at all when `Drone/DroneEnabled` is off, and the preview is polled at 2 Hz because `OnGUI`
runs at least twice a frame and a repaint must not spam the log the way an operator keypress may.

**New offline check: `debugtests/test-board-math.py`.** The board's two non-trivial pieces — the
m:ss / "0.0s" formatter and the seconds-left-in-this-card sum — live between `BOARD-MATH` markers in
`ScenarioPlayer.cs`, written in plain numbers with no Unity types. The tool extracts that region
**verbatim**, compiles it with the .NET SDK and runs it against 23 cases, so it exercises the shipped
code rather than a Python copy of it that would drift and then agree with itself forever.

## 0.89.0

**The 0.88 entry trim is reverted — it was aimed at a phantom — and the real cause of the entry
transient is now measured.** Gate B (R23, 4 replicates of `fixedwing-sweep`, Multirole1, ABBA on
`RelativeTurnLead`) passed all four labelling criteria, and in doing so produced the capture that
disproves 0.88.

- **Run 01 disproves the lift-hole theory.** It is the first placement of the run, so no trim had been
  measured yet and it was written **untrimmed** — the exact AoA = 0 condition 0.88 blamed for the
  thump. It has the **cleanest entry of the four**: AoA rises smoothly 0.07° → 1.46° with *no
  overshoot at all*, and `off` peaks at 0.59°. The three trimmed replicates overshoot to 2.74–2.87°
  and peak at `off` 1.72–1.97°. Trimming the velocity did not remove the transient; it stacked on top
  of one.
- Reverted rather than kept-and-ignored, on a second ground: `_trimAoA` made each replicate's entry
  depend on a value measured during the **previous** replicate, which is a cross-replicate coupling in
  a rig whose entire purpose (Gate A) is replicate independence.
- The `# entry` line loses `aoaTrim=`; the CSV is unchanged at **64 columns** (it was a header field,
  never a column).

**The real finding: the per-replicate controller reset does not take effect on the placement tick.**
`PlaceOnCondition` calls `ChaseController.Forget(ac)` and logs `controller reset` immediately after,
yet at `tSeg=0.000` of every *placed* capture the controller still holds pre-placement state:

| signal | placed runs (02–04) | run 01 (no preceding card) |
|---|---|---|
| `rollRate` | **−58.99 / −58.66 / −58.65** | −0.16 |
| `rollRateF` (filtered, feeds roll damping) | −12.83, bleeding out over ~0.2 s | ~0 |
| `headingRateFilt` | **10.4 / 19.0 / 19.3** | 0.00 |
| `leadDeg` (anticipatory lead actually subtracted) | **6.8 / 12.4 / 12.5°** | 0.00 |

`rollRate = (t.up − _prevUp)/dt` reading −59 requires `_prevUp` to hold the *banked* attitude: the
placement snaps a ~79° banked turn to wings-level in one fixed step and the finite difference
straddles it (Δup·right ≈ 1.18 over dt 0.02 = 59). Every **direct** measurement on that row —
`bank`, `alt`, `pos`, `spd`, `aoa` — is correctly post-placement; only the derivatives are poisoned.
A freshly-`Forget`-ed instance cannot produce this, so the controller flying that tick is not fresh.

**This also retracts a Gate A claim.** R22 concluded "`iPitch`/`iYaw` read exactly 0.0000 on every
first row, so v0.84's `ctrlReset` does what it claims." That is not evidence: R21 already measured
`_iPitch` sitting at ±0.001 against a 0.12 cap for an entire 30 s turn, so it is ~0 coming out of a
turn whether or not anything reset it. `FLIGHT-PROTOCOL.md` is corrected.

No fix shipped for it in this release, deliberately: a discontinuity guard on the finite difference
would clean up `rollRate` while leaving `headingRateFilt`/`leadDeg` untouched, which would make the
symptom look fixed and hide the root cause on the next capture.

**Impact on results so far: none that invalidates a gate.** The transient is deterministic (the three
placed runs agree to within 0.02 on every affected signal), it decays inside the 6 s `arm`, and the
scored `turn360` segment starts after it. Gate A passed *with* it present.

## 0.88.0

**The entry placement is trimmed — the reset no longer drops the aircraft for a physics step.**
First finding out of the Gate A batch (R22, 8 replicates of `fixedwing-sweep`, Multirole1). The
placement wrote the velocity exactly along a level nose, which is **AoA = 0, i.e. zero lift**: row 0
of every capture read `aoa=-0.05 g=0.00`, the FBW then caught the fall at ~1 g (the audible thump on
every reset), AoA overshot to 2.14° and took ~0.7 s to settle at its true trim of 1.41°.

- **`_trimAoA`** is sampled every tick of a card's opening `arm` segment, so by the end of it the
  value IS that airframe's trim AoA at that card's speed, altitude and mass — the aircraft's own
  answer, not a solver's and not a constant. `PlaceOnCondition` then writes the velocity that far
  **below** the level nose. Zero until an arm has been flown, so a run's first placement is
  byte-identical to 0.87.
- **The nose stays level and the velocity is pitched down**, not the reverse. A card's `arm` demand is
  horizontal and the law puts the *nose* on it, so the equilibrium already has the flight path one AoA
  low; pitching the nose up instead would trim the aerodynamics and be corrected straight back down,
  trading one transient for another. This lands the placement in the steady state the arm was going to
  reach anyway, and leaves `off` at row 0 near zero so the stale-demand signal keeps its meaning.
- Recorded, not asserted: the `# entry` header line and the `[card] entry condition set` log line both
  carry `aoaTrim=`. The check is one row — `g` at row 0 should no longer read 0.00.
- **No control-law change.** Harness only, and it applies to both arms of any A/B identically, so it
  cannot confound an experiment.

Also in this release: `FLIGHT-PROTOCOL.md` Gate A criteria A2/A3 corrected — both were written
before there was a noise floor to write them against, and both flagged a rig that passes. See the
gate text for the replacements and why bare correlation was the wrong statistic.

## 0.87.0

**Uncrewed harness, phase 2: a drone flies the mod's real control law.** Everything under the
consumer was already per-aircraft (`ChaseController` v0.82, `ScenarioPlayer` + `ManeuverRecorder`
v0.86) — a drone's card demand was written and read by nothing, and `Drone.Fly` was still the
built-in level-hold. Now a drone starts a test card on its own first pilot step and chases that
card's demand through `ChaseController.Apply`: same law, same pipeline, same per-aircraft controller
and recorder the human flies, so a drone capture and a crewed capture measure the same thing.
**No gain, gate or schedule in the law changed.**

- **The aim demand is a parameter, not a global.** `Apply(ac)` is now a one-line wrapper over
  `Apply(ac, aimTarget)`; the player's wrapper passes `AimRig.AimForward` (one marker per process,
  and it is the human's), a drone passes its own `ScenarioPlayer.AimDemand`. That is the single
  reason `Apply` could not be shared before.
- **What `Apply` reads that a drone does not have** was exactly three things, all one-per-process and
  all the player's: the AimRig marker (passed in), the Rewired player-0 stick (the whole manual-override
  block is now gated on `!_uncrewed`, so a drone never reads it — and can never drag the human's marker
  onto its own nose via `ManualReorients`), and the native virtual-joystick crosshair in `FlightHud`
  (same gate). Nothing else in the pipeline is player-scoped.
- **`ChaseController._uncrewed`** is a per-instance bool with exactly one writer, `FlyUncrewed`, which
  is reachable only from `TestDronePatch` → a dictionary an aircraft can only enter through
  `TestDrone.Spawn`, which asserts `ac.Player == null`. So the crewed path cannot reach the new
  branches; `check-architecture.py` now enforces both halves of that (one writer, one calling file)
  rather than leaving it as an argument.
- **`FlyUncrewed(ac, aimDir)`** is `BeginFrame` + `Apply` in one call, because a drone has one seam
  where the player has two (prefix/postfix). The order is identical, and `TestDrone.OnPilotStep`
  still runs `Aircraft.FilterInputs()` afterwards — the FBW pass no pilot state is there to run.
- **The card owns the drone's throttle too.** `OnPilotStep` now calls `ScenarioPlayer.OwnInputs`
  between the stick write and `FilterInputs`, mirroring the player's seam postfix. Without it a drone
  would fly a whole card at whatever `ControlInputs.throttle` held, and `0` is the game's airbrake
  trigger — the R18 failure, where a bad throttle read as a control-law energy failure.
- **Cards start per drone, at its own spawn instant** (first pilot step, not at `Spawn`: a card's
  first act is a placement that rigid-moves every part rigidbody, which is not a thing to do to a
  half-built assembly). Per drone on purpose — one key starting N cards together would put every
  replicate on the same segment boundary, which is exactly what the launch stagger exists to prevent.
  `StartSuite` is the same body the player's run key calls; it refuses with its own `[card]` line when
  no card is enabled for that airframe class, and the drone then level-holds.
- **Refusals are loud.** If the instructor declines to engage mid-card (Enabled / WriteControl off, a
  rotorcraft without `ControlRotorcraft`, a detached cockpit) the card is **aborted** with the reason
  in the CSV's `# stop` line plus a `[drone]` warning — rather than quietly finishing the run on the
  level-hold and writing a capture that reads as clean. The engage line itself is tagged `[drone]`.
- The built-in level-hold survives for the one case with nothing to chase (no card running). It is
  still not the mod's control law: never tune it, and never compare a level-hold capture against a
  card capture.

## 0.86.0

**`ScenarioPlayer` and `ManeuverRecorder` are per-aircraft instances.** They were the last two
process-wide singletons in the harness: one card, one CSV, no matter how many aircraft were flying.
With N drones that is not a worse measurement, it is N aircraft flying whichever card started last
and their rows interleaved into one file under one header. Both now follow the registry `chase` got
in v0.82 — `For(aircraft)` keyed on `Aircraft.GetInstanceID()`, `Forget`, `Sweep`, and a `Player`
accessor for the HUD and hotkeys so a drone's numbers can never reach the screen. N drones now fly N
cards and write N CSVs.

- **What stayed static, and why** (the test is: *does this value reach a CSV row or a per-flight
  decision?*). `AnomalyLog` — one log stream per process. `WTMouseAimPlugin.RunIndex` — one run per
  process. The **card library** (`_cards`/`_enable`/`_cf`) — shared read-only config. The **on-screen
  notice** — one screen. The recorder's **take counter** — it numbers *files opened*, not aircraft
  state, which is what keeps takes unique across concurrent writers *and* `rec=` monotonic in time
  (`compare-runs.py` orders its A/B balance check by it). The **A/B arm schedule** — see below.
- **The ABBA invariant under N aircraft.** The swept knob is a `Cfg` entry the control law reads
  *globally*, so N aircraft physically cannot fly different arms at the same instant. The invariant
  ABBA exists for — both arms hold the same mean position in the batch, so a monotonic drift cancels
  — is preserved by keeping the queue index **and** honouring the schedule only while one aircraft is
  flying a card. It now has one owner: a second suite neither resolves its own (it would save the
  first suite's already-written value as the "original") nor restores one on finish, and `ApplyArm`
  **stands the schedule down loudly** if another aircraft is mid-card instead of flipping a global
  knob under it. Flipping mid-card mislabels part of the other capture; "don't advance while anyone
  else flies" degenerates to arm A forever under a launch stagger. Real concurrent A/B needs the knob
  to become per-aircraft state read through the controller — a change to how the law reads config.
- **`Forget` closes an open capture.** A drone despawned mid-card used to be able to leave a
  `StreamWriter` open with no `# stop` line — a truncated file that reads as a clean completion. Both
  of `TestDrone`'s removal paths now call one `ForgetState(id)` covering all three registries.
- **New column `frameMs`** (64 total), the rendered-frame time that fixed step saw. The launch
  stagger exists *because* a frame hitch lands on whatever segment is running, so N replicates flying
  the same segment at that instant stop being independent samples — an assumption backed only by a
  `[drone] frame hitch` warning in a log nobody diffs. Now per-row evidence.
- **Per-drone airframe.** `Cfg.DroneAirframe` accepts a **comma list**, indexed by lane and wrapping,
  so a batch can be heterogeneous; a single value behaves exactly as before. A bad `jsonKey` in a
  list costs its own lane and nothing else. Each capture self-identifies (sidecar `jsonKey`, the
  `# aircraft` header, and the drone filename), so `compare-runs.py`'s refusal to pool across
  airframes keeps working. **Loadout is still `null`** — the game's parameter is a `Loadout` object,
  not a name.
- **Header/row lockstep is now checked.** `check-architecture.py` counts the recorder's header
  columns and its `Sample()` row and fails on a mismatch, plus on CLAUDE.md's documented count
  drifting from the code. Two hand-maintained lists with no compile-time link had none.
- Drone captures now describe **their own** airframe: the header block read `GetLocalAircraft`, so a
  drone's CSV would have named the *player's* aircraft — silently defeating the pooling guard.

Not wired yet: a drone's card demand (`ScenarioPlayer.AimDemand`) has no consumer, because nothing
routes a drone through `ChaseController.Apply` — that is phase 2, and it is now unblocked on both
sides.

## 0.85.0

**The below-nose roll-to-align loop was positive feedback, and its own suppressor was being switched
off by the oscillation it exists to suppress.** Measured over 11 captures of the `elDn` card segment
(a 20° *down* elevation step), late 60% of the block, against its mirror `elUp` (a **larger** step,
upper hemisphere, same law) — `debugtests/GATE-CHATTER-FINDINGS.md` §5a:

| | `elDn` | `elUp` |
|---|---:|---:|
| mean `off` | **6.92° ± 2.40** | 0.03° |
| bank half-amplitude | **43.3°** | 0.11° |
| `outR` sign flips | **0.58/s** | 0.00 |
| corr(\|`azErr`\|, `blendWeight`) | **+0.918** | — |

`elDn` is the corpus's worst cross-fighting case (24% `REGRESSING`, jerk RMS 1.61 — ~3× any other
segment) with the plant *unloaded* and full authority available, while the larger step in the other
hemisphere converges to 0.03° and never touches the roll stick again. The loop: roll-to-align banks
the aircraft → bank plus pull swings the nose in azimuth → `azErr` rises → `lateralHold` rises →
`blendWeight` rises → more roll-to-align. Note what it is **not**: `blendWeight` sits 81% in the mid
band, so nothing rails and hysteresis would have done nothing (that hypothesis was tested against
sham-gate controls and killed — same document, §2).

- **`belowSuppress` is keyed to ROLL-INVARIANT belowness** (`BelowAlignSuppress`, default ON). The
  v0.67 suppressor asked "is the target below the nose" using `alignFrac`, which is measured in the
  **aircraft's own frame** — so the aircraft's bank changed the answer, and at 90° of bank a target
  straight down reads as exactly abeam. Rolling deleted the reason not to roll. That is the false
  ~85° bank equilibrium v0.67's own comment describes, restated as a feedback path. The same question
  is now asked in a **horizon-referenced frame around the nose** — axes built from `t.forward` alone,
  so no amount of roll can move the answer, and identical to the old value with the wings level.
- **The `(1 − lateralHold)` factor is deleted.** It gated the suppressor on azimuth error, i.e. on the
  symptom: `lateralHold > 0` on **88%** of ticks in that window and it removed **51%** of the intended
  suppression. Its stated job (a genuine down-*lateral* keeps its roll-and-pull) is already done twice
  over — `Clamp01(-alignFracH)` is itself a continuous belowness, so a target that is below *and*
  abeam is barely suppressed, and the existing `bigTurn` taper hands full roll-and-pull back for any
  large below-reorientation. This was the only term that let the loop's own output re-open its gate.
- **The `eAlign` channel gets a rate lead** (`AlignRateLead`, default ON). `phi` is that channel's
  entire error signal and the map was pure `phi/90` — a P-only loop against a plant with real roll
  inertia. `phi` is now led by its own **measured** rate before the map, exactly as `azErrPred` leads
  `azErr` for the turn command. It is *not* a second copy of the servo's `-rollRateF*RollDamping`: the
  bearing's total rate also carries the pitch/yaw closure (in a below-nose pushover the bearing sweeps
  while roll rate is ~0, and the align channel should stand down for precisely that) and the marker's
  own motion, so a marker sweeping around the boresight is **tracked, not braked** — the v0.83
  relative-rate lesson applied to this channel. Stands down inside the dead-astern wrap region, where
  `phi` is discontinuous and the existing two-rate anti-relay slew owns the dynamics.
  **No new constant:** the lead *time* reuses `Cfg.RollDamping`, the roll channel's already-tuned
  derivative time against the same physical loop, and the lead *angle* is that time × a live measured
  rate — so a sluggish airframe generates a small lead and a fast-rolling one a large lead, with no
  per-plane number anywhere. Same argument as the v0.78 feed-forward: the tuning-free part is the
  kinematics.

- **Recorder: 60 → 63 columns**, `bSup`, `bWt`, `phiLead`, for the same reason `aimRate` and
  `iGate`/`leadDeg` exist — "the fix fired and helped" and "the fix never fired" both read as a
  smaller roll oscillation. `bWt` in particular is the loop gain the +0.918 correlation was measured
  on, so it is the number that says whether the feedback path is still open. Recorded on **both**
  sides of **both** toggles, and unlike `leadDeg` these are *not* recoverable by arithmetic from the
  existing columns (neither `alignFrac` nor its roll-invariant twin was ever a column).

Both levers are checkboxes rather than a rebuild so the change is A/B-able inside one session with
`ScenarioArmToggle` — and they are **separate** levers on purpose: the main risk of the belowness
change is a regression in the upper hemisphere, which is unattributable if both mechanisms move under
one knob. Everything above is live geometry and measured rates only; a target at or above the nose is
untouched by construction, which is where the already-perfect hemisphere lives.

## 0.84.0

**The harness was manufacturing false positives; this is the gate on every A/B downstream of it.**
Forensics over ten sequential replicates of one card, one build, one config
(`debugtests/R21-FINDINGS.md`) found the replicates are **not exchangeable**: `terminalOffDeg`
correlates with run index at **r = −0.824** and `gSustained` at **−0.839**. Split the ten runs of that
*single unchanged arm* in half and the halves differ by **0.077° against their own 0.073° minimum
detectable effect** — doing nothing scored as a statistically significant result. Nothing in this
release touches the control law; it is entirely about making a measurement mean something.

- **The entry condition now actually re-establishes the entry condition.** Reading the ten captures
  back, the *placement* was never the problem — the first recorded sample of all ten runs is 250.1 m/s
  at 4000.0 m, the recorder's own precision. Three things leaked around it, and all three landed on
  the 6 s `arm` window, i.e. on the state the **scored** segment starts from:
  - **Position was never reset.** Only an altitude delta was applied, so the aircraft walked **30 km
    downrange** across the batch (`posZ` 527 → 30 395 m) and no two replicates flew the same air.
    The placement now snaps back to an **anchor** — position *and* heading, captured from the pilot
    on the first placement of a run and re-imposed by every replicate after it. Held in the
    `GlobalPosition` (datum-relative) frame, so a floating-origin rebase partway through a long batch
    cannot move the target out from under it.
  - **The aim demand was stale for one tick.** The placement returned without writing one, so `Apply`
    ran that same tick against the *previous* card's last marker and the freshly levelled attitude.
    Measured at the first recorded sample: `outP` +0.089 / +0.021 / +0.061 on runs 1–3 against
    **−0.487 / −0.487 / −0.487** on runs 8–10 — half a stick of leftover pitch. Those runs climbed
    during `arm` (3972 m vs 3965 m) and therefore entered `turn360` **slower** (271.3 vs 273.2 m/s).
    That is the observed entry-airspeed drift, visible in the recorded columns. The placement now
    writes the demand the card is about to ask for.
  - **The controller carried over.** `ChaseController` became per-*aircraft* in v0.82 and every
    replicate is flown by the same aircraft, so integrators, the heading/marker-rate filters, the
    `_pitchEff` estimator and the slewed output all crossed from the end of one run's 80°-bank
    descending turn into the next run's entry. The placement now calls `ChaseController.Forget(ac)`;
    `For()` rebuilds it on the next postfix call, probes and all.

  Both physics-write rules are unchanged and still mandatory: `Pilot.velocityPrev` is zeroed before
  the velocity write, and the snap-back is one rigid transform applied to **every** `partLookup[].rb`
  so no `FixedJoint` sees a relative change (a 30 km root-only move would be a spectacular version of
  the R15 explosion).

- **What is deliberately NOT reset, and what now records it.** *Engine spool* is not reset and does
  not drift — `OwnInputs` pins `ci.throttle` on every tick a card is loaded, including across the
  card boundary, so the engine is at the same steady state for every replicate after the first (`thr`
  records the commanded value, first-sample `spd` the achieved one). *Airframe damage* has no repair
  call and is permanent, so it is instrumented instead. *Session age* is unresettable by definition
  and is already the `tWall` column. New `# entry` header line per capture carries the reset
  provenance — pre-placement speed and altitude, `snapBackM` (how far the aircraft had wandered from
  the anchor), the fuel write, and `ctrlReset=1` — so a batch can covary out what it could not undo
  rather than be silently poisoned by it.

- **`ScenarioArmToggle` — A/B arms interleave ABBA instead of blocking A×N then B×N.** Name any ON/OFF
  setting (`RelativeTurnLead`, `IntegralStallGate`, …; `Section/Key` if it is not in `Control`) and
  one press of the run key flies both sides of it, alternating **off, on, on, off, off, on, on, off**
  by run. Blocking is exactly the design that converts a one-way session drift into a fake effect;
  ABBA lands the drift on both arms equally and demotes it to nuisance variance. The full schedule and
  its A/B tally are printed **before the batch flies** (and a count that is not a multiple of 4 is
  warned about, loudly), the knob is put back the way you left it when the suite ends, and each
  capture **names its own arm on its `# config` header line** — `arm=0` is A, `arm=1` is B, `armKnob=`
  names the setting. No filename convention, and `arm=` falls straight out of `scorecard.py`'s
  existing `cfg_params()` regex with no change on the Python side. Empty by default: off.

  *Follow-up, not done here:* `compare-runs.py` groups by airframe only, so grouping a batch **by
  arm** is a one-function change in `debugtests/` that this release does not make.

## 0.83.0

**The two defects behind the standing sustained-turn lag** (`debugtests/R21-FINDINGS.md`, ten
replicates of `fixedwing-sweep` on the KR-67). The card parked at a 9.4° azimuth lag that never
closed, with **nothing saturated**: 5.44 g of 9, 6.96° AoA of a 27° limiter, 39% pitch-stick reserve,
and only 63% of the airframe's available turn rate commanded. Every limit that *was* binding
(`predFloor` 82%, `MaxBankAngle` 97%, the roll blend 97%) was a limit in the **law**, not the plant.
Both fixes are behind their own checkbox, both default **ON**, and both are toggleable in-session
via F1 with no rebuild — the flip genuinely restores the old path.

- **`RelativeTurnLead` — the anticipatory lead was leading against the wrong rate.** `azErrPred =
  azErr - headingRateFilt·TurnLeadTime` treats the *absolute* nose heading rate as overshoot to be
  braked. But `azErr` is the nose-to-marker heading angle, so its own derivative is
  `markerRate - noseRate`; the v0.51 form is the true derivative **only when the marker is standing
  still** — which is exactly the regime it was measured in (eight recordings of a pilot correcting
  onto a fixed point). Tracking a *sweeping* marker, the nose is deliberately rotating **at** the
  target and the lead was braking that tracking rotation: measured 7.85° of lead against a real 9.31°
  error, i.e. **84% of a genuine error cancelled**, with `headingRate − aimRate = +0.009 °/s`. It also
  fought the v0.78 feed-forward head-on — that term adds `aimRate` to `omega` at unit gain while this
  one subtracted `TurnLeadTime·AssistTurnRateGain = 0.60` of the same rate back out, so **60% of the
  feed-forward never reached the plant**. Leading on the *relative* rate
  (`headingRateFilt − _aimAzRateFilt`) makes the term true PD damping on the azimuth error: identical
  to v0.82 against a stationary marker (marker rate is zero there), and no braking at all in a matched
  sustained turn, where the standing error finally sees the full configured `AssistTurnRateGain`.
  **Bounded by construction** — the brake/floor clamp still confines the result to
  `[azErr·predFloor, azErr]`, so no marker sweep in either direction can command more bank than the
  raw error already justified, and the v0.52 anti-relay argument is untouched.
- **`predFloor` was reviewed for deletion and KEPT.** It was binding on 100% of the settled window and
  holding the effective proportional gain at 0.28 of a configured 0.92, so it looked like the third
  stacked saturation to remove. It isn't: what it defends against is the v0.54 *rectifier* — heading-
  rate ripple pinning the prediction to 0 while degrees of real error remain, which produced the 0↔65°
  bank sawtooth at ~1.5 Hz — and that failure lives entirely in the **stationary-marker** regime, where
  `_aimAzRateFilt` is zero and the relative-rate lead is bit-identical to the absolute one. The change
  removes nothing the floor was guarding. What it does instead is make the floor **self-release** in
  the sustained case: with the tracking rotation no longer subtracted, `azErrPred` lands near `azErr`
  and the floor simply stops being the binding constraint. Deletion over addition, except when the
  thing being deleted is still load-bearing somewhere else.
- **`IntegralStallGate` — the integrator was gated dead exactly where it was needed.** `_iPitch`/
  `_iYaw` wound on `fineBlend = clamp01(1 − off/FineAngle)`, i.e. on error **magnitude**. At the
  observed `off ≈ 10.2°` against `FineAngle = 6` that gate is *identically zero*, and the capture
  bears it out: `iPitch` at ±0.001 against its 0.12 cap for the whole 30 s turn. The term whose entire
  stated purpose is killing steady-state residual was switched off precisely because a steady-state
  residual existed. The condition for integral action is not "is the error small" but "**has the
  proportional path failed to close this error**", so the gate is now `max(fineBlend, stall)` where
  `stall` is a **dimensionless ratio** — what fraction of the nose's own rotation is going into
  shrinking the error (R21: nose 11.58 °/s, error closing 0.033 °/s → 0.3% → stalled). A ratio on
  purpose: an absolute deg/s "is it closing" threshold is a per-airframe constant in disguise.
- **Windup is what the persistence half exists for.** The ratio alone cannot tell "stalled forever"
  from "hasn't started yet" — only time separates them — so it is held through an asymmetric filter,
  4 s to believe a stall and 0.2 s to drop it. Through a full-authority roll-in the gate reaches only
  ~0.25, and the instant the pull starts closing the error it collapses, leaving the existing leak the
  whole pull phase to bleed off whatever wound. Cap, leak and both v0.55 anti-windup freezes are
  unchanged, and `yawCapped` additionally suppresses the *new* path only — winding against a turn
  demand the airframe cannot fly is the one way a persistence gate winds forever, and that is the
  regime a low-limit STOL trainer lives in.
- **Recorder: 58 → 60 columns**, `iGate` and `leadDeg`, for the same reason `aimRate` exists. Both
  fixes make a standing lag smaller and so does a fix that never fired; without these a capture cannot
  tell those apart. `iGate` is the wind gate the integrator *actually* used (with the toggle off it
  equals the old `fineBlend` exactly, so "the gate never opened" is visible rather than inferred);
  `leadDeg` is the lead *actually* subtracted from `azErr`. Since `azErr`, `headingRateFilt` and
  `aimRate` are already columns, which branch ran is checkable by arithmetic, and `predFloor` binding
  is recoverable as `azErrPred` vs `azErr − leadDeg`. Both recorded on **both** sides of both toggles.

## 0.82.0

**`ChaseController` is one instance per aircraft instead of one pile of statics.** This is the
blocker phase 2 of the drone harness sits behind: the controller held ~90 mutable `static` fields —
integrators, low-pass filters, the anomaly ring buffer, the FBW/canard/helo reflection caches, the
phase and maneuver trackers — so N aircraft flown at once would not merely degrade each other's
captures, they would share one integrator and make every capture meaningless.

- **The control law is untouched, and provably so.** The refactor is `internal static class` →
  `internal sealed class` plus deleting the word `static` from 107 per-aircraft declarations. **No
  method body was edited** — not a gain, not a clamp, not a sign, not a reordering. That is the
  entire reason for doing it this way: with the bodies untouched the law is identical by
  construction, and any reference that *should* have been converted and wasn't becomes a compile
  error rather than a silently-shared float. The diff bears this out — of 110 removed lines, 107 are
  a pure `static` deletion and the other three are the class declaration and the two seam call sites.
- **`ChaseController.For(aircraft)`** is the only way to get one; it is keyed by
  `Aircraft.GetInstanceID()`, the same key `TestDrone` uses. Never `new ChaseController()`: a second
  instance for the same aircraft is a silently-reset integrator.
- **Eviction, so an unattended session stays flat.** `Forget(aircraft)`/`Forget(id)` is called from
  **both** of `TestDrone`'s removal paths — the deliberate despawn and the prune of a drone the game
  removed under us — and `For` sweeps out controllers whose aircraft Unity has destroyed. The sweep
  runs on the dictionary-**miss** path only, which happens once per aircraft rather than once per
  fixed step, so it costs nothing on the hot path.
- **The HUD reads `ChaseController.Player`.** `OnGUI` has no aircraft in hand and must show the local
  player's numbers, never a drone's, so `BeginFrame` publishes itself there only when its aircraft is
  the one `GameManager.GetLocalAircraft` calls local — the game's own definition, which an uncrewed
  drone cannot satisfy. Every HUD read is null-guarded with its pre-0.82 static default, so the
  overlay is visually identical.
- **What deliberately stayed `static`:** the Rewired player-0 cache, the anomaly stream's index and
  its three HUD-flash fields, and the `[anomaly:trail]` dump throttle — one process-wide input
  device and one process-wide log stream. Everything else, **including `LastPhase`**, is per-aircraft:
  that one feeds `ManeuverRecorder.Sample`, so leaving it shared would have written one aircraft's
  phase into another's CSV — capture corruption of exactly the kind this change exists to prevent.

## 0.81.0

**The harness can fly its own aircraft now — phase 1: spawn, fly, despawn, N at a time.** Every
measurement this project has taken cost a human sitting in a cockpit for the length of the card; a
four-replicate suite of `fixedwing-v2` is ~12 minutes of watching a marker sweep. New `TestDrone.cs`
spawns aircraft nobody is sitting in, owns their `ControlInputs`, and removes them again. **Nothing
is wired to the control law or the scenario player yet** — that is phase 2, and it lands on
`Drone.Fly`.

- **N drones, not one.** `TestDrone` keeps a live list plus a dictionary keyed by
  `Aircraft.GetInstanceID()`, and each `Drone` carries its **own** `Fly` delegate. Per-drone rather
  than one static because N drones need N independent controllers — a single shared delegate would
  funnel every drone through one instance's state, which is the same whole-file-of-statics problem
  the control law is being unwound from.
- **The AI is off by construction.** Spawning with `HQ = null` makes `Pilot.SetStartingAiState` bail
  straight to `parkedState` before any AI state is constructed, so there is no combat brain to fight
  for the stick. `SwitchState(null)` on top is belt and braces; the call site is null-safe.
  `PilotParkedState.EnterState` cuts throttle and sets the wheel brake below 1 m radar altitude,
  which is why drones spawn **airborne**.
- **`Aircraft.FilterInputs()` is called by hand.** The FBW and `RelaxedStabilityController` pass runs
  only *from a pilot state*, and an uncrewed aircraft has none — so raw `ControlInputs` would reach
  the surfaces and the drone would be a **different plant** from the one the law is tuned against
  (the FBW reads pitch/yaw as a commanded angular **rate**). Writing from a postfix on
  `Pilot.Pilot_OnAeroInputsApplied` also puts the write at the same point in the frame as the player
  path, which is what makes a drone capture comparable to a human one.
- **The player's aircraft can never be flown by this.** It can only enter the drone dictionary via
  `Spawn`, which spawns with `player=null` and then refuses (and destroys) anything reporting a
  `Player`. The postfix is a dictionary probe with a miss-returns; every other aircraft in the
  mission, and every AI, costs one lookup.
- **Staggered launch, because replicates have to stay independent.** `DroneCount` drones launch
  `DroneStaggerSec` apart (default 3 s) in parallel lanes 8 km abeam, 2 km apart, on the player's
  heading at key-press. A frame hitch lands on whatever segment is running when it happens — launch N
  drones on the same instant and one hitch corrupts the *same* segment in all N identically, which
  destroys exactly the independence they were flown for. Because that is an assumption until it is
  measured, `Time.unscaledDeltaTime` is now sampled every fixed step (`TestDrone.FrameDt`) and any
  frame over 50 ms logs `[drone] frame hitch` on the rising edge.
- **Refuses cleanly instead of throwing.** `SpawnAircraft` carries no `[Server]` attribute but ends
  in `ServerObjectManager.Spawn`, which needs an active server — so the launch is gated on
  `Spawner.IsServer`, the same question that will be enforced. Single player **is** a host, so SP and
  hosting work and an MP client is refused with a log line. Same for a missing `Spawner`, an
  unloaded `Encyclopedia`, and an unknown `DroneAirframe` key. A failed spawn leaves nothing behind.
- **New `Drone` config section, `DroneEnabled` off by default and genuinely inert while off** — the
  hotkeys are not read, and the seam costs one integer compare per aircraft per fixed step.
  `DroneAirframe` takes the same `jsonKey` a mission file's `aircraft[].type` uses (default
  `Multirole1`, which is what `harness/WTM-Range` already flies).
- Two known behaviours documented rather than worked around: despawning posts a kill message to the
  HUD (`Aircraft.ServerDisableUnit` calls `ReportKilled()` off a friendly airbase), and
  `UnitRegistry.persistentUnitLookup` is never pruned by the game, so each spawn leaks one dictionary
  entry for the life of the mission.
- The built-in level-hold is a two-gain cascade that exists **only** to prove the inputs land and the
  physics is real. It is not the mod's control law, shares nothing with it, and is scheduled for
  deletion in phase 2.

## 0.80.0

**`ScenarioRepeat` — fly the selection N times back to back from one key press.** Replicates were
already possible, but only by typing a card name repeatedly into `ScenarioCardSet`, a text field that
in practice nobody finds; ticking the checkbox instead gave exactly one run and looked like the card
was broken. A single run measures nothing — every metric needs a spread before a change can be called
real — so the replicate count is now the obvious control it should always have been.

- Default 1, range 1–20. Each replicate re-applies the full entry condition (speed, altitude,
  attitude, fuel) and writes its **own** capture file, so 4 replicates give 4 independent CSVs.
- The selection repeats as a **block** (A,B,A,B — not A,A,B,B) so one-way session drift lands on every
  card equally instead of stacking on the last one.
- Expanded after the airframe-class filter, so the number means "runs you will fly", not "runs
  requested, some of which silently vanish". `ToggleSuite`'s existing `suite start: N card(s)` line
  stays the single authoritative count — the expansion deliberately logs nothing of its own, since
  `SelectCards` is also called by the standalone entry key, which flies nothing.

## 0.79.0

**New built-in card `fixedwing-sweep` — 36 s of `arm` + `turn360`, nothing else.** The v0.78 question
is about one segment, and answering it with `fixedwing-v2` costs ~3 minutes per replicate. Four
replicates of the short card cost 2.5 minutes total, which is the difference between an A/B that gets
run on both arms and one that gets run once and argued about.

- **It carries its own baseline; it is NOT comparable to `fixedwing-v2`'s `turn360`.** There the sweep
  runs last, entering at ~235 m/s off a spent energy state; here it enters at the gated 250 m/s, so
  the same derived 12.066 °/s demand needs n=5.46 instead of 5.24 — about 4% harder. Both A/B arms
  must therefore be flown on *this* card. Scoring an `ON` run of the short card against R19's 9.536°
  would be comparing two different flight conditions and calling the difference a law change.
- No new segment tags (`arm` and `turn360` are both already in `scorecard.py`), so the card/scorer
  pair that silently drifted in v0.71 is not touched here.
- Nothing else changed: the control law, the config surface and the recorder are bit-identical to
  0.78.0. `MarkerRateFeedForward` remains the live A/B toggle and `mrFF=` in the CSV header remains
  what identifies which arm a capture flew.

## 0.78.0

**The aircraft tracked a sweeping marker perfectly and stayed 9.54° behind it the whole way.** Four
valid replicate runs of the `turn360` segment: the marker sweeps at a constant **12.066 °/s**, the
aircraft **achieves 12.02 °/s** (±0.01 across runs), and it holds a **standing 9.54° azimuth lag**
with a stdev of 0.021°. Nothing is saturated — |outP| max 0.587, |outR| max 0.793, 5.17 g of a 9 g
limit, AoA 7.7° of a 27° ceiling. The rate is right and the pointing is wrong, steadily, with margin
everywhere.

- **The azimuth loop is pure proportional in this regime, and its one integral term is dead.**
  `_iYaw`/`_iPitch` wind on `fineBlend = clamp01(1 - off/FineAngle)`, and with `FineAngle` = 6 that is
  *exactly* 0 at `off` = 9.5. The CSV confirms it: both integrators flat 0.000 for the whole 30 s. A
  P-only loop cannot produce a rate without an error to produce it from — e_ss = ω/K = 12.07/1.31 =
  **9.2°**, which is the measurement to a tenth of a degree. The lag was never a tuning failure; it
  was the loop doing exactly what its structure requires.
- **Feed the rate forward instead of making the loop earn it.** The marker's own signed world-azimuth
  rate is differentiated across the fixed step, low-passed with the *same* time constant as the nose
  heading rate (one shared const now, so they cannot drift apart — they meet inside the same `omega`,
  where a tau mismatch reads as phase, not gain), and added straight into the commanded turn rate at
  **both** lockstep omega sites. Differentiated via `Atan2`/`DeltaAngle`, so the ±180° wrap is a no-op
  instead of a 21600 °/s spike.
- **Gain is exactly 1.0 and there is nothing to tune.** Matching the marker's rate is kinematics, not
  a per-airframe constant. It is added *before* the existing achievability cap, so the probed
  per-airframe `omegaMax` bounds it exactly like the proportional demand — it can never command a turn
  the airframe cannot fly — and `yawCapped` still reflects the total demand.
- **Nothing that points, captures or holds can move.** The feed-forward is identically zero whenever
  the marker is stationary, and every card segment except `turn360` is a step to a fixed direction
  followed by a hold. Only sustained tracking of a moving marker sees any change at all — which is
  what makes this scoreable against the R19 baseline in a single session.
- **New config `MarkerRateFeedForward`** (Control, default on). It exists purely as the A/B lever: fly
  four runs on, toggle it in F1, fly four off, no restart and no DLL swap, everything else
  bit-identical. Off is byte-for-byte v0.77 behaviour.
- **New CSV column `aimRate`** (58 total, appended last so column-indexed analyzers keep working) — the
  filtered signed marker azimuth rate, recorded on *both* sides of the toggle. Without it a run cannot
  distinguish "the feed-forward fired and helped" from "the feed-forward never fired": both show up as
  a smaller azimuth lag, and only one of them is the fix.

Not fixed here, deliberately — one variable per scored change: the az-step steady residuals
(0.16 / 0.23 / 0.49 / 0.77°), the 89° bank that overshoots the law's own declared 72° `MaxBankAngle`
(that ceiling is enforced on `targetBank`/`tBankE`, and the sustained-turn path bypasses both), and
the dead integrator gate itself (`fineBlend` zeroing every integral term outside the 6° fine cone).
Each gets its own scored change.

## 0.77.0

**R18 flew the whole card at idle, and nothing in the capture said so.** The entry force and the
placement key both worked (v0.76 holds), so all four runs got airborne on condition — and then bled
250 → 116 m/s, dropping 3.5 km until two of them tripped the altitude-floor abort. The control law
was never involved: engine at 33% RPM for 189 seconds.

- **The cause is a config value that outlived the meaning it was written with.** BepInEx only writes
  a key it has not already written, so changing a code default never reaches an existing install.
  v0.73's `ScenarioThrottle = 0` meant *"use the airframe's own cruiseThrottle"*; v0.74 rewrote the
  knob so 0 meant a literal zero throttle, and the 0 already on disk silently changed meaning under
  it. The stored value wins forever, and it never announces itself.
- **The floor was an epsilon where it should have been a throttle.** `EntryThrottle()` clamped to
  0.001 — one ulp clear of the game's exact-zero airbrake test (`Airbrake.Update` reads the *same*
  `ControlInputs` the card writes: `openAmount += (throttle == 0f ? +open : -open)`), so it was
  technically safe and completely useless. 0.001 is idle: `Turbojet.FixedUpdate` spools toward
  `Mathf.Lerp(minRPM, …, t)`, and at t≈0 the target is still `minRPM` — the observed 33% is the
  engine's own idle floor, not a throttle-mapping bug.
- **Below a manoeuvring throttle now means UNSET, and heals itself.** Under 0.25 snaps back to the
  default in the config entry, which fires `SettingChanged` — so the heal is logged as a `[config]`
  line, lands in the recording header, and leaves F1 showing what is actually flying instead of a
  value the card is quietly ignoring. A stale install fixes itself on the next card; the card path
  can no longer write exact zero, so it can no longer open the airbrake either.
- **New CSV column `thr`** (commanded throttle, 57 total, appended at the end so column-indexing
  analyzers keep working). Throttle is the one flight input a card takes over and the only one the
  capture could not show — so an idle run was indistinguishable from a control-law energy failure.
  Commanded, not achieved: the engine lags it through its own spool, so a disagreement between this
  column and the speed trace is itself the signal.
- **The card-start log line now states the throttle it is flying.**
- **`analyze-wobble.py --digest` was silently reporting zero anomalies — on every capture ever.**
  `load_anomalies()` rebuilt the sidecar path as `mouseaim-anomalies-<session>.log`, but the real
  name carries version and run first (`mouseaim-anomalies-v0.76.0-R18-<session>.log`), so the
  `open()` always missed and a bare `except OSError: pass` turned the miss into an empty list. R18
  had 11 anomalies per run and the digest showed none. It now scans every `mouseaim-anomalies-*.log`
  beside the CSV and filters on the `rec=` field the lines already carry — the filename stops being
  load-bearing. Regression test added; verified against R18 (0 → 11).

Not fixed here: the recorder still has no aircraft-destroyed column, `scorecard.py` does not yet
reject a run on out-of-band `thr`, and the altitude floor is still a fixed 500 m constant rather
than a card-declared one.

## 0.76.0

**Same explosion, one layer down — and the fix for it was the wrong fix.** v0.75 merged the aircraft's
part rigidbodies onto the root before moving it. That worked from the entry key and destroyed the
aircraft from the run key: identical code, opposite outcome.

- **`Destroy` is deferred.** `SetSimplePhysics` → `MergeWithParent` calls `Destroy()` on the part
  rigidbodies and joints, and Unity defers destruction to **end of frame**. So when the call returns,
  every joint is still alive and still connected.
  - The **entry key** fires in `Update`: merge → write → frame ends → destroys processed → *then*
    physics. The stretched joints never exist during a simulation step.
  - The **run key** ran in `FixedUpdate`: merge → write → `Physics.Simulate()` immediately, same
    frame, joints alive and now stretched by the full displacement. Same explosion as v0.74.
  - The pilot found the tell without the mechanism: pressing the entry key *then* the run key
    survived, because the aircraft was already on condition and the displacement was ~0.

- **Replaced the merge with a rigid transform of the whole assembly.** Apply the same rotation about
  the same pivot, the same translation and the same velocity to `Aircraft.rb` *and* every
  `partLookup[].rb`. No joint sees a relative change, so there is nothing for the solver to correct.
  - Destroys nothing, so there is no deferred-destruction hazard and **no frame staging** — the
    intermediate 3-phase placement machine, the owed rebuild, and its Update-side safety net are all
    deleted. It is a single call again, correct from either clock.
  - Works unchanged in simple physics: merged parts share the root's `Rigidbody` and are skipped by an
    identity check, so there is no physics-mode branch at all.
- **It also fixes the broken cockpit HUD**, which was the same bug wearing a different hat.
  `FlightHud` caches the cockpit's `Rigidbody` in a private `cockpitRB` field, set **once** in
  `SetAircraft()` — which is called from exactly one place (`CameraCockpitState.EnterState`) and is
  guarded by `this.aircraft != aircraft`, so it never re-fires for an aircraft you are already in.
  `FlightHud.Update()` then early-outs on `if (!(cockpitRB != null)) return;`. The merge destroyed
  that Rigidbody, Unity's `==` override started reporting the stale reference as null, and the whole
  Update body stopped for the rest of the flight: flight-path marker, velocity vector, pitch ladder
  and heading tape all froze together. The AoA *numbers* were still being computed correctly — they
  re-read `cockpit.rb` fresh every call — but the AoA bracket is anchored to the frozen marker
  cluster, so it looked like the AoA readout had died. Nothing is destroyed now, so nothing goes stale.
  - **A HUD already broken by v0.75 does not heal itself** — `SetAircraft` only re-fires on a
    *different* aircraft, so changing camera view will not fix it. Respawn or restart the mission.
  - Two further round-trip defects found and now moot: control-surface `HingeJoint`s (`movingJoints`)
    were destroyed by the merge and **never rebuilt** by `SetComplexPhysics`, and
    `SetComplexPhysics` resets centre of mass but **not** the inertia tensor.
  - The game itself never does this round trip on a player-occupied aircraft: `SetSimplePhysics`/
    `SetComplexPhysics` run only via `SetLocalSim`, i.e. once at spawn. Every subsystem downstream was
    written assuming that invariant, which is why so much broke at once.

- Placement failure now refuses the run from the card path too, not just the entry key.
- The altitude floor no longer aborts a card **before** the placement has run. It gated on raw
  altitude, so pressing the run key on the runway refused the run at 151 m instead of lifting the
  aircraft to the card's 4000 m entry — the floor now guards a *running* card only.

## 0.75.0

**The entry force was still destroying the aircraft — for a second, unrelated reason.** v0.74 fixed
the phantom G reading; this fixes the real velocity spike underneath it. Session R15 pressed the run
key three times while already on condition (4000 m, ~250 m/s, level) and lost the airframe every
time, which ruled out the velocity delta as the cause outright.

- **An aircraft is not one rigidbody.** Under complex physics — what anything the player flies is in
  — `Aircraft.SetComplexPhysics` unparents every `AeroPart` to the world, gives it **its own
  `Rigidbody`**, and joins it back to its parent part with a `FixedJoint`. Writing `Aircraft.rb`
  moves the fuselage root and leaves the wings, tail and gear where they were: every joint is
  stretched by the full displacement, and PhysX pays that back as a velocity impulse of roughly
  `err/dt` across the whole assembly. The G path then reads the result and destroys the airframe.
  - Measured from the R15 anomaly trails: a **14 m** altitude step added **~262 m/s**, a **35 m**
    step added **~665 m/s** — **19× `err` in both**, i.e. linear in the displacement. That linearity
    is the constraint solver's signature; it is not game logic and there is nothing in C# to patch.
    Reported G: **133 g** and **342 g**.
  - Fix: `SetSimplePhysics()` **before** any `rb` write. That merges every part back onto the root,
    restoring its exact local position and destroying the joints, so there is one body to move and
    nothing left to stretch. It is the same ordering the game itself uses at spawn — `OnStartClient`
    writes position, rotation and velocity *before* the call that builds the per-part bodies.
  - `SetComplexPhysics()` rebuilds them, but **two frames later**: `MergeWithParent` `Destroy`s the
    part rigidbodies and Unity defers that to end-of-frame, so rebuilding on the same frame would
    have `AddComponent<Rigidbody>()` land on a component that is still present.
  - That rebuild is **owed, not opportunistic**: `Aircraft.CheckPhysicsLod` — the game's own restore
    path — has no callers in 0.34. Nothing else will ever undo the merge.
  - v0.74's `velocityPrev` zeroing stays. It was correct and is still needed; it just addressed the
    smaller half. The two failures look identical and have nothing to do with each other: one is a
    phantom reading of our own write, the other is real velocity the aircraft genuinely acquires,
    one or two ticks later, from a mechanism the mod never touched.

- **New key: on-condition (F3, `Scenario/ScenarioEntryKey`).** Puts the aircraft on the first enabled
  card's declared entry condition — speed, altitude, wings level, heading unchanged, fuel set —
  **without starting the run**. Set up, look around, press the run key when ready. It is also the
  isolated test for the teleport itself, which is worth having: the placement has now been the cause
  of two separate airframe losses, and until this key existed it could only be exercised by
  committing to a 3-minute capture.
  - Card selection is now shared between the two keys (`SelectCards`), so F3 places you exactly where
    the run key would have started you. Two answers to "which card" is how they drift apart.
  - `ForceEntryCondition` no longer carries the "is forcing enabled / does this card declare a
    condition" guards — those belong to the card path and were in the way of calling it directly.

## 0.74.0

**Three bugs the first forced-entry flight session (R14) found, all in v0.73's own new code.**

- **The entry force was destroying the aircraft.** Pressing the run key while slow, diving, or at
  high AoA killed the airframe on the spot; pressing it while already near the card's entry
  condition was harmless. Cause: the game derives G by **differencing velocity across fixed steps**
  (`Pilot.Pilot_OnAeroInputsApplied`), and past **20 g** calls `TakeGForceDamage(g²)`, whose damage
  goes as `(g² − 400) × 0.007`. A teleport is a one-tick velocity *step*, so setting 250 m/s onto an
  aircraft whose velocity vector was 28° off the nose reads as ~870 g and applies four figures of
  damage. The fix zeroes `Pilot.velocityPrev` (and `Aircraft.velocityPrev`) *before* the velocity
  write, taking the engine's own escape hatch — that zero check exists so a freshly-spawned aircraft
  doesn't report a spike on its first tick, which is exactly why the game's own spawner can set
  `rb.velocity` on an airborne mission aircraft and get away with it.
  - **Because damage goes as the square of G, this was never binary.** R14's one "good" run still
    took a ~150 g step at entry and roughly 155 points of damage before it flew a single segment.
    Runs captured under v0.73 with a non-trivial entry delta were flown on a damaged airframe and
    should not be pooled with v0.74 captures.
  - A failed entry force now **refuses the run** instead of falling through. Forcing bypasses the
    pre-flight gate, so falling through would have flown the card from whatever state the pilot was
    in and scored it as if it were on condition.
- **The card was flying on afterburner.** `ScenarioThrottle` defaulted to the airframe's own
  `cruiseThrottle`, on the assumption it meant "the throttle this aircraft cruises at". It does not
  — it is the **AI pilot's cruise-hold setpoint** (0.9 on the Ifrit), used only by the AI state
  machine, and it lit the burner. The aircraft then accelerated to **439 m/s** and pulled **9.34 g**
  against a 9 g limit on the `az150` segment (and 9.25 g on `reversal`) at only 4.3° AoA — a
  high-speed overstress, not a stall. **A baseline has to be a speed the airframe can still
  manoeuvre at, not its fastest.** Default is now a flat **0.7** for every airframe.
- **The airbrake was still the pilot's.** v0.73 forced `ControlInputs.brake = 0` — but that field is
  the *wheel* brake. The game's `Airbrake.Update` opens the boards whenever `ControlInputs.throttle`
  is **exactly 0**, and it reads that every *rendered* frame while v0.73 only wrote throttle on the
  *fixed* step, so an idle lever cracked the boards open on every frame in between and bled energy
  off-script. New Harmony patch **`PilotThrottlePatch`** on `PilotPlayerState.PlayerThrottleAxis1Controls`
  (which runs in `Update`, and which the mod had never patched) skips the native body outright while
  a card plays, so the hardware axis never reaches `ControlInputs` at all. Side benefits: the
  throttle HUD now shows what the card is actually flying, and `customAxis1` — written by the same
  method — stops being an uncontrolled input during a capture. Throttle is floored at 0.001 so a
  pinned value of 0 can never re-trigger the airbrake.
- A hover card (one that declares no entry airspeed) keeps the pilot's collective — pinning a fixed
  throttle on a rotorcraft would just drive it into the ground or the sky.

### WTM-Range — the "isolated" range was spawning AI, and had no way in

The range had `"factions": []` and `"airbases": []`, on the assumption that empty meant isolated. It
means the opposite. `FactionHQ.OnMissionLoad` runs for every faction HQ baked into the map —
`Terrain_naval` always carries Boscali and Primeva — and `Mission.EnsureFactionExists` auto-inserts a
**default** `MissionFaction` for any the JSON omits, with `AIAircraftLimit = 6`. `DeployAIAircraft`
then starts filling the range about five seconds in. Emptying the list didn't remove the factions, it
removed the mod's control over them. It also left the player with no faction to join and no airbase
to spawn from, and the pre-placed `"faction": ""` aircraft spawned neutral and uncontrollable.

Fixed by listing **both** factions with an explicitly zeroed AI budget (the shipped "Free Flight —
Ignus Archipelago" mission does exactly this), enabling one real airbase, and giving the subject
aircraft a real faction. Ground truth came from the shipped mission itself: built-in missions are
plain-text JSON inside `NuclearOption_Data/resources.assets` (classic `Resources.LoadAll<TextAsset>`,
not addressables), so the faction and airbase names are verbatim rather than reconstructed.

`check-mission.py` enforced the wrong invariant and passed the broken file, so it now checks the
inverse: every map HQ listed, each AI-budget field explicitly 0 (the class defaults are the trap), at
least one airbase, and every `UniqueName` matched against the real per-map list. An unrecognised
airbase name is **not** a load failure — `Mission.SetupAirbase` only logs and drops the entry — so the
validator is the only thing standing between a typo and a wasted test flight.

**Known gaps this session exposed, not fixed here:** the recorder has no aircraft-destroyed column
and the card has no watchdog, so a dead aircraft leaves the capture silently open until the run key
is pressed again (both failed runs produced a 1-row CSV closed by a manual keypress). And the card's
demanded turn rate is derived **once**, from entry airspeed — if the aircraft still accelerates at
0.7 throttle, that demand drifts toward the airframe's limit as speed builds.

## 0.73.0

**The harness now puts the aircraft on condition, and says so on screen.** Both changes come
straight out of the first clean measurement session (R13, four Ifrit runs of `fixedwing-v2`), which
established a **1–3% run-to-run noise floor** on every metric that matters — tight enough that
hand-flown entry state is now the dominant error term rather than a rounding detail.

- **`ScenarioForceEntry` (new, default on).** A card that declares `startSpeed`/`startAlt` now has
  them **applied** at card start — speed, altitude and a wings-level attitude, heading preserved —
  instead of refusing to run until the pilot flies there. Hand-flying to "roughly 250 m/s at roughly
  4000 m" is not repeatable to the precision the metrics now resolve; R13 held everything else
  constant and `turn360`'s `deltaEnergyHeightM` still spread **35.5%** (−107 m to −285 m) on
  throttle setting alone, while `meanTurnRateDegS` in the same segment held 1.3%. The card's opening
  `arm` segment (already excluded from scoring) absorbs the transient. Turn the setting off to get
  the old refuse-to-start gate back; ungated cards are unaffected either way.
  - **Order is load-bearing in `StartCard`:** the force runs *before* `SustainableTurnRate`, which
    reads live airspeed. Deriving the sweep rate first would key the card's headline stimulus to
    whatever speed the pilot happened to be at — the exact variable the entry condition removes.
  - This is **the first place the mod writes aircraft physics state** (`rb.position/rotation/
    velocity`) rather than only control inputs. Noted as such in `ARCHITECTURE.md`. It is fail-soft:
    a throw is caught and logged, and the entry gate remains as the backstop.
- **`ScenarioEntryFuel` (new, default 1.0 = full tanks) pins MASS.** Fuel burn is a one-way drift,
  which is the dangerous kind — the four R13 runs lost **1255 kg (5.1% of gross) monotonically**,
  larger than the noise floor they were used to measure, so an uncontrolled tank turns a mass trend
  into what reads as a law difference. Set to 0 to leave fuel alone; lower it to fly the same card
  at a lighter weight. Stores are deliberately untouched: a card fires nothing, so loadout mass is
  already constant within a session.
  - `Aircraft.fuelLevel` is **not** the current gauge — it is the target ratio `Refuel()` writes into
    the tanks, and `FuelTank.Refuel` sets absolutely (`fuelMass = fuelCapacity * ratio`, with a signed
    `part.ModifyMass`), so it drains down as readily as it fills. `Refuel(null)` suppresses the
    "Refueled by …" banner. The sibling InfiniteAmmo mod documents this trap; credited in the source.
- **A running card now OWNS every manual input, instead of asking the pilot not to touch them.** A
  variable the harness merely requests is not controlled: one slipped mouse nudge rewrote the
  stimulus and the run still scored, looking like a law difference.
  - **Mouse → marker is locked out** (`AimRig` drops `aimCapture` while a card plays). This was the
    real hole — the card wrote the demand on the fixed step while the mouse kept nudging the same
    vector every rendered frame, and the two simply summed. Free-look still works: it moves the
    camera, not the aircraft.
  - **Throttle and airbrake are written by the card** (`ScenarioThrottle`, new; default −1 = the
    airframe's own `cruiseThrottle` read from the game, so it generalises with no hand-tuned
    per-plane number). Throttle needed its own seam: the game reads it in
    `PlayerThrottleAxis1Controls` during `Update`, which the mod does not patch, so it is written
    from the postfix — after native's write, immediately before `FilterInputs` consumes it.
  - Pitch/roll/yaw needed no change; they were already owned.
  - **A stick twitch no longer aborts the run.** Killing a 3-minute capture by accident is the same
    class of failure as silently polluting one, and with the axes owned a twitch changes nothing about
    what was flown. Stopping is deliberate: the abort key (now named in the card HUD line), the run
    key, the altitude floor, or losing the aircraft.
  - `customAxis1` (flaps/tilt/nozzles) is deliberately left alone — a blanket write would retract a
    tiltrotor's nozzles mid-card.
- **Every card refusal is now on screen, not only in the log.** Pressing the run key out of
  condition, with no card enabled for the airframe, or with no aircraft, wrote a `LogWarning` and
  nothing else — indistinguishable from pressing a dead key, which is exactly how it was reported.
  A 4-second amber notice now names the reason, drawn before the HUD gates so it appears on the
  clean HUD too. Reuses the existing toast slot rather than adding a second overlay.

## 0.72.0

**The first M1 flight session found the test card, not the control law, to be the problem.** Four
acceptance runs on v0.71.0 ended with the aircraft spiralling into the sea. No control-law change
here either — every fix is to the card, the guards around it, or the recorder.

- **`turn360` demanded 100% of the airframe's structural limit.** Its fixed 20 °/s sweep is, for a
  KR-67 Ifrit at 250 m/s with n=9, exactly the instantaneous ceiling `g·√(n²−1)/V` = 20.1 °/s. No
  jet can *sustain* its instantaneous rate, so the aircraft banked to 85° pulling 9 g and descended
  — a spiral by definition, and the captures show it pinned at `outP` −1.00 with AoA a modest 6–8°
  (not stalled: energy-limited). The rate is now **derived per airframe** at card start from the
  readable `aircraftGLimit` and the entry speed, at 60% of the instantaneous ceiling. Derived once,
  not from live speed — a rate that chased V would be a feedback loop and two builds could be fed
  different demands.
- **Segment order is now load-bearing.** v1 ran the sustained turn ninth of nineteen, so the
  reversal, dead-astern wrap and all ten micro-steps were flown from a wrecked energy state — and
  the micro-steps are the entire reason the card exists. v2 runs cheap-and-precise first (micro-steps
  and fine tracking at the gated entry condition), then step response, then the energy sink **last**,
  where it can contaminate nothing after it.
- **`elDn` shortened** to 10 s at −20° (was 15 s at −30°, ~1900 m of altitude at 250 m/s on its own).
- **Cards renamed `fixedwing-v2` / `rotorcraft-v2`** — order and stimulus both changed, so a v1
  capture is not comparable to a v2 one. The card id is in the CSV filename and the `# card` header,
  so renaming makes an accidental cross-version comparison impossible rather than merely unwise.
- **Entry-condition gate.** `startSpeed`/`startAlt` were written by the card recorder and read by
  nothing; a card that declares them now refuses to start outside tolerance (fixed-wing: 250 m/s
  ±15%, 4000 m ±800 m). Uncontrolled entry state was feeding straight into every score. Cards that
  declare nothing stay ungated, so ad-hoc recordings still just work.
- **Altitude floor.** A card aborts below 500 m MSL **and hands back a wings-level climbing demand**
  as it does — `AimRig` keeps whatever the card last wrote and the instructor keeps chasing it, so
  stopping the card alone would fly into the water anyway.
- **The recorder no longer flushes to disk every row.** `AutoFlush` meant ~50 main-thread flushes a
  second; the v0.71 captures contain multi-second holes with position continuous across them (a
  freeze, not a teleport). Now flushed every 50 rows — same ~1 s crash-loss bound, a fraction of the
  syscalls.
- **Why a run ended is written into the CSV** (`# stop … reason=…`), not just the log. A run aborted
  at the floor was otherwise indistinguishable from a clean completion to anything reading the
  capture — it just had fewer rows — so a batch would silently average truncated runs in with whole
  ones. `scorecard.py` parses it and prints a loud `ABORTED:` line.

**Offline tooling — two defects that made the first session's data unreadable.**

- **`scorecard.py` scored 19 of 21 segments as "unknown", silently.** Its `KNOWN_PREFIXES` list
  (`az_step`, `hover_hold`, …) predates the cards and matched no tag `ScenarioPlayer.cs` actually
  emits except `arm` and `reversal`; everything else fell through to a 4-metric generic path, so no
  step-response, fine-tracking or sustained-turn metric was ever computed — with nothing printed.
  Replaced with a regex table keyed to the real tags, and **an unresolved tag is now a loud warning**
  in both the table and the `--json` output. The silence was the worse half of the bug: the tag
  vocabulary spans C# and Python with no compile-time link, and `check-architecture.py` cannot see it.
- **`analyze-wobble.py --digest` returned "no data rows" for every test-card capture.** Its loader
  casts all non-`phase`/`controlLaw` columns to float, so M0's `segTag` string column made every row
  throw and get dropped silently. `STRING_COLS` now has one definition (in `analyze-wobble.py`, the
  already-imported module — the reverse direction would be circular) and a dropped row is counted
  and warned about. This had made the documented first step for reading any recording a no-op.
- **New `debugtests/compare-runs.py`.** Scores N captures via `scorecard.py` and reports per-segment
  spread (min/max/mean/stdev/%). **Groups by airframe and refuses to pool** — the first session
  unknowingly compared an Ifrit against a Trainer. Truncated segments are excluded and listed rather
  than blended into a spread. Grouping key is lowercased: the sidecar says `trainer` and the CSV
  header says `Trainer` for the same aircraft, which would otherwise split one airframe into two.

**Harness range — `WTM-Range` never loaded at all.** Reported as "no airport to spawn into"; the
real cause is that the mission was rejected at load, so nothing spawned and the session tore down.
Three defects, all found by reading the 0.34 decompile:

- **No `"Mission Start"` objective.** `MissionObjectivesFactory.Load()` requires an objective with
  that exact `UniqueName` and throws `MissionLoadException` without it; `MissionManager.StartMission()`
  catches it and returns before `AddStartingUnits`. Added as a hidden `None`-type objective — which
  is also what the stock *Free Flight — Ignus Archipelago* mission uses, and what makes the
  pre-placed player aircraft auto-spawn.
- **Missing `savedLoadout`.** `SavedAircraft.savedLoadout` has no field initializer, and
  `Spawner.TrySpawnAircraft()` calls `savedLoadout.CreateLoadout(prefab)` unconditionally — an absent
  key is a `NullReferenceException` during the player's own spawn. Now `{"Selected": []}` (unarmed).
- **Wrong aircraft, and below the card's own entry gate.** `type` was `Fighter1`; the KR-67 Ifrit
  every baseline capture was flown on is `Multirole1` (the sidecar's `jsonKey`). Spawn altitude was
  3000 m, which `fixedwing-v2`'s 4000 m ±800 m gate rejects — the range would have refused to run
  the card it exists to host. Both corrected.
- **`check-mission.py` now checks the two load-time requirements** rather than only the harness's own
  isolation/pinning invariants. Both are silent-until-fatal, and neither was covered; the validator
  passed this mission while it could not load. Faction/budget turned out to be a red herring — a
  pre-placed `playerControlled` aircraft with `faction: ""` bypasses `FactionHQ` entirely.

## 0.71.0

**Milestone M1 of the instructor loop (`plans/instructor-feedback-loop.md`): scripted test cards.**
No control-law change — the mod is byte-identical when no card is running.

- **New `ScenarioPlayer.cs`.** A *card* is an ordered list of segments, each a tagged aim demand held
  for a duration, expressed in the aircraft's heading frame captured at card start (world-fixed
  after that, so the demand never chases the nose). Playback writes `AimRig.SetAimForward` from the
  **seam prefix**, i.e. the same patched `PlayerAxisControls` call whose postfix runs
  `ChaseController.Apply` — so the law reads the scripted demand in the same tick it was written.
  Zero-tick lag is structural, not a Harmony priority or an Update/FixedUpdate race.
- **Two built-in cards, chosen by `pilotType`** (not the old takeoff-distance heuristic):
  `fixedwing-v1` (194 s — arm, az steps 10/30/90/150°, ±30° elevation, 20 s fine tracking, a 360°
  sustained turn, a 180° reversal, a dead-astern wrap, ten 0.2–1° micro-steps) and `rotorcraft-v1`
  (254 s — the same plus hover hold, a 90° pedal turn and a bob-up).
- **Record your own card:** a hotkey captures what the aim demand does while you fly, sampled on the
  fixed step (so replay is frame-rate independent), saved to
  `BepInEx/config/wtmouseaim-cards/<name>.json`. Replay is indistinguishable from a scripted card.
- **Selection without a new UI:** each card gets a config checkbox, so the F1 ConfigurationManager
  panel *is* the enable/disable list; a config string overrides the set for scripted runs.
- Hotkeys (all rebindable): **F6** run suite, **F5** record card, **F4** abort. A card also aborts on
  any manual stick input — via `ChaseController.ManualStickInput()`, now the single shared definition
  rather than a second detector.
- Recorder: card name folds into the CSV filename and a `# card <name>` header line, so two builds'
  runs of the same card sort together and diff.
- Card JSON is parsed with Unity's own `JsonUtility` (ships with the game, referenced like the
  existing IMGUI/InputLegacy modules) rather than a hand-rolled parser — about 120 fewer lines we own.
- Appendix A's `translate` and `transition` segments are **deliberately absent**: neither can be
  commanded through an aim direction (they need position demand / `customAxis1`), and a segment that
  can't produce its own stimulus would score as perfect tracking — worse than not existing. They move
  to M2's `TestPilotState`.

## 0.70.0

**Instrumentation only — no control-law change.** Fixes a real defect in 0.69.0's sidecar, found by
checking it against two real captures (KR-67 Ifrit, SAH-46 Chicane) rather than trusting it.

- **Fixed: wing/drag area was read from the wrong place.** 0.69.0 summed `AeroPart`s found by
  `GetComponentsInChildren`, which reported **1 aero part and a 2 m² wing** for an 18-tonne jet
  (level flight needs S ≈ 20 m²). A complex-physics aircraft is multi-rigidbody and its parts
  *register themselves* into `Aircraft.partsWithAero`, so a hierarchy scan sees only the root part.
  Now read from that list by reflection, falling back to the old scan; new sidecar field
  `aeroPartSource` records which path was used. This matters because wing area is a required input
  to the physics-normalized turn-rate bound (`n_max = ½ρV²·S·Clmax / mg`) the scorer will grade
  against — a 10× wrong S would have made every airframe look like it beat its own theoretical best.
- **Recorder: 54 → 56 columns.** `tSeg` — seconds since the current `segTag` began, so a card
  segment's metrics don't depend on when in the session it ran; and `tWall` — unscaled wall clock
  (`Time.realtimeSinceStartup`), pinned to absolute time by the existing `# started` header line and
  the sidecar's `utc`. The pair is also a diagnostic: `dt/dtWall` should equal `timeScale`, so a run
  whose physics got clamped by a CPU stall is visible in its own capture instead of inferred.

## 0.69.0

**Instrumentation only — no control-law change.** v0.68's flight behaviour is carried forward
untouched as the frozen baseline for the instructor feedback loop
(`plans/instructor-feedback-loop.md`, milestone M0).

- **Recorder: 45 → 54 columns.** New: `alt` (m MSL), `airDensity` (kg/m³), `posX/Y/Z` (datum-relative
  `GlobalPosition`, so a floating-origin rebase can't step the trace), `velX/Y/Z` (`rb.velocity`),
  and `segTag` — a settable string tag (`ManeuverRecorder.SegmentTag`) that lets a scripted test
  card label each segment of a capture. True dynamic pressure `q = ½·airDensity·V²` is now derivable
  offline; no law code was changed to use it yet.
- **New per-run artifact: `mouseaim-rec-*.airframe.json`** alongside each CSV — a one-shot snapshot
  of everything the game will *tell* us about the airframe: `pilotType`, live mass, fuel, per-store
  loadout mass/drag, max thrust, the `AircraftParameters` envelope (G limit, corner speed, turning
  radius, max speed), buffet AoA, wing/drag area, the FBW parameter block, and sampled Cl(α)/Cd(α)
  curves (−5°…+40°). This is what makes offline *physics-normalized* scoring possible — grading a
  maneuver against what that airframe could theoretically have done. Every field is fail-soft: a
  missing type or member omits the key and never interrupts recording.
- Reflection-backed sidecar fields (fail-soft per field): `gLimitPositive`, `alphaLimiter`,
  `alphaLimiterStrength`, `maxRollAngularVel`, `maxRollSpeed`, `heloGLimit`, `heloMaxAngularVel`.
- **New offline tool `debugtests/scorecard.py`** (stdlib-only, `--selftest`): splits a capture by
  `segTag` and scores each segment by type — step response (rise/settle/overshoot), fine-tracking
  RMS and stick sign-flip rate, sustained-turn energy-height delta, hover position RMS and drift,
  AoA-limiter time and G peaks — emitting `score.json` plus a terminal table. It reuses
  `analyze-wobble.py`'s oscillation and pitch-authority detectors rather than duplicating them, and
  degrades gracefully on pre-0.69 captures that lack the new columns. Angular step segments use a
  **demand-scaled settle band** (10% of the step, clamped to 0.05–0.5°): a fixed 0.5° band is wider
  than an entire 0.2–1° micro-step and would report it settled at t=0, silently making the
  high-q small-correction regime unmeasurable.

## 0.68.0

Compatibility fix for **Nuclear Option 0.34.0**. No control-law change.

### The outage: `Leaderboard` was removed

0.34 renamed the type and moved it out of the global namespace:

```
0.33  public class Leaderboard     : SceneSingleton<Leaderboard>        // global namespace
0.34  public class LeaderboardMenu : SceneSingleton<LeaderboardMenu>    // namespace NuclearOption.UI
```

`Guards.MenusOpen()` (`AimRig.cs`) called `Leaderboard.IsOpen()`. That guard runs **every frame** from the
aim update and the cursor-visibility path, and neither call site is inside a `try`/`catch` — so on 0.34 the
first in-flight call threw and the aim rig went inert. The plugin still *loaded* cleanly (Harmony bound all
four patches, zero log lines), which is why the failure looked like "the mod does nothing" rather than a
crash: the faulting method is only JIT'd once you actually fly.

Fixed by calling `NuclearOption.UI.LeaderboardMenu.IsOpen()`. The game's own code carries the identical
three-condition guard (`!DynamicMap.mapMaximized && !RadialMenuMain.IsInUse() && !LeaderboardMenu.IsOpen()`),
confirming the 1:1 successor. Two benign semantic shifts ride along: the open-test is now
`gameObject.activeSelf` rather than `.enabled`, and the class now backs a two-mode menu
(`MenuMode { Join, Leaderboard }`), so the guard also trips for the join/spectator menu — strictly more
passivity, which is the safe direction for a guard.

### Verified unchanged in 0.34 (audited, no action needed)

All four Harmony targets — `PilotPlayerState.PlayerAxisControls`, `CameraCockpitState.UpdateState`,
`CameraOrbitState.UpdateState`, `CameraStateManager.SwitchState` — kept their signatures, and every
reflection/`Traverse` seam still resolves: the FBW probe fields (`gLimitPositive`, `alphaLimiter`,
`alphaLimiterStrength`), `Aircraft.relaxedStabilityController`, `RelaxedStabilityController`
(`canardRange`, `effectiveness`), `HeloControlsFilter.heloFlyByWire` and its nested fields, the
`CameraOrbitState` Traverse fields, and `CursorManager.visible`. `Aircraft.FilterInputs()` is byte-identical.

The changelog's **Rewired update was a red herring** — `PlayerAxisControls`, its single caller
`FixedUpdateState`, and the `ControlInputs` struct it fills all diff to identical; nothing new writes the
inputs downstream of the patch. The new cockpit camera-elevation control writes
`cam.transform.localPosition`, while the mod's cockpit postfix only writes `localRotation`, so they compose
without conflict.

### Known drift, deliberately not changed (needs a flight to characterize)

0.34 rewrote native `CameraOrbitState` framing from `2r behind + 0.8r up` to
`pivot.position - 2r * pivot.forward`, with elevation now coming from `tiltView` (which `EnterState` seeds
to 20°, was 0°), and `UpdateState` now clamps `tiltView` to ±89° and wraps `panView` *after* the mod's
prefix writes them. `CameraPatches.PlaceOrbitCamera` keeps its own framing — it is the mod's deliberate,
user-tunable geometry (`CameraDistanceOffset`/`HeightOffset`/`SideOffset`), not a mirror of native — so it
still produces a valid camera. Left alone rather than re-tuned against an unflown inference; the handoff
between mod and native orbit view may sit differently than before. Report it if the transition jumps.

## 0.67.0

Four v0.65 flight-assessment fixes (all one-law, keyed to live state / probed params, no new Cfg binds).

### C1 estimator latch — the priority (rec14 regression)

v0.65 C1 dropped the `_pitchEff` floor below `revThresh` so a reversed plant stops being forced — but
the estimator *held* its value on a dead command (`|cmd| < 0.05`). A hard low-q pull mushed, `pEff→0`,
C1 collapsed pitch to ~0, the stick sat at 0 → `cmd` stayed dead → the estimator could never re-measure:
the pitch **froze for ~4 s** at railed bank with no pull (rec14). The dead-command branch now floors the
estimate at `Max(_pitchEff, revThresh)` — a latched-low estimate rises toward the ~15% self-probe level
(at the slow release tau) so pitch re-establishes and re-measures; a healthy estimate is untouched, so a
brief neutral stick never drags a good jet down. A *genuine* reversal keeps `cmd > 0.05` and re-drops on
the next real command (bounded pulse, not a freeze). The pre-C1 `effFloor=0.3` gave this self-probe for
free; C1 removed it, this restores it at 0.15. Replay-verified: v64 rec04/rec05 (real reversal) stay
collapsed and identical (not re-armed); v65 rec14 pins 30%→13% of frames at ~0 (latch lifted).

### Settle-exit gain seam — high-speed roll relay (rec30/rec31)

The turn-rate presence gate was a hard step at `|azErr| = 0.5°`: below it B2's V-independent micro-bank
owns the settle, but it can't close azimuth at high q, so any drift walks azErr across 0.5° — and at that
instant the full V-scaled `bankTR` (22–44°/° at 285 m/s) slammed a sub-1° error into 16–44° of bank →
overshoot → reversal → a 0.43 Hz relay re-armed at the boundary (a step the heading-rate lead can't
anticipate). Both lockstep sites now **ramp** the demand in proportionally over `[0.5°, 2.0°]`
(`azTR = azErrPred · clamp01((|azErr|−0.5)/1.5)`) instead of stepping, so the lead/predFloor/slew get a
graded signal. Still exactly 0 below 0.5° (B2 keeps ownership — no dead zone), and `azErrPred` is still
predFloor-floored, so a genuine 1–2° error still sizes a real bank (the v0.61 reason the gate exists).

### Down-hemisphere pushover — the below-target 90° hang (rec24)

A target *below* the nose gives `phi ≈ ±180°`, so the roll-to-align setpoint `eAlignTgt` saturates to
±1.5 and the half-committed blend finds a **false ~85° bank equilibrium** in the moderate-off band; at
85° the target is abeam, pitch drops out, and yaw slowly wanders the nose down — the reported "rolls to
90° then yaws down". The up hemisphere has no such trap (`phi ≈ 0` → pitch closes it directly). The
roll-to-align is now suppressed for a below-target in the moderate band and a **bounded pushover** closes
it instead (the `pullGate`/`aoaGateDn` pair already caps the nose-down authority — maintainer-blessed
bounded negative-g). Keyed to live geometry only: belowness `clamp01(-alignFrac)`, gated to the
azErr≈0 hang by `(1-lateralHold)` (a genuine down-lateral keeps its roll-and-pull), tapering back to full
roll-and-pull for large below-reorientations (`bigTurn→1`). No per-plane constant.

### AoA-ceiling turn demand cap (rec16)

`omegaMax` (the achievability cap) folded the g-limit but not the *live* alpha-limiter, so at low q —
where the wing stalls before it reaches gLimit — the law demanded a turn the limiter then chopped: the
bank target railed, the pull was gated, AoA pinned ~20° on a 23° ceiling, and the roll hunted around a
bank the wing couldn't sustain. `omegaMax` now folds the live alpha margin (`Max(0.3, aoaGateUp)`), so
the demanded turn shrinks to what the wing can pull at this AoA and the roll stops hunting. Floored at
0.3 (a wing at the ceiling still holds a sustained turn, not level). Both lockstep achievability sites
inherit it (EL receives the capped `omegaMax`); rotorcraft untouched (`fbwOk` is `!_collective`).

## 0.66.0

### QoL — show the take identity while recording

The on-screen `● REC` indicator and the start/stop toast now show the take's `R<run>-<take>` tag (the
`R2-05` part of `mouseaim-rec-v0.66.0-R2-05-<stamp>.csv`), so the maintainer can note which take they're
on mid-flight and see the same tag in the stop feedback afterwards. Surfaced straight from
`ManeuverRecorder`'s run index + per-session take counter (new `ManeuverRecorder.Tag`) — not re-parsed
from the filename. No new UI; reuses the existing overlay/toast.

## 0.65.0

### R1 — remove the `Unified` control law (one fixed-wing law now)

The v0.60 `Unified` A/B alternative is **deleted** — the enum, the `ControlLawKey` (F9) toggle, the
Cfg bind, the on-screen law toast, and all Unified-only state (`_rollEffFilt`/`_rollEffValid` roll-
authority measurement, the `_prevRollSign` dead-astern hysteresis, `_lawOverrideLogged`, `qSchedRaw`).
The v64 A/B evidence settled it: in the fine regime `bigTurn = 0` gates Unified's geodesic `|phi|` roll
term OFF, so bank magnitude collapses to `|bankTR|`, and with yaw coordination-only and pitch `-local.y`
≈ 0 on an abeam target, **nothing closes a near-boresight lateral error** — rec12 parked 5.7 s at
`phi = +90°` with `outP ≈ 0` while EvolvedLegacy closes the same capture in 0.7 s. Fixing it means
porting EL's fine stage back into Unified, at which point Unified is "EL plus a different pitch term" —
not worth a parallel law. So `ApplyEvolvedLegacy` is now the only fixed-wing law (rotorcraft were
already forced through it). Fail-soft on a stale cfg is automatic: BepInEx never binds the removed keys,
so an orphan `ControlLawMode = Unified` / `ControlLawKey = F9` line is left untouched and unread — the
same mechanism the removed `Legacy`/`BankToTurn` values already relied on. The recorder's `controlLaw`
column now emits the literal `EvolvedLegacy` (44 columns unchanged by R1). Unified's one genuine idea —
pitch as a desired rate normalized by probed authority — is documented in `plans` for possible revival
as an EL pitch-mode flag, not a second law.

### C1 — reversal-gate the EvolvedLegacy `_pitchEff` floor

v0.64 gave EvolvedLegacy the signed `_pitchEff` scaling, but it floored the factor at `effFloor = 0.3`.
On a **reversed** plant (rec04/rec05: `_pitchEff` median 0.04, 71% of frames anti-phase, AoA relaying
+25.9↔−10.8° at ~0.8 Hz) that floor clamped demand UP to 0.3 and kept feeding 30% pitch into a plant
moving the opposite way — the forcing that sustained the 14 s relay. The floor now applies only above a
`revThresh` (0.15): signed `_pitchEff` sits near 0 **only** on a reversed/lost plant, while genuine
low-q mush reads a small positive ratio (~0.15–0.3), so below the threshold the demand is allowed to
collapse to the measured near-0 value and the law stops forcing a reversed plant. Healthy
(`≥ effFloor`) and mush (`[revThresh, effFloor)`) cases are byte-identical to v0.64. Single-site edit —
R1 removed the Unified consumer, so no lockstep helper is needed.

### B2 — sub-0.5° fine-settle micro-bank (EvolvedLegacy, azimuth only)

The `bankTR` turn-rate bank is gated at 0.5° of azimuth error (its V-scaled slope, 22–44°/° at speed,
is the rocking liability and must not extend below the gate), so at 220–470 m/s EL parks the last half-
degree with no turn command (rec13 ~0.5° at 220 m/s, rec20 1.48° at 271 m/s) — and yaw barely turns the
flight path at high q, so only a small coordinated bank can close it. B2 injects a **bounded, V-
independent, heavily-damped** bank in the sub-gate cone: `tBankE = clamp(kSettle·azErr, ±settleCap)`
with `kSettle = 8` deg/deg (≥3× below the 22°/° that already rocked at 220 m/s, so loop gain sits well
inside margin) and `settleCap = 4°` (no large-signal relay to ride), flown by EL's existing rate-damped
roll servo. It **cannot limit-cycle**: the gain cut is ≥3× and V-independent (unlike the V-scaled
`bankTR`), the output is hard-capped, the term is convergent with no integrator (`→ 0` as `azErr → 0`),
and it stands down whenever the marker is moving. The stand-down is a new `_settleOK` gate derived from
the aim direction's own angular rate (low-passed; below `aimStillRate = 3` deg/s = quasi-stationary),
so B2 never fights the user's live sub-degree aiming. A new recorder column `settleOn` (0/1) records
whether the injection fired each frame — the gate engages on a runtime signal the CSV doesn't otherwise
carry, so this is how a capture proves it engaged during a settle and stood down during a sweep. The
CSV is now **45 columns**; the analyzer/replay tools read by header name and are unaffected.

## 0.64.0

### Fix the FS-12 pitch departure limit cycle (F1-F3 from `plans/v63-pitch-authority-reversal.md`)

Root cause, from the v62 captures: past ~25-30 deg AoA the FS-12 delivers pitch rate **opposite to
and ~3x larger than** what the game's own FBW commanded (`outP = -1.000` full nose-up, `fbwTgt =
-0.523`, `fbwAch = +1.703`). Confirmed against the decompiled `ControlsFilter.FlyByWire`: both
getters read the same body frame in rad/s, unfiltered, and the FBW's own PID subtracts them
directly (`localAngularVelocity.x - targetPitchAngVel`), so a sustained sign disagreement cannot be
a convention artifact -- it is genuine authority loss with the FBW's PID pinned at its clamp. The
alpha limiter only attenuates (it cannot invert), and no thrust-vectoring or FS-12-specific pitch
component exists in the game code at all.

- **F1 - `_pitchEff` is now a SIGNED ratio.** It previously took `Mathf.Abs` of both sides, making
  it blind to the one failure it exists to catch: in every failing v62 capture it read **1.00**
  ("plant healthy") while the signed ratio was -1.00 for 52-89% of commanded frames. `Clamp01` now
  floors a reversed plant to 0 with no added logic. The noise gate stays on magnitude -- gating on
  the signed command would skip every nose-down command and silently make it one-sided.
- **F2 - `ApplyEvolvedLegacy` consumes `_pitchEff`.** It was consumed only by `ApplyUnified`, so the
  default law -- the one every v62 failure was flown on -- had no plant feedback whatsoever. Same
  `effFloor = 0.3` shape as Unified so both laws degrade identically. Fixed-wing only: the estimator
  is measured under a `!_collective` guard, so on rotorcraft it is a stale hold, not a live reading.
  **Rotorcraft behaviour is bit-for-bit unchanged.**
- **F3 - the AoA recovery bias is scaled by `_pitchEff`.** Past the ceiling on a reversed plant this
  term was actively harmful: the traces show it commanding full nose-down at 12 deg AoA (rising, so
  predicted past the ceiling) which, against the 0.31-0.75 s plant lag measured there (vs 0.12 s
  when healthy), landed in phase with the next downswing and sustained the cycle. No `effFloor`
  here on purpose -- unlike the law's P-term this *should* reach zero when authority does.

**Offline verification** (`debugtests/replay-pitcheff.py`, new, with `--selftest`): replaying the
estimator against all 17 v62 traces, the 5 reversal captures collapse (median 0.03-0.75, min 0.00,
49-98% of frames below 0.5) and **all 12 healthy captures are unchanged**. The fix bites only where
the failure is. This is not proof it flies -- there is no plant model, so it cannot predict the
closed loop -- but it rules out a fix that is wrong on its face.

## 0.63.0

**Instrumentation only — no control-law change.** The v0.62 flight test showed the wobble is still
there and that the existing artifacts could not explain it; this release closes the visibility gaps
so the next law change is made against evidence rather than a replay guess.

### Self-identifying artifacts

- **Run index that survives restarts.** New `WTMouseAimPlugin.RunIndex`, backed by a one-line counter
  file (`BepInEx/mouseaim-run.txt`), bumped once per `Awake`. Two boots of the game are now `R7` and
  `R8` instead of two unorderable wallclock ids. Fail-soft: any IO problem yields run 0 = "unknown".
- **Recording filenames carry version + run + index within run.**
  `mouseaim-rec-v0.63.0-R8-03-20260719-111208.csv`. Previously the filename was wallclock-only, so a
  folder of 17 captures could not be attributed to a build without opening each one — which is exactly
  how the v0.61-vs-v0.62 comparison got muddled. The anomaly log gets the same tag, and both headers
  now record `run=` and `rec=`.

### New recorded signals (6 columns)

- `tgtPRaw, aoaGU, aoaGD, aoaRec, qSched, pEff` — the pitch decision variables, logged as computed.
  Everything previously recorded was an input or an output; nothing said *why* the law produced the
  pitch it did, so diagnosing the FS-12 cycle meant re-deriving the AoA gate and recovery bias offline
  and hoping the reimplementation matched. `tgtPRaw -> outP` is now fully reconstructible from the CSV.

### Analyzer

- **`pitch authority` check (the discriminator).** The mod's `_pitchEff` estimator takes `abs()` of
  both sides of the FBW's commanded-vs-achieved pitch rate, so it cannot distinguish "the plant did
  what I asked" from "the plant did the OPPOSITE, at equal magnitude". Scoring the **signed** ratio
  separates the v62 set perfectly: 12 healthy captures `+0.88..+1.00` with 0% anti-phase frames,
  5 failing ones `-0.12..-1.00` with 52-89%. Reversal is now a standalone FAIL — it caught two
  captures the episode scanners scored PASS.
- **`convergence` check.** Per settling episode: time to reach 0.5 deg off-angle and the tail median.
  Encodes the standing requirement (<0.5 deg within 3 s); the v62 set plateaus at 1.4-3.7 deg.

## 0.62.0

### Fix the FS-12 pitch death-wobble (affects BOTH laws — shared post-dispatch code)

- **Damp the v0.59 AoA recovery bias.** v0.61 flight recordings (`debugtests/v61/`, FS-12 Revoker,
  alphaLimiter 27) show a 0.54 Hz rail-to-rail pitch limit cycle with AoA swinging **+43° → −47°** —
  a ~1:1 overshoot, the signature of an undamped bang-bang element. Cause: `aoaRecover` was fed the
  *gates'* one-sided predicted AoA (`aoaPredUp` clips rate to ≥0, `aoaPredDn` to ≤0). That clipping
  is deliberate hysteresis for the gates, but it made the recovery bias blind to the recovery it was
  itself producing: while AoA plunged from +43° at ~60°/s, `max(0, rate)` was 0, so the bias held
  near its +0.5 nose-down asymptote until AoA physically re-entered the envelope — by which point the
  plant carried −2.1 rad/s of pitch rate (2.3× the FBW's own `maxPitchAngVel`) straight through to
  AoA −47°, where the mirrored term fired with equal authority and restarted the cycle.
  The bias now uses a **two-sided** predicted AoA (`aoaNow + _aoaRateFilt * aoaLead`); the lead term
  *is* its damping, making it a PD that fades as recovery develops instead of holding to the crossing.
  Gates keep their one-sided predictions — that asymmetry is still correct for them.
  Replayed against the recorded trace: bias at t=393.62 drops **+0.338 → +0.075** and releases 0.15 s
  earlier. Identical on the approaching side by construction (the clip only differs while recovering).

## 0.61.0

### Track A — surgical shared-code fixes (affects BOTH laws)

- **Fix S1 counter-roll at maneuver onset.** The `_eAlignSlew` anti-relay slew was a persistent
  static, never reset, rate-limited toward `clamp(phi/90)` at a fixed 3/s. On a fresh down-lateral
  demand it ramped the previous sign *through zero* (~0.3 s of wrong-way roll), and a near-boresight
  HOLD frame — where `phi = atan2(local.x, local.y)` is numerically meaningless — seeded it with
  saturated junk. It is now gated to the dead-astern **wrap region** (`|phi| > 135°`, the only place
  `phi` is discontinuous) and zeroed where `lateral` is below the atan2 conditioning floor; elsewhere
  it passes through (no lag, no counter-roll). Reset on engage. The v0.57 dead-astern relay protection
  is retained. (rec `20260718-232130`)
- **Fix S2 (partial) — azTR presence gate keyed to raw azErr.** The turn-rate bank zeroed on
  `|azErrPred| ≤ 0.5°`, but `azErrPred` is floored at `0.30·azErr`, so a genuine 1–2° error was
  shrunk below the 0.5° gate and routed to yaw instead of a bank. The presence gate now keys off the
  **raw** `azErr` (is there a turn to make?) while the magnitude stays the lead-shaped `azErrPred`.
  Both lockstep sites updated identically. (rec `20260719-084655`)
- **Fix S3c — Trainer AoA relay.** The AoA fade width was proportional (`min(6, 0.25·lim)`),
  collapsing to 2.5° on a low limiter — narrower than the one-lead-time AoA overshoot a low-q plant
  produces, so the ceiling gate became a relay (a 0.46 Hz AoA pump). Floor the fade at **4°** (jets
  with `alphaLimiter ≥ 16°` are byte-identical — the floor only widens low-limit STOL/trainers), and
  make the recovery bias **continuous** (tanh: same initial slope and same ±0.5 asymptote as the old
  hard clamp, but rolls off smoothly instead of a fixed-step relay). (rec `20260719-083213`)

### Track B — geodesic roll/pitch restructure (Unified only; EvolvedLegacy unchanged)

- **Roll direction from body-frame bearing `phi`, magnitude from `bankTR`.** v0.60 computed the
  geometric roll solution (`phi`, the bank that puts the target in the lift plane) and threw it away,
  driving roll from the horizontal-plane `azErr` chain — which is exactly why down-lateral demands
  broke (S1 wrong-sign, S2 yaw-carry). Unified now takes roll **direction** from `phi` and keeps
  `bankTR` only as the roll **magnitude** reference; a dead-astern sign flip is handled by
  `_prevRollSign` hysteresis (no rate limiter, so no S1 lag).
- **Roll loop normalized by measured roll authority.** New `_rollEffFilt` estimator (the roll twin of
  `_pitchEff` / `_yawEffFilt`): low-passed `|rollRate|/|outR|`, spike-guarded, so a fixed
  `RollGain`/`RollDamping` no longer has to serve an order-of-magnitude plant swing (GENERALITY
  finding 5). Fail-soft to the pre-0.61 fixed-gain path until a real command has been measured.
  (rec `20260719-085036`)
- **Pitch: `coordPull` dropped** (the pull is explicit in the normalized rate term — as roll pulls the
  target into the lift plane, `local.y` grows and the pull emerges). **Yaw: coordination only** (the
  `fineGain` boost — the S2 over-yaw amplifier — and the yaw-weakness fade removed; `_iYaw` still
  closes fine-lateral residual). Subsumes the S1/S2 root cause for Unified: down-lateral targets
  bank+pull instead of yaw-slewing. EvolvedLegacy (the F9 A/B fallback) retains all of it.

## 0.60.0

- **New `Unified` control law — rate-normalized pitch + measured pitch effectiveness.** Behind the
  F9 A/B switch (now **EvolvedLegacy ↔ Unified**), `Unified` reuses EvolvedLegacy's proven roll and
  yaw verbatim and replaces **only the pitch error term** with the one structural pattern the v0.58
  helo path already uses: command a desired pitch **rate** and normalize by the probed achievable
  rate (`stick = k·err/ωmax`). This realizes GENERALITY-REVIEW findings 1 + 2 for fixed-wing pitch.
  EvolvedLegacy is **byte-unchanged** and stays the default + safe fallback (and is still forced for
  all rotorcraft); `Unified` is fixed-wing only.
- **Measured pitch-effectiveness estimator (`_pitchEff`).** The pitch twin of `_yawWeak`: a
  low-passed achieved/commanded ratio of the game FBW's own pitch-rate pair (already logged by the
  recorder), with fast-attack/slow-release hysteresis, so loadout/mass/density/damage/mush all show
  up generically as achieved &lt; commanded and back the demand off — no schedule guessing. It scales
  `Unified`'s normalized pitch command; the two demand *schedules* (`qSched`, the AoA-utilization
  fold-in) are demoted to safety nets on this law (`qSchedRaw`, the q-only value, is retained as an
  instantaneous low-q floor). No FineGainBoost on the normalized branch — fine capture is closed by
  the shared `_iPitch` integrator, which structurally removes the "boost rails the stick near the
  alpha ceiling" mode. Fail-soft throughout: any FBW probe miss degrades pitch to EvolvedLegacy's
  exact pre-normalization raw term.
- **`Legacy` and `BankToTurn` laws removed.** Both were superseded — Legacy by EvolvedLegacy (v0.42),
  BankToTurn abandoned since v0.41. Their methods, enum members, and BankToTurn-only config binds
  (`BankToTurnOmegaMax`, `BankToTurnDeadband`) are deleted. Config serializes enums by name, so a
  stale cfg holding either falls back to the bound default `EvolvedLegacy` (F9 then rescues to
  `Unified`).
- **`BankToTurnVmin` renamed `BankSpeedFloor`** and now used at all three lockstep bank-target sites
  (Apply's shared `bankTR`, EvolvedLegacy, Unified) — fixing GENERALITY-REVIEW finding 8, where the
  shared site used a hardcoded `50` while the law used the bind. Default stays **50**, so behaviour is
  identical at defaults; an old cfg line named `BankToTurnVmin` is orphaned and `BankSpeedFloor` binds
  at 50 (numerically the same). No migration needed.
- **Findings status:** 1, 2, 8 fixed; 9 resolved by construction (Legacy deleted — the only fixed-wing
  alternative is `Unified`, which carries its own low-q/loaded protection). Roll normalization
  (finding 5) deferred: the FBW roll authority isn't read anywhere yet and needs a decompiled-source
  check of `GetFlyByWireParameters` before a principled fix.

## 0.59.0

- **AoA-utilization demand schedule — the loaded-jet pitch-oscillation fix.** The v58 Discord
  FS-12 (Revoker) recording (loaded, 229–330 kt) showed a rail-to-rail ~0.55 Hz pitch relay:
  AoA swung +43°…−18° on a ~23° ceiling while `iPitch` sat at 0.003 (integrators innocent).
  Root cause: the v0.56 low-q gain schedule keys off **dynamic pressure only**, so a *loaded*
  airframe that needs high AoA to make its commanded G *above* corner speed reads as high-q
  while the plant is actually mushing — outer-loop gain stays hot and the nose departs. The
  schedule now also folds in live **AoA utilization against the airframe's own probed alpha
  ceiling** (predicted AoA, same lead as the gates; fast-attack/slow-release hysteresis so
  demand can't snap hot mid-cycle), easing to the same 0.3 floor as the game's q clamp.
  Airframe-agnostic: probed ceiling + live state, no per-plane constants.
- **`FineGainBoost` gated by the same schedule.** The up-to-3.5× boresight boost railed the
  stick on ~5° of error exactly where the loaded plant was mushing — the kick that starts the
  relay. Gated by the AoA schedule (not the speed one), so light jets at any speed keep the
  current capture feel; only genuine near-ceiling AoA softens it.
- **AoA recovery bias.** The v0.55 gates only *cut* the command driving AoA outward — past
  the ceiling the command is zero and recovery was left to raw aero + reactive damping (the
  asymmetric relay the FS-12 cycle rode: +43° overshoot, then an unopposed −18° bunt). A
  restoring pitch proportional to the predicted excess past either ceiling (normalized by the
  airframe-proportional fade width, capped at 0.5 stick) now actively flies the nose back
  inside the envelope. Continuous and symmetric — no discontinuity left to relay on.
- **Dev-guide requirement (CLAUDE.md).** Codified the design rule the above follows: one
  control law for all airframes at all loads and speeds — every gain/schedule/gate keys off
  probed per-airframe parameters and live physical state, never per-plane tuning constants.
- **Build system self-configures — no machine-specific paths committed.** The csproj no longer
  hardcodes a game path: a new `build/locate-game.ps1` discovers the Nuclear Option install by
  scanning Steam metadata (registry `SteamPath`/`InstallPath` + every `libraryfolders.vdf` library),
  overridable by `NUCLEAR_OPTION_PATH` or `/p:GamePath=`, and self-caches the BepInEx 5 reference
  DLLs under `.deps/` (downloaded once if absent — never installed into the game). Any checkout
  builds with zero edits. New `PENDING-TESTS.md` tracks shipped-but-unflown changes.
- Analysis artifacts: `GENERALITY-REVIEW.md` — a full review of the control law against that
  rule, with ranked findings for future work (Ifrit hover-yaw hypothesis included; no Ifrit
  recording existed in the v58 batch, so that fix waits on data).

## 0.58.0

- **Rotorcraft stabilization — the heli wobble fix.** The UH-90's ~1 Hz forward-flight pitch
  buzz and the RAH-72's ~1.2 Hz hover "sideways wobble" (Discord reports) are one disease: the
  mod's fixed-wing error→stick gains ran an outer loop at 10–15 s⁻¹ around the game's own
  `HeloFlyByWire` — a competent 3-axis **rate-command** PID with ~0.3 s lag (fitted from the
  recordings at corr 0.88–0.97) — guaranteeing a ~1 Hz limit cycle on any heli, in *both* laws
  (a user A/B'd to Legacy and the buzz was identical). Fix is the v0.55 fixed-wing pattern,
  helo edition: a new fail-soft probe reads the private `heloFlyByWire` params (Enabled,
  gLimit, maxAngularVel) and pitch/yaw become normalized rate commands
  (`stick = 2.0·err/ωmax`, ~55° phase margin), auto-adapting to modded helis; `FineGainBoost`
  no longer applies to collective airframes (it peaked the gain exactly at boresight).
- **VTOL/heli regime from what the aircraft is, not a speed guess.** `heliBlend` is now driven
  by the live tilt/nozzle angle where the airframe exposes one (`TiltWingController` wing
  angle, `SwivelDuctSystem` nozzle angle — the higher of tilt-fraction and speed-blend wins);
  `HeliForwardSpeed` default 150→**60** m/s and `HeliHoverSpeed` 40→**20** (the game's own helo
  yaw weathervane fades in at 40–60 m/s — above that, yaw commands sideslip the game actively
  fights; 150 kept a *cruising* UH-90 40% in hover regime, the mushy/skiddy-turn complaint).
  `CompoundHeloController` (thruster heli) presence is detected and logged.
- **Rotorcraft always fly EvolvedLegacy.** Every bit of heli handling lives in that law;
  switching to Legacy silently dropped all of it (that user's A/B). `ControlLawMode` is now
  ignored for collective airframes (logged once); fixed-wing selection untouched.
- **Heading deprojection — the vertical-zoom roll oscillation fix.** The one FAIL of the v57
  round (growing 0.46 Hz roll/azimuth cycle at 250–280 m/s) was not a gain problem: the nose
  was ~82° up in a zoom climb, where horizontal-plane `azErr` inflates by 1/cos(pitch) —
  a real sub-degree offset read as ±9.5° (a sibling capture at ~89° read ±170°!) and the
  V-scaled bank map chased the phantom rail-to-rail. The bank-path errors (`azBank`,
  `azErrPred`) are now multiplied by cos(pitch): exact at level flight (clean files 0.99–1.00,
  replay ×1.00), zeroing bank authority only where heading is genuinely meaningless — pitch/yaw
  fly body-frame errors and still close the capture. Replay: phantom bank-target swing cut
  ×7–12 on the two pathological files, ≤0.5° change on every clean/big-turn file.
- **Detector fixes.** `overstress` now requires real load (g > 2.5) and valid geometry
  (|AoA| ≤ 90°, speed > 100 m/s) for the alpha branch — the v57 session's 41 lines (all from
  one unloaded 1 g departure, "AoA −176°" at 21 m/s) are all suppressed, the genuine v56
  9.7 g events all still fire. New `az-limit-cycle` anomaly: azErr sign-flipping with a rising
  envelope + active roll stick in the fine cone — the signature that logged zero lines in the
  v57 FAIL file (fires at t=380 on that recording, 4 s before the stick railed; silent on all
  54 other sample files). `[canard]` now logs unconditionally with a log-only child-scan
  (`field=`/`childScan=`), to settle why one session's KR-67 carries the canard controller and
  another's doesn't — binding stays field-only on purpose: the game guards its remap on the
  same field, so a null field means no remap exists to invert.
- Knob delta: **0 new Cfg entries**; two default changes (`HeliForwardSpeed` 150→60,
  `HeliHoverSpeed` 40→20 — F1-reset or delete the cfg line to pick them up on an existing
  install).

## 0.57.0

- **KR-67 Ifrit canard linearization — the straight-line buzz fix.** The 47-recording v0.56 fleet
  round (8 airframes) confirmed the user-reported tiny straight-line oscillation on the Ifrit: a
  ~5.3 Hz pitch buzz (stick sign-flipping on 60–70% of samples, g wiggling ±0.4) active on up to
  82% of a recording, both assist states, Ifrit-exclusive, present since at least v0.53. Root
  cause (decompiled `Aircraft.FilterInputs`): the Ifrit is the one airframe with a
  `RelaxedStabilityController`, which **replaces** the pitch stick with
  `Lerp(AoA/canardRange, stick, |stick|)` before the FBW sees it — small inputs act
  quadratically (0.05 stick delivers 0.0025) and the response is locally **reversed** for
  `0 < stick < a/2`, a textbook deadzone/relay limit cycle around boresight. The mod now probes
  the component (fail-soft, like the FBW probe) and inverts the remap closed-form, so the FBW
  receives exactly the pitch the control law intended. Identity on every other airframe; on the
  Ifrit this also un-warps the whole mid-stick response (half stick used to deliver a quarter).
- **Predictive AoA gate — the assist-off anti-pump.** The reactive v0.55/0.56 gate is a relay on
  a hard pull: AoA blows 1.3–2.5× past the ceiling before the fade bites (Trainer 20.4° on an
  8.5° ceiling, growing; CAS1 dragged to 9.7 g on a 6 g airframe for 16 s), the gate slams shut,
  AoA falls, full pull re-engages — a ~0.7 Hz buck cycle. The gate now closes on **predicted**
  AoA (`AoA + max(0, rate)·0.30 s` toward each ceiling) but reopens on the real AoA — the
  asymmetric lead is hysteresis, which is what actually breaks a relay.
- **Slewed big-turn roll alignment.** Third member of the v0.53 raw-error→roll relay family: when
  the target crosses dead-astern, `phi` flips sign in one tick and `eAlign` followed it
  rail-to-rail (0.86–0.98 Hz roll-stick chatter in the FS-12/CI-22/KR-67 scissors captures),
  bypassing both the v0.53 fine-cone deadzone and the v0.54 bank-target slew. `eAlign` is now
  slew-limited at 3/s (full reversal ~1 s) — the chatter needs ~5.5/s to sustain, a genuine
  over-the-top sweep barely notices.
- **Overstress anomaly line.** The 9.7 g / 22° AoA assist-off episodes produced **zero**
  `[anomaly]` lines — every detector watched stick patterns, none watched the airframe. New
  `overstress` anomaly fires when g/AoA stay past the airframe's own FBW limits for 0.5 s.
- **Analyzer:** high-frequency pitch-buzz detector (the buzz was invisible to the episode
  detector — the v56 Ifrit files PASSed while buzzing 82% of the time); AoA-pump FAIL verdicts
  with limiter-relative thresholds (pp 20 on a 27° limiter is honest maneuvering, on a 10°
  Trainer it's a blow-through cycle); AoA/g overstress WARN lines against the `# fbw` header
  (which now also records `canardRange`); WARN verdict text generalized.
- Knob delta: **0 new Cfg entries** (canard inversion is probe-driven; gate lead / eAlign slew
  are `ponytail:` constants).

## 0.56.0

- **Q-scheduled pitch gain — the takeoff-oscillation fix.** The 31-recording v0.55 test round
  (FS-12 + Trainer) caught a 100% mod-driven 0.55 Hz pitch limit cycle below corner speed that
  needs ~30–55 s of uninterrupted tracking to ratchet up (bank 18°→85°, g 0.7→7.5, AoA −29..+37°)
  and then departs — which is why short low-speed tests never reproduced it; takeoff climb-out
  supplied the window. Phase forensics (WOBBLE-FINDINGS.md UPDATE 6): the mod's P-response to the
  aim error is instant (+0.13 s), but the *achieved* pitch rate lags the command by >1 s at
  113 m/s — the low-q plant supplies essentially all the loop phase, and the outer P gain (tuned
  against the fast high-q plant) is too hot there. The pitch demand terms (error P + coordPull)
  are now scaled by the game's own q clamp (`clamp(q_ratio, 0.3, 1)`, ≡ 1 at/above corner speed —
  high-speed feel untouched), leaving the rate-damping term unscaled so damping is relatively ~3×
  stronger exactly where the plant is slow. One mechanism, both assist regimes; big errors still
  rail the stick, so max-performance pulls keep full authority.
- **Relative AoA ceiling margins.** The fixed −4°/6° margin+fade collapsed on low-limit airframes:
  the Trainer's 10° `alphaLimiter` gave a 6° ceiling with the fade starting at **0° AoA** —
  measured 60–90% of pitch authority cut at completely ordinary 3–5° turning AoA. Margins are now
  proportional (`min(4°, 0.15·lim)` margin, `min(6°, 0.25·lim)` fade): Trainer gets full authority
  below 6° AoA (ceiling 8.5°); the FS-12 (27°) keeps exactly the old 4°/6°.
- **Assist-OFF is now a performance mode** (v0.55's assist-off pitch normalization DELETED). The
  v55 sweep showed the normalization (×0.32–0.5 below corner speed) was the single biggest
  mod-side restriction — ~15% of demanding assist-off samples held back at safe AoA — and the
  airframe itself tracks its commanded rate at r 0.85–0.99 (the plane was never the bottleneck).
  With assist OFF the game's raw law now passes through at full command, guarded by the AoA
  ceiling + the q schedule (both assist-independent). High-speed assist parity needs no mod-side
  scaling — the game runs the identical protected law above ~1.2× corner-q itself.
- **Analyzer: FAIL/WARN verdict split + guard attribution.** Rail-only evidence (roll stick
  railed, any speed) is now a WARN — the v55 captures showed plain railing is usually a benign
  max-performance reversal; FAIL requires dynamic evidence (oscillation episode / growing azErr /
  AoA blow-through). The digest derives per-segment `sched min` / `pitch gated %` from the
  existing columns + `# fbw` header (no new CSV columns needed — the guards are pure functions of
  what's already recorded). Selftest coverage for both. Config knob delta: **0**.

## 0.55.0

- **Low-speed pitch oscillation fixed + stability-assist parity — the Draken round-2 report**
  (compounding oscillation below ~450 km/h on Ifrit/Compass/Revoker that could crash the plane,
  and stability-assist OFF turning ~3× slower). A fresh decompile of the game's
  `ControlsFilter.FlyByWire.Filter` plus an offline fit on the 11 tester recordings nailed both
  root causes (see WOBBLE-FINDINGS.md UPDATE 5):
  - **FBW probe (new)**: the mod now reads each airframe's fly-by-wire parameters from the game
    at runtime (cornerSpeed/maxPitchAngularVel via the public API; gLimitPositive/alphaLimiter
    via reflection, everything fail-soft — helicopters and FBW-less airframes keep the old
    behaviour) and reconstructs the game's own stick→pitch-rate gain per tick.
  - **`AssistOffPitchScale` REMOVED** (knob deleted): the decompiled law shows assist-off changes
    *nothing* above ~1.2× corner-speed dynamic pressure, so v0.51's flat 0.5 cut was simply
    halving high-speed assist-off turns (the "3× slower"). Replaced by an exact per-airframe,
    per-speed normalization (protected/achievable rate ratio) that is ≡ 1 with assist on or at
    speed — the verified high-speed feel is byte-identical — and the physically-correct cut with
    assist off at low q.
  - **Achievability cap**: the turn-rate demand ωdes is capped at the achievable pitch rate (in
    both bank-target sites, shared pre-compute + EvolvedLegacy), so at low speed the bank target
    shrinks physically instead of slamming ±72° into a turn the collapsed pitch rate can't fly;
    the fine integrators freeze while capped (anti-windup — the offline fit showed
    corr(command, response) going *negative* below corner speed: the plane had stopped following
    while the loop kept winding).
  - **Mod-side AoA ceiling**: the pitch command driving AoA past the game's per-airframe
    `alphaLimiter` − 4° is scaled out (sign-aware, so recovery is never blocked), active
    regardless of the assist state — assist-OFF now gets the AoA protection the game withholds.
- **G-LOC fade-to-black warning**: a gradual full-screen grey-out driven by the same
  `pilotStrength` signal as the amber OVER-G text, so third-person pilots (who get none of the
  game's cockpit-only black-out) see G-LOC coming instead of an instant control cut. New knobs
  `GLocFadeEnabled` / `GLocFadeOnset` (0.4) / `GLocFadeMaxAlpha` (0.7).
- **Instrumentation**: recordings gain `assist`/`fbwTgtPR`/`fbwPR` columns and a `# fbw`
  per-airframe params header line; `analyze-wobble.py` gains a per-file stick→rate model fit
  (high-q/low-q split at the airframe's corner speed) and a named `low-speed stall oscillation`
  FAIL verdict (stall blow-through / growing azErr / low-speed roll-rail), with `--selftest`
  coverage. Config knob delta: −1.

## 0.54.0

- **De-rectified turn lead + slew-limited bank target — the ~1.5 Hz wing rock and the
  "self-leveling fights the turn" drift.** Nineteen v0.53 recordings (KR67 EFRET 450–536 m/s, AB4
  Alcyon 226–518 m/s) verified the v0.53 deadzone (the eAlign relay is dead — `outR` no longer
  tracks `sign(azErr)` anywhere) but exposed the next loop underneath: the v0.52 brake-clamp is a
  **rectifier**. Bank oscillation ripples the filtered heading rate ±3°/s; `azErrPred =
  clamp(azErr − hRF·leadT, [0, azErr])` therefore slams between exactly 0 and full `azErr` every
  half-cycle, and the ~44°-bank-per-degree atan slope at 500 m/s amplifies that sawtooth into a
  bank target banging 0↔48–65° at ~1.5 Hz from a 1–3° error that never changes sign. The roll
  servo chased it faithfully (corr `outR` vs `bankTR−bank` = 0.79–0.96) — wings rocking ±14–30°.
  The slow 0.5 Hz big-turn cycle is the same rectification at scale: the prediction pinned to 0
  while 1.5–5.7° of real error remained, commanding full wings-level mid-correction (the
  user-reported self-leveling drift), sustained by the bank overshooting the collapsing target by
  15–20°. Three fixes in the same pipeline:
  - **Proportional floor on the brake-clamp**: `azErrPred` now floors at `0.30·azErr` instead of
    0 — early rollout (the lead's job) still happens, but level flight is never commanded while
    real error remains; the floor self-releases as `azErr → 0`.
  - **`hrTau` 0.18 → 0.35** (hardcoded): ~2× more attenuation of the 1.3–1.5 Hz ripple feeding the
    rectifier, at a cost of ~0.2 s of rollout timing.
  - **New knob `BankSlewRate` (default 60°/s, 0 = off)**: rate-limits EvolvedLegacy's bank target
    so it physically can't flap above the airframe's own roll response; also shrinks the servo
    overshoot that sustained the slow cycle. Applied before `coordPull` so the pull sizes off the
    bank actually commanded.
- **New CSV column `tBankE`** — the bank target EvolvedLegacy's roll servo *actually* flies
  (slew-limited). The existing `targetBank` column is the shared yawWeak-gated blend, which this
  law does not fly; reading it produced two red herrings in the v0.53 analysis.
- Analysis: `WOBBLE-FINDINGS.md` UPDATE 4. The "yaws instead of banking" report was refuted for
  large diagonal snaps (roll rails within ~120 ms, yaw never exceeds 0.46 across all 19 files) —
  the real small-error mechanism was the flapping bank target never *holding* a bank.

## 0.53.0

- **Fine-cone deadzone on the align-hold roll weight — kills the KR67-class 570 m/s wing-rock.**
  Twelve v0.52 recordings (KR67 EFRET at 480–588 m/s + Trainer) confirmed the v0.52 clamp works —
  `targetBank` stays inside ±3° while station-keeping — yet the wings still rocked ±20–33° with the
  roll stick flipping at ~1.2 Hz (worst file: 14 s of sustained chatter). The driver was a **second,
  unguarded azimuth→roll path**: near boresight `phi` snaps between ±90° with the *sign* of a
  sub-degree error, making `eAlign = phi/90` a full-scale directional relay, and the v0.42
  align-hold blend weight (`|azErr| / EvolvedAlignHoldDeg`) fed it with **raw** error — ±0.2 of
  roll stick per degree, no lead, no deadzone, bypassing the entire atan/lead/clamp bank pipeline.
  At 570+ m/s roll authority that loop self-sustains. Fix: the blend weight now subtracts
  `FineBankDeadzone` (2.5°) from `|azErr|` first — the exact guard the linear bank servo has had
  since v0.29 (`azBank`). Inside the fine cone the roll servo is purely the wings-leveler + the
  braked/clamped `tBankE`; big turns unchanged (`bigTurn` still dominates the blend), medium
  errors reach full align weight at ~7.5° instead of 5°.

## 0.52.0

- **Brake-only lead — fixes the fast chatter the v0.51 lead introduced.** Sixteen v0.51 recordings
  (Ifrit + Compass, 108–508 m/s) showed the old slow 0.3–0.85 Hz wobble genuinely gone, but a NEW
  ~1.1–1.35 Hz bank/roll-stick chatter appeared while station-keeping (HOLD phase, aim error under
  ~2°), from ~280 m/s up. Cause (confirmed by phase analysis): near boresight the v0.51 prediction
  `azErr − headingRate·TurnLeadTime` was **dominated by the heading-rate term** (2.1–2.7× the real
  error), and the speed-scaled bank slope (~44° of bank per degree of error at 470 m/s) turned
  ±2°/s of nose-rate ripple into a ±65° bank relay — the lead had closed its own faster loop
  through the roll actuator (heading rate measurably *led* bank, the causal smoking gun). Fix:
  `azErrPred` is now **clamped to [0, azErr]** — the lead may shrink the error toward zero (the
  early rollout that killed the slow wobble) but can never flip its sign or exceed it, so the
  commanded bank is always bounded by the *real* aim error and the chatter loop can't self-sustain.
  Genuine big turns are unchanged (the clamp only engages when the rate term outruns the error);
  offline replay of the 16 recordings shows the chatter files' mean bank command dropping ~60–90%
  with the deliberate-turn files byte-identical. Side benefit: `TurnLeadTime` is now safe to raise
  (more anticipation can only advance the rollout, not feed the relay).
- `debugtests/analyze-wobble.py`: FAIL band widened 0.3–0.9 → 0.25–2.0 Hz (it was passing the new
  fast mode) + a roll-stick chatter criterion (≥0.8 Hz rail-to-rail). Note: recordings from this
  session were 5 Hz — check `Recorder/RecordRateHz` (should be 20) for better diagnosis data.

## 0.51.0

- **THE death-wobble fix: anticipatory lead on the turn-rate bank command.** Ten user recordings
  (Kryrins, Draken — thanks!) pinned the reported fixed-wing "death wobble" to a single mechanism:
  the `atan(ω·V/g)` azimuth→bank command was **pure proportional** in the heading error while the
  achieved bank **lags that command by a constant ~0.7 s** (measured by cross-correlation,
  identical across airframes) — at the observed 0.3–0.85 Hz oscillation that lag is ~90–180° of
  phase, so the loop self-sustained a limit cycle: ±88° of bank from a ±6° aim error, roll stick
  railed for 47 s straight, **at every speed tested (70–390 m/s)** — speed only set the violence.
  The bank target is now computed from the *predicted* heading error
  `azErrPred = azErr − noseHeadingRate·TurnLeadTime` (new knob, default **0.65 s**, just under the
  measured lag; `0` = old behaviour), so the bank rolls out *early* — including a brief
  anticipatory counter-bank that brakes the turn — instead of after the overshoot. Nose-only rate
  (marker-independent), so the lead can never fight a mouse flick. Applied to both copies of the
  turn-rate bank math (shared pre-compute + EvolvedLegacy); the linear low-speed servo and the
  coordinating-pull release taper deliberately keep the *raw* error (release timing must track
  real arrival). This is the v0.38 fix `WOBBLE-FINDINGS.md` planned and never shipped.
- **Assist-off pitch guard.** With the game's own flight-assist (AoA limiter) OFF, the game FBW's
  stick→pitch-rate gain roughly doubles-triples (decompiled `ControlsFilter.FlyByWire`), and the
  mod's fixed pitch gains then diverged (recorded FS-12: elevator railed, AoA −29°→+52°). New knob
  `AssistOffPitchScale` (default **0.5**, `1` = old behaviour) flatly scales the instructor's pitch
  command while flight-assist is off. A rough compensating cut, not a per-airframe FBW inversion
  (that's deferred — see WOBBLE-FINDINGS).
- **Instrumentation:** recorder CSVs gain trailing `headingRateFilt,azErrPred` columns; the config
  snapshot gains `leadT=`/`aOffP=`; the `[chase]` trace logs `azPred=`. New
  `debugtests/analyze-wobble.py` (stdlib-only) scores any recording for the wobble signature
  (episodes, frequencies, rail %, the 0.7 s lag) — it flags the two violent baseline recordings
  FAIL and the mild one PASS.
- Known remaining (parked, in `WOBBLE-FINDINGS.md`): helicopter sideways wobble (distinct ~1.15 Hz
  yaw-loop cycle at hover), full per-airframe FBW pitch-gain inversion, motion-profile shaping.

## 0.44.0

- **Recordings are now self-describing.** Each maneuver-recorder CSV (`F8`) starts with a `#` comment
  header block carrying the plugin version, the session id, the wallclock + `Time.time` start, the
  aircraft, and the **full control-law gain set** (the same dump the startup `[config]` line emits, via
  a shared `Cfg.SnapshotString()`). Any setting changed live (F1) *during* a recording is appended as a
  `# cfg t=… Section/Key = value` row, so a feel change is inline with the data — you can debug a run
  from the CSV alone without cross-referencing the log.
- **New diagnostic CSV columns:** `rollRateF` (the filtered roll rate that feeds the damping term — the
  key signal for high-speed roll-PIO/wobble, previously only in the anomaly trail), `iPitch`/`iYaw`
  (fine-integrator state), and `bankTR`/`bankBlend` (the EvolvedLegacy `atan(ωV/g)` commanded bank and
  its blend weight).
- **Anomalies get their own file.** A dedicated, session-scoped `mouseaim-anomalies-<session>.log` (next
  to `LogOutput.log`) collects only the `[anomaly]`/`[anomaly:trail]` lines, separated from the noisy
  shared BepInEx log. Each anomaly is tagged with the active **control law** and, when a recording is
  running, the **CSV it belongs to** (`rec=…`); a session id ties the anomaly file, every recording, and
  the BepInEx config log together. The on-screen flash and the BepInEx warning still fire as before.
- **Less log spam / lower context.** Dropped the full gain snapshot that every `[anomaly]` line repeated
  (gains are already logged once at startup + on each change, and embedded in each recording header).
  Halved the verbose `DebugLogging` trace cadences (`[chase]` ~5→2.5/sec, fine-capture ~10→5/sec;
  `[aim]` and `[orbitcam]` likewise) so a debug run stays readable without losing shape. The recorder
  rate stays 20 Hz (`Recorder/RecordRateHz` is the knob if files get large).

## 0.43.0

- **Regime-aware hover handling for EvolvedLegacy.** On collective aircraft (helicopters / hover-VTOLs,
  `takeoffDistance == 0`) the `atan(ωV/g)` bank-to-turn law degenerates at low forward speed — it lays
  the aircraft over without slewing the nose. EvolvedLegacy now ramps from bank-to-turn to *yaw-to-point*
  as forward speed (`vFwd`, the nose-direction velocity component) drops between new knobs
  `Control/HeliForwardSpeed` (60 m/s, full fixed-wing) and `Control/HeliHoverSpeed` (20 m/s, full hover),
  via a per-frame blend `heliBlend`. In hover the commanded bank is suppressed (the roll axis becomes a
  wings-leveler) and yaw authority is raised by `Control/HeliYawScale` (2.0) so the tail rotor points the
  nose. Forced fully on whenever the game's AutoHover is engaged. Fixed-wing airframes are unaffected
  (`heliBlend == 0`, byte-identical to 0.42). New recorder columns `heliBlend`/`vFwd`; `[seam]` logs the
  collective/AutoHover flags.

## 0.33.0

- **Fixed the high-speed roll buzz for real — by cutting the damping, not adding more.** Restoring
  full roll authority in 0.32 brought back a violent roll PIO at high dynamic pressure (logs: roll
  stick dithering ±0.45 at ~3 Hz on-heading, bank overshooting its target to ±40° rolling out). The
  driver is the roll-*damping* term itself: with the wings level the roll command is essentially
  `−rollRate · RollDamping · RollGain`, and that delayed rate feedback flips from damping to driving
  the cycle — so raising `RollDamping` (the old "fix overshoot" advice) made it *worse*. New defaults
  **`RollDamping` 0.6 → 0.1** and **`RollGain` 1.3 → 1.0** drop the loop gain below the limit-cycle
  threshold: the buzz is gone and the wings hold steady at speed, while fast rolls stay crisp. (Both
  remain live-tunable; 0 damping is a touch jittery on-heading, hence 0.1.)
- **Controls every airframe now, not just fixed-wing.** Helicopters and hover-VTOLs (collective
  aircraft, flagged by `takeoffDistance == 0`) fly off the same chase law — they drive the same
  pitch/roll/yaw (cyclic + tail rotor); collective stays on your throttle, untouched. New
  `Control/ControlRotorcraft` (default on) opts them out if you'd rather keep rotorcraft on stock
  controls.
- **Master ON/OFF hotkey (`General/ToggleKey`, default F10).** Flip the whole mod on/off in flight
  without opening the menu; a brief on-screen toast confirms the change.
- **Clean reticle-only HUD by default.** The diagnostic text readouts (status line, live
  pitch/yaw/roll, anomaly flash, phase) are now hidden behind `HUD/ShowDebugHud` (default off). Out
  of the box you see just the reticle, the airframe marker, the FLY LEVEL banner, and the G-LOC
  warning — turn `ShowDebugHud` on for tuning.

## 0.32.0

- **Restored high-speed roll authority.** Removed the v0.30 dynamic-pressure roll gain schedule
  (`RollGainRefSpeed` / `RollGainSpeedExp` / `RollGainMinScale` and the `qScale` term) entirely. It
  never measurably reduced the high-speed roll wobble — that was a rate-feedback limit cycle, fixed
  in 0.31 — and it was silently cutting roll authority by up to ~65% at speed. The plane now keeps
  full roll authority across the envelope.
- **Anomaly logging is suspended while you're on the stick.** When any axis is manually engaged
  (and through the ease-back window after release), the `[anomaly]` detectors no longer fire on the
  attitude/rates *you* are driving. The trail ring buffer keeps filling, so a genuine anomaly right
  after hand-back still has its pre-frames.

## 0.31.0

- **Fixed the high-speed roll wobble** (the felt one). It's a derivative-feedback limit cycle: level
  on-heading the roll command is essentially `-rollRate · RollDamping`, and `rollRate` is a one-frame
  finite difference; at high dynamic pressure that delayed feedback flips from damping to driving at
  ~6–7 Hz. Added a first-order low-pass on the roll rate feeding the damping term
  (`Control/RollRateSmoothing`, default 0.06 s) — rolls off the high-frequency content so the damping
  only opposes real, low-frequency roll motion. Kills the wobble without touching steering authority.

## 0.30.0 *(superseded by 0.31/0.32 — never the active fix)*

- Experimental dynamic-pressure roll gain schedule, on the theory the wobble was a proportional-gain
  instability. Flight logs showed cutting the gain to 0.35× left the wobble amplitude unchanged,
  disproving that theory. Mechanism removed in 0.32.0.

## 0.29.0

- **Fixed the mid-speed (fine-cone) roll wobble**: a soft azimuth deadband on the bank servo
  (`Control/FineBankDeadzone`). Inside a few degrees of heading error the wings just level and yaw
  alone does the final capture, instead of the bank servo amplifying a sub-degree heading hunt into a
  continuous roll-stick dither.
