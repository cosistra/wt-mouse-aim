#!/usr/bin/env python3
"""Patch ONE row of pipeline/queue.json safely, and stage only that row.

    python pipeline/qedit.py B43 '{"status": "analysed", "verdict": "..."}'   # merge keys into row B43
    python pipeline/qedit.py B44 '{"id": "B44", "status": "proposed", ...}' --new   # append a row
    python pipeline/qedit.py B43 @patch.json                                  # patch read from a file
    python pipeline/qedit.py --selftest

Why (pipeline/IMPROVEMENTS.md #5): the analyst, the planner and the runner all write queue.json, and
the overnight run lost writes to open-then-write races (LAW-LEDGER.md was once truncated to 0 bytes the
same way). Here every write is: take a lock file -> read -> patch one row -> write a temp file ->
os.replace (atomic on one volume) -> stage. A key set to null is deleted from the row.

Staging: the staged blob is the INDEX's queue.json (= HEAD unless someone staged on purpose) with the
same one-row patch applied, written with `git hash-object -w` + `git update-index --cacheinfo`. So a
commit carries this row and nothing another actor left unstaged in the working file. Pass --no-stage
outside a git checkout. Format kept byte-for-byte as pipeline.ps1's ConvertTo-Json writes it: indent 2,
UTF-8 without escapes, CRLF, trailing newline.

For a doc (LAW-LEDGER.md, ...) use write_atomic(path, text) from Python: never open the real path for
writing before the full content is ready.

# ponytail: the lock only serialises writers that use this module; harness/pipeline.ps1 writes its
# runner fields with its own read-modify-write. The runner only writes while a batch flies, and
# analysts only write rows that are done, so they don't collide in practice. If that changes, make
# pipeline.ps1 call this module instead.
"""
import json, os, subprocess, sys, tempfile, time

HERE = os.path.dirname(os.path.abspath(__file__))
QUEUE = os.path.join(HERE, "queue.json")


def dumps(q):
    return (json.dumps(q, indent=2, ensure_ascii=False) + "\n").replace("\n", "\r\n")


def write_atomic(path, text, newline=None):
    d = os.path.dirname(os.path.abspath(path))
    fd, tmp = tempfile.mkstemp(dir=d, prefix=".tmp-", suffix=os.path.basename(path))
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline=newline if newline is not None else "") as f:
            f.write(text)
        for i in range(50):                       # Windows: a reader holding the target makes replace fail
            try: os.replace(tmp, path); return
            except PermissionError: time.sleep(0.05 * (i + 1))
        os.replace(tmp, path)
    finally:
        if os.path.exists(tmp): os.remove(tmp)


class Lock:
    def __init__(self, path, timeout=60):
        self.path, self.timeout = path + ".lock", timeout

    def __enter__(self):
        t0 = time.time()
        while True:
            try:
                os.close(os.open(self.path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)); return self
            except (FileExistsError, PermissionError):  # Windows: a lock pending delete reads as PermissionError
                if time.time() - t0 > self.timeout:
                    raise SystemExit(f"qedit: {self.path} held for {self.timeout}s. If no writer is alive, delete it.")
                time.sleep(0.02)

    def __exit__(self, *a):
        for _ in range(50):  # Windows: a scanner holding the file makes remove fail briefly
            try: os.remove(self.path); return
            except FileNotFoundError: return
            except PermissionError: time.sleep(0.02)
        os.remove(self.path)


def apply(q, row, patch, new=False):
    rows = q["batches"]
    hit = [r for r in rows if r.get("id") == row]
    if new:
        if hit: raise SystemExit(f"qedit: {row} already exists")
        if patch.get("id") != row: raise SystemExit("qedit: --new needs the patch's id to equal the row")
        rows.append({k: v for k, v in patch.items() if v is not None})
        return q
    if not hit: raise SystemExit(f"qedit: no row {row} (use --new to append)")
    r = hit[0]
    for k, v in patch.items():
        if v is None: r.pop(k, None)
        else: r[k] = v
    return q


def _git(args, cwd, data=None):
    return subprocess.run(["git"] + args, cwd=cwd, input=data, capture_output=True, check=True).stdout


