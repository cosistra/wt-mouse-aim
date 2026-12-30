using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace NuclearOptionMouseAim
{
    // USAGE STATS, only after the player said yes. This file is the only place in the mod that uses the network, and README.md
    // ("What the mod counts") lists every field below: change both together, debugtests/test-usage.py compares them.
    // ONE question in the main menu, a Yes or a No with two ticks: Cfg.UsageStats (the Yes, the list of 1.1.0), Cfg.UsageMore (the longer list of
    // 1.3.0), Cfg.FlightSamples (the last seconds of a flight that went wrong; Cfg.FlightTerms says which list of them, 1.3.0 or 1.4.5). A field is not even collected without its own yes.
    // Sent once per game start, about the session BEFORE it: everything is kept in a small file while flying, so nothing has to be sent
    // while the game quits, and a crash still shows up as cleanExit = false. Also right after the first "yes", and at a session's first mod error.
    // The ID is a random number made at that moment. Turning the setting off deletes it, and the file.
    internal static class UsageStats
    {
#if HARNESS
        // Test flights are not players: no token, so no question, and no code that could send. The self-test sets Token and reads Outbox.
        private static string Token = "";
        internal static readonly List<(string what, JObject p)> Outbox = new List<(string what, JObject p)>();
        internal static int Preview;   // the self-test draws the question outside the menu: 1 = a new player, 2 = one who shares already
        private const string FilePrefix = "wtmouseaim-selftest-";
#else
        private const string Url = "https://eu.i.posthog.com/i/v0/e/";
        // PostHog's public project token: it can only add messages, never read them. Empty = no question, nothing sent.
        private static readonly string Token = "phc_mHv2Z8ucpcZUaFT5qaXfSkMFzp2j9xSueQxMDGaULadK";
        private const string FilePrefix = "wtmouseaim-usage-";
#endif
        private const float SaveEverySec = 60f;
        private const string FeltWrong = "felt wrong";
        private static readonly string[] Wobbles = { "hunt", "yaw-wag", "roll-wobble", "az-limit-cycle" };   // the rest is mostly normal hard flying
        private static readonly string[] Misses = { "overshoot", "persistent-miss" };   // with the longer yes: past the target, or never on it

        private sealed class Session
        {
            public string modVersion = WTMouseAimPlugin.PluginVersion, gameVersion = Number(Application.version), flightModel;
            public Dictionary<string, float> minutesFlown = new Dictionary<string, float>();     // per aircraft type
            public Dictionary<string, string> changedSettings = new Dictionary<string, string>(); // player settings not at default
            public Dictionary<string, int> problems = new Dictionary<string, int>();             // wobble warnings, mod errors, failed probes and patches, by kind
            public bool cleanExit;
            // --- after the second yes. null = left out of the message
            public string system;
            public float? minutesOff;
            public Dictionary<string, Dictionary<string, int>> warnings;   // per aircraft type, by kind
            public Dictionary<string, Turns> turns;                        // per aircraft type
            public Dictionary<string, string> aircraftLimits;              // what the mod read from each type
            public List<string> mods;                                      // IDs of the other BepInEx mods
            // --- after the third yes. Each goes out as a message of its own
            public List<Flight> flights;
        }

        private sealed class Turns
        {
            public int count, overshot;
            public float medianSeconds, medianDegrees;
            [JsonIgnore] public List<float> sec = new List<float>(), deg = new List<float>();
        }

        private sealed class Flight { public string aircraft, why; public float at; public string data; }   // at = when it happened, in seconds from the first row

        // The number only (v1.2.3). Mod loaders append codes and mod names to it, most of them seen from one player only, and the game shows
        // the same text in its public lobby list: sent whole, it could tie the random ID to a lobby host.
        private static string Number(string version) => Regex.Match(version ?? "", @"^[\d.]*").Value;

        private static Session _s;
        private static float _unsaved;
        private static string _errorDue; private static bool _errorSent;
        private static ManeuverRecorder _markRec; private static float _markAt; private static string _markWhy, _markKey;   // a flight sample waiting for its last 5 s
        private static string IdFile   => Path.Combine(BepInEx.Paths.ConfigPath, FilePrefix + "id.txt");
        private static string LastFile => Path.Combine(BepInEx.Paths.ConfigPath, FilePrefix + "last-session.json");
        private static bool On => Token.Length > 0 && Cfg.UsageStats.Value;
        private static bool More => On && Cfg.UsageMore.Value;
        private static bool Flights => On && Cfg.FlightSamples.Value;
        // Up to 1.4.4 the question said at most 3 per session, wobbles only. Whoever agreed to that keeps exactly that until they agree to more.
        internal static bool Longer => Flights && Cfg.FlightTerms.Value >= 2;
        private static bool AskLonger => Flights && Cfg.FlightTerms.Value == 0;
        private static int MaxFlights => Longer ? 10 : 3;
        private static int MaxPerKind => Longer ? 3 : 1;   // a plane that wobbles all evening must not use up all ten

        internal static void Start()
        {
            if (Token.Length == 0) return;
            Cfg.UsageStats.SettingChanged += (_, __) => Try(Switched);
            Cfg.UsageMore.SettingChanged += (_, __) => Try(() =>
            {
                Cfg.UsageMoreAsked.Value = true;
                if (More || _s == null) return;
                _s.system = null; _s.minutesOff = null; _s.warnings = null; _s.turns = null; _s.aircraftLimits = null; _s.mods = null; Save();
            });
            Cfg.FlightSamples.SettingChanged += (_, __) => Try(() =>
            {
                Cfg.FlightAsked.Value = true;
                Cfg.FlightTerms.Value = Cfg.FlightSamples.Value ? 2 : 0;   // both places that turn it on show the longer list
                if (Flights || _s == null) return;
                _s.flights = null; _markRec = null; Save();
            });
            Application.quitting += () => Try(() => { if (_s != null) { EndMark(); _s.cleanExit = true; Save(); } });
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type == LogType.Exception && _s != null && OurFrame(stack) is string at) Problem("error " + text.Split(':')[0] + at);
            };
            Try(Begin);
        }

        private static void Begin()
        {
            if (!On) { Forget(); return; }
            if (File.Exists(LastFile))
            {
                var last = JObject.Parse(File.ReadAllText(LastFile)); File.Delete(LastFile);
                last["gameVersion"] = Number((string)last["gameVersion"]);   // a file written before v1.2.3 holds the long text
                var flights = last["flights"] as JArray; last.Remove("flights");
                Send("session", last);
                if (flights != null && Flights)
                    foreach (JObject f in flights)
                    {
                        foreach (var k in new[] { "modVersion", "gameVersion", "flightModel", "changedSettings" }) f[k] = last[k];
                        Send("flight", f);
                    }
            }
            _s = new Session();
        }

        private static void Switched()
        {
            Cfg.UsageAsked.Value = true; // whoever used the F1 switch has answered
            if (!On)
            {
                _s = null; _markRec = null; Forget();
                // No to the stats is a no to all of it. Whoever turns them on again is asked again.
                Cfg.UsageMore.Value = Cfg.FlightSamples.Value = false;            // each marks itself as answered,
                Cfg.UsageMoreAsked.Value = Cfg.FlightAsked.Value = false;         // so this comes second
                return;
            }
            _s = new Session();
            Send("joined", Snapshot());
        }

        private static void Forget() { File.Delete(IdFile); File.Delete(LastFile); }

        internal static void Tick()
        {
            if (_s == null) return;
            if (_errorDue != null) Try(SendError);
            if (_markRec != null && Time.time >= _markAt + ManeuverRecorder.AfterSec) Try(() => { EndMark(); Save(); });
            if (!GameManager.GetLocalAircraft(out var ac) || ac == null || ac.definition == null) return;
            var chase = ChaseController.Player;
            string key = ac.definition.jsonKey;
            if (More && !Cfg.Enabled.Value && ac.radarAlt > 5f) _s.minutesOff = (_s.minutesOff ?? 0f) + Time.deltaTime / 60f;
            else if (chase != null && chase.IsFlying)
            {
                _s.minutesFlown.TryGetValue(key, out float m);
                _s.minutesFlown[key] = m + Time.unscaledDeltaTime / 60f;
                if (More && m > 0.2f && !Of(ref _s.aircraftLimits).ContainsKey(key)) Try(() => _s.aircraftLimits[key] = chase.Probes(ac));
            }
            else return;
            if ((_unsaved += Time.unscaledDeltaTime) < SaveEverySec) return;
            _unsaved = 0f;
            Try(Save);
        }

        private static T Of<T>(ref T field) where T : class, new() => field ?? (field = new T());

        internal static void Problem(string kind)
        {
            if (_s == null) return;
            _s.problems.TryGetValue(kind, out int n);
            _s.problems[kind] = n + 1;
            if (n > 0 || !(kind.StartsWith("error ") || kind.StartsWith("probe "))) return;
            if (More && !_errorSent && kind.StartsWith("error ")) { _errorSent = true; _errorDue = kind; }   // sent from Tick: this can run inside Unity's log callback
            Try(Save);   // a crash right after it must not lose it
        }

        // An error we caught ourselves, counted like one Unity logged.
        internal static void Caught(Exception e) => Problem("error " + e.GetType().Name + OurFrame(e.StackTrace));

        // Shot to pieces is not a wobble: 6 of the 9 COIN and trainer samples were aircraft tumbling after a hit (v1.4.2). Unreadable = whole.
        // Rotor and propeller blades are not parts to the game, but a shot one leaves the rotor unbalanced and shakes the whole aircraft at the rotor's own speed, whatever the law does.
        // ponytail: lost parts (counted up to 1 s late) and blades only; a hit that breaks nothing off still counts.
        internal static bool Broken(Aircraft ac)
        {
            try
            {
                if (ac.partDamageTracker != null && ac.partDamageTracker.GetDetachedRatio() > 0f) return true;
                foreach (var e in ac.engines)   // not GetComponentsInChildren: in flight a rotor does not hang under the aircraft
                {
                    if (e is ConstantSpeedProp && Traverse.Create(e).Field("propStrike").GetValue<bool>()) return true;
                    if (e is RotorShaft) foreach (var r in Blades(e)) if (r.GetLength() < Traverse.Create(r).Field("originalLength").GetValue<float>() - 0.01f) return true;
                }
            }
            catch (Exception) { }
            return false;
        }

        internal static SwashRotor[] Blades(IEngine shaft) => Traverse.Create(shaft).Field("rotors").GetValue<SwashRotor[]>() ?? new SwashRotor[0];

        // A flight warning of the player's own aircraft.
        internal static void Warning(string kind, Aircraft ac)
        {
            if (_s == null || Broken(ac)) return;
            Problem(kind);
            Try(() =>
            {
                if (More)
                {
                    var all = Of(ref _s.warnings);
                    if (!all.TryGetValue(ac.definition.jsonKey, out var w)) all[ac.definition.jsonKey] = w = new Dictionary<string, int>();
                    w.TryGetValue(kind, out int n); w[kind] = n + 1;
                }
                if (Array.IndexOf(Wobbles, kind) >= 0 || Longer && Array.IndexOf(Misses, kind) >= 0) Mark(kind, false);
            });
        }

        // A finished turn onto the aim circle: how far it was, how long until the nose got there.
        internal static void Turn(Aircraft ac, float degrees, float seconds, bool overshot)
        {
            if (_s == null || !More || Broken(ac)) return;
            var all = Of(ref _s.turns);
            if (!all.TryGetValue(ac.definition.jsonKey, out var t)) all[ac.definition.jsonKey] = t = new Turns();
            t.count++; if (overshot) t.overshot++;
            t.sec.Add(seconds); t.deg.Add(degrees);
        }

        // Keep the 15 s before this moment and the 5 s after it. Returns what to tell the player.
        internal static string Mark(string why, bool byPlayer)
        {
            if (_s == null || !Flights) return "Flight samples are off. Turn them on in F1 > Mouse Aim > Share flight samples.";
            var chase = ChaseController.Player;
            if (chase == null || !chase.IsFlying || !GameManager.GetLocalAircraft(out var ac) || ac == null || ac.definition == null || (!byPlayer && ac.radarAlt < 5f))
                return "Mouse aim is not flying, so there is nothing to note.";
            const string thanks = "Noted, thank you. The last 15 seconds are sent at the next game start.";
            if (_markRec != null) { if (byPlayer) _markWhy = FeltWrong; return thanks; }
            var l = Of(ref _s.flights);
            if (!byPlayer && (l.Count >= MaxFlights || l.FindAll(f => f.why == why).Count >= MaxPerKind)) return null;
            if (l.Count >= MaxFlights)
            {
                int other = l.FindIndex(f => f.why != FeltWrong);   // the player's own word beats our detectors
                if (other < 0) return $"Already noted {MaxFlights} times this session, that is the most it sends.";
                l.RemoveAt(other);
            }
            _markRec = ManeuverRecorder.For(ac); _markAt = Time.time; _markWhy = byPlayer ? FeltWrong : why; _markKey = ac.definition.jsonKey;
            return thanks;
        }

        private static void EndMark()
        {
            var rec = _markRec; _markRec = null;
            if (rec == null || !Flights || _s == null) return;
            if (Array.IndexOf(Wobbles, _markWhy) + Array.IndexOf(Misses, _markWhy) > -2 && GameManager.GetLocalAircraft(out var ac) && Broken(ac)) return;   // the hit that caused the warning shows only now
            string data = rec.FlightSample(out float t0, Longer);
            if (data != null) Of(ref _s.flights).Add(new Flight { aircraft = _markKey, why = _markWhy, at = Mathf.Round((_markAt - t0) * 100f) / 100f, data = data });
        }

        // One question, main menu only: the cursor is free there. No answer = asked again next time, and nothing sent.
        // Whoever already shares the stats sees only the ticks they have not answered yet.
        private static int _shown; private static float _shownAt;
        internal static bool _tickMore = true, _tickFlights = true;
        internal static void DrawQuestion(Texture2D px)
        {
            bool fresh = !Cfg.UsageAsked.Value;
            int q = fresh ? 1 : On && (!Cfg.UsageMoreAsked.Value || !Cfg.FlightAsked.Value || AskLonger) ? 2 : 0;
            if (Token.Length == 0 || GameManager.gameState != GameState.Menu) q = 0;
#if HARNESS
            if (Preview > 0) { q = Preview; fresh = q == 1; }
#endif
            if (q != _shown) { _shown = q; _shownAt = Time.unscaledTime; }
            if (q == 0) return;
            string intro = fresh ? "WT Mouse Aim: may the mod send usage stats, so that what goes wrong can be found and fixed?\n"
                    + "Yes sends minutes flown per aircraft, changed mod settings, how often the mod wobbled or had an error, whether the game closed "
                    + "normally, and the mod and game version. It also sends what is ticked here:"
                : "WT Mouse Aim: thank you for sharing usage stats. May it also send what is ticked here? No keeps it as it was.";
            const string more = "More detail: minutes with the mod off, how long turns took, warnings per aircraft, what the mod reads from each aircraft, "
                + "the first mod error right away, Windows or Linux, and which other mods you run.";
            string flights = Cfg.FlightAsked.Value && AskLonger
                ? "More flight samples: up to 10 per session instead of 3, also when the nose swings past the aim circle or cannot reach it. They also show "
                    + "the plane's weight, sideways slip, engine nozzles and your frame rate. Still never where or when you flew, or anyone else's aircraft."
                : "Flight samples: the 15 seconds before and 5 seconds after the plane wobbles, swings past the aim circle or cannot reach it, you switch the mod "
                    + $"off in flight, or you press [{Cfg.FeltWrongKey.Value}] because it felt wrong. At most 10 per session. Stick, aim, speed, height, turning, slip, "
                    + "engine nozzles, weight and frame rate. Never where or when you flew, or anyone else's aircraft.";
            const string never = "Never your name, Steam ID, servers, missions or key bindings. Under a random ID, only to improve this mod, never sold or shared.\n"
                + "Change your mind any time: F1 > Mouse Aim. Full list and promises: README and PRIVACY.md on GitHub.";
            bool askMore = fresh || !Cfg.UsageMoreAsked.Value, askFlights = fresh || !Cfg.FlightAsked.Value || AskLonger;
            const float w = 752f, gap = 8f;
            float k = Mathf.Min(1.5f, Screen.width / 800f); // text and buttons too; never wider than the screen
            // Unity's own tick is a grey dot that hardly shows whether it is on, so the text is the button and the mark is drawn here.
            var tick = new GUIStyle(GUI.skin.label) { padding = new RectOffset(34, 4, 0, 0) };
            bool Tick(Rect r, bool on, string text) { on = GUI.Toggle(r, on, text, tick); GUI.Label(new Rect(r.x + 2f, r.y, 32f, 24f), on ? "[X]" : "[  ]", new GUIStyle(GUI.skin.label) { padding = new RectOffset() }); return on; }
            float High(GUIStyle s, string text) => s.CalcHeight(new GUIContent(text), w) + gap;   // never cut a line of a question like this
            float hIntro = High(GUI.skin.label, intro), hMore = askMore ? High(tick, more) : 0f, hFlights = askFlights ? High(tick, flights) : 0f, hNever = High(GUI.skin.label, never);
            var m = GUI.matrix; bool was = GUI.enabled; var c = GUI.color;
            GUI.matrix = m * Matrix4x4.Scale(new Vector3(k, k, 1f));
            var box = new Rect((Screen.width / k - 780f) * 0.5f, 24f, 780f, hIntro + hMore + hFlights + hNever + 56f);
            GUI.color = new Color(0f, 0f, 0f, 0.9f); GUI.DrawTexture(box, px);
            GUI.color = Color.white;
            float x = box.x + 14f, y = box.y + 10f;
            GUI.Label(new Rect(x, y, w, hIntro), intro); y += hIntro;
            if (askMore) { _tickMore = Tick(new Rect(x, y, w, hMore - gap), _tickMore, more); y += hMore; }
            if (askFlights) { _tickFlights = Tick(new Rect(x, y, w, hFlights - gap), _tickFlights, flights); y += hFlights; }
            GUI.Label(new Rect(x, y, w, hNever), never);
            GUI.enabled = Time.unscaledTime - _shownAt > 1f;   // a click meant for the menu must not answer it
            bool no = GUI.Button(new Rect(x, box.yMax - 42f, 370f, 30f), fresh ? "No" : "No, keep it as it was");
            bool yes = GUI.Button(new Rect(box.xMax - 384f, box.yMax - 42f, 370f, 30f), fresh ? "Yes, send these" : "Yes, send what is ticked");
            GUI.enabled = was; GUI.color = c; GUI.matrix = m;
#if HARNESS
            if (Preview > 0) return;
#endif
            if (yes || no) Answer(yes, _tickMore, _tickFlights);
        }

        internal static void Answer(bool yes, bool more, bool flights)
        {
            // A No to all of it leaves the two ticks unanswered: they are asked if the stats are ever turned on in F1.
            if (!yes && !On) { Cfg.UsageAsked.Value = true; return; }
            if (yes && !Cfg.UsageMoreAsked.Value) Cfg.UsageMore.Value = more;
            bool longer = AskLonger;   // shares samples already: this answer is about the longer list, and a No keeps the shorter one
            if (longer) Cfg.FlightTerms.Value = yes && flights ? 2 : 1;
            else if (yes && !Cfg.FlightAsked.Value) Cfg.FlightSamples.Value = flights;
            Cfg.UsageMoreAsked.Value = Cfg.FlightAsked.Value = true;
            if (yes) Cfg.UsageStats.Value = true;   // sends "joined", so the rest must be set by now
            Cfg.UsageAsked.Value = true;
        }

        private static JObject Snapshot()
        {
            _s.flightModel = Cfg.LiftVectorLaw.Value ? "new" : "old";
            _s.changedSettings = Cfg.ChangedPlayerSettings();
            if (More)
            {
                if (_s.system == null) _s.system = SystemKind();
                _s.mods = new List<string>(BepInEx.Bootstrap.Chainloader.PluginInfos.Keys); _s.mods.Remove(WTMouseAimPlugin.PluginGuid); _s.mods.Sort();
                if (_s.turns != null) foreach (var t in _s.turns.Values) { t.medianSeconds = Median(t.sec); t.medianDegrees = Median(t.deg); }
            }
            return JObject.FromObject(_s, JsonSerializer.Create(new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
        }

        private static float Median(List<float> l) { var s = new List<float>(l); s.Sort(); return Mathf.Round(s[s.Count / 2] * 10f) / 10f; }

        // Proton and Wine tell the game it is Windows. Only their ntdll has this function; it is asked for, its answer is not used.
        [DllImport("ntdll.dll")] private static extern IntPtr wine_get_version();
        private static string SystemKind()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) return Application.platform.ToString().Replace("Player", "");
            try { wine_get_version(); return "Wine"; } catch (EntryPointNotFoundException) { return "Windows"; } catch (Exception) { return "unknown"; }
        }

        private static void Save() => File.WriteAllText(LastFile, Snapshot().ToString(Formatting.None));

        private static void SendError()
        {
            string kind = _errorDue; _errorDue = null;
            if (!More) return;
            var p = Snapshot();
            var e = new JObject { ["error"] = kind, ["aircraft"] = GameManager.GetLocalAircraft(out var ac) && ac != null && ac.definition != null ? ac.definition.jsonKey : "none" };
            foreach (var k in new[] { "modVersion", "gameVersion", "flightModel", "system", "mods" }) e[k] = p[k];
            Send("error", e);
        }

        // One try, no retry: a lost message does not matter, a mod that keeps calling out does.
        private static void Send(string what, JObject p)
        {
            if (!File.Exists(IdFile)) File.WriteAllText(IdFile, Guid.NewGuid().ToString("N"));
            WTMouseAimPlugin.Log.LogInfo($"[usage] sending '{what}': {p.ToString(Formatting.None)}"); // so the player can check what left the computer
#if HARNESS
            Outbox.Add((what, p));
#else
            p["$process_person_profile"] = false; p["$geoip_disable"] = true;
            string body = new JObject { ["api_key"] = Token, ["event"] = what, ["distinct_id"] = File.ReadAllText(IdFile).Trim(), ["properties"] = p }.ToString(Formatting.None);
            var r = new UnityWebRequest(Url, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)), timeout = 20 };
            r.SetRequestHeader("Content-Type", "application/json");
            r.SendWebRequest().completed += _ =>
            {
                if (r.result == UnityWebRequest.Result.Success) WTMouseAimPlugin.Log.LogInfo("[usage] delivered");
                else WTMouseAimPlugin.Log.LogWarning("[usage] not delivered: " + r.error);
                r.Dispose();
            };
