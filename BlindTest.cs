using System;
using System.IO;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    // BLIND COMPARISON of LiftVectorLaw against the shipped law, hand-flown (harness build only). The default may only flip on
    // the maintainer's blind preference, and a pilot who knows which law is on is not blind. BlindKey starts a pair and then
    // swaps between its two sides in flight; PageUp / PageDown vote the side being flown better / worse than the other, End the same. Which side is the new law is
    // drawn per pair and shown only after the last one. The law is set per aircraft through the A/B arm, never in the config,
    // so quitting halfway leaves the player's settings alone. Do not record while comparing: the capture header names the law.
    internal static class BlindTest
    {
        private static BlindPairs _p;
        private static string _done;
        private static int _acId;
        private static bool _set;

        internal static string Label => _p != null
            ? $"BLIND {_p.Pair + 1}/{BlindPairs.Total}: flying {(_p.Second ? 2 : 1)}   [{Cfg.BlindKey.Value}] swap"
              + (_p.CanVote ? "   PgUp: this one is better   PgDn: this one is worse   End: same" : "")
            : _done;

        internal static void Tick()
        {
            if (Input.GetKeyDown(Cfg.BlindKey.Value))
            {
                if (_p == null) { _p = new BlindPairs(new System.Random()); _done = null; _acId = 0; }
                else _p.Swap();
            }
            if (_p == null) return;
            int vote = Input.GetKeyDown(KeyCode.PageUp) ? 1 : Input.GetKeyDown(KeyCode.PageDown) ? -1 : 0;
            if ((vote != 0 || Input.GetKeyDown(KeyCode.End)) && _p.CanVote)
            {
                string line = _p.Vote(vote);
                try { File.AppendAllText(Path.Combine(BepInEx.Paths.ConfigPath, "wtmouseaim-blind.csv"), $"{DateTime.Now:s},{WTMouseAimPlugin.PluginVersion},{line}\n"); }
                catch (Exception e) { Debug.LogWarning("[blind] vote not saved: " + e.Message); }
            }
            if (_p.Pair >= BlindPairs.Total)
            {
                _done = _p.Result; _p = null;
                if (_acId != 0) ChaseController.SetArm(_acId, null, false);
                return;
            }
            if (!AimRig.TryGetContext(out var ac, out _)) return;
            int id = ac.GetInstanceID();
            if (id == _acId && _set == _p.NewLaw) return; // a respawn is a new aircraft: give it the side being flown
            _acId = id; _set = _p.NewLaw;
            ChaseController.SetArm(id, Cfg.LiftVectorLaw.Definition.Key, _set);
        }
    }

    // <BLIND-PAIRS> no game type in here: debugtests/test-blind.py compiles it.
    internal sealed class BlindPairs
    {
        internal const int Total = 10;
        private readonly System.Random _rng;
        private bool _newFirst, _seen2;
        private int _new, _old, _same;
        internal int Pair { get; private set; }
        internal bool Second { get; private set; }
        internal bool CanVote => _seen2;                    // both sides have been flown
        internal bool NewLaw => Second != _newFirst;
        internal BlindPairs(System.Random rng) { _rng = rng; _newFirst = rng.Next(2) == 0; }
        internal void Swap() { Second = !Second; _seen2 = true; }
        // About the side being flown: 1 = better than the other, -1 = worse, 0 = same. Returns "pair,new law was,flying,vote,winner".
        internal string Vote(int v)
        {
            string win = v == 0 ? "same" : (v > 0) == NewLaw ? "new" : "old";
            if (win == "new") _new++; else if (win == "old") _old++; else _same++;
            string line = $"{Pair + 1},{(_newFirst ? 1 : 2)},{(Second ? 2 : 1)},{v},{win}";
            Pair++; Second = _seen2 = false; _newFirst = _rng.Next(2) == 0;
            return line;
        }
        internal string Result => $"BLIND result: new steering better {_new}, old better {_old}, same {_same}";
    }
    // </BLIND-PAIRS>
}
