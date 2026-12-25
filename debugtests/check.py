#!/usr/bin/env python3
"""check.py: every offline check there is, in parallel. Exit 1 if one fails.

    python debugtests/check.py [--times]     # before a commit, a release or a hand-back

It finds them by itself: every test-*.py, every tool that knows --selftest, the architecture check, and check-card on all cards.
Not covered: building the mod (needs the game's DLLs) and flying it (harness/autorun.ps1, -SelfTest for the player's side).
"""
import concurrent.futures, glob, os, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.dirname(HERE)


def jobs():
    py = lambda *d: sorted(glob.glob(os.path.join(REPO, *d)))
    yield "check-architecture", [os.path.join(HERE, "check-architecture.py")]
    yield "check-card, all cards", [os.path.join(HERE, "check-card.py")] + py("cards", "*.json")
    for f in py("debugtests", "test-*.py"): yield os.path.basename(f)[:-3], [f]
    for f in py("debugtests", "*.py") + py("debugtests", "sim", "*.py") + py("pipeline", "*.py") + py("harness", "*.py"):
        name = os.path.basename(f)[:-3]
        if f != os.path.abspath(__file__) and not name.startswith("test-") and '"--selftest"' in open(f, encoding="utf-8").read():
            yield name + " --selftest", [f, "--selftest"]


def run(job):
    t = time.time()
    r = subprocess.run([sys.executable] + job[1], cwd=REPO, capture_output=True, text=True, encoding="utf-8", errors="replace", env=dict(os.environ, PYTHONIOENCODING="utf-8"))
    return job[0], r.returncode, time.time() - t, (r.stdout + r.stderr).strip()


def main(argv):
    t = time.time()
    with concurrent.futures.ThreadPoolExecutor(4) as ex: done = list(ex.map(run, jobs()))      # 4: leaves the PC usable
    bad = [d for d in done if d[1]]
    if "--times" in argv: print("\n".join("%5.1f s  %s" % (d[2], d[0]) for d in sorted(done, key=lambda d: -d[2])))
    for name, _, _, out in bad: print("FAIL  %s\n%s\n" % (name, "\n".join("      " + l for l in out.split("\n")[-15:])))
    print("%d checks, %d failed, %.0f s" % (len(done), len(bad), time.time() - t))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
