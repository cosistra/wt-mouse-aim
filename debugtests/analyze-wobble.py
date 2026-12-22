#!/usr/bin/env python3
"""Score / digest mouseaim recorder CSVs (v0.51 investigation).

Stdlib only (no pandas). Usage:
    python analyze-wobble.py <recording.csv> [more.csv ...]   # wobble score + PASS/FAIL verdict
    python analyze-wobble.py --digest <recording.csv> [...]   # compact phase-segmented timeline
    python analyze-wobble.py --digest --verbose <many.csv>    # full timelines past 10 captures
    python analyze-wobble.py --selftest                       # in-memory asserts, no file needed

WHAT THIS TOOL IS FOR, AND WHAT IT MUST NO LONGER BE READ AS (v1.0.5). It implements the metrics of
the 2026-07 wobble investigation, and `LAW-LEDGER.md` **X35** now REFUTES that investigation
wholesale: its central artifact was `targetBank` square-waving 0<->cap, and no live law has written
that column since v0.60 (see gotcha 20 and the two readers repaired below); its episode counts came
from the ancestor of a detector that was counting ENTRY TRANSIENTS (318 corpus episodes -> 5 after
the R40 repair, X21); its authority numbers were `authorityUsedFrac`-class, deleted rather than
rescaled. Its conclusion -- *"unstable at every speed 70-390 m/s, speed only scales amplitude"* --
is refuted by R43 flying that condition at 407-505 m/s clean 12 of 12, `wobbleEpisodesOutR` 0 on
48 of 48.
  **So the wobble is NOT a high-speed phenomenon and NOT an outer-loop one.** The single sustained
  roll limit cycle the corpus has actually measured is `S5`'s `elDn`: BELOW-NOSE, at ordinary speed,
  while the mirror step in the upper hemisphere converges to 0.03 deg. **Hemisphere, not speed.**
  The `--digest` mode and the raw per-signal episode/lag/model-fit numbers below are all still
  sound -- they report what the recorder wrote. What is refuted is the CONCLUSION that was drawn
  from them, so treat this tool as a per-capture readout and take verdicts from `LAW-LEDGER.md`.
  See also `LAW-CHARACTERIZATION.md` §6: at the default cone the sub-degree regime this
  investigation never looked at is where the complaint actually lives.

WOBBLE SCORE (default) — the per-capture readout:
  - oscillation episodes: sustained sign-alternation windows on bank / azErr / outR / outP / outY,
    with zero-crossing frequency, peak-to-peak amplitude, amplitude trend (grow/steady/decay)
  - outR rail % (|outR| > 0.98) and bank-demand clamp % (|bankTR| >= MaxBank-0.5)
  - bank-vs-tBankE cross-correlation lag (the measured ~0.7 s actuation lag). Both of these read
    `targetBank` no longer — that column is dead; see the block at the reading site.
  - corr(azErr, bankTR) (the P-only outer-loop fingerprint; ~+0.9 pre-fix)
  - v0.55 model fit: pitchRate ~ -outP*G*9.81/V (the decompiled FBW g-command law), split at the
    airframe's corner speed (from the # fbw header when present, else 170 m/s). High-q corr should
    be strongly positive (law confirmed: +0.92..+0.99 on the v54 tester CSVs); a NEGATIVE low-q
    corr means the aircraft stopped following pitch commands (stall dynamics) while the mod kept
    commanding — the low-speed oscillation fingerprint.
  - v0.55 stall-oscillation verdict: below corner speed, (a) AoA pp > 25 deg with a sustained
    azErr sign-alternation episode (stall blow-through, the crash case) or (b) a GROWING azErr
    episode (compounding oscillation) => FAIL "low-speed stall oscillation" (the Draken failure
    mode, named).
  - v0.56 verdict split: FAIL now requires DYNAMIC evidence (an oscillation episode, growing
    azErr, or AoA blow-through). Rail-only evidence (roll stick railed, low- or high-speed) is a
    WARN, not a FAIL — the v55 Trainer/FS-12 captures showed plain railing is usually a benign
    max-performance reversal (roll authority saturated while azErr converges cleanly).
Frames with any manual engagement (engP/engR/engY > 0) are excluded from episode detection.
Acceptance (post-fix): no sustained (>4 s) 0.25-2.0 Hz bank episode (slow v0.50 cycle AND the
fast v0.51 lead-loop chatter); no 0.8+ Hz rail-to-rail outR chatter; outR rail ~0%;
azErr episode amplitudes decaying, not growing; no stall-oscillation verdict; no negative
low-q model-fit corr.

DIGEST (--digest) — collapse consecutive same-phase rows into one segment each, so a ~900-row
capture reads as a ~30-line timeline: per segment the phase, duration, the signals that actually
moved (start->end, interior peak when it overshoots the endpoints) and per-axis stick sign-flip
counts. Inline # cfg t=... changes and any [anomaly] lines from the sibling
mouseaim-anomalies-*.log (matched by rec=<this file>) are slotted at their timestamp.
The raw CSV stays the ground truth — open raw rows only for a segment the digest flags.
Past DETAIL_FILE_LIMIT captures --digest collapses one level further, to ONE line per file
(digest_brief) — the same argument at batch scale; --verbose keeps the full timelines.
"""
import csv, math, sys, os, re, statistics

# Non-numeric columns. Single source of truth: scorecard.py imports this module already (as `aw`,
# to reuse the episode detector / pitch_authority / etc. without reimplementing them) and has no
# reason to be imported back, so this definition living HERE — not a second copy in scorecard.py —
# is the direction that can't go circular. scorecard.py reads it as aw.STRING_COLS.
# segTag (M0/M1, a test-card capture's per-row segment label) used to be missing from this set
# entirely: every row of every test-card capture has a non-empty segTag, so float(r["segTag"])
# raised on EVERY row and load() silently returned zero rows for every such capture (--digest and
# the default score both printed "no data rows"). See CHANGELOG.
STRING_COLS = {"phase", "controlLaw", "segTag"}


def load(path):
    """Return (meta, rows). meta = {cfg, headers[], cfg_marks[(t,text)], session}.

    A row that fails to parse (some column outside STRING_COLS held a non-numeric value) is dropped
    and counted; if any were, that's reported on stderr rather than staying silent -- a handful of
    genuinely corrupt lines is plausible, but EVERY row (the segTag bug above) or any large fraction
    almost always means STRING_COLS is missing an entry, not that the data is bad."""
    meta = {"cfg": "", "headers": [], "cfg_marks": [], "session": ""}
    data = []
    with open(path, newline="") as f:
        for raw in f:
            if raw.startswith("#"):
                s = raw.rstrip("\n")
                if s.startswith("# config"):
                    meta["cfg"] = s[8:].strip()
                elif s.startswith("# cfg t="):
                    m = re.match(r"# cfg t=([\d.]+)\s+(.*)", s)
                    if m:
                        meta["cfg_marks"].append((float(m.group(1)), m.group(2)))
                else:
                    meta["headers"].append(s)
                    ms = re.search(r"session=(\S+)", s)
                    if ms:
                        meta["session"] = ms.group(1)
                continue
            data.append(raw)
    rdr = csv.DictReader(data)
    out = []
    dropped = 0
    for r in rdr:
        try:
            out.append({k: (r[k] if k in STRING_COLS else float(r[k]))
                        for k in r if r[k] is not None and r[k] != ""})
        except ValueError:
            dropped += 1
    if dropped:
        print(f"WARNING: {path}: dropped {dropped}/{dropped + len(out)} row(s) that failed to parse "
              f"(non-numeric value in a column outside STRING_COLS={sorted(STRING_COLS)})",
              file=sys.stderr)
    return meta, out


