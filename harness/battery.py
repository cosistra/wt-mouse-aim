#!/usr/bin/env python3
"""Write the standard six-card battery for one A/B knob, plus the queue row that flies it.

    python harness/battery.py Control/PitchTrueIntegral pti      # cards/bat-pti-<role>.json + row B<n>
    python harness/battery.py Control/PitchTrueIntegral pti --dry-run   # print, write nothing
    python harness/battery.py --selftest

Rule (pipeline/README.md): **a default flips only on a full battery PASS.** The overnight run flipped
a lever after two cards and reverted it after the third (IMPROVEMENTS.md #2).

Each card is its template from pipeline/battery.json (flies the shipped flight model) with exactly four things changed: `name`,
`armToggle`, the segment tags (the template's suffix `strip` replaced by `code` + tagSuffix, so a
battery is never pooled with anything else), and `note`. Everything that decides what a run measures
(geometry, roster, speed, pins, repeat) is the template's. The row is written `proposed` through
pipeline/qedit.py. Only the maintainer approves it.
"""
import copy, json, os, re, subprocess, sys, tempfile

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARDS = os.path.join(REPO, "cards")
sys.path.insert(0, os.path.join(REPO, "pipeline"))
sys.path.insert(0, os.path.join(REPO, "debugtests"))
from qedit import edit, write_atomic, QUEUE  # noqa: E402
from scorecard import card_json, infer_type  # noqa: E402

CHANGED = {"name", "armToggle", "note", "segments"}


def templates():
    return json.load(open(os.path.join(REPO, "pipeline", "battery.json"), encoding="utf-8"))["templates"]


def existing_tags(skip=()):
    out = set()
    for f in os.listdir(CARDS):
        if f.endswith(".json") and f[:-5] not in skip:
            try: out |= {s.get("tag") for s in json.load(open(os.path.join(CARDS, f), encoding="utf-8")).get("segments", [])}
            except (ValueError, AttributeError): pass
    return out - {"arm", None}


def make(knob, suffix):
    if not re.fullmatch(r"[A-Za-z]+/[A-Za-z0-9]+", knob): raise SystemExit(f"knob must be Section/Name, got {knob!r}")
    if not re.fullmatch(r"[a-z][a-z0-9]{0,5}", suffix): raise SystemExit("tagSuffix: 1-6 chars, lowercase letter first")
    cards = []
    for t in templates():
        src = json.load(open(os.path.join(CARDS, t["card"] + ".json"), encoding="utf-8"))
        c = copy.deepcopy(src)
        c["name"] = f"bat-{suffix}-{t['role']}"
        c["armToggle"] = knob
        c["config"] = [x for x in c["config"] if x["key"] != knob]     # a switch under test cannot be pinned too
        for s in c["segments"]:
            tag = s.get("tag", "")
            if tag == "arm": continue
            if not tag.endswith(t["strip"]): raise SystemExit(f"{t['card']}: tag {tag} does not end in strip {t['strip']!r}")
            s["tag"] = tag[:len(tag) - len(t["strip"])] + t["code"] + suffix
        c["note"] = (f"BATTERY card '{t['role']}' for {knob} (tag suffix {suffix}), written by harness/battery.py from "
                     f"{t['card']} ({t['what']}). Identical to the template except name, armToggle, segment tags and this "
                     f"note. Arm A = {knob} OFF, arm B = ON. Scored with debugtests/clauses.py <RUN> --card {c['name']}. "
                     f"A default flips only on PASS on all six battery cards (pipeline/README.md).")
        cards.append((t, src, c))
    return cards


def four_field_problems(src, c):
    src = dict(src, config=[x for x in src["config"] if x["key"] != c["armToggle"]])
    p = [f"field {k} differs" for k in set(src) | set(c) if k not in CHANGED and src.get(k) != c.get(k)]
    if len(src["segments"]) != len(c["segments"]): p.append("segment count differs")
    for a, b in zip(src["segments"], c["segments"]):
        if {k: v for k, v in a.items() if k != "tag"} != {k: v for k, v in b.items() if k != "tag"}:
            p.append(f"segment {a.get('tag')} differs beyond its tag")
        if b.get("tag") != "arm" and infer_type(b["tag"]) != infer_type(a["tag"]):
            p.append(f"tag {b['tag']} scores as {infer_type(b['tag'])}, template {a['tag']} as {infer_type(a['tag'])}")
    return p


def check_cards(paths):
    r = subprocess.run([sys.executable, os.path.join(REPO, "debugtests", "check-card.py")] + paths,
                       capture_output=True, text=True)
    mins = sum(float(m) for m in re.findall(r"->\s*([\d.]+)\s*min wall clock", r.stdout))
    return r.returncode, r.stdout + r.stderr, mins