def edit(row, patch, new=False, path=QUEUE, stage=True):
    with Lock(path):
        with open(path, encoding="utf-8") as f: q = json.load(f)
        write_atomic(path, dumps(apply(q, row, patch, new)))
        if stage:
            top = _git(["rev-parse", "--show-toplevel"], os.path.dirname(path)).decode().strip()
            rel = os.path.relpath(path, top).replace(os.sep, "/")
            base = json.loads(_git(["show", f":{rel}"], top).decode("utf-8"))
            sha = _git(["hash-object", "-w", f"--path={rel}", "--stdin"], top, dumps(apply(base, row, patch, new)).encode("utf-8")).decode().strip()
            _git(["update-index", "--cacheinfo", f"100644,{sha},{rel}"], top)


def selftest():
    import shutil
    d = tempfile.mkdtemp()
    try:
        qp = os.path.join(d, "queue.json")
        q = {"_doc": "t", "batches": [{"id": f"B{i}", "status": "done", "n": 0} for i in range(1, 4)]}
        write_atomic(qp, dumps(q))
        _git(["init", "-q"], d); _git(["config", "core.autocrlf", "true"], d); _git(["add", "queue.json"], d)
        _git(["-c", "user.name=t", "-c", "user.email=t@t", "commit", "-qm", "t"], d)
        # someone else's unstaged edit to B3 must never be staged by us
        q3 = json.load(open(qp, encoding="utf-8")); q3["batches"][2]["n"] = 99; write_atomic(qp, dumps(q3))
        N = 15
        procs = [subprocess.Popen([sys.executable, __file__, "--loop", qp, r, str(N)]) for r in ("B1", "B2")]
        assert all(p.wait() == 0 for p in procs), "a writer failed"
        w = {r["id"]: r for r in json.load(open(qp, encoding="utf-8"))["batches"]}
        s = {r["id"]: r for r in json.loads(_git(["show", ":queue.json"], d).decode())["batches"]}
        assert w["B1"]["n"] == N and w["B2"]["n"] == N, f"working file lost a write: {w}"
        assert s["B1"]["n"] == N and s["B2"]["n"] == N, f"index lost a write: {s}"
        assert w["B3"]["n"] == 99 and s["B3"]["n"] == 0, "staged someone else's unstaged row"
        edit("B4", {"id": "B4", "status": "proposed"}, new=True, path=qp)
        edit("B1", {"n": None}, path=qp)
        w = {r["id"]: r for r in json.load(open(qp, encoding="utf-8"))["batches"]}
        assert "n" not in w["B1"] and w["B4"]["status"] == "proposed"
        # the staged blob must be the clean (LF) form `git add` writes, or every edit diffs the whole file
        ns = _git(["diff", "--cached", "--numstat"], d).split()
        assert int(ns[1]) < 5, f"staged blob skipped the autocrlf filter (whole-file diff {ns})"
        assert open(qp, "rb").read().endswith(b"}\r\n") and b"\n" not in open(qp, "rb").read().replace(b"\r\n", b"")
        assert dumps(json.load(open(QUEUE, encoding="utf-8"))).encode() == open(QUEUE, "rb").read(), \
            "pipeline/queue.json is not in the format dumps() writes"
        print(f"qedit selftest: PASS (2 concurrent writers x {N} patches each, all survive in file and index; "
              "unstaged row not staged; --new, null-delete, CRLF; live queue.json round-trips byte-identical)")
    finally:
        shutil.rmtree(d, ignore_errors=True)


def main(argv):
    if argv[:1] == ["--selftest"]: return selftest()
    if argv[:1] == ["--loop"]:                       # selftest worker: N read-modify-writes of one row
        qp, row, n = argv[1], argv[2], int(argv[3])
        for _ in range(n):
            with Lock(qp):
                q = json.load(open(qp, encoding="utf-8"))
                k = next(r for r in q["batches"] if r["id"] == row)["n"] + 1
            edit(row, {"n": k}, path=qp)             # re-read under the lock inside edit; k computed outside
        return                                       # is fine because only this process writes this row
    flags = {a for a in argv if a.startswith("--")}
    pos = [a for a in argv if not a.startswith("--")]
    if len(pos) != 2: raise SystemExit(__doc__)
    row, p = pos
    patch = json.load(open(p[1:], encoding="utf-8")) if p.startswith("@") else json.loads(p)
    edit(row, patch, new="--new" in flags, stage="--no-stage" not in flags)
    print(f"qedit: {row} {'appended' if '--new' in flags else 'patched'} ({', '.join(patch)})")


if __name__ == "__main__":
    main(sys.argv[1:])
