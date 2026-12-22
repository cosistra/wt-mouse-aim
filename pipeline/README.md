# The test pipeline — propose, approve, fly, analyse, repeat

The goal every batch is judged against (maintainer, 2026-12-21): **the most responsive airplane, in a
stable fashion that doesn't wobble.** Harder manoeuvres are the manual override's job, not the law's.

```
 planner ──proposed──► maintainer ──approved──► runner ──done/flagged──► analyst ──verdict──┐
    ▲                                                                                        │
    └──────────────────── §7 backlog + ledger + verdicts ◄───────────────────────────────────┘
```

All state is in [`queue.json`](queue.json). Nobody keeps state in their head, so any piece can stop
and be picked up cold.

## Who writes what (one writer per field)

| actor | is | writes | never |
|---|---|---|---|
| **maintainer** | you | `status: approved` (or `rejected`), edits to any proposal | — |
| **runner** | [`harness/pipeline.ps1`](../harness/pipeline.ps1), no LLM | `running` → `done` / `flagged` / `failed`, `run`, `head`, `finishedUtc` | approves, analyses |
| **analyst** | agent [`.claude/agents/pipeline-analyst.md`](../.claude/agents/pipeline-analyst.md) | `verdict`, `status: analysed`, `held` on later batches if a control missed; the ledger line and the batch-index row | code, cards, criteria, defaults |
| **planner** | agent [`.claude/agents/pipeline-planner.md`](../.claude/agents/pipeline-planner.md) | new `proposed` rows, their cards (check-card must pass), `rank` | `approved`, law code, defaults |
| **dispatcher** | the Claude session you leave open | launches the runner, spawns analyst and planner when there is work | the queue itself |

**Agents write queue rows only through [`qedit.py`](qedit.py)** (`python pipeline/qedit.py <id> '<json>'`,
`--new` to append). It locks, replaces the file atomically and stages that row alone, so two agents
finishing together cannot lose each other's writes. Docs go through its `write_atomic`.

A new **lever** (law code, default OFF) is written in the main session after you approve the
proposal that asks for it, never by the planner. Every actor commits only the paths it owns, never
`git add -A`. Branch `v0.96-harness` only.

**Statuses:** `proposed` → `approved` → `running` → `done` | `flagged` | `failed` → `analysed`.
Side exits: `rejected` (you), `held` (the analyst, when a control missed or the game version moved:
fix the cause, then set it back to `approved`), `invalid` (the runner's preflight refused it).

## How proposals are ranked

**No weighted formula.** Weights would be invented numbers. Each proposal carries these columns, and
`rank` sorts them by the first column that differs:

1. **`impact`** (H/M/L): measured effect on the requirement. H means a standing error, slow settle
   or wobble that a player feels on a normal hold or track. M means transients or one regime. L
   means instrument or hygiene.
2. **`evidence`**: the `LAW-LEDGER.md` grade of the mechanism (ESTABLISHED > PLAUSIBLE > OPEN).
   A batch on an unmeasured hunch ranks below one whose mechanism is in the ledger.
3. **`reach`**: how many of the 10 shipped fixed-wing airframes (plus rotorcraft) it touches.
4. **`risk`** (H/M/L): the chance the change adds chatter or wobble. Higher risk ranks *lower*, and
   its `pass` must name the stability metrics.
5. **`costMin`**: the wall minutes `check-card.py` prints, at the certified time scale.

`unblocks` breaks ties: a batch whose answer gates other work goes first.

## The ship gate: the standard battery

**A default flips only on a full battery PASS.** `python harness/battery.py <Section/Knob> <tagSuffix>`
writes six cards (`cards/bat-<suffix>-<role>.json`) from the templates in [`battery.json`](battery.json):
the 2.5°/s track, the 4.5°/s track at corner, 6° steps, 28° obliques at corner, the oblique drift and
28° obliques below corner. Each card differs from its template only in name, armToggle, tags and note.
The script also writes one `proposed` row that flies all six. Each card is scored with
`python debugtests/clauses.py <RUN> --card <card>`. A lever that passed one or two cards is a candidate,
not a default (the overnight run flipped one after two cards and reverted it after the third).

## The fixed product scorecard

Every analysed batch reports the same table for its control against R48+R49, plus its arms against
each other:

```
python debugtests/product-scorecard.py <RUN> --card <card> [--arm 0|1] [--base R48,R49 --base-card oblique-6-c]
```

It reports responsiveness (settle time, terminal error, tail |az|/|el|) and stability (flip rate per
axis, overshoot, wobble episodes). Each cell is a ratio to the base: < 1 is better. A change ships
only if it improves responsiveness **and** leaves stability at ≤ ~1.05.

## Running it

- **Fly whatever is approved, unattended:** `pwsh harness/pipeline.ps1`. It flies approved batches by
  `rank`, one at a time, and keeps the machine awake. It stops when the queue is empty or after two
  non-ok batches in a row. It refuses a batch when tracked code or cards have uncommitted changes, or
  when a card puts more than 10 lanes at a time scale above 2.
- **Keep the agents going:** in Claude Code, `/loop` with the prompt *"pipeline tick: follow
  pipeline/README.md → Dispatcher tick"*.
- **Approve:** set `"status": "approved"` on a row, or tell the session "approve B4, B5".

### Dispatcher tick

1. A row is `done` or `flagged` with no `verdict`: spawn **pipeline-analyst** on it.
2. Any `approved` row exists, no row is `running`, and `NuclearOption` is not running: start
   `pwsh -NoProfile -File harness/pipeline.ps1` in the background.
3. Fewer than 3 `proposed` rows: spawn **pipeline-planner**.
4. Otherwise do nothing, and wake again in ~30 minutes (or when the runner exits).

If `.claude/agents/` was added after the session started, the agent types won't be listed. Spawn a
general-purpose agent with the prompt "Read .claude/agents/pipeline-<name>.md and do exactly that."
