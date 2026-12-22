# Overnight delegation — 2026-12-21 21:45 → 2026-12-22 07:00 (local)

The maintainer delegated the pipeline to the dispatcher session for this window (in chat, 2026-12-21).
Read this at every tick; it overrides "only the maintainer approves" in README.md **for this window only**.

## Allowed
- **Approve** `proposed` rows. Set `approvedBy: "Claude, overnight delegation 2026-12-21"`.
- **Merge** the 5 km ring (`v0.96-harness-wip`, 93d42a2) once B5 and B6 are analysed.
- **Write levers** (law code) for approved proposals that ask for one: new behaviour lands **default OFF**,
  armed only by the card's arm toggle. Build BOTH configurations, `check-architecture.py` clean.
- **Flip a default** only when a batch PASSED its pre-registered criteria, stability included
  (≤ ~1.05 vs base). One flip per commit, with its own `PluginVersion` patch bump and CHANGELOG entry.
- Commit to `v0.96-harness` and push it.

## Never
- `release.ps1`, tags, `main`, NOMNOM, GitHub releases.
- Rewrite a row's `pass`/`control` after it has flown. Re-scope = a new row.
- Retry an environmental failure (game crash, clock stalls) more than once. Diagnose, note it below, idle.

## DLL history (for a morning binary search)
Every harness DLL that flies is copied first to `dll-history/v<ver>-<sha>-harness.dll` (git-ignored) and
gets one line in `dll-history/INDEX.md`: version · sha · what changed · which batch flew it.

## Stop
At 07:00 local: no new batch launches after ~06:15 (one must finish before 07:00). End the loop, leave
a summary at the bottom of this file: what flew, verdicts, defaults changed, DLLs, open problems.

## Log
- 21:45 caffeinate running (system awake, display may sleep) until 07:30. B5 (R59) + B6 (R60) flagged on
  clock hitches (speed on target, worst-frame up to ~300 ms; battery at the time). B5 analyst running.
- ~21:50 B7 approved (overnight) and flying. B5/R59 analysed: FAIL (stability, EW1 obDL2pe flip 0.100→0.201) +
  NULL (responsiveness) → PitchEffRelax not shipped, closed in §7 (ledger X37). Pitch demand is held down
  upstream of the latch → points at #82/L21 (B8). B6/R60 analyst started.
- ~21:56 B7/R61 flew clean (ok, 0 clock flags → B5/B6 flags were battery). Ring merged (a3d1977, both builds
  + check-architecture + test-lane-frame green, pushed). B8 + B9 approved (overnight), flying. B7 analyst
  queued behind B6's (same docs).
- 21:58 B6/R60 analysed: FAIL (stability; responsiveness x0.56 passed) → v2 not shipped (X38). Wrote v3 lever
  on branch yti-v3 (dedcf72: wind boost only while the yaw error is parked), card e7v3-yaw-int, both builds +
  checks green. Row B10 proposed; merge + approve after B9 (runner ignores needsLever). B7 analyst running.
  DLL snapshot dll-history/v1.0.7-dedcf72-harness.dll (law = v3 lever, default OFF).
- 22:01 B7/R61 analysed: FALSIFIED (X39) — OutputSlew stays 6.0; no ~2 Hz roll cycle at 250 m/s on either
  arm. Next O11 cell: reversal train at >= 350 m/s. Planner restocking.
- 22:05 B8/R62 + B9/R63 flew clean (ok, 0 flags). v3 lever merged (dc0588e, both builds + arch green,
  pushed), B10 approved; runner waits for the planner to commit its card (untracked cards block preflight).
  B8 analyst running; B9 analyst after it.
- 22:11 Planner added B11 (v3 yaw on a 2.5 deg/s track), B12 (PitchTrueIntegral, lever needed),
  B13 (roll cycle at 341-440 m/s). B11 + B13 approved; runner flying B10 → B11 → B13. B8/R62 analysed (L22):
  below-nose 28 deg steps close ~3x slower on 6/10 airframes, correlated with the upright belowSuppress
  hand-off; next = BelowAlignSuppress arm on oblique-28. PitchTrueIntegral lever written on branch pti
  (a3e25c1, both builds + checks green), held until B10 passes. B9 analyst + planner running.
  Note: a planner card left untracked while the runner is between batches makes preflight mark the next
  batch invalid → re-approve it.
- 22:15 B9/R63 analysed: FAIL (X40) — LeadFloorContinuous bought nothing (responsiveness x0.99) and
  overshoot ticked up a print step on 3 cells; clamp kept, default untouched. Deleting the spent lever is left
  to the maintainer.
