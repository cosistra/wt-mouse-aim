#!/usr/bin/env python3
"""Scores a run of the LiftVectorLaw development cards against their pass limits, one line per clause: arm A (shipped) v arm B (lever).

    python debugtests/liftscore.py R145 [--db debugtests/captures.db]
    python debugtests/liftscore.py --selftest

It picks the clauses from the cards the run flew: hand-* (replayed hand moves), e17-lift-* (standard), flick-down, lift-fast.
The limits are the ones of pipeline rows B79, B84, B85 and B86. The official battery is not scored here: harness/battery.py.
Replicate 1, aborted and CLOCK-flagged captures are dropped. It reports; the row's own pre-registration decides, and a control
against an older run is the analyst's.
"""
import argparse, math, os, sqlite3, statistics as st, sys
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, "sim")]
import clauses as cl, stall as Z
import flown

INV_DEG, ARRIVE_DEG = 100.0, 3.0
HAND_INV = {"hand-down": "obDR17hd3b", "hand-down2": "obDL12he2b"}   # the legs that ended upside down (LAW-LEDGER L75)
mean = lambda v: sum(v) / len(v) if v else math.nan
short = lambda af: af[:8]


def con(): return sqlite3.connect("file:%s?mode=ro" % cl.DB.replace("\\", "/"), uri=True)


def inverted(off, bank, t):
    """Seconds past INV_DEG of bank after first coming within ARRIVE_DEG, arrival time, whether the leg ends that way, and its last bank. `bank` must
    be continuous: atan2(azErr, elevErr) - phi means nothing on the target, and a stale reading once counted as 4 s (L76)."""
    k = next((i for i, x in enumerate(off) if x < ARRIVE_DEG), None)
    if k is None: return None
    up = [abs((b + 180) % 360 - 180) > INV_DEG for b in bank]
    return sum(t[i + 1] - t[i] for i in range(k, len(t) - 1) if up[i]), t[k] - t[0], up[-1], abs((bank[-1] + 180) % 360 - 180)


def legs(run, card, tags):
    """{(airframe, arm, tag): [rows]} of the scored captures, for what stall.load does not keep."""
    cx = con(); bad = cl._clock_flagged(cx, run); out = {}; K = flown.K + ["ffP"]
    for i, af, arm, rec in cx.execute("SELECT id, airframe, arm, rec FROM captures WHERE run_tag=? AND card=? AND arm IN (0,1) AND aborted=0 AND replicate>1", (run, card)).fetchall():
        if rec in bad: continue
        for tag in tags:
            r = [dict(zip(K, x)) for x in cx.execute("SELECT %s FROM rows WHERE capture_id=? AND segTag=? ORDER BY i" % ",".join(K), (i, tag))]
            if len(r) > 5: out.setdefault((af, arm, tag), []).append(r)
    return out


def inv(rows): return {k: [q for r in v if (q := inverted([x["off"] for x in r], Z.unfold(r), [x["t"] for x in r]))] for k, v in rows.items()}


def flight(a):
    cl.DB = a[4]; return flown.score(a[:4])


def loaded(a):
    cl.DB = a[2]; return a[1], Z.load(con(), a[0], a[1])


class Report:
    def __init__(s): s.miss = []
    def __call__(s, ok, name, text):          # a clause that found nothing to score must fail: pass a falsy `ok`
        print("  %-4s %-9s %s" % ("PASS" if ok else "MISS", name, text))
        if not ok: s.miss.append(name)


def ratio(b, a): return b / a if a else (1.0 if not b else math.inf)


