using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace NuclearOptionMouseAim
{
    // USAGE STATS, only after the player said yes. This file is the only place in the mod that uses the network, and README.md
    // ("What the mod counts") lists every field below: change both together, debugtests/test-usage.py compares them.
    // One message per game start, about the session BEFORE it: the numbers are kept in a small file while flying, so nothing
    // has to be sent while the game quits, and a crash still shows up as cleanExit = false. One more message right after "yes".
    // The ID is a random number made at that moment. Turning the setting off deletes it, and the file.
    internal static class UsageStats
    {
        private const string Url = "https://eu.i.posthog.com/i/v0/e/";
        // PostHog's public project token: it can only add messages, never read them. Empty = no question, nothing sent.
        // Always empty in the harness build: test flights are not players.
        private static readonly string Token =
#if HARNESS
            "";
#else
            "phc_mHv2Z8ucpcZUaFT5qaXfSkMFzp2j9xSueQxMDGaULadK";
#endif
        private const float SaveEverySec = 60f;

        private sealed class Session
        {
            public string modVersion = WTMouseAimPlugin.PluginVersion, gameVersion = Number(Application.version), flightModel;
            public Dictionary<string, float> minutesFlown = new Dictionary<string, float>();     // per aircraft type
            public Dictionary<string, string> changedSettings = new Dictionary<string, string>(); // player settings not at default
            public Dictionary<string, int> problems = new Dictionary<string, int>();             // wobble warnings, mod errors, failed probes and patches, by kind
            public bool cleanExit;
        }

        // The number only (v1.2.3). Mod loaders append codes and mod names to it, most of them seen from one player only, and the game shows
        // the same text in its public lobby list: sent whole, it could tie the random ID to a lobby host.
        private static string Number(string version) => Regex.Match(version ?? "", @"^[\d.]*").Value;

        private static Session _s;
        private static float _unsaved;
        private static string IdFile   => Path.Combine(BepInEx.Paths.ConfigPath, "wtmouseaim-usage-id.txt");
        private static string LastFile => Path.Combine(BepInEx.Paths.ConfigPath, "wtmouseaim-usage-last-session.json");
        private static bool On => Token.Length > 0 && Cfg.UsageStats.Value;

        internal static void Start()
        {
            if (Token.Length == 0) return;
            Cfg.UsageStats.SettingChanged += (_, __) => Try(Switched);
            Application.quitting += () => Try(() => { if (_s != null) { _s.cleanExit = true; Save(); } });
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type == LogType.Exception && _s != null && OurFrame(stack) is string at) Problem("error " + text.Split(':')[0] + at);
            };
            Try(() =>
            {
                if (!On) { Forget(); return; }
                if (File.Exists(LastFile)) { string last = File.ReadAllText(LastFile); File.Delete(LastFile);
                    Send("session", Regex.Replace(last, "(\"gameVersion\":\"[\\d.]*)[^\"]*", "$1")); }   // a file written before v1.2.3 holds the long text
                _s = new Session();
            });
        }

        private static void Switched()
        {
            Cfg.UsageAsked.Value = true; // whoever used the F1 switch has answered
            if (!On) { _s = null; Forget(); return; }
            _s = new Session();
            Send("joined", Snapshot());
        }

        private static void Forget() { File.Delete(IdFile); File.Delete(LastFile); }

        internal static void Tick()
        {
            if (_s == null) return;
            var chase = ChaseController.Player;
            if (chase == null || !chase.IsFlying || !GameManager.GetLocalAircraft(out var ac) || ac == null || ac.definition == null) return;
            _s.minutesFlown.TryGetValue(ac.definition.jsonKey, out float m);
            _s.minutesFlown[ac.definition.jsonKey] = m + Time.unscaledDeltaTime / 60f;
            if ((_unsaved += Time.unscaledDeltaTime) < SaveEverySec) return;
            _unsaved = 0f;
            Try(Save);
        }

        internal static void Problem(string kind)
        {
            if (_s == null) return;
            _s.problems.TryGetValue(kind, out int n);
            _s.problems[kind] = n + 1;
            if (n == 0 && (kind.StartsWith("error ") || kind.StartsWith("probe "))) Try(Save);   // a crash right after it must not lose it
        }

        // An error we caught ourselves, counted like one Unity logged.
        internal static void Caught(Exception e) => Problem("error " + e.GetType().Name + OurFrame(e.StackTrace));

        // Main menu only: the cursor is free there. No answer = asked again next time, and nothing sent.
        internal static void DrawQuestion(Texture2D px)
        {
            if (Token.Length == 0 || Cfg.UsageAsked.Value || GameManager.gameState != GameState.Menu) return;
            float k = Mathf.Min(1.5f, Screen.width / 640f); // text and buttons too; never wider than the screen
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.Scale(new Vector3(k, k, 1f));
            var box = new Rect((Screen.width / k - 620f) * 0.5f, 24f, 620f, 152f);
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.9f); GUI.DrawTexture(box, px);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 14f, box.y + 10f, box.width - 28f, 92f),
                "WT Mouse Aim: may the mod count how it is used?\n"
                + "Minutes flown per aircraft, which flight model, changed mod settings, mod errors, mod and game version, under a random ID.\n"
                + "Never your name, Steam ID, servers, missions or key bindings. Only the mod's author sees it.\n"
                + "Change your mind any time: F1 > Mouse Aim > Share usage stats. Full list and promises: README and PRIVACY.md on GitHub.");
            if (GUI.Button(new Rect(box.xMax - 304f, box.yMax - 42f, 290f, 30f), "OK, count me")) Cfg.UsageStats.Value = true;
            if (GUI.Button(new Rect(box.x + 14f, box.yMax - 42f, 290f, 30f), "No thanks")) Cfg.UsageAsked.Value = true;
            GUI.color = c; GUI.matrix = m;
        }

        private static string Snapshot()
        {
            _s.flightModel = Cfg.LiftVectorLaw.Value ? "new" : "old";
            _s.changedSettings = Cfg.ChangedPlayerSettings();
            return JsonConvert.SerializeObject(_s);
        }

        private static void Save() => File.WriteAllText(LastFile, Snapshot());

        // One try, no retry: a lost message does not matter, a mod that keeps calling out does.
        private static void Send(string what, string json)
        {
            if (!File.Exists(IdFile)) File.WriteAllText(IdFile, Guid.NewGuid().ToString("N"));
            var p = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
            WTMouseAimPlugin.Log.LogInfo($"[usage] sending '{what}': {json}"); // so the player can check what left the computer
            p["$process_person_profile"] = false; p["$geoip_disable"] = true;
            string body = JsonConvert.SerializeObject(new Dictionary<string, object>
                { ["api_key"] = Token, ["event"] = what, ["distinct_id"] = File.ReadAllText(IdFile).Trim(), ["properties"] = p });
            var r = new UnityWebRequest(Url, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)), timeout = 10 };
            r.SetRequestHeader("Content-Type", "application/json");
            r.SendWebRequest().completed += _ =>
            {
                if (r.result == UnityWebRequest.Result.Success) WTMouseAimPlugin.Log.LogInfo("[usage] delivered");
                else WTMouseAimPlugin.Log.LogWarning("[usage] not delivered: " + r.error);
                r.Dispose();
            };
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
    }
}
