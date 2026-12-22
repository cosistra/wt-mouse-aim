# Pipeline improvements — agreed 2026-12-22 (maintainer + dispatcher, after the overnight run)

Why: the overnight run (34 batches, R59–R92) was slowed more by tooling than by flying. A batch flies in 5–14 min;
each analysis took 5–10 min and ~100k tokens re-deriving its own scoring; two wrong mechanisms cost ~5 batches
because the CSV does not record the law's terms; and a lever was flipped after two cards and reverted after the
third. Work these in order. Each item ends with **how the maintainer confirms it**.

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