def hand(run, cards, pool, say):
    cx = con(); bad = cl._clock_flagged(cx, run)
    J = [x[:4] + (cl.DB,) for x in cx.execute("SELECT id, airframe, card, arm, rec FROM captures WHERE run_tag=? AND arm IN (0,1) AND aborted=0 AND replicate>1 "
         "AND coalesce(entry_snapBackM,0)<>0 AND card LIKE 'hand-%'", (run,)) if x[4] not in bad]
    g = {}
    for k, *v in pool.map(flight, J, chunksize=4): g.setdefault(k, []).append(v)
    def err(v, only=None):
        o = [x for f in v for t, x in f[2].items() if not only or t in only]; return sum(x[0] for x in o) / max(1, sum(x[1] for x in o))
    for c in cards:
        A = [a for a in sorted({k[1] for k in g if k[0] == c}) if (c, a, 0) in g and (c, a, 1) in g]
        per = lambda f: {a: (f(g[c, a, 0]), f(g[c, a, 1])) for a in A}
        rock, rev, off = per(lambda v: mean([x[0] for x in v])), per(lambda v: mean([x[1] for x in v])), per(err)
        m = lambda d: (mean([v[0] for v in d.values()]), mean([v[1] for v in d.values()]))
        for name, d, lim in (("rocking", rock, 1.0), ("reversals", rev, 1.1), ("error", off, 1.05)):
            a, b = m(d); say(b <= lim * a + 1e-9, name, "%-11s %.2f > %.2f (%.2fx, limit %.2fx)  worst: %s" % (c, a, b, ratio(b, a), lim,
                ", ".join("%s %.1f>%.1f" % (short(k), *d[k]) for k in sorted(d, key=lambda k: d[k][0] - d[k][1])[:3])))
        w = {a: v for a, v in rock.items() if v[1] - v[0] > 1.0}
        say(not w, "plane", "%-11s rocks more than 1 s longer: %s" % (c, ", ".join("%s %.1f>%.1f" % (short(a), *v) for a, v in w.items()) or "none"))
        if c == "hand-steep":
            d = per(lambda v: mean([err(v, [t]) for t in ("fineHS2a", "obUR73hs2b")])); q = {a: ratio(v[1], v[0]) for a, v in d.items()}
            f = [a for a in ("Fighter1", "Multirole1", "SmallFighter1") if q.get(a, 0) > 1.1]
            say(not f and sum(x <= 1.1 for x in q.values()) >= .8 * len(q), "sweep", "%-11s %d of %d within 1.10x; above: %s" % (c, sum(x <= 1.1 for x in q.values()), len(q), ", ".join("%s %.2fx" % (short(a), x) for a, x in q.items() if x > 1.1) or "none"))
        if c in HAND_INV:
            v = [x for k, xs in inv(legs(run, c, [HAND_INV[c]])).items() if k[1] == 1 for x in xs]
            print("  ---- inverted  %-11s lever %.2f s after arriving, still past %.0f deg at the end %d of %d, those at %.0f deg (compare with the last build)" % (c, mean([x[0] for x in v]), INV_DEG, sum(x[2] for x in v), len(v), mean([x[3] for x in v if x[2]] or [0])))


