#!/usr/bin/env python3
"""Stalled time: how long the nose sits off a STILL marker without closing on it. No verdict.

    python debugtests/stall.py --csv <rec.csv> ...        # hand recordings (or any capture CSV)
    python debugtests/stall.py R98 --card e15-coord-lift-28   # A v B per airframe and leg, UP and DOWN apart
    python debugtests/stall.py R98 --card ... --park      # + median state of the parked rows per airframe
    python debugtests/stall.py --selftest

WHY: clauses.py scores tail error and stick crossings, so an aircraft parked 10 deg above the marker
with push and coordinating pull cancelling (R100, "anemic") had no number of its own.

DEFINITIONS (every threshold is a constant below; time is weighted by real row timestamps)
  marker motion  `aimRate` is the AZIMUTH rate only, so a purely vertical mouse move reads 0 in it. Here the
      marker direction in the body frame, rebuilt from off + phi, is carried forward STILL_WIN_S by the logged
      pitchRate/yawRate/rollRate as if world-fixed; the angle to where it really is, over the time, is the
      marker's own total speed. Card legs with a fixed marker read < 1 deg/s, a moving mouse 5-50.
  eligible       off > OFF_DEG, a full LOOK_S of rows ahead in the same unbroken stretch, and the marker
      still (< STILL_DPS) at every row of that second. A stretch ends at a segment change, a time gap, or a
      position jump, so the last second of each stretch is never eligible.
  stalled        an eligible row whose off drops by less than CLOSE_DEG over the next LOOK_S. `late` is the part
      more than LATE_S after the leg began, i.e. parked rather than still rolling in.
  leg            a card segment; in a recording without segments, one marker-still stretch that starts at
      off > OFF_DEG. UP/DOWN from the obU*/obD* tag, else the sign of elevErr at the leg's start (LAT when
      |elevErr| < LAT_FRAC x off).
  T2/ach         (time from leg start to the first off < DONE_DEG) / achievable time. A leg that never gets
      there counts its whole length, a LOWER BOUND, and is counted under `open`.
      achievable = min( |phi|/P + (off0-DONE_DEG)/Wpull , (180-|phi|)/P + (off0-DONE_DEG)/Wpush )
        q     = V^2 rho / (Vc^2 1.225), clamped 0.3..1         (the mod's own _rpsRefNow schedule)
        Wpull = min(maxPitchAngularVel, gLimitPositive g q / max(V, 0.75 Vc))
        Wpush = min(Wpull, (1 + PUSH_G) g / V)                 (nose-down turn at -PUSH_G load factor)
        P     = maxRollAngularVel
      V, rho, phi, off are the leg's first still row, the rest are the sidecar's probed FBW values.
      No spool-up and no roll acceleration: a floor, so compare ratios, do not read 1.0 as attainable.
      The `g` column is |acceleration|/9.81, not load factor, and is not used.
  oscillation    bank zigzag: alternating swings of >= OSC_A_DEG peak to peak, each half-period inside
      0.3-2 Hz, at least 3 in a row and lasting >= OSC_B_S. Reported as seconds and median swing.
      Bank is UNFOLDED first: the column is asin(right.y), so a clean roll to 120 deg and back reads
      60-90-60 and used to score as rocking.
  FEEL table (--card runs): every leg, also those whose marker never holds still, which the still-marker
      metrics above skip. Per leg flown: rocking seconds unfolded (and as the raw column reads), seconds
      past 90 deg of bank, largest bank while off < OFF_DEG, rebound = largest off in the 5 s after the
      first < DONE_DEG, off median / p90, lowest signed load factor and seconds below 0 g, height lost.
"""
import argparse, bisect, csv, json, math, os, sqlite3, statistics as st, sys

import clauses as cl

