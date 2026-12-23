#!/usr/bin/env python3
"""hand-card.py -- turn a hand-flown recording into a drone test card that replays its marker.

    python debugtests/hand-card.py <R100 folder>                 # rewrite cards/hand-*.json, print the leg table
    python debugtests/hand-card.py <folder> --arm Control/X      # the same cards, another A/B lever
    python debugtests/hand-card.py <folder> --out <dir>          # write somewhere else
    python debugtests/hand-card.py <R108 folder> --only hand-steep --arm Control/LiftVectorLaw
    python debugtests/hand-card.py --selftest

A recorder CSV has no marker column, so the marker is rebuilt:
  azimuth    the `aimRate` column is the marker's own azimuth rate through a known low-pass; undone
             and integrated it is the marker's azimuth up to a constant, which comes from the nose
             (velocity heading + AoA + a sideslip estimate) + azErr.
  elevation  nose elevation (flight path + AoA in the rolled frame) + elevErr. The bank column folds
             at 90 deg, so `off` and `phi` decide whether the jet was past it.
  holds      while the marker was still it had ONE direction, so every row of a hold takes the median.
Smoothing: a 1-2-1 average over elevation rows (30 Hz) between holds, nothing on azimuth, then linear
resampling to the card step. A snap keeps its recorded length to within one recorder row (33 ms).

CARDS below picks the windows. A leg starts where the pilot's own motion started from a level nose, so
a banked entry is reached by replaying what banked him. Between legs the marker waits at the last
azimuth and the next leg's first elevation (tag `arm`, unscored) while the drone levels out.
"""
import argparse, glob, json, csv, math, os, statistics, sys

D2R = math.pi / 180.0
TEXT = ("phase", "controlLaw", "segTag")
SLIP_DEG = 14.0          # sideslip per unit of filtered rudder (outY), fitted on Fighter1 captures
SLIP_TAU = 0.4           # s, lag of sideslip behind the rudder
HDG_TAU = 0.35           # s, ChaseController.HdgRateTau: the low-pass on the aimRate column
PHYS_DT = 1 / 60.0       # s, the game's fixed step
STILL_DPS = 0.5          # azimuth slower than this ...
STILL_EL_DPS = 3.0       # ... with elevation slower than this = nobody is moving the marker
STILL_MIN_S = 0.15
HOLD_EL_SPAN = 4.0       # deg of apparent elevation wander still read as nose error within one hold
HOLD_SEG_S = 1.8         # a marker still this long gets its own segment ...
HOLD_AZ, HOLD_EL = 1.5, 2.5   # ... where "still" forgives hand tremor of this many degrees in all
STEP = 0.02
RECOVER_S = 7.0          # level-out between legs
ARM_S = 6.0

START_ALT = {"hand-down": 4800, "hand-down2": 4800, "hand-track": 4000, "hand-steep": 4800, "hand-roll": 4800}
HERE = os.path.dirname(os.path.abspath(__file__))

# (leg name, recording number, start, end) in the recording's own `t`. Teleports are never crossed.
CARDS = {
    "hand-down": ("hd", [
        ("DL", "01", 302.5, 309.5), ("DR-roll", "01", 291.6, 299.6), ("below", "02", 337.9, 342.9)]),
    "hand-down2": ("he", [   # legs 4-5 of the old five-leg card: a law that follows the marker down met the 500 m floor (R105)
        ("DR-to-DL", "02", 360.6, 366.8), ("below-banked", "02", 367.2, 378.1)]),
    "hand-track": ("ht", [
        ("UR", "04", 535.9, 545.0), ("DR", "03", 467.0, 476.2), ("UR", "03", 458.6, 465.4),
        ("DR", "03", 504.1, 513.4), ("UR", "03", 495.3, 503.4), ("DR", "04", 598.0, 603.7)]),
    "hand-steep": ("hs", [   # another flight: the recording is written run-number
        ("far-below", "R108-09", 350.0, 358.0), ("behind", "R108-19", 568.7, 578.5),
        ("wide-then-low", "R108-15", 485.7, 497.7)]),
    "hand-roll": ("hr", [   # the blind comparison flight
        ("low-then-left", "R154-01", 260.8, 273.5), ("down-twice", "R154-01", 809.2, 819.5), ("right-then-left", "R154-01", 831.9, 838.5)]),
}
NOTE = {
    "hand-down": "THE MAINTAINER'S OWN DOWN-DIAGONAL SNAPS, replayed (R100, 2026-12-22, Fighter1, 150 m/s, "
        "4000 m). He called down-diagonal changes of direction 'completely anemic'; the ob* cards step the "
        "marker from a settled wings-level state and he starts banked and mid-correction. ",
    "hand-track": "THE MAINTAINER'S OWN MOVING MARKER, replayed (R100, 2026-12-22, Fighter1, 150 m/s, 4000 m): "
        "drags up-right and down-right, alternating so that speed and altitude do not run away. ",
}
NOTE["hand-down2"] = NOTE["hand-down"] + "Second half, split off after R105 for height: hd4 = he1, hd5 = he2. "
NOTE["hand-steep"] = ("THE MAINTAINER'S OWN BIG MOVES, replayed (R108, 2026-12-22, Fighter1, 180-235 m/s, LiftVectorLaw fourth build on): "
    "a target 60 deg below, one swept round behind, one far to the side that drops. The law swung the bank +119/-117 deg over the first and "
    "pushed to -14 deg AoA on the second (LAW-LEDGER L59). ")
