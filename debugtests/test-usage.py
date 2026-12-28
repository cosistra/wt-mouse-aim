#!/usr/bin/env python3
"""test-usage.py: the promises README.md makes about usage stats, checked from source. python debugtests/test-usage.py"""
import pathlib, re
R = pathlib.Path(__file__).resolve().parent.parent
src = {p.name: p.read_text(encoding="utf-8") for p in R.glob("*.cs")}
u, cfg, readme = src["UsageStats.cs"], src["Cfg.cs"], (R / "README.md").read_text(encoding="utf-8")
net = [n for n, s in src.items() if re.search(r"UnityWebRequest|HttpClient|WebClient|TcpClient|UdpClient|System\.Net", s)]
assert net == ["UsageStats.cs"], f"network code outside UsageStats.cs: {net}"
assert u.count("new UnityWebRequest(") == 1, "more than the one request"
assert re.search(r'"Privacy", "UsageStats", false', cfg), "must be off until the player says yes"
fn = lambda name: re.search(r"static \w+ %s\(.*?\n        }\n" % name, u, re.S).group(0)
for f, gate in (("Begin", "if (!On)"), ("Switched", "if (!On)"), ("SendError", "if (!More) return;")):   # the only senders, each behind its yes
    b = fn(f); assert b.index(gate) < b.index("Send("), f"{f}: sends before the consent check"
assert re.search(r"if \(flights != null && Flights\)\s+foreach .*?Send\(\"flight\"", u, re.S), "flight samples need their own yes at the moment of sending"
assert len(re.findall(r"\bSend\(", u)) == 5, "a new sender: put it behind its yes and add it here"
assert "On => Token.Length > 0 && Cfg.UsageStats.Value" in u and "More => On && Cfg.UsageMore.Value" in u and "Flights => On && Cfg.FlightSamples.Value" in u
for knob in ("UsageMore", "FlightSamples"): assert re.search(r'"Privacy", "%s", false' % knob, cfg), f"{knob} must be off until the player says yes"
assert "if (_s == null || !Flights) return" in fn("Mark") and "if (_s == null || !More || Broken(ac)) return" in fn("Turn") and "if (_s == null || Broken(ac)) return" in fn("Warning") and "if (More)" in fn("Warning")
session = re.sub(r"//.*", "", u[u.index("class Session"):u.index("private sealed class Turns")])
while "<" in session: session = re.sub(r"<[^<>]*>", "", session)   # nested generics, inside out
got = {re.match(r"[\w? ]*?(\w+)\s*(=|$)", part.strip()).group(1) for line in re.findall(r"public ([^;]+);", session) for part in line.split(",")}
want = {"modVersion", "gameVersion", "flightModel", "minutesFlown", "changedSettings", "problems", "cleanExit", "minutesOff", "warnings", "turns", "aircraftLimits", "system", "mods", "flights"}
assert got == want, f"fields sent v README: {got ^ want}"
for f in want - {"flights"}: assert f"`{f}`" in readme, f"README does not list {f}"
old = re.sub(r"//.*", "", u[u.index("class Session"):u.index("after the second yes")])
for f in want - {"modVersion", "gameVersion", "flightModel", "minutesFlown", "changedSettings", "problems", "cleanExit"}: assert not re.search(r"\b%s\b" % f, old), f"{f} is newer than the first yes"
rec = re.sub(r"//.*", "", src["Recording.cs"]); cols = re.search(r'FlightColumns = "([^"]*)"', rec).group(1).split(",")
assert "DeltaAngle(az0, aim.x)" in rec and "DeltaAngle(az0, nose.x)" in rec, "directions must count from the first row, not from north"
header = "".join(re.findall(r'"([^"]*)"', rec[rec.index("const string Header ="):rec.index(";", rec.index("const string Header ="))])).split(",")
assert set(cols) <= set(header), f"flight sample columns the recorder does not have: {set(cols) - set(header)}"
assert not [c for c in cols if re.search("^pos|^vel|datum|orig|tWall|heading|segTag", c)], "a flight sample must not say where or when"
assert u.count("Application.version") == 1 and "Number(Application.version)" in u, "the version text must be cut to its number: mod loaders add codes to it"
assert 'ToString("G2"' in cfg, "settings must be rounded: seven digits single a player out"
# --- the longer list of flight samples (1.4.5): only after its own yes, and whoever agreed to three keeps three
assert "Longer => Flights && Cfg.FlightTerms.Value >= 2" in u and "MaxFlights => Longer ? 10 : 3" in u and "MaxPerKind => Longer ? 3 : 1" in u and "Longer && Array.IndexOf(Misses, kind)" in u
assert '"Privacy", "FlightTerms", 0' in cfg, "nobody has agreed to the longer list until they are asked"
assert "FlightTerms.Value = yes && flights ? 2 : 1" in u and "UsageStats.Longer ? More(ac, tr) : null" in rec and "if (longer) sb.Append(',').Append(MoreColumns)" in rec
assert re.search(r'MoreColumns = "slip,nozzle,massKg,fps"', rec), "a new column needs a new yes: a higher FlightTerms, the question, README"
for w in ("at most ten times", "slip", "nozzle angle", "weight", "frame rate"): assert w in " ".join(readme.split()), f"README does not list {w}"
privacy = (R / "PRIVACY.md").read_text(encoding="utf-8")
for w in ("never sold", "consent", "one year", "delete"): assert w in privacy, f"PRIVACY.md lost its promise: {w}"
h = u[u.index("#if HARNESS"):u.index("#else")]
assert 'Token = ""' in h and "http" not in h, "the harness build must have no token and no address"
reset = cfg[cfg.index("void ResetAllToDefaults()"):]
assert 'def.Section == "Privacy") continue' in reset, "the reset button would undo a privacy choice"
token = re.search(r'Token = "(phc[^"]*)"', u).group(1); assert token == "" or token.startswith("phc_"), "not a public project token"
print("ok  usage stats: one request, after a yes, README lists every field" + ("" if token else " (no token yet: nothing is sent)"))