OFF_DEG, CLOSE_DEG, LOOK_S, DONE_DEG = 6.0, 2.0, 1.0, 2.0
STILL_DPS, STILL_WIN_S = 2.0, 0.25
LATE_S = 1.5
LAT_FRAC = 0.3
PUSH_G = 1.0        # an ASSUMPTION, not a probe: how much negative load factor a push may use
OSC_A_DEG = 5.0     # maintainer's to set: smallest bank swing (peak to peak) that is felt
OSC_B_S = 2.0       # maintainer's to set: shortest rocking that is felt
OSC_HZ = (0.3, 2.0)
SWING_DEG, SWING_SKIP_S = 15.0, 4.0   # wallow(): reversals this big at ANY period, once the leg's roll-in is over
G = 9.81

NEED = "segTag,tSeg,t,off,phi,elevErr,azErr,bank,pitchRate,yawRate,rollRate,spd,airDensity,posX,posY,posZ".split(",")
FEEL = "velX,velY,velZ,alt".split(",")
PARK = "tBankE,pErrTerm,coordPull,outP,outR,outY".split(",")
SIDED = {"bank", "tBankE", "phi", "azErr", "outR", "outY"}   # mirrored so + is toward the marker's side
PROBES = "fbwCornerSpeed,gLimitPositive,maxPitchAngularVel,maxRollAngularVel".split(",")


def stretches(r):
    """Split one segment's rows where time or position jumps."""
    if len(r) < 3: return []
    med = st.median(b["t"] - a["t"] for a, b in zip(r, r[1:]))
    out, cur = [], [r[0]]
    for a, b in zip(r, r[1:]):
        dt = b["t"] - a["t"]
        jump = math.dist([a[k] for k in ("posX", "posY", "posZ")], [b[k] for k in ("posX", "posY", "posZ")])
        if dt <= 0 or dt > max(0.2, 3 * med) or jump > 2 * max(a["spd"], b["spd"]) * dt + 10:
            out.append(cur); cur = []
        cur.append(b)
    return [s for s in out + [cur] if len(s) >= 3]


def body(x):
    o, p = math.radians(x["off"]), math.radians(x["phi"])
    return math.sin(o) * math.sin(p), math.sin(o) * math.cos(p), math.cos(o)


def marker_speed(s):
    """deg/s of the marker's own motion over the STILL_WIN_S after each row (tail rows repeat the last)."""
    U, out = [body(x) for x in s], []
    for i in range(len(s)):
        v, j = U[i], i
        while j + 1 < len(s) and s[j]["t"] - s[i]["t"] < STILL_WIN_S - 1e-6:
            a, b = s[j], s[j + 1]; d = (b["t"] - a["t"]) / 2
            p, y, q = (d * (a[k] + b[k]) for k in ("pitchRate", "yawRate", "rollRate"))
            v = (v[0] - y * v[2] - q * v[1], v[1] + q * v[0] - p * v[2], v[2] + p * v[1] + y * v[0])
            j += 1
        T = s[j]["t"] - s[i]["t"]
        if T < STILL_WIN_S - 1e-6: out.append(out[-1] if out else math.inf); continue
        cross = math.hypot(v[1] * U[j][2] - v[2] * U[j][1], v[2] * U[j][0] - v[0] * U[j][2], v[0] * U[j][1] - v[1] * U[j][0])
        out.append(math.degrees(math.atan2(cross, sum(a * b for a, b in zip(v, U[j])))) / T)
    return out


def role(tag, x):
    if tag.startswith("obU"): return "UP"
    if tag.startswith("obD"): return "DOWN"
    if abs(x["elevErr"]) < LAT_FRAC * x["off"]: return "LAT"
    return "UP" if x["elevErr"] > 0 else "DOWN"


def achievable(x, pr):
    if not pr or not all(pr.get(k) for k in PROBES) or not x["spd"]: return math.nan
    vc, gl, wp, P = (pr[k] for k in PROBES); V = x["spd"]
    q = min(1.0, max(0.3, V * V * (x["airDensity"] or 1.225) / (vc * vc * 1.225)))
    pull = min(wp, gl * G * q / max(V, 0.75 * vc)); push = min(pull, (1 + PUSH_G) * G / V)
    arc, ph = math.radians(max(0.0, x["off"] - DONE_DEG)), math.radians(abs(x["phi"]))
    return min(ph / P + arc / pull, (math.pi - ph) / P + arc / push)


