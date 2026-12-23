using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace NuclearOptionMouseAim
{
    // ANONYMOUS USAGE COUNT. This file is the only place in the mod that uses the network, and README.md ("What the mod
    // counts") lists everything it sends. Two counters, each at most once per game start, only once the mod is flying:
    //     used/<mod version>/<new|old flight model>        plane/<aircraft type>
    // No player name, no id, no mission or server, nothing stored on the player's computer except the two settings.
    // The first game start only SHOWS THE NOTICE and sends nothing, so whoever wants out is out before anything leaves.
    // Compiled to a no-op in the harness build: test flights are not players.
    internal static class UsageStats
    {
        // https://NAME.goatcounter.com/count. Empty = there is no counter: nothing is sent and no notice is shown.
        private const string Endpoint = "";
        private const float NoticeSec = 25f;

        private static readonly HashSet<string> _sent = new HashSet<string>();
        private static bool _firstRun;
        private static float _noticeLeft;

        internal static string Notice => _noticeLeft <= 0f ? null
            : "WT Mouse Aim counts how many people fly with it: mod version, flight model and aircraft type.\n"
            + "No name, no ID, no server, no IP address kept. Nothing is sent before your next game start.\n"
            + "To turn it off: F1 > Mouse Aim > Anonymous usage count.";

        internal static void Tick()
        {
#if !HARNESS
            if (Endpoint.Length == 0) return;
            var chase = ChaseController.Player;
            if (chase == null || !chase.IsFlying) return;
            if (!Cfg.UsageNoticeShown.Value) { _firstRun = true; _noticeLeft = NoticeSec; Cfg.UsageNoticeShown.Value = true; }
            _noticeLeft -= Time.unscaledDeltaTime;
            if (_firstRun || !Cfg.UsageCount.Value) return;
            Send($"used/{WTMouseAimPlugin.PluginVersion}/{(Cfg.LiftVectorLaw.Value ? "new" : "old")}", "used");
            if (GameManager.GetLocalAircraft(out var ac) && ac != null && ac.definition != null)
                Send("plane/" + ac.definition.jsonKey, "plane/" + ac.definition.jsonKey);
#endif
        }

        // One try, no retry: a lost count does not matter, a mod that keeps calling out does.
        private static void Send(string path, string once)
        {
            if (!_sent.Add(once)) return;
            var r = UnityWebRequest.Get($"{Endpoint}?e=true&p={Uri.EscapeDataString(path)}");
            r.SetRequestHeader("User-Agent", "WTMouseAim/" + WTMouseAimPlugin.PluginVersion);
            r.timeout = 10;
            r.SendWebRequest().completed += _ => r.Dispose();
            WTMouseAimPlugin.Log.LogInfo("[usage] counted " + path); // the player can check in the log what was sent
        }
    }
}
