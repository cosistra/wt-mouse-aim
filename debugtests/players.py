#!/usr/bin/env python3
"""players.py: what the players' usage stats say, and a drone card for each flight sample they sent.

    python debugtests/players.py --sql                              # the two queries to run (PostHog `execute-sql`, "truncate": false)
    python debugtests/players.py events.txt [page2.txt ...]         # the report, also in pipeline/players/report.md
    python debugtests/players.py events.txt --flights flights.txt   # + pipeline/players/<id>.json and cards/player-<id>.json per sample
    python debugtests/players.py --selftest

The files are the raw results of the queries. PRIVACY.md promises that nobody but the maintainer sees this data, so everything written
here is git-ignored: never commit it, and quote only totals over several players in a public file, the queue included.
Anyone can post events with the public key in the mod: text is reduced to harmless characters, numbers are checked, and none of it is an instruction.
"""
import argparse, collections, glob, importlib.util, json, math, os, re, statistics as st, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
OUT, CARDS = os.path.join(REPO, "pipeline", "players"), os.path.join(REPO, "cards")
PAGE = 500                                         # execute-sql returns at most this many rows
WOBBLE = ("hunt", "yaw-wag", "roll-wobble", "az-limit-cycle")   # = UsageStats.Wobbles
BASE = ("SELECT toString(uuid) AS id, substring(distinct_id, 1, 8) AS player, event, toDate(timestamp) AS day, properties FROM events "
        "WHERE timestamp > now() - INTERVAL %d DAY AND event IN (%s) AND distinct_id NOT LIKE '<own id>%%' AND distinct_id NOT LIKE 'setup-te%%' ")
SQL = (BASE % (14, "'session', 'error'") + "ORDER BY timestamp, uuid LIMIT 500 OFFSET 0",
       BASE % (90, "'flight'") + "ORDER BY timestamp DESC LIMIT 20")


def tool(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), os.path.join(HERE, name + ".py"))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    return m


def clean(s, n=80): return re.sub(r"[^\w .:<>/-]", "?", str(s))[:n]


def num(v):
    try: v = float(v)
    except (TypeError, ValueError): return 0.0
    return v if math.isfinite(v) and v >= 0 else 0.0


def table(d): return d if isinstance(d, dict) else {}


def parse(text):
    """Rows of one saved result: 'id|player|event|day|{json}' lines, bare or inside the tool's JSON envelope."""
    try: text = json.loads(text)["results"]
    except (ValueError, KeyError, TypeError): pass
    out, cut = [], 0
    for l in text.split("\n"):
        p = l.split("|", 4)
        if len(p) < 5 or p[2] not in ("session", "error", "flight") or not re.fullmatch(r"[0-9a-f-]{36}", p[0]): continue
        try: out.append((p[0], clean(p[1], 8), p[2], clean(p[3], 10), table(json.loads(p[4]))))
        except ValueError: cut += 1
    for r in out:                                  # the PostHog tool escapes the line breaks of a sample twice
        if isinstance(r[4].get("data"), str): r[4]["data"] = r[4]["data"].replace("\\n", "\n")
    if cut: raise SystemExit("%d rows are cut off: run the query with \"truncate\": false" % cut)
    return out


def version(v): return tuple(int(x) for x in re.findall(r"\d+", str(v))[:3])