def unfold(s):
    """Continuous bank (deg) from the asin(right.y) column. The column peaks at 90 - |nose pitch|, not at 90, so picking
    b or 180-b row by row misses the crossing whenever the nose is up or down. rollRate carries the estimate over the
    top instead; below 55 deg, where the two readings are far apart, the nearer one pulls it back (0.3 s, no drift).
    Both are + for right wing down (R62-R105, every airframe). Never infer the sign per leg: past 90 deg it reads inverted.
    A leg can also start past 90, so both starts are tried and the one the readings disagree with least is kept."""
    def run(b0):
        out, miss = [b0], 0.0
        for a, b in zip(s, s[1:]):
            dt = b["t"] - a["t"]
            want = out[-1] + math.degrees((a["rollRate"] + b["rollRate"]) / 2) * dt
            near = min((q + 360 * round((want - q) / 360) for q in (b["bank"], 180 - b["bank"])), key=lambda q: abs(q - want))
            pull = dt / (0.3 + dt) * (near - want) if abs(b["bank"]) < 55 else 0.0
            out.append(want + pull); miss += abs(pull)
        return miss, out
    b = s[0]["bank"]
    return min(run(b), run(180 - b if b >= 0 else -180 - b), key=lambda r: r[0])[1]


def load_factor(s, bank):
    """Signed lift / weight per row: path acceleration + gravity, along the body-up the unfolded bank gives.
    Uses the velocity frame, so it is off by cos(AoA) and a little sideslip; [] without velocity columns."""
    if any(x.get("velX") is None for x in s): return []
    out = []
    for i in range(len(s)):
        a, b = s[max(0, i - 2)], s[min(len(s) - 1, i + 2)]; dt = b["t"] - a["t"]
        acc = [(b[k] - a[k]) / dt for k in ("velX", "velY", "velZ")]; acc[1] += G
        v = [s[i][k] for k in ("velX", "velY", "velZ")]; V = math.hypot(*v) or 1.0; f = [k / V for k in v]
        h = math.hypot(f[0], f[2]) or 1e-6; rh = (f[2] / h, 0.0, -f[0] / h)
        up = (f[1] * rh[2], f[2] * rh[0] - f[0] * rh[2], -f[1] * rh[0]); q = math.radians(bank[i])
        out.append(sum(c * (math.cos(q) * u + math.sin(q) * r) for c, u, r in zip(acc, up, rh)) / G)
    return out


