# `captures.db` — the flight-capture index, for an agent who has never seen this repo

`debugtests/captures.db` is a SQLite index over every recorder CSV the mod has ever written
(**3098 captures / 13326 segments / ~2.61M recorder rows / 34 non-NULL run tags as of R43,
2026-08-02** — the older "2576 / 11015 / ~2.12M as of R40" and "1604 / 7081 / ~954k as of R32" figures
are retired; re-derive with `--stats` rather than trusting any number written here). It exists so a
question spanning
batches — *"does this effect hold in R28, R29 AND R30?"* — is one `GROUP BY`, not three tool runs
stitched into prose.

It is gitignored, 13 GB, and **not rebuildable**: 3,351 of its 25,969 captures have no CSV in `archive/` any more (3,327 of them only in
`NuclearOptionBackup/`, 24 nowhere). Never delete it. `--rebuild` is safe: it re-reads the CSVs it
finds and keeps every other capture, but it takes hours and drops the raw `rows` of what it re-reads (`--with-rows` brings them back).

```bash
python debugtests/index-captures.py "<game>/BepInEx"   # build / refresh (idempotent, ~0.3 s warm)
python debugtests/index-captures.py --stats            # WHAT IS IN HERE — run this first
python debugtests/index-captures.py --check R29        # is that batch complete and intact?
python debugtests/index-captures.py --query "SELECT …" # read-only by default
```

<!-- DB-INDEX:BEGIN -->
## Index — read a slice, not the file

**This file is ~46 KB (~11k tokens). Do not read it whole to write one query.** Find your row, read
that section (`Read` with `offset`/`limit`, or grep the heading).

