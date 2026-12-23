#!/usr/bin/env python3
"""Flies the moves that have rocked real aircraft on the twelve fitted airframes. Exit 1 if the law under test rocks again.

    python debugtests/sim/moves.py [LAW ...] [-j 8]     # LAW as in battery.py; default: lift. Use -j 1 while the game runs.
    python debugtests/sim/moves.py shipped lift:steep=0,wide=0 lift

  drift  a target sliding away in six directions (R104, R106, LAW-LEDGER L57/L58)
  steep  a still target far below and a few degrees to the side (hand-flown R108, L59)
  wide   60 to 150 deg to the side, from cards/e17-lift-wide.json; a leg that never gets within 2 deg is LATE (L60)
  crash  targets that lead into flat ground or a 20 deg hill; the pilot pulls the marker up 0.7 s after the game's 5 s warning: how often it hits (L89)
  still  a still target 5 deg aside at slow speed, 100 and 150 ms of lag: a swing that never ends (CargoJet1 R162, L86; Darkreach's 2 are open)
  dive   nose 60 deg down, target just past straight down: azimuth reads 180 deg there (LAW-LEDGER L64)
  hand   the maintainer's own marker, from cards/hand-*.json
Each is flown with 0 and 100 ms of extra stick lag: the fitted planes rock like the real ones only with the lag. The sim can
REJECT a build. It cannot pass one: past stall and sideslip it was never fitted, and a drone batch or a hand flight decides.
"""
import argparse, json, os, sys
from collections import deque
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.dirname(HERE)]
import battery as B
from plantsim import *
import stall

CARDS = os.path.join(HERE, "..", "..", "cards")
LIMIT = {"crash": 100, "still": 2, "drift": 0, "steep": 54, "wide": 0, "dive": 0}       # rocking legs of 432; bank reversals of 40 deg or more in 96 moves (R108 build: 116 in 80)


def fly(law, P, V, marker, T, lag, start=(0., 0.), settle=180, until=None, hold=False, low=None):
    """(bank unwrapped, off, stick) per tick, or None when the plane departs."""
    S = Plant(P, V, *start, 0.); L = Loop(S, law); q = deque([(0., 0., 0.)] * lag); real = S.step
    S.step = lambda stick, dt=DT: (q.append(stick), real(q.popleft(), dt))
    bank, off, pit, hit = [], [], [], None
    try:
        S._constV = True
        for _ in range(settle): L.step(dirv(*start))
        S._constV = hold
        if low: S.h, S.z, S.hill = low[1], 0., low[2]; S.x = 0.; low[0] = S
        for i in range(int(T * 60)):
            a = dirv(*marker(i / 60)); L.step(a); x = math.atan2(-S.r[1], S.u[1]) * R2D
            bank.append(bank[-1] + dang(bank[-1], x) if bank else x); off.append(angle(S.f, a)); pit.append(L.oP)
            if off[-1] != off[-1] or abs(S.aoa) > 60: return None    # departed
            if until and hit is None and i > 30 and off[-1] < until: hit = i
            if hit and i > hit + 120: break
    except ZeroDivisionError:
        return None
    return bank, off, pit


def reversals(v, lim):
    d, hi, lo, n = 0, v[0], v[0], 0
    for x in v:
        if d >= 0:
            hi = max(hi, x)
            if hi - x >= lim: n += 1; d = -1; lo = x
        if d <= 0:
            lo = min(lo, x)
            if x - lo >= lim: n += 1; d = 1; hi = x
    return max(0, n - 1)


def card_marker(card):
    segs, t = [], 0.
    for s in card["segments"]: segs.append((t, s)); t += s["dur"]
    def m(x):
        t0, s = next((q for q in reversed(segs) if q[0] <= x), segs[0])
        if "trackAz" not in s: return s["az"], s["el"]
        k = min(int((x - t0) / card["step"]), len(s["trackAz"]) - 1); return s["trackAz"][k], s["trackEl"][k]
    return m, t