NOTE["hand-roll"] = ("THE MAINTAINER'S OWN CHANGES OF MIND, replayed (R154, 2026-12-23, Fighter1, 200-270 m/s, the seventeenth build in the blind "
    "comparison): the marker is flicked elsewhere while the aircraft is still rolled over, and it went the long way round, 284 deg for 67 (LAW-LEDGER L83). ")
NOTE_ALL = ("GENERATED by debugtests/hand-card.py - edit CARDS there, not this file. TAGS: fine* = the marker is "
    "moving (snap or drag, with the pilot's lead-in); ob* = it is still, sized and named by the error the pilot "
    "had when he stopped moving it, so stall and settle metrics belong on ob*. 'arm' between legs levels the "
    "drone out and scores nothing. ONLY THE MARKER IS REPLAYED: the attitude, speed and error at each snap are "
    "what the drone's own law and airframe make of the lead-in, so check bank at each ob* start before reading a "
    "leg as a banked entry, and compare arms, not absolute numbers against the hand flight. Speed is reset once "
    "per replicate, not per leg, and builds through the down legs. startSpeedCorner 0.94 = 150 m/s over "
    "Fighter1's FBW corner 160; throttle 0.70 as flown. hand-down* start 800 m above the flown 4000 m for floor room.")


def load(path):
    with open(path, encoding="utf-8") as f:
        rows = csv.DictReader(l for l in f if not l.startswith("#"))
        return [{k: (v if k in TEXT else float(v)) for k, v in r.items() if v not in ("", None)}
                for r in rows]


def split_runs(rows):
    """Split at the sandbox key's teleports (a position step no velocity explains, or a speed jump) and
    where the pilot takes or releases the stick: under manual override the marker rides the nose and
    aimRate freezes, so nothing on those rows is a demand."""
    man = lambda r: max(abs(r["engP"]), abs(r["engR"]), abs(r["engY"])) > 0
    runs, cur = [], [rows[0]]
    for a, b in zip(rows, rows[1:]):
        dt = b["t"] - a["t"]
        step = math.dist([a[k] for k in ("posX", "posY", "posZ")], [b[k] for k in ("posX", "posY", "posZ")])
        # posX/Y/Z are datum-relative on some builds, so altitude and speed are tested on their own.
        if dt > 0.2 or abs(b["spd"] - a["spd"]) > 15 or abs(b["alt"] - a["alt"]) > a["spd"] * dt * 1.5 + 10 \
                or man(a) != man(b) or step > a["spd"] * dt * 1.5 + 10:
            runs.append(cur)
            cur = []
        cur.append(b)
    return [r for r in runs + [cur] if not man(r[0])]


def _cross(a, b):
    return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])


def _unit(a):
    n = math.sqrt(sum(x * x for x in a)) or 1.0
    return tuple(x / n for x in a)


def _dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def _dir(az, el):
    return (math.sin(az * D2R) * math.cos(el * D2R), math.sin(el * D2R), math.cos(az * D2R) * math.cos(el * D2R))


