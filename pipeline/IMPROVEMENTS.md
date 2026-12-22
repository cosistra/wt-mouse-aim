# Pipeline improvements — agreed 2026-12-22 (maintainer + dispatcher, after the overnight run)

Why: the overnight run (34 batches, R59–R92) was slowed more by tooling than by flying. A batch flies in 5–14 min;
each analysis took 5–10 min and ~100k tokens re-deriving its own scoring; two wrong mechanisms cost ~5 batches
because the CSV does not record the law's terms; and a lever was flipped after two cards and reverted after the
third. Work these in order. Each item ends with **how the maintainer confirms it**.

## Status (2026-12-22, implemented unattended; maintainer to confirm)
| # | commit | confirm result |
|---|---|---|
| 1 | e39984d, 5ae3dda (`--card`) | `clauses.py --selftest`: R76 PASS, R86 FAIL(wobble), R88 FAIL(wobble), R91 HARM, all four matching. Also agrees with the B43 analyst on R93 (FAIL(wobble), control 40/40 v R91, (1) 22 and (2) 3 cells identical) |
| 2 | 5ae3dda | `harness/battery.py --selftest` PASS: 6 cards, four-field rule, check-card 0 FAILED, 64 min at 2× (the sweep card has 16 lanes). Not run for real: no knob is queued for a flip |
| 3 | 3982ba2 (v1.0.11) | Both builds clean, check-architecture ok at 78 columns. **Flown R94 (see end of row).** Appended `pErrTerm`, `coordPull`, `ffP`, `yawAssistW`. `iPitch`, `yawWeak` and `bSup` (= `_belowSup`) were already columns, so `iPitchTerm`/`yawWeak`/`belowSup` were not duplicated: `iPitchTerm` is `iPitch` × `PitchGain`. The flight confirm below still stands. Harness DLL in `dll-history/`. **Flown R94 (B44): CONFIRMED live.** The four columns are non-null on 90/90 captures (122,520 rows), `ffP` = 0 on every row (feed-forward off in both arms), `pErrTerm` non-zero on all but 25 rows, and `coordPull` follows `yawAssistW` (tail \|`coordPull`\| up legs 0.05–0.23 on `Fighter1`/`Multirole1`/`SmallFighter1`/`VTOLTrainer1`, ≤ 0.02 on the other four, 0 on `COIN`/`trainer`). Not met as written: the drift card is not the `L40` sustained turn, so 'Fighter1 ≈ 0, EW1 > 0' is untested (here `Fighter1` carries `yawAssistW` 0.33–0.55), and `analyze-wobble.py --digest` does not print the new columns; checked in `captures.db` instead **Sustained-turn check, R95 (B45, `L51`): `Fighter1` ≈ 0 CONFIRMED** (tail `coordPull` 0.000 on `sweep-r25` and `sweep-r45c`, and no roll limit cycle, sd(`outR`) 0.003–0.004). **`EW1` > 0 only at 4.5°/s:** tail 0.025 on `sweep-r45c`, 0.000 on `sweep-r25`; 0.25 at its roll-in peak. In a steady turn `yawAssistW` is ~0 on every airframe (≤ 0.09, `Darkreach` r45c 0.43), so `L40`'s 'EW1 0.40' was a transient value. The digest prints the new columns since e0d5aae. The last open check of this item is answered |
| 4 | 3a96710 | `--check` R86 0 flags, R87 0 flags, R88 12 flags. The warm-up stalls print as clock INFO |
| 5 | 5e1d91a | `qedit.py --selftest` PASS (2 concurrent writers × 15 patches each, all kept in the file and the index). Analyst and planner definitions now use it |

Known, not from this work: `debugtests/test-arm-schedule.py` fails on HEAD as well. Its LEVERS list lacks the
overnight levers (`PitchTrueIntegral`, `BelowSuppressClosureGate`, `PitchRateFeedForward`, `CoordPullFlownBank`) and
still lists `IntegralStallGate`, which is no longer marked `(A/B lever)`.