def job(a):
    suite, spec, p, c = a; P = B.PARAMS[p]; law = B.make(spec)
    if suite == "spread":
        card = json.load(open(os.path.join(CARDS, c[0] + ".json"), encoding="utf-8")); m, T = card_marker(card)
        r = fly(law, P, card["startSpeedCorner"] * P["Vc"] * c[1], m, T, 6, settle=0)
        if r is None: return a, None
        return a, sum(z[0] for z in stall.oscillation([dict(t=i / 60) for i in range(len(r[0]))][::3], r[0][::3])), sum(r[1]) / len(r[1])
    if suite == "drift":
        (k, el), (dx, dy), lag = c; el = el if dy < 0 else -el
        r = fly(law, P, k * P["Vc"], lambda t: (dx * t, el + dy * t), 16, lag, (0., el))
        if r is None: return a, None
        rows = [dict(t=i / 60) for i in range(len(r[0]))]
        return a, int(sum(z[0] for z in stall.oscillation(rows[::3], r[0][::3])) > 1 or reversals(r[0][240:], 15.) > 1), sum(r[1]) / len(r[1])
    if suite == "still":
        r = fly(law, P, c[0] * P["Vc"], lambda t: (5., 3.) if 1 < t < 21 else (0., 2.), 41, c[1], (0., 2.), hold=True)
        if r is None: return a, None
        w = max(max(r[1][12 * 60:21 * 60 - 1]), max(r[1][32 * 60:])); return a, int(w > 1), w
    if suite == "crash":
        k, h, hill, m = c; S = [0, float(h), hill]; n = [0]; up = []
        def mark(t):
            s = S[0]
            if s:
                n[0] += s.under <= 0; hit = s.ray(s._v)
                if t > .3 and not up and hit and hit[0] < 5 * s.V: up.append(t + .7); up.append(math.atan2(s.f[0], s.f[2]) * R2D)
                if up and t > up[0]: return up[1], 15.
            return (m[0] * min(1, t / .3), m[1] * min(1, t / .3)) if t > 0 else (0., 0.)
        r = fly(law, P, k * P["Vc"], mark, 14, 3, settle=120, low=S)
        return (a, None) if r is None else (a, int(n[0] > 0), next((i / 60 for i, o in enumerate(r[1]) if i > 30 and o < 3), 14.))
    if suite == "steep":
        (k, lag), (az, el) = c
        r = fly(law, P, k * P["Vc"], lambda t: (az * min(1, t / .3), el * min(1, t / .3)), 16, lag, settle=120, until=3.)
        if r is None: return a, None
        return a, reversals(r[0], 40.), next((i / 60 for i, o in enumerate(r[1]) if i > 30 and o < 3), 16.)
    if suite == "dive":
        r = fly(law, P, c[0] * P["Vc"], lambda t: (180, -80), 15, c[1], (0., -60.), settle=0, until=3.)
        if r is None: return a, None
        t = next((i / 60 for i, o in enumerate(r[1]) if i > 30 and o < 3), None); return a, int(t is None), t or 15.
    card = json.load(open(os.path.join(CARDS, c[0] + ".json"), encoding="utf-8")); m, T = card_marker(card)
    r = fly(law, P, card["startSpeedCorner"] * P["Vc"], m, T, c[1], settle=0)
    if suite == "wide" and r is not None:
        t, late, s2 = 0., 0, 0.
        for g in card["segments"]:
            f = r[1][int(t * 60):int((t + g["dur"]) * 60)]; t += g["dur"]
            if g["tag"][:2] != "ob": continue
            h = next((i / 60 for i, o in enumerate(f) if i > 6 and o < 2), None); late += h is None; s2 += g["dur"] if h is None else h
        return a, late, s2 / 4
    return (a, None) if r is None else (a, reversals(r[0], 40.), sum(r[1]) / len(r[1]))