def feel(r):
    """What a pilot would notice on ANY leg, moving marker or not."""
    m = dict(osc=0.0, fold=0.0, wal=0, over=0.0, fine=0.0, reb=math.nan, nmin=math.nan, neg=0.0, drop=0.0)
    off, t0, hi = sorted(x["off"] for x in r), None, 0.0
    m["off"], m["p90"] = off[len(off) // 2], off[int(0.9 * len(off))]
    for s in stretches(r):
        u = unfold(s); n = load_factor(s, u); dt = [b["t"] - a["t"] for a, b in zip(s, s[1:])] + [0.0]
        m["wal"] += wallow(s, u)
        m["osc"] += sum(e[0] for e in oscillation(s, u)); m["fold"] += sum(e[0] for e in oscillation(s, [x["bank"] for x in s]))
        for x, b, d in zip(s, u, dt):
            b = abs((b + 180) % 360 - 180)
            m["over"] += d * (b > 90)
            if x["off"] < OFF_DEG: m["fine"] = max(m["fine"], b)
            if t0 is None and x["off"] < DONE_DEG: t0 = x["t"]
            if t0 is not None and x["t"] <= t0 + 5: hi = max(hi, x["off"])
        if n: m["nmin"] = min(n + ([m["nmin"]] if m["nmin"] == m["nmin"] else [])); m["neg"] += sum(d for d, k in zip(dt, n) if k < 0)
        if s[0].get("alt") is not None: m["drop"] += s[0]["alt"] - s[-1]["alt"]
    if t0 is not None: m["reb"] = hi
    return m


def wallow(s, b):
    """Bank swings of SWING_DEG or more after the roll-in, less the first (a roll-out is not a wallow). oscillation() drops
    any half-cycle over 1.7 s, and R104's CAS1 and COIN drift legs swung slower than that."""
    b = [v for x, v in zip(s, b) if x["t"] - s[0]["t"] > SWING_SKIP_S]
    if not b: return 0
    hi = lo = b[0]; d = n = 0
    for v in b:
        if d >= 0:
            hi = max(hi, v)
            if hi - v >= SWING_DEG: n += 1; d = -1; lo = v
        if d <= 0:
            lo = min(lo, v)
            if v - lo >= SWING_DEG: n += 1; d = 1; hi = v
    return max(0, n - 1)


def oscillation(s, b=None):
    """[(seconds, median swing deg)] episodes of bank rocking in one stretch."""
    b = b or unfold(s)
    ext, hi, lo, d = [], 0, 0, 0                  # zigzag extrema (index), the threshold is the swing
    for i, v in enumerate(b):
        if d >= 0 and v > b[hi]: hi = i
        if d <= 0 and v < b[lo]: lo = i
        if d >= 0 and b[hi] - v >= OSC_A_DEG: ext.append(hi); d, lo = -1, i
        elif d <= 0 and v - b[lo] >= OSC_A_DEG: ext.append(lo); d, hi = 1, i
    out, run = [], []
    def close():
        if len(run) >= 3 and s[run[-1][1]]["t"] - s[run[0][0]]["t"] >= OSC_B_S:
            out.append((s[run[-1][1]]["t"] - s[run[0][0]]["t"], st.median(abs(b[k] - b[j]) for j, k in run)))
        run.clear()
    for j, k in zip(ext, ext[1:]):
        if 0.5 / OSC_HZ[1] <= s[k]["t"] - s[j]["t"] <= 0.5 / OSC_HZ[0]: run.append((j, k))
        else: close()
    close()
    return out


def score_leg(tag, r, pr=None):
    """One card segment (or one hand-flown marker-still stretch) -> metrics + its parked rows."""
    m = dict(role=None, el=0.0, stall=0.0, late=0.0, T2=math.nan, open=0, ach=math.nan, osc=[], park=[], dur=r[-1]["t"] - r[0]["t"])
    start = None
    for s in stretches(r):
        m["osc"] += oscillation(s)
        T, sp = [x["t"] for x in s], marker_speed(s)
        bad = [i for i, v in enumerate(sp) if v >= STILL_DPS]
        for i, x in enumerate(s):
            if sp[i] >= STILL_DPS: continue
            if start is None:
                start = x; m["role"] = role(tag, x); side = 1 if x["azErr"] >= 0 else -1
            if m["T2"] != m["T2"] and x["off"] < DONE_DEG: m["T2"] = x["t"] - start["t"]
            k = bisect.bisect_left(T, x["t"] + LOOK_S - 1e-6)
            if k >= len(s) or x["off"] <= OFF_DEG: continue
            b = bisect.bisect_left(bad, i)
            if b < len(bad) and bad[b] <= k: continue
            a, c = s[k - 1], s[k]; f = (x["t"] + LOOK_S - a["t"]) / (c["t"] - a["t"])
            drop = x["off"] - (a["off"] + f * (c["off"] - a["off"]))
            dt = s[i + 1]["t"] - x["t"]
            m["el"] += dt
            if drop >= CLOSE_DEG: continue
            m["stall"] += dt
            if x["t"] - start["t"] < LATE_S: continue
            m["late"] += dt
            m["park"].append(dict({q: (v * side if q in SIDED and v is not None else v) for q, v in x.items()}, close=drop))
    if start is None: return None
    m["off0"], m["ach"] = start["off"], achievable(start, pr)
    if m["T2"] != m["T2"]: m["open"], m["T2"] = 1, r[-1]["t"] - start["t"]
    m["ratio"] = m["T2"] / m["ach"] if m["ach"] else math.nan
    return m


def hand_legs(r):
    """A recording with no segments: marker-still stretches of >= LOOK_S that begin off > OFF_DEG."""
    out = []
    for s in stretches(r):
        cur = []
        for x, v in list(zip(s, marker_speed(s))) + [(None, math.inf)]:
            if v < STILL_DPS: cur.append(x); continue
            while cur and cur[0]["off"] <= OFF_DEG: cur.pop(0)
            if len(cur) > 3 and cur[-1]["t"] - cur[0]["t"] >= LOOK_S: out.append(("", cur))
            cur = []
    return out


def read_csv(path):
    with open(path, encoding="utf-8-sig") as f: rows = list(csv.DictReader(l for l in f if not l.startswith("#")))
    miss = [k for k in NEED if rows and k not in rows[0]]
    if not rows or miss: raise SystemExit(f"{path}: {'no rows' if not rows else 'missing ' + ','.join(miss)}")
    out = []
    for x in rows:
        try: out.append({k: (x[k] or "" if k == "segTag" else float(x[k])) for k in NEED if k != "tSeg"}
                        | {k: float(x[k]) if x.get(k) else None for k in PARK})
        except (TypeError, ValueError): pass       # a torn last line
    try:
        with open(path[:-4] + ".airframe.json", encoding="utf-8-sig") as f: pr = json.load(f)
    except OSError: pr = {}
    return out, pr


med = lambda v: st.median(v) if v else math.nan
def sec(ms, k): return sum(m[k] for m in ms)


def line(ms):
    el, sl = sec(ms, "el"), sec(ms, "stall"); o = [e for m in ms for e in m["osc"]]
    return (f"legs {len(ms):3d}  eligible {el:6.1f}s  stalled {sl:6.1f}s ({100 * sl / el if el else 0:3.0f}%)  late {sec(ms, 'late'):5.1f}s"
            f"  T2/ach {med([m['ratio'] for m in ms if m['ratio'] == m['ratio']]):5.1f} (open {sec(ms, 'open')})"
            f"  osc {sum(e[0] for e in o):5.1f}s swing {med([e[1] for e in o]) if o else 0:4.1f}deg")


def park_line(ms):
    P = [x for m in ms for x in m["park"]]
    if not P: return "no parked rows"
    s = f"n {len(P):5d} "
    for k in ["off", "close", "bank", "tBankE", "phi", "azErr", "elevErr"] + PARK[1:]:
        v = [x[k] for x in P if x.get(k) is not None]
        s += f" {k} " + (f"{med(v):+.2f}" if v else "--")
    return s


def report_csv(paths, park):
    for p in paths:
        r, pr = read_csv(p)
        if any(x["segTag"] for x in r):
            segs = {}
            for x in r: segs.setdefault(x["segTag"], []).append(x)
            legs = [(t, s) for t, s in segs.items() if t != "arm"]
        else: legs = hand_legs(r)
        ms = [m for m in (score_leg(t, s, pr) for t, s in legs) if m]
        # rocking is counted over the whole recording, not only while the marker is still
        o = [e for s in stretches(r) for e in oscillation(s)]
        print(f"=== {os.path.basename(p)}  {pr.get('jsonKey', '?')}  {r[-1]['t'] - r[0]['t']:.1f}s"
              f"  whole-recording osc {sum(e[0] for e in o):.1f}s swing {med([e[1] for e in o]) if o else 0:.1f}deg")
        for ro in ("ALL", "UP", "DOWN", "LAT"):
            g = [m for m in ms if ro in ("ALL", m["role"])]
            if g: print(f"  {ro:4s} {line(g)}" + (f"\n       parked: {park_line(g)}" if park else ""))


def load(cx, run, card):
    """clauses.load's own capture filter, with our columns and per-leg function swapped in."""
    have = {r[1] for r in cx.execute("PRAGMA table_info(rows)")}
    cols = NEED + [k for k in PARK + FEEL if k in have]
    keep = cl.COLS, cl.leg_metrics
    cl.COLS, cl.leg_metrics = cols, lambda r, sm: [dict(zip(cols, x)) for x in r]
    try: L, M, dropped = cl.load(cx, run, card)
    finally: cl.COLS, cl.leg_metrics = keep
    probes = {r[0]: dict(zip(PROBES, r[1:])) for r in cx.execute(
        f"SELECT airframe, {','.join('sc_' + k for k in PROBES)} FROM captures WHERE run_tag = ? GROUP BY airframe", (run,))}
    out, F = {}, {}
    for (af, arm, tag), reps in M.items():
        for _, r in reps:
            r = [x for x in r if all(x[k] is not None for k in NEED)]
            if len(r) >= 10: F.setdefault((af, arm, tag), []).append(feel(r))
            m = score_leg(tag, r, probes.get(af)) if len(r) >= 10 else None
            if m: out.setdefault((af, arm, tag), []).append(m)
    return [l[0] for l in L], out, F, dropped


def report_run(cx, run, card, park):
    cards = [r[0] for r in cx.execute("SELECT DISTINCT card FROM captures WHERE run_tag = ?", (run,))]
    if card is None and len(cards) > 1: raise SystemExit(f"{run} flew {len(cards)} cards; pick one with --card: {', '.join(map(str, cards))}")
    tags, M, F, dropped = load(cx, run, card)
    if not F: raise SystemExit(f"{run}: no scored captures")
    keys, arms = sorted({k[0] for k in F}), sorted({k[1] for k in F})
    print(f"=== {run} {card or cards[0]}  arms {arms}  seconds are per leg flown, replicate 1 excluded"
          + ("\ndropped: " + ", ".join(f"rec {r} {a} {w}" for r, a, w in dropped) if dropped else ""))
    row = lambda ms: (f"{sec(ms, 'el') / len(ms):5.2f} {sec(ms, 'stall') / len(ms):5.2f} {100 * sec(ms, 'stall') / (sec(ms, 'el') or 1):4.0f}% {sec(ms, 'late') / len(ms):5.2f}"
                      f" {med([m['T2'] for m in ms]):5.2f} {med([m['ratio'] for m in ms if m['ratio'] == m['ratio']]):5.1f} {sec(ms, 'open'):2d}/{len(ms):<2d}"
                      f" {sum(e[0] for m in ms for e in m['osc']) / len(ms):5.2f} {med([e[1] for m in ms for e in m['osc']] or [0]):4.1f}") if ms else "-" * 52
    for ro in ("UP", "DOWN", "LAT"):
        legs = [t for t in tags if any(m["role"] == ro for af in keys for a in arms for m in M.get((af, a, t), []))]
        if not legs: continue
        print(f"\n{ro:4s} {'':28s}" + "".join(f" | {'AB'[a]}: elig stall  shr  late    T2 T2/ac open   osc  swg" for a in arms))
        get = lambda af, a, t: [m for m in M.get((af, a, t), []) if m["role"] == ro]
        for af in keys:
            for t in legs: print(f"  {af:14s} {t:16s}" + "".join(f" |  {row(get(af, a, t))}" for a in arms))
        print(f"  {'FLEET':14s} {'':16s}" + "".join(f" |  {row([m for af in keys for t in legs for m in get(af, a, t)])}" for a in arms))
        if park:
            print(f"  parked rows, {ro} (medians; bank tBankE phi azErr outR outY are + toward the marker's side; close = deg gained in the next {LOOK_S:g} s)")
            for af in keys:
                for a in arms: print(f"    {af:14s} {'AB'[a]} {park_line([m for t in legs for m in get(af, a, t)])}")
    cols = (("osc", "osc", 5.2), ("fold", "(col)", 5.1), ("over", ">90s", 5.1), ("fine", "fineB", 5.0), ("reb", "rebnd", 5.1), ("off", "off", 5.2),
            ("p90", "p90", 5.1), ("nmin", "nmin", 5.1), ("neg", "<0g s", 5.1), ("drop", "drop", 5.0), ("wal", "swngs", 5.1))
    def cells(ms):
        # rocking and seconds are means (an episode in one replicate must show); the rest are medians; nmin is the lowest
        f = lambda k, v: sum(v) / len(v) if k in ("osc", "fold", "wal", "over", "neg") else min(v) if k == "nmin" else med(v)
        return " ".join(f"{f(k, v) if (v := [m[k] for m in ms if m[k] == m[k]]) else math.nan:{w}f}" for k, _, w in cols)
    print(f"\nFEEL {'':28s}" + "".join(f" | {'AB'[a]}: n " + " ".join(f"{h:>5s}" for _, h, _ in cols) for a in arms))
    for af in keys:
        for t in tags:
            print(f"  {af:14s} {t:16s}" + "".join(f" |  {len(F.get((af, a, t), [])):2d} {cells(F.get((af, a, t), []))}" for a in arms))


# --- selftest -------------------------------------------------------------------------------------
def synth(off, dt=0.05, bank=lambda t: 30.0, T=10.0, drift=0.0, t0=0.0, x0=0.0):
    """Nose pitching down onto a marker below it (phi 180). drift = marker's own deg/s away from the nose."""
    r = []
    for i in range(int(T / dt)):
        t = i * dt; o = off(t); rate = (off(t + 1e-3) - off(t - 1e-3)) / 2e-3 - drift
        r.append(dict(segTag="", t=t0 + t, off=o, phi=180.0, elevErr=-o, azErr=1.0, yawRate=0.0,
                      bank=math.degrees(math.asin(math.sin(math.radians(bank(t))))), rollRate=math.radians(bank(t + 1e-3) - bank(t - 1e-3)) / 2e-3,
                      pitchRate=math.radians(rate), spd=200.0, airDensity=1.225, posX=x0 + 200 * t, posY=0.0, posZ=0.0))
    return r


def selftest():
    pr = dict(fbwCornerSpeed=160, gLimitPositive=9, maxPitchAngularVel=0.9, maxRollAngularVel=6)
    near = lambda a, b, e=0.15: abs(a - b) <= e
    for dt in (1 / 60, 1 / 16):
        m = score_leg("obD", synth(lambda t: 10.0 - 0.5 * t, dt), pr)      # true stall: off 6 at t=8
        assert near(m["el"], 8) and near(m["stall"], 8) and near(m["late"], 6.5) and m["open"], m
    m = score_leg("obD", synth(lambda t: max(0.0, 20.0 - 8 * t)), pr)      # clean closure
    assert m["stall"] == 0 and near(m["el"], 1.75) and near(m["T2"], 2.25) and not m["open"], m
    assert near(m["ach"], math.pi / 6 + math.radians(18) / (9 * G / 200), 0.01), m["ach"]   # roll-and-pull wins
    near_push = achievable(dict(off=4.0, phi=180.0, spd=200.0, airDensity=1.225), pr)
    assert near(near_push, math.radians(2) / (2 * G / 200), 0.01), near_push               # push wins when small
    s = synth(lambda t: 10.0, T=4.0)
    m = score_leg("obD", s + synth(lambda t: 10.0, T=4.0, t0=9.0, x0=1800.0))   # gap: 2 x (4 - 1), not 12
    assert near(m["stall"], 6), m["stall"]
    m = score_leg("obD", s + synth(lambda t: 10.0, T=4.0, t0=4.0, x0=9e3))      # teleport, no time gap
    assert near(m["stall"], 6), m["stall"]
    assert score_leg("obD", synth(lambda t: 10.0, drift=5.0)) is None           # moving marker, aimRate would read 0
    assert not hand_legs(synth(lambda t: 10.0, drift=5.0)) and len(hand_legs(s)) == 1
    o = oscillation(synth(lambda t: 1.0, bank=lambda t: 175 + 6 * math.sin(2 * math.pi * 0.5 * t)))
    assert len(o) == 1 and near(o[0][1], 12, 0.3) and 7 < o[0][0] < 10, o
    w = synth(lambda t: 1.0, bank=lambda t: (175 + 6 * math.sin(math.pi * t) + 180) % 360 - 180)
    assert oscillation(w) == o or near(oscillation(w)[0][0], o[0][0]), "bank wrap"
    over = lambda t: 125 * min(1.0, t / 1.5, max(0.0, (4 - t) / 1.5)) + 8 * min(1.0, max(0.0, t - 4.5))   # a clean roll to 125 deg and back
    s = synth(lambda t: 1.0, bank=over)
    assert oscillation(s, [x["bank"] for x in s]) and not oscillation(s), "a clean roll past 90 deg is not rocking"
    assert near(max(unfold(s)), 125, 1), max(unfold(s))
    for dt in (1 / 60, 1 / 16):     # the same roll with the nose 20 deg down: the column peaks at 70
        s = synth(lambda t: 1.0, dt, bank=over)
        for x in s: x["bank"] = math.degrees(math.asin(math.sin(math.radians(x["bank"])) * math.cos(math.radians(20))))
        assert max(x["bank"] for x in s) < 71 and near(max(unfold(s)), 125, 9) and not oscillation(s), (dt, max(unfold(s)), oscillation(s))
    # a leg flown mostly past 90 deg: a sign guessed per leg inverted here (R105 hand-down reversal)
    s = synth(lambda t: 1.0, bank=lambda t: 60 + 70 * min(1.0, t / 0.6) + 15 * min(1.0, t / 6)); u = unfold(s)
    assert near(u[-1], 145, 9) and not oscillation(s), (u[-1], oscillation(s))
    f = feel([dict(x, velX=0.0, velY=0.0, velZ=200.0, alt=3000.0) for x in synth(lambda t: 1.0, bank=lambda t: 60 * min(1, t))])
    assert near(f["nmin"], 0.5, 0.02) and f["neg"] == 0 and f["over"] == 0 and near(f["fine"], 60, 1), f   # level at 60 deg: 0.5 of weight along body-up
    f = feel([dict(x, velX=0.0, velY=-2 * G * x["t"], velZ=200.0, alt=0.0) for x in synth(lambda t: 1.0, bank=lambda t: 1.0, T=1.0)])
    assert near(f["nmin"], -1.0, 0.05) and f["neg"] > 0.8, f                    # falling at 2 g = -1 g of lift
    assert not oscillation(synth(lambda t: 1.0, bank=lambda t: 2 * math.sin(math.pi * t)))       # below A
    assert not oscillation(synth(lambda t: 1.0, bank=lambda t: 40 * math.sin(2 * math.pi * 0.1 * t)))  # slow S-turn
    assert not oscillation(synth(lambda t: 1.0, bank=lambda t: 60 * min(1.0, t)))                 # a roll-in
    s = synth(lambda t: 1.0, bank=lambda t: 40 * math.sin(2 * math.pi * 0.2 * t), T=20.0); assert 4 <= wallow(s, unfold(s)) <= 7, wallow(s, unfold(s))   # the 5 s wallow it skips
    for f in (lambda t: 60 * min(1.0, t), lambda t: 60 * min(1.0, t) if t < 7 else max(0.0, 60 - 30 * (t - 7))):
        s = synth(lambda t: 1.0, bank=f); assert wallow(s, unfold(s)) == 0                          # rolling in, and out again
    print("stall.py selftest OK")


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("run", nargs="?")
    ap.add_argument("--card")
    ap.add_argument("--csv", nargs="+", metavar="FILE")
    ap.add_argument("--park", action="store_true", help="also print the median state of the parked rows")
    ap.add_argument("--db", default=cl.DB)
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: selftest()
    elif a.csv: report_csv(a.csv, a.park)
    elif a.run: report_run(sqlite3.connect(f"file:{a.db}?mode=ro", uri=True), a.run, a.card, a.park)
    else: ap.error("give a run tag, --csv files, or --selftest")


if __name__ == "__main__":
    main()
