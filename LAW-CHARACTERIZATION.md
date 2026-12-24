# Law characterization — the suite, and why it is this one

The **instrument** was validated by gates A–D (R22–R25, all passed 2026-07-29); that record now lives
in [`LAW-LEDGER.md`](LAW-LEDGER.md) I1–I3. This file is what to point the instrument at.

**Read the first section before the plan.** The plan only makes sense once you accept how little we
actually know.

---

<!-- SECTION-INDEX:BEGIN -->
## Index — read a slice, not the file

**~58 KB.** Read the row you need, not the file.

| you want | section | line |
|---|---|---|
| how little we actually know | [1. Where we actually are](#1-where-we-actually-are) | 30 |
| the questions, in dependency order | [2. The four questions](#2-the-four-questions-in-dependency-order) | 152 |
| which airframe can fly what | [3. The airframe roster](#3-the-airframe-roster-and-the-constraint-nobody-has-hit-yet) | 181 |
| **what to fly next, batch by batch** | [4. The suite](#4-the-suite) | 214 |
| the rules every batch obeys | [6. Standing rules for every batch](#6-standing-rules-for-every-batch) | 377 |
| **the bar a batch is scored against** (the `flightscore` physics, the noise floor / ratchet, **the cone trap**) | [6. → The bar a batch is scored against](#the-bar-a-batch-is-scored-against-and-where-it-came-from) | 377 |
| **what a `#n` means / the backlog** | [7. The numbered backlog](#7-the-numbered-backlog) → its own item index | 398 |

Airframe envelopes are in [`AIRFRAMES.md`](AIRFRAMES.md); findings are in
[`LAW-LEDGER.md`](LAW-LEDGER.md); this file is the **plan**.

<!-- SECTION-INDEX:END -->

## 1. Where we actually are

**REWRITTEN 2026-07-31 against `debugtests/captures.db`. The paragraph that stood here — *"19 cards,
one ever flown, on one airframe, and it is saturated"* — described the project as of R21 and was
still being read as current fifteen batches later. Every number below is `index-captures.py --stats`
or a query named in place; re-derive rather than trusting this table's age.**

| | |
|---|---|
| cards in `cards/` + built-ins | **39** (**36** on disk + `fixedwing-v2`, `rotorcraft-v2`, `fixedwing-sweep`) — was 34 |
| cards ever flown | **38** distinct ids (was 24) |
| disk cards never flown | **4** (was 12) — `e1-below-control`, `e1-below-suppress`, `e1b-align-lead`, `oblique-above-c`. **The whole `e1*` belowness axis is what is left unflown**, and it is §4 Batch 4's E1. Both `alpha-*`, both `rotor-*`, both `stol-*`, `e2` and `e3` have now flown (R39) — but see the ONE-LAW row: flying is not measuring. |
| captures / scored segments / recorder rows | ~~1 681 / 5 903 / 999 942 across 26 tagged batches R1–R33~~ → **2 576 / 11 015 / 2 117 598** across **31** tagged batches **R1–R40** (2026-08-02). Re-derive with `--stats`; do not trust this cell's age. |
| airframes ever flown *on a card* | **13** (was 10) — all ten fixed-wing keys plus `AttackHelo1`, `UtilityHelo1`, `QuadVTOL1` since R39 |
| airframes the ONE-LAW rule names | **4** — **2.5 of 4 covered as of R41 (v1.0.0).** The **hovering helo** now flies the real v0.58 branch (`heloOk` true on 108,987/108,987 rows, ledger H1) and the law is excellent there — but only **`QuadVTOL1` actually hovered**; the other two rotorcraft never did, so hover rests on one airframe (ledger H5). The **STOL trainer** case is still unmet for the fast jets: the R39 card flew 340–381 m/s (ledger X25) and R41's fixed card holds 85–178, which is the intended condition for `COIN`/`CAS1` but puts `Fighter1`/`Multirole1` at 128 and `FastBomber1` at 160. The **loaded jet** has never been flown at all — a card cannot set stores (backlog #19). See `LAW-LEDGER.md` O9. |
| segments RAILED corpus-wide | ~~285 of 5 903 = 4.8%~~ → **406 of 8 294 = 4.9%** (non-excluded, 2026-08-02) |

**Saturation is no longer the project's defining constraint — it is a property of five cards.**
Per-card mean over every scored segment (`GROUP BY card`, `excluded = 0`):

| card | segs | railed | `blendRailPct` | `bankClampActivePct` |
|---|---|---|---|---|
| `fixedwing-sweep` | 99 | **86** | 68.2 | 86.7 |
| `sweep-lowq` | 32 | **32** | 96.3 | 88.6 |
| `darkreach-05` | 250 | **74** | 30.3 | 26.7 |
| `sweep-slow` / `sweep-creep` / `sweep-step` | 160 | **0** | **0.0** | **0.0** |
| the whole `oblique-*-c` family (R29+R33) | 1 772 | **6** | ≤ 2.7 | ≤ 1.3 |

§5's prediction — *"`sweep-slow` is the workhorse, `fixedwing-sweep` was saturated"* — is confirmed:
`blendRailPct` is exactly 0.0 on all 160 `sweep-slow`/`-creep`/`-step` segments. **The unsaturated
data Q3 and Q4 were waiting on exists.** What is now scarce is not clean captures, it is *attribution*
— five of the twelve never-flown cards are the `e*` A/B set.

**The three "inert mechanism" claims, re-checked:**

| mechanism | the old claim | status today |
|---|---|---|
| bank pipeline weight | `blendRailPct` 93–100% | **true only of `fixedwing-sweep`/`sweep-lowq`.** Corpus-wide it is 0.0 on the modern oblique/sweep families — #21's rail is *dormant*, not permanent. R28: 0 of 1 344 healthy segments; R29: 0 of 1 740 |
| fine integrator | `iPitch` ±0.001 vs a 0.12 cap | **unchanged** (R21, 30 s turn) — but v0.83's `IntegralStallGate` was the fix for it. First A/B'd on fixed wing in R91 (pipeline B41, `LAW-LEDGER.md` L46): HARM on the drift card. It winds where it should, but costs reversal overshoot and up-leg rocking (§7 #85) |
| AoA path | *"`aoaLimiterActivePct` **0 in every capture ever taken**"* | **FALSE — see below.** This is the correction that reopens Batch 3 |

Only the fourth row of the old table survives intact, and only where it applies: on a **railed**
segment a gain change physically cannot move the metrics, so read `RAILED` before any number.

### The AoA path has fired, repeatedly, and once cleanly

`aoaLimiterActivePct` is non-zero on **66** (run, airframe, tag) cells. Of those, **23 contain no
railed segment at all**; **32** have *some* unrailed segment — see the note on the two counts below.
Highest-occupancy unrailed cells:

| run | airframe · tag | `aoaLimiterActivePct` | n | cell fully unrailed |
|---|---|---|---|---|
| **R33** | **`Darkreach` · `obDR6`** | **100.0%** | 4 | **yes** |
| R26 | `FastBomber1` · `turn360` | 82.4% | 4 of 8 | no — other 4 railed |
| R33 | `Darkreach` · `obDL6` | 76.8% | 4 | **yes** |
| R11 / R18 | `trainer` / `Multirole1` · `az150` | 55.8% / 55.4% | 1 / 2 | yes |
| R33 | `Darkreach` · `obUL6` | 46.5% | 4 | **yes** |
| R29 | `Darkreach` · `obDL12` | 37.1% | 2 | yes |
| R29 | `trainer` · `obUL12` | 11.9% on **8 of 8** replicates | 8 | yes |

**The 23-vs-32 distinction, because both numbers are correct and they answer different questions.**
`WHERE railed = 0 GROUP BY (run, airframe, tag)` keeps the *unrailed segments of a partly-railed
cell* and returns **34** — **32** excluding the two legacy no-sidecar `unsegmented` cells (R1, R2),
which is where the 32 came from. `GROUP BY … HAVING max(railed) = 0` demands the whole cell be clean
and returns **23**. Prefer **23** when the question is "is there a cell an A/B could run in" — a cell
whose sibling replicates railed is not a usable comparison group — and 32 when the question is "how
much unrailed evidence exists at all". The R26/R27 `turn360` family (79–99%) is in the 32 and not in
the 23, and its loud numbers are *no signal*: bank clamp 79–97%, `authorityUsedFrac` 0.95–1.08.

**R33 produced the first clean, high-occupancy, unsaturated live-AoA capture in the project's
history.** `Darkreach` on `oblique-6-c`, 4 complete replicates, **0 railed segments in the entire
77-capture batch**, and a monotone gradient across the diamond that repeats to within 3%:

```
obDR6  100.0%      aoaPeak 7.38-7.59   authUsed 0.717-0.748   terminalOff 0.205-0.315
obDL6   72.7-84.4%                     authUsed 0.543-0.554
obUL6   44.5-51.6%                     authUsed 0.538-0.549
obUR6   25.0-26.6%                     authUsed 0.476-0.484
```

(The lane's 5th replicate aborted on `airframe damage (detached ratio 0.029)`; it is excluded above.
`R29 trainer·obUL12` at 11.9% was the first unrailed activation of any size — R29 §4.3 — but it is
too small to A/B against. 100% on four replicates is not.)

**Why it appeared now, mechanistically — this is not luck and it is repeatable.** v0.96 closed #41:
`startSpeedCorner` now resolves against the FBW's `cornerSpeed` instead of the AI's, which dropped
`Darkreach`'s entry on this card from **171 m/s (R29) to 95 m/s (R33)** — 0.556×, the largest move on
the roster — at the same 6° demand. Low q, same demand, so the wing reaches its 10° alpha ceiling
before anything else binds. `trainer` moved 152 → 123.5 m/s the same way.

**What this unblocks: §4 Batch 3 is no longer gated on "can we provoke the regime at all".** It can
be. Batch 3's stated worry — *"if AoA still never approaches the limiter, that is the finding"* — is
**answered in the negative**: it does approach it, on a fixed-wing airframe, unrailed, reproducibly.
The cheap first move is not `alpha-steps` (never flown, 8 000 m, unvalidated) but **re-flying
`oblique-6-c` on `Darkreach` with more replicates**, because it already lands the regime unrailed at
a known entry condition.

**One caveat on reading those metrics.** `alpha_metrics` — `aoaAboveCeilingPct`, `qSchedMin`,
`gateMinUp/Dn`, `commandIntoCeilingPct`, `aoaRecoverActivePct` — is computed **only for
`alpha_step` / `alpha_hold` segments** (`scorecard.py:1143`). `obDR6` is an `oblique_step`, so none
of them exist on the very capture that provoked the regime. `aoaLimiterActivePct` and `aoaPeakDeg`
(from `aoa_g_metrics`, which runs on every segment) are all the corpus currently has there. Either
give the re-fly an `alpha*` tag, or widen the gate — but do not read "no `aoaAboveCeilingPct`" as
"the ceiling was not crossed".

**One thing NOT corrected, because it is true.** CLAUDE.md's Conventions section states that the
**game FBW's** alpha limiter is gated `if (num2 < 1f)` (decompile `:65033`) and is therefore inactive
above corner q. That is verified and stands. It is a different object: `aoaLimiterActivePct` is a
**mod-side** metric reading the mod's OWN ceiling gates (`aoaGU`/`aoaGD` below 0.999,
`scorecard.py:534-537`). The two are compatible and were being conflated — the mod's AoA block firing
at 100% while the game's is inactive is exactly CLAUDE.md's point that *"the mod's own AoA block is
the ONLY alpha protection in the loop at card speeds"*, now with a capture behind it.

### What the honest state is now

A validated instrument, a 31-card grid of which 19 have flown, ~1 700 captures, 10 airframes, and the
unsaturated baseline Q1/Q2 asked for. **The bottleneck moved from "we cannot fly the grid" to "we
have not run the attribution set."** All five `e*` cards exist, declare their own arm and fleet, and
have never been launched.

---

## 2. The four questions, in dependency order

Each answers the one below it. Do not reorder.

**Q1 — Which parts of the law are even live?**
Not "how good is it." A law whose mechanisms are railed or dormant cannot be tuned, because you
would be tuning nothing. The first product is not a score, it is a **liveness map**: per card ×
regime, which mechanisms are active, which are railed, which never fire at all. `scorecard.py` now
emits a `RAILED` warning naming the rail and its value, so this falls out of the batch for free.

**Q2 — Is it one law, or one law that happens to suit the Ifrit?**
This is the largest open risk in the project and it sits directly under the core design rule. It is
also now *cheap*: `DroneAirframe` is a comma list, drones fly cards, and **every lane is concurrent —
baseline and A/B alike**, since #27 closed in v0.94 (the swept arm is per-aircraft state, so the
scheduler no longer stands down under a fleet). Ten airframes in one batch, same wall clock as one.

**Q3 — Where is it worst?**
Ranked, per regime, against a noise floor. `compare-runs.py --summary` and `flightscore.py`'s
per-airframe spread produce this once Q1 and Q2 have supplied unsaturated data to rank.

**Q4 — Do the known defects cost anything measurable?**
#45, #21, #14, #23 are diagnosed and unfixed; **#20 is diagnosed and re-scoped to hygiene** — it is
no longer an experiment (§7). Each of the rest needs its own A/B, but **no longer serially**: #27
closed in v0.94. Deliberately last for #21/#14/#23 — they are invisible in a railed regime, so
running them now would produce confident nulls. **#45 is the exception and is already measured**
(R32, on a card that exists), which is why the roadmap puts it first among the law defects.

---

## 3. The airframe roster, and the constraint nobody has hit yet

13 spawnable aircraft. `Encyclopedia.TryGetPrefab` is an exact, **case-sensitive** dictionary lookup
(note `trainer` is lowercase). A typo costs the whole launch if `DroneAirframe` holds one key, and
only that lane if it holds a comma list — **so always use a comma list.**

**The constraint: a card's `startSpeed` is written into the aircraft as a hard velocity.** Give an
airframe an entry condition above its own maximum and the card measures deceleration, not tracking.
The 250 m/s cards are simply invalid for a third of the roster.

| jsonKey | aircraft | mass kg | max m/s | corner | 250 m/s cards? | role in this suite |
|---|---|---|---|---|---|---|
| `Fighter1` | FS-12 Revoker | 8 680 | 401 | 180 | **yes** | **light/agile fighter** — the high-q case |
| `Multirole1` | KR-67 Ifrit | 16 040 | 417 | 180 | **yes** | incumbent; canard remap; every prior capture |
| `trainer` | T/A-30 Compass | 6 111 | 294 | 160 | **yes** | light, conventional — the control against the canard |
| `FastBomber1` | Alkyon AB-4 | 34 100 | 479 | 180 | **yes** | **heavy** — 5.6× the trainer's mass at the same corner |
| `Darkreach` | SFB-81 | 54 311 | 279 | 180 | marginal | heaviest; gLim 5.0 |
| `SmallFighter1` | FS-20 Vortex | — | 415 | 180 | yes | compact multirole |
| `EW1` | EW-25 Medusa | — | 286 | 120 | yes | STOVL |
| `VTOLTrainer1` | VT-7 Vagrant | 5 890 | 294 | 160 | yes | tiltwing, wing-borne |
| `CAS1` | A-19 Brawler | 10 620 | **206** | 200 | **NO** | heavy strike — needs its own entry |
| `COIN` | CI-22 Cricket | 3 100 | **142** | **90** | **NO** | **the STOL trainer case** (`stol-*` cards, 90 m/s) |
| `QuadVTOL1` | VL-49 Tarantula | 28 900 | **149** | 120 | **NO** | quad tiltrotor; gLim 3.0 |
| `AttackHelo1` | SAH-46 Chicane | 7 550 | 100 | — | **NO** | **the helo case** |
| `UtilityHelo1` | UH-90 Ibis | 7 300 | 134 | — | **NO** | helo |

`alphaLimiter` per airframe is **not statically readable** — the FBW blocks span 10…27° but cannot
be attributed to airframes from the assembly. Every capture writes it into its own
`.airframe.json` sidecar, so **Batch 1 produces this table as a side effect.** That is a reason to
run Batch 1 first, not a reason to wait.

---

## 4. The suite

### Batch 1 — LIVENESS + BASELINE, fast set — *run this first*

Four airframes spanning **6 111 → 34 100 kg at the same corner speed**, across the whole fixed-wing
grid. Answers Q1 and Q2 together, and it is the single highest-information run available.

```
Drone/DroneEnabled     true
Drone/DroneCount       4
Drone/DroneAirframe    Fighter1, Multirole1, trainer, FastBomber1
Scenario/ScenarioRepeat        8
Scenario/ScenarioArmToggle     (empty — no A/B, which is what makes 4 drones legal)
Scenario/ScenarioCardSet
  oblique-05, oblique-2, oblique-dz, oblique-6, oblique-12, oblique-below,
  sweep-creep, sweep-slow, sweep-step, sweep-lowq, fixedwing-sweep
```
Press the spawn key. Nothing else. **≈ 70 min unattended**, 352 captures.

`ScenarioCardSet` overrides the checkboxes and fixes the order, so the queue interleaves cards
rather than blocking them — a session drift then spreads across every card instead of loading onto
the last one. Leave the alpha cards out: they are 8 000 m and belong to Batch 3.

**Read it with:**
```
python debugtests/compare-runs.py --summary <dir>/mouseaim-rec-v0.90.0-*.csv
python debugtests/flightscore.py <dir>/mouseaim-rec-v0.90.0-*.csv
```

**What each outcome means:**
- `RAILED` on a card **that is not `fixedwing-sweep`** → the unsaturated cards did not do their job;
  the lag bands were sized from `K ≈ 1.28 /s` measured on the Ifrit alone, and a different airframe
  lands somewhere else. Re-size, do not conclude anything about the law.
- `blendRailPct ≈ 0` on `sweep-slow` / `sweep-creep` → **the first unsaturated sustained data this
  project has ever had.** Everything in Q3 and Q4 unlocks here.
- Metrics that agree across the four airframes → the ONE-LAW rule is holding.
- Metrics that scale with **mass** → the law is missing an inertia normalization, which is
  `GENERALITY-REVIEW.md` finding 5 (roll is the least normalized axis, no roll-authority probe) with
  numbers attached at last.

### Batch 2 — the STOL / low-q set

```
DroneAirframe   COIN, trainer, COIN, trainer      (2 lanes each; COIN is the low-limit case)
ScenarioRepeat  8
ScenarioCardSet stol-steps, stol-sweep
```
≈ 25 min. `trainer` is in there as the control: same cards, an airframe with 2× the mass and a
higher limiter. If the law needs different gains for `COIN`, this is where it shows.

### Batch 3 — ENVELOPE: can the law use the airframe at all?

```
DroneAirframe   Fighter1, Multirole1, FastBomber1, trainer
ScenarioRepeat  8
ScenarioCardSet alpha-steps, alpha-sweep
```
≈ 20 min. **Gate on `aoaAboveCeilingPct > 0` at all.**

`alpha-steps` uses ±45° pitch *steps* — a demand the turn-rate cap does not bound — which is why it,
not `alpha-sweep`, is the discriminating card.

**UPDATED 2026-07-31 — this batch is no longer gated on "can the regime be reached".** §1 shows it
can: R33 `Darkreach·obDR6`, `aoaLimiterActivePct` **100.0%** on 4 unrailed replicates, `aoaPeakDeg`
7.4–7.6° against a 10° limiter, at a 95 m/s entry. The old worry below — *"if AoA still never
approaches the limiter, that is the finding"* — is **answered in the negative** and should no longer
be carried as the batch's headline risk. What remains open is what the law *does* there, which is
what `commandIntoCeilingPct` / `qSchedMin` / `gateMinUp`/`Dn` measure.

Two consequences for how to run it:
- **Cheapest first move is not `alpha-steps`.** Re-fly `oblique-6-c` on `Darkreach` with more
  replicates — it already lands the regime unrailed, at an entry condition that has flown.
- **`alpha_metrics` is gated to `alpha_step`/`alpha_hold` tags** (`scorecard.py:1143`), so the R33
  evidence carries none of those metrics. Any re-fly meant to answer *this* batch's question needs an
  `alpha*` segment tag, or the gate needs widening — decide before flying, not after.

The original stake, retained because it is still the shape of the risk: were the limiter unreachable,
the finding would be that the law caps turn rate so far below the airframe's capability that a whole
region of the envelope is unreachable by construction, reframing the next month of work from "tune
the loop" to "raise the ceiling". On the `Darkreach` at least, it is reachable.

### Batch 4 — ATTRIBUTION (A/B, **fleet-wide since v0.94/v0.96**)

Only after Batch 1 says which cards are unsaturated. **The one-drone rule is gone**: #27 closed in
v0.94 (the swept arm is per-aircraft state read through the controller), so every lane runs its own
independent ABBA off its own queue index. In v0.96 all five `e*` cards and both `alpha-*` cards
therefore name the **eight fixed-wing keys that clear the v0.92 gate at 250 m/s** — Fighter1,
Multirole1, SmallFighter1, trainer, VTOLTrainer1, EW1, FastBomber1, Darkreach — and `"count": 1` was
removed. That is **8 lanes × repeat 8 = 64 captures per experiment at ONE lane's wall clock**, read as
eight independent A/Bs, since `compare-runs.py` groups by (airframe, card, arm) and refuses to pool.
Lanes fly concurrently, so lane count does not cost wall clock; replicates per lane does.

**Two hand-set globals remain and both are foot-guns.** `alpha-steps`/`alpha-sweep` declare no
`repeat`, so they fall back to `Scenario/ScenarioRepeat` — set it to **8** for those batches. And
neither they nor `oblique-above-c` declares an `armToggle`, so a value left in
`Scenario/ScenarioArmToggle` from a preceding `e*` batch **would be used**, sweeping a knob nobody
asked to sweep: clear it. Adding `"repeat": 8` to both `alpha-*` cards is the correct fix and breaks
no comparability — neither has ever been flown. Launch/preflight procedure: `cards/README.md`.

| # | knob | card | why that card |
|---|---|---|---|
| E1 | `Control/BelowAlignSuppress` | `oblique-below-c` + `oblique-6-c` + **`oblique-above-c`** | **v0.96: a 3-POINT AXIS, not a mirror pair.** `alignFracH` at −20 / 0 / +20 makes the belowness response a line rather than a difference; `oblique-6-c` is the control and **must not move**. All three arms want the SAME session to be readable as an axis. |
| E1b | `Control/AlignRateLead` | same | separate arm — it is also a 64% roll-damping change, unattributable if armed together |
| ~~E2~~ | ~~`Control/RelativeTurnLead`~~ | ~~`sweep-slow`~~ | **RETIRED — UNFLYABLE 2026-08-02.** The knob and its branch were **deleted in v0.99.1**, and its card `e2-rel-turn-lead.json` was deleted with them. R39-D swept it and it is spent: the term stays relative, only the lever is gone. Do not schedule this arm; `Scenario/ScenarioArmToggle = RelativeTurnLead` now names nothing and will fail-soft to sweeping nothing. |
| E3 | `Control/MarkerRateFeedForward` | `sweep-slow`, `sweep-creep` | ~~above the rail its roll contribution is identically 0.0000~~ **PREMISE REFUTED 2026-08-02 (R39-D) — but FLY IT ANYWAY, for the opposite reason.** Roll stick is the wrong observable for a term that moves a *target*: the feed-forward is worth **55–58% of the standing azimuth error**, and with it OFF the aircraft skids (`\|outY\|` 2–4× higher). What is still worth measuring is the **rail contamination**: the 57% was measured with three airframes on the 72° `MaxBankAngle` wall. Re-fly at `startSpeedCorner: 0.75`, throttle pinned. See `GENERALITY-REVIEW.md` finding 16. |
| E4 | **#21** roll-to-align channel (`lateralHold` ⇒ `blendWeight`) as the arm — the **precursor** | `darkreach-05` geometry | R32 §4: 34–56° of `targetBank` at \|`azErr`\| < 5° on a card whose largest step is 0.35°, on **0 of recs 01–31** and **12 of recs 32–63**. Those 31 clean replicates are the baseline, on the same airframe and card. **Fly this before E5** — see #45. **⚠ AS WRITTEN THIS CANNOT RETURN A RESULT — see the note below.** |
| E5 | **#45** `schedFloor`, expressed relative to a probed quantity | same | Only after E4. Fixing the stand-down first makes *some* departures survivable, which is worse than a departure that is legible. |

> **E4 is broken as specified (verified 2026-07-31, `captures.db`). Do not fly it expecting a
> result; it needs a redesign that is deliberately NOT attempted here.**
>
> E4 arms the roll-to-align channel on `darkreach-05`, using recs 01–31 as the clean baseline. But
> that channel is **already at zero weight** across the whole of that baseline:
>
> | `darkreach-05` | segs | RAILED | `blendRailPct` mean | max | `bankClampActivePct` |
> |---|---|---|---|---|---|
> | recs 01–31 (the "clean baseline") | 124 | **0** | **0.000** | **0.000** | **0.0** |
> | recs 32–63 (post-onset) | 126 | **74** | 60.1 | 100.0 | 52.9 |
>
> `blendRailPct` is exactly 0.000 on **all 124** baseline segments — the arm would suppress a channel
> contributing nothing, so arm A and arm B are the same flight and the A/B returns a null that reads
> as "#21 is not the precursor". Meanwhile the half where the channel *is* live is the departed half:
> **20 of its 32 captures** carry at least one railed segment (74 of 126 segments), and a railed
> segment is no signal by the rule at the top of §6. There is no window in this card where the arm
> both matters and is measurable.
>
> The measurement E4 actually wants is *the onset* — the transition between those two halves — and a
> before/after A/B on a card that only departs after ~35 replicates is not the instrument for it.
> Redesigning it is out of scope for this note; it is flagged so nobody spends a batch on it first.

**#20 no longer has a row here, deliberately.** Its A/B was scoped as "unlock a dormant branch" and
that scoping is retired (§7): the fix moves 0.45% of corpus rows, all at the boundary, so an A/B
would report a null and the null would read as "the diagnosis was wrong". Ship it as hygiene, do not
schedule an experiment for it.

Each card can now carry its own `armToggle` and `repeat`, so **each row above should become a card
file** — then a run is one checkbox and the artifact says what it was. That is the v0.90 payoff and
it is the next thing to build.

### Batch 5 — ROTORCRAFT — **blocked, and here is the unblock**

`rotor-hover` and `rotor-bob` are `startSpeed: 0` = ungated: no placement, therefore **no reset
between replicates**, therefore not exchangeable, therefore not runnable by the harness. A drone
also spawns at `DroneSpawnSpeed` with wing-borne velocity, which is not a hover.

The unblock is a **hover entry condition**: `PlaceOnCondition` needs a branch that writes near-zero
velocity at a low `startAlt` and lets the helo settle through the `arm` segment. The pieces exist —
the placement already moves the whole part assembly correctly and zeroes `velocityPrev` — so this is
a new entry *mode*, not new physics. It is genuinely the riskiest item here (writing physics state
to a rotorcraft), so it wants someone watching the first one. **Do not run it unattended first.**

---

## 5. What changes about the previous plan

| previous | now | why |
|---|---|---|
| E1/E2/E3 as the next step | **Batch 1 first** | all three A/B a law whose bank pipeline is 93% dead. Baseline before attribution. |
| "8 replicates, multiple of 4 for ABBA" | only for **Batch 4** | a baseline has no arm, so ABBA is irrelevant and 4 drones are legal |
| one airframe implied | four per batch | the cheapest coverage available, and the rule's own requirement |
| `fixedwing-sweep` as the workhorse | **`sweep-slow` is the workhorse** | the workhorse was saturated; R22/R24/R25 all confirm 96.9% |
| E3 = "test the AoA path" | E3 = "prove the envelope is reachable" | if `aoaAboveCeilingPct` is 0 again, the law is the finding, not the card |

## 6. Standing rules for every batch

- **A refusal is always a log line.** After any batch: `grep '\[drone\]\|\[card\]' LogOutput.log`.
- **Never pool across airframes.** `compare-runs.py` refuses, and now also refuses across cards.
  Heed it rather than working around it.
- **Read `RAILED` warnings before any metric.** A railed segment is *no signal*, not a bad score.
- **#23 is NOT a fixed signature, and it is NOT harmless.** The old claim — "`rollRate ≈ −59`,
  `leadDeg` 7–14° at `tSeg=0.000` in every placed capture" — was wrong, and R28 measured it: across
  384 captures the median `|rollRate|` at `tSeg=0` is **0.725**, not 59, and **0 of 384** have
  `leadDeg` in 7–14°. **R32 then showed that distribution is bimodal and R28 saw only its lower
  mode**: over 58 placed captures, median 0.753 but **19 of 58 above 5** (max 54.2), `|leadDeg|` to
  **314°**, and **`|outP|` railing at 1.000 on 15 of 58 placement ticks**. The magnitude is set by
  the attitude the *previous* replicate ended in, so a departed replicate hands the next one a
  full-authority spurious command on tick zero. Do not treat the absence of a big `rollRate` as
  evidence the reset works, and **do not carry forward "it decays before the scored segment" as a
  general claim** — it does not on a heavy, low-authority airframe. Full entry: §7 #23.
- One card = one test. Tags unique per card. Adding or renaming a segment tag means updating
  `ScenarioPlayer.cs` **and** `scorecard.py` in the same change.
- **State what a null does NOT cover.** Two narrow, individually-correct nulls compose into a wrong
  belief and no bucket rule catches it — the worked case is `_pitchEff` (ledger header; `L16`).
- **A turn-rate-path A/B must be flown on a SUSTAINED-TURN card.** The `azTR` presence gate
  `Clamp01((|azErr| − 0.5)/1.5)` is **shut on 84–100% of scored rows on every fine-tracking card in
  the corpus** — `alpha-pullup` **100.0%**, `rotor-tilt-hold-lo` 96.7%, `q-lo-300` 95.6%, `place-300`
  94.4%. Arm such a knob on a fine card and the contrast is a coin-flip on a handful of rows. The
  sweeps (`e2-rel-turn-lead`, `e3-marker-ff`) hold the gate open on 99.6–99.7% and are the right home.
- **A dilution or power figure is only meaningful on the card the contrast ACTUALLY FLEW.** Gate
  occupancy is a property of a *stimulus*, statistical power of an *experiment*; check they refer to
  the same captures before multiplying. Ledger `X36` is the worked failure — correct arithmetic,
  empty referent, and it reached this file before anyone checked `armToggle`.

### The bar a batch is scored against, and where it came from

*Rescued 2026-08-05 from `INSTRUCTOR-LOOP.md` before that file was deleted. `debugtests/TOOLS.md`
documents how to run `flightscore.py`; this is why its numbers mean anything.*

**The achievable rate.** Every normalizer comes from the probed sidecar plus live state — no
hand-tuned constant — which is what makes a light jet, a loaded jet, a STOL trainer and a helo
comparable. It is the offline mirror of the ONE-LAW rule:

```
q_ratio     = (rho/RHO0) * (V/cornerSpeed)^2        # cornerSpeed is a SEA-LEVEL number
n_avail     = max(1.05, aircraftGLimit * min(1, q_ratio))
omega_turn  = deg(9.81 * sqrt(n_avail^2 - 1) / V)
omega_avail = min(omega_turn, omega_pitch_cap)
```

Two corrections found while building it, both still load-bearing:

- **The density term is not optional.** Omitting it claims n = 9.0 at 180 m/s at 4 km where the truth
  is 6.4 — **40% high**, which silently reclassifies slow-at-altitude ticks as *airframe-limited* and
  hides real law defects behind "the plane couldn't". With `rho` in, the shortcut agrees with a full
  `n = q·S·Cl(alphaLimiter)/(m·g)` computation off the sidecar's Cl curve **to within 0.5%** — the
  game defines `cornerSpeed` consistently with its own aero, so this is exact, not a fit.
- **`maxPitchAngularVel` is the ASSIST-OFF cap** and never binds on any capture on file. With assist
  on the game uses `gLimit·9.81/max(V, 0.75·fbwCornerSpeed)` — note `fbwCornerSpeed`, the FBW's, which
  is the same trap `#41` and `AIRFRAMES.md` trap 6 record. Cross-check at R21's sustained point: that
  branch yields **19.26 °/s** against `omega_turn`'s **19.14**.

**The demand** is `omega_target = min(omega_avail, off / tau_feel)` with `tau_feel = 0.25 s` — the
*one* human-anchored number in the whole metric, and a CLI flag precisely so it is recalibrated rather
than argued about. **The score** is `e = edot / omega_target`. A tick is `ON_TARGET` (`off <= 1°`, not
scored), `AIRFRAME_LIMITED` (`turn_rate >= 0.85·omega_avail` — *there was no better way*, law work here
is wasted), or `SCORED`. That split is the whole value of the thing: it turns "the mod feels bad here"
into either *the plane can't* or *the law won't*.

**Three acceptance levels, in increasing order of honesty.** (a) **Absolute** — a segment averaging
`A >= 0.7` with no `REGRESSING` mass is flying well; this bar is a hypothesis until someone scores a
capture the maintainer judges as feeling good. (b) **Noise floor** — no A/B claim is admissible below
`≈ 2.8·sd/sqrt(n)`, and this is why replicates are **staggered**: identical segments flown at the same
wall-clock instant share a frame hitch and fake a *tighter* floor. (c) **Ratchet** — the champion run
per (airframe × card) cell; a change must beat it by more than the floor to land.

**The metric's own acceptance test, kept because it is the reason to trust it:** it must reproduce a
defect we already understand. In the R21 sweep the marker leads the nose by a standing ~9.4° that never
closes while `aoa` is 7.3° against a 27° limiter and `g` is 5.73 against 9. A correct metric scores
those ticks **`SCORED` + `STALLED`**, never `AIRFRAME_LIMITED`. If it says airframe-limited, the metric
is wrong, not the recording.

> **THE CONE TRAP — this one bites tonight.** `micro1..10` and `fine` are **entirely sub-degree**, so
> at the default 1° cone they read 100% `ON_TARGET` and **score nothing at all**. The maintainer's
> actual complaint — fine aim, small movements — was invisible to measurement *by construction* until
> someone passed `--cone 0.2`, where the same segments turn in 0.58–0.92 with **11–29% REGRESSING** and
> **1.1–1.7 command reversals/sec** against 0.1 in a sustained turn. **Either size the segment to the
> cone or state the cone as part of the card.** A fine-aim result quoted without its cone is not a
> result. (Related and already established: `S6` — the fine-cone regression scales with *step size*,
> not with gate activity, so a cone change moves what you can see, not what the law does.)

---

## 7. The numbered backlog

Sections 2 and 6 cite these by number. This is where the numbers resolve. It is the **durable**
list — the session task list holds only what is in flight right now, because a backlog rendered
every turn is a backlog nobody reads.

**THIS TABLE IS THE ONLY AUTHORITY ON WHAT A `#n` MEANS.** Reconciled 2026-07-31 after two agents
assigned numbers concurrently. Three rules, because all three were broken at once:

1. **A number is allocated here first, and it is `max(existing) + 1`.** Never reuse a gap — the gaps
   (15–18, 22, 24, 26, 28, 32, 35, 40, 42, 43) are retired numbers, and a reused one reads as a
   *different* item in every document that already cites it. ~~Highest in use is **#46**.~~
   **STALE — highest in use is #85 (#81–#83 allocated here 2026-12-21, #84–#85 2026-12-22), in a scheme this table does not carry. See RECONCILIATION below
   before allocating or citing anything.**
2. **`GENERALITY-REVIEW.md` findings are a SEPARATE namespace.** The R32 batch doc cited
   "`GENERALITY-REVIEW.md` #16" and "#18"; those are that file's finding numbers, not backlog
   numbers, and backlog #16/#18 do not exist. Write the filename with the number or don't write it.
   The backlog items that *correspond* to those findings are **#21** (finding 16) and **#45**
   (finding 18).
3. **The #45 collision is resolved as follows: #45 is the AoA-schedule authority failure, and
   nothing else.** The "belowness axis" work that was also being called #45 is **not a backlog item
   and needs no number** — it is experiment **E1** in §4 Batch 4, its card (`cards/oblique-above-c.json`)
   is already written, and its setup is in `cards/README.md`. A shipped card with a runbook entry
   is not backlog. Do not re-number E1 into this table.

---

### Item index — resolve a `#n` without reading §7

**§7 is long and three numbering schemes are in play. Read RECONCILIATION below before citing any
`#n`.** This table says where each number resolves; grep the `#n` if the line offset has drifted.
Always cite as `LAW-CHARACTERIZATION.md §7 #45` — the bare number is ambiguous across documents.

<!-- BACKLOG-INDEX:BEGIN — regenerate when you add an item; #n and status are what matter -->

| `#n` | status | item | line |
|---|---|---|---|
| `#14` | CLOSED — FAIL (R63, `LAW-LEDGER.md` X40; keep the clamp) | `predFloor` hard 0.30 step → wants a continuous lead-confidence blend | 940 |
| `#19` | OPEN — instrument | Drone **loadout** matrix — the `Spawn` parameter is a `Loadout` object, not a name | 733 |
| `#20` | OPEN — law | `PEffRevThresh` floor branch: the `>=` makes it unreachable **from the v0.67 self-probe path** | 719 |
| `#21` | OPEN — law | `lateralHold` rails at 7.5° and zeroes the whole bank pipeline | 720 |
| `#23` | OPEN — law | Placement-tick reset: `ChaseController.Forget(ac)` does not take effect on the placement tick — `… | 722 |
| `#25` | OPEN — instrument | `RecordKey` silently fails to stop a capture when the local aircraft is gone | 732 |
| `#27` | CLOSED | concurrent A/B. The swept arm moved off `Cfg` and onto the aircraft (`ChaseController.Arm()` | 750 |
| `#29` | CLOSED | no disk card had loaded *at all* from v0.71 to v0.90. `JsonUtility` silently dropped | 740 |
| `#30` | CLOSED | two-seat airframes double-stepped the card clock **and** the control law. `Aircraft.pilots` | 742 |
| `#31` | CLOSED | a card now owns its own fleet (`airframe` comma list + `count`). v0.91 | 747 |
| `#33` | OPEN — instrument | Pillar 1 | 728 |
| `#34` | CLOSED | a lane whose airframe cannot fly the card's entry speed is refused **pre-spawn**, off | 748 |
| `#36` | OPEN — instrument | Pillar 2 rework | 729 |
| `#37` | CLOSED | `frameMs` measured nothing: `Time.unscaledDeltaTime` read inside `FixedUpdate` returns | 744 |
| `#38` | OPEN — instrument | Card **altitude budget** unchecked at preflight. Measured on R27: `oblique-below` loses 4323 m wo… | 730 |
| `#39` | OPEN — instrument | `startSpeed: 0` means **both** "hover" and "not specified" | 731 |
| `#41` | CLOSED | `startSpeedCorner` resolved against **the AI's** `cornerSpeed`, not the flight model's, so a | 754 |
| `#44` | CLOSED | damaged replicates are now **self-identifying and auto-aborted**: CSV column `dmgFrac` | 775 |
| `#81` | OPEN — law (armed; v1 R54, v2 R60, v3 R64 and v4 R70 all FAILED, v3 and v4 on responsiveness too; v3 on a sustained track R65 FAILED, wrong axis; pitch twin `PitchTrueIntegral` R69 halves the track sag but FAILED its stability pass at the print floor; R72 steps: no carried bias, FAILED on +0.01–0.04° elevation overshoot; the no-integrator alternative `PitchRateFeedForward` R73 nulls the track sag but FAILED stability (2)(3)(4): 2 Hz stick noise, slow `azErr` wander, `Darkreach` roll-in over-pull) | The yaw axis has no true integral; `YawTrueIntegral` armed (`LAW-LEDGER.md` G10, L19, X38, X41, X42, X44, L24, L27, L28) | 918 |
| `#82` | OPEN — law (corner card FLOWN R62, `L22`; diagnostic arm FLOWN R66, `L23`: the suppressor is CAUSAL, its pre-v0.85 form is not a template; below-corner card FLOWN R68, `L25`: (b) ABSENT, contrast PARTIAL, same cost pattern; gate lever `BelowSuppressClosureGate` FLOWN R71 with a pure-down leg, `L26`: FAILED, it pre-releases in every settled hold; v2 re-armed FLOWN R75, `L30`: FAILED, a late partial release mid-hang buys ~0.5 s and costs the pure-down step; v3 entry-shape latch FLOWN R78, `L34`: the trigger works and the diagonal speed-up is kept, but it FAILS on the released roll-out's +1–2 roll crossings, and `elDn` is confounded by leg order; default stays OFF; pitch-command decomposition R96 (B46): the coordinating pull brakes the pushover on 5/5 slow lanes, `L52`; `CoordPullLiftSide` FLOWN R98 (B48): FAILED, 1–28 % faster and +2 roll crossings, `L53`; R101 (B49) on the drift: VOID on exposure, ×0.66–0.88 at best, the rest of the error is LATERAL, `L54`; R102 (B50): any bank-keyed pull deepens it, `L55`) | Below-nose targets: weak pushover upright, roll-channel fight inverted (`LAW-LEDGER.md` L21) | #82 |
| `#83` | OPEN — law (`PitchRateFeedForward` v1 FAILED its step gate R74, `L29`; v2 (e093f0e, raw sample dropped above `_rpsRefNow`, second 0.3 s low-pass) PASSED the track gate R76, `L31`; v2 step gate R77 (B23) FAILED as written on three print-floor misses, `L32`; re-flown R79 (B25, n 6 v 6) PASSED every clause, L33; default ON since v1.0.8; corner-speed 4.5°/s track R81 (B28) FAILED do-no-harm on (4) `EW1` roll-in over-pull and (5) `Darkreach` up-gate share, L35, gain kept 10/10; R80 (B26), the below-corner track, FAILED stability (5) as written on the AoA-gate share (`trainer`/`COIN`), gain 9/9, `L36`; 12° corner steps R87 (B36) inert on 9/10, FAIL as written on `Darkreach` `obDL`, PROVISIONAL (A n 2), `L41`; the 2.5°/s oblique drift R86 (B34) is VOID as written on exposure (c), and would FAIL: up-leg lag cut ×0.11–0.55 on 10/10, down-leg `obDL` worse on `CAS1`/`FastBomber1`/`SmallFighter1`, and an existing 0.5–0.7 Hz up-leg bank/pitch oscillation enlarged (roll flips up on 6 keys, `Fighter1` bank 5.3 → 7.8°), `L42`; v3 (13c61ff, default OFF, marker rate on a 1 s low-passed body-up) on 6° steps R89 (B39) inert, PASS (NULL) as written, `L43`; v3 on the 2.5°/s drift R88 (B37) FAILS, PROVISIONAL (B n 3): indistinguishable from v2, up-leg lag cut kept, `obDL` harm on `CAS1`/`FastBomber1` kept, and the bank rocking NOT reduced (`Fighter1` `obUR` 5.2 → 8.1°, v2 7.8°), `L44`; v3 on the 2.5°/s track R90 (B40) keeps v2's lag cut (body-vertical ×0.00, 8/8; `azErr` ×0.16–0.28) and FAILS as written on one sub-quantum cell, (3) `EW1` sd(`outP`) ×1.15 (0.00303 → 0.00349), `L45`; the no-code discriminator R92 (B42, `PitchTrueIntegral` on the drift card, gate ON in both arms) is INCONCLUSIVE: lag cut only ×0.72–0.78, `Fighter1` rocking up 2° on both up legs, `Multirole1` flat, `L47`; the gate-off re-judge R93 (B43) is CONTROL MISSED as written, because its R59 reference carried the gate, and FAILS if scored as if the control held: lag cut ×0.23 / ×0.26, but `Fighter1` `obUR` rocking 3.2 → 7.0° with the gate off in both arms, so the rocking is the feed-forward's, `L48`; the gate-off PTI re-fly R94 (B44) is INCONCLUSIVE as written, PROVISIONAL (A n 3): `Fighter1` `obUR` rocking 2.7 → 7.2° on a ×0.95 lag cut, `Multirole1` `obUL` flat, so `Fighter1`'s rocking is not feed-forward-specific, `L49`; marker-free successor `PitchTurnFeedForward` R102 (B50) removes the lag on 18/18 key-cards and FAILS on roll-in, drift down legs and stability, `L55`) | The pitch-rate feed-forward's marker-step impulse (`LAW-LEDGER.md` L28, L29) | #83 |
| `#84` | OPEN — law (roll-in world-elevation climb; R83 B29 VOID, valid keys refute roll authority, pull-driven, `L38`); R85 B33: CoordPullFlownBank FAILS its step gate, `L39`; R84 B32: CoordPullFlownBank FAILS the track ((r1) `EW1` ×0.98), `L40`; R95 B45 decomposition: roll-in climb COORD-DRIVEN 2/2 keys, tail lag ERROR ALONE, `L51`; R98 B48: `CoordPullLiftSide` is inert on the roll-in, `L53`; R102 B50: `PitchTurnFeedForward` raises the climb 0.17–0.67° on 10/10 keys, `L55` | the roll-in to a sustained turn climbs the nose 0.3–2.7° above the target in world elevation | 944 |
| `#85` | OPEN — law (R91 B41: `IntegralStallGate` HARM as written on the drift card, `L46`; keep, re-scope or delete is the maintainer's call) | `IntegralStallGate` (v0.83, default ON) buys a smaller down-leg error and costs reversal overshoot and up-leg bank rocking | 946 |
| `#86` | **OPEN, not started (maintainer idea, 2026-12-22).** Let the law predict its own airframe the way a pilot does: a small live model of roll, pitch and push response, seeded from the FBW probe and corrected by measured response, used to choose between pushing and rolling over and to time the roll-out. One algorithm for every airframe, no per-plane table. `LiftVectorLaw` already holds the first piece (`_rollAuth`, the measured roll rate per stick, sets its roll gain and its time-to-close estimate). Gate: only after `LiftVectorLaw` has flown (B51/B52); first check whether that estimate matches the flown closing times, because a better model only pays where the estimate picks the slower way. | | |
| `#87` | **BUILT 2026-12-23, not flown over hills. Ships off, as experimental: before it can be on again it must stop feeling like it fights the pilot.** For ground up to 45 deg steep, never more than holds height, 0.3 s smoothing; simulator, 356 flights at 20 to 35 deg slopes: tilt off the slope 23 to 18 deg, hits 46 to 44. Still open: a hand flight in hills, buildings. The idea (maintainer, 2026-12-23): crash protection levels the wings to the horizon; level them to the ground ahead instead, so on a hill that falls away to the left the aircraft tilts left and the pilot's pull goes straight away from the slope. `CrashGuard` already has the ground's normal (`_cgPathN`), so the bank it goes to at full danger becomes the slope across the heading instead of 0. To settle: a cap (a cliff beside the path must not mean 80 deg of bank), smoothing over rough ground and buildings (one ray, its normal jumps), and that the wings stay close enough to level to hold height. Needs hills: the test range is sea, so the simulator first, then by hand. | crash protection, `LAW-LEDGER.md` L89 | |
| `#88` | **BUILT in v1.2.0 (`Aim/TurretsFollowAim`, default ON), checked in single player by a scripted run 2026-12-24, not flown by hand (idea from oguzdeler, PR #10).** `AttackHelo1` gun: 0.0 deg off the marker once it has turned there (32 deg/s); `UtilityHelo1` door guns: each on its own side. In third person a hand-aimed turret does not follow the pilot: the game only feeds it the view direction in cockpit view (`Turret.FixedUpdate`). `AimRig.PointTurrets` feeds it the marker, or the view during free-look, through the game's own `SetTurretVector`; in the cockpit it still follows the view. Still needs a flight on a server, because it sends to the network. | no law change | |
| `#89` | **OPEN, small (found 2026-12-24).** `PilotThrottlePatch` (v0.74, the Update-time half of a card's throttle ownership) is never registered: `Awake` has no `PatchAll` for it and git shows none before. So on a card flown BY HAND, a throttle lever at zero can still open the airbrakes between fixed steps. Drones are not affected. Register it (harness build only) or delete it. | harness only | |
| `#45` | OPEN — law (`AoaSchedFloorRelative` first flown R97 B47 on the corner track: NO-GAIN as written, PROVISIONAL, AoA-safe, acts on `Darkreach` only, `L50`; the departure geometry is still unflown) | AoA-schedule AUTHORITY FAILURE — the first genuine LAW defect in a while; everything else found l… | 718 |
| `#46` | CLOSED | the **`SplitSpec` one-slash divergence**. `ScenarioPlayer.SplitSpec` split on the FIRST | 765 |

<!-- BACKLOG-INDEX:END -->

### RECONCILIATION 2026-08-02 — this table is BEHIND, and three schemes are in play

**Read this before citing any `#n`.** Rule 1 above still says "highest in use is #46". That is false as
of 2026-08-02. Reconciled by reading every `#n` occurrence in the repo:

| scheme | range | where it lives | status |
|---|---|---|---|
| **A — this table** | #14 … #46, gaps 15–18, 22, 24, 26, 28, 32, 35, 40, 42, 43 retired | `LAW-CHARACTERIZATION.md` §7 | The documented authority. **Behind by ~34 numbers.** |
| **B — the working task list** | #1 … **#80** | the session task list; cited by `CHANGELOG.md` | Live and in active use. **Not on disk anywhere** except through its citations. |
| **C — per-document follow-ups** | `#53a–c`, `#54a–e`, `#55a–g` | the retired R36 / R37 / R39 batch docs | Document-local, and **those documents no longer exist** (consolidated 2026-08-02). The number was the document, the letter the item. Never backlog numbers; treat a bare `#53`/`#54`/`#55` as unresolvable. |

**Where A and B disagree — the part that will cause a real misreading:**

1. **`#46` means two different things.** In scheme A, #46 is the `SplitSpec` one-slash divergence,
   **CLOSED in v0.96** — re-verified 2026-08-02, `python debugtests/test-spec-grammar.py` passes both
   halves. In scheme B, #46 is **open**. They are not the same item. Never write a bare `#46`.
2. **`ledger #51` and `ledger #12` do not exist in this table**, yet both are cited *as ledger numbers*
   in `ARCHITECTURE.md`, `CLAUDE.md`, `CHANGELOG.md`, `cards/ALPHA-CARD-REDESIGN.md`,
   and `CHANGELOG.md`. They are **scheme B** numbers
   mislabelled "ledger". Their meanings are unambiguous from context and worth recording here:
   - **#51 — the placement part-shed bug.** OPEN and *instrumented, not fixed*; two attempted fixes are
     in the `MoveAssembly` graveyard (v0.96.1 tautological audit; v0.97.0 `Repair`, which killed 32/32
     placements). The bar for a third attempt is `R39-F-darkreach-damage.md` §9. See `CLAUDE.md` →
     `ScenarioPlayer.cs`.
   - **#12 — the per-replicate reset shape**: every field `Finish` resets must also be reset by
     `NextCard`. Now enforced as a `check-architecture.py` invariant (v0.99.1).
3. **Scheme-B numbers cited as shipped in v0.99.1 — #61, #63, #70, #71 — are CLOSED**, and are
   correctly absent from the open list. This is a consistency check that scheme B is being maintained.
4. **`GENERALITY-REVIEW.md` findings remain a fourth, separate namespace** (rule 2 above). Finding 16 ≈
   backlog #21; finding 18 ≈ backlog #45. Write the filename or write nothing.

**The open set as of 2026-08-02 (scheme B):**
`#45 #46 #47 #51 #53 #54 #55 #59 #62 #64 #66 #72 #73 #74 #75 #76 #77 #78 #79 #80` — 20 items.

**UNVERIFIED, and deliberately not guessed:** only **#45**, **#51** and **#64** (the wrong R35
`alpha-steps` figure — *fixed* 2026-08-02 in `plans/next-card-grid.md` and `LAW-WEAKNESS-MAP.md`; the
correct result is 7 of 8 airframes on the limiter, 2 of 8 past the ceiling) can be mapped to content
from disk evidence. **#53/#54/#55 are probably the R36/R37/R39 document follow-up bundles** (scheme C),
but that is an inference from the number matching, not a verified mapping. The remaining twelve —
#47, #59, #62, #66, #72–#80 — **have no disk evidence of their content at all.** They are listed so a
reset agent knows the count is 20 and that the ledger cannot yet resolve them.

**The substantive open work IS recoverable from disk** even where the numbers are not — it is
enumerated below, which is the authority on ordering.
**To repair this properly: the next agent holding the live task list should write its 20 open items
into the table below with their scheme-B numbers, then delete scheme A or renumber it into B.**
Two schemes with one overlapping, contradictory number is the worst of the three states.

---

### Open work, from disk — content, ordered. UPDATED 2026-08-02 after R41.

The dependency argument for the ordering is preserved inline below. Evidence for every closed item is
in `LAW-LEDGER.md` (the finding IDs are given); `debugtests/CAPTURES-DB.md` → *The batch index* maps
run tags to where their conclusions live.

**Tier 0 — before anything flies.** ~~Deploy v0.99.1, re-copy `cards/*.json`, delete
`e2-rel-turn-lead.json`, archive R39.~~ **DONE** — R41 flew on v1.0.0 with the cards re-copied.
Standing items from it, still true every batch: **re-run `--with-rows` per batch** (a `--rebuild` drops
every materialized row, so per-row queries silently have nothing to read), and **archive out of
`<game>` before the next game start** overwrites `LogOutput.log`.

**Tier 1 — code fixes that gate a re-fly.**
- ~~(a) the **helo probe call order**.~~ **CLOSED** — `heloOk = 1` on 108,987/108,987 rotorcraft rows
  in R41, against `false` on 48/48 in R39 (ledger **H1**). The `heloOk` column landed with it, so what
  cost R39 a row-by-row reconstruction is now one `select`.
- ~~(b) `bankClampActivePct` must not fire on a rotorcraft.~~ **CLOSED by the exposure mechanism** —
  v1.0.0 withdraws the metric on those segments instead of publishing it. Zero railed rotorcraft
  segments in R41, against R39's spurious `RAILED at 100.0%`.
- ~~(c) `wobble_scan` on the `hover_hold` / `bobup` arms.~~ **CLOSED** — `wobbleCoherenceAzErr` is
  populated on every R41 hover segment, where R39 had none.
- **(d) the `qSched` 0.3 floor, before any STOL re-fly. STILL OPEN.** At a real 90 m/s entry the floor
  catches **6 of 10** airframes and the re-fly measures the clamp rather than the law. Suggested shape:
  keep the floor, derive it from `_pitchEff` / measured achieved-vs-commanded rate rather than a
  literal — the estimator already exists. (This is the same constant as **#45** below.)
- **(e) `dmgFrac` — write the row BEFORE the abort check. STILL OPEN.** One row before `Abort` makes
  the column real; today it is a guaranteed constant that has misled four analyses (ledger **X24**).
  Prefer the fix to deleting the column. Either way, **index the abort's detached ratio as a capture
  column** — it is currently the only reliable damage signal and it lives in a string.
- ~~(f) `ArmOf(0) = 0`.~~ **CLOSED BOTH SIDES IN CODE — but NOT YET VERIFIED IN FLIGHT.** R41 caught it
  converting a null into an apparent 30% win (ledger **X27**). Analysis side:
  `compare-runs.py._anchor_replicate_filter`. Law side, v1.0.1: replicate 0 is a **warm-up armed as
  neither**, so `repeat − 1` must divide by 4 — cards want 4k+1 and `repeat: 8` warns. **R42 could not
  test it**: no rotor card declares an `armToggle`, so no `arm=` appears on any R42 `# config` line and
  `arm=-1` had no opportunity to be written; `compare-runs.py`'s silence on the anchor filter is
  because `_anchor_replicate_filter` is reached only from `_arm_comparisons`, which requires both arms.
  Ledger **O14**. **The `snapBackM = 0` stratum itself is undiminished** — 6 of 24 captures on each
  R42 rotor card, one per lane — because the fix re-labels replicate 0, it does not remove it, and on
  an *unarmed* card it is still pooled with its three siblings.

- **(g) NEW (R43) — the O11 re-fly needs a HUMAN, and that is the only piece left.** R43 flew the test
  ledger **O11** prescribed and it came back clean: 12 captures, `Fighter1` (= the field airframe
  FS-12), `Multirole1`, `SmallFighter1`, settled tails at **407–505 m/s / q 71.6–112.3 kPa**, `outR`
  sd **0.0007–0.0045** against a 0.05 fail threshold, `wobbleEpisodesOutR` 0 on **48 of 48** tails.
  The one thing a card cannot script is the pilot: the harness marker feeds `azErr` a smooth ramp, a
  hand on a mouse feeds it continuous micro-motion. **Do this before any roll-normalization code:**
  sandbox key → `Fighter1` → level ≥350 m/s at 4000 m → `ShowDebugHud` on → hold the marker ~1° off
  boresight for 30 s. Fail = `outR` sd > 0.05 with sustained sign flipping while `tBankE` ≈ 0. Then
  repeat with pylons (a card cannot set stores; R43's FS-12 was clean at 13.57 t). If both are clean,
  O11 moves to REFUTED for v1.0.3 and the roll work is justified on structure alone, not on a field
  report. Ledger **O11**, `GENERALITY-REVIEW.md` finding 5.
  **R67 (pipeline B13, ledger `X43`) closed the scripted half with amplitude:** R61's ±6°, 1 s reversal
  train at 389–421 m/s on the same three keys, `|outR|` p90 0.37–0.56, is CLEAN (off-harmonic 1–3 Hz
  power ≤ 0.37 %, `stickFlipRateR` ×0.61–1.12 of 250 m/s). No harness card is left to fly for O11;
  the hand-fly and the pylon case above are the whole remaining item, and neither is a pipeline batch.
- **(h) SHIPPED v1.0.4 — closed by (i)'s option 1.** `TestDrone.DeckSpreadFlown` collapses the deck to
  one ring whenever the card declares `startAlt`, and the false claim is out of `TestDrone.cs`'s design
  comment and `ARCHITECTURE.md` L1.6. The deck keeps its lane-packing job on a card that declares no
  `startAlt`, which is the only case where it ever reached the flight. Original text follows.
- **(h) NEW (R43) — `DroneAltDeckM` does not do what the harness says it does.** The deck sets the
  drone's **spawn** altitude; the card's placement then teleports every lane to its declared
  `startAlt`, so `entry_alt_to` has exactly one distinct value per card across R41/R42/R43 and the
  `[drone] … the decks are at 2500 and 5500 m and no lane flies 4000` log line describes an intent
  the data contradicts. Ledger **X32**. Blast radius is one card (`hs-hold` is the only one that ever
  declared a non-zero deck), but the claim is repeated in `TestDrone.cs`'s own design comment
  ("altitude becomes a BALANCED experimental factor crossed with airframe"), which is how it got into
  a card. **Either** make placement offset by the lane deck **or** delete the claim and keep the deck
  as the lane-packing device `RingRadius` needs. Until then a card's only q lever is speed, and speed
  is confounded with airframe. Related: the Tier 2 `DroneAltDeckM` default contradiction below.
- **(i) SHIPPED v1.0.4 — OPTION 1, and only option 1.** `TestDrone.DeckSpreadFlown(Preflight)` returns
  0 whenever `Card.Declared(p.StartAlt)`; `LaunchFleet` resolves `_laneDeckM` through it, so the deck
  count, ring radius, `DeckOf` and `deckOff` all collapse together and the anchor placement's `dPos` is
  exactly (0,0,0). **The `sc_wingAngleMaxDeg` refusal gate (option 2) was NOT shipped** — one or the
  other, per this item. The confirmation card is `cards/place-anchor.json`; **its entry speed is
  corner-relative, not the `startSpeed: 250` specified below**, because 250 is above `QuadVTOL1`'s
  0.95×Vmax gate ceiling of 141.2 m/s and would have refused both of its lanes pre-spawn. Two things
  this item asked for are now unobtainable and that is the intended outcome: there is no card-side
  route to a non-zero anchor displacement any more, so **the pre-fix arm cannot be re-flown** and the
  open half of `I12` (does `QuadVTOL1` die through `TiltWingController.RotatorLinkage`?) is
  unfalsifiable in-harness. Original text follows.
- **(i) NEW (R44) — refuse the ANCHOR placement, don't fix the teleport.** A card that pins a non-zero
  `DroneAltDeckM` spends its whole first placement moving the lane off the deck, and on a
  variable-geometry airframe that is **100% fatal** (ledger **I12**, 31/31; the R43 speed premise is
  **X33**). The teleport primitive is fine — the same airframe survives 26.3 km mid-run — so this is
  **not** a `MoveAssembly` change (see its graveyard comment). Two one-line shapes, in preference
  order: **(1)** spawn the lane at the card's `startAlt` when the card declares one, so the anchor is
  the zero-displacement placement it already is on every `deck = 0` card — this also closes **(h)**
  by deleting the contradiction rather than honouring it; **(2)** if the deck must stay, refuse the
  card pre-spawn when `DroneAltDeckM ≠ 0` and the airframe probes a wing-angle range (the
  `wingAngleMin/Max` probe already runs — it is `sc_wingAngleMaxDeg` in every sidecar), the same
  shape as the v0.92 envelope gate. **Ship exactly one and re-fly the confirmation card below;**
  shipping both destroys the contrast.
  - **The confirmation card.** `place-anchor` — airframes `FastBomber1, QuadVTOL1, Multirole1`
    (the two variable-geometry keys plus a fixed-wing control), `startSpeed: 250`, `startAlt: 4000`,
    `count: 6`, `repeat: 5` (4k+1, **X27**), pinned `DroneAltDeckM: 3000`, geometry copied from
    `place-noop`. On today's build it must reproduce **FastBomber1 dead / Multirole1 alive**; whether
    `QuadVTOL1` dies is the open half of **I12** — it is the only other key with a Transform-writing
    geometry controller and has never been given a non-zero anchor. Pass after the fix: 30 of 30
    captures complete, `entry_alt_from == entry_alt_to` on every replicate 1. Fail: any
    `abort: aircraft gone` at 0.0 s.

**Tier 1b — FOUR analyses that need ZERO flying, added 2026-08-05. Do these before anything is flown,
because three of them change how an existing batch reads.** Numbers deliberately not allocated — see
the RECONCILIATION above; cite them by ledger ID.

- **The two mid-run `aircraft gone` aborts** (ledger **O15**). SQL:
  `airframe='FastBomber1' AND entry_snapBackM>0 AND stop LIKE '%aircraft gone%'` — 2 of 357. If either
  landed during a wing slew, `O15` becomes a finding and tonight's placement fix has a sibling still
  live; if both are ordinary departures, `O15` closes NO and the variable-geometry story is finished.
  **Cheapest item on this page and it is the one that can still surprise us.**
- ~~**Presence-gate power accounting**~~ **— DONE, and it came back NULL. See ledger `X36`.** The
  premise had an **empty referent**: `oblique-6-c` is `armToggle: "none"` with `arm` NULL on all 304
  captures, so no A/B was ever diluted by its gate. Measured dilution on the cards the contrasts
  actually flew (`e2-rel-turn-lead`, `e3-marker-ff`, gate open 99.6–99.7%): **1.004×**. `X22` and `A1`
  stand unmoved. **The salvageable half is a STANDING RULE, now in §6: any turn-rate-path A/B must be
  flown on a sustained-turn card.**
- **Carry-over vs energy** (ledger **L18** vs **L8**). Twelve filter states cross segment boundaries
  unreset; `iGate` is a sawtooth locked to the boundary. One SQL pass with the **preceding** segment
  tag as a covariate separates them, because carry-over predicts the same position effect as energy
  accumulation *and predicts it will not track energy*. `L8` rests on n=3 and should not be cited
  unqualified until this runs.
- **Read `stol-steps`' `elDn40`/`elUp40` pair — the free half of the `S5` re-fly** (ledger **S5**,
  `LAW-WEAKNESS-MAP` **W11**). `S5` is the repo's primary characterisation of the maintainer's
  number-one complaint and was **demoted from ESTABLISHED to PLAUSIBLE on 2026-08-05**: 15 `elDn`
  segments, **13 on one airframe**, last flown **R19 / mod 0.77.0** — eight releases *before*
  `BelowAlignSuppress` shipped to fix the very loop it describes. `oblique-28` is the proper re-fly,
  but `stol-steps` already carries a **modern mirrored ±40° elevation pair, 75 + 75 segments across
  R39–R41**, and nobody has ever read it for this question. It is `X25`-compromised as *STOL* data;
  the **mirror geometry** may still be readable, and if it is, it is a hemisphere contrast on the
  current code base for the cost of one query. Do this **before** `oblique-28` flies, so that batch
  is a test rather than a confirmation.
- **Re-read `O11`'s field diagnosis against `tBankE`, not `targetBank`.** `targetBank` has been dead
  since v0.60 and is still CSV column 8; on `place-390`, 17.6% of rows read it < 0.05° while `tBankE`
  reads > 2°. The ~2 Hz cycle stands; *"the outer loop was commanding nothing"* does not, until re-read.

**Tier 1d — ONE crossed order pair at a different geometry and roster** (ledger **D14**). `D14` — *a
leg's score depends on the DIRECTION of the leg before it, independent of position and of accumulated
energy* — is ESTABLISHED off `oblique-12-fwd`/`-rev`, which is the corpus's **only order-crossed
design** and is reusable far beyond this question. But it is one card pair, **3 airframes, 12°
geometry, one law version**. A second fwd/rev pair at a different step size and a wider roster is the
single measurement that lifts `D14` from "established for that design" to unconditional, and it costs
one batch. **Do not spend a batch on the filter attribution (`L18`) instead** — nothing in a crossed
order design isolates a filter, because bank, the integrator and energy all cross a boundary too.

**Tier 1c — the one card this adds, and it is an AMPLITUDE card, not a speed card** (ledger **L17**,
`LAW-WEAKNESS-MAP` **W10**). `OutputSlew = 6.0` is the law's only nonlinearity, sits in series with all
three axes, and has never been varied in 3,327 captures across 35 batches. Its describing-function
onset is `R/(2πA)`: **1.91 Hz** at the field's ±0.5 stick, **~80 Hz** at R43's 0.012 — so R43 was
*structurally incapable* of exciting it, which is why it could fly 407–505 m/s and settle nothing.
The card must put the **stick** where the onset is; speed is not the axis. Fly the amplitude card
before anyone proposes changing the 6.0.
**Status 2026-12-21: RE-FLY REQUIRED.** R55 flew the card pair (`slew-r06`/`slew-r20`, pipeline B2), and it is VOID. At `count` 16 the ring is 15 377 m, so every lane flew NO 0.35's simple physics (`LAW-LEDGER.md` **L20**). Its limiter occupancy (11 066 of 79 326 intervals at the rail) is a merged-model observation, not evidence. Re-fly the same pair at `count` 8 and `repeat` 9, and run the card's check-first occupancy query on that run. **Update (R57, pipeline B4, `LAW-LEDGER.md` I14):** `KeepComplex` now keeps a 16-lane ring complex (16/16 spawns; 64/64 placements past 22 km completed), so `count` 16 is valid on 0.35 again. `count` 8 is no longer forced; keep `repeat` 9 for n ≥ 4 per arm.
**Status 2026-12-21 (R61, pipeline B7): FLOWN, the limiter hypothesis is FALSIFIED at 250 m/s** (`LAW-LEDGER.md` **X39**). The amplitude half worked: arm A rails on 15.1 % of roll intervals and the stick passes ±0.5 on every lane. Neither arm limit-cycles, `stickFlipRateR` does not move (×1.00), and raising 6 → 20 buys no responsiveness (scorecard ×1.00/×1.00). Keep the 6.0. **What is left of `O11`:** the field cycle was at 348–423 m/s and R61 flew 231–309, so the one unflown cell is the same reversal train at ≥ 350 m/s on the keys that survive placement there (`X33`).

**`PitchEffRelax` (ledger `L16`, no `#n`): CLOSED 2026-12-21, NULL and FAIL.** R59 (pipeline B5) released the `_pitchEff` latch on `ob-dwell-2` geometry. `pEff` went to 0.98–1.00 on DOWN legs, but no low-latch lane improved by 10 %, and one `EW1` flip cell failed the stability gate (`LAW-LEDGER.md` **X37**). Do not ship it or re-propose it for responsiveness. The fast lanes' DOWN legs still park at 9–12° tail \|el\| with `pEff` at 0.99+, so the down-leg deficit is not the latch: see **#82** / `L21`.

**Tier 2 — docs the checker cannot see.** The v0.94 fleet-ABBA safety argument in `CLAUDE.md` (replace
with "`frameMs` is a per-row column, so covary or drop"); the `DroneAltDeckM` default contradiction
(source says 0, it is 3000); two load-bearing corrections to the `MoveAssembly` graveyard — *"always a
POSITION bug, never a load one"* is wrong (load produces position through joint-solver residual), and
the sweep-latency reading of 0.114 is wrong (it is subtree size, ledger X24); `alpha-sweep`'s note
miscalling FastBomber1 and Darkreach "the 5.0 gLimit airframes" (their sidecars read 8.0 and 4.0); the
`[card] … start` line's derived sweep rate, wrong by 2.7× and the operator's only pre-flight read of the
demand; **`aoaPeakDeg` / `aoaLimiterActivePct` printed unqualified below ~20 m/s** — R41 measured `aoa`
swinging −29.7…+77.1° at 3–22 m/s, so on a rotorcraft segment they should be read as *absent*, not as a
measurement (**R42 reproduces it and worse: `aoaPeakDeg` averages 68–177° across all 28 rotorcraft
cells, i.e. it is junk on every rotorcraft segment in the corpus, not merely the slowest**). **New in
R41 and unchanged in R42:** rotorcraft capture headers print `# fbw <unavailable>` while `heloOk = 1`
on every row — cosmetic, but it contradicts the columns of record and will mislead anyone who greps it.

**Tier 3 — design content, not yet decided.**
- **The roll twin of `_pitchEff`** — nothing in the roll/bank/settle path is scheduled against anything
  the law can measure. This is `LAW-WEAKNESS-MAP.md` W2 and the largest structural ONE-LAW gap.
  **R41 and the Discord field bundle both promoted it:** the high-q roll limit cycle (ledger **O11**,
  `GENERALITY-REVIEW.md` finding 5) is exactly this defect, now user-reported on a second airframe.
  **R43 (2026-08-02) demoted the URGENCY, not the gap.** The scripted-marker path does not limit-cycle
  at any q this fleet reaches — 48 tails at 71.6–112.3 kPa, `outR` sd 0.0007–0.0045. What R43 *did*
  measure is the q-scaling the finding predicts, in the right direction and far below the amplitude
  that matters: within `Multirole1`, Spearman(q, `outR` sd) = **+0.891**, sd rising 0.0012 → 0.0045
  over 87.6 → 112.3 kPa (steeper than linear, the shape of an unnormalized derivative gain). So the
  roll twin is still the largest structural ONE-LAW gap and is still worth building — but it is no
  longer justified as "fixing a user-visible defect" until Tier 1 (g) is flown.
  **R44 (2026-08-05) WITHDRAWS THE q-SCALING SENTENCE ABOVE — DO NOT CITE THE +0.891 AGAIN.** The
  crossed pair `q-hi-300`/`q-lo-300` (2500 vs 8000 m, 1.44–1.52× measured q per airframe, no
  within-airframe overlap, n = 32/32 tails) found **no** q-dependence: `outR` sd ratio 0.884 the
  *wrong* way (p = 0.158), `stickFlipRateR` identical to four decimals, `rmsPointingErrorDeg` flat
  (p = 0.905), and the one significant mover — `rollRate` sd, higher in *thin* air, p = 0.039 — is
  aerodynamic damping, not the gain. R43's Spearman was computed on a signal at its **print quantum**
  (`outR` is `{0.000}`; 14–32 distinct codes, sd = 1–2 quanta — `debugtests/CAPTURES-DB.md` gotcha 18,
  `LAW-LEDGER.md` **X34**). **The gap is unchanged and still the largest** — the roll channel has no q
  term at all and `qSched` is a *pitch* schedule railed at 1.000 everywhere above corner — but its
  only surviving evidence of harm is the field limit cycle, so **Tier 1 (g) (the hand-flown capture)
  is now the ONLY test that can justify building it.** Two instrument consequences for whoever flies
  it: score `rollRate`, not `outR`; and a 0.45 throttle pin does **not** hold 300 m/s — the 8000 m
  lanes accelerated to 300–331 m/s while the 2500 m lanes decayed to 277–303, which cost the pair a
  third of its designed 1.82× lever. A card that needs a speed band still has no instrument that
  holds one (`AuditHold` only reports).
- `aoaFade`'s floor should key off the lead overshoot the mod already computes (**do not ship without
  `alpha-pullup` flown twice** — narrowing the lim-10 fade from 40% to 25% of the limiter risks
  reintroducing the trainer AoA pump the floor was added to stop). The `Min(6f, …)` cap on `aoaFade`
  and `Min(4f, …)` on `aoaMargin` have **no stated justification at all** and bind on three of ten
  lanes while the comment asserts they do not — either the comment or the cap is wrong.
- **The rotorcraft outer loop.** `HeliYawScale = 2.0` is an absolute stick gain with no reference to the
  probed `heloMaxAngularVel` — **though note (2026-08-02) it is BYPASSED, along with `yawWeakFade`,
  whenever `_collective && _heloOk` (`ChaseController.cs:1994-1996`), which is every rotorcraft row in
  R41 and R42; on a resolved-probe helo this violation is currently unreachable**; `kHelo = 2.0`
  assumes a 0.3 s plant lag against a measured **0.59–1.39 s
  (2.3× across the roster)**, which by its own comment's bound gives 1.13 s⁻¹, *below* the constant; and
  the hover-blend speeds are absolute m/s, so a heavy compound heli and a light scout blend identically.
  **CORRECTED 2026-08-02 by R42 — do not re-cite the fourth claim that used to be here.** This bullet
  read *"`AttackHelo1` can never leave the hover regime at any speed it is capable of flying (Vmax
  100 m/s ⇒ lowest reachable `heliBlend` 0.455)"* and cited R41's divergence as its consequence. The
  0.455 is `(150 − 100)/110`, i.e. arithmetic on the **stale live config**; at the shipped 60/20 it
  clamps to **0** and the divergence does not occur (ledger **X29**, **X31**, **H6**). The three
  violations above are unaffected. **What replaced it as the consequential one:** on the only tiltwing
  in the game the principled tilt-driven blend is broken — the mod reads the game's tilt **command**
  back out of the joint angle and treats it as a hover fraction, missing the `1f −` the nozzle
  archetype carries, so it adds **0.18** of hover blend in settled wing-borne cruise (ledger **X30**,
  mechanism and the unshipped one-line fix in **O13**; the "0.620 at 108 m/s" figure that used to sit
  here is a **spawn transient**, not the cruise value). And there is a scoreable residual to attack:
  **ledger H7**, a deterministic 1.5–2.4° standing error (replicate CV ±1–3%) on every `AttackHelo1`
  segment above **40 m/s** — the mechanism is the game's `yawWeathervane`, closed-form on 5 of 5 tags,
  **not** ~~L15's "both turn channels de-rated"~~, which is retracted. A fourth violation belongs on
  the list above and is the cheapest of them: **`HeliForwardSpeed = 60` is anchored to
  `yawWeathervaneMaxSpeed`, the end of the ramp where nothing changes; the threshold that decides the
  behaviour is `yawWeathervaneMinSpeed = 40`, and all three weathervane fields are probeable**
  (`GENERALITY-REVIEW.md` finding 6).

**Rotorcraft re-fly — UPDATED 2026-08-02 after R42 flew items (1) and (3).**
~~(1) Reset `HeliForwardSpeed` to 60 and `HeliHoverSpeed` to 20.~~ **DONE, and it was the whole
R41 rotor verdict** — R42's `# config` reads `heliFwd=60 heliHover=20` on 56/56 captures against R41's
`150`/`40`, `AttackHelo1` converges (ledger **H6**), and R41's divergence is retracted as a config
artifact (**X29**). ~~`rotor-transition` becomes a direct `tiltFrac` readout (**O12**).~~ **DONE and
ANSWERED — and the answer is a defect** (**X30**), whose mechanism is now pinned down too: not a sign
error and not the limits, but a **missing `1f −`** against a hover reference of **0.18** (ledger
**O13**; the fix is written and deliberately unshipped). Remaining, re-ordered by
what each unblocks:

- **(a) REWRITTEN 2026-08-02 — the sign-vs-limits question is ANSWERED and this item is now a BEFORE
  capture, not a diagnosis.** Ledger **O13**: `GetAngleLimits()` is innocent, the sign is not the bug,
  and the tiltwing branch is simply missing the `1f −` its nozzle twin carries — the game pins the
  tilt command's hover end at **0.18** (`:70352`) with 1.0 = wing-borne (`:70344`), which is what R42's
  settled `heliBlend` **0.181–0.184** at 68–78 m/s is measuring. The one-line fix is written and is
  **deliberately unshipped**. What is still needed, and it is cheap: **a capture that records the
  PRE-FIX cruise-end `tiltFrac`/`heliBlend` on the condition the fix will be re-flown at**, because the
  confirming test is a before/after on the same condition and R42's captures are a decelerating sweep
  at `MinThrottle`, not a held condition. **That card now exists — `rotor-tilt-hold` / `-lo`
  (`QuadVTOL1`, `repeat: 5`): fly it BEFORE the fix ships, or the before is unrecoverable.** Two traps
  for whoever writes it: the "monotone fall" in X30 is a **spawn transient** (0.179 @ 139.9 → 0.603 @
  101 → 0.181 @ 70 m/s), so score the settled plateau and not the chase; and the game's tilt command is
  a function of **throttle** as well as speed (`:70342-70343`) while `rotor-transition` pins
  `ScenarioThrottle = 0.25`, so speed and throttle are confounded on that card as it stands. Reaching
  `heliBlend` ∈ [0.75, 1.0] is still worth having — the band has **zero samples in the corpus** — but it
  is no longer what gates the code change. ~10 min unattended.
  **DONE — R44, 2026-08-05. THE GATE IS LIFTED AND THE O13 FIX IS CLEAR TO SHIP.** Both cards flew
  10/10. Baseline of record: `rotor-tilt-hold` (thr 1.00) `heliBlend` = **1.0000 ± 0.0000, n=10**
  (9,602/9,602 rows exactly 1.000, 150–153 m/s); `rotor-tilt-hold-lo` (thr 0.25) **0.1820 ± 0.0002,
  n=10** at 67–72 m/s. `speedRamp ≡ 0` on every scored row (`vFwd` min **65.1**, never below the 60
  pin), so `heliBlend` IS `tiltFrac` on both arms and no segment needed discarding. The `≥ 0.8`
  pre-fix criterion is confirmed **at saturation**, i.e. the bank channel is fully deleted in cruise.
  The full numbers, and the post-fix prediction recorded in advance (hi arm → 0.000, **lo arm →
  0.998**), are in ledger **O13**. Two residual notes for whoever re-flies after the fix: **(i)
  neither arm held its declared 120 m/s** — thr 1.00 accelerated to 152 m/s (above `QuadVTOL1`'s
  Vmax **148.6**, `AIRFRAMES.md`) and descended 3000 → 2494 m, thr 0.25 decelerated to 70 m/s and
  descended to 1588 m, so the throttle/speed confound is **narrowed but not broken** (the only
  matched-speed contrast is the transient 90–100 m/s overlap: **0.730 at thr 1.00 vs 0.516 at thr
  0.25**, n=242/336 rate-limited rows — suggestive that throttle moves it too, not a verdict);
  **(ii)** what the pair *does* settle cleanly is both endpoints of the game's
  `customAxis1 = Lerp(0.18, 1, tiltAtSpeed)`, measured from flight for the first time.
- **(b) Give the hover cards a collective** — unchanged and still the blocker on ONE-LAW case 4.
  R42 reproduced **16/16** `UtilityHelo1` altitude-floor aborts, `velY` −24…−29 m/s, `thr` pinned at
  0.600 (ledger **H5**). Two of three rotorcraft still cannot hold altitude, so "hover" still rests on
  `QuadVTOL1` alone — and R42 shows `AttackHelo1`'s hover-card numbers are a *translating-flight*
  result (4.5 → 38 m/s across the card, never returning), not a hover one.
- **(c) `rotor-bistab` still has not measured the disturbance threshold R39 asked for**, and now for a
  second, different reason. In R41 it measured a speed divergence. In R42 it measures a clean
  convergence to a **standing 1.5–2.4° residual** (ledger **H7**) — real, above the resolution floor,
  replicate CV ±1–3% — but the bistability question needs the airframe to actually *hover*, i.e. (b).
- **(d) REWRITTEN 2026-08-02 — H7's mechanism is IDENTIFIED, so this is no longer "arm the de-raters",
  it is "choose between two fixes the corpus cannot separate".** ~~L15's `tBankE *= (1 − heliBlend)` +
  `yawWeakFade` reading~~ is **retracted**: `yawWeakFade`/`HeliYawScale` are bypassed whenever
  `_collective && _heloOk` (`ChaseController.cs:1994-1996`, and `heloOk = 1.00` on every R42 row), and
  the most bank-de-rated tag in the batch (`hoverstep5`, `heliBlend = 0.985`) is the one that
  **converges**. The residual is the game's `yawWeathervane` biasing the yaw rate error above
  `yawWeathervaneMinSpeed = 40` m/s, closed-form to 0.4–5.7% on 5 of 5 tags (ledger **H7**).
  **Two candidate ONE-LAW fixes, same probe, opposite ends:** (i) probe
  `yawWeathervaneStrength/MinSpeed/MaxSpeed` off the `heloFlyByWire` object `ResolveHelo` already
  Traverses (`ChaseController.cs:673-682`) and cancel the known bias in the helo yaw branch; (ii) re-key
  `heliBlend` off that probed band instead of the absolute 60/20. **R42 cannot pick one: every failing
  sample sits in a 0.3 m/s window (41.50–41.80 m/s) at the very bottom of a 20 m/s ramp**, where the two
  are numerically indistinguishable. **The discriminating card now exists as a matched pair,
  `rotor-weathervane-35` / `rotor-weathervane-60`** (`AttackHelo1`, `UtilityHelo1`, `repeat: 5`, both
  declaring an `armToggle`): same demand, one entry below the 40 m/s threshold and one at 60, where the
  two readings predict **opposite** outcomes — the weathervane reading says the residual grows toward
  its saturated value or rails the pedal, the `heliBlend`-fade reading says it vanishes because
  `heliBlend` is exactly 0 at 60 and the bank channel takes the whole turn. **Read the capture's own
  `spd` column, never the declared entry speed** — nothing holds entry speed on a rotorcraft (collective
  buys climb, not forward speed) and R42 watched `AttackHelo1` drift 4.5 → 38 m/s and park just above
  the threshold at 41.5–41.8 under `HoldThrottle = 0.60`. The pair's `armToggle` also closes ledger
  **O14(c)** — R42 could not exercise the v1.0.1 `arm=-1` warm-up because no rotor card declared an arm.
  Cards want `repeat: 4k+1`.
  **STILL OPEN AFTER R44, AND THIS IS THE BATCH'S ONE UNFINISHED ITEM. RE-FLY `rotor-weathervane-60`.**
  The 35 arm flew 10/10; the **60 arm wrote 2 captures of 76 and 27 rows** (1.5 s / 0.5 s), both the
  `arm = NULL` anchor replicate, both containing **only their `arm` segment** — **zero scored
  segments, so nothing to decide from** (ledger **H7**). O14(c) *is* closed as a side effect: the
  warm-up worked on 4/4 lanes. What R44 did settle for free, off the *control* arm, is that
  **`heliBlend` is not the selector** — flat at 0.655–0.749 while `|off|` moves 0.012 → 2.112 across
  the 40 m/s crossing — so the re-fly is now a one-sided confirmation, not a coin flip.
  **What the re-fly needs, and it is not just more captures:**
  - **RE-CUT THE THROTTLE PINS FROM R44's OBSERVED `spd`, they are wrong.** At the declared 0.45,
    `AttackHelo1` settled at **41 m/s** — *above* the 40 m/s threshold on 3 of its 5 segments, so
    even the control is half-contaminated (it survived only because the two clean segments came
    first); it wants ≈ **0.38–0.42**. `UtilityHelo1` at the same 0.45 ran to **90–120 m/s**, past its
    Vmax 133.9 and nowhere near 35 — **drop it from both cards or give it its own pin (~0.25–0.30)**,
    because as flown it measured a different experiment on a different archetype. The 60 arm's 0.85
    is untested but 0.45 → 41 m/s on `AttackHelo1` suggests it clears 60 comfortably.
  - **SCORE A RECONSTRUCTED `beta`, NOT `off` ALONE.** The card's ">= 10–30° or the pedal rails"
    prediction is **withdrawn as stated** (ledger H7): it assumes `beta` holds while `num2` ramps,
    but `beta` is the equilibrium of the weathervane loop against the airframe's own fin, so a small
    residual at 60 m/s fits *both* models and decides nothing. Reconstruct `beta` from `outY` via
    H7's closed form and score that.
  - **Power is not the problem.** At the already-raised `count: 10` / `repeat: 5` the 60 arm alone is
    5 lanes × 5 replicates per airframe = **20 scored captures per airframe** in ~16 min, against a
    residual whose replicate CV is ~1%. That is ample; the risk is entirely in the two bullets above.
  - **The durable fix is a speed-referenced entry.** These pins are open-loop guesses at a plant with
    no speed hold. Holding `spd` to the card's `startSpeed` would retire this whole failure mode
    rather than re-guessing it every rotor batch — a harness item, not a card item.

**Fixed-wing cards, from R41.** Do **not** re-fly `e1-below-suppress` or `e1-below-control` as they
stand — `bWt` ≈ 0 on the scored window, so neither can see the term regardless of arm (ledger **A2**);
either score a window where the roll channel is open (t < 3 s) or give `BelowAlignSuppress` a true off
before sweeping it. **`e1b-align-lead` is answered — retire the card or the knob** (the term fires and
does nothing; precedent is `RelativeTurnLead`, ledger X22). **`e3-marker-ff` is the one to build on**,
and the open question is its energy price — it wants a card that scores `deltaEnergyHeightM` *against*
pointing rather than treating it as a nuisance (ledger **A1**). **Redesign or retire `stol-sweep`** —
36 of 36 railed on three limits at once, `terminalOffDeg` 61–95°; it saturates the roll/turn channel
before it measures anything, and no throttle or altitude change reaches that.

**Standing holes.** The **loaded case (ONE-LAW case 2) is still unflown** and a card cannot set stores —
it needs backlog **#19** or a hand-flown capture with heavy stores at `alpha-pullup`'s entry condition.
A genuine **STOL** condition is still unmet for the fast jets (corner-relative entry puts them at
128–160 m/s). Nothing in the corpus scores **gun-solution dispersion**, so "1° of nose wander at
0.43 Hz" has no cost attached. **`oblique-above-c` is the only never-flown card left in `cards/`** —
the belowness axis, experiment **E1** in §4 Batch 4.

**And the hole that outranks them all: the corpus has ZERO rows between 250 and 400 m/s.** Every real
airframe tops out at 221 m/s because cards enter at `startSpeedCorner 1.0×` and never accelerate past
it. The one field-confirmed law defect in the ledger (**O11**, the ~2 Hz roll limit cycle at 350+ m/s)
lives in that gap. Two hand-flown captures close it; see O11 for the pass/fail signature.

---

Ordered by when it unblocks something, not by severity.

### Law defects — diagnosed, unfixed

These are Q4. All four are invisible in a railed regime, which is why the baseline comes first.

| # | Defect | Where | Why it waits |
|---|---|---|---|
| **#81** | **The yaw axis has no true integral, so the nose parks 0.07–0.41° short on every hold.** The game's yaw FBW is P-only and `_iYaw` is leak-pinned at ~1.6× the error against ~11× of P (`LAW-LEDGER.md` G10); the offset is steady after `tSeg` 4 and sits below every bank path's threshold. NO 0.35 made it 2.6× worse on `Fighter1` by softening that airframe's FBW yaw. **Armed 2026-12-21 as `Control/YawTrueIntegral`** (default OFF): inside the fine cone the leak fades out and the wind rate rises up to 4×; outside it, today's integrator. Cards `e7-yaw-int` (oblique-6-c geometry; R48/R49 are the control) and `e7b-yaw-int-dwell` (moving marker, ob-dwell-2 the control) | `ChaseController.Apply`, the `_iYaw` update | Pre-registered pass: weak-yaw lanes' tail \|`azErr`\| toward 0.1–0.15°, strong-yaw lanes unchanged, AND yaw `stickFlipRate`, `overshootAzDeg` and `wobbleEpisodesOutY` not up on either card. Residual traded for chatter = FAIL (maintainer requirement: responsive without wobble). **R54 (2026-12-21): FAIL, PROVISIONAL (n 3 v 4)** (`LAW-LEDGER.md` L19). Tail \|az\| fell 56–90 % on 9 of 10 lanes, but `Darkreach` hunts (+74 % \|az\|, overshoot and yaw flips up), and `obUR6` gains 1–2 carry-over yaw stick crossings on 4 lanes. Do not ship as a default. Next: replace the hard-wired 4× wind rate (the lever's own `ponytail:` note) with one derived from the measured yaw response, not a constant, and bleed `_iYaw` at a leg reversal. Then re-fly `e7-yaw-int` with `repeat` 9. Before that, the maintainer should decide whether `overshootAzDeg` not up can be met at all, since a closing integrator creates small crossings where arm A never crossed (L19). `e7b` was unscorable on R54 because of the `ob-dwell-2` placement kill (L19). **Fixed and verified in R56 (pipeline B3, `LAW-LEDGER.md` I13):** 31 of 32 placements past 22 km completed. `e7b`/`ob-dwell-2` are now scorable on all 10 lanes; note that tail \|elevErr\| on that card parks at 4–7°, not 2.25°. **R60 (pipeline B6, 2026-12-21): v2 FAILS, PROVISIONAL on `Darkreach` n** (`LAW-LEDGER.md` X38). The opposing-error bleed works and the offset cut is better than v1 (weak-yaw tail \|az\| 0.065–0.164°), but `obUR6` still gains 2–3 yaw stick crossings on `Fighter1`/`SmallFighter1`, now from the 4× fine-cone wind on the entry overshoot, and `Darkreach` still hunts (+84 %). `yawCapped` (~2 % of `Darkreach` rows) and `yawEff` (mid-fleet) do not explain the hunt. Do not ship. Next: wind only while the error is parked (\|d`azErr`/dt\| small, or `settleOn`), a new row with a new card tag **R64 (pipeline B10, 2026-12-21): v3 (park gate) FAILS** (`LAW-LEDGER.md` X41). The gate removes the overshoot wind and halves the `obUR6` swing. But it keeps only 40–49 % of v2's cut (all four weak-yaw lanes miss the halfway limit). `Fighter1`/`SmallFighter1` `obUR6` still cross the 0.05 band by ~0.01, now from the bias carried in from `obUL6` (−0.055 against −0.012), and `Darkreach` tail is +13 %. `park` reads ~1 at every hunt peak. Do not ship. Next: dump or fast-bleed `_iYaw` on a reversal or a fine-cone exit, and/or a windowed park test, as a new row with a new card tag. **R65 (pipeline B11, 2026-12-21): v3 on a 2.5°/s sustained track FAILS** (`LAW-LEDGER.md` X42). Tail `azErr` is ×0.88–1.03 (0 of 8 keys ≤ ×0.75). At 48–56° bank the lag is body-vertical (0.70–1.46°) and the body-lateral error `_iYaw` winds on is −0.09..+0.18°, so no yaw integrator can cut a banked track lag. The leak-faded `_iYaw` drifts slowly instead (sd `outY` ×1.12–1.56, 1 added crossing on `Darkreach`/`SmallFighter1`). A yaw-integral ship is step-only at best. The track lag belongs to the pitch loop (B12), gated and scored on body `local.y`. **R69 (pipeline B12, 2026-12-21): the pitch twin `PitchTrueIntegral` (v4's gate on body `−local.y`) cuts the body-vertical track lag ×0.37–0.50 (8/8 keys, median ×0.46) and `azErr` ×0.52–0.69, with 0 `outP` crossings and sd(g) ×0.97–1.03, but FAILS its pre-registered stability pass as written** (`LAW-LEDGER.md` L24): (3) `FastBomber1` sd(`outP`) ×1.16, (4) ±0.03° `elevErr` zero-dither on 3 keys, (2) `trainer` sd(`elevErr`) ×1.1007. Default stays OFF. Next: the same lever on a card with an unload and a reversal (its named risk, untested here), stability clauses pre-registered above the 0.01° print floor. **R70 (pipeline B16, 2026-12-21): v4 (park held 0.5 s, 10/s opposing bleed) FAILS** (`LAW-LEDGER.md` X44). `Darkreach` is fixed (+6.9 %) and the `obUR6` carried bias and swing halve against v3, but `Fighter1`/`SmallFighter1` still gain 2 `obUR6` yaw crossings on 4/4 (counter-swing `outY` −0.051 / −0.056 against the 0.05 band), `SmallFighter1` overshoot is unchanged, and the cut shrinks to ×0.72–0.82 (2 of 4 weak-yaw lanes reach ≤ 0.80). Not a print-floor miss. Four versions have traded offset cut for swing without reaching zero crossings at a useful cut. Do not ship. Last yaw variant worth a batch: zero `_iYaw` on a marker step (fine-cone exit), since the carried bias still grows across replicates; otherwise retire the yaw lever and put the effort into `PitchTrueIntegral`. **R72 (pipeline B19, 2026-12-21): `PitchTrueIntegral` on `oblique-6-c` steps FAILS its do-no-harm gate on (2), and on (5) as literally worded** (`LAW-LEDGER.md` L27). The `X41` failure mode is absent: no carried pitch bias at a reversal (`_iPitch` at `tSeg` 0 equal on both arms, ±0.005), and the counter-swing `outP` stays ≤ 0.04. But `overshootElDeg` rises above arm A's maximum on 17 of 40 lane-legs: 12 by one 0.01° quantum, every replicate, and `CAS1`/`COIN` by 0.02–0.04°. Peak pull `outP` is +0.011–0.012 on 3 lane-legs. The cause is a faster `_iPitch` wind during the step approach (peak ×1.05–1.3). Rms, time to 1°, flips, wobble and tail all pass, and the scorecard is ×1.00 / ×1.00. Default stays OFF. Between the lever and a default flip: (a) this overshoot; (b) `L24`'s track misses at the print floor; (c) the unload half, which has no card. Next: keep the 4× wind off during a step approach (for example, wind only when \|`elevErr`\| < 0.5° or `settleOn`), then re-fly `e8-pitch-int` and `e8-pitch-int-sweep`. Alternatively the maintainer re-registers (2) with an explicit tolerance (+0.05°) before any re-fly |
| **#82** | **A target below the nose, above all a down-diagonal, is closed 4–8× slower than one above it** (maintainer report, R58, `LAW-LEDGER.md` L21). Upright, `belowSuppress` gives the roll to the wings-level servo for the whole moderate band (full until `bigTurn` 0.7, ~19° off) and the pushover it leaves is ~0.1 stick. Once rolled past 90°, `eFine` (horizon bank, capped 72°) and `eAlign` (body bearing) disagree in sign and the `Lerp` parks the roll. | `ApplyEvolvedLegacy`: `belowSuppress`, `blendWeight`, `rollErr = Lerp(eFine, eAlign, w)` | Needs (1) a CARD first: 20–40° down-diagonal steps plus their up mirrors, roster airframes, flown at AND below corner speed (R58 was ≤ corner, every card flies above it); `BelowAlignSuppress` off/on as a free diagnostic arm, NOT a fix (its off formula rocked `elDn`, v0.85). (2) a LEVER, default OFF, after maintainer approval, candidate: below the nose, choose pushover (small off) or full roll-and-pull (larger off) rather than blending two channels that disagree. Pass: down-sector body rate and closure toward the up-sector, `elDn` not rocking, no added roll reversals **Status 2026-12-21 (R62, pipeline B8): card half FLOWN at 0.95× corner, verdict PARTIAL on its own pass, effect real** (`LAW-LEDGER.md` **L22**). On `EW1`/`FastBomber1`/`Fighter1`/`Multirole1`/`SmallFighter1`/`VTOLTrainer1`, `obDL28` takes 9.3–11.6 s to reach 2° against 3.0–3.9 s for `obUR28` (×2.4–3.4), and 0–4 s closure is ×0.60–0.69. `obDR28` is just as slow. `bSup` > 0.9 on 70–84 % of the closing rows on those lanes, ~0 on the fast `CAS1`/`COIN`/`Darkreach`. The rolled-past-90° fight is absent (≤ 12 %, except `CAS1`). Nothing rocks. **Proposed pass numbers for the lever (from R62):** on those six lanes, `obDL28` time to 2° ≤ 6 s (halfway to `obUR28`) and 0–4 s closure ≥ 5.5°/s, with `wobbleEpisodesBank` 0, `stickFlipRateR` not above the arm-A replicate max, and `Darkreach`/`CAS1`/`COIN` not slower. **Next:** fly `oblique-28` with `BelowAlignSuppress` off/on as the free diagnostic arm (`O6`) at corner, and a below-corner `oblique-28` for mechanism (b). **Status 2026-12-21 (R66, pipeline B14): diagnostic arm FLOWN, CAUSAL by the letter, and the released form fails stability** (`LAW-LEDGER.md` **L23**). With `BelowAlignSuppress` false (pre-v0.85 form, ~0 suppression on these diagonals) `obDL28` time to 2° falls ×0.42–0.74 on the seven slow lanes (`EW1` 9.3 → 4.9 s, `FastBomber1` 11.6 → 5.9, `Fighter1` 9.8 → 7.2, `Multirole1` 9.8 → 4.8, `SmallFighter1` 10.6 → 7.0, `VTOLTrainer1` 9.3 → 3.9, `trainer` 7.3 → 3.1) and `obDR28` ×0.47–0.66; 4 of 6 meet the lever numbers (`FastBomber1` at the margin). No oscillation. But it costs `CAS1` ×1.18/×1.29 and `COIN` `obDR28` ×2.04 (over-banks to 84° and overshoots elevation), and adds 1–2 roll crossings on `Fighter1`/`SmallFighter1` `obDL28`. **What the hang is:** once suppressed (`bWt` 0, bank ~35°, off 6–10°) the law's own pitch command is a +0.02–0.05 push (g 0.8) against a −0.43 pull (g 5.1) at the same off on the up mirror, with nothing downstream clipping it; the pushover the v0.67 note relies on ("~0.4–0.55 nose-down authority") is not there. **Lever design the evidence supports (one law, live state, default OFF):** do not hand a below-nose error to the pushover unless the pushover is actually closing it. Candidate: scale `belowSuppress` by a closure-health term, `Clamp01(closeRate / (k · off))` on the filtered −d(off)/dt, so suppression holds while the pushover closes (`COIN`/`CAS1` keep their moderate suppression, which helped them) and releases to roll-and-pull when off stalls (the slow lanes' 0.5–1°/s hang). Its risk is `L12`'s shape (a gate on "the error did not close" that moves the error), so its card must add a pure-down `az` 0 leg at corner (the `S5` rocking case) and its pass must carry this batch's stability items (1)–(4). The alternative, fixing the push side so the suppressed state closes, needs the term that zeroes `tgtPRaw` named first (candidate: the bank-coordination pull opposing the push while ~35° of bank remains; not isolated). **Status 2026-12-21 (R68, pipeline B15): below-corner card FLOWN (0.80× corner, throttle 0.25). (b) is ABSENT, the arm contrast is PARTIAL, and the `L23` pattern holds** (`LAW-LEDGER.md` **L25**). On arm B, 0.00 of closing `obDL28lb` rows are rolled past 90° on 7 of 8 valid lanes (`CAS1` 0.36, max 104°), and no row parks, so **the lever needs no rolled-past-90° branch**. Releasing the suppressor (arm A) takes `Fighter1` 7.45 → 4.48 s, `Multirole1` 8.48 → 3.44 and `SmallFighter1` 8.32 → 3.88 (they meet the lever numbers). `EW1` 10.73 → 6.56 s misses them and is void for below corner. `FastBomber1` 12.72 → 10.21 s: the pre-v0.85 form re-engages, at a 0.29 share of rows with `bSup` > 0.9. The release costs `COIN` `obDL` ×2.17 (rolls to 111°, elevation overshoots by +6°, 62 parked rows) and `VTOLTrainer1` `obDR` ×1.66. On arm B those legs close at 5.5–6.4°/s over the first 4 s. **For `BelowSuppressClosureGate` (B17):** the evidence supports its shape. A closure-health trigger (`closeRate`·3 s/off) holds the suppression on exactly the legs where releasing it cost (fast-closing under suppression), and releases it on the hangs (4.0–4.7°/s early, ~1°/s at 6–10° off). The once-per-manoeuvre latch matters: `FastBomber1` shows what a suppressor that re-engages as `azErr` shrinks costs at low q. **What it cannot fix below corner:** `CAS1` `obDL`/`obDR` (8.1–9.1 s) and `COIN` `obDR` (12.0 s) are slow on BOTH arms, with `bSup` ≈ 0. There the down-leg pull is attenuated by `pEff` × `qSched` 0.11–0.15 (`pEff` latched 0.32–0.34, `qSched` 0.34–0.46), against 0.58–0.64 on the up mirror. The gate's trigger fires there but releases nothing. **Next:** fly the gate on this below-corner entry (`oblique-28-lo` with `BelowSuppressClosureGate`), because the release puts the slow lanes past 90° on 34–60 % of closing rows here, which it never did at corner. Then decide whether the low-q down-leg pull (`pEff` × `qSched`) deserves its own item. **Status 2026-12-21 (R71, pipeline B17): `BelowSuppressClosureGate` FLOWN at corner, and it FAILS** (`LAW-LEDGER.md` **L26**). Its health term (`closeRate`·3 s/max(off, 1°)) is ~0 in a settled hold, so the release rises to 1 before every step and nothing re-arms it. Entry `bSup` is 0.00–0.04 on arm B against 0.22–0.37, so arm B is the suppressor switched off. It buys the diagonals (`obDL28` ×0.42–0.72, 4 of 6 meet the lever numbers). It costs the pure-down step: `elDn28gc` is ×1.32–2.06 slower on `EW1`/`FastBomber1`/`Fighter1`/`SmallFighter1`, with an elevation overshoot, `retreatDeg` 3.3–4.6° and 2–5 extra roll crossings. **Next:** re-arm the lever. Let the release rise only while off > `FineAngle`, reset it to 0 inside, and add a hold-off before health is trusted at step entry. First check its threshold against `elDn28gc` arm A, which closes at 2.5–5.3°/s over 4 s under suppression (health ~0.3–1.0), so at `BsCloseT` 3 s it would still release up to half there. Then re-fly `oblique-28-bsg`. **Status 2026-12-21 (R75, pipeline B21): gate v2 (the re-arm above, merged 546a4a0) FLOWN, and it FAILS** (`LAW-LEDGER.md` **L30**). The pre-release is gone: entry `bSup` equals arm A's on every lane. But the gate releases late and only partly. At the `obDL` hang (~1°/s at off ~10°, health 0.15–0.3), `bSup` settles at 0.25–0.46 from `tSeg` 3–4.5 s, and the pull does not return. The `FineAngle` reset then snaps `bSup` back to 0.97 at off 6°. So `obDL28g2` gains only 0.25–2.3 s (8.9–9.95 s; v1 3.9–7.1 s), and 0 of 6 slow lanes meet the bar. On `elDn` the roll-in reads as a stall just after the 1 s hold-off. The release at `tSeg` ~2 s leaves the aircraft half-banked on a weak push: ×1.70 on `Fighter1` and ×1.99 on `SmallFighter1`, +4–5 roll crossings, and `Multirole1` retreats 4.7° with 3 bank reversals. `COIN` `obDR` is ×1.28. **Next (not a re-tune of these constants):** the data say the release must be ALL-or-nothing and EARLY on a diagonal, as in v1, which met the bar on 4 lanes, and absent on the pure-down step. That is a trigger on the step's geometry at entry (\|`azErr`\| share of off, i.e. a diagonal versus a pure-down step), not on closure health measured mid-hang. Fly that against `oblique-28-bsg2`'s legs, with `elDn` as the do-no-harm leg. The below-corner re-fly (`L25`) waits for a gate that passes at corner. **Status 2026-12-22 (R78, pipeline B24): gate v3 (entry-shape latch, merged 04b7071) FLOWN. The trigger is right, and the batch FAILS on stability** (`LAW-LEDGER.md` **L34**). Diagonal `bSup` is 0.00 from the first frame. `elDn` keeps the shipped suppression (within 0.024 of A). `obDL28g3` reaches 2° in 3.88–7.00 s, v1's numbers, with 3 of 6 slow lanes at the bar, and the scorecard reads ×0.88 / ×1.00. It fails (2): the released roll-out adds pairs of roll-stick reversals 0.3–0.4 s apart at off 2–8° (+1–2 per 20 s on 3–4 of 4 replicates on `Fighter1`/`SmallFighter1`/`Multirole1`). That is the `L23`/`L26` cost, which v3 inherits from v1. It fails (3) on `trainer` `obDR` `retreatDeg` 0.23 on 2/4. It fails (5) on `elDn` `Fighter1` ×1.097. But the release on `elDn` is 0: arm B arrives 240–490 m lower because the released diagonals dive. **Next:** (a) the trigger is settled, so attack the roll-out doublet on released diagonals. First decompose it from the rows (`outR`, `bWt`, `targetBank`, `rollRate` across the pair) and decide between the roll servo and the bank-target hand-off. (b) A card in which `elDn` does not inherit the diagonals' altitude (fly it first, or re-place it before the leg) is needed before (5) can measure the gate. The below-corner re-fly (`L25`) still waits for a gate that passes at corner. **R82 (pipeline B27, 2026-12-22): R68 is still a valid below-corner baseline under v1.0.8** (`LAW-LEDGER.md` **L37**). Arm A of `e9v2-pitch-ff-lo28` (the feed-forward OFF) matches R68 arm B on time to 2° ×0.99–1.03 on 36/36 lane-legs and on `obDL` `bSup` within 0.013, and the feed-forward ON changes `obDL`/`obDR` time to 2° by ×0.96–1.03. A v1.0.8 below-corner gate row can use R68 arm B as its control. **R96 (pipeline B46, 2026-12-22): the brake is the COORDINATING PULL** (`LAW-LEDGER.md` **L52**). On `obDL28` closing rows the pull (C = −`coordPull`·`qSched`, −0.09..−0.15) is ≥ 0.5× the error term's push (+0.035..+0.098) on 5/5 slow assist lanes and makes the net command a pull with the target 10–12° below the nose (`Fighter1` T −0.084). `EW1` too: its game `assist` flag is 0 but `yawAssistW` is 0.29. Not starved (`pEff`·`qSched` 0.56–0.92), not damping (D same sign as E). On `obUR28` the same pull helps. R62 reproduced 40/40, so the slowness is unchanged since v1.0.7. **Next lever (one law, state only, default OFF):** fade `coordPull` by the body-vertical error's sign, × clamp01(1 + asin(`local.y`)/θ) with θ ~1°: no pull while the target is below the lift vector. It keeps the up-leg bias (`L39`) and also targets #84. Card `oblique-28` + `sweep-r45c`; pass on the lever numbers above (`obDL28` ≤ 6 s on the six slow lanes) with `L34`'s roll-crossing clause, `CAS1`/`COIN`/`Darkreach` not slower, and the sustained-turn tail lag not grown. **R98 (pipeline B48, 2026-12-22): `CoordPullLiftSide` FAILS, default stays OFF** (`LAW-LEDGER.md` **L53**). The pull was removed (×0.07–0.28 on 6/6 slow lanes), but time to 2° falls only to ×0.77–0.99 (`obDL28`) and ×0.72–0.88 (`obDR28`) against ≤ 0.70. Elevation closes faster and azimuth slower, and roll crossings rise by 2 on `VTOLTrainer1`, `EW1`, `Multirole1` and `SmallFighter1`. The bank parks 4–9° steeper with `bSup` still 0.75–0.86, so the error term's push fades as the pull does. Do not run its battery; a wider fade band only gives pull back, so it cannot fix the responsiveness miss. The hand flight R100 shows the larger case: target nearly straight below at ~195 m/s, push +0.20..+0.23 cancelled by pull −0.19..−0.21, net ~0. **Next:** a near-straight-down step card above corner, which no arm has flown, before another lever; then a lever that decides roll and pushover together instead of trimming one term. **R101 (pipeline B49, 2026-12-22): `CoordPullLiftSide` on the 2.5°/s drift is VOID on exposure and would FAIL** (`LAW-LEDGER.md` **L54**). Down-leg tail \|`elevErr`\| ×0.66–0.88 against ≤ 0.60, with more up-leg rocking (`Fighter1` `obUL` 5.3 → 7.6°). The lever is closed: with the pull released the target is < 1° off the wing plane vertically but still 3–13° to its low side, while the bank holds its horizon target (`tBankE`) and `bSup` reads 0.76–0.96. The remaining error is a ROLL decision, so pitch-only levers are finished here. **R102 (pipeline B50): `PitchTurnFeedForward` makes it worse** (**L55**), `COIN` `obDL` 1.3 → 8.0°, because it pulls whenever banked. **Next:** a law that rolls the lift vector onto the target and pulls or pushes by the same decision, scored on body-lateral error on these legs. |
| **#83** | **`PitchRateFeedForward` turns every marker step into a stick kick.** The lever (merged 42399f9, default OFF) adds −`_aimUpRateFilt`/`_rpsRefNow` to the stick and damps the nose rate relative to the marker's. On a track it nulls the body-vertical sag (`LAW-LEDGER.md` L28, R73). On a step, the low-passed marker rate is an impulse (0.20 rad/s peak, τ 0.35 s, for a 6° oblique step) whose integral is the whole elevation half, so the FBW is asked for it twice. | `ChaseController.Apply`: the `_aimUpRateFilt` update (marker-rate block) and the `ffP` term | **R74 (pipeline B20, 2026-12-21): FAIL** (`LAW-LEDGER.md` **L29**). The kick is 0.35–0.55 stick. Time to 1° is ×0.48–0.84 on 9 lanes, but `overshootElDeg` is above arm A's max on 24 of 40 lane-legs (up legs ×1.6–6.3) and `aoaPeakDeg` is up 10–18 % on 15. `EW1`/`Darkreach` gain one extra pitch reversal, and azimuth overshoot rises on 5 lanes. Default stays OFF; a default flip needs this gate to come back PASS or NULL. **Next (lever v2, one law):** gate the RAW per-tick up-rate sample before the low-pass, at `_rpsRefNow` (clip it, or drop the sample). On this roster the bound is 0.37–0.57 rad/s; a 6° step's sample is 4.4 rad/s and the R73 sweep's is 0.044 rad/s. A cap or slew on the FILTERED rate will not work: a 0.1 rad/s cap still passes ~80 % of the integral. Then re-fly `e9-pitch-ff` (expected NULL) and `e9-pitch-ff-sweep` (expected unchanged), each as a new row with a new card tag. **R76 (pipeline B22, v2 merged e093f0e): the track gate PASSES** (`LAW-LEDGER.md` **L31**). The body-vertical sag is still nulled on 8/8 keys, and sd(`outP`) is ×0.57–1.08 (v1 ×0.85–1.66). `Darkreach` roll-in is −0.40° against the 0.5° bar. sd(`azErr`) ×1.40 on `VTOLTrainer1` is slow body-lateral wander, excused by the pre-flight NOTE. A default flip now needs only B23 (`e9v2-pitch-ff`) to PASS. **R77 (pipeline B23): v2 is INERT on steps, but the gate FAILS as written, at the print floor** (`LAW-LEDGER.md` **L32**). Peak \|`outP`\| over `tSeg` 0–0.5 is ×0.98–1.02 of arm A per lane (v1 0.42–0.70 v 0.07–0.32), time to 1° ×0.99–1.01, to 2° ×0.99–1.00, scorecard ×1.00 / ×1.00: the NULL the v2 note pre-registered as a PASS. Three stability clauses miss by one print quantum or less: `FastBomber1` `obUR6pf2` `overshootElDeg` 0.29 v A max 0.28° (B 0.27–0.31, A 0.25–0.28), and on `Darkreach` (arm A n 2) `stickFlipRateY` 0.504 v 0.503 (same 4 reversals, segment one tick shorter) and `overshootAzDeg` 1.215 v 1.21°. **Next:** the maintainer either reads those as the print floor (then v2 has PASS + NULL and the default can flip), or re-flies `e9v2-pitch-ff` with more n to settle the one full-lane miss, `FastBomber1` `obUR6`. **R79 (pipeline B25, repeat 13, n 6 v 6): the step gate PASSES** (`LAW-LEDGER.md` **L33**). Inert again (peak \|`outP`\| ×0.98–1.01, time to 1° ×0.99–1.00, to 2° ×0.99–1.02, scorecard ×1.00 / ×1.00), and no stability cell exceeds arm A's replicate maximum on any of 40 lane-legs, so the pre-flight tolerance was not needed; `FastBomber1` `obUR6` reads 0.28 v A 0.26–0.37. **Next:** v2 now has track PASS (`L31`) + step PASS (L33); flipping `PitchRateFeedForward`'s default ON is the maintainer's call. Open after the flip: the azimuth twin (`A1`) and a below-corner step. **R81 (pipeline B28, corner speed, 4.5°/s track, 10 keys): the shipped default FAILS its do-no-harm pass on stability (4) on `EW1` and (5) on `Darkreach`** (`LAW-LEDGER.md` **L35**). It is still a gain there: tail lag → ±0.02° on 9 keys, `Darkreach` ×0.47, \|`azErr`\| median ×0.17, 0 `outP` crossings, no added bank reversals. `EW1` over-pulls −0.68..−0.80° during the roll-in on 4/4 (bar 0.5°, A −0.29°). `Darkreach` passes the roll-in (−0.14°, against `L31`'s −0.40° at 2.5°/s), but its AoA up-gate is lit on 100 % of B rows against 94 % (B n 2, PROVISIONAL). **Next:** a needsLever roll-in ramp on the feed-forward, keyed to achieved v commanded bank (one-law), aimed at `EW1`, plus a `Darkreach` re-fly with more n to settle (5). **R80 (pipeline B26, below corner, 2.5°/s track): FAIL as written on stability (5)** (`LAW-LEDGER.md` **L36**). The sag is still nulled: tail body-vertical ×0.00–0.05 on 9/9 keys, \|`azErr`\| ×0.23–0.56, scorecard responsiveness ×0.31. There are 0 `outP` crossings on either arm, sd(g) is ×0.97–1.01 and speed ×0.96–0.99. But the `aoaGU` < 1 share rises 0.588 → 0.832 on `trainer` (gate min 0.904 → 0.886) and 0 → 0.048 on `COIN` (min 0.990), against a +0.02 bar. Only `CAS1`/`COIN`/`FastBomber1`/`VTOLTrainer1`/`trainer` flew below corner; at throttle 0.25 the other four trimmed to 1.01–1.09×. **Next (pre-registered):** a needsLever row for an alpha-aware feed-forward (`ffP` scaled by `aoaGateUp`), re-flown on `e9v2-pitch-ff-lo-sweep`'s geometry under a new tag. A below-corner row for the fast jets needs a lower throttle pin. **R82 (pipeline B27, 28° oblique steps at 0.80× corner): inert, but FAIL as written on stability (1) on 2 of 36 lane-legs** (`LAW-LEDGER.md` **L37**). Exposure 36/36, time to 2° ×0.96–1.03, scorecard ×1.01 / ×1.00, no wobble, no flip-rate change. `overshootElDeg` `CAS1` `obDR` 5.35 v A max 5.25° (one roll-out overshoot, ~0.002 more pull, 3 of 4 B replicates above every no-feed-forward one) and `Fighter1` `obUL` 1.24 v 1.22° (inside R68's same-law spread). **Next:** none owed for steps; the `CAS1` cell is the `L35` roll-out over-pull at 1/20 the size, so the roll-in ramp proposed after `L35` should carry `CAS1` `obDR28lbf` as a do-no-harm leg. **R87 (pipeline B36, 12° oblique steps at 0.95× corner, the first 12° corner flight since R29): inert on 9 of 10 lanes, FAIL as written on `Darkreach`, PROVISIONAL (arm A n 2)** (`LAW-LEDGER.md` **L41**). Exposure 40/40, time to 2° ×0.976–1.020 and to 1° ×0.986–1.010 outside `Darkreach`, no flip-rate, bank-wobble, S5 or AoA change on any lane, scorecard ×1.00 / ×1.00. `Darkreach` `obDL12pf` is slower to 2° (×1.09) with one deeper overshoot (el 0.40 v 0.36°, az 1.90 v 1.79°, ~1° more bank), every B replicate above both A replicates. Arm B is the v1.0.8 12° corner baseline. **Next:** no default change on this evidence. Settle `Darkreach` with a two-lane `Darkreach` re-fly of this card (A n ≥ 6), and add `Darkreach` `obDL12pf` to the roll-in ramp's do-no-harm legs. **R89 (pipeline B39, v3 on 6° oblique steps at 0.95× corner): inert, PASS (the NULL) as written** (`LAW-LEDGER.md` **L43**). v3 (13c61ff, default OFF) projects the marker rate on a 1 s low-passed body-up, to stop the bank rocking `L42` found on the drift card. Exposure 40/40, time to 1° ×0.990–1.017 and to 2° ×0.982–1.018 per lane, no stability cell past the print quantum, scorecard ×1.00 / ×1.00; n 4 v 4, `Darkreach` 3 v 3 (arm-A damage abort in the `arm` segment). **Next:** steps no longer block v3. Its verdict rests on B37 (R88, the drift card: `L42`'s up-leg bank rocking, `Fighter1` 5.3 → 7.8°) and B40 (R90, the 2.5°/s track, where v3 has to keep v2's lag cut). **R88 (pipeline B37, v3 on the 2.5°/s oblique drift): FAIL, PROVISIONAL (B n 3 after dropping CLOCK-flagged rec 70–81; the FAIL holds with them kept)** (`LAW-LEDGER.md` **L44**). v3 is indistinguishable from v2 here (R88 B v R86 B ×1.00 / ×1.00). It keeps the up-leg lag cut (×0.11–0.56, 10/10) and the `obDL` harm (`CAS1` ×1.18, `FastBomber1` ×1.17), and every stability clause still fails. The key cell is unchanged: `Fighter1` `obUR` bank oscillation 5.2 → 8.1° (v2 7.8°), and its 0.2–0.5 Hz bank share 0.12 → 0.64 (v2 0.57). So the projection was not the rocking path, and `L42`'s mechanism is refuted. **Next:** do not re-ship the feed-forward in either form on this evidence. Discriminate the cause of the rocking with no code: fly the drift card with `PitchTrueIntegral` on the arm, which cuts the standing lag without the marker rate. If it also grows the rocking, the defect is the roll/azimuth loop near the cone, not the feed-forward. The `obDL` harm still owes the belowness-scaled `ffP` needsLever row B34 pre-registered. **R90 (pipeline B40, v3 on the 2.5°/s sustained track): keeps v2's lag cut; FAIL as written on one print-floor cell** (`LAW-LEDGER.md` **L45**). n 4 v 4. Tail body-vertical error 0.71–1.46 → −0.05…+0.003° on 8/8 keys (v2 R76 the same), `azErr` ×0.16–0.28. 0 crossings, sd(g) ×0.97–1.02, `Darkreach` roll-in −0.16° (v2 −0.40°). The miss is (3) `EW1` sd(`outP`) ×1.153 (0.00303 → 0.00349, every B replicate above every A replicate, under half the 0.001 print step). `VTOLTrainer1` sd(`azErr`) ×1.27 is slow body-lateral wander, which the v2 NOTE excuses. **Next:** no re-fly for the `EW1` cell. The track does not decide v3; the drift card's bank rocking (`L44`) does, and the `PitchTrueIntegral` discriminator (B42) is the next step. **R92 (pipeline B42, `PitchTrueIntegral` on the 2.5°/s drift card, feed-forward off and `IntegralStallGate` ON in both arms): INCONCLUSIVE as written** (`LAW-LEDGER.md` **L47**). n 4 v 4. Controls pass (A v R86/R88 A 37/40 each), and exposure passes (9/10 on each up leg). PTI cuts the up-leg lag only ×0.78 / ×0.72, short of the ×0.62 that FEED-FORWARD-SPECIFIC needs. `Fighter1` `obUR` bank oscillation goes 6.1 → 8.1°, as large as the feed-forward's 8.1°, and `obUL` goes 5.8 → 8.0°. But `Multirole1` `obUL` goes only 4.5 → 4.8°, so LAG-CUT CAUSES IT holds on 1 of its 2 key cells. Stability is far milder than the feed-forward's: cells (1) 5, (2) 7, (3) 4, (4) 8, (6) 0. The run is confounded by the gate (`L46`, since turned off in v1.0.10). Arm A carries the gate's rocking, and PTI winds the same `_iPitch`. **Next:** B43 (`e9v3-pitch-ff-dw-ng`) re-judges the feed-forward with the gate off. Re-fly this discriminator gate-off too (`e13-pti-dw` with `IntegralStallGate` pinned OFF in both arms), with a FEED-FORWARD-SPECIFIC cut clause sized to what PTI can reach. Ship neither lever on this evidence. **R93 (pipeline B43, v3 on the drift card, `IntegralStallGate` OFF in both arms): CONTROL MISSED as written** (`LAW-LEDGER.md` **L48**). Control (a) is 27/40 against R59, which flew with the gate ON. Every miss is a gate cell from `L46`, or a cell `L42`/`L44` already missed. Arm A v R91 A (the same law) is 40/40. **Scored as if the control held, it FAILS**, n 4 v 4. The up-leg lag cut ×0.23 / ×0.26 passes on 10/10. Down-leg harm on `EW1` `obDR` ×1.29 and `CAS1` `obDL` ×1.34, the same cells as `L44`, now larger. Stability cells (1) 22, (2) 3, (3) 13, (4) 21, (6) 5. **The rocking is the feed-forward's, not the gate's:** `Fighter1` `obUR` goes 3.2 → 7.0° gate-off (+3.8°, against +2.6/+2.8° gate-on), and `Multirole1` `obUR` 2.4 → 6.1°. **Next:** do not ship v3. A new lever row should attack the roll coupling of the up-leg feed-forward, not the up-axis estimate (v3's filter did not help, `L44`). The planner should register its control against R91/R93 arm A, not R59. The gate-off PTI re-fly (`e13-pti-dw`, gate pinned OFF) is still the way to tell whether any lag cut rocks Fighter1. **R94 (pipeline B44, `PitchTrueIntegral` on the drift card, gate OFF and feed-forward off in both arms): INCONCLUSIVE as written, PROVISIONAL (arm A n 3 after a replicate-2 CLOCK drop)** (`LAW-LEDGER.md` **L49**). Controls pass (A v R93/R91 A 40/40), exposure 9/10 and 8/10. LAG-CUT CAUSES IT holds on 0 of 2 key cells: `Fighter1` `obUR` rocking 2.65 → 7.19° (the feed-forward's 6.98°), but its 0.2–0.5 Hz share only 0.12 → 0.19; `Multirole1` `obUL` 4.57 → 4.45°. FEED-FORWARD-SPECIFIC fails: `Fighter1` is out of A's range and the lag cut is ×0.82 / ×0.71 against ×0.62. What it settles: `Fighter1` `obUR` rocks as hard on a ×0.95 lag cut as on the feed-forward's ×0.26, and the oscillation sits in the roll loop (`outR` ×2.2, `azErr` ×4.5 at 0.5–1.5 Hz; `outP`, `iPitch`, `coordPull` unchanged), so on `Fighter1` any change to the up-leg pitch operating point rocks it. `Multirole1` rocks only under the feed-forward. **Next:** neither lever ships. The feed-forward's own coupling (`Multirole1` `obUR`, the `obDL` harm) still owes its lever, but `Fighter1` needs a roll/azimuth-loop item: the 0.53 Hz `outR`/`azErr` limit cycle on its up legs, keyed on measured roll response (phase of `rollRate` against `outR`), with `Fighter1` `obUR`/`obUL` and `EW1` `obUR` as the key cells. **R102 (pipeline B50, 2026-12-22): the marker-free term `PitchTurnFeedForward` FAILS its row, but it does remove the lag** (`LAW-LEDGER.md` **L55**). Body-vertical 0.71–1.90 → 0.00–0.05° on 17 of 18 key-cards, `Darkreach` corner 3.89 → 1.51°, tail \|`azErr`\| ×0.09–0.44. The cost is roll-in climb +0.17–0.67° on 10/10 keys, down-leg harm on 7/10 keys of the drift card, and `Fighter1` `obUR` rocking 3.2 → 5.8°. No battery, default stays OFF. **Next:** the same term, applied only when the turn is wanted (target on the lift side), bounded near the g-limit bank where 1/cos(bank) runs away, and phased in with the roll-in. |
| **#84** | **The roll-in to a sustained turn climbs the nose above the target (world `elevErr`) by 0.3–2.7° for ~3 s.** The pull that closes the azimuth lag built during the roll arrives while the bank is still short of steady, and its vertical share lifts the nose (`LAW-LEDGER.md` **L35** addendum, **L38**). Corner 4.5°/s (R81 arm A): `EW1` 1.94°, `Darkreach` 1.38°, the fast rollers ~0. At 250 m/s (R83 arm A) every key climbs: `EW1` 1.38°, `Darkreach` 2.44°, the others 0.33–0.98°. The body-vertical metric hides it on arm A. | `ChaseController.Apply`: the pitch P term on the body-vertical error during the roll-in. Nothing ties the pull to the achieved bank against `tBankE` | **OPEN — law. R83 (pipeline B29, 2026-12-22): row VOID** (control (a) 5/8 keys: three fast jets enter at 266–278 m/s). Its two valid keys show the pre-registered REFUTED shape for roll authority: `EW1` rolls in 1.82 s and still climbs 1.38°. Spearman(t80, climb) is 0.54 / 0.52, and (\|pull\|, climb) is 0.75. So RollEffNorm (B30/B31) is the wrong lever for this. The next lever should shape the pull while the bank is short of steady, e.g. scale the body-vertical P by achieved/target bank during the roll-in. That needs a step gate too (`L28`, `L29`), and B29's `sweep-r45` entry band fixed first. **R85 (pipeline B33, 2026-12-22): `CoordPullFlownBank` FAILS its do-no-harm step gate** (`LAW-LEDGER.md` **L39**). On 6° oblique steps it moves time from the up legs (time to 2° ×1.08–1.23 on all 10 lanes) to the down legs (×0.79–0.96), and 12 of 240 stability cells miss by 4–29 quanta. Sized off the target bank, the pull was a nose-up bias that the up steps used. Whatever B32 shows, the lever cannot ship as it is. A successor has to keep that bias where the elevation error wants the nose up, and its own step gate has to watch the down-leg azimuth overshoot (+0.03–0.12°). **R84 (pipeline B32, 2026-12-22): `CoordPullFlownBank` FAILS the track too** (`LAW-LEDGER.md` **L40**). The roll-in climb falls ×0.59 on `Darkreach` (1.91 → 1.14°, B n 2) but ×0.98 on `EW1` (2.21 → 2.16°), and `COIN`'s roll-in bank overshoot crosses the 5° reversal counter. The coordinating pull is scaled by yaw weakness (`EW1` 0.40, ~0 on four keys), so on `EW1` the error-feedback pull replaces what the lever removes. The body-vertical-P shaping above is the remaining lever, with the steps' up-leg bias (`L39`) kept. **R95 (pipeline B45, 2026-12-22): COORD-DRIVEN, measured** (`LAW-LEDGER.md` **L51**). At the corner roll-in climb peak, `Darkreach` (1.45°) and `EW1` (1.96°) carry 0.85 and 0.98 of the nose-up command in the coordinating pull (mid-roll `yawAssistW` 0.54–0.62), and on `EW1` the error term is already pushing (+0.029). `FastBomber1`/`VTOLTrainer1`/`COIN` show the same shape below the 0.5° bar; the other five never climb. In the steady tail the pull is 0 (`yawAssistW` ~0) and the lag is the error term alone, so gating the pull does not touch the tail. **Next:** the body-vertical-sign fade of the pull proposed under #82 (`L52`), flown on `sweep-r45c` with the roll-in climb on `EW1`/`Darkreach` as the key cells. **R98 (pipeline B48, 2026-12-22): `CoordPullLiftSide` does not reach the climb** (`LAW-LEDGER.md` **L53**; track card VOID on exposure). `EW1` 1.94 → 1.91° with its roll-in pull ×1.03, `Darkreach` 1.40 → 1.37°. The climb is a world error, while in the body frame the target is within 0.2° of the wing plane at `EW1`'s peak, so a gate on `local.y` cannot see it. A successor has to key off the world elevation error or the bank still to roll. **R102 (pipeline B50, 2026-12-22): a bank-keyed turn feed-forward adds climb** (`LAW-LEDGER.md` **L55**): `EW1` 1.96 → 2.22°, `Darkreach` 1.39 → 2.06°, and 0.33–0.74° on the eight others, all ≤ 0.42° without it. Any feed-forward of the turn rate needs this guard. |
| **#85** | **`IntegralStallGate` (v0.83, default ON) buys down-leg error with reversal overshoot and up-leg rocking.** Built for `LAW-LEDGER.md` S3 (`_iPitch` dead outside the fine cone), never A/B'd on fixed wing until R91 (pipeline B41, `L46`). On the oblique drift it is open on 0.42–0.86 of the down-leg tail on 6 keys, and cuts the standing below-nose error there ×0.79–0.95. Its wound push (`_iPitch` +0.03..+0.06 at the reversal) raises the up/down reversal overshoot on 7 keys (17 cells, up to +1.5°). It also roughly doubles `Fighter1`'s `obUR` 0.5–0.7 Hz bank oscillation (2.9 → 5.1°). Pre-registered outcome: HARM. | `ChaseController.Apply`, the `IntegralStallGate` site | The maintainer decides: delete the branch (one-law simplification; the pre-check says it binds on ≤ 0.005 of rows outside this card), or keep it and re-scope (e.g. bleed `_iPitch` at a marker-rate reversal). Either needs a main-session row. **The feed-forward's rocking (`L44`) was measured with this gate on.** A drift-card A/B of v3 with the gate off in both arms separates the two. |
| **#45** | **AoA-schedule AUTHORITY FAILURE — the first genuine LAW defect in a while; everything else found lately was instrument.** `schedFloor = 0.3f` (`ChaseController.cs:1255`) terminates the AoA-utilization schedule's range at the same **absolute** place for a 27° ceiling on an 8.7 t `Fighter1` and a 10° ceiling on a 105 t `Darkreach` — a hardcoded constant deciding an outcome, i.e. the ONE-LAW smell. Measured in R32 (63 captures, 37,868 rows, 18 departures, 3 pilots killed): `qSched` is exactly **0.300 on 100.0%** of the 2,314 rows past \|AoA\| 20°, against **0.0%** on all 31 clean pre-onset replicates of the same card and airframe. At the floor the law still commits 30% of its P demand into a plant delivering **7.7×** the commanded rate in the **opposite** direction (median on departed captures; p90 13.0×, max 28.2×; clean captures 1.56×). Sibling constants: `:1296` `Max(0.3f, aoaGateUp)` is the same shape; `:1152` is defensible because it mirrors the game's own `:65034` clamp. **The deeper statement:** the law's entire response to a non-responding plant is **five terms that each REDUCE authority** — the two `qSched` floors, the `omegaMax` floor, `pErrTerm *= _pitchEff` below `PEffRevThresh` (`:1927`), and `aoaRecover *= _pitchEff` (`:1557`), which scales the one term documented at `:1543` as "the term that flies the nose back INSIDE the envelope" by an estimator reading 0.036–0.144 for the whole departure. **Nothing in `Apply` increases authority or changes strategy.** On nine of ten airframes the airframe's own stability covers the gap; on the Darkreach it does not and the aircraft descends 3,000 m. | `ChaseController.Apply` (AoA-utilization schedule) | **HIGH, but SEQUENCED — do not fix the floor first.** R32 §4 shows the railing is downstream of a precursor: 34–56° of `targetBank` at \|`azErr`\| < 5° on a card whose largest step is 0.35°, on 0 of recs 01–31 and 12 of recs 32–63, appearing 1–2 replicates before the departure in every lane. Finding 16 (`lateralHold` rails ⇒ `blendWeight` = 1) is the standing candidate — i.e. **#21**. Fixing the stand-down first would make *some* departures survivable, which is worse than a departure that is legible. Fly in this order — **§4 Batch 4 rows E4 then E5**: (1) a precursor-isolation card on the `darkreach-05` geometry with the roll channel as the arm — recs 01–31 give it a 31-replicate clean baseline on the same airframe and card; (2) then an A/B on `schedFloor` expressed **relative to a probed quantity** (`omegaMax`, `_fbwMaxPitchVel`, or the alpha ceiling `aoaUtil` already normalises by); (3) cheap side-check: `EW1` shares `assist=0`, `maxPitchAngVel` 0.3 and `alphaLimiter` 10 at a quarter of the mass and has never flown this card. **Explicitly NOT the fix: a mod-side G-limiter.** It protects nothing (the airframe cannot be over-G'd — see below), it masks the defect (the high-G row is the readout, not the cause), and it would be a **sixth** de-authorizing term on a law whose problem is that it already has five. `GENERALITY-REVIEW.md` finding 18; `LAW-LEDGER.md` K3 / L3 (the R32 batch). **Status 2026-12-22 (R97, pipeline B47, `LAW-LEDGER.md` L50):** step (2) is flown once, off the departure geometry, as `AoaSchedFloorRelative` (floor `clamp01(aoaFade/aoaCeil)`) on the 4.5°/s corner track. NO-GAIN as written, PROVISIONAL (`Darkreach` n 3 v 3). It acts only on `Darkreach` (tail `qSched` 0.88 → 0.92). There it cuts tail body-vertical lag ×0.875 (bar 0.85) and adds +0.29° of roll-in climb (bar 0.1), with no AoA excursion and 0 stability cells. Not a battery candidate. The lever's real test, `qSched` pinned at 0.300 in a departure, still waits on E4 (#21) then E5 on `darkreach-05` geometry. |
| **#20** | `PEffRevThresh` floor branch: the `>=` makes it unreachable **from the v0.67 self-probe path** | `ChaseController.Apply` | **PREMISE CORRECTED (v0.96); re-scoped from experiment to hygiene.** "Unreachable" is true only of the self-probe path — the latch-breaker LPFs toward 0.15 from below and asymptotes, so `>=` never trips *from there*. It must NOT be read as "`_pitchEff` never goes below 0.15": measured over all **1,032** archived captures (627,110 rows, R28–R32), **28,209 rows = 4.50%** sit below the threshold, min **0.000**, across **89** captures on **two** fixed-wing airframes (`Darkreach` 27,622, `FastBomber1` 587). Those are genuine reversed-plant measurements where the no-floor branch is the CORRECT behaviour. (This also retires the "5.2% / 8 captures / three airframes" figure, which reproduces against no batch.) The defect's real signature is stronger than the occupancy number: **2,811 rows read exactly `0.150` and only 8 read anything above it up to 0.152** — the LPF parked on its own target, exactly as the closed form predicts. So `>=` → `>` is worth doing and cannot regress anything, but it moves **0.45%** of corpus rows, all at the boundary. **Ship it as hygiene behind its own checkbox — do not plan an experiment around it**; an A/B written as "unlock a dormant branch" will report a null, and that null will read as "the diagnosis was wrong" when it is not. |
| **#21** | `lateralHold` rails at 7.5° and zeroes the whole bank pipeline | `ChaseController.Apply` | Bank pipeline is ~93% dead in the sweep family, so an A/B there measures nothing. |
| **#14** | `predFloor` hard 0.30 step → wants a continuous lead-confidence blend | `ChaseController.Apply` | ONE-LAW smell (a constant, not a probed quantity), but not yet shown to cost anything. **CLOSED 2026-12-21 (R63, pipeline B9, `LAW-LEDGER.md` X40): FAIL by the letter, null in substance.** `LeadFloorContinuous` reached the loop (corner `azErrPred/azErr` 0.306 → 0.557) but cut `rmsPointingErrorDeg` by at most 1 % on any lane (time to 2° ×0.98–1.02), and `overshootAzDeg` rose 0.01–0.02° over arm A's max on 3 lane-tags. Keep the clamp; do not ship or re-propose the smooth floor for responsiveness. Deleting the lever is a main-session call. |
| **#23** | Placement-tick reset: `ChaseController.Forget(ac)` does not take effect on the placement tick — `rollRate` −59, `leadDeg` 7–14° against a 0.04° error | `ScenarioPlayer.PlaceOnCondition` | **SCOPE CORRECTED AGAIN (R32); "harmless to results so far" is RETIRED.** R28's "median \|rollRate\| 0.725, 0 of 384 in the leadDeg band" measured only the **lower mode of a bimodal distribution**. R32's 58 placed captures: median **0.753** (R28 reproduced) but **19 of 58 above 5**, max **54.2**; \|leadDeg\| max **314°**; \|headingRateFilt\| max **483 °/s**; and **\|outP\| rails at 1.000 on 15 of 58 placement ticks**. Magnitude is set by the attitude the PREVIOUS replicate ended in, so a departed replicate hands the next one a full-authority spurious command on tick zero — which on a 105 t airframe with `maxPitchAngularVel = 0.3` departs it *inside* the 6 s `arm`. It is what makes the Darkreach cascade self-sustaining. **Still deliberately unfixed, for the unchanged reason: do NOT guard the finite difference against a discontinuity** — that would clean `rollRate` and leave `headingRateFilt`/`leadDeg` alone, making the symptom look fixed while hiding the cause. Untraced lead: `PlaceOnCondition` has two call sites and only one was followed. |

### Instrument — the feedback loop itself

| # | Item | State |
|---|---|---|
| **#33** | **Pillar 1**: retreat integral — `retreatDeg`, `retreatEpisodes`, monotonicity index. Does the nose ever move *away* from the commanded direction, or approach and then recede? | **SHIPPED v1.0.4** (`scorecard.retreat_metrics`, off `off`, no CSV change). The entry transient is excluded by dropping the leading run of *shrinking* rises — a transient is a decay — which is the half that decides whether the metric means anything: a synthetic ring-down collapses 11 raw rises to 1 worth 0.04°, while a sustained cycle keeps 30 worth 118°. Validated on **S5**: all 15 archived `elUp` legs score exactly 0.000° / 0 episodes against **3.09 ± 3.12°** on their `elDn` twins, and on R41-vs-R42 `rotor-bistab` the index is **−0.061 (negative on 46/56)** vs **+0.411 (6/56)** where `settleTime95` reads exactly backwards. **Read `retreatDeg` with `monotonicityIndex`** — `CAPTURES-DB.md` gotcha 23. |
| **#36** | **Pillar 2 rework**: authority *used* vs authority *needed*. v0.92's `authorityUsedFrac` answers "used", which is why its SLACK branch had to be gated to two card types — a 0.5° step legitimately uses 4% of authority. The normalizer wanted is `omega_target = min(omega_avail, off/tau)`. | Gated stopgap shipped; the real version blocked on nothing but time. |
| **#38** | Card **altitude budget** unchecked at preflight. Measured on R27: `oblique-below` loses 4323 m worst-replicate, `sweep-lowq` 3069 m — both would finish **below sea level** from a 1500 m start. `FastBomber1` is the heaviest sinker on every card. | Same shape as v0.92's speed gate; no per-airframe bound exists, so the check is card-vs-floor, not card-vs-airframe. |
| **#39** | `startSpeed: 0` means **both** "hover" and "not specified". | **Blocks the rotorcraft phase.** Fix with a nullable `float?` — Newtonsoft distinguishes absent from explicit 0, which `JsonUtility` could not. Do it together with the hover entry condition. |
| **#25** | `RecordKey` silently fails to stop a capture when the local aircraft is gone. | Minor; operator-facing only. |
| **#19** | Drone **loadout** matrix — the `Spawn` parameter is a `Loadout` object, not a name. | Blocked on one in-game dump. The sidecar already records resulting stations/masses/drag, so nothing on the analysis side changes when it lands. **Written up in `plans/drone-loadout-seam.md`** (every claim graded VERIFIED / INFERRED / UNKNOWN) — read it first: the slot already exists as the argument `TestDrone.Spawn` passes `null` for, so the work is *choosing what a config string names*, not plumbing. **This gates ONE-LAW standing case 2, the loaded jet, which has never been flown at all** — a card cannot set stores. |

### Closed by the last three releases

Kept because they explain why there had been no law progress: every one was an **instrument**
defect, and all three were found inside ~24 h.

- **#29** — no disk card had loaded *at all* from v0.71 to v0.90. `JsonUtility` silently dropped
  `Seg[]` in both directions. Nothing caught it because the built-in cards never touch a serializer.
- **#30** — two-seat airframes double-stepped the card clock **and** the control law. `Aircraft.pilots`
  is an array and every `Pilot` registers with `JobManager` independently. Fixed v0.90.1.
- **#37** — `frameMs` measured nothing: `Time.unscaledDeltaTime` read inside `FixedUpdate` returns
  `fixedUnscaledDeltaTime`, a constant. All 223,899 rows of R27 read exactly 16.70 ms and the column
  missed a logged 119 ms hitch. Fixed v0.92.1 by sampling in `Update()`.
- **#31** — a card now owns its own fleet (`airframe` comma list + `count`). v0.91.
- **#34(b)** — a lane whose airframe cannot fly the card's entry speed is refused **pre-spawn**, off
  `Encyclopedia.Lookup`, with no aircraft instance created. v0.92. Part (a) is `startSpeedCorner`.
- **#27** — concurrent A/B. The swept arm moved off `Cfg` and onto the aircraft (`ChaseController.Arm()`
  reading a per-aircraft assignment), so N lanes fly N arms in the same instant and the scheduler no
  longer stands down. v0.94, verified by `debugtests/test-arm-schedule.py`. Attribution is now one
  fleet launch instead of ten serial ones.
- **#41** — `startSpeedCorner` resolved against **the AI's** `cornerSpeed`, not the flight model's, so a
  corner-relative card entered the roster across a 2.2× spread of true FBW corner while claiming a
  uniform aerodynamic state. `TestDrone.TryEnvelope`'s `Corner` now reads
  `ControlsFilter.FlyByWire.cornerSpeed` off the prefab pre-spawn, fail-soft to the old value with a
  once-per-airframe warning. v0.96. `AIRFRAMES.md` trap 6 stands as the record of why the two fields
  are different quantities. **Consequence for planning: corner-relative captures from R29 and earlier
  are NOT poolable with later ones** — do not re-baseline a batch across that line.
  `cards/darkreach-05.json` deliberately keeps its ABSOLUTE 171 m/s; at `0.95x` Darkreach is now
  95 m/s (1.42× Vstall, the only lane under 1.9×), so converting it would break the R29 departure
  reproduction it exists for. Its `note` explaining why it is absolute now describes a **fixed**
  defect and should be reworded, not acted on.
- **#46** — the **`SplitSpec` one-slash divergence**. `ScenarioPlayer.SplitSpec` split on the FIRST
  slash and only tested that both halves were non-empty, so it read `"A/B/C"` as section `A` / key
  `B/C`, while `scorecard.py`'s `split_spec` refused it — two definitions of one grammar, disagreeing,
  with the *offline* half being the one that runs before a batch flies. Neither side was dangerous
  (the mod's lookup then found no such entry and warned by name, fail-soft), which is why it was
  pinned as a third expected column in `debugtests/test-spec-grammar.py` rather than silently
  reconciled. Closed in v0.96 by a **one-line** refusal in the C# (`slash != spec.LastIndexOf('/')`),
  so the test collapsed to ONE shared case table. **Verified here, not assumed:**
  `python debugtests/test-spec-grammar.py` → `ok spec grammar (scorecard.py copy)` /
  `ok spec grammar (C#)`. Re-run it after touching either half.
- **#44** — damaged replicates are now **self-identifying and auto-aborted**: CSV column `dmgFrac`
  (65), the sidecar's `detachedRatioAtStart`, an any-detachment abort in `ScenarioPlayer.Tick`, and a
  DAMAGED warning from `scorecard.py`. v0.96. **Standing rule for reading a batch: DROP damaged runs,
  do not covary them out.** Unlike session age, damage is not a continuous nuisance variable — it
  changes the airframe, so a damaged replicate is not a noisy sample of the same thing.

### Also on the list, non-blocking

- **The never-flown grid cells no longer need a hand-maintained list.** `index-captures.py --cards`
  loads `cards/*.json` as dimension tables, so "which cells have we never flown?" is a `LEFT JOIN`
  (Q10 in `debugtests/CAPTURES-DB.md`). Today that enumerates the `alpha-*`, `rotor-*` and `e*` cards.
- **Read a batch's completeness before scoring it.** `index-captures.py --check` flags a dead lane;
  R29's Darkreach flew **9** captures against 48 for every other lane, which is invisible in every
  aggregate view and would have been read as a real per-airframe effect.
