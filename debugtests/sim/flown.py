#!/usr/bin/env python3
"""Scores replayed marker motion (cards/hand-*.json) per FLIGHT, shipped law against the lever arm.

    python debugtests/sim/flown.py R111 [hand-steep:fineHS2a,obUR73hs2b]    # optional: per-airframe mean error on those legs

Rocking seconds are stall.oscillation's; reversals are bank swings of 15 deg or more; mean error is over the rows. A per-leg
count flags the bank changes the marker itself asks for (LAW-LEDGER L60), so totals are compared instead. Replicate 1, aborted
and CLOCK-flagged captures are dropped, as in stall.py; `n` is flights scored in the smaller arm of the thinnest airframe.
"""
import os, sqlite3, sys
from collections import defaultdict
from multiprocessing import Pool
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.dirname(HERE)]
import clauses, stall as Z
from moves import reversals
K = "segTag,t,off,elevErr,azErr,bank,rollRate,spd,posX,posY,posZ,tBankE,outR,outP,bWt,aoa".split(",")


def con(): return sqlite3.connect("file:%s?mode=ro" % clauses.DB.replace("\\", "/"), uri=True)


def score(a):
    i, af, card, arm = a; by = defaultdict(list); osc = sw = 0; off = {}
    for x in con().execute("select %s from rows where capture_id=? order by i" % ",".join(K), (i,)):
        d = dict(zip(K, x))
        if d["segTag"] and d["segTag"] != "arm": by[d["segTag"]].append(d)
    for t, r in by.items():
        for s in Z.stretches(r):
            u = Z.unfold(s); osc += sum(z[0] for z in Z.oscillation(s, u)); sw += reversals(u, 15.) if u else 0
        off[t] = (sum(abs(x["off"]) for x in r), len(r))
    return (card, af, arm), osc, sw, off


def main():
    tag = sys.argv[1]; legs = [a.split(":") for a in sys.argv[2:]]
    cx = con(); bad = clauses._clock_flagged(cx, tag)
    J = [x[:4] for x in cx.execute("SELECT id, airframe, card, arm, rec FROM captures WHERE run_tag = ? AND arm IN (0, 1) AND aborted = 0 "
                                   "AND replicate > 1 AND coalesce(entry_snapBackM, 0) <> 0", (tag,)) if x[4] not in bad]
    with Pool(8) as p: R = p.map(score, J, chunksize=4)
    g = defaultdict(list)
    for k, *v in R: g[k].append(v)
    mean = lambda v: sum(v) / len(v)
    def err(v, t=None): o = [x for f in v for q, x in f[2].items() if not t or q in t]; return sum(x[0] for x in o) / max(1, sum(x[1] for x in o))
    for c in sorted({k[0] for k in g}):
        A = [a for a in sorted({k[1] for k in g if k[0] == c}) if g[c, a, 0] and g[c, a, 1]]
        m = lambda f: [mean([f(g[c, a, arm]) for a in A]) for arm in (0, 1)]
        print("%-13s n>=%d of %d airframes | rocking s %.2f > %.2f | reversals %.2f > %.2f | mean error %.1f > %.1f deg" % (c, min(len(g[c, a, q]) for a in A for q in (0, 1)), len(A),
              *m(lambda v: mean([x[0] for x in v])), *m(lambda v: mean([x[1] for x in v])), *m(err)))
        print("   reversals", " ".join("%s %.1f>%.1f" % (a[:8], *[mean([x[1] for x in g[c, a, q]]) for q in (0, 1)]) for a in A))
        print("   rocking s", " ".join("%s %.1f>%.1f" % (a[:8], *[mean([x[0] for x in g[c, a, q]]) for q in (0, 1)]) for a in A))
        for t in (l[1].split(",") for l in legs if l[0] == c):
            for x in t: print("   %-10s" % x, " ".join("%s %.1f>%.1f" % (a[:8], *[err(g[c, a, q], [x]) for q in (0, 1)]) for a in A))


if __name__ == "__main__": main()