def nose(r, slip, inverted):
    """((heading, elevation) of the nose, |sin roll|, misfit): velocity rotated by AoA in the rolled frame and by slip.

    The bank column is asin(right.y), so it folds at 90 deg and a half-rolled jet reads as a banked
    one. `off` and `phi` say which: `misfit` is how badly this roll reproduces them (deg)."""
    v = _unit((r["velX"], r["velY"], r["velZ"]))
    ta, tb, f = math.tan(r["aoa"] * D2R), math.tan(slip * D2R), v
    for _ in range(4):
        rh = _unit((f[2], 0.0, -f[0]))
        uh = _cross(f, rh)
        sb = max(-1.0, min(1.0, math.sin(r["bank"] * D2R) / max(0.05, math.hypot(f[0], f[2]))))
        cb = math.sqrt(1 - sb * sb) * (-1 if inverted else 1)
        right = tuple(rh[i] * cb - uh[i] * sb for i in range(3))
        up = _cross(f, right)
        f = _unit(tuple(v[i] + up[i] * ta + right[i] * tb for i in range(3)))
    h, e = math.degrees(math.atan2(f[0], f[2])), math.degrees(math.asin(f[1]))
    aim = _dir(h + r["azErr"], e + r["elevErr"])
    x, y, z = _dot(aim, right), _dot(aim, up), _dot(aim, f)
    s = math.sin(r["off"] * D2R)
    lx, ly = s * math.sin(r["phi"] * D2R), s * math.cos(r["phi"] * D2R)
    return (h, e), abs(sb), math.degrees(math.dist((x, y, z), (lx, ly, math.cos(r["off"] * D2R))))


def wrap(d):
    return (d + 180.0) % 360.0 - 180.0


def aim_az_rate(run):
    """Signed marker azimuth rate (deg/s) over the interval ending at each row: the aimRate column
    is that rate low-passed at HDG_TAU, and a one-pole filter inverts exactly between two rows."""
    out = [0.0]
    for a, b in zip(run, run[1:]):
        n = max(1, round((b["t"] - a["t"]) / PHYS_DT))
        k = (HDG_TAU / (HDG_TAU + PHYS_DT)) ** n
        out.append((b["aimRate"] - k * a["aimRate"]) / (1 - k))
    return out


def rebuild(run):
    """([(t, az, el)] of the marker in the world, [bool] rows where the marker was still).

    Azimuth integrates the logged marker rate, so no nose estimate enters it; the constant is the
    nose-based azimuth, whose error is only sideslip. Elevation is nose elevation + elevErr."""
    slip, pt, fits, rate = 0.0, run[0]["t"], [], aim_az_rate(run)
    for r in run:
        dt = max(0.0, r["t"] - pt)
        pt = r["t"]
        slip += dt / (SLIP_TAU + dt) * (r["outY"] - slip)
        fits.append([nose(r, SLIP_DEG * slip, i) for i in (False, True)])
    # Upright or inverted, per row: least total misfit, where a change is cheap only near 90 deg of roll.
    cost, back = [0.0, 1e9], []
    for f in fits:
        flip = 0.5 + 60.0 * (1.0 - f[0][1])
        prev = [int(cost[i] > cost[1-i] + flip) ^ i for i in (0, 1)]
        cost = [cost[prev[i]] + (flip if prev[i] != i else 0.0) + f[i][2] for i in (0, 1)]
        back.append(prev)
    inv, path = int(cost[1] < cost[0]), []
    for prev in reversed(back):
        path.append(inv)
        inv = prev[inv]
    naz, el = [], []
    for r, f, i in zip(run, fits, reversed(path)):
        naz.append(f[i][0][0] + r["azErr"])
        el.append(f[i][0][1] + r["elevErr"])
        roll = math.degrees(math.asin(f[i][1]))
        r["roll"] = math.copysign(180.0 - roll if i else roll, r["bank"])
    t = [r["t"] for r in run]
    az = [0.0]
    for i in range(1, len(run)):
        az.append(az[-1] + rate[i] * (t[i] - t[i-1]))
    c0 = naz[0]
    off = c0 + statistics.median(wrap(n - c0 - a) for n, a in zip(naz, az))
    az = [a + off for a in az]
    quiet = []
    for i in range(len(run)):
        lo, hi = max(0, i - 3), min(len(run) - 1, i + 3)
        slope = (el[hi] - el[lo]) / max(1e-3, t[hi] - t[lo])
        quiet.append(abs(rate[i]) < STILL_DPS and abs(slope) < STILL_EL_DPS)
    # A still marker has ONE direction, so its rows share a median and the nose error drops out.
    holds, i = [], 0
    while i < len(run):
        j = i
        while j < len(run) and quiet[j]:
            j += 1
        if j > i and t[j-1] - t[i] >= STILL_MIN_S:
            holds.append((i, j - 1, statistics.median(el[i:j]), statistics.median(az[i:j])))
        i = max(j, i + 1)
    # A gap with no azimuth motion and no real elevation change is nose error, not a new demand.
    merged = holds[:1]
    for h in holds[1:]:
        a, b = merged[-1][0], h[1]
        if all(abs(x) < STILL_DPS for x in rate[a+1:b+1]) and max(el[a:b+1]) - min(el[a:b+1]) < HOLD_EL_SPAN:
            merged[-1] = (a, b, statistics.median(el[a:b+1]), statistics.median(az[a:b+1]))
        else:
            merged.append(h)
    holds = merged
    # Between holds keep the elevation's shape and slide it so that it meets the holds at both ends.
    still, out = [False] * len(run), list(el)
    for a, b, e, z in holds:
        for k in range(a, b + 1):
            out[k], az[k], still[k] = e, z, True
    marks = [None] + holds + [None]
    for p, q in zip(marks, marks[1:]):
        lo, hi = (p[1] if p else -1), (q[0] if q else len(run))
        dl = p[2] - el[lo] if p else None
        dr = q[2] - el[hi] if q else None
        dl, dr = (dr or 0.0) if dl is None else dl, (dl or 0.0) if dr is None else dr
        for k in range(lo + 1, hi):
            w = (k - lo) / (hi - lo)
            out[k] = el[k] + dl * (1 - w) + dr * w
    return list(zip(t, az, out)), still, list(zip(t, naz, el)), rate


