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
for f in ("Start", "Switched"):                       # the only two senders, each behind the On check
    b = fn(f); assert b.index("if (!On)") < b.index("Send("), f"{f}: sends before the consent check"
assert len(re.findall(r"\bSend\(", u)) == 3, "a new sender: put it behind On and add it here"
assert "return Token.Length > 0" in u or "On => Token.Length > 0 && Cfg.UsageStats.Value" in u
session = u[u.index("class Session"):u.index("private static Session _s")]
fields = re.findall(r"(\w+)(?: = [^,;]+)?[,;]", re.sub(r"//.*|public|string|bool|new|Dictionary<[^>]*>(\(\))?", "", session))
want = {"modVersion", "gameVersion", "flightModel", "minutesFlown", "changedSettings", "problems", "cleanExit"}
got = {f for f in fields if f in want or f[0].islower()}; assert got == want, f"fields sent {got} v README {want}"
for f in want: assert f"`{f}`" in readme, f"README does not list {f}"
assert u.count("Application.version") == 1 and "Number(Application.version)" in u, "the version text must be cut to its number: mod loaders add codes to it"
assert 'ToString("G2"' in cfg, "settings must be rounded: seven digits single a player out"
privacy = (R / "PRIVACY.md").read_text(encoding="utf-8")
for w in ("never sold", "consent", "one year", "delete"): assert w in privacy, f"PRIVACY.md lost its promise: {w}"
assert re.search(r"#if HARNESS\s+\"\";\s+#else", u), "the harness build must have no token"
reset = cfg[cfg.index("void ResetAllToDefaults()"):]
assert "entry == UsageStats" in reset and "entry == UsageAsked" in reset, "the reset button would undo a privacy choice"
token = re.search(r'#else\s+"([^"]*)"', u).group(1); assert token == "" or token.startswith("phc_"), "not a public project token"
print("ok  usage stats: one request, after a yes, README lists every field" + ("" if token else " (no token yet: nothing is sent)"))
