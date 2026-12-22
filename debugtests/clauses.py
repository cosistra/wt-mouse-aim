#!/usr/bin/env python3
"""The standard A/B clause set, scored from captures.db. One module instead of a scratch script per batch.

    python debugtests/clauses.py R93                    # every clause table + one verdict line
    python debugtests/clauses.py R93 --ref R91          # + control: arm A v R91 arm A per key-leg
    python debugtests/clauses.py R95 --card bat-x-drift --ref R93:e9v3-pitch-ff-dw-ng   # one card of a battery
    python debugtests/clauses.py R93 --only verdict     # just the verdict line
    python debugtests/clauses.py --selftest             # re-scores R76 R86 R88 R91 against the ledger

What it scores is the clause set B37/B43 pre-registered (pipeline/queue.json), which is what every
analyst rebuilt by hand overnight (scratchpad b18/b34/b41s/osc). Per key (airframe), per leg (segment
tag, `arm` excluded), replicates >= 2 with entry_snapBackM <> 0 (X27: replicate 1 is the anchor),
damage aborts dropped, and CLOCK-flagged captures dropped (index-captures --check's own test). Tail =
tSeg > 5. A stability cell counts only when B's median is past arm A's REPLICATE MAXIMUM plus one print
quantum AND >= ceil(0.75 nB) B replicates are individually past it (B25 tolerance).

  RESP   on UP legs (tag obU*) and on any leg of a card with no obU/obD legs: tail |elevErr| B/A <= 0.6
         on >= 70 % of keys with fleet median <= 0.6, and tail off B/A <= 0.85 on >= 70 %. A
         sustained_turn leg scores body-vertical error instead of world elevErr (X42); both printed.
  HARM   on DOWN legs (obD*): tail |elevErr| and off B <= 1.05x A or <= A + 0.1 deg on every key.
  (1) outP sign crossings past +/-0.05, stickFlipRateP, stickFlipRateR
  (2) tail sd(elevErr), sd(azErr) <= max(1.10 Amax, Amax + 0.005) + 0.01
  (3) tail sd(outP), sd(g) <= 1.10 Amax + 0.005, and no new 0.2-3 Hz outP line (B's peak power > 2x
      A's best within +/-0.07 Hz on >= 3/4 B replicates)
  (4) reversal (legs 2..n, tSeg 0-4): overshootEl/Az <= max(0.3, Amax) + 0.01; peak |outP| tSeg 0-1
      <= Amax + 0.05. Entry (leg 1, tSeg 0-5): peak body-vertical error opposite to arm A's lag
      <= max(0.5, Amax) + 0.01.
  (5) REPORTED, NOT DECIDED (maintainer decision pending, L35/L36): aoaPeakDeg median up > 10 %, AoA
      gate share (aoaGU < 1 or aoaGD < 1) median up > 0.02.
  (6) bank reversals >= 5 deg <= Amax; 0.2-0.5 Hz share of bank power <= Amax + 0.10
      (share counted as 0 when that band's amplitude is under B25_FLOOR = 0.1 deg); 0.5-1.5 Hz bank
      oscillation amplitude (2 sqrt(P)/n, detrended tail) <= Amax + 1.0 deg (B42's key-cell bar).

Verdict: PASS = RESP met, no HARM cell, no (1)-(4)/(6) cell. FAIL(wobble) = RESP met and a stability
cell. FAIL(harm) = RESP met, a HARM cell, stability clean. Without RESP: HARM = any HARM or stability
cell; NULL = every key-leg B within 0.95-1.05x A or +/-0.1 deg; else NO-GAIN. PROVISIONAL appended
when a key has n < 3 on either arm. Batch-specific controls and exposure are printed, never decided:
VOID is the analyst's call against the row's own pre-registration.
"""
import argparse, cmath, importlib.util, math, os, sqlite3, statistics as st, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from scorecard import infer_type, signed_overshoot  # noqa: E402