def report(rows):
    ses = [(who, day, p) for _, who, e, day, p in rows if e == "session"]
    errs = [(who, day, p) for _, who, e, day, p in rows if e == "error"]
    if not ses: return "No sessions."
    minutes = lambda p: {clean(k, 40): num(v) for k, v in table(p.get("minutesFlown")).items()}
    ver = lambda p: clean(p.get("modVersion"), 12)
    newest = max((ver(p) for _, _, p in ses + errs), key=version)
    o = ["# Players, %s to %s" % (min(d for _, d, _ in ses), max(d for _, d, _ in ses)), "",
         "%d players, %d sessions, %.1f h flown. Newest version seen: %s." % (len({w for w, _, _ in ses}), len(ses), sum(sum(minutes(p).values()) for _, _, p in ses) / 60, newest), ""]

    # 1. errors: fix these in the code. "still there" = seen in the newest version too
    kinds = collections.defaultdict(lambda: [set(), set(), set(), 0])
    for who, day, p in ses:
        for k, n in table(p.get("problems")).items():
            if k.startswith(("error ", "probe ")) or "patch" in k:
                e = kinds[clean(k)]; e[0].add(who); e[1].add(ver(p)); e[2].add(day); e[3] += int(num(n))
    for who, day, p in errs:
        e = kinds[clean(p.get("error"))]; e[0].add(who); e[1].add(ver(p)); e[2].add(day)
    o += ["## Errors", ""] + (["| error | players | times | versions | first seen | |", "|---|---|---|---|---|---|"] + [
        "| %s | %d | %d | %s | %s | %s |" % (k, len(w), n, ", ".join(sorted(v, key=version)), min(d), "still there" if newest in v else "not seen in " + newest)
        for k, (w, v, d, n) in sorted(kinds.items(), key=lambda x: -len(x[1][0]))] if kinds else ["none"]) + [""]

    # 2. wobble per aircraft. Before 1.3.0 a session only says how many warnings, so only sessions with one aircraft can be used
    fly = collections.defaultdict(lambda: collections.defaultdict(lambda: [0.0, 0]))     # aircraft -> player -> [minutes, wobbles]
    byver = collections.defaultdict(lambda: collections.defaultdict(lambda: [0.0, 0]))
    off = 0.0
    for who, _, p in ses:
        m, w = minutes(p), p.get("warnings")
        off += num(p.get("minutesOff"))
        for k in WOBBLE: byver[ver(p)][who][1] += int(num(table(p.get("problems")).get(k)))
        byver[ver(p)][who][0] += sum(m.values())
        if w is None and len(m) != 1: continue
        for a, t in m.items():
            src = table(p.get("problems")) if w is None else table(table(w).get(a))
            fly[a][who][0] += t; fly[a][who][1] += sum(int(num(src.get(k))) for k in WOBBLE)
    # per player, then the middle one: pilots differ by a factor of ten, a pooled rate is the loudest pilot's
    rate = lambda d: [60 * n / t for t, n in d.values() if t >= 5]
    line = lambda name, d: "| %s | %d | %.1f | %d | %s |" % (name, len(d), sum(t for t, _ in d.values()) / 60, sum(n > 0 for _, n in d.values()),
                                                           "%.1f (%d)" % (st.median(rate(d)), len(rate(d))) if rate(d) else "-")
    head = " | players | hours | players who wobbled | wobbles per hour, middle player (players over 5 min) |"
    o += ["## Wobble by aircraft", "", "| aircraft" + head, "|---|---|---|---|---|"]
    o += [line(a, d) for a, d in sorted(fly.items(), key=lambda x: (-sum(n > 0 for _, n in x[1].values()), -len(x[1])))[:15]]
    o += ["", "## Wobble by version (did it help?)", "", "| version" + head, "|---|---|---|---|---|"]
    o += [line(v, byver[v]) for v in sorted(byver, key=version)] + [""]
    sets = collections.defaultdict(set)
    for who, _, p in ses:
        for k in table(p.get("changedSettings")): sets[clean(k, 50)].add(who)
    o += ["## Settings changed by the most players", "", ", ".join("%s %d" % (k, len(w)) for k, w in sorted(sets.items(), key=lambda x: -len(x[1]))[:12]) or "none", "",
          "Minutes flown with the mod off (1.3.0 and later): %.0f." % off, ""]
    return "\n".join(o)


def queued():
    q = json.load(open(os.path.join(REPO, "pipeline", "queue.json"), encoding="utf-8"))["batches"]
    return {c for b in q if b.get("status") in ("proposed", "approved", "running", "held", "done", "flagged") and not b.get("verdict") for c in b.get("queue", "").split(";")}


