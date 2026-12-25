# `captures.db`: the flight database

Every recorded flight, scored and searchable: **25,969 captures, 149,567 segments, 170 batches** (2026-12-25; `--stats` says what is in it now).
It is git-ignored, 13 GB and **not rebuildable**: 3,351 captures have no CSV any more. Never delete it. `--rebuild` is safe (it re-reads the CSVs it finds and
keeps every other capture) but takes hours and drops the raw `rows` of what it re-reads.

```bash
python debugtests/index-captures.py "<game>/BepInEx"   # add new captures, 0.3 s when nothing is new
python debugtests/index-captures.py --stats            # what is in here
python debugtests/index-captures.py --check R180       # is that batch complete and intact?
python debugtests/index-captures.py --diff R179 R180   # two batches, per airframe, card and tag
python debugtests/index-captures.py --query "SELECT ..."   # read-only; --format csv|json, --limit 0 for all
```

**Every trap in here returns a plausible number, not an error.** Before you write SQL, read the three rules, your metric's row in the matrix, and the traps.
The older, longer version with every batch's story: `git show v1.3.0:debugtests/CAPTURES-DB.md`.

## The three rules
1. **Every metric comes from `scorecard.py`.** Do not fix a number with SQL; fix it there and re-index.
2. **Metrics exist only for some segment types.** Always put `count(metric)` beside `avg(metric)`: `avg` skips NULLs without saying so.
3. **A number can be present and still be noise.** `off` cannot resolve under 0.0396° (see [the floor](#the-resolution-floor)).

Run `--check` before you trust a batch: a lane that died early shows up nowhere else.

## Batches: what flew, and where the finding is
- **R54 and later:** the row in `pipeline/queue.json` whose `run` names it: the question, the cards and the verdict.
- **What a batch flew, from the data:**
  `SELECT card, mod_version, arm_knob, count(*), count(DISTINCT airframe) FROM captures WHERE run_tag='R60' GROUP BY 1,2,3`
- **Older batches**, and old citations such as `R39-rotor 1d` or `R28-FINDINGS.md` in code and cards (their inner numbering is gone):

| batch | version | what flew | findings in `LAW-LEDGER.md` |
|---|---|---|---|
| R21 | 0.83 | sustained turn, 10 replicates | S1-S3, X8, L7 |
| R22-R25 | 0.87-0.89 | instrument checks A-D | I1-I3, X3, X4, X11 |
| R26, R27 | 0.90-0.92 | first drone batches | I4, X7 |
| R28 | 0.93 | `oblique-12-*`, 8 airframes | D1, D10, I6, I7, L10, X10, X13, X14 |
| R29 | 0.93 | `oblique-*`, 10 airframes | D1, D5, G1-G7, L1, L9, L11, X13, X15, O2 |
| R30 | 0.94 | `oblique-12` forwards and backwards | D2-D4, L8, X10 |
| R31 | 0.94 | `BelowAlignSuppress`, 2 cards, **confounded** | D8-D12, I5, X12 |
| R32 | 0.95 | `darkreach-05` | K1-K5, P1-P3, L3-L5, X1, X2, X17, X18 |
| R33 | 0.96.0 | `oblique-6-c` | G2, G4, K6, L6, O4 |
| R35-R37 | 0.96.2-0.97.2 | `oblique-6-dwell`, `alpha-steps` | I8-I10 |
| R39 | 0.98.1 | five cards, rotor, STOL | G8, X19, X20, K7, X21, D13, A1, X22, X23, N1, X24, H1, H2, X25 |
| R40 | 0.99.1 | `alpha-pullup`, `place-*`; metrics repaired | N2, X26 |
| R41 | 1.0.0 | seven fixed-wing cards, three rotor | A1, A2, H3-H5, I11, X27 |
| R42 | 1.0.1 | the rotor cards again, right config | H6, H7, L15, X29-X31, O13, O14 |
| R43 | 1.0.3 | `hs-hold`, 250-500 m/s | O11, X32 |
| R44 | 1.0.3 | control, `q-hi`/`q-lo`, tilt, weathervane, placement ladder | G9, X34, O13, H7, I12, X33 |
| R46, R47 | 1.0.7 | control on game 0.35: **flew simple physics**, unusable | I13 |
| R48, R49 | 1.0.7 | control on 0.35, repeated: the baseline (all cells within 0.95-1.09x) | G10 |
| R50, R52, R53 | 1.0.7 | time scale 2x, 3x, 4x: 3x is certified, 4x is not | |
| R51 | 1.0.7 | one-site turn-rate refactor: flies as before | |

Flown by hand, not in the queue: R58 (`L21`), R108 (`L59`), R154 (`L83`), R181 (`L89`). R115 checked the hidden window, R185 game 0.35.4 (flies as before).
The Discord v0.68 recordings: `X28`, `O11`.

**Where a new result goes:** the queue row. A changed belief also changes its ledger line, a trap goes in the list below. No new files.
Archive the CSVs with `index-captures.py "<game>/BepInEx" --archive debugtests/archive --run R<n>`.

## Tables

### `captures`: one row per CSV
| column | type | provenance |
|---|---|---|
| `id` | INTEGER PK | synthetic |
| `file` | TEXT UNIQUE | CSV basename — **the idempotency key** |
| `path` | TEXT | absolute path at index time (may be stale if `<game>` moved) |
| `mtime`, `size` | REAL, INTEGER | `os.stat` — the (mtime, size) pair that makes a warm re-index free |
| `run_tag` | TEXT | CSV header `run=` (normalised to `R29`), else `-(R\d+)-` in the filename. NULL on 63 legacy captures |
| `mod_version` | TEXT | CSV header line (`# mouseaim recording  v0.94.0 …`) |
| `session` | TEXT | CSV header `session=` — the process; `rec` restarts per session |
| `rec` | INTEGER | CSV header `rec=` — per-process file counter, orders captures **in time** |
| `drone` | INTEGER | `# drone N` header line — the lane. **NULL = hand-flown** |
| `replicate` | INTEGER | **COMPUTED** — ordinal within `(session, drone, card)` by `rec`. Not in any artifact: `ScenarioPlayer.RunIndex` is never written to the CSV. |
| `airframe` | TEXT | **sidecar** `jsonKey` — what `compare-runs.py` groups on and refuses to pool across. NULL without a sidecar |
| `aircraft` | TEXT | `# aircraft 'FS-12'` — the unit NAME, not the key. Do not group on this. |
| `card` | TEXT | `# card` header. NULL when hand-flown |
| `arm` | INTEGER | regex `arm=(\d+)` off the `# config` line. **NULL when the capture is not part of an A/B** |
| `arm_knob` | TEXT | regex `armKnob=` off `# config` — which lever the ABBA schedule swept |
| `started` | TEXT | `# started` wall clock, LOCAL. The only reliable **time ordering** across batches |
| `utc` | TEXT | sidecar `utc` |
| `n_rows` | INTEGER | **COMPUTED** — sum of segment `samples` |
| `n_cols` | INTEGER | **COMPUTED** — fields in the CSV header line. **This is the recorder-era key** (see below) |
| `stop` | TEXT | the `# stop` footer, verbatim (carries the abort reason) |
| `aborted` | INTEGER | scorecard's `provenance()` |
| `config` | TEXT | the `# config` line verbatim — the law's knobs **as flown** |
| `entry_note` | TEXT | the `# entry` line verbatim — the per-replicate reset provenance |
| `ov_note` | TEXT | the `# override` line verbatim — knobs **the card** pinned for itself. It wins over `config` for the knobs it names |
| `parse_warn` | TEXT | scorecard's own stderr for this file. **NULL on every row today** — a non-NULL here means dropped rows |
| `sc_*` (45) | mixed | **sidecar** `<capture>.airframe.json` scalars, key-for-key. Absent → NULL |
| `entry_*` (9) | mixed | parsed out of `# entry`. `a->b` becomes `_from`/`_to` |
| `ov_*` | mixed | parsed out of `# override`; `/` in the key becomes `_` (`Control/BelowAlignSuppress` → `ov_Control_BelowAlignSuppress`) |

A column exists only once some capture produced it, so `no such column` means "never flown" or "re-index". A NULL `sc_*` means "could not be read", never zero.
**`sc_maxSpeed` is a normalizer (600 for every fast jet); the real top speed is `sc_infoMaxSpeed`.** Sidecar columns that repeat a fixed one: use the fixed one.

| fixed (use this) | `sc_` twin | why the fixed one |
|---|---|---|
| `run_tag` | `sc_run` | `run_tag` is normalised `'R29'`; `sc_run` is the integer `29`. `WHERE sc_run = 'R29'` matches nothing |
| `mod_version` | `sc_modVersion` | comes from the CSV header, so it survives a **missing sidecar** |
| `session` | `sc_session` | same |
| `rec` | `sc_rec` | same, and it is typed INTEGER |
| `airframe` | `sc_jsonKey` | identical values (`airframe` is copied from it), but `airframe` is what's indexed and what `compare-runs.py` groups on |
| `utc` | `sc_utc` | same value; `utc` is the documented one |

### `segments`: one row per capture and segment
| column | type | provenance |
|---|---|---|
| `capture_id` | INTEGER FK → `captures.id` | `ON DELETE CASCADE` |
| `seg_index` | INTEGER | order within the capture (PK is the pair) |
| `tag` | TEXT | the `segTag` column — the card's own tag |
| `type` | TEXT | `scorecard.infer_type(tag)` via `TAG_TYPE_RULES`. **Decides which metrics exist** |
| `samples` | INTEGER | rows in the segment |
| `duration_s` | REAL | last `t` − first `t` |
| `excluded` | INTEGER | `type = 'arm'` — the settling window, **no metrics at all** |
| `railed` | INTEGER | `scorecard.is_railed()` — sat on a limit ≥90% of samples. **Its metrics are no signal, not a score** |
| `unknown_tag` | INTEGER | the tag matched no `TAG_TYPE_RULES` entry → scored with the generic set only |
| `warnings` | TEXT | scorecard's RAILED/unknown-tag prose, newline-joined. NULL = clean. **Match on the flags above, never on this prose** |
| `skipped` | TEXT (JSON) | `{metric: reason}` for metrics that could not be computed. See [the NULLs](#three-kinds-of-null) |
| the metric columns | REAL | **`scorecard.score_run()`**, named exactly as scorecard names them |

A new metric appears only after `--rebuild`: a plain run skips unchanged files.

### `rows`: raw recorder rows, one batch at a time
`--with-rows R60` loads them: `capture_id`, `i`, then one column per CSV column. `--stats` shows which batches have them.

### `cards`, `card_airframes`
`--cards cards/` loads the card grid. `cards.card` is the file name and joins to `captures.card`.

## Which metric exists for which segment type
| metric (group) | oblique_step | sustained_turn | micro/az/el_step | fine_track | reversal/astern | unknown | arm |
|---|---|---|---|---|---|---|---|
| `aoaPeakDeg` `gPeak` `gSustained` `gJitterG` `aoaLimiterActivePct` | all | all | all | all | all | most¹ | — |
| `bankClampActivePct` `bankDemandExcessDeg` `turnRateCapActivePct` `turnRateDemandRatio` | all | all | all | all | all | most¹ | — |
| `blendRailPct` | all | most¹ | some¹ | — | — | — | — |
| `rmsPointingErrorDeg` `minOffDeg` `terminalOffDeg` `entryAzSign` `offFloorPct` | all | all | all | all | all | all | — |
| `retreatDeg` `retreatEpisodes` `monotonicityIndex` | all⁵ | all⁵ | all⁵ | all⁵ | all⁵ | all⁵ | — |
| `pEffEntry` `pEffTrendPerS` | all | all | all | all | all | all | — |
| `fixedWindowOffDeg` | ≥8 s legs only³ | all | **—**³ | all | all | partial³ | — |
| `settleTime95` | settled legs only⁴ | partial⁴ | partial⁴ | partial⁴ | partial⁴ | partial⁴ | — |
| `overshootAzDeg` `overshootElDeg` | partial² | partial² | partial² | all | partial² | partial² | — |
| `settleBandDeg` `demandDeg` `riseTime90` `settleTime` `overshootDeg` | partial² | **—** | partial² | **—** | settle/overshoot only | **—** | — |
| `meanTurnRateDegS` `deltaTAS` `deltaEnergyHeightM` | **—** | all | **—** | **—** | **—** | **—** | — |
| `stickFlipRate{P,R,Y}` `wobbleEpisodes{Bank,AzErr,RollRate,OutY,Aoa}` | all | **—** | **—** | all | all | **—** | — |
| `wobbleFreqHz*` `wobbleCoherence*` | rare²·⁶ | **—** | **—** | rare²·⁶ | rare²·⁶ | **—** | — |
| `rollCmdMedian` `yawCmdMedian` `bothActivePct` `rollYawOpposedPct` `rollYawAllocFrac` `rollBlendMean` | all | **—** | **—** | **—** | **—** | **—** | — |
| `pitchAuthorityMedian` `pitchAuthorityAntiPhaseFrac` | **—** | **—** | **—** | **—** | all | **—** | — |

¹ missing in old captures. ² only when the thing happened (an overshoot, an episode): a real NULL, count it. ³ needs 8 s: the mean `off` at 7 to 8 s from the
segment's START. ⁴ NULL when the segment never settles, which follows distance from the world origin, so an average is of the survivors. ⁵ withheld when `off`
sat on the floor throughout. ⁶ withheld when the window spans under 3 print steps.

## Three kinds of NULL
1. **Not for this type:** the matrix. Filter on `s.type` or `s.tag` yourself.
2. **Older recorder:** filter on `captures.n_cols`. 64 = the modern set (0.87+), 72 = 1.0, 78 = 1.0.11 (`pErrTerm`, `coordPull`, `ffP`, `yawAssistW`), 79 = 1.2 (`crash`).
3. **Could not be computed:** `segments.skipped` holds the reason as JSON: `json_extract(s.skipped, '$.blendRailPct')`.

## The resolution floor
`off` comes from a float32 `acos`, so its smallest step is 0.0198°. Below two steps (**0.0396°**, `scorecard.OFF_FLOOR_DEG`) it orders nothing: ranking the same
six cells by `terminalOffDeg` on near and far lanes agreed at 0.03, by `rmsPointingErrorDeg` and `fixedWindowOffDeg` at 1.00.

- `terminalOffDeg` is anchored at the segment END: on an 8 s leg it reads a transient, on a 30 s leg what is left. Compare lengths with `fixedWindowOffDeg`.
- `settleTime95` is NULL while a leg still decays, which is right.
- `minOffDeg` answers "did it ever touch", not "how well".

## Queries to copy
`stdev` (n - 1) and `median` exist in `--query`, not in a bare `sqlite3`.

```sql
-- airframes within one batch
SELECT c.airframe, count(s.rmsPointingErrorDeg) n, round(avg(s.rmsPointingErrorDeg),4) mean, round(stdev(s.rmsPointingErrorDeg),4) sd
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R49' AND s.type = 'oblique_step' AND s.excluded = 0 AND s.railed = 0 GROUP BY 1 ORDER BY mean;

-- one lever, by arm: the first placement is not a replicate, so it goes
SELECT c.arm_knob, c.arm, c.airframe, s.tag, count(*) n, round(avg(s.rmsPointingErrorDeg),4) mean, round(stdev(s.rmsPointingErrorDeg),4) sd
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE c.run_tag = 'R60' AND c.arm IS NOT NULL AND c.entry_snapBackM <> 0 AND s.excluded = 0 AND s.railed = 0
 GROUP BY 1,2,3,4 ORDER BY 3,4,2;

-- the same tag across batches, in time order (run tags sort as text: R10 < R2)
SELECT c.run_tag, c.mod_version, count(*) n, round(avg(s.rmsPointingErrorDeg),4) mean
  FROM segments s JOIN captures c ON c.id = s.capture_id
 WHERE s.tag = 'obUR6' AND s.railed = 0 GROUP BY 1,2 ORDER BY min(c.started);

-- card and airframe pairs never flown (needs --cards cards/)
SELECT ca.card, group_concat(ca.airframe) FROM card_airframes ca
  LEFT JOIN captures c ON c.card = ca.card AND c.airframe = ca.airframe WHERE c.id IS NULL GROUP BY 1;

-- which columns are there
SELECT * FROM segments LIMIT 0;
```

## Traps
The numbers are cited from code; do not renumber.

1. `avg()` without `count()` beside it.
2. `ORDER BY run_tag` sorts as text. Use `min(started)`.
3. Without `s.excluded = 0` the settling windows, which have no metrics, are in your groups.
4. Without `s.railed = 0` you average limits, not scores.
5. Never pool across `airframe`. The group is `(airframe, card, tag)`.
6. `s.tag` alone is not a key: `hover` and `bobup` occur on several cards.
7. `sc_maxSpeed` is 600 for everything fast.
8. `aircraft` is the unit's name, `airframe` its jsonKey.
9. Do not match on the `warnings` text; use the flags. `slack`, `authorityUsedFrac` and `wobble*OutR/OutP` are deleted metrics: old values may still sit there.
   **9b.** `dmgFrac = 0` selects everything: the row is written after the abort check. The damage signal is the abort (`stop`).
10. `no such column` means "never flown" or "re-index", not a typo.
11. Ranking on `terminalOffDeg` below 0.0396°.
12. Lane jitter (`gJitterG`) grows with distance from the world origin, which follows the operator's camera, and can flip mid-batch. Look per replicate.
13. **`settleTime95` near 0 with a large `fixedWindowOffDeg` is a divergence**, not a fast settle: on a leg that only gets worse, every sample is inside its band.
14. AoA and g metrics mean nothing on a rotorcraft: at a hover AoA is noise of 68-177°.
15. **Trust the capture's own `config` and `ov_*`, not the shipped default or the card file in the repo.** A stale local config once made a false law verdict (`X29`).
    What flew is on the `[drone] card` launch line in `LogOutput.log`.
16. `entry_alt_from` is where the drone was BEFORE placement; `entry_alt_to` is what it flew.
17. A capture that died in its settling window still has `segments` rows. Count captures with `excluded = 0`.
18. **The stick columns are printed in steps of 0.001**, so the `sd` of a quiet `outR` counts print steps. Below about 0.01 of stick use `rollRate`. Check `count(DISTINCT ...)`.
19. `replicate` restarts when a lane respawns (`entry_respawn`). "First placement" is `entry_snapBackM = 0`, never `replicate = 1`.
20. `targetBank` is a dead column that looks alive. Demand: `bankTR`. Bank actually asked for: `tBankE`.
21. **Captures sample at 16 Hz with no filter** (three cards pin 60). Above 8 Hz folds down; above 1.5 Hz only a few values can be reported (2.29, 2.67, 3.20 Hz), so a
    "cluster" there is the instrument. Need a frequency? Pin `Recorder/RecordRateHz` to 60 on the card first.
22. Wobble metrics are withheld when a window spans under 3 print steps. `outP` has no replacement; `outR`'s is `rollRate`.
23. `retreatDeg = 0` is not "it converged": a single long divergence scores 0. Read it with `monotonicityIndex`, which goes negative there.
24. A leg depends on the one before it (`_pitchEff` latches, `pEffEntry`), so never pool across leg tags. A lever that adds a vertical bias cancels in a mean over up and down legs.
25. `assist` is the GAME's flight-assist flag. The weight on `coordPull` is `yawAssistW` (before 1.0.11: `yawWeak`).
26. `bank` is `-asin(t.right.y)` and cannot see inversion (163° reads 17°). Roll is `atan2(azErr, elevErr) - phi`, except within 0.4° of the target, where that is meaningless: carry it with `rollRate`.
27. `elevErr` is in the world frame. In a bank, sideways error is `azErr * cos(bank) - elevErr * sin(bank)`.
28. `sustained_turn` and `el_step` have no flip or wobble metrics; count from `rows`. There, `settleTime95` is not a response time.
29. Overshoots are stored in steps of 0.01°: a clause can fail on one print step. The same step on every replicate is real.
30. `entry_simple = 1` marks the spawn moment only (since R48). Whether a drone FLEW simple physics is in the log: `physics -> SIMPLE`.
31. The light jets gain 14-24 m/s in the 6 s settling window at throttle 0.70, and trim to corner speed or above at 0.25, whatever the card's entry said.
32. A steady-rate lever cannot be seen in mean `outP`: the stick for a steady rate is the same with and without it.
33. Two lanes of one airframe fly almost the same flight: count them as one when you estimate the noise.