DB = os.path.join(HERE, "captures.db")
COLS = "segTag,tSeg,elevErr,azErr,off,outP,g,bank,aoa,aoaGU,aoaGD,iPitch".split(",")
C = {k: i for i, k in enumerate(COLS)}
B25_FLOOR = 0.1   # deg: a 0.2-0.5 Hz bank share only means something when there is a band to share. R76
                  # FastBomber1's steady 2.5 deg/s turn read 0.10 -> 0.36 on a 0.02 deg band (bank sd 0.04)
SELFTEST = (("R76", "PASS"), ("R86", "FAIL(wobble)"), ("R88", "FAIL(wobble)"), ("R91", "HARM"))


def _clock_flagged(cx, run):
    spec = importlib.util.spec_from_file_location("index_captures", os.path.join(HERE, "index-captures.py"))
    ic = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(ic)
    return {r[2] for r in ic._clock_flags(cx, run)}


def mean(x): return sum(x) / len(x) if x else float("nan")
def sd(x): return st.pstdev(x) if len(x) > 1 else float("nan")
def bv(r):  # X42: error rotated into the body vertical by the bank
    b = math.radians(r[C["bank"]]); return r[C["azErr"]] * math.sin(b) + r[C["elevErr"]] * math.cos(b)


def crossings(op, thr=0.05):
    s = n = 0
    for v in op:
        z = 1 if v > thr else (-1 if v < -thr else 0)
        if z and s and z != s: n += 1
        if z: s = z
    return n


def bank_reversals(b, thr=5.0):
    if not b: return 0
    n, ext, d = 0, b[0], 0
    for v in b:
        if d >= 0 and v > ext: ext = v
        if d <= 0 and v < ext: ext = v
        if d >= 0 and ext - v >= thr: n += (d != 0); d, ext = -1, v
        elif d <= 0 and v - ext >= thr: n += (d != 0); d, ext = 1, v
    return n