def row(knob, suffix, cards, mins):
    q = json.load(open(QUEUE, encoding="utf-8"))
    nid = "B%d" % (max(int(b["id"][1:]) for b in q["batches"] if re.fullmatch(r"B\d+", b["id"])) + 1)
    names = [c["name"] for _, _, c in cards]
    return nid, {
        "id": nid, "status": "proposed", "queue": ";".join(names),
        "timeScale": 2 if any(int(c.get("count", 0)) > 10 for _, _, c in cards) else 3,
        "backlog": f"Standard battery (pipeline/battery.json) for {knob}: the ship gate for a default flip",
        "question": f"Does {knob} PASS the standard battery, all six cards?",
        "needsLever": f"{knob} merged, default OFF, OFF bit-identical (check before approving).",
        "control": "Per card: arm A v that template's most recent arm A run on the same law, "
                   "`python debugtests/clauses.py <RUN> --card <card> --ref <earlier RUN>`, tail |elevErr| within "
                   "0.90-1.10x or +/-0.3 deg on >= 80 pct of key-legs; header knob follows the arm on every capture.",
        "pass": "Per card, `python debugtests/clauses.py <RUN> --card <card>` (the standard clause set, docstring), "
                "replicates >= 2 (X27). SHIP = PASS on all six cards. Any FAIL(wobble)/FAIL(harm)/HARM on any card "
                "blocks the flip; NULL/NO-GAIN everywhere = the knob buys nothing. A card-specific excuse must be "
                "written into this field before the batch flies, never after.",
        "impact": "H", "evidence": "", "reach": "10 of 10 fixed-wing", "risk": "M",
        "costMin": round(mins), "unblocks": f"the {knob} default decision", "rank": 99,
    }


def main(argv):
    if argv[:1] == ["--selftest"]: return selftest()
    dry = "--dry-run" in argv
    pos = [a for a in argv if not a.startswith("--")]
    if len(pos) != 2: raise SystemExit(__doc__)
    knob, suffix = pos
    cards = make(knob, suffix)
    clash = existing_tags(skip={c["name"] for _, _, c in cards}) & {s["tag"] for _, _, c in cards for s in c["segments"]}
    if clash: raise SystemExit(f"tags already used by another card (would pool): {sorted(clash)[:6]}; pick another suffix")
    for _, src, c in cards:
        p = four_field_problems(src, c)
        if p: raise SystemExit(f"{c['name']}: {p}")
    with tempfile.TemporaryDirectory() as d:
        paths = []
        for _, _, c in cards:
            paths.append(os.path.join(d, c["name"] + ".json"))
            write_atomic(paths[-1], card_json(c))
        rc, out, mins = check_cards(paths)
    if rc: raise SystemExit(out + "\ncheck-card refused the battery; nothing written")
    nid, r = row(knob, suffix, cards, mins)
    if dry:
        for _, _, c in cards: print(c["name"], [s["tag"] for s in c["segments"]])
        print(json.dumps(r, indent=2)); return
    for _, _, c in cards:
        write_atomic(os.path.join(CARDS, c["name"] + ".json"), card_json(c))
    edit(nid, r, new=True)
    print(f"battery: 6 cards in cards/bat-{suffix}-*.json, row {nid} proposed ({r['costMin']} min at {r['timeScale']}x). "
          f"Commit: git add cards/bat-{suffix}-*.json (the row is already staged).")


def selftest():
    cards = make("Control/CrashProtection", "zz")
    assert len(cards) == 6, len(cards)
    for _, src, c in cards:
        p = four_field_problems(src, c)
        assert not p, (c["name"], p)
        assert all(s["tag"].endswith("zz") for s in c["segments"] if s["tag"] != "arm"), c["name"]
    assert all(x["key"] != "Control/LiftVectorLaw" for _, _, c in make("Control/LiftVectorLaw", "zz") for x in c["config"])
    bad = copy.deepcopy(cards[0][2]); bad["repeat"] = 1
    assert four_field_problems(cards[0][1], bad), "the four-field check missed a changed repeat"
    tags = [s["tag"] for _, _, c in cards for s in c["segments"] if s["tag"] != "arm"]
    assert len(tags) == len(set(tags)), "two battery cards share a tag"
    with tempfile.TemporaryDirectory() as d:
        paths = []
        for _, _, c in cards:
            paths.append(os.path.join(d, c["name"] + ".json"))
            write_atomic(paths[-1], card_json(c))
        rc, out, mins = check_cards(paths)
    assert rc == 0, out
    _, r = row("Control/CrashProtection", "zz", cards, mins)
    assert r["timeScale"] == 2 and r["queue"].count(";") == 5 and r["status"] == "proposed", r
    print(f"battery selftest: PASS (6 cards, four-field rule holds, tags unique and same scorecard type, "
          f"check-card 0 FAILED, {mins:.0f} wall-min at {r['timeScale']}x)")


if __name__ == "__main__":
    main(sys.argv[1:])