def steps(run, cards, pool, say):
    L = dict(pool.map(loaded, [(run, c, cl.DB) for c in cards]))
    bad = []
    for c, (_, M, F, _) in L.items():
        for (af, arm, tag), b in F.items():
            a = F.get((af, 0, tag))
            if arm != 1 or not a or tag.startswith("arm"): continue
            o, w = [(mean([x[k] for x in a]), mean([x[k] for x in b])) for k in ("osc", "wal")]
            if o[1] - o[0] > 1 or w[1] - w[0] > 1: bad.append((min(len(a), len(b)) >= 3, "%s %s %s rocking %.1f>%.1f s, slow swings %.1f>%.1f, n %d/%d" % (short(af), c, tag, *o, *w, len(a), len(b))))
    scored = sum(1 for _, _, F, _ in L.values() for k in F if k[1] == 1 and (k[0], 0, k[2]) in F and not k[2].startswith("arm"))
    say(scored and not any(x[0] for x in bad), "rocking", "%d legs scored; over the limit: " % scored + ("; ".join(t + ("" if n else " (too few, reported only)") for n, t in bad) or "none"))
    def t2(c, af, arm, role):
        v = [st.median([m["T2"] for m in M]) for (a, r, t), M in L[c][1].items() if a == af and r == arm and M and M[0]["role"] == role]; return mean(v)
    for c in cards:
        M = L[c][1]; A = sorted({k[0] for k in M if (k[0], 0, k[2]) in M and (k[0], 1, k[2]) in M})
        if c in ("e17-lift-28", "flick-down"):
            for role, lim in (("DOWN", .75), ("UP", 1.1)):
                d = {a: (t2(c, a, 0, role), t2(c, a, 1, role)) for a in A}; d = {a: v for a, v in d.items() if v[0] == v[0] and v[1] == v[1]}
                over = [a for a, v in d.items() if v[1] > max(1.1 * v[0], v[0] + .3)]; n = sum(ratio(v[1], v[0]) <= lim for v in d.values())
                say(d and not over and (role == "UP" or c == "flick-down" or n >= .7 * len(d)), role.lower(), "%-11s time to 2 deg %.2f > %.2f s; %d of %d within %.2fx; worst: %s" % (c, mean([v[0] for v in d.values()]), mean([v[1] for v in d.values()]), n, len(d), lim,
                    ", ".join("%s %.2fx" % (short(a), ratio(d[a][1], d[a][0])) for a in sorted(d, key=lambda a: -ratio(d[a][1], d[a][0]))[:3])))
        if c == "e17-lift-28":
            s = [sum(m["stall"] for (a, r, t), v in M.items() if r == arm for m in v if m["role"] == "DOWN") for arm in (0, 1)]
            say(s[0] and s[1] <= .4 * s[0] + 1e-9, "stall", "%-11s seconds not closing, down legs: %.2fx (limit 0.40x)" % (c, ratio(s[1], s[0])))
        if c == "e17-lift-r45c":
            F = L[c][2]; d = {a: tuple(st.median([x["off"] for x in F[a, r, "turn360r45clv"]]) for r in (0, 1)) for a in sorted({k[0] for k in F}) if (a, 0, "turn360r45clv") in F and (a, 1, "turn360r45clv") in F}
            ok = [a for a, v in d.items() if v[1] <= max(1.1 * v[0], v[0] + .2)]
            say(d and len(ok) >= .9 * len(d), "corner", "%-11s %d of %d within 1.10x or +0.2 deg; not: %s" % (c, len(ok), len(d), ", ".join("%s %.2f>%.2f" % (short(a), *d[a]) for a in d if a not in ok) or "none"))
        if c in ("e17-lift-wide", "lift-fast"):
            d = {a: tuple(sum(st.median([m["T2"] for m in M[a, r, t]]) for (x, y, t) in M if x == a and y == 0 and (a, 1, t) in M) for r in (0, 1)) for a in A}
            tot = ratio(sum(v[1] for v in d.values()), sum(v[0] for v in d.values())); lim = 1.0 if c == "e17-lift-wide" else .9
            over = [a for a, v in d.items() if c == "lift-fast" and ratio(v[1], v[0]) > 1.1]
            say(d and tot <= lim and not over, "total", "%-11s time to 2 deg over all legs %.2fx (limit %.2fx); worst: %s" % (c, tot, lim, ", ".join("%s %.2fx" % (short(a), ratio(d[a][1], d[a][0])) for a in sorted(d, key=lambda a: -ratio(d[a][1], d[a][0]))[:3])))
        if c == "lift-fast":
            q = {}
            for (af, arm, _), v in legs(run, c, ["obDR60lw"]).items():
                if arm: q[af] = mean([sum(abs(a["ffP"] - b["ffP"]) >= .3 for a, b in zip(r, r[1:])) for r in v])
            say(mean(list(q.values())) <= 1, "chatter", "%-11s jumps of 0.3 stick per flight, fleet %.1f (limit 1); worst: %s" % (c, mean(list(q.values())), ", ".join("%s %.1f" % (short(a), q[a]) for a in sorted(q, key=lambda a: -q[a])[:3])))
        if c == "flick-down":
            v = inv(legs(run, c, sorted({k[2] for k in L[c][2] if k[2].startswith("obD")}))); B = [x for k, xs in v.items() if k[1] for x in xs]; S = [x for k, xs in v.items() if not k[1] for x in xs]
            end = sorted({k[0] for k, xs in v.items() if k[1] and xs and 2 * sum(x[2] for x in xs) >= len(xs)})
            say(mean([x[0] for x in B]) <= 1.5 and not end, "inverted", "%-11s %.2f s after arriving; still so at the end in half the flights: %s" % (c, mean([x[0] for x in B]), ", ".join(end) or "none"))
            a, b = mean([x[1] for x in S]), mean([x[1] for x in B]); say(b <= .9 * a, "arrive", "%-11s 3 deg reached at %.2f > %.2f s" % (c, a, b))