def spectrum(x, fs, fmax=3.0):
    """Detrended DFT power for bins 1..fmax only (the clauses never look higher), plus the total
    half-spectrum power from Parseval so band shares match a full DFT."""
    n = len(x)
    if n < 8: return [], [], 0.0
    xs = range(n); mx = (n - 1) / 2; my = mean(x)
    sxx = sum((a - mx) ** 2 for a in xs) or 1
    b = sum((a - mx) * (y - my) for a, y in zip(xs, x)) / sxx
    x = [y - my - b * (a - mx) for a, y in zip(xs, x)]
    tot = n * sum(v * v for v in x) / 2
    if n % 2 == 0: tot += abs(sum(v if i % 2 == 0 else -v for i, v in enumerate(x))) ** 2 / 2
    f, p = [], []
    for k in range(1, min(n // 2, int(fmax * n / fs)) + 1):
        w = cmath.exp(-2j * math.pi * k / n); z = 1; c = 0
        for v in x: c += v * z; z *= w
        f.append(k * fs / n); p.append(abs(c) ** 2)
    return f, p, tot


def leg_metrics(r, sm, fs_default=15.0):
    tl = [x for x in r if x[1] > 5]; rv = [x for x in r if x[1] <= 4]; r01 = [x for x in r if x[1] <= 1]
    ent = [x for x in r if x[1] <= 5]
    col = lambda rows, k: [x[C[k]] for x in rows]
    fs = (len(tl) - 1) / (tl[-1][1] - tl[0][1]) if len(tl) > 2 and tl[-1][1] > tl[0][1] else fs_default
    op, bk = col(tl, "outP"), col(tl, "bank")
    fo, po, _ = spectrum(op, fs)
    fb, pb, tb = spectrum(bk, fs, 1.5)
    osc = [q for ff, q in zip(fb, pb) if 0.5 <= ff <= 1.5]
    p25 = sum(q for ff, q in zip(fb, pb) if 0.2 <= ff <= 0.5)
    b25amp = math.sqrt(2 * p25) / len(bk) if bk else 0.0
    return dict(
        el=mean([abs(v) for v in col(tl, "elevErr")]), bv=mean([bv(x) for x in tl]),
        az=mean([abs(v) for v in col(tl, "azErr")]), off=mean(col(tl, "off")), outP=mean(op),
        cross=crossings(col(r, "outP")), fp=sm.get("fp") or 0.0, fr=sm.get("fr") or 0.0,
        sdel=sd(col(tl, "elevErr")), sdaz=sd(col(tl, "azErr")), sdop=sd(op), sdg=sd(col(tl, "g")),
        spec=[(a, q) for a, q in zip(fo, po) if 0.2 <= a <= 3],
        ovEl=signed_overshoot(col(rv, "elevErr")) or 0.0, ovAz=signed_overshoot(col(rv, "azErr")) or 0.0,
        pk01=max([abs(v) for v in col(r01, "outP")] or [0.0]),
        entBV=[bv(x) for x in ent],
        aoaPk=max(col(r, "aoa") or [0.0]),
        gate=mean([1.0 if (a < 1 or d < 1) else 0.0 for a, d in zip(col(r, "aoaGU"), col(r, "aoaGD"))]),
        brev=bank_reversals(bk), b25=(p25 / tb if tb and b25amp >= B25_FLOOR else 0.0),
        bosc=(2 * math.sqrt(max(osc)) / len(bk) if osc else 0.0),
        bank=mean([abs(v) for v in bk]), iP=mean(col(tl, "iPitch")), retreat=sm.get("retreat"))


def load(cx, run, card=None):
    """-> legs [(tag, idx, role, type)], M {(af, arm, tag): [(rep, metrics)]}, dropped [(rec, why)]."""
    flagged = _clock_flagged(cx, run)
    # a card flown with no arm (arm_knob NULL) loads as arm A, so it can be a --ref control
    caps = cx.execute("SELECT id, airframe, replicate, coalesce(arm, 0), rec, aborted, coalesce(entry_snapBackM, 0) "
                      "FROM captures WHERE run_tag = ? AND (arm IN (0, 1) OR (arm IS NULL AND arm_knob IS NULL)) "
                      "AND (? IS NULL OR card = ?) ORDER BY rec",
                      (run, card, card)).fetchall()
    M, legs, dropped = {}, {}, []
    for cid, af, rep, arm, rec, ab, snap in caps:
        if ab: dropped.append((rec, af, "aborted")); continue
        if rep is None or rep < 2 or snap == 0: continue          # X27: anchor replicate, never scored
        if rec in flagged: dropped.append((rec, af, "CLOCK")); continue
        segm = {t: dict(i=i, fp=p, fr=q, retreat=rt) for t, i, p, q, rt in cx.execute(
            "SELECT tag, seg_index, stickFlipRateP, stickFlipRateR, retreatDeg FROM segments "
            "WHERE capture_id = ? AND tag <> 'arm'", (cid,))}
        rows = cx.execute(f"SELECT {','.join(COLS)} FROM rows WHERE capture_id = ? AND segTag <> 'arm' "
                          "ORDER BY i", (cid,)).fetchall()
        segs = {}
        for x in rows: segs.setdefault(x[0], []).append(x)
        for tag, r in segs.items():
            if tag not in segm or len(r) < 10: continue
            legs.setdefault(tag, segm[tag]["i"])
            M.setdefault((af, arm, tag), []).append((rep, leg_metrics(r, segm[tag])))
    order = sorted(legs, key=legs.get)
    ob = any(t.startswith(("obU", "obD")) for t in order)
    L = [(t, i, ("DOWN" if t.startswith("obD") else "UP") if ob else "MAIN", infer_type(t)) for i, t in enumerate(order)]
    return L, M, dropped


def cell(A, B, lim_fn):
    """B25 tolerance: None, or (lim, Bmed) when the cell misses."""
    if not A or not B: return None
    lim = lim_fn(max(A)); mb = st.median(B)
    if mb > lim and sum(x > lim for x in B) >= math.ceil(0.75 * len(B)): return lim, mb
    return None


STAB = {
    "(1)": [("cross", lambda m: m), ("fp", lambda m: m + 0.005), ("fr", lambda m: m + 0.005)],
    "(2)": [("sdel", lambda m: max(1.1 * m, m + 0.005) + 0.01), ("sdaz", lambda m: max(1.1 * m, m + 0.005) + 0.01)],
    "(3)": [("sdop", lambda m: 1.1 * m + 0.005), ("sdg", lambda m: 1.1 * m + 0.005)],
    "(6)": [("brev", lambda m: m), ("b25", lambda m: m + 0.10), ("bosc", lambda m: m + 1.0)],
}


def score(cx, run, ref=None, out=print, card=None):
    cards = [r[0] for r in cx.execute("SELECT DISTINCT card FROM captures WHERE run_tag = ? AND arm IN (0, 1)", (run,))]
    if card is None and len(cards) > 1:
        raise SystemExit(f"{run} flew {len(cards)} cards; pick one with --card: {', '.join(sorted(cards))}")
    legs, M, dropped = load(cx, run, card)
    if not M: raise SystemExit(f"{run}: no scored ABBA captures in {DB}")
    keys = sorted({k[0] for k in M})
    med = st.median
    g = lambda af, arm, tag, k: [m[k] for _, m in M.get((af, arm, tag), [])]
    n = {af: (len(M.get((af, 0, legs[0][0]), [])), len(M.get((af, 1, legs[0][0]), []))) for af in keys}
    out(f"=== {run}  legs {' '.join(f'{t}({r})' for t, _, r, _ in legs)}  keys {len(keys)}")
    out("n A v B: " + "  ".join(f"{af} {a}v{b}" for af, (a, b) in n.items()))
    if dropped: out("dropped: " + ", ".join(f"rec {r} {af} {w}" for r, af, w in dropped))
    prov = [af for af, (a, b) in n.items() if min(a, b) < 3]

    # --- responsiveness ----------------------------------------------------------------------------
    resp_legs = [l for l in legs if l[2] in ("UP", "MAIN")]
    resp_ok, ratio_all = True, []
    out("\nRESPONSIVENESS (tail medians, A -> B, x B/A)")
    for tag, _, role, typ in legs:
        prim = "bv" if typ == "sustained_turn" else "el"
        re, ro = [], []
        for af in keys:
            a, b = med(g(af, 0, tag, prim) or [math.nan]), med(g(af, 1, tag, prim) or [math.nan])
            if prim == "bv": a, b = abs(a), abs(b)
            oa, ob = med(g(af, 0, tag, "off") or [math.nan]), med(g(af, 1, tag, "off") or [math.nan])
            ea, eb = med(g(af, 0, tag, "el") or [math.nan]), med(g(af, 1, tag, "el") or [math.nan])
            ba, bb = med(g(af, 0, tag, "bv") or [math.nan]), med(g(af, 1, tag, "bv") or [math.nan])
            re.append(b / a if a else math.nan); ro.append(ob / oa if oa else math.nan)
            ratio_all.append((af, tag, eb, ea))
            out(f"  {tag:12s} {af:14s} |el| {ea:6.2f}->{eb:6.2f} x{eb / ea if ea else math.nan:5.2f}  bodyV {ba:+6.2f}->{bb:+6.2f}"
                f"  off {oa:6.2f}->{ob:6.2f} x{ro[-1]:5.2f}  |az| {med(g(af, 0, tag, 'az') or [math.nan]):.2f}->{med(g(af, 1, tag, 'az') or [math.nan]):.2f}")
        if role in ("UP", "MAIN"):
            k = len(keys); good = [x for x in re if x == x]
            n6 = sum(x <= 0.6 for x in good); n85 = sum(x <= 0.85 for x in ro if x == x)
            ok = good and n6 >= math.ceil(0.7 * k) and med(good) <= 0.6 and n85 >= math.ceil(0.7 * k)
            resp_ok &= bool(ok)
            out(f"  -> {tag} [{prim}] <=0.6x on {n6}/{k} keys, median x{med(good) if good else math.nan:.2f}; off <=0.85x on {n85}/{k}: {'MET' if ok else 'not met'}")
    resp_ok &= bool(resp_legs)

    # --- do-no-harm --------------------------------------------------------------------------------
    harm = []
    for tag, _, role, _ in legs:
        if role != "DOWN": continue
        for af in keys:
            for k in ("el", "off"):
                a, b = med(g(af, 0, tag, k) or [math.nan]), med(g(af, 1, tag, k) or [math.nan])
                if b > 1.05 * a and b > a + 0.1: harm.append(f"{af} {tag} {k} {a:.2f}->{b:.2f} x{b / a:.2f}")
    out(f"\nDO-NO-HARM (DOWN legs, B <= 1.05x A or A + 0.1): {len(harm)} miss(es)")
    for h in harm: out("    " + h)

    # --- stability ---------------------------------------------------------------------------------
    fails = {c: [] for c in ("(1)", "(2)", "(3)", "(4)", "(6)")}
    def put(c, af, tag, k, A, B, f):
        r = cell(A, B, f)
        if r: fails[c].append(f"{af} {tag} {k}: Amax {max(A):.3f} lim {r[0]:.3f} Bmed {r[1]:.3f} B {[round(x, 3) for x in B]}")
    for c, items in STAB.items():
        for af in keys:
            for tag, *_ in legs:
                for k, f in items: put(c, af, tag, k, g(af, 0, tag, k), g(af, 1, tag, k), f)
    for af in keys:
        for tag, i, *_ in legs:
            As, Bs = M.get((af, 0, tag), []), M.get((af, 1, tag), [])
            if not As or not Bs: continue
            hits = []
            for _, mb in Bs:                                   # (3) a new outP line
                if not mb["spec"]: continue
                fb, pb = max(mb["spec"], key=lambda t: t[1])
                ap = max(max([q for ff, q in ma["spec"] if abs(ff - fb) <= 0.07] or [0]) for _, ma in As)
                hits.append((fb, pb > 2 * ap))
            if hits and sum(h for _, h in hits) >= math.ceil(0.75 * len(Bs)):
                fails["(3)"].append(f"{af} {tag} new outP line at {med([f for f, _ in hits]):.2f} Hz")
            if i > 0:                                          # (4) reversal
                put("(4)", af, tag, "ovEl", g(af, 0, tag, "ovEl"), g(af, 1, tag, "ovEl"), lambda m: max(0.3, m) + 0.01)
                put("(4)", af, tag, "ovAz", g(af, 0, tag, "ovAz"), g(af, 1, tag, "ovAz"), lambda m: max(0.3, m) + 0.01)
                put("(4)", af, tag, "pk01", g(af, 0, tag, "pk01"), g(af, 1, tag, "pk01"), lambda m: m + 0.05)
            else:                                              # (4) entry, opposite sign to arm A's lag
                s = 1 if med(g(af, 0, tag, "bv")) >= 0 else -1
                opp = lambda L: [max([-s * v for v in m["entBV"]] + [0.0]) for m in L]
                put("(4)", af, tag, "entry", opp([m for _, m in As]), opp([m for _, m in Bs]), lambda m: max(0.5, m) + 0.01)
    stab_n = sum(len(v) for v in fails.values())
    out("\nSTABILITY (B median v arm A replicate max + quantum, >= 3/4 B reps past it)")
    for c, L in fails.items():
        out(f"  {c}: {len(L)} cell(s)")
        for x in L: out("      " + x)

    info5 = []
    for af in keys:
        for tag, *_ in legs:
            a, b = g(af, 0, tag, "aoaPk"), g(af, 1, tag, "aoaPk")
            if a and b and med(b) > 1.10 * med(a): info5.append(f"{af} {tag} aoaPk {med(a):.2f}->{med(b):.2f}")
            a, b = g(af, 0, tag, "gate"), g(af, 1, tag, "gate")
            if a and b and med(b) > med(a) + 0.02: info5.append(f"{af} {tag} gate share {med(a):.2f}->{med(b):.2f}")
    out(f"  (5) REPORTED ONLY: {len(info5)} cell(s)" + "".join("\n      " + x for x in info5))

    out("\nINFO bank osc amp 0.5-1.5 Hz (deg) A [min-max] -> B, 0.2-0.5 Hz bank share A -> B")
    for af in keys:
        s = []
        for tag, *_ in legs:
            a, b = g(af, 0, tag, "bosc"), g(af, 1, tag, "bosc")
            if a and b: s.append(f"{tag} {med(a):.1f}[{min(a):.1f}-{max(a):.1f}]->{med(b):.1f} sh {med(g(af, 0, tag, 'b25')):.2f}->{med(g(af, 1, tag, 'b25')):.2f}")
        out(f"  {af:14s} " + " | ".join(s))
    rt = [(af, tag, med(g(af, 0, tag, "retreat")), med(g(af, 1, tag, "retreat"))) for af in keys for tag, *_ in legs
          if all(v is not None for v in g(af, 0, tag, "retreat") + g(af, 1, tag, "retreat")) and g(af, 0, tag, "retreat") and g(af, 1, tag, "retreat")]
    if rt: out("INFO retreatDeg A -> B: " + "  ".join(f"{af} {t} {a:.2f}->{b:.2f}" for af, t, a, b in rt if b > a + 0.1) or "INFO retreatDeg: none up > 0.1")

    # --- exposure + control (printed, the analyst decides VOID) ------------------------------------
    for tag, _, role, _ in resp_legs:
        k = sum(1 for af in keys if g(af, 0, tag, "el") and g(af, 1, tag, "el") and med(g(af, 1, tag, "el")) <= 0.9 * med(g(af, 0, tag, "el")))
        out(f"EXPOSURE {tag}: B |el| <= 0.9x A on {k}/{len(keys)} keys")
    if ref:
        ref, _, ref_card = ref.partition(":"); ref_card = ref_card or None
        rl, RM, _ = load(cx, ref, ref_card)
        ok, miss = 0, []
        for (tag, i, *_), (rtag, *_) in zip(legs, rl):
            for af in keys:
                a, r = g(af, 0, tag, "el"), [m["el"] for _, m in RM.get((af, 0, rtag), [])]
                if not a or not r: continue
                a, r = med(a), med(r)
                if 0.9 <= a / r <= 1.1 or abs(a - r) <= 0.3: ok += 1
                else: miss.append(f"{af} {tag} x{a / r:.2f}")
        out(f"CONTROL arm A v {ref} arm A, tail |el| 0.90-1.10x or +/-0.3: {ok}/{ok + len(miss)}" + ("; " + ", ".join(miss) if miss else ""))

    # --- verdict -----------------------------------------------------------------------------------
    if resp_ok:
        v = "FAIL(wobble)" if stab_n else ("FAIL(harm)" if harm else "PASS")
    elif harm or stab_n:
        v = "HARM"
    elif all(eb == eb and (0.95 <= eb / ea <= 1.05 or abs(eb - ea) <= 0.1) for _, _, eb, ea in ratio_all if ea):
        v = "NULL"
    else:
        v = "NO-GAIN"
    why = f"resp {'met' if resp_ok else 'not met'}, harm {len(harm)}, stability " + \
          " ".join(f"{c}{len(L)}" for c, L in fails.items())
    line = f"VERDICT {run}: {v}" + (f" PROVISIONAL (n<3: {', '.join(prov)})" if prov else "") + f"  [{why}]"
    out("\n" + line)
    return v, line


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("run", nargs="?")
    ap.add_argument("--ref", help="control: compare arm A per key-leg to this run's arm A (RUN or RUN:card)")
    ap.add_argument("--card", help="score only this card's captures (a battery run flies six)")
    ap.add_argument("--only", choices=["verdict"])
    ap.add_argument("--db", default=DB)
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    cx = sqlite3.connect(f"file:{a.db}?mode=ro", uri=True)
    if a.selftest:
        bad = 0
        for run, want in SELFTEST:
            got, line = score(cx, run, out=lambda *_: None)
            ok = got == want; bad += not ok
            print(f"{'PASS' if ok else 'FAIL'} {run}: got {got}, ledger {want}   {line.split('  [')[1][:-1]}")
        sys.exit(1 if bad else 0)
    if not a.run: ap.error("give a run tag, or --selftest")
    if a.only: print(score(cx, a.run, a.ref, out=lambda *_: None, card=a.card)[1])
    else: score(cx, a.run, a.ref, card=a.card)


if __name__ == "__main__":
    main()