def smooth(path, still):
    out = list(path)
    for i in range(1, len(path) - 1):
        if not still[i]:
            out[i] = (path[i][0], path[i][1], (path[i-1][2] + 2 * path[i][2] + path[i+1][2]) / 4)
    return out


def at(path, t, c):
    """Linear interpolation of column c at time t, clamped at the ends."""
    lo, hi = 0, len(path) - 1
    if t <= path[0][0]:
        return path[0][c]
    if t >= path[hi][0]:
        return path[hi][c]
    while hi - lo > 1:
        mid = (lo + hi) // 2
        lo, hi = (mid, hi) if path[mid][0] <= t else (lo, mid)
    a, b = path[lo], path[hi]
    return a[c] + (b[c] - a[c]) * (t - a[0]) / (b[0] - a[0])


def cut(run, t0, t1):
    """One leg: [(kind, start, end, row at start, hold (az, el) or None)]; 'fine' = moving, 'ob' = still."""
    path, still, _, _ = rebuild(run)
    path = smooth(path, still)
    path = [p for p in path if t0 <= p[0] <= t1]
    span = lambda ps, c: max(p[c] for p in ps) - min(p[c] for p in ps)
    out, pos, i = [], t0, 0
    while i < len(path):
        j = i + 1
        while j < len(path) and span(path[i:j+1], 1) < HOLD_AZ and span(path[i:j+1], 2) < HOLD_EL:
            j += 1
        a, b = path[i][0], path[j-1][0]
        # The level wait before the first motion belongs to the lead-in, so a hold cannot start there.
        if b - a >= HOLD_SEG_S and a > t0 + 0.2:
            hold = tuple(statistics.median(p[c] for p in path[i:j]) for c in (1, 2))
            end = t1 if t1 - b < 0.3 else b
            h = out[-1][3] if out else None
            # A nudge inside one hold does not make it two.
            if h and a - pos < 0.3 and abs(h[0] - hold[0]) < HOLD_AZ and abs(h[1] - hold[1]) < HOLD_EL:
                a = out.pop()[1]
                w = (pos - a) / (end - a)
                hold = tuple(h[c] * w + hold[c] * (1 - w) for c in (0, 1))
            elif a - pos > STEP:
                out.append(("fine", pos, a, None))
            pos = end
            out.append(("ob", a, pos, hold))
            i = j
        else:
            i += 1
    if t1 - pos > 0.3:
        out.append(("fine", pos, t1, None))
    return path, [(k, a, b, min(run, key=lambda r: abs(r["t"] - a)), h) for k, a, b, h in out]