## 1. Shared clause scorer — `debugtests/clauses.py`
One stdlib module that scores a run's A/B arms (captures.db + archive CSVs) with the standard clause set the
analysts kept rebuilding: responsiveness (time to 2°/1°, tail |elevErr|/|azErr|/body-vertical, WORLD elevErr vs
body-vertical both reported — L35 addendum), stability (outP crossings, stick flip rates, reversal overshoot v arm
A's replicate max with the one-print-quantum tolerance, retreat, sd(outP)/sd(g), AoA peak + gate share, bank
reversals, bank oscillation amplitude and the 0.2–0.5 Hz bank share), replicate-1 exclusion (X27), flagged-rec drop,
per-key n and PROVISIONAL marking. Output: one table per clause + a verdict line. Reuse the scratch scripts the
analysts wrote (`b22.py`, `b28r.py`, `b34main.py`, `osc.py`, `b41`), don't invent new metrics.
**Confirm:** `python debugtests/clauses.py --selftest` re-scores R76, R86, R88, R91 and must print
PASS / FAIL(wobble) / FAIL(wobble) / HARM — the verdicts the ledger holds (L31, L42, L44, L46). Four lines.

## 2. The standard battery (ship gate)
`pipeline/battery.json` lists six template cards (2.5°/s track `e9v2-pitch-ff-sweep`; 4.5°/s at corner
`e9v2-pitch-ff-r45c`; 6° steps `e9v2-pitch-ff`; 28° obliques at corner `oblique-28-bsg2` geometry; drift card
`e9v2-pitch-ff-dw`; below corner `e9v2-pitch-ff-lo28`). `harness/battery.py <Section/Knob> <tagSuffix>` writes six
cards that differ from their templates ONLY in name, armToggle, segment tags and note, and one queue row whose
`queue` is all six. Rule (pipeline/README.md + OVERNIGHT rules): **a default flips only on a full battery PASS.**
**Confirm:** `python harness/battery.py --selftest` asserts the four-field rule on every generated card and that
`check-card.py` passes them; `pipeline/battery.json` is the list to eyeball (six lines).

## 3. Law-term columns in the capture CSV
Append (never insert — archived column indices must not shift) `pErrTerm`, `coordPull`, `ffP`, `iPitchTerm`,
`yawWeak`, `belowSup` to `Recording.cs`, keeping the header/row lockstep; update CLAUDE.md's column count,
`index-captures.py`, and CAPTURES-DB.md (note the trap: the existing `assist` column is the GAME's flight-assist flag,
not the yaw-assist weight). Both builds; `check-architecture.py`.
**Confirm:** fly any one card; `python debugtests/analyze-wobble.py --digest <csv>` shows the new columns non-empty,
and on a sustained turn `coordPull` ≈ 0 on Fighter1 and > 0 on EW1 (L40).

## 4. `--check` ignores session-start clock stalls on replicate 1
Since ~02:20 every batch flags one ~540 ms frame at session start on replicate 1 (X27-excluded), so the runner's
two-non-ok stop fired on every pair. Report those rows as INFO, flag only scored replicates.
**Confirm:** `autorun.ps1 --check` on R86/R87 reports 0 flags (they had only replicate-1 stalls) and R88 still flags
(mid-run stall on rec 70–81).

## 5. Safe concurrent writes
`pipeline/qedit.py <row> <json-patch>`: load → patch one row → write to a temp file → `os.replace` (atomic) → stage
as a blob built from HEAD plus that row. Analyst prompts / agent definitions switch to it, and to temp-file+replace for
the docs (LAW-LEDGER.md was truncated to 0 bytes once by an open-for-write before content was ready).
**Confirm:** `python pipeline/qedit.py --selftest` (two concurrent patches of different rows both survive).

## Not in scope
Law changes. The open law items stay in LAW-CHARACTERIZATION §7 (#82 gate trade-off, #83 feed-forward, #84 roll-in
climb, #85 IntegralStallGate re-scope) and the maintainer's pending decisions in OVERNIGHT.md.
