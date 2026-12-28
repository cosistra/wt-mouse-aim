#!/usr/bin/env python3
"""test-consent.py: what each answer to the usage-stats question switches on and off. Compiles the real code out of UsageStats.cs.
python debugtests/test-consent.py   (needs the .NET SDK, like the build)"""
import pathlib, re, subprocess, sys, tempfile
u = (pathlib.Path(__file__).resolve().parent.parent / "UsageStats.cs").read_text(encoding="utf-8")
def part(a, b): i = u.index(a); return u[i:u.index(b, i)]
fn = lambda name: re.search(r"static void %s\(.*?\n        }\n" % name, u, re.S).group(0)
gates = re.sub(r"Token\.Length > 0 && ", "", part("private static bool On =>", "internal static void Start()")).replace("private ", "")
SRC = """using System; using System.Collections.Generic;
class E<T> { T v; public event Action<object, object> SettingChanged;
  public T Value { get => v; set { if (Equals(v, value)) return; v = value; SettingChanged?.Invoke(null, null); } } }   // like BepInEx: no event without a change
static class Cfg { public static E<bool> UsageStats, UsageAsked, UsageMore, UsageMoreAsked, FlightSamples, FlightAsked; public static E<int> FlightTerms; }
class Session { public object system = 1, warnings = 1, turns = 1, aircraftLimits = 1, mods = 1, flights = 1; public float? minutesOff = 1; }
static class P {
  static Session _s; static object _markRec; static List<string> sent = new List<string>(); static int fails;
  static void Try(Action a) => a(); static void Save() {} static void Forget() {} static string Snapshot() => $"more {More} flights {Flights}";
  static void Send(string what, string p) => sent.Add(p);
  """ + gates + fn("Switched") + fn("Answer") + """
  static int Asks() { bool fresh = !Cfg.UsageAsked.Value; """ + part("int q = fresh", "\n") + """ return q; }
  static void New(bool stats = false, bool asked = false, bool more = false, bool moreAsked = false, bool fl = false, bool flAsked = false, int terms = 2) {
    E<bool> e(bool v) { var x = new E<bool>(); x.Value = v; return x; }
    Cfg.UsageStats = e(stats); Cfg.UsageAsked = e(asked); Cfg.UsageMore = e(more); Cfg.UsageMoreAsked = e(moreAsked); Cfg.FlightSamples = e(fl); Cfg.FlightAsked = e(flAsked); Cfg.FlightTerms = new E<int>(); Cfg.FlightTerms.Value = terms;
    sent.Clear(); _s = stats ? new Session() : null;
    """ + part("Cfg.UsageStats.SettingChanged", "Application.quitting") + """ }
  static void Is(string what, string want) {
    string got = $"stats {On} more {Cfg.UsageMore.Value} flights {Cfg.FlightSamples.Value} asks {Asks()} sent [{string.Join("; ", sent)}]";
    if (got != want) { fails++; Console.WriteLine($"FAIL {what}\\n  got  {got}\\n  want {want}"); } }
  static int Main() {
    New(); Is("before any answer", "stats False more False flights False asks 1 sent []");
    Answer(true, true, true); Is("new player, yes", "stats True more True flights True asks 0 sent [more True flights True]");
    New(); Answer(true, false, true); Is("new player, no detail", "stats True more False flights True asks 0 sent [more False flights True]");
    New(); Answer(true, false, false); Is("new player, basics only", "stats True more False flights False asks 0 sent [more False flights False]");
    New(); Answer(false, true, true); Is("new player, no: the ticks do not count", "stats False more False flights False asks 0 sent []");
    Cfg.UsageStats.Value = true; Is("...then turned on in F1: only the basics, and the ticks are asked", "stats True more False flights False asks 2 sent [more False flights False]");
    New(stats: true, asked: true); Is("shares since 1.1", "stats True more False flights False asks 2 sent []");
    Answer(false, true, true); Is("shares since 1.1, no: as it was", "stats True more False flights False asks 0 sent []");
    New(stats: true, asked: true); Answer(true, true, false); Is("shares since 1.1, yes to detail", "stats True more True flights False asks 0 sent []");
    New(stats: true, asked: true, moreAsked: true); Answer(true, true, true); Is("said no to detail before: a tick not shown changes nothing", "stats True more False flights True asks 0 sent []");
    New(); Answer(true, true, true); Cfg.UsageStats.Value = false; Is("off forgets every yes", "stats False more False flights False asks 0 sent [more True flights True]");
    Cfg.UsageStats.Value = true; Is("...and on again asks again", "stats True more False flights False asks 2 sent [more True flights True; more False flights False]");
    New(stats: true, asked: true, more: true, moreAsked: true, fl: true, flAsked: true); Cfg.UsageMore.Value = false; Is("detail off in F1", "stats True more False flights True asks 0 sent []");
    if (_s.system != null || _s.minutesOff != null || _s.warnings != null || _s.turns != null || _s.aircraftLimits != null || _s.mods != null || _s.flights == null) { fails++; Console.WriteLine("FAIL detail off in F1 must drop what was collected, and only that"); }
    // samples agreed to before 1.4.5: 3 of them, and a No or an empty tick keeps it at that
    void Old() => New(stats: true, asked: true, more: true, moreAsked: true, fl: true, flAsked: true, terms: 0);
    void Has(string what, string want) { string got = $"flights {Flights} longer {Longer} max {MaxFlights} asks {Asks()}"; if (got != want) { fails++; Console.WriteLine($"FAIL {what}\\n  got  {got}\\n  want {want}"); } }
    Old(); Has("old yes, not asked yet", "flights True longer False max 3 asks 2");
    Old(); Answer(false, true, true); Has("old yes, no to more", "flights True longer False max 3 asks 0");
    Old(); Answer(true, true, false); Has("old yes, empty tick", "flights True longer False max 3 asks 0");
    Old(); Answer(true, true, true); Has("old yes, yes to more", "flights True longer True max 10 asks 0");
    Old(); Cfg.FlightSamples.Value = false; Has("old yes, off in F1", "flights False longer False max 3 asks 0");
    New(stats: true, asked: true, more: true, moreAsked: true, flAsked: true, terms: 0); Has("said no to samples: not asked again", "flights False longer False max 3 asks 0");
    New(terms: 0); Answer(true, true, true); Has("new player, yes", "flights True longer True max 10 asks 0");
    return fails; } }
"""
PROJ = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>CS0414</NoWarn></PropertyGroup></Project>'
with tempfile.TemporaryDirectory(prefix="consent-", ignore_cleanup_errors=True) as d:
    d = pathlib.Path(d); (d / "consent.csproj").write_text(PROJ, encoding="utf-8"); (d / "P.cs").write_text(SRC, encoding="utf-8")
    r = subprocess.run(["dotnet", "run", "--project", str(d), "-v", "quiet", "--nologo"], capture_output=True, text=True, encoding="utf-8")
print((r.stdout + r.stderr).strip() or "ok  usage stats: every answer switches on only what it says")
sys.exit(1 if r.returncode else 0)