def snaps(run, path, t0, t1):
    """Marker moves of >= 5 deg inside 0.35 s: [(time, row where it began, row 0.35 s later, size)]."""
    run = [r for r in run if t0 <= r["t"] <= t1]
    rows, out, k = range(len(path)), [], 0
    while k < len(rows):
        i = rows[k]
        j = next((n for n in rows[k:] if path[n][0] - path[i][0] >= 0.35), None)
        if j is None:
            break
        d = math.degrees(math.dist(_dir(*path[i][1:]), _dir(*path[j][1:])))
        if d >= 5:
            # start where it really starts moving
            while math.degrees(math.dist(_dir(*path[i][1:]), _dir(*path[i+1][1:]))) < 0.3:
                i += 1
            out.append((run[i], run[min(j + 3, len(run) - 1)], d))
            k = j
        k += 1
    return out


def compass(r):
    """Error direction as seen on the horizon-level screen: D/U with L/R, or plain D/U within 15 deg."""
    side = "" if abs(r["azErr"]) < abs(r["elevErr"]) * math.tan(15 * D2R) else "R" if r["azErr"] > 0 else "L"
    return ("U" if r["elevErr"] > 0 else "D") + side


def build(name, runs, arm):
    """(card dict, table rows, metres the marker itself descends at 230 m/s)."""
    suffix, legs = CARDS[name]
    segs, table, base, drop = [], [], 0.0, 0.0
    for n, (label, rec, t0, t1) in enumerate(legs, 1):
        run = next(r for r in runs[rec] if r[0]["t"] <= t0 and r[-1]["t"] >= t1 - 0.05)
        path, parts = cut(run, t0, t1)
        az0, el0 = at(path, t0, 1), at(path, t0, 2)
        segs.append({"tag": "arm", "dur": ARM_S if n == 1 else RECOVER_S, "az": round(base, 2), "el": round(el0, 2)})
        for k, (kind, a, b, row, hold) in enumerate(parts):
            letter = "abcdefgh"[k]
            dur = round(round((b - a) / STEP) * STEP, 2)
            az = [round(base + at(path, a + i * STEP, 1) - az0, 2) for i in range(int(round(dur / STEP)) + 1)]
            el = [round(at(path, a + i * STEP, 2), 2) for i in range(len(az))]
            if kind == "ob":
                tag = "ob%s%s%02d%s%d%s" % ("U" if row["elevErr"] > 0 else "D", "R" if row["azErr"] > 0 else "L",
                                            round(row["off"]), suffix, n, letter)
                segs.append({"tag": tag, "dur": dur, "az": round(base + hold[0] - az0, 2), "el": round(hold[1], 2)})
                el = [hold[1]] * len(el)
            else:
                segs.append({"tag": "fine%s%d%s" % (suffix.upper(), n, letter), "dur": dur, "az": az[0], "el": el[0],
                             "trackAz": az, "trackEl": el})
            drop -= sum(math.sin(e * D2R) for e in el) * STEP * 230
        table.append((name, n, label, rec, t0, t1, snaps(run, path, t0, t1), [s["tag"] for s in segs[-len(parts):]]))
        last = parts[-1][4]
        base = round(base + (last[0] if last else at(path, t1, 1)) - az0, 2)
    pins = {"Scenario/ScenarioThrottle": "0.70", "Scenario/ScenarioEntryFuel": "1.00",
            "Scenario/ScenarioForceEntry": "true", "Drone/DroneAltDeckM": "0", "Drone/DroneStaggerSec": "3"}
    card = {"name": name, "cls": "Plane", "step": STEP,
            "airframe": "Fighter1, Multirole1, SmallFighter1, trainer, VTOLTrainer1, CAS1, COIN, EW1, FastBomber1, Darkreach",
            "count": 10, "note": NOTE[name] + NOTE_ALL, "startSpeed": 150, "startSpeedCorner": 0.94,
            "startAlt": START_ALT[name], "repeat": 9, "armToggle": arm,
            "config": [{"key": k, "value": v} for k, v in pins.items()], "segments": segs}
    return card, table, drop


