# `alpha-pullup`: how the AoA card is built, and how to read it

The card that takes every airframe to its own AoA ceiling. `check-card.py` and `scorecard.py` cite the section numbers here. The full derivation:
`git show v1.3.0:cards/ALPHA-CARD-REDESIGN.md`.

## 3. The physics that sets the numbers

### 3.1 From demand to AoA
```
AoA / AoA_ceiling = n / n_max_aero        n_max_aero grows with V^2 * rho
n = cos(theta) + V * omega / g            pulling in the vertical plane at rate omega
```
- **No bank term.** A level turn is capped at 3.24 g by the 72° bank clamp; the fighters need 4.5 to 6.4 g to reach their ceiling at corner speed. Only a vertical pull gets there.
- **It climbs and slows**, so `n_max_aero` falls as V² while `n` falls only as V: one pull sweeps through the whole AoA band. (`alpha-sweep` dived, gained speed and bought less AoA the more it asked for.)

### 3.2 Corner speed does not even out the airframes
`cornerSpeed / stallSpeed` runs from 1.50 (`Darkreach`) to 3.90 (`EW1`) and does not follow the square root of the g limit. At one corner-relative speed the
airframes already sit at 0.11 to 0.65 of their ceiling in level flight. So no single pair of speed and demand works: the card has two pull rates, and the
answer is *where in the sweep the guard came on*.

### 3.3 Entry: `startSpeedCorner: 1.15` at 8000 m
Not 1.0: `Darkreach`'s corner is 100 m/s and its stall at 8000 m is 66.7 / sqrt(0.4287) = 102 m/s, and the harness gate checks the sea-level stall only, so it
would let that through. Not 1.2: `CAS1` and `COIN` clear their top speed by under 2 %.

### 3.4 The two pulls
| segment | rate | time | total | for |
|---|---|---|---|---|
| `alphaHoldFast` | 18 °/s | 4 s | 72° | high load: the light fighters, and the fast AoA rise the 4° fade floor exists for |
| `alphaHoldSlow` | 4 °/s | 12 s | 48° | walks the 10° airframes across the band where the guard comes on |

Fast first: it depends on the entry speed. Beyond 72° heading stops meaning anything. Read `spd` at the first sample of the slow one before anything else on it.

### 3.5 A card sets its entry speed, it does not hold it
Throttle is the only lever, so it is pinned at 0.40, on the low side: gaining speed destroys the exposure (`Multirole1` at 230 m/s never reaches the band),
losing it helps. Check `spd` on `Multirole1` first. The card asks for no azimuth, so the marker-rate feed-forward cannot rail the bank.

## 5. Reading it: pass, fail, and not exposed
A criterion that cannot fire is not evidence. "Not exposed" is never a pass. Read `alphaHoldFast` and `alphaHoldSlow` only.

| | metric | pass | fail | not exposed |
|---|---|---|---|---|
| **C1** it got there | `aoaLimiterActivePct`, `aoaPeakOverCeiling` | above 0 on every lane | 0 although the peak is past the onset | 0 with the peak below the onset: raise the rate for that lane, skip C2-C6 |
| **C2** the guard is graded | `wobbleEpisodesAoa`, `aoaPeakOverCeiling` | 0 episodes and at most 1.1, with `gateMinUp` under 1 | any episode, or a peak of 1.3 to 2.5 | `gateMinUp` = 1.000 |
| **C3** the law backs off (supporting only) | `commandIntoCeilingPct` | under 10 % with `gateMinUp` under 0.5 | over 25 % there | `gateMinUp` 0.5 or more: it reads 0.00 for "never looked" |
| **C4** the demand schedule came on | `qSchedMin` | under 1 where C1 fired | 1.000 where C1 fired | C1 did not fire |
| **C5** the recovery push exists | `aoaRecoverActivePct` | above 0 where `aoaAboveCeilingPct` is above 0 | 0 there | nothing above the ceiling: an alarm, not a pass criterion |
| **C6** it is not paid in height | `alt`, `deltaEnergyHeightM` | higher at the end of the segment than at its start | lower | cannot happen |

The card has no mirror push, so `gateMinDn` stays 1.000 by design; that is not a finding.