- 22:16 B10/R64 + B11/R65 flew clean. B13 marked invalid by preflight (planner's untracked cards) →
  re-approve once committed. B10 analyst running.
- 22:17 Planner added B14 (oblique-28 × BelowAlignSuppress arm) and B15 (same, below corner). B13 re-approved,
  B14 + B15 approved; runner flying B14 → B13 → B15. Planners now only run while the runner is idle.
- 22:23 B10/R64 analysed: v3 FAIL (X41; responsiveness x0.75 missed its bar, obUR6 crossings 0→2 on
  Fighter1/SmallFighter1). Wrote v4 on branch yti-v4 (park held 0.5 s, opposing bleed 10/s), card e7v4-yaw-int,
  B16 proposed. B12/pti (pitch on v3's gate) stays parked. B11 analyst running; runner on B14/B13/B15.
- 22:28 B11/R65 analysed: FAIL (X42) — on a banked track the lag is body-VERTICAL (0.70-1.46 deg), ~0
  lateral, so no yaw integrator can cut it. PitchTrueIntegral rebuilt on v4's gate, body frame (branch pti =
  yti-v4 + 2a2154a, both builds + checks green). B12 pass rewritten to score in body axes + azErr (pre-flight).
  When the runner is idle: merge pti, approve B12 (rank 4) and B16 (rank 5).
- 22:36 B14/R66, B13/R67, B15/R68 flew clean. pti merged (7800318: yaw v4 + PitchTrueIntegral, both builds
  + checks green, pushed), DLL snapshotted. B12 + B16 approved and flying. B14 analyst running (B13, B15 next).
- 22:43 B12/R69 + B16/R70 flew clean. Analysts on B14 and B12 in parallel (B13, B15, B16 queued); planner
  restocking while the runner is idle.
- 22:48 B14/R66 analysed: CAUSAL (L23) — the below-nose suppressor causes the slow close (time to 2 deg
  x0.42-0.74 without it on 7 lanes) but removing it costs roll crossings (Fighter1/SmallFighter1) and slows
  CAS1/COIN. Wrote #82 lever BelowSuppressClosureGate (release once per manoeuvre when the pushover stalls),
  card oblique-28-bsg (+ pure-down leg), merged 7f0dae8, DLL snapshotted; B17 approved and flying.
  Analysts on B12, B13; planner running.
- 22:51 B12/R69 analysed: FAIL by the letter (L24) but the best result tonight — PitchTrueIntegral cut the
  banked-track body-vertical lag x0.46 and azErr x0.52-0.69 on 8/8 keys; the 3 stability misses sit at the
  0.01 deg print floor (no hunt). Default NOT flipped (pre-registered). Next: same lever on a step card with an
  unload + reversal, clauses above the print floor. B15 analyst started (B13 still running).
- 22:51 B13/R67 analysed: CLEAN (X43) — no ~2 Hz roll cycle at 389-421 m/s; O11's scripted half closed.
  Remainder is a maintainer hand-flight (Fighter1 >= 350 m/s, marker ~1 deg off, then with pylons). B16 analyst
  started.
- 22:57 Planner added B18/B20 (PitchRateFeedForward on track/steps, lever needed) and B19 (PitchTrueIntegral
  on oblique-6-c steps). Planner truncated queue.json once (22:51) and restored it; B17's lost text restored by the
  dispatcher (2e90cce). B17/R71 flew clean → analyst running. B19 approved and flying. PitchRateFeedForward lever
  written on branch pff (both builds + checks green); merge + approve B18/B20 when the runner is idle.
- 22:58 B16/R70 analysed: yaw v4 FAIL (X44; cut x0.72-0.82 misses 3-of-4, obUR6 crossings 0→2 persist).
  Four yaw versions traded cut for swing without a clean pass → yaw parked; candidate v5 (zero _iYaw on leaving
  the fine cone) noted, not flown. Effort moves to pitch (L24). Queue verified intact (20 rows).
- 23:00 B19/R72 flew clean → analyst. PitchRateFeedForward merged (42399f9, both builds + checks green,
  pushed, DLL snapshotted). B18 + B20 approved and flying. Analysts on B15, B17, B19.
- 23:00 B15/R68 analysed: PARTIAL (L25). Below corner the rolled-past-90 fight is absent on the shipped law;
  suppressor cause/cost pattern holds (3 of 6 slow lanes meet the bar with it off; COIN/VTOLTrainer1/trainer pay).
  Evidence supports B17's closure-health design; if B17 passes at corner, re-fly the gate below corner before any
  ship. New: CAS1/COIN low-q down legs slow on both arms (pull scaled by pEff x qSched 0.11-0.15) → §7 candidate.
- 23:04 B17/R71 analysed: FAIL (L26) — my v1 gate armed during holds (health ~0 when settled), so steps began
  with the suppressor off; responsiveness passed (x0.42-0.72) but roll crossings + pure-down retreat/slowdown failed.
  v2 written on branch bsgate2 (arm outside the cone after 1 s, reset inside, release only on health < 0.5), card
  oblique-28-bsg2, B21 proposed; merge + approve when the runner is idle.
- 23:05 B19/R72 analysed: FAIL (L27) — PitchTrueIntegral on steps: no carried bias (X41 does not transfer),
  no flips/wobble, but elevation overshoot up 0.01-0.04 deg on 17/40 lane-legs (every replicate). Default stays OFF.
  Pitch integrator v2 deferred until B18 (pitch feed-forward, no integrator state) reports.
- 23:07 B18/R73 + B20/R74 flew clean → analysts. Gate v2 merged (546a4a0, both builds + checks green, pushed,
  DLL snapshotted). B21 approved and flying.
- 23:12 B18/R73 analysed: FAIL as written (L28) but the largest responsiveness gain of the night —
  PitchRateFeedForward takes the banked-track body-vertical lag 0.71-1.46 deg → ~0 on 8/8 keys, azErr x0.16-0.29
  (vs the integrator's x0.46 / x0.52-0.69). Fails (3) 2 Hz stick noise 0.001-0.002 stick, (2) slow yaw-axis residual
  wander, (4) Darkreach roll-in over-pull -0.57 deg. v2 (own low-pass on the marker rate + roll-in ramp/clamp) to be
  designed once B20's step-kick numbers land.
- 23:16 B20/R74 analysed: FAIL (L29) — on steps the marker jump kicked the stick 0.35-0.55 and doubled the
  elevation (overshoot x1.6-6.3 up legs). PitchRateFeedForward v2 written + merged (e093f0e: drop raw samples above the
  full-stick pitch rate, second 0.3 s low-pass), DLL snapshotted; B22 (track) + B23 (steps, NULL expected) approved and
  flying. B21/R75 (gate v2) flew clean → analyst running.
- 23:24 B21/R75 analysed: gate v2 FAIL (L30) — armed right but released late/partial (0/6 slow lanes at the bar),
  still released on the pure-down roll-in. Gate v3 written + merged (04b7071: decide once at entry from the step's
  sideways fraction), DLL snapshotted; B24 approved and flying. B22/R76 + B23/R77 (pitch FF v2) flew clean → analysts.
- 23:32 B22/R76 PASS (L31): PitchRateFeedForward v2 removes the banked-track lag (0.71-1.45 deg -> ~0, azErr
  x0.22) with no 2 Hz noise and Darkreach inside its bar. B23/R77 FAIL as written (L32) but every miss <= one print
  quantum; NULL/inert on steps. Default NOT flipped (no post-hoc reading). B25 (same steps, 6 v 6, tolerance
  pre-registered) approved; B24/R78 (gate v3) flew clean, NOT yet analysed. USAGE LIMIT REACHED — loop stopped here.

## Morning summary (written at the usage limit)
- Flew B5-B24 (R59-R78), all clean after plugging in. Defaults changed: NONE (nothing passed as written).
- Ship candidate: PitchRateFeedForward v2 — track PASS (B22); steps NULL at the print floor (B23). If B25 passes,
  flip it ON (one commit, PluginVersion bump, CHANGELOG).
- Below-nose (#82, your R58 report): cause established (L23, the suppressor). Gate v1/v2 failed (L26/L30); v3 (decide
  at entry from the sideways fraction) flown as B24/R78 — needs an analyst.
- Parked: YawTrueIntegral (4 versions, X38/X41/X42/X44); PitchTrueIntegral (L24/L27, superseded by the feed-forward).
  Closed: PitchEffRelax (X37), OutputSlew 20 (X39), LeadFloorContinuous (X40), roll cycle at high speed (X43 —
  hand-fly Fighter1 >= 350 m/s, marker ~1 deg off, to finish it).
- DLLs for a binary search: dll-history/INDEX.md.
- 02:11 Resumed after the usage reset. B25/R79 flew clean (130/130). Analysts on B24 (gate v3) and B25
  (pitch FF v2 steps, 6 v 6). Loop resumed; stop at 07:00.
- 02:16 B25/R79 analysed: PASS on every clause (L33) — PitchRateFeedForward v2 inert on steps at 6 v 6; B23's
  misses were noise. With B22's track PASS that meets the flip rule: **v1.0.8 (110c534) ships PitchRateFeedForward ON**
  (CHANGELOG, ARCH, version synced; both builds + checks green; pushed; DLL dll-history/v1.0.8-110c534-harness.dll).
  Live harness cfg line set to true (it was created false last night). Planner restocking (below-corner check first).
- 02:18 B24/R78 analysed: gate v3 FAIL (L34). The entry-shape latch works (diagonals released from frame 1,
  pure-down untouched) and diagonals close x0.44-0.56, but the released roll-out reverses the roll stick in pairs
  (+1-2 crossings per leg on Fighter1/SmallFighter1/Multirole1, 3-4 of 4 replicates) — v1's cost, inherited. Gate
  parked. MAINTAINER DECISION: are +1-2 roll-out crossings acceptable for a ~2x faster below-nose close? If yes, it is a
  re-registered row, not a reinterpretation. Next technical step: decompose the roll-out doublet from rows (outR, bWt,
  targetBank, rollRate). Also: elDn inherits the diagonals' altitude on this card (leg-order confound).
- 02:23 Planner restocked with three do-no-harm checks of the v1.0.8 default, no code: B26 (track at 0.80x
  corner), B28 (4.5 deg/s track at corner, 10 airframes), B27 (28 deg steps below corner; also re-checks R68).
  All approved; runner flying B26 -> B28 -> B27.
- 02:31 B26/R80 and B28/R81 FLAGGED, CLOCK only: stalls on rec 1-5 (the session's first replicate, which X27
  excludes; worst frame ~0.55 s), all captures in, 0 exceptions. The runner stopped on its two-non-ok rule. Not a
  retry: analysts check the flagged recs are unscored; runner restarted for B27, which had not flown. Darkreach R81
  rec 70 damage abort noted for the analyst.
- 02:39 B28/R81 analysed: FAIL as written (L35) on the new default at corner, 4.5 deg/s track. Gain is large
  (tail lag 1.08-3.90 deg -> ~0 on 9/10, Darkreach x0.47; no wobble, no added crossings, sd(outP) down). Misses:
  (4) EW1 roll-in over-pull -0.68..-0.80 deg on 4/4 (bar 0.5; one dip at ~3.3 s, recovered by 4.9 s); (5) Darkreach
  AoA up-gate lit 100% v 93-95% (PROVISIONAL, n 2; partly the speed drift). Darkreach roll-in itself passed.
  DEFAULT KEPT ON: the overnight rules authorise a flip on a pass, not a revert on a do-no-harm miss; this is a
  MAINTAINER DECISION (one sub-degree roll-in dip on EW1 v a 10/10 lag cut). Candidate lever: a roll-in ramp on the
  feed-forward keyed to achieved v commanded bank. The ledger file was briefly truncated by a concurrent writer and
  restored from HEAD by the analyst; checked intact (L35, L36 present).
- 02:40 B26/R80 analysed: FAIL as written (L36) on one clause, (5) AoA up-gate share: trainer 0.59 -> 0.83,
  COIN 0.00 -> 0.05 (gate only to 0.99). Everything else holds; no wobble; gain on 9/9 (sag x0.00-0.05, azErr
  x0.23-0.56). Only 5 of 9 keys actually flew below corner at throttle 0.25. DISPATCHER NOTE: the analyst's proposed
  "AoA-aware FF" lever is redundant — the feed-forward is already inside the AoA ceiling (ChaseController.cs:1721
  multiplies the whole tgtP, ffP included, by aoaGateUp after ApplyEvolvedLegacy). The (5) misses in B26 and B28
  measure the existing ceiling engaging more often, with AoA peak inside its 10% bar; not built. MAINTAINER: decide
  whether clause (5) should count a protection that engages as harm. Default kept ON.
- 02:45 B27/R82 analysed: FAIL as written (L37) on two overshoot cells (CAS1 obDR +0.10 deg, Fighter1 obUL
  inside R68's spread); otherwise inert on big below-corner steps; the R68 baseline holds. Dispatcher read of R81 rows
  (L35 addendum): EW1's roll-in "over-pull" is mostly the body-vertical metric — both arms climb ~2 deg above target in
  world elevation on the roll-in; arm A's azimuth lag masked it. FF adds ~0.2 deg. Default stays ON. Planner restocking
  with the roll-in climb as priority 1.
- 02:54 Planner restocked (B29-B31). Roll-in climb is real but only on slow rollers at corner (EW1 3.0 s to 80%
  bank, climbs 1.94 deg; Darkreach 5.1 s, 1.38 deg; fast rollers ~0): the pitch pull arrives before the bank. B29
  (no code, same 4.5 deg/s turn at 250 m/s where EW1 rolls fast) approved and flying; it gates the RollEffNorm lever
  rows B30/B31, which stay proposed.
- 03:04 B29/R83 analysed: VOID (control (a): 3 fast jets entered 266-278 m/s) but the two keys that matter
  held entry and show the REFUTED shape (L38): EW1 rolls fast at 250 m/s (t80 1.8 s) and still climbs 1.4 deg;
  Darkreach rolls 2x faster and climbs MORE (2.44 deg). The climb is pull-driven: the pull that closes the azimuth
  lag built during the roll arrives before the bank can make it horizontal (EW1 2.58 g v ~2.0 steady). RollEffNorm
  is the wrong lever: B30/B31 NOT approved (left proposed; rejecting is the maintainer's status). §7 #84 added.
- 03:07 Mechanism found in the R81 rows: the coordinating pull is sized off the TARGET bank (tBankE 51-60 deg
  ~1 s into the roll-in) while the aircraft is still at 12-30 deg, so the final bank's level-turn pull arrives early
  (g 1.70 at 44 deg v 1.39 level) and the nose climbs. Lever CoordPullFlownBank written + merged (c1aaa0d: pull sized
  off the bank flown, capped at the target; equal once banked), both builds + checks green, DLL snapshotted.
  B32 (4.5 deg/s track at corner) and B33 (6 deg steps, do-no-harm) approved with pass written before flight; flying.
- 03:14 B32/R84 and B33/R85 flew 90/90 each, FLAGGED on the usual session-start CLOCK stalls (rec 1-7,
  replicate 1, X27-excluded); Darkreach damage abort in each (rec 70 / rec 50). Runner stopped on its two-non-ok rule.
  Analysts on both.
- 03:19 B33/R85 analysed: CoordPullFlownBank FAIL on steps (L39), complete separation: up legs slower x1.08-1.23
  on all 10 lanes, down legs faster x0.79-0.96 with more azimuth overshoot (+0.03-0.12 deg). The target-bank pull on
  roll-in is a nose-up push the up steps use. Not shippable as written whatever B32 shows. Candidate v2: size off the
  bank flown only while world elevErr says the nose is at/above the target. Waiting on B32.
- 03:21 B32/R84 analysed: CoordPullFlownBank FAIL on the track too (L40). Control PASS. EW1 climb x0.98 (bar
  0.6); Darkreach x0.59 (provisional); COIN roll-in bank overshoot crosses the 5 deg reversal counter. My mechanism was
  half right: coordPull is weighted by yaw weakness (≈0 on four fast jets, 0.40 on EW1), and on EW1 the error-feedback
  pull replaces what the lever removes within ~0.5 s. Lever PARKED (default OFF; B33 also failed it). Roll-in climb
  stays a characterised §7 #84 item; no further guess-levers on it tonight. Planner asked to restock from the wider
  backlog.
- 03:32 Planner restocked from the wider backlog (B34-B36, no code). Approved and flying: B34 (v1.0.8 default
  on the oblique drift card, the most player-like card, last flown on v1.0.7) and B36 (inert on 12 deg steps at
  corner). B35 (IntegralStallGate A/B, never measured on fixed-wing) held until B34 shows whether the gate still acts
  with the feed-forward on. B30/B31 re-ranked 4/5, not approved.
- 03:41 B34/R86 and B36/R87 flew 90/90 each, FLAGGED on the session-start CLOCK stall again (rec 1-6,
  replicate 1). NOTE FOR THE MAINTAINER: since ~02:20 every batch flags this way (one ~540 ms frame at session start on
  the first lanes), so the runner's two-non-ok stop now fires on every pair. X27 already excludes replicate 1, so no
  scored data is affected; worth teaching --check to ignore replicate-1 clock stalls. Analysts on both.
- 03:47 B36/R87 analysed: FAIL as written, PROVISIONAL (L41). The default is inert on 12 deg steps on 9 of 10
  airframes (time to 2 deg x0.976-1.020, no stability cell past the print quantum). Darkreach down legs only (n 2 v 4):
  obDL12 x1.09 slower, overshoot +0.04 el / +0.11 az deg, one deeper overshoot, no cycle. First 12 deg baseline since
  R29 recorded. Darkreach is again the airframe where the feed-forward leaks (L33/L35/L41).
- 03:53 B34/R86 analysed: VOID as written (its exposure clause measured outP, which a steady rate cannot show),
  but scored as if exposed it is WOBBLE (L42): the v1.0.8 feed-forward enlarges the drift card's up-leg bank rocking
  (Fighter1 obUR 5.3 -> 7.8 deg, 0.2-0.5 Hz bank share 0.13 -> 0.57), down legs worse on CAS1/FastBomber1/SmallFighter1,
  4 of 4 separated. **v1.0.9 (fd80b18) puts PitchRateFeedForward back OFF** — my own flip from tonight, never released;
  the product rule is no wobble. Harness cfg reset to false. DLL snapshotted.
  Mechanism (code): rawUp projects the marker rate on the LIVE body-up, so a horizontal sweep reads ~omega*sin(bank)
  and bank rocking modulates the pull in phase with bank. FF v3 written + merged (13c61ff: project on a 1 s low-passed
  up-axis; OFF bit-identical). B37 (drift card, corrected exposure clause), B38 (track), B39 (steps) approved; flying.
  B35 (IntegralStallGate) still worth flying per the analyst (gate open 0.53-0.89 on obDL tails); not yet approved.
- 04:03 B37/R88 (v3, drift card) flew 90/90 but FLAGGED on a MID-RUN stall (rec 70-81, hitch up to 14.5 %,
  a scored replicate — the analyst drops those recs). B39/R89 (v3, steps) clean. B38 refused by preflight (16 lanes at
  3x; my copy error — B22 flew at 2x): re-registered as B40 at 2x, never flown under B38. B35 re-registered as B41 for
  the v1.0.9 law (its control required pitchFF=1). B40 + B41 approved and flying; analysts on B37 and B39.
- 04:08 B39/R89 analysed: v3 PASS on 6 deg steps (L43) — inert, like v2 (three az-overshoot cells exactly at
  the one-quantum floor, none past it). Step gate cleared; waiting on B37 (drift card) and B40 (track).
- 04:12 B40/R90 (v3 track, 2x) and B41/R91 (IntegralStallGate A/B, drift card) both flew clean. Analysts on
  B37, B40, B41. Maintainer came online ~04:10 and got the summary.
- 04:13 B37/R88 analysed: FF v3 FAIL on the drift card (L44, PROVISIONAL n): identical to v2 (x1.00/x1.00 v
  R86 arm B); Fighter1 obUR bank rocking 5.2 -> 8.1 deg, share 0.12 -> 0.64. My live-up-axis mechanism is REFUTED (that
  path was ~0.2 deg/s against the 2.5 deg/s fed forward). The feed-forward stays OFF in any form. Discriminator B42
  approved and flying (no new code): the drift card with PitchTrueIntegral on the arm — if cutting the standing up-leg
  lag by any means grows the rocking, the problem is the roll/azimuth loop near the cone, not the feed-forward.

## Resume after /clear (handoff, kept current)
State at the time of writing: shipped law = **v1.0.10** (PitchRateFeedForward OFF, IntegralStallGate OFF; v1.0.7 plus
default-OFF levers). Branch v0.96-harness, pushed. DLLs + what each is: `dll-history/INDEX.md`.
- Feed-forward: v2/v3 both FAIL on the drift card (L42/L44, bank rocking grows); B42 (PitchTrueIntegral on the drift
  card) discriminates "any lag cut wobbles" v "FF-specific" — read its verdict in queue.json / LAW-LEDGER.
- Parked: BelowSuppressClosureGate v3 (L34, maintainer trade-off), CoordPullFlownBank (L39/L40), yaw/pitch integrators,
  RollEffNorm (B30/B31 left proposed, not approved).
- Maintainer decisions pending: see the "Decisions for you" list in the 04:10 summary (gate trade-off, AoA clause (5),
  --check ignoring replicate-1 clock stalls, B30/B31 rejection).
- Every batch since ~02:20 flags a one-frame session-start stall on replicate 1; the runner then stops after two —
  re-run `harness/pipeline.ps1` and let the analyst confirm the flagged recs are replicate 1.
- To resume the overnight loop in a fresh session: `/loop pipeline tick: follow pipeline/README.md → Dispatcher tick,
  under the overnight delegation in pipeline/OVERNIGHT.md (stop at 07:00 local 2026-12-22)`.
- Analyst prompts must carry the queue.json blob-from-HEAD rule and "never open a doc for writing before its content
  is ready" (LAW-LEDGER.md was truncated to 0 bytes once tonight).
- 04:16 B40/R90 analysed: v3 keeps v2's banked-track lag removal (L45; tail body-vertical 0.71-1.46 -> ~0 on
  8/8, azErr x0.16-0.28) and enters Darkreach's turn more gently (-0.16 v v2's -0.40 deg); FAIL as written on one cell
  (EW1 sd(outP) x1.153, under half a print step, on arm A's own 2 Hz line). Not shipped: the drift card (L44) decides.
  Waiting on B41 analysis and B42.
- 04:19 B41/R91 analysed: IntegralStallGate (SHIPPED ON since before tonight) = HARM as pre-registered (L46,
  §7 #85). It cuts the down-leg error x0.79-0.95 but winds up a push it carries into the up leg (_iPitch +0.03..+0.06
  at up-leg start): reversal overshoot grows on 7 keys (CAS1 obDL 0.63 -> 2.15 deg), and it is ~half of the drift
  card's up-leg bank rocking (Fighter1 obUR 2.9 -> 5.1 deg). It only binds on this card. Not flipped by me: it is a
  pre-tonight shipped feature, so turning it off is put to the maintainer (online). L42/L44 were measured on top of it.
- 04:22 MAINTAINER DECISION (online): IntegralStallGate OFF. **v1.0.10 (a2d23d5)** flips its default OFF;
  CHANGELOG/ARCH/version synced, both builds + checks green, pushed, DLL snapshotted, harness cfg set false.
  B42/R92 (PitchTrueIntegral discriminator) flew clean — analyst told its arms carried the gate (confound).
  B43 (FF v3 on the drift card, gate OFF in both arms; card e9v3-pitch-ff-dw-ng) approved and flying.
- NEXT SESSION (after /clear), maintainer plan: implement `pipeline/IMPROVEMENTS.md` items 1-5 in order (shared
  clause scorer with a selftest that reproduces R76/R86/R88/R91 verdicts, the six-card battery generator, law-term CSV
  columns, --check ignoring replicate-1 stalls, atomic queue/doc writes). Also finish whatever B42/B43 left: any queue
  row `done`/`flagged` with no verdict gets an analyst first.
- 04:28 B42/R92 analysed: INCONCLUSIVE (L47, OPEN). PitchTrueIntegral cut the up-leg lag only x0.72-0.78 with
  the stall gate on in both arms; Fighter1 rocking grew to 8.1 deg (same as the FF), Multirole1 barely. Confounded by
  the gate (now OFF in v1.0.10). Re-fly with the gate off after B43, with the FF-specific cut clause re-registered.
- 04:28 B43 flown (see queue.json for run/status); NOT yet analysed — the next session analyses it first.
  Loop stopped here for the maintainer's /clear.
- 2026-12-22 day session (unattended, maintainer away ~2 h): B43/R93 analysed by the pipeline-analyst (924230d, L48):
  CONTROL MISSED as written (the R59 reference carried the stall gate; like-for-like v R91 arm A 40/40). Scored as if
  the control held it FAILS, and the up-leg rocking is the feed-forward's (Fighter1 obUR 3.2 -> 7.0 deg with the gate
  off). IMPROVEMENTS.md items 1-5 implemented and committed; the status table is at the top of that file. v1.0.11 =
  4 recorder columns, law unchanged. Nothing approved, nothing flown, game not launched. Proposed rows still B30/B31/B35.

# Day delegation — 2026-12-22 (from ~05:20 local, until the maintainer returns)

The maintainer, in chat: "restart the pipeline and keep testing, not in a position to fly myself so keep running
tests, experiments, improvements etc". Same Allowed / Never lists as the overnight window above, with one change from
README's ship gate: **a default flips only on a full `harness/battery.py` PASS**, never on one or two cards. Rows
approved here carry `approvedBy: "Claude, day delegation 2026-12-22"`. B30/B31 (RollEffNorm) stay parked for the
maintainer; B35 is moot (its question was answered by B41/L46 and the gate is OFF since v1.0.10).

## Day log
- B44 approved: PitchTrueIntegral on the drift card with the stall gate off (card e13-pti-dw-ng). Re-asks B42 on the
  like-for-like law; also the first flight of v1.0.11's recorder columns (IMPROVEMENTS #3 confirm).
- qedit fix: its staged blob skipped the autocrlf clean filter (`hash-object --path`), so every edit staged a
  whole-file CRLF rewrite; selftest now runs under core.autocrlf=true and fails without the fix. Lock retries
  Windows PermissionError on create/remove (one flake in ~27 runs).
- B44/R94 flew, flagged: CLOCK on replicate 2 (recs 11-20, hitch 15%, worst 153 ms, speed 2.967 v 3); replicates 3-9
  clean, replicate 1 INFO. Clock-flag survey R80-R94: replicate-1 stalls on 6 batches, scored-replicate stalls only
  on R88 (reps 7-9) and R94 (rep 2). R94's rep 2 coincided with the dispatcher compiling test-arm-schedule.py's C#
  probe and a planner querying captures.db: **probably self-inflicted load. Rule from here: no dotnet builds, test
  suites or db scans by the dispatcher while a batch is flying.** Analyst scoring R94 with those recs dropped.
- test-arm-schedule.py fixed (c05f7fa): its lever regex missed '(A/B lever; ...)' markers; now 10 levers / 10 sites.
- B44/R94 analysed (L49): INCONCLUSIVE/PROVISIONAL — PitchTrueIntegral rocks Fighter1 obUR as hard as the FF
  (2.65 -> 7.19 deg) on a far smaller lag cut; the cycle is in the roll loop (~0.53 Hz outR/azErr). Neither lever ships.
- B45/R95 (L51): steady-turn lag is the error term alone (coordPull ~0, yawAssistW ~0 in steady turns); roll-in
  climb is pull-driven (EW1, Darkreach). B46/R96 (L52): the coordinating pull brakes the 28 deg down-diagonal pushover
  on all 5 slow lanes + EW1. B47/R97 (L50): AoaSchedFloorRelative NO-GAIN/PROVISIONAL; A/A null 0/108 cells.
- Tools: --digest prints the v1.0.11 columns (e0d5aae); clauses.py --ref accepts armless runs (e2172fe).
- **v1.0.12 (4481a82): lever CoordPullLiftSide, default OFF** (no pull with the target below the wing plane; #82/#84).
  Both builds + arch + test-arm-schedule/f1-menu/card-owns green; DLL snapshotted. Planner writing its row + cards.
- 06:1x-07:10 paused: account usage limit hit mid-planner; resumed 07:10.
- 07:20 maintainer back; **day delegation ends**, no more flights. **B48 flew: R98, 180/180 captures, `flagged`
  (9 clock flags), NOT analysed** — the next session spawns the analyst on it first (check whether the flags are
  replicate 1 only). **B49 was stopped mid-flight** at the maintainer's request and reset to `approved` (no run
  recorded; the public DLL was restored to the install). B50 (PitchTurnFeedForward) is proposed, NOT approved; its
  lever + three cards are drafted, not applied, in `plans/b50-pitch-turn-ff-patch.py` (git-ignored; run from the repo
  root with the runner idle, then build both, check-architecture, test-arm-schedule, check-card, scorecard
  --selftest). B30/B31 parked, B35 moot: maintainer's call.

# Renewed delegation — 2026-12-22 from ~11:20 local

The maintainer, in chat after hand-flying: "you can keep approving tests". No end time was given. The Allowed / Never
lists above apply, except that nothing is pushed unless asked. A default flips only on a full `harness/battery.py` PASS.
Rows approved here carry `approvedBy: "Claude, renewed delegation 2026-12-22"`.

## Log
- R100, hand-flown by the maintainer (`Fighter1`, v1.0.12; archived in `debugtests/archive/R100-20261222-hand`, not
  indexed): down-diagonal changes feel "completely anemic", with a spot where the law is "completely fighting itself";
  PitchRateFeedForward ON is nicer on a moving target but overshoots a little and does not help down-right; no wobble at
  380 m/s. Rows agree: in recording 01 (shipped law, target below, off > 6 deg, marker still) 34 of 45 s close by less
  than 2 deg in the next second, at median push +0.22 v coordinating pull 0.20, net stick +0.02, 1 g, bank 39 deg.
- B50 lever merged (v1.0.13, b46ca79, default OFF) and approved; B30/B31/B35 rejected (maintainer agreed). Watch in B50:
  the term pulls whenever banked, so it can deepen the down-diagonal stall. Its drift-card down-leg HARM clause covers it.
- An independent review of the whole approach is running (read-only).
- **CURRENT STATE, handoff (2026-12-22 12:36 local).** The maintainer: "have at it and go undisturbed by my inputs until
  you find a good solid state"; merging into the local branch `v0.96-harness` confirmed, no push. Goal: `Control/LiftVectorLaw`
  (#82, default OFF), one lift vector for roll and pitch.
  - B51/R103 (first flight, build af71aee): removes the down-diagonal stall, FAILS on up legs and rocking (`LAW-LEDGER.md` L56).
  - Build f701076 carries the fixes. B53 (same three cards) then B52 (the maintainer's replayed hand moves) are approved and
    launched with `pwsh -NoProfile -File harness/pipeline.ps1`. Rules are on the rows; do not edit them after flight.
  - Score with `python debugtests/stall.py <RUN> --card <card>`: stall/T2 table, then the FEEL table (all legs, rocking on
    unfolded bank). While a batch flies: one light process only, no builds, no `captures.db` scans (R103's 30 CLOCK flags
    fell while parallel sims were running).
  - After a PASS: fly a wide-step card (60-150 deg azimuth, slightly low; no card covers it, and the sim found a dead zone and a
    loss of control there, both fixed), then the maintainer's blind comparison: eight 60 s trials, order shuffled and sealed,
    each rated for response, "fighting itself", wobble and unwanted roll before unsealing.
  - Offline sim (scratch, not in the repo): `%TEMP%/claude/s/892541389838/scratchpad/{plant,lift}`; `lift/lv.py` is the port, the
    flown build = `RN=2.5,RD=.3,CV=.7,PB=0,PT=1,IZ=1,UC=1,XE=1.5,XO=2,PR=1,FS=1`; `lift/grid2.py` = 581 cases, `lift/w2.py` = wide steps.
    Use it to reject, never to pass.
- **B53/R104 = KILL, B52/R105 = ITERATE (`LAW-LEDGER.md` L57).** `LiftVectorLaw` is stopped until the maintainer decides. Nothing is
  approved or flying. `cards/e17-lift-wide.json` is ready and unflown; `hand-down` needs more height for arm B.
- **Maintainer, 2026-12-22 after L57: "I want you to keep running this pipeline ad nauseum"; offers to hand-fly an
  intermediate step; asked for a notification when done.** So a KILL ends that BUILD, not the work: fix, new row, fly again.
  Row rules stay pre-registered and unedited after flight; default OFF, no push and no release are unchanged.
- Causes behind L57, reproduced offline (scratch `lift/dw.py`, `lift/tt.py`): (1) the `sideways` entry to rolled-over mode has
  no minimum error, so a 1-2 deg miss flips it; (2) `Darkreach` in the 4.5 deg/s turn is alpha-limited and spends its lift climbing
  back to the marker, so it banks 35-45 deg where the shipped law banks 60.
- **CURRENT STATE, handoff (2026-12-22 13:26 local), supersedes the ones above.** B54 (drone cards + `e17-lift-wide`) then B55
  (`hand-down;hand-down2;hand-track`) are flying on the third `LiftVectorLaw` build (merged at bca8f37). The runner is a background task of
  the session that launched it. The maintainer waits for a PushNotification saying the game is free, then hand-flies `LiftVectorLaw` off/on
  in F1 (public build with the lever is installed; the runner puts it back after the batch).
  Next: `stall.py <RUN> --card <card>` per card; judge by the rows' own rules (`osc` and the new `swngs` column); record in `LAW-LEDGER.md`,
  the batch index and the queue; fix and fly again. Open: `Darkreach` turn lag only partly fixed in the sim (9.7 to 8.0 deg, shipped 6.9).
  If the session was cleared, resume with: "read the last entry of pipeline/OVERNIGHT.md and carry on with the pipeline".
- **CURRENT STATE, handoff (2026-12-22 13:56 local), supersedes the ones above.** B54/R106 and B55/R107 = ITERATE (`LAW-LEDGER.md` L58).
  Fourth build (d6eb41c) merged; its public DLL is installed so the maintainer can hand-fly `LiftVectorLaw` first. B56 + B57 (same cards) are
  approved and wait for the game to be free: launch `pwsh -NoProfile -File harness/pipeline.ps1` once the maintainer has flown, or if the game stays unused.
  Offline lesson: the sim only reproduces the flown rocking with about 100 ms of extra stick lag (scratch `lift/rob.py`, `lift/rob2.py`); judge every
  change there first. `lift/parity.py` checks the C# against the port. Flown spec = B1 spec + `LU=2,LD=1,KS=.3,EF=.5,RS=1.4,CB=.3,TF=1`.
- **CURRENT STATE, handoff (2026-12-22 14:47 local), supersedes the ones above.** Maintainer hand-flew the fourth build (R108); B56/R109 = ITERATE (one leg),
  B57/R110 = KILL of that build (`LAW-LEDGER.md` L59). Fifth build (d3d8e5f) merged, its public DLL installed; B58 (`hand-steep` + the hand cards) and B59 (e17 cards) are flying.
  Next: `stall.py <RUN> --card <card>` per card, judge by the rows' rules, ledger L60, notify the maintainer. The simulator now lives in `debugtests/sim/`; run `moves.py` before any law change.
  Free-look fix (NO 0.35 cursor re-lock, commit 0215cf9) is separate from the law and needs one check in the game: hold RMB in 3rd person and look around.
- **CURRENT STATE, handoff (2026-12-22 15:23 local), supersedes the ones above.** B58/R111 = KILL of the fifth build by its per-leg rule, B59/R112 = ITERATE (`LAW-LEDGER.md` L60). Nothing is approved or flying.
  The fifth build's public DLL (d3d8e5f) is installed and waits for the maintainer's hand flight. Open fault: wild wide sweeps with the marker passing behind the aircraft, on the fighters; no offline candidate beat the build.
  Next law change needs R111 `hand-steep` rows (or a new recording), not the simulator. A new row may judge replayed moves by per-flight totals (rocking seconds, reversals of 15 deg, mean error), registered before it flies.