def dump(card):
    """Header one key per line, one segment per line: a regenerated track diffs as one line."""
    head = json.dumps({k: v for k, v in card.items() if k != "segments"}, indent=2, ensure_ascii=False)
    return head[:-2] + ',\n  "segments": [\n    ' + ",\n    ".join(json.dumps(s) for s in card["segments"]) + "\n  ]\n}\n"


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("folder", nargs="?", help="folder with the hand recordings (…-R100-NN-….csv)")
    ap.add_argument("--arm", default="Control/BelowSuppressClosureGate", help="armToggle written into the cards")
    ap.add_argument("--out", default=os.path.join(os.path.dirname(HERE), "cards"))
    ap.add_argument("--only", help="write just this card (its recordings come from another flight)")
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args(argv)
    if a.selftest:
        return selftest()
    if not a.folder:
        ap.error("give the folder of recordings, or --selftest")
    runs, names = {}, [a.only] if a.only else [n for n in CARDS if n not in ("hand-steep", "hand-roll")]
    for rec in sorted({leg[1] for n in names for leg in CARDS[n][1]}):
        hits = glob.glob(os.path.join(a.folder, "mouseaim-rec-*-%s-*.csv" % (rec if "-" in rec else "R100-" + rec)))
        if len(hits) != 1:
            sys.exit("recording %s: expected one CSV in %s, found %d" % (rec, a.folder, len(hits)))
        runs[rec] = split_runs(load(hits[0]))
    for name in names:
        card, table, drop = build(name, runs, a.arm)
        with open(os.path.join(a.out, name + ".json"), "w", encoding="utf-8", newline="\n") as f:
            f.write(dump(card))
        print("%s: %.1f s, %d segments, marker descends %.0f m at 230 m/s"
              % (name, sum(s["dur"] for s in card["segments"]), len(card["segments"]), drop))
        for _, n, label, rec, t0, t1, sn, tags in table:
            print("  %d %-12s rec %s t=%.1f %4.1f s | %s | %s" % (n, label, rec, t0, t1 - t0, "; ".join(
                "%s %.0f deg from bank %.0f" % (compass(e), e["off"], s["roll"]) for s, e, d in sn), " ".join(tags)))
    return 0


def synth():
    """A recording with a known marker: two snaps, a hold, a drag, flown by a lagging nose that rolls
    past 90 deg, with AoA and sideslip, quantised like the recorder. [(rows, true az, true el)]"""
    def marker(t):
        if t < 1.0:
            return 0.0, 0.0
        if t < 4.0:
            w = min(1.0, (t - 1.0) / 0.2)
            return 25.0 * w, -20.0 * w
        if t < 7.0:
            w = min(1.0, (t - 4.0) / 0.15)
            return 25.0 - 30.0 * w, -20.0 - 12.0 * w
        return -5.0 + 9.0 * (t - 7.0), -32.0 + 4.0 * (t - 7.0)
    rows, truth, h, e, slip, filt, prev = [], [], 0.0, 0.0, 0.0, 0.0, 0.0
    for n in range(int(11 / PHYS_DT)):
        t = n * PHYS_DT
        az, el = marker(t)
        h, e = h + (az - h) * PHYS_DT * 0.8, e + (el - e) * PHYS_DT * 0.8
        filt += PHYS_DT / (HDG_TAU + PHYS_DT) * ((az - prev) / PHYS_DT - filt)
        prev = az
        out_y = 0.12 * math.sin(1.3 * t)
        if n % 2:
            continue
        slip += 2 * PHYS_DT / (SLIP_TAU + 2 * PHYS_DT) * (out_y - slip) if rows else 0.0
        roll, aoa = 130.0 * math.sin(0.55 * t) * D2R, 4.0 + 5.0 * abs(math.sin(0.55 * t))
        f = _dir(h, e)
        rh = _unit((f[2], 0.0, -f[0]))
        uh = _cross(f, rh)
        right = tuple(rh[i] * math.cos(roll) - uh[i] * math.sin(roll) for i in range(3))
        up = _cross(f, right)
        ta, tb = math.tan(aoa * D2R), math.tan(SLIP_DEG * slip * D2R)
        c = math.sqrt(1 - ta * ta - tb * tb)
        v = [170 * (c * f[i] - up[i] * ta - right[i] * tb) for i in range(3)]
        aim = _dir(az, el)
        rows.append({"t": round(t, 3), "off": round(math.degrees(math.acos(min(1.0, _dot(aim, f)))), 2),
                     "azErr": round(az - h, 2), "elevErr": round(el - e, 2), "aoa": round(aoa, 2),
                     "phi": round(math.degrees(math.atan2(_dot(aim, right), _dot(aim, up))), 1),
                     "bank": round(-math.degrees(math.asin(right[1])), 1), "outY": round(out_y, 3),
                     "velX": round(v[0], 2), "velY": round(v[1], 2), "velZ": round(v[2], 2), "spd": 170.0,
                     "alt": 4000.0, "posX": 0.0, "posY": 0.0, "posZ": 0.0, "engP": 0.0, "engR": 0.0, "engY": 0.0,
                     "aimRate": round(filt, 3)})
        truth.append((az, el, math.degrees(roll)))
    return rows, truth