def crossings(ts, xs, dead):
    """Indices where the signal crosses through the ±dead band with a sign change."""
    idx, prev = [], 0.0
    for i, x in enumerate(xs):
        if abs(x) < dead:
            continue
        s = math.copysign(1.0, x)
        if prev and s != prev:
            idx.append(i)
        prev = s
    return idx


def episodes(ts, xs, dead, min_dur=2.0, max_gap=2.5, min_cross=4):
    """Group sign-flips into sustained-oscillation episodes; report freq/amplitude/trend.

    `min_cross` IS A FREQUENCY FLOOR, not just an evidence bar. `freq` below is
    (len(seg)-1)/2/(t1-t0), so an episode sitting exactly on the minimum reports
    (min_cross-1)/2/(t1-t0) -- a constant divided by whenever the last crossing landed, identical
    for every signal of that length. At the default 4 that is 1.5/(t1-t0), which is how R39-C found
    "0.319-0.328 Hz reproduced to three digits across three batches" to be 3/(2 x the entry
    transient's fourth zero crossing) rather than a measured frequency. Callers that need the number
    to BE a measurement must raise this; scorecard.wobble_scan passes 6 (2.5 cycles) and takes its
    frequency from an amplitude-independent estimator instead. Default unchanged so this module's
    own death-wobble scan, which wants the COUNT and reads freq only as a shape hint, is untouched.
    """
    xi = crossings(ts, xs, dead)
    eps, start = [], 0
    for k in range(1, len(xi) + 1):
        if k == len(xi) or ts[xi[k]] - ts[xi[k - 1]] > max_gap:
            seg = xi[start:k]
            start = k
            if len(seg) < min_cross:
                continue
            t0, t1 = ts[seg[0]], ts[seg[-1]]
            if t1 - t0 < min_dur:
                continue
            i0, i1 = seg[0], seg[-1]
            vals = xs[i0:i1 + 1]
            freq = (len(seg) - 1) / 2.0 / (t1 - t0)            # 2 crossings per cycle
            pp = max(vals) - min(vals)
            third = max(1, len(vals) // 3)
            pp_a = max(vals[:third]) - min(vals[:third])
            pp_b = max(vals[-third:]) - min(vals[-third:])
            trend = "GROW" if pp_b > pp_a * 1.3 else ("decay" if pp_b < pp_a * 0.7 else "steady")
            eps.append(dict(t0=t0, t1=t1, dur=t1 - t0, freq=freq, pp=pp, trend=trend))
    return eps


def corr(a, b):
    n = min(len(a), len(b))
    if n < 8:
        return 0.0
    a, b = a[:n], b[:n]
    ma, mb = statistics.fmean(a), statistics.fmean(b)
    sa = math.sqrt(sum((x - ma) ** 2 for x in a))
    sb = math.sqrt(sum((x - mb) ** 2 for x in b))
    if sa * sb == 0:
        return 0.0
    return sum((x - ma) * (y - mb) for x, y in zip(a, b)) / (sa * sb)


def fbw_corner(meta, default=170.0):
    """Per-airframe corner speed from the v0.55 '# fbw cornerSpeed=...' header; 170 m/s fallback
    for pre-v0.55 recordings (a middling fixed-wing value — the split is a regime hint, not law)."""
    for h in meta["headers"]:
        m = re.search(r"cornerSpeed=([\d.]+)", h)
        if m:
            return float(m.group(1))
    return default


def fbw_params(meta):
    """All numeric params from the '# fbw' header line as a dict ({} pre-v0.55)."""
    for h in meta["headers"]:
        if h.startswith("# fbw") and "cornerSpeed=" in h:
            return {m.group(1): float(m.group(2))
                    for m in re.finditer(r"(\w+)=([-\d.]+)", h)}
    return {}


def derived_guards(rows, fbw):
    """(min qSched, % rows nose-up AoA gate < 1) reconstructed offline from the spd/aoa columns +
    the # fbw header — no recorder columns needed, the guards are pure functions of what's already
    recorded. v0.56 formulas (relative margin/fade; density assumed sea level, so qSched is
    approximate at altitude, and the gate is approximate for pre-0.56 recordings)."""
    corner, lim = fbw.get("cornerSpeed"), fbw.get("alphaLimiter")
    if not corner or not rows:
        return None, None
    qmin = min(max(0.3, min(1.0, (r.get("spd", 0.0) / corner) ** 2)) for r in rows)
    gated = None
    if lim:
        margin, fade = min(4.0, 0.15 * lim), min(6.0, 0.25 * lim)
        ceil = lim - margin
        gated = 100.0 * sum(1 for r in rows if (ceil - r.get("aoa", 0.0)) / fade < 1.0) / len(rows)
    return qmin, gated


def model_fit(rows, corner):
    """Least-squares fit of the decompiled FBW g-command law pitchRate ~ -outP*G*9.81/V, split at
    corner speed. Returns {"hi": (G, corr, n) | None, "lo": ...}. Mod frame: pitchRate + = nose up,
    outP negative = nose up, hence the minus sign. Only rows with real stick input count."""
    def fit(rs):
        pts = [(-r.get("outP", 0.0) * 9.81 / max(r.get("spd", 0.0), 1.0), r.get("pitchRate", 0.0))
               for r in rs if abs(r.get("outP", 0.0)) > 0.05 and r.get("spd", 0.0) > 20]
        if len(pts) < 20:
            return None
        sxx = sum(x * x for x, _ in pts)
        g = sum(x * y for x, y in pts) / sxx if sxx else 0.0
        return g, corr([p[0] for p in pts], [p[1] for p in pts]), len(pts)
    return {"hi": fit([r for r in rows if r.get("spd", 0.0) >= corner]),
            "lo": fit([r for r in rows if r.get("spd", 0.0) < corner])}


def low_speed_check(rows, corner):
    """The Draken failure mode, in its measured shapes (calibrated on the four v54 low-speed FAIL
    captures vs the two clean low-speed ones): below corner speed the mod over-commands what the
    collapsed pitch rate can fly, so either (a) AoA blows through stall while azErr oscillates
    (the crash case, 184314: AoA pp 56 deg), or (b) the azErr oscillation is GROWING (compounding,
    183929) — those are DYNAMIC evidence and FAIL. A railed roll stick chasing a slammed bank
    target is only rail evidence and WARNs (v0.56 split: the v55 captures showed rail-only is
    usually a benign max-performance reversal). Returns (dynamic_ev, rail_ev) string lists."""
    lo = [r for r in rows if r.get("spd", 1e9) < corner]
    if len(lo) < 40:
        return [], []
    dyn, rail_ev = [], []
    aoas = [r.get("aoa", 0.0) for r in lo]
    aoa_pp = max(aoas) - min(aoas)
    eps = episodes([r["t"] for r in lo], [r.get("azErr", 0.0) for r in lo], 1.0, min_dur=3.0)
    if aoa_pp > 25 and eps:
        worst = max(eps, key=lambda e: e["dur"])
        dyn.append(f"AoA pp {aoa_pp:.0f} deg with azErr oscillation "
                   f"{worst['freq']:.2f} Hz x {worst['dur']:.0f}s (stall blow-through)")
    grow = [e for e in eps if e["trend"] == "GROW"]
    if grow:
        g = max(grow, key=lambda e: e["pp"])
        dyn.append(f"growing azErr oscillation ({g['freq']:.2f} Hz, pp {g['pp']:.0f} deg)")
    rail = 100.0 * sum(1 for r in lo if abs(r.get("outR", 0.0)) > 0.98) / len(lo)
    if rail > 2.0:
        rail_ev.append(f"roll railed {rail:.0f}% below corner speed (bank demand vs roll authority)")
    return dyn, rail_ev


def buzz_scan(rows, win_s=3.0, flip_thr=0.55, pp_thr=0.04):
    """v0.57 high-frequency pitch-buzz detector (the KR-67 Ifrit canard-remap limit cycle,
    ~5.3 Hz — far too small/fast for the episode detector; the v56 Ifrit files PASSed while
    buzzing 82% of the time). Slides a ~3 s window over mod-flown rows; a window is buzzing
    when the HIGH-PASSED outP (x minus a 5-sample moving mean) flips sign on >flip_thr of
    samples AND its pp exceeds pp_thr. flip_thr=0.55 separates the measured buzz (57-70%
    on the sustained Ifrit captures) from honest hard maneuvering (41-50% on the v54
    FS-12/Trainer files) — weaker buzz expressions below it are deliberately let through.
    Returns (total_buzz_s, mod_flown_s, max_pp, max_flip_frac)."""
    xs = [r.get("outP", 0.0) for r in rows]
    ts = [r["t"] for r in rows]
    if len(xs) < 30:
        return 0.0, 0.0, 0.0, 0.0
    hf = [xs[i] - sum(xs[max(0, i - 2):i + 3]) / len(xs[max(0, i - 2):i + 3]) for i in range(len(xs))]
    n = len(xs)
    total = 0.0
    max_pp = max_flip = 0.0
    spans = []
    i, step = 0, 15
    while i + 45 <= n:
        t0, t1 = ts[i], ts[i + 44]
        if t1 - t0 < win_s * 1.5:  # contiguous (no big human-row / recording gap inside)
            w = hf[i:i + 45]
            flips = sum(1 for a, b in zip(w, w[1:]) if a * b < 0) / 44.0
            pp = max(w) - min(w)
            if flips > flip_thr and pp > pp_thr:
                spans.append([t0, t1])
                max_pp = max(max_pp, pp)
                max_flip = max(max_flip, flips)
        i += step
    # merge overlapping windows, sum the merged span durations
    last_end = None
    start = None
    for s0, s1 in spans:
        if start is None:
            start, last_end = s0, s1
        elif s0 <= last_end:
            last_end = max(last_end, s1)
        else:
            total += last_end - start
            start, last_end = s0, s1
    if start is not None:
        total += last_end - start
    return total, (ts[-1] - ts[0]), max_pp, max_flip


def xcorr_lag(ts, a, b, max_lag=2.0):
    """Lag (s) at which b best matches a shifted forward: positive = b lags a."""
    if len(ts) < 20:
        return 0.0, 0.0
    dt = statistics.median(ts[i + 1] - ts[i] for i in range(len(ts) - 1))
    best, bestlag = 0.0, 0.0
    for sh in range(0, int(max_lag / dt) + 1):
        c = corr(a[:len(a) - sh] if sh else a, b[sh:])
        if abs(c) > abs(best):
            best, bestlag = c, sh * dt
    return bestlag, best


def pitch_authority(rows):
    """v0.63 — THE discriminator, added after the v62 FS-12 run where every failing capture scored
    |achieved/commanded| == 1.00 and every healthy one did too.

    The mod's own _pitchEff estimator takes abs() of both sides of the game FBW's commanded-vs-achieved
    pitch rate, so it cannot tell "the plant delivered what I asked" from "the plant delivered the
    OPPOSITE of what I asked, at equal magnitude" — which is exactly the post-stall reversal the FS-12
    limit cycle rides. Score the SIGNED ratio instead. On the v62 set this separated perfectly:
    12 healthy captures +0.88..+1.00 with 0% anti-phase frames, 4 failing ones -0.12..-1.00 with
    52-89%. Returns (median signed ratio, anti-phase fraction, n) over frames where pitch is genuinely
    commanded (same 0.05 rad/s noise gate the mod itself uses)."""
    sgn = []
    for r in rows:
        c, a = r.get("fbwTgtPR", 0.0), r.get("fbwPR", 0.0)
        if abs(c) > 0.05:
            sgn.append(max(-1.0, min(1.0, a / c)))
    if not sgn:
        return None
    s = sorted(sgn)
    return (s[len(s) // 2], sum(1 for x in sgn if x < 0) / len(sgn), len(sgn))


def convergence(rows):
    """v0.63 — does the nose actually ARRIVE? The standing requirement is off-angle < 0.5 deg within
    3 s of a settling episode, not the ~3 deg plateau the v62 captures show. A settling episode is a
    stretch of >= 2.5 s with off < 10 deg; for each we report time-to-0.5 deg and the tail median.
    Reported per episode because a single whole-file median hides one bad capture inside a good run."""
    eps, i = [], 0
    while i < len(rows):
        if rows[i]["off"] < 10.0:
            j = i
            while j < len(rows) and rows[j]["off"] < 10.0:
                j += 1
            if rows[j - 1]["t"] - rows[i]["t"] >= 2.5:
                eps.append(rows[i:j])
            i = j
        else:
            i += 1
    out = []
    for seg in eps:
        t0 = seg[0]["t"]
        dur = seg[-1]["t"] - t0
        t05 = next((s["t"] - t0 for s in seg if s["off"] < 0.5), None)
        tail = [s for s in seg if s["t"] - t0 >= min(3.0, dur * 0.5)]
        if not tail:
            continue
        to = sorted(s["off"] for s in tail)
        ta = sorted(abs(s["azErr"]) for s in tail)
        out.append((t0, dur, t05, to[len(to) // 2], ta[len(ta) // 2]))
    return out


# Below this many rows there isn't enough data for ANY discriminator below to mean something. A
# run aborted seconds after it started (run key pressed again, altitude floor, aircraft lost) can
# leave a handful of rows of pure entry-teleport transient -- and pitch_authority/model_fit don't
# know that; they'll happily compute a confident-looking PASS or FAIL from it (observed: v0.74 R15
# aborts with 1/2/8 rows produced "PASS" and a false "PITCH AUTHORITY REVERSED"). --digest has no
# such floor (it just reports what little is there), so point there instead of guessing here.
# ponytail: a flat row count, not calibrated against sample rate -- the shortest real card segment
# is a 2s micro-step (~100 rows at the recorder's ~50 Hz), so 20 leaves wide margin without needing
# to parse the recording rate. Raise/replace with a duration check if a legitimately shorter capture
# format ever shows up.
MIN_ROWS = 20

# Per-signal dead-bands analyze() scans for oscillation episodes: |signal| below `dead` is noise
# around zero, not a swing. SHARED, not private: scorecard.py held a byte-identical copy (its
# WOBBLE_SIGNALS) because this was an inline literal, and two copies of a detector threshold is two
# tools quietly answering the same question differently. The dependency runs scorecard -> here (it
# already exec_module()s this file for episodes()/crossings()), so the definition has to live on
# THIS side; importing scorecard from here would close the cycle.
WOBBLE_SIGNALS = (("bank", 3.0), ("azErr", 0.5), ("outR", 0.05), ("outP", 0.05), ("outY", 0.05),
                  ("aoa", 2.0))

# --- THE RECORDER'S PRINT QUANTUM, per column (Recording.cs:589-596) ------------------------------
# The step between two adjacent values a column can EVER hold. Not a tolerance and not a guess: it is
# the format string. `off`/`azErr`/`aoa` are "{0.00}", `bank` is "{0.0}", and every stick/rate column
# is "{0.000}" -- but a stick channel is +-1 of full deflection while a rate column is rad/s, so the
# same three decimals buy very different resolution per unit of physical motion.
#
# WHY THIS EXISTS AS A TABLE. R43 published Spearman +0.891 for "roll activity rises with q" off the
# sd of `outR` in settled tails, and R44 retracted it: in those tails outR holds 14-32 distinct codes
# with ~34% of samples exactly 0.000, so the sd being compared -- 0.0010-0.0021 -- was ONE TO TWO
# print steps (LAW-LEDGER X34, CAPTURES-DB gotcha 18). An estimator that does not know a column's
# quantum will fit the quantiser and report it with four confident decimals. Measured over the 700-ish
# settled windows of R40+R44, sd in units of this quantum: outR 1.18, outP 1.47, pitchRate 1.41,
# bank 2.49, yawRate 3.39, azErr 3.62, rollRate 4.88, outY 5.46, aoa 44.3.
PRINT_QUANTUM = {"off": 0.01, "azErr": 0.01, "elevErr": 0.01, "aoa": 0.01, "bank": 0.1,
                 "targetBank": 0.1, "outP": 0.001, "outR": 0.001, "outY": 0.001,
                 "pitchRate": 0.001, "rollRate": 0.001, "yawRate": 0.001, "rollRateF": 0.001}

# The subset of WOBBLE_SIGNALS that survives being asked a SETTLED-WINDOW question -- which is a
# different question from the one WOBBLE_SIGNALS answers and needs a different signal list. This
# module's own death-wobble scan is amplitude-gated (an outR episode must clear a 0.05 dead-band = 50
# quanta, and the FAIL rule wants pp > 1.2, i.e. rail-to-rail), so quantisation cannot reach it. A
# settled-tail oscillation estimator is the opposite regime by construction: it looks at what is left
# AFTER the transient, which on these cards is a few print steps of stick.
#   * outR is OUT and `rollRate` replaces it -- the achieved roll rate is a physical measurement,
#     4x better resolved (21 distinct codes per settled window against outR's 6), and it is the one
#     signal that moved coherently in R44's crossed-q pair.
#   * outP is OUT with no replacement: `pitchRate` measures 1.41 quanta, no better than outP's 1.47,
#     so the pitch axis has NO adequately resolved settled-window signal. It is not left uncovered --
#     `aoa` (44 quanta) is in this list and pitch_authority() answers the relay question.
#   * outY STAYS: 5.46 quanta, the best-resolved stick channel in the corpus, because these cards put
#     the command in the yaw channel (median |outY| 0.032 against |outR| 0.004).
# scorecard.wobble_scan gates each of these per-segment on PRINT_QUANTUM anyway; this list is the
# static half of the same judgement, so a signal that can never resolve is never asked.
SETTLED_SIGNALS = (("bank", 3.0), ("azErr", 0.5), ("rollRate", 0.05), ("outY", 0.05), ("aoa", 2.0))


def analyze(path):
    meta, rows = load(path)
    cfg = meta["cfg"]
    if not rows:
        print(f"{path}: no data rows")
        return
    if len(rows) < MIN_ROWS:
        dur = rows[-1]["t"] - rows[0]["t"]
        print(f"\n=== {path}")
        print(f"  UNUSABLE: only {len(rows)} sample(s) ({dur:.1f}s) -- too few to score (aborted "
              f"or truncated capture). Use --digest to see what little was recorded.")
        return
    human = [r for r in rows if r.get("engP", 0) or r.get("engR", 0) or r.get("engY", 0)]
    auto = [r for r in rows if not (r.get("engP", 0) or r.get("engR", 0) or r.get("engY", 0))]
    ts = [r["t"] for r in auto]
    col = lambda k: [r.get(k, 0.0) for r in auto]
    spd = col("spd")

    print(f"\n=== {path}")
    print(f"  {len(rows)} rows ({len(human)} human, excluded), t {rows[0]['t']:.1f}-{rows[-1]['t']:.1f}, "
          f"spd {min(spd):.0f}-{max(spd):.0f} m/s")
    if "leadT" in cfg:
        print(f"  config: {' '.join(w for w in cfg.split() if w.startswith(('law=', 'trGain', 'leadT', 'aOffP')))}")

    rail = 100.0 * sum(1 for x in col("outR") if abs(x) > 0.98) / max(1, len(auto))
    # `targetBank` (CSV column 8) IS DEAD and both numbers below used to be read off it. It is the
    # REMOVED Legacy law's bank target: ApplyEvolvedLegacy, the only fixed-wing law since v0.60, has
    # never read it and flies its own tBankE = Clamp(bankTR, +-MaxBank). scorecard.py moved
    # bankClampActivePct off it in R40 and its docstring carries the full three-regime proof that it
    # is NOT SALVAGEABLE; this is the same repair on this module's two remaining readers.
    #   * the clamp % is the DEMAND against the wall, so it reads `bankTR` -- the same quantity
    #     scorecard's bankClampActivePct reads, deliberately, so the two tools cannot disagree.
    #   * the actuation lag is bank against the target actually flown, so it reads `tBankE`.
    # Measured disagreement on the corpus (rows where the dead column reads < 0.05 deg while the live
    # one reads > 2 deg): place-390 17.6%, place-375 11.7%, oblique-6-c 11.3%, place-300 7.7%. That
    # artefact is what ledger O11's "the outer loop was commanding nothing" was reading.
    have = set(rows[0])
    tgt = "tBankE" if "tBankE" in have else None
    dem = "bankTR" if "bankTR" in have else None
    clamp = (100.0 * sum(1 for x in col(dem) if abs(x) >= 71.5) / max(1, len(auto))) if dem else None
    lag, lc = xcorr_lag(ts, col(tgt), col("bank")) if tgt else (None, None)
    print(f"  outR railed {rail:.1f}%   "
          + (f"bankTR clamped {clamp:.1f}%   " if clamp is not None else "bankTR clamped n/a   ")
          + (f"bank lags tBankE by {lag:.2f}s (corr {lc:+.2f})   " if lag is not None
             else "bank-vs-tBankE lag n/a (pre-tBankE capture)   ")
          + f"corr(azErr,bankTR) {corr(col('azErr'), col('bankTR')):+.2f}")

    corner = fbw_corner(meta)
    mf = model_fit(auto, corner)
    fmt = lambda f: f"G={f[0]:.1f} r={f[1]:+.2f} (n={f[2]})" if f else "n/a"
    neg_lo = mf["lo"] and mf["lo"][1] < -0.2
    print(f"  model-fit pitchRate~-outP*G*9.81/V (corner {corner:.0f} m/s): "
          f"high-q {fmt(mf['hi'])} | low-q {fmt(mf['lo'])}"
          + ("   << LOW-Q NEGATIVE CORR: aircraft not following pitch commands" if neg_lo else ""))

    pa = pitch_authority(auto)
    rev = False
    if pa:
        med, anti, n = pa
        rev = med < 0.0 and anti > 0.35
        print(f"  pitch authority (SIGNED fbw achieved/commanded): median {med:+.2f}, "
              f"anti-phase {anti * 100:.0f}% of {n} commanded frames"
              + ("   << REVERSED: plant pitches OPPOSITE the command" if rev else ""))

    convs = convergence(auto)
    if convs:
        bad = [c for c in convs if c[2] is None or c[2] > 3.0]
        print(f"  convergence: {len(convs)} settling episode(s), {len(bad)} fail the <0.5deg-in-3s target")
        for t0, dur, t05, moff, maz in convs:
            mark = "  ok" if (t05 is not None and t05 <= 3.0) else " MISS"
            print(f"    {mark} t{t0:7.1f} dur {dur:4.1f}s  ->0.5deg "
                  f"{('%.2fs' % t05) if t05 is not None else 'NEVER'}   tail off {moff:.2f}deg (|azErr| {maz:.2f})")

    # v0.56 verdict split: FAIL needs DYNAMIC evidence (oscillation episode / growing azErr /
    # AoA blow-through); rail-only evidence is a WARN (benign max-performance reversal unless
    # something is actually oscillating — the v55 capture lesson).
    fail, warn = [], []
    fbw = fbw_params(meta)
    stall_dyn, stall_rail = low_speed_check(auto, corner)
    if stall_dyn:
        fail.append("low-speed stall oscillation — " + "; ".join(stall_dyn + stall_rail))
    else:
        warn.extend(stall_rail)
    # v0.57 AoA-pump thresholds are LIMITER-RELATIVE: pp 20 on a 27-deg-limiter FS-12 is honest
    # hard maneuvering, the same pp on a 10-deg Trainer is a blow-through cycle.
    lim = fbw.get("alphaLimiter") or 12.5
    pump_pp, pump_pp_grow = max(10.0, 0.8 * lim), max(6.0, 0.5 * lim)
    # WHICH HEMISPHERE (v1.0.5). The one sustained roll limit cycle the corpus has actually measured
    # is below-nose (`LAW-LEDGER.md` S5: `elDn` mean off 6.92 deg, bank half-amplitude 43.3 deg, while
    # the LARGER mirror step `elUp` settles to 0.03 deg / 0.11 deg). Nothing in this tool read
    # `elevErr` before, so every episode it has ever printed was hemisphere-anonymous -- and X35's
    # retraction of "unstable at every speed" leaves hemisphere as the live discriminator. One column
    # on the episode line; no verdict keys off it, because which way that cuts is still open.
    # Sign convention VERIFIED against the card's own mirror pair rather than assumed: on
    # fixedwing-v2 R19-01, `elDn` reads elevErr mean -11.02 (min -49.98) and `elUp` +3.52 (max
    # +29.94), so NEGATIVE elevErr = marker BELOW the nose (`ChaseController.cs:1847`, asin of
    # aimDir.y). Reported as a PERCENTAGE, not a below/above label, because this module's episode
    # scan is whole-file and its windows straddle segment boundaries -- a categorical label would
    # average two hemispheres into one confident wrong word. ~50% means the episode crossed.
    elev = col("elevErr")
    def hemi(t0, t1):
        w = [e for ti, e in zip(ts, elev) if t0 <= ti <= t1]
        return 100.0 * sum(1 for e in w if e < 0) / len(w) if w else 0.0
    for name, dead in WOBBLE_SIGNALS:
        for e in episodes(ts, col(name), dead):
            print(f"  [{name:7s}] t {e['t0']:.1f}-{e['t1']:.1f} ({e['dur']:.1f}s) "
                  f"{e['freq']:.2f} Hz  pp {e['pp']:.2f}  {e['trend']}  "
                  f"below-nose {hemi(e['t0'], e['t1']):3.0f}%")
            # 0.25-2.0 Hz: covers both the v0.50 slow outer-loop cycle (0.3-0.85 Hz) and the
            # v0.51 fast lead-loop chatter (1.1-1.35 Hz) — the band was 0.3-0.9 and PASSed the latter.
            if name == "bank" and e["dur"] > 4 and 0.25 <= e["freq"] <= 2.0 and e["pp"] > 15:
                fail.append(f"sustained bank limit cycle {e['freq']:.2f} Hz for {e['dur']:.0f}s (pp {e['pp']:.0f} deg)")
            if name == "outR" and e["freq"] >= 0.8 and e["pp"] > 1.2 \
                    and (e["dur"] > 3 or e["trend"] == "GROW"):
                fail.append(f"roll-stick chatter {e['freq']:.2f} Hz rail-to-rail for {e['dur']:.0f}s ({e['trend']})")
            if name == "azErr" and e["trend"] == "GROW" and e["dur"] > 5:
                fail.append(f"growing azErr oscillation over {e['dur']:.0f}s")
            # v0.57 — the assist-off AoA pump/buck cycle (reactive gate relay: outP slams 0<->-1,
            # AoA overshoots the ceiling by 1.3-2.5x per cycle; Trainer 010051 GREW 8.8->20.4 deg).
            if name == "aoa" and ((e["trend"] == "GROW" and e["pp"] > pump_pp_grow)
                                  or (e["dur"] > 4 and e["pp"] > pump_pp)):
                fail.append(f"AoA pump cycle {e['freq']:.2f} Hz pp {e['pp']:.0f} deg for {e['dur']:.0f}s ({e['trend']})")
    # v0.63 — pitch-authority reversal. Stands alone as a FAIL: an airframe pitching opposite its own
    # FBW's commanded rate for a third of the commanded frames is departed, and no amount of outer-loop
    # tuning is valid in that regime. Caught the v62 FS-12 captures the episode scanners scored PASS
    # (e.g. the 11-row 110641, 89% anti-phase but too short to form an episode).
    if rev:
        fail.append(f"PITCH AUTHORITY REVERSED (signed fbw ratio {pa[0]:+.2f}, "
                    f"{pa[1]*100:.0f}% of commanded frames anti-phase)")
    # v0.63 — convergence target: the nose must reach <0.5 deg within 3 s of settling.
    if convs and all(c[2] is None or c[2] > 3.0 for c in convs):
        worst = max(c[3] for c in convs)
        warn.append(f"never converges to 0.5 deg (tail off up to {worst:.2f} deg across "
                    f"{len(convs)} settling episode(s))")
    # v0.57 — high-frequency pitch buzz (canard-remap limit cycle; sub-episode amplitude)
    buzz_s, mod_s, buzz_pp, buzz_flip = buzz_scan(auto)
    if buzz_s >= 3.0:
        fail.append(f"high-frequency pitch buzz {buzz_s:.0f}s of {mod_s:.0f}s mod-flown "
                    f"(hf pp {buzz_pp:.2f}, flip {buzz_flip*100:.0f}%)")
    # v0.57 — overstress vs the # fbw header limits (informational: assist-off may exceed by design)
    if auto and fbw.get("alphaLimiter"):
        amax = max(abs(x) for x in col("aoa"))
        if amax > fbw["alphaLimiter"]:
            warn.append(f"AoA peaked {amax:.1f} deg vs {fbw['alphaLimiter']:.0f} limiter")
    if auto and fbw.get("gLimit"):
        gmax = max(col("g"))
        if gmax > 1.25 * fbw["gLimit"]:
            warn.append(f"g peaked {gmax:.1f} vs {fbw['gLimit']:.0f} limit")
    if rail > 2.0:
        warn.append(f"roll stick railed {rail:.0f}% of frames (benign when azErr converges)")
    if fail:
        print("  VERDICT: FAIL — " + "; ".join(fail))
    elif warn:
        print("  VERDICT: WARN — " + "; ".join(warn))
    else:
        print("  VERDICT: PASS — no wobble signature")


# --- digest mode -------------------------------------------------------------------------------

# (column, flat-threshold, decimals) — a signal is printed only when its span exceeds the
# threshold, so steady-state rows collapse to nothing. `off` leads (the headline tracking error).
DIGEST_SIGS = [("off", 1.0, 1), ("azErr", 1.0, 1), ("elevErr", 1.0, 1),
               ("bank", 2.0, 1), ("targetBank", 2.0, 1), ("g", 0.15, 2),
               ("aoa", 0.5, 2), ("spd", 3.0, 0), ("yawWeak", 0.05, 2),
               ("outP", 0.05, 3), ("outR", 0.05, 3), ("outY", 0.05, 3),
               ("settleOn", 0.5, 0),  # v0.65 B2 gate: 0->1 when the sub-0.5deg fine-settle micro-bank engaged
               # v1.0.11: the pitch command's parts (absent in older captures -> read 0 -> never printed)
               ("pErrTerm", 0.05, 3), ("coordPull", 0.05, 3), ("ffP", 0.02, 3), ("yawAssistW", 0.1, 2)]
_LABEL = {"targetBank": "tgtBank"}


def segment(rows):
    """Collapse consecutive rows sharing a phase into one segment (single pass)."""
    segs = []
    for r in rows:
        ph = r.get("phase", "?")
        if not segs or segs[-1]["phase"] != ph:
            segs.append({"phase": ph, "rows": [r]})
        else:
            segs[-1]["rows"].append(r)
    return segs


def sig(name, vals, thr, prec):
    """`name a->b` when the signal moved (plus `[lo..hi]` if it peaked past the endpoints)."""
    lo, hi = min(vals), max(vals)
    if hi - lo < thr:
        return None
    a, b = vals[0], vals[-1]
    out = f"{_LABEL.get(name, name)} {a:.{prec}f}->{b:.{prec}f}"
    if hi - max(a, b) > thr or min(a, b) - lo > thr:
        out += f"[{lo:.{prec}f}..{hi:.{prec}f}]"
    return out


def seg_flips(segrows):
    """Stick sign-flip count per axis (same hunt/wobble signal the anomaly detectors use)."""
    out = []
    for name, lbl in (("outP", "Pflip"), ("outR", "Rflip"), ("outY", "Yflip")):
        n = len(crossings(None, [r.get(name, 0.0) for r in segrows], 0.05))
        if n > 1:
            out.append(f"{lbl}:{n}")
    return out


def load_anomalies(csv_path):
    """[(t, type, line)] from the sibling anomaly log(s), filtered to rec=<this csv>.

    Scans every mouseaim-anomalies-*.log next to the CSV instead of rebuilding one filename from
    the header's session id. That reconstruction was simply wrong -- the log is named
    mouseaim-anomalies-<version>-R<run>-<session>.log, so f"mouseaim-anomalies-{session}.log" never
    matched, the open() raised OSError, and the bare `except OSError: pass` turned it into "0
    anomalies" on every digest ever run. R18 had 11 anomalies per run and the digest showed none.
    Every anomaly line already carries rec=<csv>, so that filter is the ground truth and the
    filename does not have to be one. A directory listing is also cheap next to parsing the CSV.
    """
    d = os.path.dirname(csv_path) or "."
    base = os.path.basename(csv_path)
    try:
        names = sorted(n for n in os.listdir(d)
                       if n.startswith("mouseaim-anomalies-") and n.endswith(".log"))
    except OSError:
        return []
    out = []
    for name in names:
        try:
            with open(os.path.join(d, name)) as f:
                for line in f:
                    if f"rec={base}" not in line:
                        continue
                    mt = re.search(r"\bt=([\d.]+)", line)
                    mty = re.search(r"\[anomaly[^\]]*\]\s+(\S+)", line)
                    if mt:
                        out.append((float(mt.group(1)), mty.group(1) if mty else "anomaly", line.strip()))
        except OSError:
            continue
    return sorted(out)


def digest(path):
    meta, rows = load(path)
    if not rows:
        print(f"{path}: no data rows")
        return
    segs = segment(rows)
    anoms = load_anomalies(path)
    fbw = fbw_params(meta)
    t0, tN = rows[0]["t"], rows[-1]["t"]
    events = sorted([(t, f"# cfg {txt}") for t, txt in meta["cfg_marks"]]
                    + [(t, f"! [anomaly] {typ}") for t, typ, _ in anoms])

    print(f"\n=== {path}")
    for h in meta["headers"]:
        print(h)
    if meta["cfg"]:
        print(f"# config {meta['cfg']}")
    print(f"timeline: {len(segs)} segments, t {t0:.1f}-{tN:.1f} ({tN - t0:.1f}s)")

    ei = 0
    for k, seg in enumerate(segs):
        s = seg["rows"][0]["t"]
        e = segs[k + 1]["rows"][0]["t"] if k + 1 < len(segs) else tN
        parts = [p for p in (sig(n, [r.get(n, 0.0) for r in seg["rows"]], thr, prec)
                             for n, thr, prec in DIGEST_SIGS) if p]
        line = f"  {s:6.1f}-{e:6.1f} {seg['phase']:5s} {e - s:4.1f}s  " + "  ".join(parts)
        flips = seg_flips(seg["rows"])
        if flips:
            line += "   " + " ".join(flips)
        # v0.56 guard attribution (derived, see derived_guards): flag segments where the low-q
        # schedule or the AoA gate was plausibly shaping the pitch command.
        qmin, gated = derived_guards(seg["rows"], fbw)
        if qmin is not None and qmin < 0.95:
            line += f"   sched min {qmin:.2f}"
        if gated:
            line += f"   pitch gated {gated:.0f}%"
        print(line)
        while ei < len(events) and events[ei][0] < e:
            print(f"        @{events[ei][0]:.1f} {events[ei][1]}")
            ei += 1
    for t, txt in events[ei:]:
        print(f"        @{t:.1f} {txt}")

    rate = len(rows) / (tN - t0) if tN > t0 else 0.0
    print(f"footer: {tN - t0:.1f}s, {len(rows)} samples (~{rate:.0f} Hz), "
          f"{len(segs)} segments, {len(anoms)} anomalies")


# Past this many CSVs --digest prints digest_brief() instead: ~30 lines x 300 captures is 9000 lines
# of mostly steady state, which is the same unreadability the digest exists to fix, one level up.
DETAIL_FILE_LIMIT = 10


def digest_brief(path):
    """One line per capture — the digest's own footer, without the timeline. Enough to spot the odd
    one out in a batch (a short run, a missing anomaly-free run, a wrong sample rate); re-run
    --digest on just that file, or with --verbose, for the timeline."""
    _meta, rows = load(path)
    if not rows:
        print(f"  {os.path.basename(path):<58} no data rows")
        return
    t0, tN = rows[0]["t"], rows[-1]["t"]
    rate = len(rows) / (tN - t0) if tN > t0 else 0.0
    print(f"  {os.path.basename(path):<58} {tN - t0:6.1f}s {len(rows):6d} rows (~{rate:2.0f} Hz) "
          f"{len(segment(rows)):3d} seg {len(load_anomalies(path)):3d} anom")


def selftest():
    rows = [{"t": i * 0.2, "phase": "HOLD", "off": 0.1, "outR": 0.0} for i in range(10)]
    rows += [{"t": 2.0 + i * 0.2, "phase": "TURN", "off": i * 3.0,
              "outR": (0.5 if i % 2 else -0.5)} for i in range(10)]
    segs = segment(rows)
    assert len(segs) == 2, len(segs)
    assert [s["phase"] for s in segs] == ["HOLD", "TURN"], segs
    # 10 rows alternating sign => 9 sign flips (all magnitudes clear the 0.05 dead band)
    assert len(crossings(None, [r["outR"] for r in segs[1]["rows"]], 0.05)) == 9
    # durations telescope to the capture length; flat HOLD off is dropped, rising TURN off kept
    d0 = segs[1]["rows"][0]["t"] - segs[0]["rows"][0]["t"]
    assert abs(d0 - 2.0) < 1e-9, d0
    assert sig("off", [r["off"] for r in segs[0]["rows"]], 1.0, 1) is None
    assert sig("off", [r["off"] for r in segs[1]["rows"]], 1.0, 1) == "off 0.0->27.0"

    # v0.55 model fit: synthetic high-q rows exactly following the g-command law at G=9, V=400
    rows = [{"t": i * 0.05, "outP": math.sin(i * 0.3) * 0.6, "spd": 400.0} for i in range(200)]
    for r in rows:
        r["pitchRate"] = -r["outP"] * 9.0 * 9.81 / r["spd"]
    mf = model_fit(rows, 170.0)
    assert mf["hi"] and abs(mf["hi"][0] - 9.0) < 0.1 and mf["hi"][1] > 0.99, mf
    assert mf["lo"] is None, mf  # no low-q rows in this capture

    # stall detector: 60 m/s with AoA swinging +-20 deg and azErr alternating at ~0.25 Hz
    # must produce DYNAMIC stall-blow-through evidence (a FAIL)...
    rows = [{"t": i * 0.1, "spd": 60.0,
             "aoa": 20.0 * math.sin(i * 0.1 * 2 * math.pi * 0.25),
             "azErr": 8.0 * math.sin(i * 0.1 * 2 * math.pi * 0.25)} for i in range(300)]
    dyn, _ = low_speed_check(rows, 170.0)
    assert dyn and any("stall blow-through" in e for e in dyn), dyn
    # ...a low-speed roll-rail with NO oscillation is rail-only evidence (v0.56: WARN, not FAIL)...
    rows = [{"t": i * 0.1, "spd": 90.0, "aoa": 5.0, "azErr": 0.1, "outR": 1.0} for i in range(300)]
    dyn, rail_ev = low_speed_check(rows, 170.0)
    assert dyn == [] and rail_ev and "roll railed" in rail_ev[0], (dyn, rail_ev)
    # ...and a calm low-speed cruise must NOT trip anything.
    rows = [{"t": i * 0.1, "spd": 60.0, "aoa": 3.0, "azErr": 0.1, "outR": 0.1} for i in range(300)]
    assert low_speed_check(rows, 170.0) == ([], [])

    # v0.56 derived guards: Trainer params (corner 130, limiter 10 => margin 1.5, fade 2.5,
    # ceiling 8.5). 80 m/s => qRatio (80/130)^2 = 0.379; aoa 9 is inside the fade band (gated),
    # aoa 3 is not (the v0.55 fixed 4/6 margins would have gated it — the Trainer bug).
    fbw = {"cornerSpeed": 130.0, "alphaLimiter": 10.0}
    qmin, gated = derived_guards([{"spd": 80.0, "aoa": 9.0}, {"spd": 130.0, "aoa": 3.0}], fbw)
    assert abs(qmin - (80.0 / 130.0) ** 2) < 1e-6, qmin
    assert abs(gated - 50.0) < 1e-6, gated
    assert derived_guards([{"spd": 80.0}], {}) == (None, None)

    # v0.57 buzz detector: 5 Hz square dither at pp 0.06 riding a slow ramp, 15 Hz sampling
    # (the Ifrit signature: sign-flips nearly every 1-2 samples after high-passing) => detected...
    rows = [{"t": i / 15.0, "outP": 0.2 * math.sin(i * 0.05) + 0.03 * (1 if (i * 5.0 / 15.0) % 1 < 0.5 else -1)}
            for i in range(300)]
    total, mod_s, pp, flip = buzz_scan(rows)
    assert total > 10.0 and pp > 0.04 and flip > 0.40, (total, pp, flip)
    # ...while the same slow ramp WITHOUT the dither stays clean (smooth maneuvering != buzz)
    rows = [{"t": i / 15.0, "outP": 0.5 * math.sin(i * 0.05)} for i in range(300)]
    assert buzz_scan(rows)[0] == 0.0
    # gap tolerance: windows spanning a recording gap are skipped, not misread
    rows = [{"t": (i if i < 100 else i + 200) / 15.0, "outP": 0.03 * (1 if i % 2 else -1)} for i in range(200)]
    total, _, _, _ = buzz_scan(rows)
    assert total > 0.0  # buzz on both sides of the gap still found

    # v0.71/defect-2 regression: a test-card capture's segTag column used to make load() drop EVERY
    # row -- float(r["segTag"]) raised on literally every row, since segTag wasn't in the old
    # ("phase","controlLaw") tuple, so --digest and the default score both printed "no data rows"
    # for every card capture. Write a REAL tiny CSV (the bug is in how load() reads a file end to
    # end, not just in the dict comprehension in isolation) and confirm both rows now survive.
    import tempfile, io, contextlib
    fd, tmp_path = tempfile.mkstemp(suffix=".csv")
    try:
        with os.fdopen(fd, "w", newline="") as f:
            f.write("# mouseaim recording v0.71.0 run=R1 rec=1 session=test\n"
                    "t,off,segTag\n"
                    "0.0,1.5,arm\n"
                    "0.1,1.2,az10\n")
        _, rows = load(tmp_path)
        assert len(rows) == 2, rows                                  # neither row silently dropped
        assert rows[0]["segTag"] == "arm" and rows[1]["segTag"] == "az10", rows
        assert isinstance(rows[0]["off"], float) and rows[0]["off"] == 1.5, rows
    finally:
        os.remove(tmp_path)

    # A row that's genuinely corrupt (non-numeric value in a REAL numeric column) is still dropped
    # -- that part was never wrong -- but must now be COUNTED and warned about, not silently eaten.
    fd2, tmp_path2 = tempfile.mkstemp(suffix=".csv")
    try:
        with os.fdopen(fd2, "w", newline="") as f:
            f.write("t,off,segTag\n0.0,1.5,arm\n0.1,notanumber,az10\n0.2,1.1,az10\n")
        buf = io.StringIO()
        with contextlib.redirect_stderr(buf):
            _, rows2 = load(tmp_path2)
        assert len(rows2) == 2, rows2                    # the one bad row dropped, the other two kept
        assert "WARNING" in buf.getvalue() and "1/3" in buf.getvalue(), buf.getvalue()
    finally:
        os.remove(tmp_path2)

    # The anomaly sidecar is found by SCANNING, not by rebuilding its name from session= (which was
    # wrong for every real capture -- see load_anomalies). Lay out a directory the way the mod
    # actually writes one: the log name carries version+run BEFORE the session id, and holds a line
    # for a different recording that must not leak into this one's digest.
    tmpd = tempfile.mkdtemp()
    try:
        csvp = os.path.join(tmpd, "mouseaim-rec-v0.9.0-R7-02-fixedwing-v2-20260101-120500.csv")
        with open(csvp, "w", newline="") as f:
            f.write("# mouseaim recording v0.9.0 run=R7 rec=2 session=20260101-120000\n"
                    "t,off,segTag\n0.0,1.5,arm\n")
        with open(os.path.join(tmpd, "mouseaim-anomalies-v0.9.0-R7-20260101-120000.log"), "w") as f:
            f.write(f"[anomaly] overshoot t=12.5 rec={os.path.basename(csvp)} detail\n"
                    "[anomaly] over-roll t=99.0 rec=some-other-run.csv detail\n")
        got = load_anomalies(csvp)
        assert len(got) == 1, got                        # the other recording's line stayed out
        assert got[0][0] == 12.5 and got[0][1] == "overshoot", got

        # digest_brief: the >10-capture substitute for a ~30-line timeline. ONE line, and it must
        # still carry the numbers a batch is scanned for (duration/rows/segments/anomalies) --
        # a roll-up that drops the anomaly count would hide the one file worth opening.
        buf2 = io.StringIO()
        with contextlib.redirect_stdout(buf2):
            digest_brief(csvp)
        line = buf2.getvalue().rstrip("\n")
        assert line.count("\n") == 0, line
        assert "1 rows" in line and "1 seg" in line and "1 anom" in line, line
    finally:
        import shutil; shutil.rmtree(tmpd)

    # v0.74 R15 regression: a run aborted seconds in leaves a handful of rows of pure entry-
    # teleport transient (observed: spd 250->669, aoa swinging to -84 deg, all inside 8 rows / 0.4s).
    # analyze() used to compute a confident PASS/FAIL straight off that garbage; it must now refuse.
    fd3, tmp_path3 = tempfile.mkstemp(suffix=".csv")
    try:
        with os.fdopen(fd3, "w", newline="") as f:
            f.write("t,off,fbwTgtPR,fbwPR\n"
                    + "".join(f"{i * 0.067:.3f},1.0,0.2,-0.2\n" for i in range(8)))  # 8 rows: < MIN_ROWS
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf):
            analyze(tmp_path3)
        out = buf.getvalue()
        assert "UNUSABLE" in out and "8 sample" in out, out
        assert "VERDICT" not in out, out                  # no PASS/FAIL computed from 8 rows
    finally:
        os.remove(tmp_path3)

    print("selftest OK")


if __name__ == "__main__":
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    verbose = "--verbose" in args
    args = [a for a in args if a != "--verbose"]
    if args[0] == "--selftest":
        selftest()
    elif args[0] == "--digest":
        paths = args[1:]
        if verbose or len(paths) <= DETAIL_FILE_LIMIT:
            for p in paths:
                digest(p)
        else:
            print(f"{len(paths)} captures (over DETAIL_FILE_LIMIT={DETAIL_FILE_LIMIT}) -- one line "
                  f"each; re-run with --verbose, or on a subset, for the full timelines.")
            for p in paths:
                digest_brief(p)
    else:
        for p in args:
            analyze(p)