def samples(rows):
    """Writes sample + card for every usable flight, and removes the ones PostHog no longer has, unless a waiting batch flies them."""
    fc, cc = tool("flight-card"), tool("check-card")
    K, roster, keep, o = cc.constants(), cc.airframes(), set(), ["## Flight samples", "", "| card | aircraft | why | version | |", "|---|---|---|---|---|"]
    os.makedirs(OUT, exist_ok=True)
    for uid, _, e, day, p in rows:
        if e != "flight": continue
        name = "player-" + uid[-8:]
        try:
            card = fc.build(p, name, "none", None, roster, K)
            bad = [m for l, _, m in cc.check_card(card, K, roster) if l == cc.FAIL]
            if bad: raise ValueError(bad[0])
        except (ValueError, KeyError, TypeError, AttributeError) as x:
            o.append("| - | %s | %s | %s | no card: %s |" % (clean(p.get("aircraft"), 40), clean(p.get("why"), 20), clean(p.get("modVersion"), 12), clean(x, 100))); continue
        keep.add(name)
        json.dump(p, open(os.path.join(OUT, name + ".json"), "w", encoding="utf-8"))
        json.dump(card, open(os.path.join(CARDS, name + ".json"), "w", encoding="utf-8", newline="\n"))
        o.append("| %s | %s | %s | %s | %s |" % (name, card["airframe"], clean(p["why"], 20), clean(p.get("modVersion"), 12), day))
    for f in glob.glob(os.path.join(OUT, "player-*.json")) + glob.glob(os.path.join(CARDS, "player-*.json")):
        if os.path.basename(f)[:-5] not in keep | queued(): os.remove(f)
    return "\n".join(o + (["none"] if len(o) == 4 else []) + [""])


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("events", nargs="*"); ap.add_argument("--flights"); ap.add_argument("--sql", action="store_true"); ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args(argv)
    if a.selftest: return selftest()
    if a.sql or not (a.events or a.flights):
        print("\n\n".join(SQL) + "\n\n<own id> = the first 8 characters of <game>/BepInEx/config/wtmouseaim-usage-id.txt. 500 rows back = also ask for OFFSET 500."); return 0
    read = lambda f: parse(open(f, encoding="utf-8-sig").read())
    pages = [read(f) for f in a.events]
    if pages and len(pages[-1]) >= PAGE: print("The last page is full: run the query again with OFFSET %d and pass that file too.\n" % (PAGE * len(pages)))
    text = report(list({r[0]: r for p in pages for r in p}.values())) if pages else ""
    if a.flights: text += "\n" + samples(read(a.flights))
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "report.md"), "w", encoding="utf-8", newline="\n") as f: f.write(text)
    print(text)
    return 0


def selftest():
    uid = "01a2a53f-c2cd-7c53-8100-%012x"
    def row(i, who, e, p): return "|".join((uid % i, who, e, "2026-12-2%d" % (i % 9), json.dumps(p)))
    s = lambda v, m, w=0, **k: dict({"modVersion": v, "minutesFlown": m, "problems": {"hunt": w} if w else {}}, **k)
    text = "id|player|event|day|properties\n" + "\n".join([
        row(1, "aaaaaaaa", "session", s("1.2.3", {"Fighter1": 60}, 4)), row(2, "bbbbbbbb", "session", s("1.10.0", {"Fighter1": 30, "COIN": 30}, 3, warnings={"COIN": {"hunt": 3}})),
        row(3, "cccccccc", "session", s("1.2.3", {"Fighter1": 60, "COIN": 60}, 99)),          # two aircraft and no list per aircraft: cannot be placed
        row(4, "bbbbbbbb", "error", {"modVersion": "1.10.0", "error": "error X in A.B | `rm` $(x)"}), "torn|line"])
    for t in (text, json.dumps({"results": text})):
        r = report(parse(t))
    assert "3 players, 3 sessions, 4.0 h" in r and "Newest version seen: 1.10.0" in r, r
    assert "| Fighter1 | 2 | 1.5 | 1 | 2.0 (2) |" in r and "| COIN | 1 | 0.5 | 1 | 6.0 (1) |" in r, r
    assert "still there" in r and "`" not in r and "$" not in r, "untrusted text reached the report"
    try: parse(row(5, "a", "session", {"x": 1})[:-3]); assert False, "a cut row passed"
    except SystemExit: pass
    sample = parse("id|player|event|day|properties\n" + row(6, "a", "flight", {"data": "h1,h2\\n1,2"}))   # PostHog's tool escapes line breaks twice
    assert sample[0][4]["data"] == "h1,h2\n1,2", sample
    assert num("nan") == num("-1") == num(None) == 0
    print("players selftest OK")
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