def safety(run, say):
    cx = con(); q = lambda s: cx.execute(s, (run,)).fetchall()
    ab = q("SELECT c.airframe, c.card, c.arm, c.stop, (SELECT max(t)-min(t) FROM rows WHERE capture_id=c.id) FROM captures c WHERE run_tag=? AND aborted=1")
    p = {(x[0], x[1], x[2]): x[3] for x in q("SELECT c.airframe, c.card, c.arm, max(abs(s.aoaPeakDeg)) FROM captures c JOIN segments s ON s.capture_id=c.id WHERE run_tag=? AND arm IN (0,1) GROUP BY 1,2,3") if x[3] is not None}
    a, b = [sum(x[2] == k for x in ab) for k in (0, 1)]
    say(p and b <= a + 1, "aborts", "%d > %d; later than 2 s after spawning: %s" % (a, b, ", ".join("%s %s arm %s at %.0f s" % (short(x[0]), x[1], "AB"[x[2] or 0], x[4]) for x in ab if (x[4] or 0) > 2) or "none"))
    w = [k for k, v in p.items() if k[2] == 1 and v > 35 >= p.get((k[0], k[1], 0), 0)]
    say(p and not w, "alpha", "past 35 deg in B only: %s; highest in B %.0f deg" % (", ".join("%s %s" % (short(k[0]), k[1]) for k in w) or "none", max([v for k, v in p.items() if k[2] == 1], default=math.nan)))


def selftest():
    t = [i * .1 for i in range(41)]; off = [10 - 3 * x for x in t]      # within 3 deg from 2.4 s on
    sec, at, end, _ = inverted(off, [180.] * 41, t); assert abs(at - 2.4) < .01 and abs(sec - 1.6) < .01 and end
    assert inverted(off, [-190.] * 30 + [-355.] * 11, t)[2] is False    # rolled the long way round is upright again
    assert inverted([9.] * 41, [180.] * 41, t) is None and ratio(0, 0) == 1 and ratio(1, 0) == math.inf
    print("ok  liftscore")


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0]); ap.add_argument("run", nargs="?"); ap.add_argument("--db", default=cl.DB); ap.add_argument("--jobs", type=int, default=6); ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: return selftest()
    if not a.run or not os.path.isfile(a.db): ap.error("give a run tag, and --db if captures.db is not beside this script")
    cl.DB = os.path.abspath(a.db); say = Report(); cards = [r[0] for r in con().execute("SELECT DISTINCT card FROM captures WHERE run_tag=? AND arm IN (0,1) ORDER BY 1", (a.run,))]
    H = [c for c in cards if c.startswith("hand-")]; S = [c for c in cards if c.startswith("e17-lift-") or c in ("flick-down", "lift-fast")]
    if not H + S: ap.error("%s flew no card this scores (%s)" % (a.run, ", ".join(cards) or "no captures"))
    print("=== %s: %s   shipped > lever" % (a.run, ", ".join(H + S)))
    with Pool(a.jobs) as p:
        if H: hand(a.run, H, p, say)
        if S: steps(a.run, S, p, say)
    safety(a.run, say); print("RESULT: " + ("every clause passes" if not say.miss else "%d missed: %s" % (len(say.miss), ", ".join(say.miss))))


if __name__ == "__main__": main()