| you want | section | line |
|---|---|---|
| the two rules that stop wrong answers | [The two rules](#the-two-rules) | 51 |
| just run something | [the three built-in commands](#start-here-the-three-built-in-commands) | 68 |
| **what a run tag flew, where its findings went** | [The batch index](#the-batch-index--what-each-run-tag-flew-and-where-its-conclusions-live) | 95 |
| where a new analysis should land | [The doc convention](#the-doc-convention--batch-analyses-update-standing-docs) | 141 |
| **column reference** — one row per CSV | [`captures`](#captures--one-row-per-csv-86-columns-today-the-sc_entry_ov_-ones-are-dynamic) | 166 |
| column reference — one row per segment | [`segments`](#segments--one-row-per-capture-segment-62-columns-12-fixed--50-dynamic-metrics) | 217 |
| raw recorder rows (opt-in) | [`rows`](#rows--raw-recorder-rows-opt-in) | 244 |
| the card grid tables | [`cards`, `card_airframes`](#cards-card_airframes--the-card-grid-opt-in) | 252 |
| **which metric is valid for which segment** | [The metric × segment-type matrix](#the-metric--segment-type-matrix) | 263 |
| why my query returned NULL | [The three NULL idioms](#the-three-null-idioms) | 319 |
| why a small effect is not real | [The resolution floor](#the-resolution-floor--the-trap-that-survives-every-null-check) | 375 |
| which `sc_` column to join on | [The six `sc_` twins](#the-six-sc_-twins--which-one-to-join-on) | 426 |
| **a worked query to copy** | [Cookbook](#cookbook) | 446 |
| `--query` semantics | [`--query` behaviour](#--query-behaviour) | 606 |
| everything that bit someone once | [Gotchas, condensed](#gotchas-condensed) | 634 |
| **a dead column that still reads like signal** | gotcha 20 (`targetBank`), 22 (`outR`/`outP`) | 774 |
| **can this corpus measure a frequency at all?** | gotcha 21 (16 Hz, Nyquist 8, the lag comb) | 803 |
| does the nose ever move AWAY (backlog #33) | gotcha 23 (`retreatDeg` + `monotonicityIndex`) | 855 |
| why a leg is not independent of the last one | gotcha 24 (`pEffEntry`, never pool across tags) | 871 |

> **Every trap in this schema returns a plausible number instead of an error.** If you are about to
> write SQL, read *The two rules* and the matrix row for your metric first — that is ~60 lines, and
> it is the difference between a result and a retraction.

<!-- DB-INDEX:END -->

## The two rules

1. **Every metric in here comes from `scorecard.py`.** `index-captures.py` imports it and stores what
   `score_run()` returns. Nothing is re-derived — not a metric, not the RAILED threshold, not the
   tag→type rule. If a metric changes there, re-index and the database follows. Do **not** "fix" a
   number with SQL; fix it in `scorecard.py`.
2. **Metrics are SPARSE by segment type, and columns are DYNAMIC.** A corpus-wide `avg(metric)`
   silently averages whatever handful of rows happen to have it. See
   [the matrix](#the-metric--segment-type-matrix) and [the NULL idioms](#the-three-null-idioms) —
   both traps return a plausible number rather than an error.
3. **A non-NULL pointing metric can still be float grain.** `off` resolves no finer than 0.0198°, and
   `terminalOffDeg` is anchored at the segment END so it means different things on an 8 s and a 30 s
   leg. Both produce a confident four-decimal number that orders nothing —
   [the resolution floor](#the-resolution-floor--the-trap-that-survives-every-null-check).

---

## Start here: the three built-in commands

| Command | Answers |
|---|---|
| `--stats` | Totals, one row per batch (mod version, captures, airframes, cards, aborts, `n_cols` era, whether raw rows are materialized), an `n_cols` histogram, per-airframe counts, parse-warning count. |
| `--check [RUNTAG]` | Is a batch what you think it is: per-(airframe) capture counts with an **outlier flag**, `rec`-number gaps, aborted captures **with their stop reasons**, parse warnings, unknown segment tags. With no RUNTAG it scans every batch and prints only flagged lanes. |
| `--diff RUNA RUNB [--metric M] [--tag T]` | Per `(airframe, card, tag)`: `mean ± stdev%` in both runs and the ratio B/A. Railed and `arm` segments excluded. This is the question the index was built for. |

`--check` exists because a dead lane is invisible in every aggregate view. Real example — R29 flew ten
lanes; nine flew 48 captures each and one did not:

```
=== R29 ===  captures 441  airframes 10  cards 6  aborted 1  rec 1..441  v0.93.0  2026-07-30 20:00
airframe       caps  cells  min/cell  max/cell  firstRec  lastRec  abort  flag
-------------  ----  -----  --------  --------  --------  -------  -----  --------------------------------
Darkreach      9     6      1         2         10        90       1      ** 9 vs median 48 (19%)  ** STOPPED EARLY: last rec 90 of 441
CAS1           48    6      8         8         6         438      0
…
  aborted captures:
Darkreach  oblique-2-c  90   abort: aircraft gone
```

Any query that groups R29 by airframe will happily report a `Darkreach` mean over 30 segments
next to nine 192-segment lanes. Run `--check` before trusting a batch.

---

## The batch index — what each run tag flew, and where its conclusions live

**There are no per-batch findings documents any more.** They were consolidated 2026-08-02 (see
[the doc convention](#the-doc-convention--batch-analyses-update-standing-docs) below); the
conclusions live in the standing docs, and the raw evidence lives in `captures.db` plus
`debugtests/archive/`. This table is how a citation of the form `R39-rotor 1d` or
`R28-FINDINGS.md §3.2` — of which ~60 survive in `.cs` / `.py` / `cards/*.json` comments — still
resolves.

**Read a batch citation as "the finding, in the standing doc named here".** The letters/numbers in
those citations (`H7`, `§5a`, `1d`, `F2`) were document-local and are gone; the finding is not.

| run tag | mod | what flew | where its conclusions live now |
|---|---|---|---|
| **R21** | v0.83 | `fixedwing-v2`, sustained `turn360`, 10 replicates | `LAW-LEDGER.md` **S1–S3** (bank clamp is a bystander; `lateralHold` rails the bank pipeline; `_iPitch` dead outside the fine cone), **X8** (the clamp is NOT what holds the 9.4° lag), **L7** (`predFloor` binds 100%) |
| **R22–R25** | v0.87–0.89 | Gates A–D, the instrument-validation ladder | `LAW-LEDGER.md` **§1.1 I1–I3** (now carrying the gate evidence inline), **X3** (aoaTrim theory disproved), **X4** (the retracted `ctrlReset` claim), **X11** (#23 "harmless" retired) |
| **R26 / R27** | v0.90–0.92 | first drone batches | `LAW-LEDGER.md` **I4** (#29/#30/#37 instrument defects), **X7** (`aoaLimiterActivePct` is non-zero at corpus scale) |
| **R28** | v0.93 | `oblique-12-*`, 8 airframes, 384 caps | `LAW-LEDGER.md` **D1, D10, I6, I7, L10, X10, X13, X14**. The down-step penalty's first measurement. Cited by `cards/oblique-12-fwd.json` / `-rev.json` as "F1" |
| **R29** | v0.93 | `oblique-*`, 10 airframes, 441 caps | `LAW-LEDGER.md` **D1, D5, G1–G7, L1, L9, L11, X13, X15, O2** |
| **R30** | v0.94 | `oblique-12-fwd`/`-rev` crossed design, 48 caps | `LAW-LEDGER.md` **D2, D3, D4, L8, X10** — direction, not position; the crossed control |
| **R31** | v0.94 | `BelowAlignSuppress` sweep, 2 cards, 96 caps | `LAW-LEDGER.md` **D8–D12, I5, X12**, and the **BATCH SUSPECT** block at the head of the ledger (multi-card ABBA confound) |
| **R32** | v0.95 | `darkreach-05`, 63 caps, 18 departures | `LAW-LEDGER.md` **K1–K5, P1–P3, L3–L5, X1, X2, X17, X18**; `LAW-CHARACTERIZATION.md` §7 **#45**, **#23**; `GENERALITY-REVIEW.md` finding 18 |
| **R33** | v0.96.0 | `oblique-6-c`, 10 airframes, 77 caps | `LAW-LEDGER.md` **G2, G4, K6, L6, O4**; gotcha 12 below (the `gJitterG` r = 0.886 figure) |
| **R35** | v0.96.2 | `oblique-6-dwell` + `alpha-steps`, 186 caps | `LAW-LEDGER.md` **I8** (float-grain distance law); the corrected `alpha-steps` figure is in `LAW-WEAKNESS-MAP.md` W4 |
| **R36** | v0.97.1 | `oblique-6-dwell` ×2 launches, 64 caps (32 usable) | `LAW-LEDGER.md` **I8, I9** — the distance law without the airframe confound, and `fixedWindowOffDeg` as the metric `terminalOffDeg` was pretending to be |
| **R37** | v0.97.2 | `oblique-6-dwell`, 125 caps, the clean batch | `LAW-LEDGER.md` **I9, I10** — the placement kill fixed 109/109; the ranking reproduces at ρ +1.000; 74% of legs at the resolution floor |
| **R39** | v0.98.1 | five cards, 411 caps — the big batch | See the R39 sub-rows below. Six analyses (`A`–`F`) plus rotor and STOL |
| R39 · `A` ranking | | `oblique-6-dwell` throttle contrast | `LAW-LEDGER.md` **G8** — the airframe spread survives at matched speed |
| R39 · `B` card validity | | same, criterion B/D | `LAW-LEDGER.md` **X19** (`oblique-6-dwell` retired as a ranking instrument), **X20** (thrust-to-weight attribution refuted); `LAW-WEAKNESS-MAP.md` W1 |
| R39 · `C` settle mode | | Darkreach azimuth mode | `LAW-LEDGER.md` **K7** (V-dependent, Darkreach-only, f ∝ V^0.305), **X21** (the wobble detector measured entry transients) |
| R39 · `D` sustained A/B | | `e3-marker-ff`, `e2-rel-turn-lead`, 121 caps | `LAW-LEDGER.md` **D13** (the first above-floor steady-state pointing measurement), **A1** (`MarkerRateFeedForward`), **X22** (`RelativeTurnLead` spent); `GENERALITY-REVIEW.md` finding 16 |
| R39 · `E` alpha | | `alpha-sweep`, 61 caps | `LAW-LEDGER.md` **X23** (the card cannot reach the alpha regime), **N1** (the AoA guard's 40% onset spread from two absolute constants); `cards/ALPHA-CARD-REDESIGN.md` |
| R39 · `F` Darkreach damage | | ledger #51, third reproduction | `LAW-CHARACTERIZATION.md` §7 **#51**; `LAW-LEDGER.md` **X24** (`dmgFrac` structurally zero; `0.114` is subtree size, not four events) |
| R39 · rotor | | `rotor-hover` + `rotor-bob`, 48 caps | **Superseded by R41** for the shipped law. `LAW-LEDGER.md` **H1** (the v0.58 branch never executed), **H2** (the hover bistability). Cited from `scorecard.py` (13×), `check-card.py`, `ChaseController.cs`, `Recording.cs`, `ScenarioPlayer.cs`, `cards/rotor-*.json` |
| R39 · STOL | | `stol-steps` + `stol-sweep`, 53 caps | `LAW-LEDGER.md` **X25** — the card declared 90 m/s and flew 340–381; it is a second high-q dataset, not STOL data |
| **R40** | v0.99.1 | `alpha-pullup`, `place-noop`, `place-deflect`, 109 caps | `LAW-LEDGER.md` **N2** (the law never backs off — commanding into the ceiling on 100% of gate-biting samples), **X26** (the #51 phenomenon did not reproduce; 32 clean placements) |
| **R40** · metric repair | v0.99.1 | corpus-wide re-score, no flying | The **two corpus-wide invalidations** at the head of `LAW-LEDGER.md`, and the metric definitions in this file. Cited from `ScenarioPlayer.cs` |
| **R41** | v1.0.0 | seven fixed-wing cards + three rotor, 451 caps | `LAW-LEDGER.md` **A1** (feed-forward off the rail), **A2** (the `e1*` nulls), **H3–H5** (rotorcraft), **I11** (the ring geometry), **X27** (replicate 1 is a different flight condition). Cited from `compare-runs.py` |
| **R42** | v1.0.1 | the **rotor re-fly**: `rotor-hover` + `rotor-bistab` + `rotor-transition`, 3 rotorcraft, 14 lanes, 56 caps — R41's three rotor cards at the **shipped** `HeliForwardSpeed`/`HeliHoverSpeed` 60/20 instead of the stale v0.43 150/40 | `LAW-LEDGER.md` **H6** (`AttackHelo1` converges — R41's divergence was the config), **H7** (the blend-band standing residual, the first above-floor rotorcraft pointing measurement), **H2**/**H4**/**H5** amended, **L15** (candidate mechanism), **X29** (the divergence retracted), **X30** (`tiltFrac` runs backwards — O12 answered, and it corrects H3), **X31** (the `heliBlend` 0.455 arithmetic), **O13**/**O14** (new); `GENERALITY-REVIEW.md` finding 6 (consequence withdrawn, structure stands); `LAW-CHARACTERIZATION.md` §7 Tier 1(f), Tier 2, Tier 3 and the rotorcraft re-fly list. **R41 vs R42 is a clean one-knob intervention on an identical card/roster — but only on `AttackHelo1` above 20 m/s and `QuadVTOL1`'s `rotor-transition`; everywhere else both configs clamp `speedRamp` to 1.0 and the two batches are the same expression.** **RE-ANALYSED 2026-08-02 against the decompile, no new flying:** H7's mechanism is now closed-form (the game's `yawWeathervane` above 40 m/s, 5/5 tags) and **L15's "both channels de-rated" is RETRACTED** — `yawWeakFade` is bypassed on every rotorcraft row; O13 resolved (`GetAngleLimits()` innocent, the tiltwing branch is missing the `1f −`, hover reference 0.18) and X30's "monotone fall" corrected to a spawn transient. New homes: `LAW-WEAKNESS-MAP.md` **W9** (the leaky integrator) and **R24** (do-not-re-propose), `GENERALITY-REVIEW.md` findings **3** and **6**, `LAW-CHARACTERIZATION.md` §7 rotorcraft (a)/(d). |
| **R43** | v1.0.3 | `hs-hold`, the **250–400 m/s hole** — 15 captures, **12 valid** (`Fighter1`/`Multirole1`/`SmallFighter1` × 4); `FastBomber1` killed at placement on 3/3 and retired | `LAW-LEDGER.md` **O11** (narrowed, still OPEN — the prescribed high-q test was flown and came back clean: 48 settled tails at 407–505 m/s / q 71.6–112.3 kPa, `outR` sd 0.0007–0.0045 against a 0.05 threshold, `wobbleEpisodesOutR` 0 on 48/48; what is left is the human-on-the-mouse condition a card cannot script), **X32** (`DroneAltDeckM` sets SPAWN altitude only — placement teleports every lane to the card's `startAlt`, so the card's declared 2500/5500 m q-contrast factor never existed); `GENERALITY-REVIEW.md` finding 5 (structural violation stands; the q-scaling it predicts is CONFIRMED in direction — Spearman(q, `outR` sd) +0.891 within `Multirole1` — at ~1/1000 of limit-cycle amplitude); `LAW-CHARACTERIZATION.md` §7 Tier 1 **(g)** and **(h)**; `cards/hs-hold.json` note + `cards/README.md` (card VALID but it **accelerates** — 341/352 m/s entry, 428/506/438 m/s by 90 s — and its q factor is confounded with airframe). Gotcha 16 below |
| **R44** · control + q | v1.0.3 | `oblique-6-c` **80 caps / 10 lanes × 8 replicates** (the repeat-card control, 4th flight: R29→R33→R41→R44) and the `q-hi-300` / `q-lo-300` pair, **20 caps each**, 4 lanes × 5 replicates, identical geometry at 2500 m vs 8000 m | `LAW-LEDGER.md` **G9** (extended to v1.0.3 — the harness has not moved: Spearman +1.000 on the 10-airframe ranking, max per-airframe `rmsPointingErrorDeg` drift **0.56%**, mean 0.00%), **X34** (the q pair achieved a clean 1.44–1.52× q lever and the roll constants' predicted q-dependence did NOT appear — the card's own REFUTED criterion, and R43's `outR` sd evidence retracted as a quantisation artifact); `GENERALITY-REVIEW.md` finding 5 (consequence withdrawn, structure stands); gotcha 18 below; `cards/q-hi-300.json` / `-lo-300.json` notes |
| **R44** · rotor | v1.0.3 | the rotorcraft half — `rotor-tilt-hold` **10/10** + `rotor-tilt-hold-lo` **10/10** (`QuadVTOL1`, the O13 pre-fix baseline pair) and `rotor-weathervane-35` **10/10** + `rotor-weathervane-60` **2 captures, 0 scored segments** (`AttackHelo1`/`UtilityHelo1`, the H7 tie-breaker; the game was closed before the 60 arm left its `arm` window) | `LAW-LEDGER.md` **O13** — the pre-fix baseline is RECORDED and the fix is UNBLOCKED: `heliBlend` **1.0000 ± 0.0000** (n=10, thr 1.00, 150–153 m/s) vs **0.1820 ± 0.0002** (n=10, thr 0.25, 67–72 m/s), i.e. the `≥ 0.8` criterion confirmed *at saturation*, and both ends of the game's `Lerp(0.18, 1, tiltAtSpeed)` measured from flight for the first time; **H7** — the residual reproduces on a second card (0.000/0.010° below 40 m/s vs 1.356/1.728/1.482° at 40.7–41.2 m/s, CV 0.6–1.2%, n=5) and **`heliBlend` is eliminated as the selector** (flat 0.655–0.749 while `\|off\|` moves 0.012 → 2.112 across the 40 m/s crossing), **but the discriminating 60 m/s arm is UNFLOWN and the card's own ">= 10–30° at 60 m/s" prediction is WITHDRAWN as stated — `beta` is an equilibrium, not an input**; **O14(c) CLOSED** (the v1.0.1 `arm=NULL` warm-up verified on 4/4 lanes). `GENERALITY-REVIEW.md` finding **19** (the tiltwing blend is throttle-latched — survives the O13 fix). `LAW-CHARACTERIZATION.md` §7 rotorcraft **(a)** DONE / **(d)** still open with a re-fly spec (re-cut both throttle pins from R44's observed `spd`: 0.45 put `AttackHelo1` at **41 m/s**, above its own control threshold, and `UtilityHelo1` at **90–120 m/s**). Card notes updated on all four. Gotcha 17 above |
| **R44** | v1.0.3 | 229 captures, 14 cards, 13 airframes — including the **7-rung placement-speed ladder** (`place-440`, `-420`, `-400`, `-390`, `-375`, `-300` and the `place-440-noteleport` isolator), 77 of those captures, 27 aborted | `LAW-LEDGER.md` **X33** (the R43 "above ~400 m/s kills it" premise is REFUTED — 440 m/s is clean 10/10 with `DroneAltDeckM: 0`, 300 m/s is fatal 3/3 with the deck on) and **I12** (what actually predicts the kill: a **non-zero anchor placement on a variable-geometry airframe**, 31/31 vs 0/32, Fisher p = 4.1e-5 on the speed-and-deck-matched control); `LAW-CHARACTERIZATION.md` §7 Tier 1 **(i)** (the pre-spawn refusal / spawn-at-`startAlt` fix and its confirmation card); all seven `cards/place-*.json` notes. Gotcha 18 below |
| **R46** · control, first on NO 0.35.3 | v1.0.7 | `oblique-6-c` **80/80 caps**, 10 lanes × 8, flown UNATTENDED by `harness/autorun.ps1` (the first full autorun; R45 was an interrupted precursor, archived `R45-partial-20261221`, not indexed) | **Not a valid rebaseline yet** — `--diff R44 R46` (`terminalOffDeg`): 7 airframes within ~±20% (the 1–3% band is not met; Unity 6 + the v1.0.6 canard removal confound it), `Fighter1` ~2.3× (0.13→0.31°), and **`EW1` / `FastBomber1` DEPART on every replicate after the first** (aoaPeak 63–179°, terminal off up to 105°) while replicate 1 is clean. The first recorded row of a bad replicate already reads aoa 52° / off 48° after `snapBackM` ≈ 7.9 km with a clean entry audit: velocity and attitude disagree right after the **between-replicate re-placement**. R45-partial shows the same signature. **OPEN, two candidates, neither ledgered:** (a) NO 0.35's new **physics LOD** — uncrewed aircraft now spawn merged (`simplePhysics`) and `Aircraft.CheckRadarAlt` flips them complex <15 km / simple >22 km from the CAMERA under 2 g; 0.34.1 kept every local aircraft complex — and autorun's camera rides the host's unflown `-autoHost` jet, so it drifts off the ring (a confound new in R46, not only in 0.35); (b) a 0.35 change under `MoveAssembly` ("Fixed cases of asymmetric physics structure in aircraft"). Instrumented from v1.0.7: `[drone] physics ->` log lines + `entry_simple`/`entry_camM`; card `diag-physlod` separates lane from airframe. **R44 is retired as the 1–3% reference** — 0.35's physics changes alone break it; the new control is two 0.35 runs agreeing, once the departures are explained |
| **R47** · physics-LOD diagnostic | v1.0.7 | `oblique-6-c` 80 + `diag-physlod` 12 = **92/92 caps**, autorun, first with the `[drone] physics ->` log and `entry_simple`/`entry_camM` | **Candidate (a) of R46 CONFIRMED as the mechanism, (b) not needed.** Every drone spawns SIMPLE and flips complex ~0.2 s later inside 15 km; lanes 8–10 spawned 16–17 km out (camera already drifting with the host's unflown jet) and never went complex; every other lane went SIMPLE at 22.0 km between t=57–106 s. Split by `entry_simple`: **complex replicates are clean on every airframe (`terminalOffDeg` 0.06–0.36°, R44-like); simple replicates depart on nearly all of them (aoaPeak to 180°)**. So R46/R47's regressions are the harness flying NO 0.35's merged one-body model — which no player ever flies (a crewed aircraft is always complex) — not the law and not `MoveAssembly`. Fix: autorun freezes the host jet so the camera stays at the ring centre (`TestDrone.FreezeHost`). **Filter `entry_simple = 1` out of any 0.35 analysis** |
| **R48** · host-freeze fix verified | v1.0.7 | `oblique-6-c` 80 + `diag-physlod` 12 = **92/92 caps**, autorun, exit 0, host frozen (34 bodies), `cullingMask = 0`, 640×360 minimized | **The R47 fix holds: no drone went SIMPLE in flight.** The only 15 `physics -> SIMPLE` lines are the spawn transient (one per spawn, back to complex 0.1–0.2 s later at 5–10 km), so R48's 15 `entry_simple = 1` rows were flown complex. **That makes R47's filter advice wrong for R48 onward: `entry_simple` is sampled inside the transient and does not mark a simple flight; use the log.** `--diff R44 R48`: EW1/FastBomber1 departures gone; 9 of 10 airframes within about −20…+17% of R44 (FastBomber1 obUR6 2.6× is on a 0.02° base). **Fighter1 is 2.0–3.1× worse on all four tags at ±1% spread**, the same as R46. That is consistent, so it is not noise, and it points at a 0.35 flight-model change to that airframe — **CLOSED 2026-12-21: NO 0.35 cut `Fighter1`'s FBW `yawTightness` 4 → 1, the only probed parameter that changed on any airframe; the error is all azimuth (`LAW-LEDGER.md` G10).** 1 Darkreach abort (detached 0.114), as in R44 and R46. Load at 60 fps cap: ~1 core of 24, GPU 3D ~14%, 1.6 GB. **R48 is the first trustworthy 0.35 baseline; it needs one agreeing repeat** |
| **R49** · R48 repeat (baseline lock) | v1.0.7 | same queue, **92/92 caps**, autorun, exit 0, first batch with the `--check` CLOCK pass | **R48 reproduced: all 56 cells of `--diff R48 R49` within 0.95–1.09×** (Fighter1 included, so its 2–3× vs R44 is a 0.35 change, not noise). Again only the 15 spawn-transient SIMPLE lines (≤9.75 km), 1 Darkreach abort (detached 0.114, same ratio as R44/R46/R48: deterministic), clock clean. **R48+R49 together are the 0.35 control; anything that moves a cell outside ~±10% of them is a real change. The time-scale A/B compares against these two** |
| **R50** · time scale 2× A/B | v1.0.7 | same queue at `-TimeScale 2`, **92/92 caps**, exit 0; every sidecar `timeScale 2`, `fixedDeltaTime 0.01667` | **2× flies the same as 1×.** Measured game/wall 1.998–2.000 per capture, CLOCK clean (no stalled stretches). `--diff`: all 56 cells within **0.89–1.05× of R48** and **0.87–1.06× of R49**; the one cell under 0.9 (COIN obUL6, 0.04° base) carries ±10–14% replicate spread on both sides, so it is noise. Same Darkreach abort (detached 0.114). Flying wall time **3.8 min vs R49's 7.7**. **2× is certified for this card family**; a new card family, or k > 2, needs its own A/B. Keep one 1× canary in long sped-up batches |
| **R51** · law refactor (group D) + rotor probe | v1.0.7 | `oblique-6-c;diag-physlod;rotor-bob` at 2×, **95/95 caps**, exit 0, CLOCK clean | **The one-site turn-rate refactor flies as before**: 56 fixed-wing cells within 0.90–1.13× of R50 (same speed, only the refactor differs) and 0.90–1.15× of R48; the three past ±10% (COIN obUL6, Darkreach obDR6, Fighter1 diag obUR6) each carry ±14–21% replicate spread in R48/R49. **Rotorcraft reflection reads resolve on 0.35.3**: AttackHelo1 `heloMaxAngularVel [0.8,1,1.2]` g 3, UtilityHelo1 `[0.8,0.8,1.2]` g 4, QuadVTOL1 (Tiltwing) `[0.5,0.8,0.8]` g 3; all three `rotor-bob` replicates completed. `--check` used to flag the 1-replicate rotor lanes against the batch-wide median; it now judges each card against its own median |
| **R52** · 3× time-scale stress | v1.0.7 | `oblique-6-c;diag-physlod` at 3×, **92/92 caps**, exit 0, CLOCK clean | **3× flies the same as 1× and 2×.** Game/wall 2.933–3.021 across 92 captures. The low end is Darkreach's deterministic abort capture (0.19 s wall, 10 rows), where one frame of end-quantization is 9% of the ratio; `--check` now skips captures under 2 s wall (`CLOCK_MIN_WALL`). Main thread 46–84% of one core (12 samples, 15 s). `--diff R48 R52`: 54/56 cells within ±10%. The two outside are FastBomber1 obUR6 1.22× (a 0.06° cell near the 0.0396° quantization floor; two replicates at 0.10°) and Fighter1 diag obUR6 1.13× (R48 ±18%). **Envelope test** (share of replicates outside the pooled per-cell min–max of three baseline runs): R52 9.9–12.1% against a leave-one-out null of 8.5–10.7% across R48–R51, so indistinguishable |
| **R53** · 4× time-scale stress | v1.0.7 | same queue at 4×, **92/92 caps**; CLOCK **FAILED** on 74 captures (20 on bursts, the rest on slow frames) | **4× is CPU-bound: frames burst, but the flying does not change.** With all 10 lanes up, the main thread sat at 85–92% of a core. On recs 3–20, 14–26% of frames ran over 2× the median (worst 244 ms). After that the median frame stayed at 18–20 ms against the 16.7 ms cap. That passed the relative hitch test, so `--check` now also bounds the median at 18 ms once the clock is sped up (R48–R52: 16.7 on every capture). Speed held at 3.89–4.04 because Unity ran several physics steps per frame. The law and the recorder both step on the physics tick (`Pilot.Pilot_OnAeroInputsApplied`), and the envelope test agrees: 7.7–9.1% against the 8.5–10.7% null. `--diff R48 R53`: 54/56 within ±10%, the same two cells as R52. **Verdict: 3× is certified for this card family. 4× gives the same numbers but runs outside the certified conditions; use it only with fewer lanes.** Before this batch a CLOCK flag printed but never failed anything; `--check` now counts it and exits 1, and autorun exits 1 on that |
| **R54** · pipeline B1: `YawTrueIntegral` + `PitchEffRelax` | v1.0.7 | `e7-yaw-int;ob-dwell-2;e7b-yaw-int-dwell;e6-pitch-eff` at 3×, head 60b72d1, **255/300 caps**, 67 aborted, 18 CLOCK flags (all on `ob-dwell-2` recs 81–107, hitch 2.0–3.3 %, speed 3.000) | **`e7-yaw-int` is clean** (79/80; the control reproduces R48+R49 at a median of 1.00). **#81 FAILS its stability gate, PROVISIONAL n 3 v 4:** `LAW-LEDGER.md` **L19**; `LAW-CHARACTERIZATION.md` §7 #81. **The `ob-dwell-2` geometry is VOID on 8 of 10 airframes**: every snap-back with the lane more than 22 km from the camera lost the aircraft, 58/58 (NO 0.35 physics LOD), and every one under 21.1 km survived, 109/109. Only `CAS1`/`COIN` scored on `ob-dwell-2`, `e7b-yaw-int-dwell` and `e6-pitch-eff`. `L16` (`PitchEffRelax`) is untested. Fix the placement, or shorten the geometry, before re-flying any `ob-dwell` card |
| **R55** · pipeline B2: `OutputSlew` 6 v 20 | v1.0.7 | `slew-r06;slew-r20` at 2×, head 60b72d1, **160/160 caps**, 16 lanes, `--check` clean, 4 `EW1` aborts (`aircraft gone`, replicate 5) | **VOID: every lane flew NO 0.35's simple physics.** A 16-lane ring is 15 377 m, outside the 15 km complex radius. The log has 32 `physics -> SIMPLE` lines and 0 `-> complex`. `entry_simple = 1` on 160/160 captures, `entry_camM` 15.4–29.3 km, and `aoaPeakDeg` reaches 180°. No verdict on the lever: `LAW-LEDGER.md` **L20**; `L17` untested; `LAW-CHARACTERIZATION.md` §7 Tier 1c. **Trap:** from R48 on, `entry_simple = 1` normally marks only the spawn transient. On a ring wider than 15 km (`count` ≥ 16) it is the flight mode, and only the log's `physics ->` lines tell the two apart. Re-fly at `count` ≤ 8 |
| **R56** · pipeline B3: physics-LOD fix verification | v1.0.7 | `oblique-6-c;ob-dwell-2` at 3×, head 4fac837, **130/130 caps**, 10 lanes, 2 `Darkreach` damage aborts (rec 70 `oblique-6-c` detached 0.029; rec 130 `ob-dwell-2` detached 0.114 at 22.8 km), 10 CLOCK flags | **PASS: the 0.35 physics-LOD harness fixes hold** (`LAW-LEDGER.md` **I13**). 31 of 32 `ob-dwell-2` placements past 22 km (to 29.5 km) completed; R54 lost 58/58. The 32nd is `Darkreach`'s usual `#51` part-shed, not `aircraft gone`. 21 spawns each log one `-> SIMPLE` then `-> complex`, and nothing later. The `oblique-6-c` control matches R48+R49 at ×1.00/×1.00, so this run is a valid re-baseline on the fixed harness. **The CLOCK flags are `ob-dwell-2` replicate 4 (recs 111–120), not a single frame.** Speed 2.973; 141 of 1 376 rows sit on 35–66 ms frames over ~26 s game time, plus one 321 ms frame. Exclude that replicate from scored use. Dropping it moves tail \|az\|, \|el\| and `terminalOffDeg` by under 1.5 % (median-of-few columns such as `settleTime95` do jump). **Trap:** a respawned lane's first capture is tagged `replicate = 1`, so the X27 filter drops it (here `Darkreach`'s eighth `oblique-6-c` replicate). `ob-dwell-2`'s tail \|elevErr\| parks at 4.3–7.3° on 7 lanes, not the note's 2.25° (§ I13) |
| **R57** · pipeline B4: `KeepComplex` at 16 lanes | v1.0.7 | `sweep-r25` at 2×, head 4fac837, **80/80 caps**, 16 lanes on the 15 377 m ring, 0 aborts, `--check` clean (clock included) | **PASS: the R55 void is fixed** (`LAW-LEDGER.md` **I14**). All 16 spawns log one `-> SIMPLE` and then `-> complex` in the same 0.1 s, and nothing later; R55 had 0 `-> complex`. 64/64 placements past 22 km (to 25.7 km) completed, and `aoaPeakDeg` is ≤ 3.2° against R55's 55–180°. `entry_simple = 1` appears only on replicate 1 (the spawn transient), as from R48. `count` 16 cards are valid on 0.35 again. This is `sweep-r25`'s first data set; it has no control |
| **R58** · maintainer hand flight | v1.0.6 (public) | 8 recordings, `UCAV1` (not in `AIRFRAMES.md`), no card, hand-moved marker, at or below corner speed (160) | **Below-nose targets close 4–8× slower than above-nose ones** (`LAW-LEDGER.md` **L21**, PLAUSIBLE; `LAW-CHARACTERIZATION.md` §7 **#82**). Upright: `belowSuppress` ≈ 0.95 and a ~0.1-stick pushover. Rolled past 90°: `eFine` and `eAlign` disagree in sign on 41 % of rows and park the roll. **Trap:** `bank` is `-asin(t.right.y)` and cannot see inversion (163° reads 17°); reconstruct roll as `atan2(azErr, elevErr) − phi`. Closure rates here are confounded by the moving marker |
| **R59** · pipeline B5: `PitchEffRelax` re-fly | v1.0.7 | `e6-pitch-eff;ob-dwell-2` at 3×, head 096894f, **140/140 caps**, 10 lanes, 2 `Darkreach` damage aborts (recs 50 and 140, detached 0.114), 21 spawns each `-> SIMPLE` then `-> complex`. 11 CLOCK flags (recs 16–26, speed 2.985–2.996, hitch 3.0–5.8 %) are excluded, and the verdict holds with them in | **NULL on responsiveness and FAIL on stability, PROVISIONAL on n** (`LAW-LEDGER.md` **X37**; `L16` annotated). On DOWN legs `pEff` separates (0.82–0.95 → 0.98–1.00), but 0 of 6 low-latch lanes improve by 10 % (best −6 %). `EW1` `obDL2pe` goes from 2 to 4 pitch flips on 4/4 replicates, because a stick excursion already present in every capture grows ~15 % and crosses the 0.05 dead band. Controls: `ob-dwell-2` against R56 and e6 arm A against `ob-dwell-2` both give ×1.00/×1.00. **Trap:** on `ob-dwell-2` geometry arm A's `pEff` is 0.82–0.95, not R44's 0.47–0.80, so a latch effect costed off `oblique-6-c` overstates it ~3× |
| **R60** · pipeline B6: `YawTrueIntegral` v2 | v1.0.7 | `e7v2-yaw-int` at 3×, head 0ef45dc (v2 lever 12dfed7), **90/90 caps**, 10 lanes, 1 `Darkreach` damage abort (rec 50, detached 0.114), 49 CLOCK flags (recs 1–49; 297 ms worst frame on replicate 1, 35–53 ms after, speed 2.999–3.004). Scored with them in; recs ≥ 52 alone give the same verdict | **FAIL, PROVISIONAL on `Darkreach` n** (`LAW-LEDGER.md` **X38**; `L19` annotated; `LAW-CHARACTERIZATION.md` §7 #81). Offset cut holds (weak-yaw tail \|az\| 0.065–0.164°, responsiveness ×0.56), but `obUR6` still gains 2–3 yaw stick crossings on `Fighter1`/`SmallFighter1` (now from wind on the entry overshoot, not carry-over) and `Darkreach` hunts as in v1 (+84 % \|az\|). Control ×1.00/×1.00 against R48+R49. **Instrument:** the new `yawCapped` column is live (~2 % of `Darkreach` rows, ~0 elsewhere), but `compare-runs.py` reports it as a DEAD COLUMN on lanes where it never fires. That is expected, not a recorder fault |
| **R61** · pipeline B7: `OutputSlew` 6 v 20 re-fly | v1.0.7 | `slew-r06;slew-r20` at 3×, head 2981c80, **144/144 caps**, 8 lanes × 9 replicates per card, 2 `Darkreach` damage aborts (recs 48 and 120, detached 0.057), 0 flags, recorder 60 Hz, rows indexed | **FALSIFIED: the rate limiter is not the ~2 Hz roll limit cycle at 250 m/s** (`LAW-LEDGER.md` **X39**; `L17` and `O11` annotated; `LAW-CHARACTERIZATION.md` §7 Tier 1c). Arm A rails on 15.1 % of roll intervals with the stick past ±0.5, and arm B cuts that ×0.14, yet `stickFlipRateR` is ×1.00 and neither arm has spectral power off the 0.5 Hz forcing's harmonics near 2 Hz. Scorecard r20 v r06 ×1.00/×1.00. **Instrument:** on this card every segment metric (`stickFlipRate*`, `wobble*RollRate`, `terminalOffDeg`) is set by the forcing; the verdict comes from the rows (occupancy query, periodogram), as the card note says |
| **R62** · pipeline B8: below-nose mirror (`oblique-28`, first flight) | v1.0.7 | `oblique-6-c;oblique-28` at 3×, head df0d269 (5 km ring), **130/130 caps**, 10 lanes, `oblique-28` 4 scored replicates per lane, 1 `Darkreach` damage abort (rec 60, `oblique-6-c`, detached 0.114), 0 flags | **PARTIAL on the pre-registered pass, and below-nose steps close ~3× slower on 6 of 10 lanes** (`LAW-LEDGER.md` **L22**; `L21` and `S5` annotated; `LAW-CHARACTERIZATION.md` §7 **#82**). Time to 2° is 9.3–11.6 s on `obDL28` against 3.0–3.9 s on `obUR28`. `bSup` > 0.9 on 70–84 % of the closing rows on the slow lanes. No rocking. Control ×1.00/×1.00 on the ring. Trap: `settleTime95` is NULL on 110 of 160 `oblique-28` legs and `wobbleEpisodesOutR` on all of them. |
| **R63** · pipeline B9: `LeadFloorContinuous` (smooth turn-lead floor) | v1.0.7 | `e5-lead-cont` at 3×, head fac9c6e (5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 3, damage abort rec 60, detached 0.114), 0 flags | **FAIL on the pre-registered letter, null in substance** (`LAW-LEDGER.md` **X40**; `L7` annotated; `LAW-CHARACTERIZATION.md` §7 **#14** closed). Exposure separates (`azErrPred/azErr` at the corner 0.306 → 0.557), but no lane gains 10 % (`rmsPointingErrorDeg` ×0.99–1.02, time to 2° ×0.98–1.02); `overshootAzDeg` +0.005–0.02° over arm A's max on 3 lane-tags. Scorecard B vs A ×0.99/×1.00; control ×1.00/×1.00 on the ring. Trap: `settleTime95` NULL on most 8 s `ob*6lf` legs of both arms, `wobbleEpisodesOutR` NULL on all; `overshootAzDeg` is stored at 0.01° resolution, so a "not up vs max" clause trips on one print step. |
| **R64** · pipeline B10: `YawTrueIntegral` v3 (park gate) | v1.0.7 | `e7v3-yaw-int` at 3×, head e8a55fe (v3 lever via dc0588e, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 3, damage abort rec 60, detached 0.114), 0 flags, rows indexed (~15 Hz) | **FAIL on responsiveness and stability (1), (2), (4), PROVISIONAL on `Darkreach` n** (`LAW-LEDGER.md` **X41**; `L19` annotated; `LAW-CHARACTERIZATION.md` §7 **#81**). The gate stops the overshoot wind, but keeps only 40–49 % of v2's offset cut (weak-yaw tail \|az\| 0.188–0.306°, all four above the halfway limit). `Fighter1`/`SmallFighter1` `obUR6` still gain 2 yaw crossings on 4/4, now from the carried `obUL6` bias. `Darkreach` tail is +13 %. Scorecard B v A ×0.75 / ×1.00, control ×1.00 / ×1.00. SQL trap: the YTI `park` value is not a column; it was rebuilt from `azErr` rows and is approximate (biased low near the 0.1° floor) |
| **R65** · pipeline B11: `YawTrueIntegral` v3 on a 2.5°/s sustained track | v1.0.7 | `e7v3-yaw-int-sweep` (`sweep-r25` verbatim) at 2×, head 571c3b7 (contains dc0588e, 5 km ring), **80/80 caps**, 8 keys × 2 lanes, 4 scored replicates per arm per key, 0 flags, rows indexed (~15 Hz) | **FAIL on responsiveness and stability (1), (2), (3)** (`LAW-LEDGER.md` **X42**; `L19` annotated; `LAW-CHARACTERIZATION.md` §7 **#81**). Tail mean `azErr` B/A ×0.88–1.03 (median ×0.99, 0 of 8 ≤ ×0.75). At 48–56° bank the lag is body-vertical (0.70–1.46°), not body-lateral (−0.09..+0.18°), so `_iYaw` has nothing to wind on. A slow `_iYaw` drift raises sd(`outY`) ×1.12–1.56 on 7 of 8 keys, and adds 1 crossing on `Darkreach`/`SmallFighter1`. Park > 0.5 on 100 % of the tail. Control arm A vs R57 ×0.99–1.01. SQL trap: `sustained_turn` publishes no flip/wobble metrics (scorecard prints "not enough data"), so score stability from `rows`. Body-axis error is not a column: rotate (`azErr`, `elevErr`) by `bank` |
| **R66** · pipeline B14: `BelowAlignSuppress` off/on on `oblique-28` (below-nose diagnostic) | v1.0.7 | `oblique-28-bas` (`oblique-28` verbatim, tags `28bs`) at 3×, head 0c7469c (5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50, detached 0.114), 0 flags, clock clean | **CAUSAL by the letter (4 of 6 slow lanes, `FastBomber1` at the margin), stability FAILS (2)/(3)/(4) on arm A, so not a lever template** (`LAW-LEDGER.md` **L23**; `L22`/`O6` annotated; `LAW-CHARACTERIZATION.md` §7 **#82**). `obDL28bs` time to 2° B → A ×0.42–0.74 on the seven slow lanes (38–99 % of the gap to `obUR28bs`), `obDR28bs` ×0.47–0.66; costs `CAS1` ×1.18/×1.29, `COIN` `obDR28bs` ×2.04; +1–2 roll crossings on `Fighter1`/`SmallFighter1`. 0 bank/roll-rate episodes on 76 arm-A down legs. Control: arm B v R62 `oblique-28` ×0.97–1.02 on 10/10 lanes. Scorecard A v B ×0.72 / ×1.00. SQL traps: `wobbleEpisodesOutR` is NULL on every segment (never computed), so a pass naming it reads `wobbleEpisodesRollRate` instead; an up leg's arm difference here is `pEff`-latch carry-over from the preceding down leg (`obDR → obDL → obUL → obUR`), not drift; arm B's replicate spread is 1–2 recorder ticks, so a min–max-containment null trips on 1-tick gaps |
| **R67** · pipeline B13: `O11` roll limit cycle at ≥ 350 m/s (`slew-r06` v `slew-r06-hs`) | v1.0.7 | `slew-r06;slew-r06-hs` at 3×, head 5603380, **117/117 caps**, 8 lanes × 9 replicates (`slew-r06`) + 9 lanes × 5 (`-hs`, 3 per key), 1 `Darkreach` damage abort (rec 48, detached 0.114), 0 flags, clock clean, recorder 60 Hz, rows indexed (~30 Hz game time) | **CLEAN on every key: no ~2 Hz roll cycle at 389–421 m/s** (`LAW-LEDGER.md` **X43**; `O11` annotated; `LAW-CHARACTERIZATION.md` §7 Tier 1 **(g)**). Off-harmonic 1–3 Hz power ≤ 0.37 % `outR` / ≤ 0.25 % `rollRate`, peaks ≤ 0.11 %; `stickFlipRateR` ×1.12 / ×0.74 / ×0.61 of 250 m/s (n 12 per key). Control `slew-r06` v R61 ×1.00 / ×1.00, `stickFlipRateR` ×1.00–1.01. **Instrument trap:** no tool computes the off-harmonic spectrum; R61's settings were not recorded, so its "≤ 0.2 %" is not reproducible. R67's recipe is in X43 (Hann, 30 Hz resample, harmonics ±0.06 Hz excluded, > 0.1 Hz); on it total off-harmonic power reads up to 16 % on `Multirole1` at 250–309 m/s in both runs |
| **R68** · pipeline B15: `BelowAlignSuppress` off/on on `oblique-28` BELOW corner | v1.0.7 | `oblique-28-lo-bas` (`oblique-28` legs, tags `28lb`, on `stol-steps`' entry: 0.80× corner, throttle 0.25, 4000 m) at 3×, head 887bea5, **81/81 caps**, 9 lanes (no `Darkreach`), 4 scored replicates per arm, 0 aborts, 0 flags, clock clean | **(b) ABSENT; arm contrast PARTIAL (3 of 6 slow lanes); the L23 cause/cost pattern holds** (`LAW-LEDGER.md` **L25**; `L21` annotated; `LAW-CHARACTERIZATION.md` §7 **#82**). Arm B rolled past 90° on 0.00 of closing `obDL28lb` rows on 7 of 8 valid lanes (`CAS1` 0.36), with no parked row. `EW1` VOID for below corner (1.20× `sc_cornerSpeed`). `obDL28lb` B → A: `Fighter1` 7.45 → 4.48 s, `Multirole1` 8.48 → 3.44, `SmallFighter1` 8.32 → 3.88, `EW1` 10.73 → 6.56, `FastBomber1` 12.72 → 10.21 (exposure fail 0.29), `CAS1` 8.31 → 7.16. Costs: `COIN` `obDL` ×2.17, `VTOLTrainer1` `obDR` ×1.66. No rocking on either arm. `COIN` `obUR28lb` reaches 1.03× density-corrected stall on both arms. Scorecard A v B ×0.83 / ×1.00. **SQL trap:** `segments.qSchedMin` is NULL on this run, so read `rows.qSched` |
| **R69** · pipeline B12: `PitchTrueIntegral` on a 2.5°/s sustained track | v1.0.7 | `e8-pitch-int-sweep` (`sweep-r25`, tag `turn360r25pi`) at 2×, head 7800318 (contains lever 2a2154a, 5 km ring), **80/80 caps**, 8 keys × 2 lanes, 4 scored replicates per arm per key, 0 flags, clock clean, rows indexed (~15 Hz) | **FAIL on stability (2), (3), (4) at the print floor; responsiveness PASSES** (`LAW-LEDGER.md` **L24**; `LAW-CHARACTERIZATION.md` §7 **#81** annotated). Body-vertical tail error B/A ×0.37–0.50 (median ×0.46, 8/8), `azErr` ×0.52–0.69, 0 `outP` crossings, sd(g) ×0.97–1.03; fails on `FastBomber1` sd(`outP`) ×1.16, ±0.03° `elevErr` zero-dither on `Fighter1`/`SmallFighter1`/`VTOLTrainer1`, `trainer` sd(`elevErr`) ×1.1007. **SQL trap:** on a sustained turn, `settleTime95` reads 0.0 when the error diverges and inflates when it is still converging, so its scorecard ratio (×16 here) is not a response time. Control arm A vs R57 `elevErr` ×0.85–1.08 (3 keys < 0.90, a within-run replicate step the ABBA balances) |
| **R70** · pipeline B16: `YawTrueIntegral` v4 (held park gate, 10/s bleed) | v1.0.7 | `e7v4-yaw-int` at 3×, head e2e3501 (v4 lever via 7800318, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 3, damage abort rec 60, detached 0.114), 0 flags, rows indexed (~15 Hz) | **FAIL on responsiveness and stability (1), (4), PROVISIONAL on `Darkreach` n only** (`LAW-LEDGER.md` **X44**; `LAW-CHARACTERIZATION.md` §7 **#81**). Weak-yaw tail \|az\| ×0.82/0.80/0.81/0.72 (2 of 4 at ≤ 0.80). `Fighter1`/`SmallFighter1` `obUR6` still 0 → 2 yaw crossings on 4/4 (counter-swing `outY` −0.051 / −0.056), `SmallFighter1` overshoot as v3. `Darkreach` fixed (+6.9 %), wobble 0. Scorecard B v A ×0.86 / ×1.00, control ×1.00 / ×1.00. SQL trap: the scorecard's per-lane medians miss a one-leg crossing; count `stickFlipRateY·duration_s` per `obUR6` segment |
| **R71** · pipeline B17: `BelowSuppressClosureGate` (#82 lever) off/on on `oblique-28` + pure-down leg | v1.0.7 | `oblique-28-bsg` (`oblique-28-bas` geometry with `BelowAlignSuppress` pinned ON, tags `28gc`, plus `elDn28gc`/`elUp28gc`) at 3×, head 7f0dae8, **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50, detached 0.114), 0 flags, rows indexed | **FAIL on stability (2), (3), (5)** (`LAW-LEDGER.md` **L26**; `LAW-CHARACTERIZATION.md` §7 **#82**). The gate pre-releases in every settled hold (entry `bSup` 0.00–0.04 v 0.22–0.37), so arm B = suppressor off. `obDL28gc` ×0.42–0.72, 4/6 meet the lever bar; `elDn28gc` ×1.32–2.06 slower on 4 lanes, `retreatDeg` up to 4.6°. Scorecard B v A ×0.88 / ×1.00. Control v R66 arm B ×0.97–1.04 on 37/40 lane-legs, MISSED `CAS1`/`COIN` `obDR` (×1.68/×1.72, `pEff` entry latch). SQL trap: `el_step` segments carry no `stickFlipRateR` or wobble metrics; recount from `rows` |
| **R72** · pipeline B19: `PitchTrueIntegral` off/on on `oblique-6-c` steps (the reversal half of `L24`'s risk) | v1.0.7 | `e8-pitch-int` (`e7v4-yaw-int` verbatim, tags `pi`) at 3×, head 2e90cce (lever via 7800318, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 3, damage abort rec 60, detached 0.114), 0 flags, rows indexed | **FAIL on stability (2), and on (5) as literally worded** (`LAW-LEDGER.md` **L27**; `LAW-CHARACTERIZATION.md` §7 **#81**). No carried bias: `_iPitch` at `tSeg` 0 is −0.004..+0.003 on B against −0.005..+0.003 on A, and the counter-swing `outP` is ≤ 0.04 on both arms. `overshootElDeg` is above A's maximum on 17 of 40 lane-legs: 12 by one 0.01° quantum, `CAS1`/`COIN` by 0.02–0.04°, every B replicate. Peak pull `outP` is +0.011–0.012 on 3 lane-legs. Cause: a faster approach wind. (1), (3), (4), rms and time to 1° pass. Scorecard B v A ×1.00 / ×1.00, control ×1.00 / ×1.00 v R48+R49 and v R70 A. SQL trap: `overshootElDeg` is quantised at 0.01°, so a one-quantum miss repeated on all 4 replicates is a real shift; check the per-replicate list, not the max |
| **R73** · pipeline B18: `PitchRateFeedForward` off/on on a 2.5°/s sustained track | v1.0.7 | `e9-pitch-ff-sweep` (`sweep-r25`, tag `turn360r25pf`) at 2×, head 42399f9 (captures stamp 445fc30), **80/80 caps**, 8 keys × 2 lanes, 4 scored replicates per arm per key, 0 flags, clock clean, rows indexed (~15 Hz) | **FAIL on stability (2), (3), (4); responsiveness PASSES** (`LAW-LEDGER.md` **L28**; `LAW-CHARACTERIZATION.md` §7 **#81** annotated). Tail body-vertical error nulled on 8/8 keys (−0.05..+0.00° from 0.71–1.46°), `azErr` ×0.16–0.29, 0 `outP` crossings, sd(g) ×0.96–1.02. Fails sd(`outP`) ×1.15–1.66 on 6 keys (2 Hz stick noise), sd(`azErr`) ×1.11–1.55 on 4 keys (slow body-lateral wander), `Darkreach` roll-in over-pull −0.57°. Control arm A v R57 / R69 A ×0.99 / ×1.00. **SQL note:** the 2.0 Hz line in the 0.2–3 Hz band of `outP`/`azErr` is present in arm-A tails of this track too, so it is not a new frequency by itself |
| **R74** · pipeline B20: `PitchRateFeedForward` off/on on `oblique-6-c` steps (the step gate for `L28`) | v1.0.7 | `e9-pitch-ff` (`e7v4-yaw-int` verbatim, tags `pf`) at 3×, head 5daccce (lever via 42399f9, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 4 v 2, damage abort rec 70, detached 0.114), 0 flags, clock clean, rows indexed | **FAIL on stability (1), (2), (4), (5); (3) is unmeasurable (metric deleted v1.0.5)** (`LAW-LEDGER.md` **L29**; `LAW-CHARACTERIZATION.md` §7 **#83**). The marker step becomes a 0.20 rad/s filtered up-rate impulse, which is a 0.35–0.55 stick kick (peak \|`outP`\| over 0–0.5 s is 0.42–0.70 v 0.07–0.32). Time to 1° is ×0.48–0.84 on 9 lanes, but elevation overshoot is ×1.6–6.3 on the up legs (`Fighter1` 0.15 → 0.94°) and AoA peak is up 10–18 %. Scorecard B v A ×1.01 / ×1.00; control v R48+R49 ×1.00 / ×1.00 |
| **R75** · pipeline B21: `BelowSuppressClosureGate` v2 (#82, `_bsArmT` re-arm) off/on on `oblique-28` + pure-down/up legs | v1.0.7 | `oblique-28-bsg2` (`oblique-28-bsg` verbatim, tags `g2`) at 3×, queue head 546a4a0 (captures stamp ebc1abf), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50, detached 0.114), 0 flags, clock clean, rows indexed | **FAIL on responsiveness and on stability (2), (3), (4), (5); no clause fails only at the print floor** (`LAW-LEDGER.md` **L30**; `LAW-CHARACTERIZATION.md` §7 **#82**). The re-arm removed v1's pre-release, but the release is now late and partial (`bSup` 0.25–0.46 mid-hang), and it snaps back to 0.97 at the 6° `FineAngle` reset. `obDL28g2` reaches 2° in 8.9–9.95 s (v1 3.9–7.1), so 0 of 6 slow lanes meet the bar. `elDn` is ×1.70 slower on `Fighter1` and ×1.99 on `SmallFighter1`. `Multirole1` `elDn` retreats 4.7° with 3 bank reversals. `COIN` `obDR` is ×1.28. Exposure is VOID on `EW1`/`SmallFighter1`/`VTOLTrainer1`. Scorecard B v A ×1.01 / ×1.00. Control v R71 arm A ×0.95–1.04 on 60/60 lane-legs |
| **R76** · pipeline B22: `PitchRateFeedForward` v2 off/on on a 2.5°/s sustained track | v1.0.7 | `e9v2-pitch-ff-sweep` (`sweep-r25`, tag `turn360r25pf2`) at 2×, head e093f0e, **80/80 caps**, 8 keys × 2 lanes, 4 scored replicates per arm per key, 0 flags, clock clean, rows indexed | **PASS on every clause; (2) sd(`azErr`) passes through the pre-flight v2 NOTE** (`LAW-LEDGER.md` **L31**; `LAW-CHARACTERIZATION.md` §7 **#83**). The tail body-vertical error is nulled on 8/8 keys (−0.05..+0.00° from 0.71–1.45°, as v1), and `azErr` is ×0.16–0.29. sd(`outP`) is ×0.57–1.08 (v1 ×0.85–1.66), sd(g) ×0.96–1.03, 0 crossings. `Darkreach` roll-in is −0.40° (v1 −0.57). sd(`azErr`) is ×1.40 on `VTOLTrainer1` and ×1.15 on `Multirole1`, all of it slow body-lateral wander. `trainer` sd(`elevErr`) ×1.117 passes at the print floor. Scorecard B v A ×0.25 / ×0.23 / ×0.44. Control arm A v R69 A ×1.00–1.06 |
| **R77** · pipeline B23: `PitchRateFeedForward` v2 off/on on `oblique-6-c` steps (the v2 step gate) | v1.0.7 | `e9v2-pitch-ff` (`e9-pitch-ff` verbatim, tags `pf2`) at 3×, head 5f28e27 (contains e093f0e, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50 on arm A, detached 0.114), 0 flags, clock clean, rows indexed | **FAIL as written, at the print floor; v2 is inert on steps** (`LAW-LEDGER.md` **L32**; `LAW-CHARACTERIZATION.md` §7 **#83**). Peak \|`outP`\| over 0–0.5 s is ×0.98–1.02 of arm A per lane (v1 0.42–0.70 v 0.07–0.32); time to 1° ×0.99–1.01, to 2° ×0.99–1.00. Misses: `FastBomber1` `obUR6` elevation overshoot 0.29 v 0.28°, `Darkreach` yaw flips 0.504 v 0.503 (same count) and az overshoot 1.215 v 1.21°. Scorecard B v A ×1.00 / ×1.00; control v R48+R49 ×1.00 / ×1.00 |
| **R78** · pipeline B24: `BelowSuppressClosureGate` v3 (#82, entry-shape latch on \|`azErr`\|/off) off/on on `oblique-28` + pure-down/up legs | v1.0.7 | `oblique-28-bsg3` (`oblique-28-bsg2` verbatim, tags `g3`) at 3×, head 04b7071, **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50, detached 0.114), 0 flags, clock clean, rows indexed | **FAIL on stability (2), (3) and (5). Exposure and responsiveness PASS. (2) does not fail only at the print floor** (`LAW-LEDGER.md` **L34**; `LAW-CHARACTERIZATION.md` §7 **#82**). The latch classifies every step: diagonal `bSup` is 0.00 from the first frame, and `elDn` is within 0.024 of A. `obDL28g3` reaches 2° in 3.88–7.00 s (v1 3.88–7.05), with 3 of 6 slow lanes at the bar. The released roll-out adds +1–2 roll crossings per 20 s on 3–4 of 4 replicates (`Fighter1`/`SmallFighter1`/`Multirole1` `obDL`, `Multirole1` `obDR`). `trainer` `obDR` `retreatDeg` reaches 0.23 on 2/4. `elDn` is ×1.097 on `Fighter1` (+2 crossings on 2/4); it enters 240–490 m lower, an effect of the card's leg order. Scorecard B v A ×0.88 / ×1.00. Control v R75 A ×0.945–1.038 on 60/60 |
| **R79** · pipeline B25: `PitchRateFeedForward` v2 off/on on `oblique-6-c` steps, repeat 13 (the v2 step gate, more n) | v1.0.7 | `e9v2-pitch-ff-n13` (tags `pfn`) at 3×, head 7e3addd (contains e093f0e, 5 km ring), **130/130 caps**, 10 lanes, 6 scored replicates per arm (`Darkreach` 3 v 6, damage aborts rec 50 and 121 on arm A, detached 0.114), 0 flags, clock clean, rows indexed | **PASS (NULL, a PASS under the v2 note); v2 inert on steps, `L32`'s misses were noise** (`LAW-LEDGER.md` **L33**; `LAW-CHARACTERIZATION.md` §7 **#83**). Peak \|`outP`\| 0–0.5 s ×0.98–1.01 of arm A per lane; time to 1° ×0.99–1.00, to 2° ×0.99–1.02; no stability cell above arm A's replicate max on 40 lane-legs (tolerance unused). Scorecard B v A ×1.00 / ×1.00; control v R48+R49 ×1.00 / ×1.00 |
| **R80** · pipeline B26: `PitchRateFeedForward` v2 off/on below corner on a 2.5°/s sustained track | v1.0.8 | `e9v2-pitch-ff-lo-sweep` (tag `turn360r25pfl`, on `oblique-28-lo-bas`'s entry: 0.80× corner, throttle 0.25, 4000 m) at 3×, head 6fb5287 (contains e093f0e), **81/81 caps**, 9 lanes (the stol keys), 4 scored replicates per arm, 0 aborts. CLOCK flags fall on recs 1–3 only (replicate 1, which X27 excludes); rows indexed | **FAIL as written on stability (5); responsiveness GAIN on 9/9** (`LAW-LEDGER.md` **L36**; `LAW-CHARACTERIZATION.md` §7 **#83**). Tail body-vertical error ×0.00–0.05 and \|`azErr`\| ×0.23–0.56; 0 `outP` crossings on both arms. The share of rows with `aoaGU` < 1 rises on `trainer` 0.588 → 0.832 and on `COIN` 0 → 0.048 (min 0.990). Scorecard B v A: responsiveness ×0.31; stability is not published. **Trap:** despite the 0.80× placement, `Fighter1`/`Multirole1`/`SmallFighter1`/`EW1` trim to 1.01–1.09× `sc_fbwCornerSpeed` at throttle 0.25 within the `arm` segment. This entry is below corner only for `CAS1`/`COIN`/`FastBomber1` (0.75–0.83×) and `VTOLTrainer1`/`trainer` (0.91–0.94×) |
| **R81** · pipeline B28: `PitchRateFeedForward` v2 (the v1.0.8 default) off/on at each key's corner speed on a 4.5°/s sustained track (do-no-harm) | v1.0.8 | `e9v2-pitch-ff-r45c` (`sweep-r45c` verbatim, tag `turn360r45cpf`) at 3×, head 16eb666, **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 4 v 2, damage abort rec 70 on arm B inside the `arm` segment, detached 0.029), CLOCK flags on rec 1–5 = replicate 1 only (X27-excluded), rows indexed | **FAIL on stability (4) `EW1` and (5) `Darkreach`; responsiveness PASS** (`LAW-LEDGER.md` **L35**; `LAW-CHARACTERIZATION.md` §7 #83). Tail body-vertical ×0.00 median (10/10 ≤ ×0.5), \|`azErr`\| ×0.17. `EW1` roll-in over-pull −0.68..−0.80° (bar 0.5). `Darkreach` roll-in −0.14° passes, but the up-gate share is 0.94 → 1.00. No wobble. sweep-r45c's first flight; arm B is its v1.0.8 baseline |
| **R82** · pipeline B27: `PitchRateFeedForward` v2 (the v1.0.8 default) off/on on 28° oblique steps below corner (do-no-harm; also re-checks R68) | v1.0.8 | `e9v2-pitch-ff-lo28` (`oblique-28-lo-bas` verbatim, tags `28lbf`: 0.80× corner, throttle 0.25, 4000 m, `BelowAlignSuppress` ON both arms) at 3×, head 16eb666 (contains e093f0e, 110c534), **81/81 caps**, 9 lanes (no `Darkreach`), 4 scored replicates per arm, 0 aborts, 0 flags, clock clean; rows indexed | **FAIL as written on stability (1) on 2 of 36 lane-legs; otherwise inert. Control PASS: R68 still holds** (`LAW-LEDGER.md` **L37**; `LAW-CHARACTERIZATION.md` §7 **#83**, **#82**). Exposure 36/36, time to 2° ×0.96–1.03, scorecard B v A ×1.01 / ×1.00. `overshootElDeg` `CAS1` `obDR` 5.35 v A max 5.25°, `Fighter1` `obUL` 1.24 v 1.22°. Arm A v R68 arm B: time to 2° ×0.99–1.03 on 36/36, `bSup` within 0.013. **Trap:** `EW1` trims to 1.19–1.20× `sc_cornerSpeed` (VOID for below corner, as in R68); `COIN` arm A replicate 2 is 1.151× |
| **R83** · pipeline B29: is the roll-in world-elevation climb roll-authority-limited? `PitchRateFeedForward` off/on at 250 m/s on a 4.5°/s sustained track (no code) | v1.0.8 | `e9v2-pitch-ff-r45` (`sweep-r45` verbatim, tag `turn360r45pf`: 250 m/s, 4000 m, throttle 0.70) at 2×, head f934587 (contains 110c534), **80/80 caps**, 8 keys × 2 lanes, 2 scored replicates per arm per lane (A 2/5, B 3/4), 0 aborts, 0 flags, clock clean; rows indexed | **VOID as pre-registered: control (a) passes on 5/8 keys** (`LAW-LEDGER.md` **L38**; `LAW-CHARACTERIZATION.md` §7 **#84**). Informational on the two keys the question is about: `EW1` arm A t80 1.82–1.87 s, climb 1.37–1.39° (the REFUTED shape). `Darkreach` t80 2.46 s, climb 2.44° (R81 1.38°). The climb is pull-driven, not roll-authority-driven. Scorecard B v A ×0.14 / ×0.13 / ×0.38, wobble ×1.00. **Traps:** at throttle 0.70, `Fighter1`/`Multirole1`/`SmallFighter1` gain 14–24 m/s in the 6 s `arm` segment, so they enter at 266–278 m/s: a `sweep-r45` entry band must allow for that, or lower the throttle. The 2 lanes per key fly near-identical captures, so n is ~2 independent per arm. |
| **R84** · pipeline B32: `CoordPullFlownBank` off/on at each key's corner on a 4.5°/s sustained track (does sizing the coordinating pull off the bank flown shrink the roll-in climb?) | v1.0.8 | `e11-pull-flown-r45c` (`e9v2-pitch-ff-r45c` verbatim except the arm and tag `turn360r45ccp`; `PitchRateFeedForward` ON in both arms) at 3×, head c1aaa0d, **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 4 v 2), 1 damage abort (`Darkreach` rec 70, arm B, `arm` segment `tSeg` 0.65, as R81), CLOCK flags on replicate 1 only (rec 1–5); rows indexed | **FAIL** on (r1) on `EW1` (roll-in world climb 2.21 → 2.16°, ×0.98 v bar ×0.6) and stability (2) on `COIN` (the roll-in bank overshoot grows 4.8–4.9 → 5.1–5.2° past the 5° counter); `Darkreach` ×0.59 PROVISIONAL; control PASS v R81 arm B (`LAW-LEDGER.md` **L40**; `LAW-CHARACTERIZATION.md` §7 **#84**). Scorecard B v A ×1.00 / ×1.00 / ×0.99, wobble ×1.00. **Traps:** the CSV `assist` column is the game's flightAssist flag, NOT the yaw-assist weight (0.7·`yawWeak`) that scales `coordPull`, so read `yawWeak` to know whether the coordinating pull is live (~0 on `Fighter1`/`Multirole1`/`SmallFighter1`/`trainer`). B32's (r2) "time to \|azErr\| < 1.5° after `tSeg` 0.5" is met at the first sample on 9 keys; measure from the azimuth peak. |
| **R85** · pipeline B33: `CoordPullFlownBank` off/on on 6° oblique steps at 0.95× corner (the do-no-harm step gate) | v1.0.8 | `e11-pull-flown-steps` (`e9v2-pitch-ff` verbatim, tags `6cp`, `PitchRateFeedForward` ON in both arms) at 3×, head a86cbe6 (contains c1aaa0d, 5 km ring), **90/90 caps**, 10 lanes, 4 scored replicates per arm (`Darkreach` 2 v 4, damage abort rec 50 on arm A, detached 0.114), CLOCK flags on rec 1–7 = replicate 1 only, so none is scored; rows indexed | **FAIL on responsiveness and stability; control PASS** (`LAW-LEDGER.md` **L39**; `LAW-CHARACTERIZATION.md` §7 **#84**). The lever moves time from the up legs to the down legs: time to 2° ×1.08–1.23 on the up legs and ×0.79–0.96 on the down legs of all 10 lanes, every replicate separated. 12 of 240 stability cells miss by 4–29 quanta (`overshootAzDeg` on the down legs, `retreatDeg` up to 0.285 v 0). Scorecard B v A ×1.01 / ×1.00. Control: arm A v R79 B time to 2° ×0.96–1.05 on 40/40; v R48+R49 ×1.00 / ×1.00. **Trap:** the scorecard and any 4-leg mean read NULL here; score up and down legs separately on a lever that adds or removes a vertical bias |
| **R87** · pipeline B36: `PitchRateFeedForward` v2 (the v1.0.8 default) off/on on 12° oblique steps at 0.95× corner (do-no-harm; the first 12° corner flight since R29) | v1.0.8 | `e9v2-pitch-ff-12c` (`oblique-12-c` verbatim, tags `12pf`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m) at 3×, head 26c1e6a (contains e093f0e, 110c534), **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 2 v 4, damage abort rec 50 on arm A in the `arm` segment, detached 0.029, lane respawned and restarted at replicate 1), CLOCK flags on rec 1–6 = replicate 1 only, so none is scored | **FAIL as written, PROVISIONAL; inert on 9 of 10 lanes** (`LAW-LEDGER.md` **L41**; `LAW-CHARACTERIZATION.md` §7 **#83**). Exposure 40/40; time to 2° ×0.976–1.020 and to 1° ×0.986–1.010 outside `Darkreach`; no stability cell past the print quantum on those 9 lanes; scorecard B v A ×1.00 / ×1.00. `Darkreach` `obDL12pf`: time to 2° ×1.09, `overshootElDeg` 0.40 v 0.36°, `overshootAzDeg` 1.90 v 1.79°; `obDR12pf` az 1.46 v 1.44°. Arm B is the v1.0.8 12° baseline; arm A v R29 is reported only (scorecard ×1.06 / ×1.00). **Trap:** R29's raw CSVs are not on this machine, so per-leg time to X° against R29 needs the segments table (`riseTime90`) |
| **R86** · pipeline B34: `PitchRateFeedForward` v2 (the v1.0.8 default) off/on on the 2.5°/s oblique drift (do-no-harm; the first elevation-rate and rate-reversal check of the default; `ob-dwell-2` geometry, last flown v1.0.7 R59) | v1.0.8 | `e9v2-pitch-ff-dw` (`e6-pitch-eff` verbatim, tags `pf`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m) at 3×, head 14ce3f3, capture stamp 26c1e6a (both contain e093f0e and 110c534), **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8). `Darkreach` is 2 v 4: damage abort rec 50 on arm A in the `arm` segment, detached 0.114, then the lane respawned at replicate 1. CLOCK flags on rec 1–5, all replicate 1, so none is scored; rows indexed | **VOID as written on control (c), exposure (0/10 `obUL`, 6/10 `obUR`); every scored clause would FAIL** (`LAW-LEDGER.md` **L42**; `LAW-CHARACTERIZATION.md` §7 **#83**). Control (a) passes v R59 (35/40 `ob-dwell-2`, 38/40 `e6-pitch-eff` A). Up-leg tail \|`elevErr`\| is ×0.11–0.55 on 10/10 keys. Down leg `obDL`: `CAS1` ×1.21, `FastBomber1` ×1.29, `SmallFighter1` +0.70°. Stability misses: 17 cells on (1), 16 on (4), 6 on (6). On the up legs B enlarges arm A's 0.5–0.7 Hz bank oscillation (`Fighter1` `obUR` bank 5.3 → 7.8°). Scorecard B v A ×0.99 / ×1.00. Arm B is the v1.0.8 `ob-dwell-2` baseline. **Traps:** exposure measured as a difference in mean `outP` cannot see a rate feed-forward, because the stick for a steady rate is the same on both arms. Legs are not independent: B enters `FastBomber1` `obDL` 11 m/s slower (gotcha 24). |
| **R94** · pipeline B44: `PitchTrueIntegral` off/on on the 2.5°/s oblique drift with `IntegralStallGate` OFF in both arms (the gate-off re-fly of B42: does a lag cut without the marker-rate feed-forward grow the up-leg bank rocking?) | v1.0.11 | `e13-pti-dw-ng` (`e13-pti-dw` verbatim, tags `ptin`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m; `pitchFF=0`, `iStall=0` both arms) at 3×, head aee8793, **90/90 caps**, 10 lanes, n 3 v 4 (A 5/6/9, B 3/4/7/8; `Darkreach` 1 v 4, damage abort rec 50, detached 0.114), rows indexed, first flight of the 78-column recorder. **FLAGGED on CLOCK: replicate 2 (rec 11–20) hitch 15.0–15.3 %, speed 2.967, worst 153 ms, right after replicate 1's warm-up stalls (hitch 8.3–9.1 %, INFO).** Replicates 3–9 clean (hitch ≤ 0.9 %, speed 2.994–3.003) | **INCONCLUSIVE as written, PROVISIONAL (A n 3)** (`LAW-LEDGER.md` **L49**; `LAW-CHARACTERIZATION.md` §7 **#83**). Controls pass: A v R93 A and v R91 A 40/40 each, exposure 9/10 `obUL`, 8/10 `obUR`. Key cells: `Fighter1` `obUR` bank oscillation 2.65 → 7.19° (feed-forward 6.98°) but share 0.12 → 0.19; `Multirole1` `obUL` 4.57 → 4.45°. Up-leg lag cut ×0.82 / ×0.71. Stability cells (1) 7, (2) 7, (3) 7, (4) 9, (6) 4. Scorecard B v A ×0.97 / ×1.00. v1.0.11 columns non-null 90/90, `ffP` = 0 on every row. **Traps:** a replicate-2 CLOCK flag after warm-up stalls is new here (R92/R93 replicate 2 hitch 0.0 %); it costs arm A a replicate, so every lane is PROVISIONAL. Watch for it recurring. `coordPull` is live on the drift card's legs for `Fighter1`/`Multirole1`/`SmallFighter1`/`VTOLTrainer1` (`yawAssistW` 0.17–0.68), unlike `L40`'s corner track |
| **R95** · pipeline B45: pitch-command decomposition on the steady banked track (which term holds the standing body-vertical lag, and which drives the roll-in climb?), measurement, no arms | v1.0.11 | `sweep-r25` (tag `turn360r25`, 8 keys × 2 lanes) + `sweep-r45c` (tag `turn360r45c`, 10 keys), verbatim, at 2×, head 1a1bb38, **130/130 caps**, 0 aborts, n 4 per lane, rows indexed, `--check` and clock clean | **ERROR ALONE (tail), COORD-DRIVEN (roll-in, 2/2 keys)** (`LAW-LEDGER.md` **L51**; `LAW-CHARACTERIZATION.md` §7 **#84**). Instrument identity D = `pitchRate`·(`ChaseDamping` + `PitchBrake`·clamp01(1 − off/25)) holds on 99.94 % of rows. Reproduction v R57 8/8, v R76 A 8/8, v R81 A 10/10. Tail D +0.02..+0.04 (0.10–0.23 of E) cancelled by `iPitch`; C 0 on 15/18 key-cards. **Traps:** the pitch damping is the remainder D = `tgtPRaw` − (`pErrTerm` − `coordPull`)·`qSched` − `iPitch` (`pErrTerm` is already `pEff`-scaled; drop rows with \|`tgtPRaw`\| ≥ 1, the clamp). `coordPull` scales with `yawAssistW`, which is ~0 in a steady turn on every airframe and 0.3–0.6 mid-roll, independent of the game `assist` flag |
| **R96** · pipeline B46: pitch-command decomposition of the slow below-nose closure on 28° diagonals (coordinating pull, starved error term, or damping?), measurement, no arms; also `oblique-28`'s v1.0.11 re-baseline | v1.0.11 | `oblique-28` verbatim (0.95× corner, throttle 0.70, 4000 m) at 3×, head e0d5aae, **50/50 caps**, 10 lanes, 0 aborts, n 4 per lane, rows indexed, `--check` and clock clean | **THE COORDINATING PULL BRAKES THE PUSHOVER** (`LAW-LEDGER.md` **L52**; `LAW-CHARACTERIZATION.md` §7 **#82**). `obDL28` \|C\| ≥ 0.5·E on 5/5 slow assist lanes (\|C\|/E 0.93–3.98), net command a pull (`Fighter1` T −0.084). Identity 97.4 %. Time to 2° v R62 40/40 within 0.80–1.25×; `obDL28` ×2.4–3.4 slower than `obUR28` on 6/6. Scorecard v R62 ×1.00 / ×1.00. One `ENTRY CONDITION NOT HELD`, `COIN` replicate 1 (X27). **Trap:** a ratio \|C\|/E against a reference whose E < 0 (`CAS1`/`COIN` pull the target in at 54–67° bank) is negative; report the signed value |
| **R97** · pipeline B47: `AoaSchedFloorRelative` off/on on the 4.5°/s corner track (first capture of the lever; does the probed-relative schedule floor cut `Darkreach`'s lag, and is the clause set silent where the arms cannot differ?) | v1.0.11 | `e14-aoa-floor-r45c` (`e9v2-pitch-ff-r45c` verbatim, tag `turn360r45casf`; `pitchFF=0`, `iStall=0` both arms) at 3×, head e0d5aae, **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 3 v 3, damage abort rec 80, detached 0.029), rows indexed, `--check` and clock clean | **NO-GAIN as written, PROVISIONAL (`Darkreach` n 3)** (`LAW-LEDGER.md` **L50**; `LAW-CHARACTERIZATION.md` §7 **#45**). Control A v R95 `sweep-r45c` 10/10 (×0.98–1.02), exposure `Darkreach` `qSched` 0.883 → 0.922. `Darkreach` tail body-vertical ×0.875 (bar 0.85), roll-in climb +0.29° (bar 0.1). AoA, g and clause stability clean. A/A null on 9 inert keys: 0/108 stability cells, 0 RESP. Scorecard B v A ×1.00 / ×1.00. **Traps:** `clauses.py --ref` prints `0/0` against an armless reference run (R95's `sweep-r45c` has `arm` NULL; `load()` keeps `arm IN (0,1)` only), so compute that control by hand. `qSched` < 1 on 100 % of rows on `CAS1`/`COIN`/`FastBomber1` with identical arms: there it is not the schedule floor binding, so check the arm difference before reading `qSched` < 1 as exposure |
| **R102** · pipeline B50: `PitchTurnFeedForward` off/on, first flight (does feeding forward the level turn's pitch rate at the bank flown remove the banked-track lag without the marker-rate feed-forward's costs?) | v1.0.13 | `e16-turn-ff-r25` (`sweep-r25` geometry, 8 airframes) + `e16-turn-ff-r45c` (`sweep-r45c`, 1.0× corner) + `e16-turn-ff-dw` (`e13-pti-dw-ng`, 0.95× corner) at 2×, head 7a87eea, **260/260 caps**. **Flagged:** CLOCK on rec 17 only (`Fighter1` r25, 177 ms stall), dropped. `Darkreach` damage aborts recs 160 and 220. n 4 v 4, `Fighter1` r25 3 v 4, `Darkreach` r45c 3 v 3 and dw 2 v 4; rows indexed | **FAIL, PROVISIONAL** (`LAW-LEDGER.md` **L55**; `LAW-CHARACTERIZATION.md` §7 **#83**, **#82**, **#84**). Lag removed on 18/18 key-cards (body-vertical 0.71–1.90 → 0.00–0.05°, `Darkreach` corner 3.89 → 1.51°). Roll-in climb up on 10/10; drift down-leg harm on 7/10 keys; `Fighter1` `obUR` rocking 3.2 → 5.8°; `clauses.py` 0 / 2 / 122 stability cells (r25 / r45c / dw). **Traps:** recompute `ffP` with `airDensity`, because `_rpsRefNow` shrinks below corner q (without it `CAS1`, `COIN` and `FastBomber1` look unexposed). 28 `r45c` captures log `ENTRY CONDITION NOT HELD` for speed gained in the `arm` segment, as on R95 and R98 |
| **R103** · pipeline B51: `LiftVectorLaw` off/on, first flight | v1.0.14 | `e17-lift-28` + `e17-lift-r45c` + `e17-lift-dw`, 10 airframes at 3×, build af71aee, 270/270 captures, 4 aborted, 30 CLOCK (all on the drift card) | Conclusions: `LAW-LEDGER.md` L56. Score with `stall.py` at 2f654c5 or later |
| **R108** · maintainer's hand flight with `LiftVectorLaw` on, fourth build | v1.0.14 | 19 F8 recordings, `Fighter1`, public DLL; not in the db, copied to `debugtests/archive/R108-hand/` | Conclusions: `LAW-LEDGER.md` L59; replayed as `cards/hand-steep.json` |
| **R109** · pipeline B56: `LiftVectorLaw` off/on, fourth build | v1.0.14 | the four `e17-lift-*` cards, 10 airframes at 3×, build d6eb41c, 340/340 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L59 |
| **R110** · pipeline B57: `LiftVectorLaw` off/on, fourth build, replayed R100 marker motion | v1.0.14 | `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, build d6eb41c, 270/270 captures, 3 aborted | Conclusions: `LAW-LEDGER.md` L59 |
| **R111** · pipeline B58: `LiftVectorLaw` off/on, fifth build, replayed R100 and R108 marker motion | v1.0.14 | `hand-steep` + `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, build d3d8e5f, 360/360 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L60 |
| **R112** · pipeline B59: `LiftVectorLaw` off/on, fifth build | v1.0.14 | the four `e17-lift-*` cards, 10 airframes at 3×, build d3d8e5f, 340/340 captures, 3 aborted, 35 CLOCK | Conclusions: `LAW-LEDGER.md` L60 |
| **R113** · pipeline B60: `LiftVectorLaw` off/on, sixth build, replayed marker motion | v1.0.14 | `hand-steep` + `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, build e0803d7, 360 captures, 3 aborted | Conclusions: `LAW-LEDGER.md` L61. Score with `sim/flown.py` |
| **R114** · pipeline B62: `LiftVectorLaw` off/on, seventh build, replayed marker motion | v1.0.14 | `hand-steep` + `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, build 1a720cf, 360 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L62. Score with `sim/flown.py` |
| **R115** · instrument check of the muted, hidden-window autorun | v1.0.14 | `e17-lift-r45c`, 10 airframes at 3×, build 76bf132, 90 captures | Not scored for the law. Sound peak 0, window hidden within 9 s of launch, clock check as noted in the archived summary |
| **R116** · pipeline B63: `LiftVectorLaw` off/on, eighth build, replayed marker motion | v1.0.14 | `hand-steep` + `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, build 76bf132, 360 captures, 3 aborted | Conclusions: `LAW-LEDGER.md` L63. Score with `sim/flown.py` |
| **R117** · pipeline B61, stopped part-way at the maintainer's request | v1.0.14 | `e17-lift-28`, `-r45c` and part of `-dw`, 220 captures | Not scored; re-flown as B64 |
| **R118** · pipeline B64: `LiftVectorLaw` off/on, eighth build, standard cards | v1.0.14 | `e17-lift-28` + `-r45c` + `-dw` + `-wide`, 10 airframes at 3×, build 76bf132, 340 captures, 5 aborted | Conclusions: `LAW-LEDGER.md` L65 |
| **R119** · pipeline B65: first flights of `UCAV1` and `CargoJet1`, `LiftVectorLaw` off/on, eighth build | v1.0.14 | `new-lift` + `new-hand-steep`, 26 captures, 9 aborted (all `CargoJet1`) | Conclusions: `LAW-LEDGER.md` L66 |
| **R120** · pipeline B66: `LiftVectorLaw` off/on, ninth build, replayed marker motion | v1.0.14 | the four `hand-*` cards, 10 airframes at 3×, 360 captures, 3 aborted | Conclusions: `LAW-LEDGER.md` L67 |
| **R121** · pipeline B67: slow end and fast end, ninth build | v1.0.14 | `lift-slow` + `lift-fast`, 85 captures, 80 aborted at the altitude floor in the last leg but one (card error, both arms) | L67; `stall.py` drops aborted captures, so score the earlier legs with floor aborts kept |
| **R122** · pipeline B68: reset damage check + `UCAV1` / `CargoJet1`, ninth build | v1.0.14 | `heavy-reset` + `new-lift`, 41 captures, 7 aborted (6 `CargoJet1`, 1 `Darkreach`, damage) | L66 (reset cause refuted), L67 |
| **R123** · pipeline B69: `LiftVectorLaw` off/on, tenth build, replayed marker motion | v1.0.14 | the four `hand-*` cards, 10 airframes at 3×, 360 captures, 3 aborted | Conclusions: `LAW-LEDGER.md` L68 |
| **R124** · pipeline B70: `CargoJet1`, lever pinned off / on by card | v1.0.14 | `cargo-shipped` + `cargo-lift`, 8 captures, one per fresh spawn (all anchor replicates, scored on purpose) | L68 |
| **R125** · pipeline B71: `LiftVectorLaw` off/on, tenth build, standard cards | v1.0.14 | `e17-lift-28` + `-r45c` + `-dw` + `-wide`, 340 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L69 |
| **R126** · pipeline B72: slow end and fast end, tenth build | v1.0.14 | `lift-slow` + `lift-fast`, 85 captures, 16 floor aborts on `lift-fast` | L69 |
| **R127** · pipeline B73: `LiftVectorLaw` ship-gate battery, tenth build | v1.0.14 | six `bat-lvt-*` cards, 521 captures, 5 aborted (damage) | Conclusions: `LAW-LEDGER.md` L70 |
| **R128** · pipeline B74: fast end with room to pull out, tenth build | v1.0.14 | `lift-fast`, 40 captures, 0 aborted | L70, corrects L69. `bank` folds inverted onto upright: use `phi` or `stall.unfold` |
| **R129** · pipeline B75: 2° drifts, eleventh build | v1.0.14 | `bat-lvt-drift`, 1 aborted (damage). Give `clauses.py --ref` the card (`R127:bat-lvt-drift`), or it compares against another card of the battery | Conclusions: `LAW-LEDGER.md` L71 |
| **R130** · pipeline B76: replayed marker motion, eleventh build | v1.0.14 | the four `hand-*` cards, 360 captures, 4 aborted (damage) | Conclusions: `LAW-LEDGER.md` L72 |
| **R131** · pipeline B77: standard cards, eleventh build | v1.0.14 | `e17-lift-28` + `-r45c` + `-dw` + `-wide`, 340 captures, 4 aborted (damage) | L72 |
| **R132** · pipeline B78: replayed marker motion, twelfth build | v1.0.14 | the four `hand-*` cards, 360 captures, 2 aborted (damage) | Conclusions: `LAW-LEDGER.md` L73 |
| **R133** · pipeline B79: standard cards, twelfth build | v1.0.14 | `e17-lift-28` + `-r45c` + `-dw` + `-wide`, 340 captures, 3 aborted (damage) | L73 |
| **R134** · pipeline B80: 2° drifts, twelfth build | v1.0.14 | `bat-lvt-drift`, 90 captures, 1 aborted (damage) | L73 |
| **R135** · pipeline B81: fast end, twelfth build | v1.0.14 | `lift-fast`, 40 captures, 0 aborted | Conclusions: `LAW-LEDGER.md` L74 |
| **R136** · pipeline B82: `CargoJet1`, lever pinned off / on by card, twelfth build | v1.0.14 | `cargo-shipped` + `cargo-lift`, 8 captures (all anchor replicates, scored on purpose) | L74 |
| **R137** · pipeline B83: `LiftVectorLaw` ship-gate battery, twelfth build | v1.0.14 | six `bat-lvt-*` cards, 521 captures, 5 aborted | Conclusions: `LAW-LEDGER.md` L75. True bank = `atan2(azErr, elevErr) - phi`; `bank` folds inverted onto upright |
| **R138 to R140** · pipeline B84 to B86: `LiftVectorLaw` thirteenth build | v1.0.14 | the four `hand-*` cards (360 captures, 3 aborted), `flick-down` (90, 1), `lift-fast` (40, 0) | Conclusions: `LAW-LEDGER.md` L76. `flick-down` is new here |
| **R141 to R143** · pipeline B87 to B89: `LiftVectorLaw` fourteenth build | v1.0.14 | the four `hand-*` cards (360 captures, 4 aborted), the four `e17-lift-*` cards (340, 5), `flick-down` (90, 1) | Conclusions: `LAW-LEDGER.md` L77 |
| **R144, R145** · pipeline B90, B91: `LiftVectorLaw` fifteenth build | v1.0.14 | the four `hand-*` cards (360 captures, 2 aborted), the four `e17-lift-*` cards (340, 6) | Conclusions: `LAW-LEDGER.md` L78 |
| **R146** · pipeline B92: `LiftVectorLaw` ship-gate battery, fifteenth build | v1.0.14 | six `bat-lvt-*` cards, 521 captures, 5 aborted | Conclusions: `LAW-LEDGER.md` L79 |
| **R147, R148, R149** · pipeline B93 to B95: `LiftVectorLaw` sixteenth build, drift / hand / standard | v1.0.14 | `bat-lvt-drift` 90 (1 aborted), four `hand-*` 360 (4), four `e17-lift-*` 340 (3) | ITERATE / ITERATE / PASS. Conclusions: `LAW-LEDGER.md` L80 |
| **R150, R151, R152** · pipeline B96 to B98: `LiftVectorLaw` seventeenth build, drift / hand / standard | v1.0.14 | `bat-lvt-drift` 90 (1 aborted), four `hand-*` 360 (4), four `e17-lift-*` 340 (4) | ITERATE / ITERATE / PASS. Conclusions: `LAW-LEDGER.md` L81. Leg order matters on `bat-lvt-drift`: compare obDR2lvt, not obDL2lvt |
| **R153** · pipeline B99: `LiftVectorLaw` ship-gate battery, seventeenth build | v1.0.14 | six `bat-lvt-*` cards, 521 captures, 5 aborted | Conclusions: `LAW-LEDGER.md` L82 |
| **R154** · hand-flown: blind comparison on `Fighter1` (12 min), then `CargoJet1` (27 s), seventeenth build | v1.0.14 | 2 recordings, not in the db | Conclusions: `LAW-LEDGER.md` L83; replayed by `hand-roll`, `cargo-slow` |
| **R155-R158** · pipeline B100-B103: `LiftVectorLaw` eighteenth build (hand moves with `hand-roll`; drift; standard cards; `CargoJet1`) | v1.0.14 | 888 captures, 10 aborted | Conclusions: `LAW-LEDGER.md` L84. `cargo-slow` is VOID for the swing: throttle 1.00 ran it to 139-213 m/s |
| **R159-R162** · pipeline B104-B107: `LiftVectorLaw` nineteenth build, the cards of R155-R158 with `cargo-slow` at throttle 0.58 | v1.0.14 | 888 captures, 8 aborted | Conclusions: `LAW-LEDGER.md` L85 |
| **R165-R167** · pipeline B108, B112, B113: twentieth build with the ground rule on `cargo-slow`, `cargo-lift`, `low-ground`, `low-ground-fast`, `low-ground-heavy` (the resets of `CargoJet1` abort, L66) | v1.1.0 | 123 captures, 9 aborted | Conclusions: `LAW-LEDGER.md` L86, L87 |
| **R168-R171** · pipeline B114, B109 to B111: the same build on `low-ground-cargo` (rule off), the five hand cards, `bat-lvt-drift`, four `e17-lift-*` | v1.1.0 | 884 captures, 9 aborted | Conclusions: `LAW-LEDGER.md` L87, L88 |
| **R172, R173** · pipeline B115, B116: twenty-first build (rudder fade ends 15 deg off) on `cargo-slow`, `cargo-lift`, `hand-down2`, `hand-steep`, `hand-roll`, `e17-lift-28` | v1.1.0 | 368 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L88 |
| **R174, R175** · pipeline B117, B118: twenty-second build (fade ends 8 deg off), the cards of R172 and R173 | v1.1.0 | 368 captures, 4 aborted | Conclusions: `LAW-LEDGER.md` L88 |
| **R177, R178** · pipeline B119, B120: crash protection that also pulled up (superseded the same day), cards `crash-low`, `crash-dive`, `crash-cargo`, `crash-hold*` (removed) | v1.1.0 | 104 captures, 28 aborted; 60 captures, 0 aborted | Conclusions: `LAW-LEDGER.md` L89 |
| **R179, R180** · pipeline B121, B122: crash protection that only levels the wings; R180 with the relaxed roll-over check and lower dives. Arm A aborts at the 20 m `floorAlt` by design | v1.1.0 | 150 captures, 4 aborted; 200 captures, 25 aborted | Conclusions: `LAW-LEDGER.md` L89 |
| **R185** · smoke run of the player-side changes on game 0.35.4 (not a pipeline batch), card `crash-low` | v1.2.0, revision stamp d153500 plus the uncommitted changes | 50 captures, 5 aborted (Darkreach, `floorAlt` 0.5 s before the end of the card, as in R179 + R180) | No standing doc changed: mean pointing error within 1% of R179 + R180 on all 10 airframes, same bank and lowest height. 0.35.4 flies as before |
| **R106** · pipeline B54: `LiftVectorLaw` off/on, third build, first wide-step card | v1.0.14 | `e17-lift-28` + `e17-lift-r45c` + `e17-lift-dw` + `e17-lift-wide`, 10 airframes at 3×, 340/340 captures, 3 aborted; CLOCK took most of `e17-lift-r45c`'s last replicates | Conclusions: `LAW-LEDGER.md` L58 |
| **R107** · pipeline B55: `LiftVectorLaw` off/on on the replayed R100 marker motion, card split in two | v1.0.14 | `hand-down` + `hand-down2` + `hand-track`, 10 airframes at 3×, 270/270 captures, 3 aborted, 2 CLOCK | Conclusions: `LAW-LEDGER.md` L58 |
| **R104** · pipeline B53: `LiftVectorLaw` off/on, second flight | v1.0.14 | `e17-lift-28` + `e17-lift-r45c` + `e17-lift-dw`, 10 airframes at 3×, build f701076, 270/270 captures, 3 aborted, 0 CLOCK | Conclusions: `LAW-LEDGER.md` L57. Score with `stall.py` at 6f9bed5 or later |
| **R105** · pipeline B52: `LiftVectorLaw` off/on on the maintainer's replayed R100 marker motion | v1.0.14 | `hand-down` + `hand-track`, 10 airframes at 3×, build f701076, 180/180 captures, 16 aborted (14 on the 500 m floor, all arm B) | Conclusions: `LAW-LEDGER.md` L57 |
| **R101** · pipeline B49: `CoordPullLiftSide` off/on on the 2.5°/s oblique drift (is the standing down-leg error held by the coordinating pull?) | v1.0.13 | `e15-coord-lift-dw` (`e13-pti-dw-ng` geometry, 0.95× corner) at 3×, head 7a87eea, **90/90 caps**, 10 lanes, 0 flags. `Darkreach` damage abort rec 50. n 4 v 4, `Darkreach` 2 v 4; rows indexed | **VOID on exposure (0/7 keys), FAIL if scored** (`LAW-LEDGER.md` **L54**; `LAW-CHARACTERIZATION.md` §7 **#82**). Control v R94 40/40. Down-leg tail \|`elevErr`\| ×0.66–0.88 against ≤ 0.60; `clauses.py` HARM (56 stability cells). **Traps:** a lever with a fade band settles INSIDE the band on a sustained track, so an exposure bar on the faded signal's mean cannot be met there. World `elevErr` hides that the leftover is body-lateral: lateral = `azErr`·cos(bank) − `elevErr`·sin(bank) |
| **R98** · pipeline B48: `CoordPullLiftSide` off/on, first flight (does removing the coordinating pull while the target is below the wing plane speed up 28° down-diagonals and cut the roll-in climb?) | v1.0.12 | `e15-coord-lift-28` (`oblique-28` geometry, 0.95× corner) + `e15-coord-lift-r45c` (`sweep-r45c` geometry, 1.0× corner) at 3×, head 82f54b3, **180/180 caps**, 10 lanes. **Flagged:** CLOCK on recs 82–90 (step card, replicate 9, arm A, nine lanes; one 335 ms stall), dropped. `Darkreach` damage aborts recs 60 and 150. n 3 v 4 steps, 4 v 4 track, `Darkreach` 3 v 3; rows indexed | **FAIL, PROVISIONAL (arm A n 3)** (`LAW-LEDGER.md` **L53**; `LAW-CHARACTERIZATION.md` §7 **#82**, **#84**). Steps: control v R96 39/40, exposure 6/6, time to 2° ×0.77–0.99 (`obDL`) and ×0.72–0.88 (`obDR`) against ≤ 0.70, roll crossings miss on 5 lane-legs, `clauses.py` HARM (26 cells). Track: control v R95 10/10, exposure MISSED on `EW1` (pull ×1.03), so VOID; climb unchanged. Scorecard B v A ×1.09 / ×1.00 on the steps. **Traps:** all 90 `r45c` captures are placed at 1.0× corner, and 28 log `ENTRY CONDITION NOT HELD` for speed gained in the `arm` segment (155–160 → 184–194 m/s on `Fighter1`, `Multirole1` and `SmallFighter1`), in both arms alike; R95 has 16 such lines. A stall on the last wave removes one arm only (ABBA ends on A). A world-frame climb does not mean the target is below the wing plane: check `pErrTerm`'s sign before gating on `local.y`. R100 (hand-flown, `Fighter1`, v1.0.12) is archived in `debugtests/archive/R100-20261222-hand` and not indexed |
| **R93** · pipeline B43: `PitchRateFeedForward` v3 off/on on the 2.5°/s oblique drift with `IntegralStallGate` OFF in both arms (v1.0.10). Was `L42`/`L44`'s up-leg bank rocking the feed-forward or the gate? | v1.0.10 | `e9v3-pitch-ff-dw-ng` (`e9v3-pitch-ff-dw` verbatim, tags `pf3n`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m; `iStall=0` both arms) at 3×, head 2bf283f, **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 2 v 4, damage abort rec 50 on arm A, detached 0.114, lane restarted at replicate 1), 0 flags, clock clean, rows indexed | **CONTROL MISSED as written; scored as if it held, FAIL** (`LAW-LEDGER.md` **L48**; `LAW-CHARACTERIZATION.md` §7 **#83**). Control (a) arm A v R59 is 27/40 against ≥ 32, because R59 carried the gate. Arm A v R91 A (the same law) is 40/40, ×1.00 / ×1.00. Exposure 10/10 on each up leg. Up-leg lag cut ×0.23 / ×0.26. Down-leg harm on `EW1` `obDR` ×1.29 and `CAS1` `obDL` ×1.34. Stability cells (1) 22, (2) 3, (3) 13, (4) 21, (6) 5. `Fighter1` `obUR` bank oscillation 3.2 → 7.0°. Scorecard B v A ×0.86 / ×1.00. **Traps:** a control referenced to a pre-v1.0.10 run (R59, R86, R88) misses on the gate's cells, not on the instrument. Reference gate-off drift work to R91 arm A or R93 arm A |
| **R92** · pipeline B42: `PitchTrueIntegral` (merged 7800318, default OFF) off/on on the 2.5°/s oblique drift. The `L44` discriminator: does any cut of the up-leg lag grow the bank rocking, or only the feed-forward's? | v1.0.9 | `e13-pti-dw` (`e9v3-pitch-ff-dw` verbatim, tags `pti`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m; `pitchFF=0` and `iStall=1` both arms) at 3×, head f2d949c, **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 2 v 4, damage abort rec 50 on arm A in the `arm` segment, detached 0.114, lane restarted at replicate 1), 0 flags, clock clean, rows indexed | **INCONCLUSIVE as written** (`LAW-LEDGER.md` **L47**; `LAW-CHARACTERIZATION.md` §7 **#83**). Control A v R86/R88 arm A 37/40 each; exposure 9/10 on each up leg. Up-leg lag cut ×0.78 / ×0.72 (feed-forward ×0.24 / ×0.26). Key cells: `Fighter1` `obUR` bank oscillation 6.1 → 8.1° (the feed-forward also reached 8.1°), `Multirole1` `obUL` 4.5 → 4.8°. Stability cells (1) 5, (2) 7, (3) 4, (4) 8, (6) 0. Scorecard B v A ×0.99 / ×1.00. **Traps:** `IntegralStallGate` is ON in both arms (`L46`), and PTI winds the same `_iPitch`, so this arm B is PTI on a gate-wound integrator. Arm A `Fighter1` `obUR` reads 0.9° above R91 arm B on the same law. The pass's literal 'peak-to-peak/2' of bank is about 18° on these legs, the oblique turn's own bank excursion; the rocking is the 0.5–1.5 Hz spectral amplitude |
| **R91** · pipeline B41: `IntegralStallGate` (v0.83, default ON, never A/B'd on fixed wing) off/on on the 2.5°/s oblique drift (does the closure-stall gate earn its place where it binds?) | v1.0.9 | `e12-istall-dw` (`e6-pitch-eff` verbatim, tags `is`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m; `pitchFF=0` both arms) at 3×, head 32ebceb, **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 2 v 4, damage abort rec 50 on arm A in the `arm` segment, detached 0.114, lane restarted at replicate 1), 0 flags, clock clean, rows indexed | **HARM as written** (`LAW-LEDGER.md` **L46**; `LAW-CHARACTERIZATION.md` §7 **#85**). Exposed on 6 keys (arm B open share 0.42–0.86, arm A 0.00). Down-leg tail \|`elevErr`\| ×0.79–0.95 on all 6, no key worse than ×1.018. Stability misses: (2) 2, (3) 7, (4) 17 (`overshootElDeg`, `CAS1` `obDL` 0.63 → 2.15°), (5) 1. `Fighter1` `obUR` bank oscillation 2.9 → 5.1°. Scorecard B v A ×0.95 / ×1.00; control B v R86 A 38/40, ×1.00 / ×1.00. **Traps:** arm B here is R86 arm A's law, so the ~5° up-leg rocking `L42`/`L44` called baseline is half this gate. `iGate` is 0 outside the fine cone on arm A by construction, so the exposure share reads 0.00 there; that is not a dead column. A 0.25 Hz `outP` line on a 15 s tail is the integral's wind ramp (bin 4), not necessarily a cycle |
| **R90** · pipeline B40: `PitchRateFeedForward` v3 (13c61ff, default OFF: marker rate on a 1 s low-passed body-up) off/on on a 2.5°/s sustained track (does v3 keep v2's lag cut, `L31`?) | v1.0.9 | `e9v3-pitch-ff-sweep` (`sweep-r25` geometry, 8 keys × 2 lanes) at 2× (B38 re-registered: 16 lanes refused at 3×), head 3f9fc14 (contains 13c61ff), **80/80 caps**, n 4 v 4 per key, 0 flags, clock clean, rows indexed | **FAIL as written on one print-floor cell; the lag cut is kept** (`LAW-LEDGER.md` **L45**; `LAW-CHARACTERIZATION.md` §7 **#83**). Tail body-vertical error −0.05…+0.003° from 0.71–1.46° on 8/8 keys (R76 v2 the same), `azErr` ×0.16–0.28. The miss is (3) `EW1` sd(`outP`) ×1.153 (0.00303 → 0.00349, under half the 0.001 print step). 0 crossings, sd(g) ×0.97–1.02, `Darkreach` roll-in −0.16° (v2 −0.40°). Scorecard B v A ×0.25 / ×0.22; v3 v v2 ×0.99. `settleTime95` ×28 is the R69 sustained-turn trap |
| **R89** · pipeline B39: `PitchRateFeedForward` v3 (13c61ff, default OFF: marker rate on a 1 s low-passed body-up) off/on on 6° oblique steps at 0.95× corner (do-no-harm; is v3 still inert like v2, `L33`?) | v1.0.9 | `e9v3-pitch-ff` (`e9v2-pitch-ff` verbatim, tags `pf3`, repeat 9) at 3×, head 3f9fc14 (contains 13c61ff, 5 km ring), **90/90 caps**, 10 lanes, n 4 v 4 (A 2/5/6/9, B 3/4/7/8; `Darkreach` 3 v 3, damage abort rec 60 on arm A in the `arm` segment, detached 0.029, lane restarted at replicate 1), 0 flags, clock clean, rows indexed | **PASS (the NULL, a PASS under the v2 note); v3 is inert on steps** (`LAW-LEDGER.md` **L43**; `LAW-CHARACTERIZATION.md` §7 **#83**). Time to 1° ×0.990–1.017, to 2° ×0.982–1.018 per lane. Exposure 40/40, and the control's VOID clause is not met (peak \|`outP`\| lane medians ×0.947–1.016, replicate-order spread). No stability cell is past the print quantum (three `overshootAzDeg` cells sit at it). Scorecard B v A ×1.00 / ×1.00; control v R48+R49 ×1.00 / ×1.00 |
| **R88** · pipeline B37: `PitchRateFeedForward` v3 (13c61ff, default OFF: marker rate on a 1 s low-passed body-up) off/on on the 2.5°/s oblique drift (does v3 remove `L42`'s up-leg bank rocking?) | v1.0.9 | `e9v3-pitch-ff-dw` (`e9v2-pitch-ff-dw` verbatim, tags `pf3`, repeat 9: 0.95× FBW corner, throttle 0.70, 4000 m) at 3×, head 13c61ff, capture stamp 3f9fc14, **90/90 caps**, 10 lanes. **CLOCK-flagged mid-run, rec 70–81** (hitch 3.4–14.5 %, worst 336 ms): replicate 8 (arm B) on 9 lanes, `FastBomber1` rep 7, `Darkreach` rec 71/81, all dropped. Scored n 4 v 3 (A 2/5/6/9, B 3/4/7; `FastBomber1` 4 v 2; `Darkreach` 1 v 3, damage abort rec 50 on arm A in the `arm` segment, detached 0.114, lane restarted at replicate 1). Rows indexed | **FAIL, PROVISIONAL; v3 ≡ v2 on this card** (`LAW-LEDGER.md` **L44**; `LAW-CHARACTERIZATION.md` §7 **#83**). Up-leg lag ×0.11–0.56 on 10/10 keys; `obDL` harm `CAS1` ×1.18, `FastBomber1` ×1.17; stability (1) 19 / (2) 5 / (3) 10 / (4) 16 / (6) 6 cells. `Fighter1` `obUR` bank oscillation 5.2 → 8.1° (v2 7.8°), 0.2–0.5 Hz share 0.12 → 0.64 (v2 0.57). Scorecard B v A ×0.98 / ×1.00; B v R86 B ×1.00 / ×1.00; A v R86 A ×1.00 / ×1.00 |
| **Discord v0.68 field bundle** | v0.68.0 | two users, six recordings, not a batch | `LAW-LEDGER.md` **X28** (the locale formatting bug, fixed v1.0.1) and **O11** (the high-q roll limit cycle); `GENERALITY-REVIEW.md` finding 5. Cited from `WTMouseAimPlugin.cs`, `Recording.cs` |

**Raw evidence** for R28–R37 is in `debugtests/archive/R<n>-<date>/` (CSVs, sidecars, logs). Later
batches are archived out of `<game>/BepInEx` with
`python debugtests/index-captures.py "<game>/BepInEx" --archive debugtests/archive --run R<n>`.

### The doc convention — batch analyses UPDATE standing docs

**Do not create a new `R##-*.md`, `SESSION-*.md` or `*-FINDINGS.md`.** That habit produced 25 files
that disagreed with each other and with the code, and cost more to keep straight than they were
worth. A batch analysis lands as edits to the standing docs:

| what you found | where it goes |
|---|---|
| a claim you can now believe, or one you must stop believing | `LAW-LEDGER.md` — ESTABLISHED / PLAUSIBLE / **REFUTED** / OPEN, one line, with batch + n + effect size |
| an open action item | `LAW-CHARACTERIZATION.md` §7 — the durable backlog |
| a ONE-LAW violation (a constant that should be a probe) | `GENERALITY-REVIEW.md` findings |
| a ranked weakness, or a hypothesis to stop re-proposing | `LAW-WEAKNESS-MAP.md` (W-items, and its REFUTED / DO-NOT-RE-PROPOSE list) |
| a schema/metric/SQL trap | this file |
| a card's validity verdict | the card's own `note` field, plus `cards/README.md` |
| what shipped | `CHANGELOG.md` (append-only) |

Then **add a row to the batch index above** naming the run tag and where its conclusions went, and
archive the raw captures. The ledger line is the finding; the CSVs are the evidence; nothing in
between needs to exist. If a batch produced nothing that changes a standing doc, that is a result —
record it as one line in the index and move on.

---

## Tables

### `captures` — one row per CSV (86 columns today; the `sc_`/`entry_`/`ov_` ones are dynamic)

Idempotency key is `file` (the basename). Re-indexing a capture keeps its `id`, so a `rows` foreign
key stays meaningful.

| column | type | provenance |
|---|---|---|
| `id` | INTEGER PK | synthetic |
| `file` | TEXT UNIQUE | CSV basename — **the idempotency key** |
| `path` | TEXT | absolute path at index time (may be stale if `<game>` moved) |
| `mtime`, `size` | REAL, INTEGER | `os.stat` — the (mtime, size) pair that makes a warm re-index free |
| `run_tag` | TEXT | CSV header `run=` (normalised to `R29`), else `-(R\d+)-` in the filename. **NULL on 63 legacy captures.** |
| `mod_version` | TEXT | CSV header line (`# mouseaim recording  v0.94.0 …`) |
| `session` | TEXT | CSV header `session=` — the process; `rec` restarts per session |
| `rec` | INTEGER | CSV header `rec=` — per-process file counter, orders captures **in time** |
| `drone` | INTEGER | `# drone N` header line — the lane. **NULL = hand-flown** (175 captures) |
| `replicate` | INTEGER | **COMPUTED** — ordinal within `(session, drone, card)` by `rec`. Not in any artifact: `ScenarioPlayer.RunIndex` is never written to the CSV. |
| `airframe` | TEXT | **sidecar** `jsonKey` — what `compare-runs.py` groups on and refuses to pool across. NULL without a sidecar (119 captures) |
| `aircraft` | TEXT | `# aircraft 'FS-12'` — the unit NAME, not the key. Do not group on this. |
| `card` | TEXT | `# card` header. NULL on 122 hand-flown/ad-hoc captures |
| `arm` | INTEGER | regex `arm=(\d+)` off the `# config` line. **NULL when the capture is not part of an A/B** (only 107 captures have one) |
| `arm_knob` | TEXT | regex `armKnob=` off `# config` — which lever the ABBA schedule swept |
| `started` | TEXT | `# started` wall clock, LOCAL. The only reliable **time ordering** across batches |
| `utc` | TEXT | sidecar `utc` |
| `n_rows` | INTEGER | **COMPUTED** — sum of segment `samples` |
| `n_cols` | INTEGER | **COMPUTED** — fields in the CSV header line. **This is the recorder-era key** (see below) |
| `stop` | TEXT | the `# stop` footer, verbatim (carries the abort reason) |
| `aborted` | INTEGER | scorecard's `provenance()` |
| `config` | TEXT | the `# config` line verbatim — the law's knobs **as flown** |
| `entry_note` | TEXT | the `# entry` line verbatim — the per-replicate reset provenance |
| `ov_note` | TEXT | the `# override` line verbatim — knobs **the card** pinned for itself. **340 captures across 9 cards today** (corrected 2026-08-02; this said "0 real captures" from before the card-owns-every-run-parameter change): `alpha-pullup` 73, `oblique-6-dwell-t040` 64, `oblique-6-dwell-t100` 64, `stol-steps` 36, `stol-sweep` 36, `place-noop` 24, `rotor-transition` 16, `hs-hold` 15, `place-deflect` 12 |
| `parse_warn` | TEXT | scorecard's own stderr for this file. **NULL on every row today** — a non-NULL here means dropped rows |
| `sc_*` (45) | mixed | **sidecar** `<capture>.airframe.json` scalars, key-for-key. Absent → NULL |
| `entry_*` (9) | mixed | parsed out of `# entry`. `a->b` becomes `_from`/`_to` |
| `ov_*` | mixed | parsed out of `# override`; `/` in the key becomes `_` (`Control/BelowAlignSuppress` → `ov_Control_BelowAlignSuppress`) |

Dynamic columns are declared `NUMERIC`, so SQLite's affinity keeps `0.35` a REAL and `true` a TEXT.
They are added **on demand**: a new sidecar or entry field appears as a column on the next index run
instead of silently vanishing. The flip side is that **a column only exists if some indexed capture
produced it** — `no such column` from a query is usually "nothing in the corpus has that yet".

Notable `sc_*` (all fail-soft on the mod side, so a NULL is "could not read it", never zero):
`sc_massKg`, `sc_cornerSpeed`, `sc_turningRadius`, `sc_aircraftGLimit`, `sc_maxThrustN`,
`sc_fuelKg`, `sc_wingAreaTotal`, `sc_dragAreaTotal`, `sc_alphaLimiter`, `sc_gLimitPositive`,
`sc_maxPitchAngularVel`, `sc_infoStallSpeed`, `sc_infoMaxSpeed`, `sc_loadoutCount`,
`sc_loadoutMassKg` (both **computed** from the loadout array), `sc_loadout` / `sc_fbwParameters`
(JSON text — use `json_extract`). The Cl/Cd curves (`airfoils`, `airfoilAlphaDeg`) are dropped.

**`sc_maxSpeed` is `aircraftParameters.maxSpeed`, a NORMALIZER that reads a flat 600 for every fast
jet.** For a real Vmax use `sc_infoMaxSpeed`. See `AIRFRAMES.md` trap 5.

### `segments` — one row per (capture, segment) (62 columns: 12 fixed + 50 dynamic metrics)

> **Metric columns are newer than this database, and v1.0.5 both ADDED and DELETED some.**
> `fixedWindowOffDeg`, `settleTime95` and `offFloorPct` (2026-08-01, see
> [the resolution floor](#the-resolution-floor--the-trap-that-survives-every-null-check)), and then
> `retreatDeg` / `retreatEpisodes` / `monotonicityIndex` / `pEffEntry` / `pEffTrendPerS` /
> `wobble{Coherence,FreqHz,Episodes}RollRate` (2026-08-05) exist in `scorecard.py` but **appear in
> SQLite only after a re-index** — `no such column` here means "re-index", not "never flown".
> **In the same change `wobble{Coherence,FreqHz,Episodes}Out{R,P}` STOPPED BEING WRITTEN** (gotcha 22):
> those six columns survive in an older database holding their historical values, and a fresh index
> leaves them NULL. Do not filter on them.
> It must be `--rebuild`: the warm path skips any capture whose
> `(mtime, size)` is unchanged, and a metric change moves neither, so a plain re-run picks up nothing.
> ```bash
> python debugtests/index-captures.py "<game>/BepInEx" debugtests/archive --rebuild   # hours; captures without a CSV keep their old values
> ```

| column | type | provenance |
|---|---|---|
| `capture_id` | INTEGER FK → `captures.id` | `ON DELETE CASCADE` |
| `seg_index` | INTEGER | order within the capture (PK is the pair) |
| `tag` | TEXT | the `segTag` column — the card's own tag (53 distinct) |
| `type` | TEXT | `scorecard.infer_type(tag)` via `TAG_TYPE_RULES`. **Decides which metrics exist** |
| `samples` | INTEGER | rows in the segment |
| `duration_s` | REAL | last `t` − first `t` |
| `excluded` | INTEGER | `type = 'arm'` — the settling window, **no metrics at all** (1482 of 7081 rows) |
| `railed` | INTEGER | `scorecard.is_railed()` — sat on a limit ≥90% of samples. **Its metrics are no signal, not a score** (285 rows) |
| ~~`slack`~~ | INTEGER | **DEAD — no longer written (v0.99.1).** The SLACK flag and the `authorityUsedFrac` it thresholded were deleted: that quantity was `mean\|bank\|/maxBank`, not a fraction of authority, and it exceeded 1.0 in practice. The column survives in databases built before the change and holds its 8 historical rows; a fresh index leaves it NULL. **Do not filter on it.** See `R40-metric-repair.md`. |
| `unknown_tag` | INTEGER | the tag matched no `TAG_TYPE_RULES` entry → scored with the generic set only (2 rows) |
| `warnings` | TEXT | scorecard's RAILED/SLACK/unknown-tag prose, newline-joined. NULL = clean. **Match on the flags above, never on this prose** |
| `skipped` | TEXT (JSON) | `{metric: reason}` for metrics that could not be computed. See [NULL idiom 3](#3-not-applicable-vs-not-measured--segmentsskipped) |
| 50 metric columns | REAL | **`scorecard.score_run()`**, named exactly as scorecard names them |

### `rows` — raw recorder rows, opt-in

`--with-rows RUNTAG` materializes ONE batch. Columns: `capture_id`, `i` (row ordinal), then one
column per CSV column (66 today). Everything else stays in CSV: all ~1.1M rows would be ~500 MB of
mostly-unread steady state. **Today only R40 is materialized** (109 captures / 57,470 rows — corrected
2026-08-02; this said R30, which has not been materialized since a `--rebuild`) — check
`--stats`'s `--with-rows` column before writing a `rows` query, and materialize what you need.

### `cards`, `card_airframes` — the card grid, opt-in

`--cards cards/` loads `cards/*.json` as dimension tables so *"which grid cells have we NEVER
flown?"* is a `LEFT JOIN`. `cards.card` is the **file basename** (the id the mod binds and the
`# card` header carries), so it joins straight to `captures.card`. `card_airframes` expands the
comma-list `airframe` field, one row per lane — and **only for cards whose list is real jsonKeys**:
an empty field means "whatever `Cfg.DroneAirframe` says" and prose means the card predates v0.90.
`cards.problems` carries `scorecard.card_setup_problems()`; NULL is clean.

---

## The metric × segment-type matrix

Counts are live (`--stats` totals). `—` means **the metric does not exist for that type at all**;
a number below the type's `n` means it exists but was skipped or is conditional.

| metric (group) | oblique_step<br>4894 | sustained_turn<br>241 | micro/az/el_step<br>299 | fine_track<br>16 | reversal/astern<br>25 | unknown<br>124 | arm<br>1482 |
|---|---|---|---|---|---|---|---|
| `aoaPeakDeg` `gPeak` `gSustained` `gJitterG` `aoaLimiterActivePct` | all | all | all | all | all | 124 / 61¹ | — |
| `bankClampActivePct` `bankDemandExcessDeg` `turnRateCapActivePct` `turnRateDemandRatio` (~~`authBank` `authAoa` `authStick` `authorityUsedFrac` — **all four DELETED v0.99.1**~~) | all | all | all | all | all | 120–124¹ | — |
| `blendRailPct` | all | 217¹ | 64¹ | — ¹ | — ¹ | 1¹ | — |
| `rmsPointingErrorDeg` `minOffDeg` `terminalOffDeg` `entryAzSign` `offFloorPct` | all | all | all | all | all | all | — |
| `retreatDeg` `retreatEpisodes` `monotonicityIndex` (v1.0.5) | all⁵ | all⁵ | all⁵ | all⁵ | all⁵ | all⁵ | — |
| `pEffEntry` `pEffTrendPerS` (v1.0.5) | all | all | all | all | all | all | — |
| `fixedWindowOffDeg` | ≥8 s legs only³ | all | **—**³ | all | all | partial³ | — |
| `settleTime95` | settled legs only⁴ | partial⁴ | partial⁴ | partial⁴ | partial⁴ | partial⁴ | — |
| `overshootAzDeg` `overshootElDeg` | partial² | partial² | partial² | all | partial² | partial² | — |
| `settleBandDeg` `demandDeg` `riseTime90` `settleTime` `overshootDeg` | partial² | **—** | partial² | **—** | settle/overshoot only | **—** | — |
| `meanTurnRateDegS` `deltaTAS` `deltaEnergyHeightM` | **—** | all | **—** | **—** | **—** | **—** | — |
| `stickFlipRate{P,R,Y}` `wobbleEpisodes{Bank,AzErr,RollRate,OutY,Aoa}` | all | **—** | **—** | all | all | **—** | — |
| `wobbleFreqHz*` `wobbleCoherence*` | rare²·⁶ | **—** | **—** | rare²·⁶ | rare²·⁶ | **—** | — |
| ~~`wobble{Episodes,FreqHz,Coherence}Out{R,P}`~~ | **DELETED v1.0.5 — gotcha 22.** Historical values only; a fresh index leaves them NULL |||||||
| `rollCmdMedian` `yawCmdMedian` `bothActivePct` `rollYawOpposedPct` `rollYawAllocFrac` `rollBlendMean` | all | **—** | **—** | **—** | **—** | **—** | — |
| `pitchAuthorityMedian` `pitchAuthorityAntiPhaseFrac` | **—** | **—** | **—** | **—** | 24 of 25 | **—** | — |

¹ era / missing column — see NULL idiom 2 and 3.  ² conditional on the segment's own shape (no
overshoot happened; the step was too short; `wobble_scan` only emits a frequency when it finds an
episode). Both are legitimate NULLs; `count()` them.
³ `fixedWindowOffDeg` is the mean `off` over a window **anchored at segment start** (7–8 s,
`scorecard.FIXED_WINDOW_START_S`), so it is NULL — with a reason in `skipped` — on any segment
shorter than 8 s. That is most `micro_step`/`az_step` segments and **every `oblique_step` before
R35**, whose legs are 8 s exactly (measurable) or shorter (not). It is also NULL when the window mean
lands under the resolution floor. ⁴ `settleTime95` is NULL when the segment never settles, which is
not rare and **not random**: over R35's 384 scorable 30 s legs it is NULL on 43%, and the censoring
tracks distance to the world origin (near lanes 192/192 settled, far lanes 26/192). `count()` it
beside `avg()` or you are averaging the survivors.
⁵ the three retreat metrics are withheld together, with a `NOT EXPOSED:` reason, on a segment whose
`off` never reverses by more than the resolution floor — i.e. one that sat on the floor for its whole
length. Everywhere else they publish. **`retreatDeg = 0` is not automatically good: read it with
`monotonicityIndex`** (gotcha 23). ⁶ `wobbleFreqHz*`/`wobbleCoherence*` are additionally withheld
when the settled window spans under 3 print quanta of that column (`scorecard.WOBBLE_MIN_QUANTA`,
gotcha 22) — on R40+R44 that withholds `wobbleCoherenceBank` on ~97% of segments, which is the
measurement, not a bug.

**Segment types with metric columns that do not exist yet**, because nothing has flown them:
`alpha_step` / `alpha_hold` (`aoaAboveCeilingPct`, `aoaCeilDeg`, `aoaPeakOverCeiling`,
`aoaRecoverActivePct`, `commandIntoCeilingPct`, `qSchedMin`, `gateMinUp`, `gateMinDn`),
`hover_hold` (`positionRMSM`, `driftRateMS`), `bobup` / `translate` (`demandM`, `overshootM`),
`transition` (`altExcursionM`). Those cards exist in `cards/` and have never been run — see
[cookbook Q10](#q10-which-grid-cells-have-we-never-flown--needs---cards-cards-first). `aoaAboveCeilingPct` is one
of scorecard's four RAIL_METRICS, so `segments.railed` already accounts for it; you just cannot
`SELECT` it today.

### The idiom this matrix exists to force

```sql
-- ALWAYS: count(metric) beside avg(metric), never avg() alone.
SELECT s.type, count(*) segs, count(s.meanTurnRateDegS) scored, avg(s.meanTurnRateDegS) mean
  FROM segments s GROUP BY 1;
```

`avg()` ignores NULLs. `count(*)` counts rows. If the two disagree, the mean is over a subset —
and a corpus-wide `avg(meanTurnRateDegS)` is 241 sustained turns hiding inside 7081 segments. The
`scored` column is the difference between an answer and a coincidence.

---

## The three NULL idioms

### 1. Sparse by segment type
Covered above. Filter `s.type = …` or `s.tag = …` **explicitly**; never let the GROUP BY decide for
you which types happened to have the column.

### 2. Recorder era — filter on `captures.n_cols`
The CSV grew from 38 to 64 columns across the corpus, and a metric needing a column that did not
exist yet is simply absent:

| `n_cols` | captures | mod versions | runs |
|---|---|---|---|
| 38 | 63 | (pre-run-tag) | — |
| 44 | 20 | 0.64.0 | R1 |
| 45 | 36 | 0.65.0–0.67.0 | R2, R3 |
| 54 | 2 | 0.69.0 | R10 |
| 56 | 25 | 0.71.0–0.76.0 | R11–R18 |
| 57 | 5 | 0.77.0 | R19 |
| 58 | 11 | 0.79.0 | R20, R21 |
| **64** | **1442** | 0.87.0–0.94.0 | R22–R32 |

```sql
-- The trap and the fix in one query: 423 old segments contribute nothing to this mean.
SELECT c.n_cols >= 64 modern, count(*) segs, count(s.blendRailPct) scored,
       round(avg(s.blendRailPct), 2) mean
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE s.excluded = 0 GROUP BY 1;
--  modern  segs  scored  mean
--  0       423   0       None      <- pre-v0.85: no bWt column, so no blendRailPct at all
--  1       5176  5176    5.57
```

**v1.1.0 adds `crash` (79):** crash protection, 0 to 1 how close to crashing, -1 when only a roll-over is refused; R181 and older do not have it.

**v1.0.11 adds four law-term columns (78):** `pErrTerm`, `coordPull`, `ffP`, `yawAssistW`. They are NULL on
every older capture, so filter `n_cols >= 78`. **Trap, unchanged:** the `assist` column is the GAME's
flight-assist flag. The yaw-assist weight that scales `coordPull` is `yawAssistW` (before v1.0.11, read
`yawWeak`; see R84).

`n_cols >= 64` is the practical "modern capture" filter. One caveat: `frameMs` exists from v0.86 but
**means the fixed step, not the frame, until v0.92.1** — captures from R22–R27 read a constant
16.70 ms. Filter `mod_version >= '0.92.1'` for anything about frame hitches.

### 3. Not-applicable vs not-measured — `segments.skipped`
When scorecard *could not* compute a metric it records why, as JSON, per segment. 423 segments carry
one today:

```sql
SELECT json_extract(s.skipped, '$.blendRailPct') why, count(*) n,
       group_concat(DISTINCT c.run_tag) runs
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE json_extract(s.skipped, '$.blendRailPct') IS NOT NULL GROUP BY 1;
--  missing column: bWt (pre-v0.85 capture)  423  R1,R2,R3,R10,…,R21
```

Reasons seen in the corpus: `missing column: bWt (pre-v0.85 capture)` (423),
`missing column(s): aoaGU/aoaGD` (63), `no cornerSpeed/gLimit on the '# fbw' header (pre-v0.55
capture)` (8), `segment too short (<2 samples)` (1). **A NULL metric with an entry in `skipped` is a
measurement that could not be taken; a NULL with no entry is a metric that does not apply.** Only the
first is worth chasing.

---

## The resolution floor — the trap that survives every NULL check

Every trap above is about a **missing** number. This one is about a number that is *present*,
*non-NULL*, printed to four decimals, and **is not a measurement**.

`off` is `Vector3.Angle(t.forward, aimDir)` — `acos(dot)` in float32, written `{off:0.00}`. Float32
spacing below `dot = 1.0` is `5.96e-8`, so the smallest non-zero angle it can return is
`sqrt(2·5.96e-8)` rad = **0.0198°**, and the first printed rung above zero is `0.02`. Proof rather
than inference: across 279k R35 oblique rows the value `0.01` **never occurs**, while `0.00` (43,285)
and `0.02` (15,122) both occur tens of thousands of times. `scorecard.OFF_FLOOR_DEG` (= 2 × that
quantum, 0.0396°) is the threshold below which an `off`-derived number carries no orderable signal.

**What it does to a ranking.** R35 (`oblique-6-dwell`, 30 s legs, six airframes flown on both a
near lane group and a far one — same batch, same card, only the distance to the world origin
differs) ranked by `terminalOffDeg`: near vs far Spearman **+0.03**. The same six cells ranked by
`rmsPointingErrorDeg`: **+1.00**. By the new `fixedWindowOffDeg`: **+1.00**. Terminal error was
ranking float grain — **94 of the 192 near-lane terminal windows read exactly 0.0000**, and three
airframes tied there.

```sql
-- The floor, in one query -- NEEDS A --rebuild first (three of these columns are newer than the db).
-- offFloorPct is the % of samples on the 0.00/0.02 rungs.
SELECT c.airframe, count(*) legs,
       sum(s.terminalOffDeg < 0.0396) at_floor, round(avg(s.offFloorPct),1) floor_pct,
       round(avg(s.terminalOffDeg),4) term, round(avg(s.fixedWindowOffDeg),4) fixedwin
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R35' AND s.type = 'oblique_step' AND s.railed = 0
 GROUP BY 1 ORDER BY fixedwin;
```

Reading rules, in order:

1. **`terminalOffDeg` is not deleted and not redefined** — 5,692 archived segments and every existing
   analysis key to it — but it is only a score when `terminalOffDeg >= 0.0396`. Below that, scorecard
   emits an `AT THE RESOLUTION FLOOR` warning into `segments.warnings`; **filter on the metric, never
   on that prose** (gotcha 9). On R35 it fires on 309 of 384 legs.
2. **`terminalOffDeg` is anchored at the segment END, so it is not one quantity across leg lengths.**
   An 8 s leg's terminal window scores a *mid-transient* and a 30 s leg's scores a settled residual.
   R35 settled no earlier than **9.0 s** on any of the 384 legs (median 15.5 s), i.e. every 8 s
   `oblique_step` in this corpus — 5,194 segments across 15 cards — ends before the response does.
   Use `fixedWindowOffDeg` to compare an 8 s batch with a 30 s one: R33-terminal vs R35-terminal
   correlates +0.10, R33-terminal vs R35-`fixedWindowOffDeg` +0.78.
3. **`settleTime95` is the metric `terminalOffDeg` was being used as a proxy for** — first `t` after
   which `off` stays inside `max(0.05°, 1.05 × terminalOffDeg)` for the rest of the segment, held at
   least 1 s. Its virtue is that on a leg that is still decaying it returns **NULL**, not a plausible
   wrong number. See matrix note ⁴ before averaging it.
4. `minOffDeg` is at the floor almost everywhere on modern captures (R35: five of six airframes
   average exactly 0.0000 on both lane groups). It answers "did it ever touch", not "how well".

---

## The six `sc_` twins — which one to join on

Six sidecar scalars duplicate a fixed column. **Always use the fixed one:**

| fixed (use this) | `sc_` twin | why the fixed one |
|---|---|---|
| `run_tag` | `sc_run` | `run_tag` is normalised `'R29'`; `sc_run` is the integer `29`. `WHERE sc_run = 'R29'` matches nothing |
| `mod_version` | `sc_modVersion` | comes from the CSV header, so it survives a **missing sidecar** |
| `session` | `sc_session` | same |
| `rec` | `sc_rec` | same, and it is typed INTEGER |
| `airframe` | `sc_jsonKey` | identical values (`airframe` is copied from it), but `airframe` is what's indexed and what `compare-runs.py` groups on |
| `utc` | `sc_utc` | same value; `utc` is the documented one |

**119 captures have no sidecar at all** (R1–R3 and the untagged legacy set): every `sc_*` is NULL
there, and so is `airframe`. `session` still works on all 119 and `mod_version`/`rec` on 56 of them,
because those come from the CSV header — the 63 oldest (`n_cols = 38`) predate the header carrying
them. `sc_csv` is the sidecar's own record of its CSV name — not a join key, use `file`.

---

## Cookbook

Every query below was **run against the live DB and works today** unless marked otherwise. Paste
them into `--query "…"` (read-only) or `sqlite3 debugtests/captures.db`.

`stdev(x)` and `median(x)` are registered by `index-captures.py` — SQLite ships neither. `stdev` is
the **SAMPLE** standard deviation (n−1), matching `compare-runs.py`'s `statistics.stdev` exactly, and
returns NULL below n=2. They are **not available in a bare `sqlite3` shell**; use `--query` for
anything using them.

#### Q1. Orientation — *works today*
```bash
python debugtests/index-captures.py --stats
python debugtests/index-captures.py --check          # every batch, flagged lanes only
```

#### Q2. Rank airframes by a metric within one batch — *works today*
```sql
SELECT c.airframe, count(s.terminalOffDeg) n, round(avg(s.terminalOffDeg),4) mean,
       round(stdev(s.terminalOffDeg),4) sd
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R29' AND s.type = 'oblique_step' AND s.railed = 0
 GROUP BY 1 ORDER BY mean;
--  trainer 192 0.0622 … SmallFighter1 192 0.2926 … Darkreach 30 2.605  <- n=30: the dead lane
```
**Swap the metric for `fixedWindowOffDeg` (or `rmsPointingErrorDeg`) before you believe an ordering
like that.** Several of those means are under the `off` column's 0.0396° resolution floor, where the
ranking is float grain — that is
[the trap this exact query walked into](#the-resolution-floor--the-trap-that-survives-every-null-check).

#### Q3. Does the effect hold across batches? — *works today*
```sql
SELECT c.run_tag, c.mod_version, count(s.terminalOffDeg) n,
       round(avg(s.terminalOffDeg),4) mean, round(median(s.terminalOffDeg),4) med
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE s.tag = 'obUL12' AND s.railed = 0
 GROUP BY 1,2 ORDER BY min(c.started);        -- ORDER BY started, NOT run_tag: 'R10' < 'R2'
```
`min(c.started)` is the only correct chronological order — run tags sort lexicographically.

#### Q4. A/B one lever inside a batch, by arm — *works today*
```sql
SELECT c.arm_knob, c.arm, s.tag, count(*) n, round(avg(s.terminalOffDeg),4) mean,
       round(stdev(s.terminalOffDeg),4) sd
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R31' AND c.airframe = 'Fighter1'
   AND c.arm IS NOT NULL AND s.excluded = 0 AND s.railed = 0
 GROUP BY 1,2,3 ORDER BY s.tag, c.arm;
```
`s.excluded = 0` is not optional — without it every `arm` window shows up as a row with `n=0` and a
NULL mean. Never pool across `airframe`: `compare-runs.py` refuses to, and so should you.

#### Q5. Noise floor per cell — *works today*
```sql
SELECT c.airframe, c.card, s.tag, count(*) n, round(avg(s.terminalOffDeg),4) mean,
       round(100.0*stdev(s.terminalOffDeg)/abs(avg(s.terminalOffDeg)),1) sd_pct
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R30' AND s.excluded = 0 AND s.railed = 0
 GROUP BY 1,2,3 HAVING n >= 3 ORDER BY sd_pct DESC;
```
This is the number an A/B has to beat. `--diff RUNA RUNB` is the two-run form.

#### Q6. Railed cells — where a gain change physically cannot move anything — *works today*
```sql
SELECT c.run_tag, c.airframe, s.tag, count(*) n,
       round(avg(s.bankClampActivePct),1) bank, round(avg(s.turnRateCapActivePct),1) turn
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE s.railed = 1 GROUP BY 1,2,3 ORDER BY n DESC LIMIT 20;
```

#### Q7. ~~Slack segments — the law, not the airframe, is the limit~~ — **REMOVED (v0.99.1). Does not work; do not restore.**
Both the `slack` flag and `authorityUsedFrac` were **deleted** from `scorecard.py`. The query below
is kept only so nobody re-derives it from scratch:
```sql
-- DEAD. authorityUsedFrac and slack are no longer written. Returns nothing on a fresh index.
-- SELECT c.run_tag, c.airframe, s.tag, count(*) n, round(avg(s.authorityUsedFrac),3) used
--   FROM segments s JOIN captures c ON c.id = s.capture_id  WHERE s.slack = 1 GROUP BY 1,2,3;
```
**Why it was deleted rather than re-thresholded:** `authorityUsedFrac` was `mean|bank| / maxBank` —
a bank-angle ratio, not a fraction of authority. It read **0.977–1.084** on R39 `alpha_hold`, i.e.
a "fraction used" above 1.0, which is the tell that the apparatus was never connected to the
quantity. It fired 8 times in 9,137 segments in its whole life, all 8 in one cell.
**The gap is still real: nothing in the corpus detects "the law is leaving authority unused."**
A replacement needs a normalizer of the form `omega_target = min(omega_avail, off/tau)` —
`LAW-CHARACTERIZATION.md` §7 #36. See `R40-metric-repair.md` and `LAW-WEAKNESS-MAP.md` W5.

#### Q8. Why is this metric NULL? — *works today*
```sql
SELECT json_extract(s.skipped, '$.blendRailPct') why, count(*) n,
       group_concat(DISTINCT c.run_tag) runs
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE json_extract(s.skipped, '$.blendRailPct') IS NOT NULL GROUP BY 1;
```

#### Q9. Entry-condition provenance across batches — *works today*
```sql
SELECT run_tag, count(*) n, round(avg(entry_snapBackM),1) snapback,
       round(max(entry_snapBackM),1) worst
  FROM captures WHERE entry_snapBackM IS NOT NULL GROUP BY 1 ORDER BY worst DESC;
```
`entry_*` is what the per-replicate reset had to undo. A batch whose `snapBackM` is climbing is a
batch whose replicates were drifting further apart before each reset.

> **`entry_snapBackM = 0` is a stratum, not a reading — filter it out of any A/B.** The FIRST placement
> of a lane is the one that *captures* the run anchor, so it cannot snap back to it: it writes back the
> speed and altitude the aircraft already had and the replicate flies from the spawn state, while every
> later replicate arrives teleported and decelerated. `ArmOf` is `((i+1)>>1)&1`, so index 0 is **arm 0
> on every ABBA card ever flown** — the stratum is 12.5% of one arm and 0% of the other. On R41
> `e1-below-suppress`/`FastBomber1` that single capture turned a 0.2% null into an apparent **30% knob
> effect** (`LAW-LEDGER.md` X27). **Add `AND entry_snapBackM <> 0` to any
> query that groups by `arm`.** `compare-runs.py` does this for you; raw SQL does not.
> `NULL` is different again — no `# entry` line at all, i.e. an ungated card — and means *unknown*,
> not zero.

#### Q10. Which grid cells have we NEVER flown? — *needs `--cards cards/` first*
```bash
python debugtests/index-captures.py --cards cards/
```
```sql
SELECT ca.card, group_concat(ca.airframe) never_flown
  FROM card_airframes ca
  LEFT JOIN captures c ON c.card = ca.card AND c.airframe = ca.airframe
 WHERE c.id IS NULL GROUP BY 1 ORDER BY 1;
--  alpha-steps   Fighter1,Multirole1,SmallFighter1,trainer,VTOLTrainer1,EW1,FastBomber1,Darkreach
--  oblique-05    CAS1,COIN
```

#### Q11. Frame hitches — *needs `--with-rows`; only R40 is materialized today*
```bash
python debugtests/index-captures.py --with-rows R40
```
```sql
SELECT c.run_tag, c.airframe, r.segTag, count(*) rows_over_25ms, round(max(r.frameMs),1) worst
  FROM rows r JOIN captures c ON c.id = r.capture_id
 WHERE r.frameMs > 25 GROUP BY 1,2,3 ORDER BY rows_over_25ms DESC;
```
Only meaningful for `mod_version >= '0.92.1'` — before that `frameMs` recorded the fixed step, a
constant. The drone launch stagger exists precisely so a hitch does not land on the same segment in
every lane; this is how you check it did not.

#### Q12. What did a card pin for itself? — *works, and returns 340 captures over 9 cards*
```sql
SELECT run_tag, card, count(*) n, ov_note FROM captures
 WHERE ov_note IS NOT NULL GROUP BY 1,2,4;
```
~~Empty because no shipped card uses `config`.~~ **Corrected 2026-08-02 — this is now the record of
record for what a card actually pinned**, since THE TEST CARD OWNS EVERY RUN PARAMETER (`CLAUDE.md`
conventions). `alpha-pullup` 73 captures, `oblique-6-dwell-t040`/`-t100` 64 each, `stol-steps` /
`stol-sweep` 36 each, `place-noop` 24, `rotor-transition` 16, `hs-hold` 15, `place-deflect` 12. **Read
it before believing any `# config` line**: `ov_*` is what the card pinned, `config` is what the law ran
with, and where a card declares a knob the card wins.

#### Q13. Which columns can I even select? — *works today*
```bash
python debugtests/index-captures.py --query "SELECT * FROM segments LIMIT 0" --format csv
python debugtests/index-captures.py --query "SELECT * FROM captures LIMIT 0" --format csv
```

---

## `--query` behaviour

- **Read-only by default** (`file:…?mode=ro`). A write is refused with a line naming `--write`, not a
  traceback. The db costs ~30 s over 344 MB to rebuild; a mistyped query should not be able to cost
  that.
- **`--format table|csv|json`** — `csv` and `json` are the machine-readable forms.
- **`--limit N`** — default 1000, `0` for no cap. Truncation prints a loud `*** TRUNCATED` line on
  stderr; a silently truncated result set is a wrong answer that looks right.

## Gotchas, condensed

1. `avg()` without `count()` beside it — the whole of rule 2.
2. `ORDER BY run_tag` — lexicographic, so `R10 < R2`. Use `min(started)`.
3. Forgetting `s.excluded = 0` — 1482 `arm` windows with no metrics, silently in your GROUP BY.
4. Forgetting `s.railed = 0` — 285 segments whose numbers are limits, not scores.
5. Pooling across `airframe` — `compare-runs.py` refuses to; the grouping is `(airframe, card, tag)`.
6. `s.tag` alone as a key — tags are unique per card **by convention only**, and it already leaks
   (`hover`/`bobup` are shared by the rotor disk cards and the built-in `rotorcraft-v2`). Group by
   `(card, tag)`.
7. `sc_maxSpeed` is a normalizer (flat 600). Use `sc_infoMaxSpeed`.
8. `aircraft` is the unit name, `airframe` is the jsonKey. Group on `airframe`.
9. Matching on `segments.warnings` prose instead of the `railed`/`unknown_tag` flags — a
   reword away from silently marking the corpus clean. (`slack` is **dead**, see Q7 — a
   `WHERE slack = 1` now marks the corpus clean by construction.)
9b. **`WHERE dmgFrac = 0` as "undamaged" — it selects EVERYTHING and is the sharpest live instance
   of the zero-vs-never-measured trap.** The column is a guaranteed constant: **641,555 rows, 0
   non-zero, against 8 known damage aborts.** The recorder writes the row *after* the abort check,
   so a damaged replicate's damage is never written. The real damage signal is **the abort itself
   and the truncated capture** (`# stop` reason), plus the sidecar's `detachedRatioAtStart`. Four
   analyses have already been misled by this constant. Fix is `LAW-CHARACTERIZATION.md` §7 (Tier 1e:
   write the row before the abort check).
10. Assuming a metric column exists. It is created only when some capture produced it; `no such
    column` means "never flown", not "typo".
11. Ranking anything on `terminalOffDeg` without checking it is above `0.0396` — the `off` column's
    resolution floor. It is non-NULL, four decimals wide, and orders nothing;
    [see above](#the-resolution-floor--the-trap-that-survives-every-null-check). Same query, same
    trap, pooling an 8 s leg with a 30 s one: that column is anchored at the segment END, so it is
    two different quantities. Use `fixedWindowOffDeg` / `settleTime95`.
12. Comparing replicate spread across batches without checking `gJitterG` first. The game's world
    origin follows the OPERATOR'S CAMERA (`OriginShift`, decompile `:19365`), and a lane's physics
    jitter — which is the dominant term in `terminalOffDeg` scatter (r = 0.886 over 9 lanes,
    the R33 batch; `LAW-LEDGER.md` I8) — moves with it, **mid-batch, without warning and in opposite directions on
    different lanes**. Check the per-*replicate* series, not the mean: R33's flip is invisible in a
    lane average. A noise floor quoted without its `gJitterG` is one session's camera position.
13. **`settleTime95 = 0.0` on a MONOTONE DIVERGENCE — it reads as "settled instantly" and it is the
    opposite.** The band is `max(0.05, 1.05 × terminalOffDeg)` held to the segment end
    (`scorecard.SETTLE95_FRAC`), and `terminalOffDeg` is anchored at that end — so on a leg whose `off`
    ramps monotonically UP to its own maximum, every earlier sample is inside 1.05× that maximum and
    the metric returns **0.0**. Live instance: R41 `AttackHelo1 · rotor-bistab` returned
    `settleTime95` **0.0 / 0.0 / 0.9 / 1.6** on the four legs where `|azErr|` grew to 19–30° and the
    pedal railed 66% of samples; the same cells in R42, which genuinely converge, return **7.4–24.9**.
    The censoring the metric was designed for (NULL on a still-decaying leg) only catches a
    *decaying* tail. **`settleTime95` near 0 with a large `fixedWindowOffDeg` is a divergence, not a
    fast settle** — read the pair, never the one.
14. **`aoaPeakDeg` / `aoaLimiterActivePct` / `gPeak` are meaningless on ANY rotorcraft segment**, not
    just the slowest. `aoa` is the angle of a near-zero velocity vector off the nose, so it is noise
    amplified: across all 28 R42 rotorcraft cells `aoaPeakDeg` averages **68–177°**, including 143–177°
    on the yaw legs. They are non-NULL, plausibly formatted, and in the generic metric block that
    applies to every type — so nothing filters them out for you. Filter `airframe NOT IN
    ('AttackHelo1','UtilityHelo1','QuadVTOL1')` for anything AoA-derived, and see
    `LAW-CHARACTERIZATION.md` §7 Tier 2.
15. **Trusting a knob's SHIPPED default over the capture's own `# config` line.** `Cfg` values persist
    in `<game>/BepInEx/config/com.no.wtmouseaim.cfg` and drift silently across versions. R41 flew its
    entire rotorcraft batch on `heliFwd=150 heliHover=40` — a **v0.43** pair, 39 versions stale —
    while every doc quoted the shipped 60/20, and that alone produced a published law verdict
    (`AttackHelo1` diverges) which R42 retracted (`LAW-LEDGER.md` X29). The `config` column is the
    capture's own record of the levers **as flown**; a two-batch comparison must diff it first:
    `SELECT run_tag, count(*), config FROM captures WHERE run_tag IN (...) GROUP BY 1,3`.
    **The same trap one level up: `cards/*.json` in the repo is not the card that flew.** The grid is
    copied into `<game>/BepInEx/config/wtmouseaim-cards` **by hand**, so the deployed copy can be
    older *or newer* than the batch. R44 is the worked example — `q-hi-300`/`q-lo-300` flew **4 lanes /
    20 captures** off their airframe list because the card carried no `count` at the time; `count: 12`
    was committed four minutes *after* the batch ended and re-deployed three minutes after that, so
    both the repo file and the deployed file now claim a 12-lane / 60-capture card that has never run.
    `check-card.py`'s cost estimate reads the same field and will quote the number that did not fly.
    **What flew is in `LogOutput.log`, on the launch line** — `[drone] card '<name>' (…): airframe …
    [card], N drone(s) [card '<name>' count | airframe list (K named)]` — and it names the *source* of
    every value, which is the whole reason that line prints. Cross-check against the corpus with
    `SELECT card, count(DISTINCT drone) lanes, count(*) caps FROM captures WHERE run_tag = '…' GROUP BY 1`.

16. **Reading `entry_alt_from` as the altitude a capture FLEW.** It is where the drone was *before*
    placement; `entry_alt_to` is where the card put it, and that is always the card's own `startAlt`.
    `Drone/DroneAltDeckM` splits the fleet across two **spawn** decks, and placement then collapses
    them: across R41 + R42 + R43 every card has **exactly one distinct `entry_alt_to`**, while
    `entry_alt_from` spans thousands of metres. R43's `hs-hold` was designed around a 2500 m vs 5500 m
    q contrast and all 12 valid captures flew **4000 m** (`LAW-LEDGER.md` **X32**). So there is no
    altitude factor anywhere in the corpus, and `alt` is the column to group on if you want the one
    that was flown:
    `SELECT run_tag, card, count(DISTINCT CAST(entry_alt_to AS INT)) FROM captures GROUP BY 1,2`
    returns 1 for every row in the table today. Corollary: **on a fixed-`startAlt` card the only q
    lever is speed**, and speed is set per-airframe by `startSpeedCorner`, so q comes out confounded
    with airframe unless the card crosses it some other way.

17. **A capture that died inside its `arm` window still has `segments` rows, so a capture-count or a
    segment-count reports data that does not exist.** `excluded = 1` segments carry **no metrics at
    all** by construction (`type = 'arm'`), so `count(*)` over `captures` or over `segments` counts
    them exactly like a scored capture and the query returns a plausible small-n instead of zero.
    R44's `rotor-weathervane-60` is the worked example: 2 captures, 76 and 27 rows (1.5 s / 0.5 s of
    a 186 s card), **one `arm` segment each plus one stray `unsegmented` row, and zero scored
    segments** — the game was closed before the card left its settling window. Reading "2 captures"
    as "an underpowered sample" rather than "no sample" is the whole trap; there was nothing to be
    underpowered *with*. Always qualify:
    ```sql
    -- captures that actually produced SCORED data, not merely rows
    SELECT ca.card, count(DISTINCT ca.id) caps, count(*) scored_segs
      FROM captures ca JOIN segments s ON s.capture_id = ca.id
     WHERE ca.run_tag = 'R44' AND s.excluded = 0 GROUP BY 1;
    ```
    Two cheap corroborating tells on the same rows: `captures.stop` is **NULL** when the footer never
    got written (a truncated run), and `captures.arm` is NULL on the anchor replicate anyway
    (`LAW-LEDGER.md` **X27**), so a truncated card very often leaves behind *only* anchor replicates —
    i.e. the surviving captures are the ones that were armed as neither arm.

18. **`sd(outR)` in a settled tail is a COUNT OF PRINT QUANTA, not an amplitude — the stick columns
    have a resolution floor of their own, and it is coarser than `off`'s.** `outP`/`outR`/`outY` are
    written `{0.000}` (`Recording.cs:590`), so the quantum is **1e-3 of full stick**. In R44's
    `q-hi-300`/`q-lo-300` settled tails (t ≥ 10 s of a 20 s `fine_track`, 6 410 rows) `outR` occupies
    **14 distinct values** on the high-q card and 32 on the low-q one, spanning ±0.007 / ±0.009, with
    **~34% of samples reading exactly `0.000`**; per-cell `sd` is **0.0010–0.0021 — one to two
    quanta.** A between-condition difference of 0.0002 is a fifth of a print step and orders nothing,
    exactly as `terminalOffDeg` below 0.0396° orders nothing (gotcha 11). **`stickFlipRate{P,R,Y}` is
    the same floor after a sign test:** every one of those 40 segments scored `stickFlipRateR` = 0.05
    or 0.10 — literally **1 or 2 sign changes in 20 s**, one of which is the commanded reversal — and
    the two cards' means are *identical to four decimals* (0.0564 vs 0.0564, n=32 each).
    **Both were R43's evidence for the q-dependence of the roll constants; its quoted `outR` sd range
    0.0007–0.0045 is 0.7–4.5 quanta, the low end sub-quantum** (`LAW-LEDGER.md` **X34**). Rules:
    - Below ~0.01 of stick, use a **physical** column instead — `rollRate` is also `{0.000}` but in
      rad/s, so the same motion occupies 46–63 codes rather than 14, i.e. ~4× the usable resolution.
    - `wobbleEpisodes*` = 0 and `wobbleFreqHz*` = NULL are the *correct* readings on such a signal,
      not a null result to report; the detector is refusing to fit noise.
    - `count(DISTINCT r.outR)` over the window you are about to take an `sd` of is the one-line check.

19. **`replicate` is COMPUTED per `(session, drone, card)`, and a lane RESPAWN gets a NEW `drone`
    id** — so every retry after a fatal abort restarts the count and reads `replicate = 1`. R44's 27
    `FastBomber1` placement kills are all `replicate = 1` and that is **not** evidence that only the
    anchor replicate is affected; it is 9 lanes × 3 spawn attempts, each attempt a fresh `drone`.
    The log line that goes with it (`suite ended with 1 of 5 replicate(s) ABORTED`) is the same
    artefact read from the other side: a fatal abort ends the suite, so the tally is always *one*
    aborted out of however many the queue held. **`entry_respawn` is the column that tells them
    apart** (NULL = first spawn, 1/2 = retry), and the physically meaningful "is this an anchor
    placement" test is `entry_snapBackM = 0`, never `replicate = 1`:
    ```sql
    SELECT card, drone, replicate, entry_respawn, entry_snapBackM, aborted
      FROM captures WHERE run_tag = 'R44' AND airframe = 'FastBomber1' ORDER BY rec;
    ```

20. **`targetBank` (CSV column 8) IS A DEAD COLUMN and it disagrees with the live one 4–18% of the
    time.** It is the REMOVED Legacy law's bank target: `ApplyEvolvedLegacy` — the only fixed-wing law
    since v0.60 — has never read it, computes its own `tBankE = Clamp(bankTR, ±MaxBank)` and flies
    that. The column is still written, still four decimals wide, and still looks like the outer loop's
    command. Rows where the dead column reads < 0.05° while the live `tBankE` reads > 2°:

    | card | mean \|targetBank\| (dead) | mean \|tBankE\| (live) | rows dead<0.05 AND live>2 |
    |---|---|---|---|
    | `place-390` | 0.45 | 2.38 | **17.6%** |
    | `place-375` | 0.41 | 2.07 | **11.7%** |
    | `oblique-6-c` | 2.61 | 3.37 | **11.3%** |
    | `place-300` | 0.37 | 1.71 | 7.7% |
    | `place-deflect` | 56.45 | 20.32 | 0% (2.8× the other way) |

    **This has already produced a published wrong inference:** `LAW-LEDGER.md` **O11**'s field
    evidence — *"over a 22.7 s hold, `targetBank` mean −0.162°, i.e. the outer loop commanding
    nothing, while the inner servo swings ±0.5 stick"* — reads the dead column, and "the outer loop
    was commanding nothing" is exactly the artefact it manufactures on 4–18% of rows. Re-derive that
    claim on `tBankE` before building on it.
    - **Demand** (was the clamp active?) → **`bankTR`**, which is what `scorecard.bankClampActivePct`
      has read since R40; that metric's docstring carries the three-regime proof that `targetBank` is
      **not salvageable** (in two of its three regimes it carries no clamp information at all, and
      inverting the third needs `hdgConf`, which is not a recorded column).
    - **Target actually flown** (lag, tracking) → **`tBankE`**.
    - `scorecard.py` derives **no** metric from `targetBank` today and its selftest pins that.
      `analyze-wobble.py`'s two readers were repointed in v1.0.5 (`bankTR clamped %`,
      `bank lags tBankE by`); the `--digest` signal list still plots it, deliberately, because a
      digest is a picture of what the recorder wrote.

21. **EVERY FREQUENCY IN THIS DATABASE COMES OFF A 16 Hz SERIES DECIMATED FROM A 60 Hz LOOP WITH NO
    ANTI-ALIAS FILTER. Nyquist is 8 Hz, and above ~1.5 Hz the estimator can only report a COMB.**
    `Cfg.RecordRateHz = 20` and `Recording.cs:533` is a bare time-throttle (`minDt = 1/RecordRateHz`,
    instantaneous values, no averaging) — a pure decimator. Measured over all 242,067 materialized
    rows: `frameMs` mean **16.721 ms (59.8 Hz loop)**, and the inter-sample gap is **not uniform** —
    60,770 gaps of 0.050 s against 180,953 of 0.066–0.067 s, a repeating 3-sample cycle whose mean is
    exactly **0.0625 s = 16.0 Hz**. Three consequences, and the third is the one nobody had written
    down:
    - **Anything above 8 Hz folds into the reported band with nothing flagging it.** A 10 Hz actuator
      mode reports as 6 Hz. The loop runs at 59.8 Hz, so modes up to ~30 Hz exist physically.
    - **Rate-limiter saturation shorter than 62.5 ms is invisible**, so `stickRailPct*` and every
      railed-interval count is a **lower bound of unknown tightness**, not a count. `stickFlipRate*`
      counts sign changes in a 16 Hz series and cannot tell a 3 Hz oscillation from a 13 Hz one.
    - **The autocorrelation lag is an integer number of samples, so the frequencies that can be
      REPORTED are quantised to `1/(k·0.0625)`** — spacing `Δf ≈ f²·dt`, i.e. **6% at 1 Hz, 12% at
      1.9 Hz, 17% at 2.7 Hz**. The corpus shows the comb directly: 2,706 published `wobbleFreqHz*`
      values pile onto 2.29 (k=7), 2.67 (k=6) and 3.20 (k=5) Hz with **empty bins between them**. So
      the *"2.1–2.7 Hz cluster"* is not a cluster — it is the two lowest available lags in that band,
      and 176 of those values sit on 2.67 Hz, which is also **half the 5.33 Hz sample-clock pattern**.
      Treat any reported frequency above ~1.5 Hz as "somewhere in this decade", never as a
      measurement. Below ~1 Hz the comb is dense and the numbers are fine (56.6% of published values
      are under 1 Hz).
    - **Verdict for a describing-function test.** A predicted ~1.9 Hz onset can be *detected* (inside
      the band, well clear of DC) but cannot be *confirmed to a frequency*: the instrument can only
      return 1.78 or 2.00 Hz. **If the prediction is the point, raise `Cfg.RecordRateHz` from 20 to
      50–60 first** — one default, no code, Nyquist moves to 25–30 Hz and the comb at 1.9 Hz tightens
      from 12% to ~3%. Cost is ~3.7× the rows and CSV bytes. Learning this after the batch flies
      would cost the batch.

22. **The `outR`/`outP` settled-window oscillation metrics were DELETED (v1.0.5), and every
    surviving one is now gated on the column's print quantum.** This is gotcha 18 turned into code.
    Measured over the ~700 settled windows of R40+R44, sd in units of the column's own print step:
    `outR` **1.18** (median 6 distinct codes per window), `outP` 1.47, `pitchRate` 1.41, `bank` 2.49,
    `yawRate` 3.39, `azErr` 3.62, `rollRate` **4.88** (21 codes), `outY` 5.46, `aoa` 44.3. The tell
    that this was not academic: **`outR` published a confident `wobbleFreqHz` on 15.1% of segments —
    the second-highest rate of any signal, above every physical one** — while 83.9% of its windows
    spanned under 3 quanta. An autocorrelation will always find a period in a signal dithering between
    two codes.
    - **Rescued onto a physical column:** `outR` → **`rollRate`** (achieved roll rate, 4× the usable
      resolution, and the only signal that moved coherently in R44's crossed-q pair).
    - **Deleted with no replacement:** `outP`. Its rate twin `pitchRate` measures 1.41 quanta, *worse*
      than `outP` itself, so the pitch axis has no adequately-resolved settled-window signal. It is
      not uncovered: `aoa` (44 quanta) is in the list and `pitchAuthority*` answers the relay question.
    - **Kept:** `outY` (5.46 quanta — these cards put the command in the yaw channel) and
      `stickFlipRate{P,R,Y}`, whose 0.05 dead-band is **50** print quanta. What `stickFlipRate*`
      cannot do is separate two quiet segments — R44's two cards both scored 0.0564 to four decimals.
    - **The general guard:** `wobbleFreqHz*`/`wobbleCoherence*` are withheld with a `NOT EXPOSED:`
      reason whenever the settled window's sd is under `scorecard.WOBBLE_MIN_QUANTA` (3) print steps.
      This is what makes the *replacement* trustworthy rather than swapping one under-resolved column
      for another: it withholds `wobbleCoherenceBank` on ~97% of R40+R44 segments, because `bank` at
      `{0.0}` is 2.49 quanta in a fine tail.

23. **`retreatDeg = 0` is not "it converged" — read it with `monotonicityIndex`.** The three v1.0.5
    retreat metrics (backlog **#33**) answer *"does the nose ever move AWAY from the commanded
    direction"* off the `off` series. The entry transient is excluded by dropping the leading run of
    SHRINKING rises (a transient is a decay), which is what makes the metric mean anything — but it
    also means **a single monotone divergence is one rise with nothing before it, so it cannot be
    shown to be non-decaying and scores `retreatDeg` 0.0 / 0 episodes.** `monotonicityIndex`
    (net progress ÷ gross zigzag path, [−1, 1]) is the one that goes **negative** there. That is the
    same shape gotcha 13 catches from the other side, and the pair separates them cleanly on real
    captures: R41 `rotor-bistab`/`AttackHelo1` scores `monotonicityIndex` **−0.061, negative on 46 of
    56 legs**, against R42's converging twins at **+0.411, negative on 6 of 56** — while
    `settleTime95` says R41 "settled" in **3.7 s** and R42 in **13.8 s**, i.e. exactly backwards.
    Validation against `LAW-LEDGER.md` **S5**: over the 15 archived `elDn`/`elUp` capture pairs, every
    one of the 15 converging `elUp` legs scores **exactly 0.000° / 0 episodes**, against
    **3.09 ± 3.12° on their `elDn` twins** (8 of 15 non-zero, mean 5.79° among those; the 7 zeros are
    the v0.72/R13-era `elDn` legs, which really did converge — the limit cycle appears from v0.73 on).

24. **A per-leg metric is NOT independent of the leg before it, and the direction is in the tag.**
    `_pitchEff` latches (see `pEffEntry`), so every leg enters carrying the previous leg's terminal
    value — the `arm` window latches ~0.749 before the first scored leg begins, and the latched value
    is **direction-dependent**: `Multirole1` 0.465 DOWN vs 0.740 UP, `SmallFighter1` 0.519 vs 0.760.
    A real capture reads `pEffEntry` 0.608 / 0.523 / 0.523 / 0.586 across its four legs. Two rules:
    - **Never pool across leg tags.** Nothing in the tooling does it for you and nothing does it to
      you: `scorecard.py` scores per segment, and both `index-captures.py --diff` and `compare-runs.py`
      group by `(airframe, card, tag)`. Direction is encoded in the tag itself (`obDR6` vs `obUL6`),
      so grouping by tag preserves it. The only place pooling happens is hand-written SQL — i.e.
      gotcha 1 and rule 2, now load-bearing for the `PitchEffRelax` A/B.
    - **Watch `pEffTrendPerS` beside `stickFlipRateP`.** Inside a rail-to-rail relay the measuring
      gate reopens at every zero crossing (~0.1 s against a 1.0 s release tau), so a *relaxing*
      estimator can ratchet UP during an oscillation instead of between legs. Positive trend on a leg
      with a high flip rate means the arm is adding energy to a cycle, not removing a de-rating.

25. **A SINGLE-PASS CARD ALIASES "preceding leg" WITH "current tag" — so you cannot control for both.**
    Every `oblique-*` card except the fwd/rev pair flies a fixed leg order once per capture (`repeat`
    counts *replicates*, not passes), so each tag has exactly one predecessor and one slot. The
    one-line check, which returns `1` for every tag on such a card:
    ```sql
    WITH t AS (SELECT s.capture_id cid, s.seg_index si, s.tag,
                      LAG(s.tag) OVER (PARTITION BY s.capture_id ORDER BY s.seg_index) prev
                 FROM segments s JOIN captures c ON c.id = s.capture_id
                WHERE c.card = :card)
    SELECT tag, count(DISTINCT prev) n_predecessors, count(DISTINCT si) n_slots
      FROM t WHERE prev IS NOT NULL GROUP BY 1;
    ```
    "Controlling for the current leg's tag" therefore removes **100 %** of the predecessor variance,
    and no amount of `n` fixes it — it is aliasing, not power. This killed the first stated test of
    the filter-carry-over hypothesis, which had been written against `oblique-6-c`.
    **The corpus contains exactly one design that IS identified:** `oblique-12-fwd` / `oblique-12-rev`
    (R30 n=48, R31 n=96) fly the same diamond in reversed order, so two tags keep their predecessor
    across the swap (they are the placebo) and two change it. That crossing is what produced `D14`,
    and it is reusable for any question of the form "does what happened *before* this leg matter?" —
    not just direction. Ledger `D14`, `L18`, `L8`.

26. **A DILUTION FIGURE IS ONLY MEANINGFUL ON THE CARD THE CONTRAST ACTUALLY FLEW.** Ledger `X36`.
    A claim that "73.4 % of the flagship card sits below the `azTR` presence gate, so every
    turn-rate-path A/B was ~4× diluted" was arithmetically exact and completely wrong: `oblique-6-c`
    carries `"armToggle": "none"` and `arm` is NULL on all 304 of its captures. The turn-rate A/Bs
    flew on `e2-rel-turn-lead` and `e3-marker-ff` — sustained sweeps where the gate is **open on
    99.6–99.7 %** of scored rows, and where the restricted re-cut is identical to four decimals
    (dilution **1.004×**). **Before quoting an exposure or dilution number, run
    `SELECT DISTINCT card, arm_knob FROM captures WHERE arm IS NOT NULL`** and check the claim
    against *those* cards. This is the third finding of this shape in the corpus (`X12`, the
    `BelowAlignSuppress` validation gap, and now this), which is why it is a gotcha and not a
    footnote.
27. **The `g` column (and `gPeak`, `gSustained`, `gJitterG`, sd(g)) is |ACCELERATION|/9.81, NOT load
    factor.** `Aircraft.LocalSimFixedUpdate` sets `gForce` from the magnitude of the cockpit's velocity
    change per step. Gravity is not removed or added back, so steady wings-level flight reads ~0, not 1,
    a level turn reads tan(bank), not 1/cos(bank), and a push and a pull both read positive. Never infer
    pull direction, 1 g flight or a g-limit margin from it.