CASES = {
    "crash": [(k, h, None, m) for k in (1.1, 1.4) for h in (150, 300, 600, 1000) for m in ((-20, -5), (8, -15), (0, -30), (5, -45), (150, -5), (90, -20))]
           + [(k, h, (2500., 20.), m) for k in (1.1, 1.4) for h in (150, 300) for m in ((0, 0), (-20, -2), (60, -2))],
    "still": [(s, n) for s in (.97, 1.05, 1.12) for n in (6, 9)],   # a still marker 5 deg aside: does the nose swing for ever? (R162, L86)
    "drift": [(s, d, n) for s in ((.95, 0), (1.1, 0), (1.4, 25)) for d in ((2.5, -2.5), (1.5, -2.5), (-2.5, -1.25), (4, -1), (.5, -2.5), (2.5, 2.5)) for n in (0, 6)],
    "steep": [(s, m) for s in ((1., 6), (1.4, 0)) for m in ((7, -62), (-2, -35), (12, -40), (4, -20))],
    "wide": [("e17-lift-wide", n) for n in (0, 3)],
    "dive": [(1.4, n) for n in (0, 3)],
    "hand": [(c, n) for c in ("hand-steep", "hand-down", "hand-down2", "hand-track", "hand-roll") for n in (0, 6)],
}
UNIT = {"crash": ("ground hits", "mean s to 3 deg"), "still": ("endless swings", "worst deg off at the end"), "drift": ("rocking legs", "mean deg off"), "steep": ("bank reversals", "mean s to 3 deg"), "wide": ("late legs", "mean s to 2 deg"), "dive": ("late legs", "mean s to 3 deg"), "hand": ("bank reversals", "mean deg off")}


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("law", nargs="*", default=["lift"]); ap.add_argument("-j", type=int, default=8); 
    ap.add_argument("--spread", type=int, metavar="N", help="instead: N flights of one hand card from start speeds +/-5 %, lost flights and rocking per law. One lost flight says nothing: a build is worse only if its rate is")
    ap.add_argument("--card", default="hand-steep"); ap.add_argument("--planes", default="Fighter1"); a = ap.parse_args()
    if a.spread:
        from multiprocessing import Pool
        J = [("spread", l, p, (a.card, .95 + .1 * k / max(1, a.spread - 1))) for l in a.law for p in a.planes.split(",") for k in range(a.spread)]
        with Pool(a.j) as q: R = q.map(job, J, chunksize=4)
        for l in a.law:
            for p in a.planes.split(","):
                v = [r for r in R if r[0][1:3] == (l, p)]; ok = [r for r in v if r[1] is not None]; k = max(1, len(ok))
                print("%-24s %s %-12s lost %d of %d, rocking %.1f s, mean deg off %.1f" % (l, a.card, p, len(v) - len(ok), len(v), sum(r[1] for r in ok) / k, sum(r[2] for r in ok) / k))
        return 0
    J = [(s, l, p, c) for l in a.law for s in CASES for p in sorted(B.PARAMS) for c in CASES[s]]
    if a.j > 1:
        from multiprocessing import Pool
        with Pool(a.j) as q: R = q.map(job, J, chunksize=4)
    else: R = [job(j) for j in J]
    fails = 0
    for l in a.law:
        for s in CASES:
            v = [r for r in R if r[0][:2] == (s, l)]; ok = [r for r in v if r[1] is not None]; n = sum(r[1] for r in ok); by = {}
            for r in ok: by[r[0][2]] = by.get(r[0][2], 0) + r[1]
            over = s in LIMIT and n > LIMIT[s]; fails += over and l == a.law[-1]
            print("%-24s %-5s %s %d of %d flights, %s %.2f%s%s | %s" % (l, s, UNIT[s][0], n, len(v), UNIT[s][1], sum(r[2] for r in ok) / len(ok),
                  "  OVER THE LIMIT %d" % LIMIT[s] if over else "", "  LOST " + ",".join("%s %s" % (r[0][2], r[0][3]) for r in v if r[1] is None) if len(ok) < len(v) else "",
                  " ".join("%s:%d" % (p[:9], k) for p, k in by.items() if k)))
    return int(fails > 0)


if __name__ == "__main__": sys.exit(main())