#endif
        }

        // " in ChaseController.Apply" for an error raised by this mod, else null. The error's own text is never kept: it can hold paths.
        private static string OurFrame(string stack)
        {
            const string ns = "NuclearOptionMouseAim.";
            int i = stack == null ? -1 : stack.IndexOf(ns, StringComparison.Ordinal);
            if (i < 0) return null;
            int a = i + ns.Length, b = a;
            while (b < stack.Length && (char.IsLetterOrDigit(stack[b]) || stack[b] == '.' || stack[b] == '_' || stack[b] == ':')) b++;
            return " in " + stack.Substring(a, b - a);
        }

        private static void Try(Action a)
        {
            try { a(); } catch (Exception e) { _s = null; WTMouseAimPlugin.Log.LogWarning("[usage] off for this session: " + e.Message); }
        }

#if HARNESS
        // The self-test's stand-in for a player: own files, nothing leaves the computer.
        internal static void TestStart() { Token = "selftest"; Cfg.FlightTerms.Value = 0; Cfg.UsageMore.Value = Cfg.FlightSamples.Value = Cfg.UsageStats.Value = Cfg.UsageAsked.Value = Cfg.UsageMoreAsked.Value = Cfg.FlightAsked.Value = false; Forget(); Start(); }
        internal static void TestNextGameStart() { EndMark(); Save(); Begin(); }
        internal static void TestEnd() { Cfg.UsageStats.Value = false; Token = ""; }
#endif
    }
}