def quant(vals, p):
    vals = sorted(abs(v) for v in vals)
    return vals[int(p * (len(vals) - 1))]


def selftest():
    rows, truth = synth()
    assert len(split_runs(rows)) == 1
    path, still, _, _ = rebuild(rows)
    da = [wrap(p[1] - a) for p, (a, _, _) in zip(path, truth)]
    de = [p[2] - e for p, (_, e, _) in zip(path, truth)]
    print("synthetic: az p50 %.2f p90 %.2f max %.2f | el p50 %.2f p90 %.2f max %.2f deg"
          % (*(quant(da, q) for q in (.5, .9, 1)), *(quant(de, q) for q in (.5, .9, 1))))
    assert quant(da, .9) < 1.0 and quant(de, .9) < 0.3, "rebuild error"
    wrong = sum(abs(abs(r["roll"]) - abs(tr[2])) > 5 for r, tr in zip(rows, truth))
    assert wrong < 0.05 * len(rows), "roll past 90 deg misread on %d rows" % wrong
    assert max(abs(tr[2]) for tr in truth) > 120
    # A snap must stay a snap: the first one takes 0.2 s in truth, so 90% of it within 0.3 s here.
    s = smooth(path, still)
    assert abs(wrap(at(s, 1.27, 1) - at(s, 0.93, 1)) - 25) < 1.5, "snap rounded off"
    # Teleports and stick override split; override rows are dropped.
    jump = [dict(r) for r in rows]
    for r in jump[100:]:
        r["alt"] += 700
    for r in jump[200:220]:
        r["engR"] = 1.0
    assert [len(r) for r in split_runs(jump)] == [100, 100, len(rows) - 220]
    # Holds come out as ob segments, motion as fine, and they tile the leg.
    _, parts = cut(rows, 0.6, 9.0)
    assert [p[0] for p in parts] == ["fine", "ob", "fine", "ob", "fine"], parts
    assert parts[0][1] == 0.6 and parts[-1][2] == 9.0 and all(a[2] == b[1] for a, b in zip(parts, parts[1:]))
    # Azimuth here is the worst case: 16 Hz rows and one-tick steps, so the inverted filter cannot tell
    # which of ~4 ticks held the step (up to 13% of it). Hand rows are 30 Hz and hand snaps last 5+ rows.
    # A real card whose marker is known, when the archive is on this machine (it is git-ignored).
    roots = [HERE, os.path.join(HERE, "..", "..", "..", "..", "debugtests")]
    hits = sorted(h for r in roots for h in glob.glob(os.path.join(
        r, "archive", "R98-20261222", "*-Fighter1-*-e15-coord-lift-28-*.csv")))
    if not hits:
        print("known-marker card: SKIPPED, debugtests/archive/R98-20261222 is not here")
    else:
        with open(os.path.join(os.path.dirname(HERE), "cards", "e15-coord-lift-28.json"), encoding="utf-8") as f:
            want = {s["tag"]: (s["az"], s["el"]) for s in json.load(f)["segments"]}
        da, de = [], []
        for h in hits[1:]:
            run = [r for r in load(h) if r.get("segTag") in want]
            path = rebuild(run)[0]
            zero = statistics.median(wrap(p[1] - want[r["segTag"]][0]) for p, r in zip(path, run) if r["segTag"] == "arm")
            da += [wrap(p[1] - zero - want[r["segTag"]][0]) for p, r in zip(path, run)]
            de += [p[2] - want[r["segTag"]][1] for p, r in zip(path, run)]
        print("known-marker card (%d captures, %d rows): az p50 %.2f p90 %.2f p99 %.2f | el p50 %.2f p90 %.2f p99 %.2f deg"
              % (len(hits) - 1, len(da), *(quant(da, q) for q in (.5, .9, .99)), *(quant(de, q) for q in (.5, .9, .99))))
        assert quant(da, .9) < 3.0 and quant(de, .9) < 0.4, "rebuild error on a real card"
    print("selftest OK")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
