"""The product scorecard: one fixed table per batch, against the maintainer's requirement.

"Most responsive airplane, in a stable fashion that doesn't wobble." Every pipeline batch reports
these same columns for its control (or for one arm of an A/B) against the 0.35 baseline R48+R49, so
installments compare with each other and not only with their own A arm.

  responsiveness: settleTime95 (s), terminalOffDeg (deg at leg end), mean |azErr| / |elevErr| after tSeg 4
  stability:      stickFlipRateP/R/Y (/s), overshootDeg, wobble episodes (outP+outR+outY+bank)

    python debugtests/product-scorecard.py R54 --card e7-yaw-int --arm 1
    python debugtests/product-scorecard.py R54 --card e7-yaw-int --arm 0 --base R48,R49 --base-card oblique-6-c

Cells print run/base ratios: < 1 is better on every column. Replicate 1 is excluded (X27).
"""
import argparse, os, sqlite3, statistics, sys

DB = os.path.join(os.path.dirname(os.path.abspath(__file__)), "captures.db")
SEG = ["settleTime95", "terminalOffDeg", "overshootDeg", "stickFlipRateP", "stickFlipRateR",
       "stickFlipRateY", "wob"]
ROW = ["az", "el"]
COLS = ["settleTime95", "terminalOffDeg", "az", "el", "overshootDeg",
        "stickFlipRateP", "stickFlipRateR", "stickFlipRateY", "wob"]


def where(runs, card, arm):
    w = (f"c.run_tag IN ({','.join('?' * len(runs))}) AND c.card = ? AND c.replicate > 1 "
         f"AND IFNULL(c.aborted,0) = 0")
    a = list(runs) + [card]
    if arm is not None:
        w += " AND c.arm = ?"; a.append(arm)
    return w, a


def measure(cx, runs, card, arm):
    """{airframe: {col: value}} — segment medians and tail row means."""
    w, a = where(runs, card, arm)
    out = {}
    q = (f"SELECT c.airframe, s.settleTime95, s.terminalOffDeg, s.overshootDeg, s.stickFlipRateP, "
         f"s.stickFlipRateR, s.stickFlipRateY, IFNULL(s.wobbleEpisodesOutP,0)+IFNULL(s.wobbleEpisodesOutR,0)"
         f"+IFNULL(s.wobbleEpisodesOutY,0)+IFNULL(s.wobbleEpisodesBank,0) "
         f"FROM segments s JOIN captures c ON c.id = s.capture_id WHERE {w} AND s.type <> 'arm' "
         f"AND IFNULL(s.excluded,0) = 0")
    acc = {}
    for af, *v in cx.execute(q, a):
        d = acc.setdefault(af, {k: [] for k in SEG})
        for k, x in zip(SEG, v):
            if x is not None: d[k].append(float(x))
    for af, d in acc.items():
        out[af] = {k: statistics.median(x) if x else None for k, x in d.items()}
    q = (f"SELECT c.airframe, AVG(ABS(r.azErr)), AVG(ABS(r.elevErr)) FROM rows r JOIN captures c "
         f"ON c.id = r.capture_id WHERE {w} AND r.tSeg > 4 AND r.segTag <> 'arm' GROUP BY c.airframe")
    for af, az, el in cx.execute(q, a):
        out.setdefault(af, {}).update(az=az, el=el)
    return out


def ratio(x, b):
    if x is None or b is None: return None
    if b == 0: return 1.0 if x == 0 else float("inf")
    return x / b


def table(run, base):
    lines = ["airframe        " + " ".join(f"{c[:9]:>9}" for c in COLS)]
    rs = {c: [] for c in COLS}
    for af in sorted(run):
        cells = []
        for c in COLS:
            r = ratio(run[af].get(c), base.get(af, {}).get(c))
            if r is not None and r != float("inf"): rs[c].append(r)
            cells.append(f"{r:9.2f}" if r is not None else "        -")
        lines.append(f"{af:<15} " + " ".join(cells))
    med = {c: statistics.median(v) for c, v in rs.items() if v}
    lines.append("MEDIAN          " + " ".join(f"{med[c]:9.2f}" if c in med else "        -" for c in COLS))
    resp = [med[c] for c in ("settleTime95", "terminalOffDeg", "az", "el") if c in med]
    stab = [med[c] for c in ("overshootDeg", "stickFlipRateP", "stickFlipRateR", "stickFlipRateY") if c in med]
    lines.append(f"responsiveness x{statistics.median(resp):.2f}  stability x{statistics.median(stab):.2f}"
                 "  (vs base; < 1 better)" if resp and stab else "not enough data")
    return lines


def selftest():
    b = {"A": {c: 1.0 for c in COLS}}
    r = {"A": dict(b["A"], az=0.5, stickFlipRateY=2.0)}
    t = table(r, b)
    assert "0.50" in t[1] and "2.00" in t[1], t
    assert ratio(0, 0) == 1.0 and ratio(None, 1) is None
    print("selftest OK")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("run", nargs="?")
    ap.add_argument("--card", default="oblique-6-c")
    ap.add_argument("--arm", type=int)
    ap.add_argument("--base", default="R48,R49")
    ap.add_argument("--base-card", help="default: --card")
    ap.add_argument("--base-arm", type=int)
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: return selftest()
    if not a.run: ap.error("run tag required")
    cx = sqlite3.connect("file:%s?mode=ro" % str(DB).replace("\\", "/"), uri=True)
    run = measure(cx, [a.run], a.card, a.arm)
    base = measure(cx, a.base.split(","), a.base_card or a.card, a.base_arm)
    if not run: sys.exit(f"no scored captures for {a.run} / {a.card} / arm {a.arm}")
    print(f"{a.run} {a.card}{'' if a.arm is None else ' arm ' + str(a.arm)}  vs  {a.base} {a.base_card or a.card}")
    print("\n".join(table(run, base)))


if __name__ == "__main__":
    main()
