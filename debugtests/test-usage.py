#!/usr/bin/env python3
"""test-usage.py: the promises README.md makes about the anonymous usage count, checked from source. python debugtests/test-usage.py"""
import pathlib, re
R = pathlib.Path(__file__).resolve().parent.parent
src = {p.name: p.read_text(encoding="utf-8") for p in R.glob("*.cs")}
u = src["UsageStats.cs"]; tick = u[u.index("internal static void Tick"):u.index("private static void Send")]
net = [n for n, s in src.items() if re.search(r"UnityWebRequest|HttpClient|WebClient|TcpClient|UdpClient|System\.Net", s)]
assert net == ["UsageStats.cs"], f"network code outside UsageStats.cs: {net}"
assert u.count("UnityWebRequest.Get(") == 1 and "Post" not in u, "more than the one request"
order = ["#if !HARNESS", "Endpoint.Length == 0) return", "!chase.IsFlying) return", "!Cfg.UsageNoticeShown.Value", "_firstRun || !Cfg.UsageCount.Value) return", "Send("]
at = [tick.index(x) for x in order]; assert at == sorted(at), "a count can leave before the notice, or past the switch"
sent = sorted(set(re.findall(r'Send\(\$?"(\w+)/', tick))); assert sent == ["plane", "used"], sent
readme = (R / "README.md").read_text(encoding="utf-8")
for s in sent: assert f"`{s}/" in readme, f"README does not list {s}/"
reset = src["Cfg.cs"][src["Cfg.cs"].index("void ResetAllToDefaults()"):]
assert "entry == UsageCount" in reset and "entry == UsageNoticeShown" in reset, "the reset button would turn the count back on"
e = re.search(r'Endpoint = "([^"]*)"', u).group(1); assert e == "" or re.fullmatch(r"https://[\w-]+\.goatcounter\.com/count", e), e
print("ok  usage count: one request, after the notice, behind the switch" + ("" if e else " (no address yet: nothing is sent)"))
