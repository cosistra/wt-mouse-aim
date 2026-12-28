using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    // ---------------------------------------------------------------------------------------------
    // TEST DRONE (v0.81 harness, v0.87 phase 2 — the mod's own control law flies it).
    //
    // Every measurement this project has ever taken cost a human sitting in a cockpit for the length
    // of the card. A four-replicate suite of `fixedwing-v2` is ~12 minutes of someone watching a
    // marker sweep. This file removes the pilot from that loop: the mod spawns its own aircraft, owns
    // its ControlInputs, and destroys it again — so a sweep can run N airframes at once, unattended.
    //
    // PHASE 2 (v0.87) CLOSED THE LOOP. A drone starts a test card on its own first pilot step, and
    // `Drone.Fly` chases that card's demand through `ChaseController.Apply` — the same law, the same
    // per-aircraft controller and the same per-aircraft recorder the human flies, so a drone capture
    // and a crewed capture measure the same thing. The built-in level-hold below survives for the one
    // case with nothing to chase (no card running) and is still NOT the mod's control law.
    //
    // WHY N DRONES AND NOT ONE. The unit of measurement is a REPLICATE SET, not a run — a single
    // capture has no spread, so a change cannot be called real from it (that is the whole argument
    // behind `ScenarioRepeat`). Replicates flown back-to-back cost wall clock linearly; replicates
    // flown side-by-side cost one card length total. That only holds if the replicates stay
    // INDEPENDENT, which is what the stagger below is for.
    //
    // WHERE IT WORKS. `Spawner.SpawnAircraft` is not itself `[Server]`, but it ends in
    // `ServerObjectManager.Spawn`, which needs an active server. Single player IS a host
    // (`StartHostAsync(new HostOptions(SocketType.Offline, GameState.SinglePlayer, ...))`), so this
    // works in SP and while hosting, and never as an MP client. We check and refuse rather than
    // letting Mirage throw into the game loop.
    internal static class TestDrone
    {
        // Lane geometry. Drones are laid out on a RING around the observer — lanes evenly spaced in
        // azimuth, each spawned heading OUTWARD along its own radius (v0.99), optionally split over
        // two ALTITUDE DECKS.
        //   AbeamM  : the ring's minimum radius. Sized by the only thing that can still bring a drone
        //             back to the observer, now that every lane flies AWAY from him from t=0: its own
        //             turn circle. The sustained-turn family's radius is 2.07 km, i.e. a 4.14 km
        //             circle, so 5 km clears it — a bound with a derivation, where the old 8 km was a
        //             round number for "far enough to not be in the way". The floor matters: with two
        //             decks at N=8 the chord only asks for 4.24 km, so anything above ~4.2 km is what
        //             binds, and 8 km would throw away half the packing the decks buy.
        //   LaneM   : minimum CHORD between adjacent lanes. v1.0.7: 1950 m, i.e. 16 lanes on the 5 km
        //             floor (maintainer, 2026-12-21: "wing it with the 5km"). The 6 km below is what it
        //             WAS. Lanes fly diverging rays, so two neighbours' paths are near-rotated copies and
        //             their gap is ~0.39x their distance from the centre at N=16; the turn circles can
        //             overlap, and a near pass now shows up as the `nearM` column (MeasureSeparation)
        //             instead of being designed out. Back to 6000 if `nearM` shows one. Was:
        //             minimum CHORD between adjacent lanes. SIZED BY THE TURN CARDS, not by taste:
        //             the sustained-turn family flies a full 360 at the bank clamp, and at the 250 m/s
        //             entry condition a 72 deg banked turn has radius v^2/(g*tan phi) = 62500/(9.81*
        //             3.08) = 2.07 km, i.e. a 4.1 km CIRCLE. At the old 2 km gap two neighbouring
        //             lanes flying the same card swept overlapping ground tracks — they only ever
        //             missed because the launch stagger put them at different points on it. 6 km
        //             clears the widest card circle with a lane's width to spare.
        //
        // WHY A RING AND NOT THE OLD LINE ABEAM. The line spent `AbeamM + LaneM*k`, so lane 0 sat
        // 8 km out and lane 15 at 98 km — and DISTANCE TO THE WORLD ORIGIN IS A MEASUREMENT NOISE
        // AXIS, not a free parameter. The origin follows the operator's camera
        // (`FloatingOrigin.OriginShift`, `FloatingOrigin.OriginShift`), float32 grain at distance d is ~d*1.2e-7 m, and
        // `Aircraft.gForce` is a finite difference off a rigidbody that multiplies that grain by 60.
        // R35 measured r(`origDist`, `gJitterG`) = 0.948 with a log-log slope of 0.885 — the grain
        // prediction almost exactly — and R39 found far-lane replicate sigma at 1.50x near-lane on
        // `fixedWindowOffDeg`. The line layout maximised that axis across exactly the lanes a batch
        // compares. On a ring every lane is the SAME distance out, so the noise floor is matched and
        // lane is no longer confounded with it. The 6 km neighbour gap is unchanged: it is now the
        // chord `2*R*sin(pi/N)`, which is what `RingRadius` solves for.
        //
        // WHY EACH LANE HEADS OUTWARD ALONG ITS OWN RADIUS, and not on one shared heading — this is
        // the non-obvious half. The cards TRANSLATE: 250 m/s x 126 s ~= 31 km. A ring flown on one
        // shared heading smears straight back into a distance spread mid-card (16 -> 47 km), i.e. it
        // buys a matched origin distance for one instant and throws it away over the run. Flying each
        // lane out along its own radius makes |pos| a function of t alone and not of theta, so the
        // distances stay matched at EVERY instant, and lane separation GROWS on diverging rays
        // instead of shrinking. Absolute heading is not a confound in exchange: the control law reads
        // no absolute heading anywhere, and the range mission pins the wind.
        //
        // ALTITUDE DECKS (`Cfg.DroneAltDeckM`), and what they are ACTUALLY worth — this paragraph used
        // to claim a second return it does not have, and that claim got into a card. The ring is
        // radius-bound by the chord: at N=16 on ONE deck, `2R*sin(pi/16) >= 6 km` forces R = 15.4 km.
        // Split the fleet over two decks and the IN-DECK chord constraint only has to hold over 8
        // lanes, and R falls to 7.84 km — vertical separation buying horizontal packing, on the axis
        // that was measured to matter. Read `RingRadius` before setting the knob though: that full gain
        // arrives only at a spread of LaneM or more, because the cross-deck pairs have to reach LaneM
        // in 3-D too and a token spread leaves them 3.06 km apart.
        //
        // THE PACKING IS THE WHOLE RETURN. This comment used to go on to promise that "altitude becomes
        // a BALANCED experimental factor crossed with airframe", rho(3 km)/rho(6 km) = 1.38 and all —
        // and it is false, measured (ledger X32). The deck sets the SPAWN altitude; the card's first
        // placement then teleports every lane to `c.startAlt`, so across R41+R42+R43 `entry_alt_to` has
        // exactly ONE distinct value per card and no capture in the corpus was ever flown at a deck
        // altitude. `hs-hold` was designed around the factor this sentence promised and measured
        // something else. The Latin-square diagonal in `DeckOf` is still right for what it does — it
        // keeps deck from being confounded with airframe *at spawn* — it just never reaches the flight.
        // See `DeckSpreadFlown`, which is where the contradiction is now deleted rather than warned about.
        //
        // ponytail: TWO decks maximum, no altitude re-check and no re-check that a lane is clear. The
        // range mission (`harness/WTM-Range`) is deliberately empty, which is what makes the last two
        // safe. Two decks already take the hard 16-lane clamp (`CountOf`) down to the AbeamM floor,
        // so a third would buy nothing but a third altitude to keep inside every airframe's envelope
        // — add one only if that clamp rises.
        private const float AbeamM = 5000f;
        private const float LaneM  = 1950f;

        // Hitch reporting. A "hitch" is any rendered frame that took more than this; during one,
        // Unity runs several FixedUpdates back to back all reporting the SAME unscaledDeltaTime, so
        // we log on the rising edge only or a single 300 ms stall would print fifteen identical lines.
        private const float HitchSec = 0.050f;

        // How long a drone may sit with no card running before it despawns itself (v0.90). Sized by
        // what it has to clear, not by taste: the gap between NextCard closing one recorder and
        // StartCard opening the next is a placement tick plus a frame, so anything near zero would
        // despawn a drone between its own replicates. 5 s also happens to be long enough to watch the
        // sky empty, which is worth seeing once.
        // ponytail: a const, not a Cfg knob — nothing about a run wants a different value, and the
        // despawn key already covers "get rid of it now".
        private const float IdleDespawnSec = 5f;
        // Deadline on the spawn -> first-pilot-step window (see PruneDead). Generous on purpose: the
        // normal path clears it in one fixed step, so this only ever fires on a drone that is already
        // broken, and the cost of firing too early (despawning a healthy drone mid-spawn) is worse than
        // the cost of firing late (30 s of one stuck aircraft before the queue moves on).
        private const float StartGraceSec = 30f;

        private static readonly List<Drone> _live = new List<Drone>();
        // Keyed by Aircraft.GetInstanceID() so the per-pilot postfix is a dictionary probe, not a
        // scan over the live list — that postfix runs once per pilot per fixed step for EVERY
        // aircraft in the mission, drones and AI and the player alike.
        private static readonly Dictionary<int, Drone> _byAircraftId = new Dictionary<int, Drone>();
        private static int _nextId = 1;

        // --- staggered-launch state (see RequestLaunch) ---
        private static int        _pending;      // drones still to be launched from the current request
        private static int        _slot;         // lane index of the NEXT one
        private static float      _nextAt;       // Time.time it is due
        // THE LANE ORIGIN, AND WHY IT IS A `GlobalPosition` (v0.97.1). This is held across the WHOLE
        // stagger — up to 16 lanes x DroneStaggerSec — and a Unity world coordinate does not survive
        // that window. `FloatingOrigin.OriginShift` (decompile `FloatingOrigin.OriginShift`) re-centres the world on the
        // OPERATOR'S CAMERA whenever it drifts past 1024 m, translating every root GameObject by
        // -round(cam/64)*64 and moving `Datum.originPosition` with them. A raw `Vector3` captured
        // before such a shift still names the same NUMBERS afterwards, but those numbers now point at
        // a different PLACE — so every lane launched after the shift was laid out from a base the
        // world had already moved out from under. Datum-relative is the frame that survives it, and it
        // is the frame `ScenarioPlayer`'s run anchor and every card's `startAlt` already use.
        // MEASURED, twice, at the same boundary. R33's spawn log records the datum jumping mid-launch
        // between lane 6 and lane 7 (local y 2400 -> -32, i.e. the camera moved onto a drone at 4 km
        // MSL, ~32 km abeam); R35's `origDist` column then shows lanes 1-6 at 24.0/18.5/12.8/6.2/0.6/
        // 7.4 km and lanes 7-16 at 44.0...98.5 km — the near six laid out around the NEW origin, the
        // rest still measured from the old one, a 32 km rift straight through one fleet. Both halves
        // read a clean 7.709 + 6.000k km at their own spawn instant, which is exactly why this was
        // invisible for 30 batches: the error is in the frame, not in the number.
        private static GlobalPosition _laneBase; // observer position when the key was pressed, DATUM-RELATIVE
        private static Vector3    _laneRight;    // horizontal right of his heading — the ring's theta=0 ray
        private static Vector3    _laneFwd;      // his flat heading — the ring's theta=90 deg ray
        // `_laneRight`/`_laneFwd` need no such treatment: an origin shift is a pure translation, so
        // directions are invariant under it.
        //
        // The pair is stored as VECTORS rather than as the old `_laneRot` quaternion because the ring
        // needs a basis, not an attitude: every lane's spawn rotation is now its own
        // (`LookRotation(u, up)`), so a shared attitude has nothing left to be, and pulling the two
        // basis rays back out of a quaternion per lane would be arithmetic in service of a field that
        // is never used as a rotation.
        // Resolved ONCE per fleet in LaunchFleet, for the same reason `_plan` is: a knob edited
        // mid-stagger would otherwise move the ring under the lanes already standing on it.
        private static int   _laneN;             // the RESOLVED fleet size (CountOf)
        private static int   _laneDecks;         // 1 or 2 altitude decks
        private static int   _lanesPerRing;      // ceil(_laneN / _laneDecks) — what sets the radius
        private static float _laneRadius;        // ring radius, from RingRadius(_lanesPerRing)
        private static float _laneDeckM;         // deck spread in m (0 with one deck)
        private static int   _laneRoster;        // AirframeList().Length — the deck diagonal needs it

        // --- WHAT THE CARD SAID (v0.90). Resolved ONCE in RequestLaunch, from the same preflight the
        // launch line prints, and read by every lane of that batch. Resolving per lane instead would
        // let a checkbox ticked mid-stagger change the airframe half way through a batch, which is a
        // heterogeneous batch nobody asked for and no artifact would explain.
        //
        // Empty / <= 0 means "the card doesn't say", and then the Drone knob stands exactly as it
        // did before this existed. That fallback is what keeps a hand-configured launch working.
        //
        // v0.90b: the whole preflight is kept rather than three fields copied out of it, so the run
        // board can call the SAME three resolvers below against a FRESH preview and be guaranteed to
        // agree with what a launch would do. It must not refresh this one — a batch mid-stagger would
        // change airframe half way through.
        private static ScenarioPlayer.Preflight _plan;

        // The hot-path gate. Everything in this file that runs per-tick early-outs on this single
        // read, exactly like ScenarioPlayer's null-card check — with no drone alive the harness costs
        // one int compare per pilot per fixed step.
        public static bool Idle => _byAircraftId.Count == 0;

        // FRAME TIME, sampled on the RENDERED FRAME (v0.81; corrected in v0.92.1 — it said "on the
        // fixed step" and did exactly that, which is the bug: see SampleFrameTime). The stagger below
        // exists because a frame hitch lands on whatever segment is running when it happens; if all N
        // replicates are flying the same segment at that instant, one hitch corrupts all N identically
        // and they stop being independent samples. That is an assumption until it is instrumented, so:
        // this is the last `Time.unscaledDeltaTime` seen by Update(), exposed for the recorder to
        // sample as a column. Unscaled on purpose — the scaled one would hide a hitch as a timeScale
        // change.
        public static float FrameDt { get; private set; }

        // "Which drone is this aircraft, if any?" — 1..N for a drone, 0 for anything else (the player
        // first of all). One dictionary probe. Exists so ManeuverRecorder can put the drone number in
        // its filename without this file having to know the recorder exists: N concurrent captures in
        // one folder are unreadable if the only thing telling them apart is a take number.
        public static int DroneIdOf(int aircraftId) =>
            _byAircraftId.TryGetValue(aircraftId, out var d) ? d.Id : 0;

        public static bool Owns(Aircraft ac) => ac != null && _byAircraftId.ContainsKey(ac.GetInstanceID());

        // =========================================================================================
        // LAUNCH
        // =========================================================================================
        // BATCH QUEUE (v0.98) — ONE PRESS, N FLEETS, UNATTENDED.
        //
        // A multi-card selection is ALREADY a sequence of different experiments: each card in the
        // queue carries its own entry condition and its own config overrides, re-applied at every
        // card boundary (see ScenarioPlayer.SelectRaw for the full split). What a selection cannot
        // vary is the FLEET — airframe roster, drone count, replicate count and the A/B knob all come
        // from sel[0] and are fixed the instant the metal is spawned, because one drone is one
        // airframe for its whole life. So "fly the 10-airframe roster, then the loaded-jet roster,
        // then the helos" was three key presses hours apart: three sessions nobody is awake for.
        //
        // This is exactly that gap and nothing more — a list of ScenarioCardSet values, one fleet at
        // a time. Each entry is a completely normal launch (same preview, same log lines, same
        // captures), so there is no second launch path to keep honest and nothing downstream has to
        // learn what a "batch" is.
        //
        // ponytail: the unit is a ScenarioCardSet string, not a new batch descriptor type. The
        // ceiling is that an entry chooses WHICH CARDS fly and nothing else; if a queue ever needs to
        // sweep a global knob between fleets, that belongs in the card's own overrides, which already
        // work per card.
        private static string[] _batch = new string[0];
        private static int      _batchIdx;      // index of the entry currently flying
        private static float    _batchNextAt;   // Time.time the next entry may launch; 0 = gap not started

        // THE OPERATOR'S OWN ScenarioCardSet, saved before the queue overwrites it (v1.0.0).
        // ArmBatchEntry's write is deliberate and stays exactly as its comment describes — but it is a
        // LOAN, not a handover, and nothing was giving it back. After the last fleet the setting still
        // read the final entry, so the F1 panel, the run board and the next un-queued launch all quietly
        // flew whatever the queue happened to end on, forever, with the operator's own selection gone and
        // nothing in the log saying it had been touched. Restored on BOTH ways out — the queue running
        // out, and the despawn key cancelling it — and in the same empty-sky window ArmBatchEntry relies
        // on, so the restoring write cannot stamp a '# cfg' line into an open capture either.
        // null = nothing saved, so EndBatch is a no-op and a queue-less launch never touches the setting.
        private static string   _cardSetSaved;

        // THE QUEUE, FOR THE RUN BOARD (v1.0.4). `_batch` was visible only in the log, so an operator
        // watching the board saw one card's clock ticking down and had no way to tell whether that was
        // the whole run or the first of fourteen fleets. On an unattended batch that is the difference
        // between "it's nearly done" and "it has an hour and a half left".
        internal static int    BatchIndex => _batch.Length > 0 ? _batchIdx + 1 : 0;   // 0 = no queue armed
        internal static int    BatchCount => _batch.Length;

        // Seconds still owed by the entries AFTER the one flying — per drone, plus the inter-fleet gap
        // each one costs (the same `max(3, stagger)` AdvanceBatch waits, which is the only overhead
        // between fleets big enough to notice). The CURRENT entry is not counted here: the board adds
        // `SuiteSecondsLeft`, which is the live measurement of it and always better than an estimate.
        internal static float BatchAheadSeconds()
        {
            if (_batch.Length == 0) return 0f;
            float gap = Mathf.Max(3f, StaggerSec(_plan)), s = 0f;
            for (int i = _batchIdx + 1; i < _batch.Length; i++) s += ScenarioPlayer.SecondsOf(_batch[i]) + gap;
            return s;
        }

        // The queue as it WOULD launch, for the panel drawn BEFORE the key is pressed: `_batch` is not
        // armed until RequestLaunch, so the preflight has to read the setting the same way that will.
        internal static string[] BatchPreview(out float seconds)
        {
            var b = SplitBatch(Cfg.ScenarioBatchQueue.Value);
            seconds = 0f;
            for (int i = 0; i < b.Length; i++) seconds += ScenarioPlayer.SecondsOf(b[i]);
            return b;
        }

        // Semicolon-separated, because an ENTRY is itself a comma list of card names.
        private static string[] SplitBatch(string spec)
        {
            var outp = new List<string>();
            if (!string.IsNullOrEmpty(spec))
                foreach (var raw in spec.Split(';'))
                {
                    string s = raw.Trim();
                    if (s.Length > 0) outp.Add(s);
                }
            return outp.ToArray();
        }

        // Point ScenarioCardSet at the current entry. Written through the ConfigEntry rather than
        // held in a private field so that everything downstream — Preview, SelectRaw, the '# config'
        // header stamped into each capture — sees exactly what it would if the operator had typed it,
        // and the artifact says which entry produced it with no new column.
        //
        // Safe to write HERE and only here: ConfigFile.SettingChanged stamps a '# cfg' line into every
        // capture that is open at the time, and both call sites run with the sky empty, so there is no
        // open capture to mislabel with the next batch's setup.
        private static void ArmBatchEntry()
        {
            if (_batch.Length == 0) return;
            Cfg.ScenarioCardSet.Value = _batch[_batchIdx];
        }

        // Hand the setting back. Called at the two ends of a queue's life and nowhere else — both are the
        // sky-empty window ArmBatchEntry's comment names, which is what keeps the '# cfg' stamping
        // argument true in this direction too. Idempotent: clearing `_cardSetSaved` is what makes a second
        // call (queue finished, then the despawn key) do nothing.
        private static void EndBatch()
        {
            _batch = new string[0];
            _batchIdx = 0;
            _batchNextAt = 0f;
            if (_cardSetSaved == null) return;
            // Compared, not written blind: an operator who edited ScenarioCardSet mid-queue would
            // otherwise get a silent second overwrite, and the log line would claim a restore that
            // undid his edit instead of the queue's.
            if (Cfg.ScenarioCardSet.Value != _cardSetSaved)
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] batch queue over — Scenario/ScenarioCardSet restored to '{_cardSetSaved}' "
                    + $"(the queue had left it on '{Cfg.ScenarioCardSet.Value}').");
            Cfg.ScenarioCardSet.Value = _cardSetSaved;
            _cardSetSaved = null;
        }

        // Fleet empty, queue not finished: fly the next entry. Called from FixedTick only when
        // _pending == 0 AND _live.Count == 0, so a batch can never start while the previous one is
        // still staggering in or still despawning.
        private static void AdvanceBatch()
        {
            // QUEUE EXHAUSTED. This is the one moment that is both "the last fleet is done" and "the sky
            // is empty" (FixedTick's interlock guarantees the second), so it is where the borrowed
            // ScenarioCardSet goes back. It used to be a bare `return`, which left the queue armed —
            // re-entered every fixed step for the rest of the session — and the setting overwritten.
            if (_batchIdx + 1 >= _batch.Length) { EndBatch(); return; }
            // The sky just went empty; let the last capture close and flush before the next fleet
            // spawns on top of it. Reuses the stagger knob instead of adding a second timing knob,
            // floored at 3 s because DroneStaggerSec can legitimately be 0 for a one-drone batch.
            // `_plan` is the fleet that just finished, which is the right card to ask: this gap belongs
            // to the batch entry whose sky is being cleared, not to the one about to spawn (whose card
            // has not been selected yet — ScenarioCardSet is advanced below).
            if (_batchNextAt <= 0f) { _batchNextAt = Time.time + Mathf.Max(3f, StaggerSec(_plan)); return; }
            if (Time.time < _batchNextAt) return;

            _batchIdx++;
            WTMouseAimPlugin.Log.LogInfo(
                $"[drone] batch entry {_batchIdx + 1}/{_batch.Length}: '{_batch[_batchIdx]}'.");
            ArmBatchEntry();
            LaunchFleet();
        }

        // =========================================================================================
        // Hotkey entry point. Arms the batch queue (a no-op when none is set) and launches the first
        // fleet; every later fleet comes from AdvanceBatch, which is why the queue state is reset
        // HERE and not in LaunchFleet.
        public static void RequestLaunch()
        {
            if (!Cfg.DroneEnabled.Value) return;
            if (_pending > 0)
            {
                WTMouseAimPlugin.Log.LogWarning($"[drone] a launch of {_pending} more is already in progress — ignoring.");
                return;
            }

            _batch    = SplitBatch(Cfg.ScenarioBatchQueue.Value);
            _batchIdx = 0;
            // BEFORE the first ArmBatchEntry, and only if nothing is saved yet: pressing the launch key
            // again while a queue is already part-flown must not "save" the value that queue wrote.
            if (_batch.Length > 0 && _cardSetSaved == null) _cardSetSaved = Cfg.ScenarioCardSet.Value;
            // PRINTED IN FULL BEFORE THE FIRST FLEET FLIES, for the same reason the A/B schedule is
            // (SetUpArmSchedule): the whole point of an unattended queue is that nobody is watching,
            // so a typo'd entry has to be visible in the first ten seconds instead of six hours later.
            if (_batch.Length > 1)
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] batch queue: {_batch.Length} fleets — '{string.Join("' -> '", _batch)}'. "
                    // THE TOTAL, IN THE ARTIFACT, before the first fleet flies — same argument as
                    // printing the entry list itself: nobody is watching an unattended queue, and an
                    // estimate that is wildly off is only findable if it sits in the log next to the
                    // elapsed time that disproves it.
                    + $"~{ScenarioPlayer.Clock(ScenarioPlayer.SecondsOf(_batch[0]) + BatchAheadSeconds())} "
                    + "per drone, plus each fleet's spawn stagger. The despawn key cancels the rest.");
            ArmBatchEntry();
            LaunchFleet();
        }

        // The launch itself. Captures the lane geometry ONCE, here, then lets FixedTick launch the
        // drones one at a time — so the layout is relative to where the player was when he asked,
        // not to wherever he has flown by the time the last one appears.
        private static void LaunchFleet()
        {
            _batchNextAt = 0f;      // this fleet is up; the gap is re-armed when the sky next empties

            Vector3 fwd = Vector3.forward;
            _laneBase = Vector3.zero.ToGlobalPosition();
            try
            {
                // LANES ARE RELATIVE TO WHOEVER IS WATCHING. With an aircraft that is his; with none
                // (menu, dead, ejected, spectating) it is the CAMERA. v0.90 — the old fallback was the
                // scene origin, and it was worse than "still a well-defined place": the origin is the
                // SAME point on every press, so a second launch while spectating put lane k exactly
                // where the first one did, and each drone's card anchor is its own spawn point. The
                // camera is both visible and observer-dependent. Fail-soft, like the probes.
                if (AimRig.TryGetContext(out var me, out _) && me != null)
                {
                    _laneBase = me.transform.position.ToGlobalPosition();
                    Vector3 f = me.transform.forward; f.y = 0f;
                    if (f.sqrMagnitude > 1e-6f) fwd = f.normalized;
                }
                else
                {
                    var cam = Camera.main;                    // stdlib; no game type, no new reflection seam
                    if (cam != null)
                    {
                        _laneBase = cam.transform.position.ToGlobalPosition();
                        Vector3 f = cam.transform.forward; f.y = 0f;
                        if (f.sqrMagnitude > 1e-6f) fwd = f.normalized;
                    }
                }
            }
            catch { /* geometry is best-effort; the defaults above are valid */ }

            _laneRight = Vector3.Cross(Vector3.up, fwd);      // horizontal right of the heading
            _laneFwd   = fwd;                                 // the other basis ray of the ring
            // Start past whatever is still up, rather than at 0. Auto-despawn (below) normally empties
            // the sky between batches, so this is the belt to that braces: it makes "press it twice"
            // safe even when the observer has not moved, which lane 0 alone does not.
            _slot      = _live.Count;
            _nextAt    = Time.time;                           // first one goes on the next fixed step

            // THE CARD IS THE TEST, SO THE CARD PICKS THE METAL (v0.90). A drone exists to fly a card,
            // and a card already declares the airframe it was designed on and the speed/altitude it
            // intends. Matching Drone/DroneAirframe, DroneSpawnAlt and DroneSpawnSpeed to it by hand
            // was three chances to get it wrong per batch, and getting it wrong does not refuse — the
            // card's own placement will drag the aircraft to its startSpeed/startAlt anyway, so the
            // only visible trace was a violent entry transient on the first replicate.
            //
            // The `cls` field is deliberately NOT consulted here: it is a PILOT-TYPE filter applied per
            // aircraft after spawn (does this card suit what I'm flying?), not a statement about what
            // to spawn. Reading it as one would let "Plane" mean an airframe.
            // Preview() already reports "" / 0 for every field when nothing is selected, so there is
            // no Cards>0 guard to write here: the fallbacks below ARE the no-card case.
            var pre = _plan = ScenarioPlayer.Preview();
            // AFTER the preview, not before: since v0.91 the fleet size is one of the things the card
            // gets to decide, and CountOf reads it off `_plan`. Ordering the other way round is how it
            // was written when the count could only come from Cfg, and it would silently pin every
            // batch to the global again.
            _pending = CountOf(pre);
            // THE RING IS SIZED ONCE, FROM THE RESOLVED FLEET SIZE, BEFORE THE STAGGER BEGINS — the
            // same number written to `_pending` above and printed on the line below. Re-deriving it
            // per lane would let a mid-stagger change move the ring under the lanes already on it,
            // and a ring whose radius moved is exactly the distance spread this layout removes.
            _laneN        = _pending;
            // FLOWN, not asked (v1.0.4): a card declaring `startAlt` collapses the deck — see
            // DeckSpreadFlown. Everything downstream keys off this one number (the deck count, the ring
            // radius, DeckOf, deckOff and the operator's line), so the collapse is one assignment and
            // cannot be half-applied.
            _laneDeckM    = DeckSpreadFlown(pre);
            _laneDecks    = _laneDeckM > 0f ? 2 : 1;
            _lanesPerRing = (_laneN + _laneDecks - 1) / _laneDecks;      // ceil
            _laneRadius   = RingRadius(_lanesPerRing, _laneDecks, _laneDeckM);
            _laneRoster   = Mathf.Max(1, AirframeList().Length);         // the deck diagonal's other axis

            // The geometry line is the operator's ONLY confirmation of the layout, so it describes
            // the ring truthfully rather than naming the two constants it was derived from. Built up
            // front, not nested in the interpolation below — see the note on `armPart`.
            string ringPart = _lanesPerRing > 1
                            ? $"{_lanesPerRing} lanes/ring on a {_laneRadius:0} m ring, {2f * _laneRadius * Mathf.Sin(Mathf.PI / _lanesPerRing):0} m between neighbours"
                            : $"1 lane/ring at {_laneRadius:0} m";
            string deckPart = DeckText(SpawnAlt(), _laneDeckM);
            if (deckPart.Length > 0) deckPart = ", " + deckPart;
            WTMouseAimPlugin.Log.LogInfo(
                $"[drone] launching {_pending} x '{string.Join(",", AirframeList())}' (by lane, wrapping) at {SpawnAlt():0} m / "
                + $"{SpeedText(pre)}, {StaggerSec(pre):0.#}s apart, {ringPart}, each heading outward along its own radius"
                + $"{deckPart}.");
            // THE DECK WAS DROPPED — SAY SO, AND SAY WHO HAD ASKED FOR IT (v1.0.4). This is the same
            // line the v1.0.2 warning occupied and the opposite verdict: the spread is no longer
            // "applied ON TOP OF the card's startAlt", it is ignored, because that is the placement kill
            // (ledger I12). Info either way — a card pinning the deck is not doing anything wrong, it is
            // asking for an experiment the placement has never been able to deliver (X32) — but never
            // silent: a fleet that flies one ring where the operator pinned two decks has to say so.
            float deckAsked = DeckSpreadM(pre);
            if (deckAsked > 0f && _laneDeckM <= 0f)
            {
                bool fromCard = ScenarioPlayer.DeclaredText(pre.Config, "Drone/DroneAltDeckM") != null;
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] DroneAltDeckM = {deckAsked:0} m [{(fromCard ? "from card" : "from F1")}] is IGNORED on this "
                    + $"launch — the card declares startAlt {pre.StartAlt:0} m and its first placement teleports every lane "
                    + $"there anyway (ledger X32), so the deck's only effect was to make that placement a "
                    + $"{deckAsked * 0.5f:0} m vertical move, which is 100% fatal on a variable-geometry airframe (I12). "
                    + $"The whole fleet spawns at {pre.StartAlt:0} m on one ring. Drop startAlt from the card if you want "
                    + "the decks back.");
            }
            // WHO DECIDED, ITEM BY ITEM. This is the operator's ONLY confirmation that the card drove
            // the spawn — "4000 m" alone looks the same whether the card asked for it or the knob just
            // happened to be there, and the difference is exactly what the self-describing card was
            // built to make visible. Printed even with no card, because "no card" is the case where a
            // silent line would be read as "the card is driving it".
            if (pre.Cards == 0)
                WTMouseAimPlugin.Log.LogWarning(
                    "[drone] no card is selected — the drones will fly the built-in level-hold, and the spawn "
                    + "state comes entirely from the Drone settings. Tick one in F1 > 'Scenario Cards'.");
            else
            {
                // Built up front rather than nested inside the interpolation below: an interpolated
                // string INSIDE an interpolation hole is legal C# but breaks check-architecture.py's
                // string stripper, which pairs quotes left to right and then loses its brace depth —
                // the top-level types after this point stop being found. Cheap to avoid, and the
                // flatter line is easier to read anyway.
                string armPart = string.IsNullOrEmpty(pre.ArmKnob)
                               ? "" : $", A/B on '{pre.ArmKnob}' from {pre.ArmSrc}";
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] card '{pre.Name}' ({pre.Cards} selected, {pre.Duration:0}s each, x{pre.Repeat} "
                    + $"from {pre.RepeatSrc}{armPart}): "
                    + $"airframe '{AirframeOf(pre)}' [{(string.IsNullOrEmpty(pre.Airframe) ? "DroneAirframe" : "card")}], "
                    + $"{AltOf(pre):0} m [{(ScenarioPlayer.Card.Declared(pre.StartAlt) ? "card" : "DroneSpawnAlt")}], "
                    + $"{SpeedText(pre)} [{(SpeedFromCard(pre) ? "card" : "DroneSpawnSpeed")}], "
                    + $"{_pending} drone(s) [{pre.CountSrc}].");
            }
        }

        // THE SPAWN STATE, CARD-FIRST. Taken as arguments rather than read off `_plan` so the run
        // board can ask the same three questions of a FRESH preview before the key is pressed — and
        // get, by construction, the answers the launch will use. Three functions with one caller each
        // would be indirection; three with two callers that must never disagree are the point (the
        // launch log and the board are both the operator's confirmation of what will fly).
        internal static string AirframeOf(ScenarioPlayer.Preflight p) =>
            string.IsNullOrEmpty(p.Airframe) ? (Cfg.DroneAirframe.Value ?? "") : p.Airframe;
        // `Card.Declared`, not `> 0`, on BOTH of the numeric ones (v1.0.0). A card that says 0 means it —
        // 0 m/s is a hover and 0 m MSL is the deck — and reading either as "the card doesn't say" is what
        // spawned 48 rotorcraft "hover" captures at DroneSpawnSpeed. See ScenarioPlayer.Card.Unset for the
        // rule; `AirframeOf` keeps its emptiness test because there is no aircraft called "".
        internal static float  AltOf(ScenarioPlayer.Preflight p)   =>
            ScenarioPlayer.Card.Declared(p.StartAlt) ? p.StartAlt : Cfg.DroneSpawnAlt.Value;

        // SPEED COMES IN TWO SHAPES SINCE v0.93, and only one of them has a batch-wide answer.
        //   SpeedOf     — no lane in hand. The ABSOLUTE form only; a corner-relative card has no
        //                 single number for the batch by construction, so this deliberately does not
        //                 pretend to one. Its callers (the run board, SpeedText) branch on
        //                 StartSpeedCorner and say "1.00x corner (per airframe)" instead of printing
        //                 a fallback that no lane will be placed at.
        //   SpeedOfLane — the real answer, for the lane about to spawn. Used by the spawn velocity AND
        //                 by the v0.92 envelope gate, which must check the speed the placement will
        //                 later write, not the card's raw number.
        internal static float  SpeedOf(ScenarioPlayer.Preflight p) =>
            ScenarioPlayer.Card.Declared(p.StartSpeed) ? p.StartSpeed : Cfg.DroneSpawnSpeed.Value;

        internal static float SpeedOfLane(ScenarioPlayer.Preflight p, string jsonKey)
        {
            // The policy itself lives in ScenarioPlayer, next to the placement that has to agree with
            // it — this is the Cfg fallback and nothing else, exactly like AltOf above.
            float v = ScenarioPlayer.ResolveStartSpeed(p.StartSpeed, p.StartSpeedCorner, jsonKey);
            return ScenarioPlayer.Card.Declared(v) ? v : Cfg.DroneSpawnSpeed.Value;
        }

        // The entry speed as the OPERATOR needs to read it, for the launch log and the run board. A
        // corner-relative card gets the multiple, not a number: printing one number for a per-lane
        // quantity is the misleading half of the only confirmation he gets.
        internal static string SpeedText(ScenarioPlayer.Preflight p) =>
            p.StartSpeedCorner > 0f ? $"{p.StartSpeedCorner:0.00}x corner (per airframe)"
                                    : $"{SpeedOf(p):0} m/s";

        // Did the CARD decide the entry speed, in either of its forms? (The board and the log spell
        // the answer differently, so they share the test and not the wording.)
        internal static bool SpeedFromCard(ScenarioPlayer.Preflight p) =>
            p.StartSpeedCorner > 0f || ScenarioPlayer.Card.Declared(p.StartSpeed);
        // Unlike the three above, the Cfg fallback lives in ScenarioPlayer.ResolveCount — because the
        // "as many as the airframe list names" rule needs the CARD, and a Preflight with no card
        // already carries Count 0. So this is a clamp and a no-card guard, not a second policy.
        internal static int    CountOf(ScenarioPlayer.Preflight p) =>
            Mathf.Clamp(p.Count > 0 ? p.Count : Cfg.DroneCount.Value, 1, 16);

        // THE RING RADIUS (v0.99). Takes LANES PER RING, not the fleet size — with two decks those
        // differ, and that difference is the whole point of the decks. Three terms, and the third is
        // the one that is easy to miss.
        //
        // (1) AbeamM, the floor.
        // (2) IN-DECK NEIGHBOURS. The chord between adjacent lanes on a circle of radius R is
        //     `2*R*sin(pi/M)`, so keeping the LaneM gap at M lanes per ring needs
        //     `R >= LaneM / (2*sin(pi/M))`. Worked, one deck: M=3 -> 3.46 km and M=8 -> 7.84 km (the
        //     5 km floor binds at 3, not at 8), M=16 (the hard clamp in CountOf) -> 15.4 km.
        // (3) CROSS-DECK NEIGHBOURS, and this is where the obvious version of decks is WRONG. The
        //     half-step azimuth offset that stops the decks stacking also puts a lane of one deck
        //     exactly BETWEEN two lanes of the other, i.e. `pi/M` away rather than `2*pi/M` — so the
        //     cross-deck horizontal gap is the HALF-chord, `2*R*sin(pi/(2M))`, about half the in-deck
        //     one, and at N=16 it converges on 3.06 km whatever the radius formula does. The deck
        //     spread is the only thing that makes that safe, so it is charged for here: the pair
        //     needs `sqrt(LaneM^2 - spread^2)` of HORIZONTAL gap to reach LaneM in 3-D, hence
        //     `R >= sqrt(max(0, LaneM^2 - spread^2)) / (2*sin(pi/(2M)))`.
        //
        // The consequence is worth knowing before setting the knob: the packing decks buy SCALES WITH
        // THE SPREAD, and a token spread buys nothing. N=16 goes 15.38 km (one deck) -> 15.32 km at a
        // 500 m spread -> 13.32 km at 3 km -> 7.84 km at 6 km, where term (3) vanishes entirely and
        // the decks are worth exactly the half-fleet-per-ring they promise. That is not a tax, it is
        // the honest price: at a 500 m spread two aircraft really would be 3.06 km apart.
        //
        // M<2 has no in-deck neighbour, so term (2) is skipped and sin(pi/1)=0 is never divided by;
        // with one deck term (3) is skipped too, since there is no cross-deck pair to separate.
        private static float RingRadius(int lanesPerRing, int decks, float deckSpreadM)
        {
            float r = AbeamM;
            if (lanesPerRing >= 2)
                r = Mathf.Max(r, LaneM / (2f * Mathf.Sin(Mathf.PI / lanesPerRing)));
            if (decks > 1)
            {
                float horiz = Mathf.Sqrt(Mathf.Max(0f, LaneM * LaneM - deckSpreadM * deckSpreadM));
                r = Mathf.Max(r, horiz / (2f * Mathf.Sin(Mathf.PI / (2f * lanesPerRing))));
            }
            return r;
        }

        // WHICH DECK LANE k FLIES — a LATIN-SQUARE DIAGONAL over (roster pass, airframe), not the
        // obvious alternation.
        //
        //     a = k % A     the airframe (AirframeForLane wraps the list, so this IS the airframe)
        //     c = k / A     which pass through the roster this lane is
        //     deck = (c + a) & 1
        //
        // Airframe `a` occupies lanes a, a+A, a+2A, …, i.e. c = 0,1,2,… at fixed a, so its decks run
        // (0+a), (1+a), (2+a) … mod 2 — STRICTLY ALTERNATING, for every airframe, at every roster
        // length and both parities of A. That is the property the decks exist for: altitude crossed
        // with airframe rather than confounded with it. `k % 2` gets it wrong for every even A (the
        // parity of k is then constant within an airframe), and no function of k alone with period p
        // can get it right — it fails at A = p. A=1 degenerates to plain alternation, correctly.
        //
        // NOT `(k / A) & 1`, which is also balanced per airframe but assigns decks in CONTIGUOUS
        // BLOCKS of A lanes: deck 0 would occupy one arc of the ring and deck 1 the opposite arc, so
        // altitude would be confounded with azimuth sector instead of with airframe. The diagonal
        // scatters both decks around the ring.
        //
        // The sequence at A=2 is 0,1,1,0,0,1,1,0 — the same SHAPE as ScenarioPlayer's ABBA `ArmOf`,
        // and that is a coincidence of shape only, not a confound: `ArmOf` is indexed by the
        // replicate/queue index across launches, this by the lane index within one fleet, and the
        // two indices are independent. `debugtests/test-lane-frame.py` asserts the full 2x2 stays
        // balanced, so nobody has to rediscover this before "fixing" it.
        private static int DeckOf(int k) =>
            _laneDecks < 2 ? 0 : ((k / _laneRoster) + (k % _laneRoster)) & 1;

        // THE TWO PRE-SPAWN KNOBS, CARD-FIRST (v1.0.2). Both are read while the fleet is being laid
        // out, i.e. BEFORE any card starts and therefore before `ApplyOverrides` has pinned anything —
        // so a card's `config[]` cannot reach them the way it reaches a Control lever. They resolve
        // through `ScenarioPlayer.DeclaredFloat` against the card's own array instead: same file, same
        // grammar, and the card wins.
        //
        // `Drone/DroneAltDeckM` is the one that cost a card: `hs-hold` was designed around a 3000 m
        // deck spread for its dynamic-pressure contrast, the live config held 0, and the batch would
        // have measured a different experiment and scored fine. Negative is meaningless and the Cfg
        // range already forbids it; clamping here rather than trusting the range covers the card path
        // too, which has no range to trust.
        //
        // Between markers because debugtests/test-card-owns.py compiles them verbatim against the
        // shipped CARD-OWNS region: these two ARE the pre-spawn half of the ownership rule, and the
        // way it breaks is someone "simplifying" one back to a bare Cfg read.
        // --- CARD-OWNS-SPAWN BEGIN ---
        internal static float DeckSpreadM(ScenarioPlayer.Preflight p) =>
            Mathf.Max(0f, ScenarioPlayer.DeclaredFloat(p.Config, "Drone/DroneAltDeckM", Cfg.DroneAltDeckM.Value));

        internal static float StaggerSec(ScenarioPlayer.Preflight p) =>
            Mathf.Max(0f, ScenarioPlayer.DeclaredFloat(p.Config, "Drone/DroneStaggerSec", Cfg.DroneStaggerSec.Value));
        // --- CARD-OWNS-SPAWN END ---

        // THE DECK YIELDS TO A DECLARED `startAlt` (v1.0.4 — ledger I12, and the fix for X32). One line
        // of policy; the reason it is a deletion and not a fourth guard is worth the paragraph.
        //
        // `DeckSpreadM` above answers "what spread was ASKED for". This answers "what spread the fleet
        // FLIES", and the two differ in exactly one case: a card declaring `startAlt` while a deck is
        // set. There the deck was never an altitude factor to begin with — `PlaceOnCondition` teleports
        // every lane to `c.startAlt` on its FIRST placement — so its only surviving effect on the
        // flight is that it turns that first placement from a no-op into a +/- spread/2 VERTICAL MOVE.
        // On a variable-geometry airframe that move is 100% fatal: **31 of 31 dead at dz = +/-1500 m
        // against 0 of 32 at dz = 0**, across 230-440 m/s, Fisher p = 4.1e-5 on the airframe co-factor.
        // `SwingWingController.RotatorInput.Animate` (`SwingWingController.RotatorInput.Animate`) writes `transform.Rotate(...)` on an
        // unparented `AeroPart` every fixed step the wing is slewing, and the wing IS still slewing when
        // the anchor placement lands — a Transform write on a body mid-teleport, which is the exact act
        // the `MoveAssembly` graveyard names. This is the one path that hands it a non-zero move.
        //
        // WHY COLLAPSING AND NOT REFUSING. With the spread at 0 the fleet is one deck at exactly
        // `startAlt`, `deckOff` below is identically zero, and the anchor placement's `dPos` is exactly
        // (0,0,0) — the aircraft is not moved at all, only levelled and given its entry velocity. R44
        // already flew this exact configuration by hand: `place-440-noteleport` is `place-440` with
        // `DroneAltDeckM: 0` pinned, and it wrote 10 of 10 complete captures at 440 m/s where its twin
        // died 3 of 3 (X33). A pre-spawn refusal would have been a fourth thing to keep in sync and
        // would have left the contradiction in place; this deletes it.
        //
        // AND THE RING PACKS HONESTLY AFTERWARDS, which is the half a refusal would have got wrong.
        // `RingRadius` charges its cross-deck term for reaching LaneM in 3-D *using the spread* — but
        // the placement deletes the spread, so a card-driven two-deck fleet ended up
        // `sqrt(LaneM^2 - spread^2)` apart horizontally and NOTHING apart vertically at the altitude it
        // was actually measured at (5.20 km at a 3 km spread, ~LaneM/2 at 6 km). Collapsing here feeds
        // `RingRadius` the geometry the fleet really flies, so the radius grows back to the single-ring
        // value and neighbours are a true LaneM apart in the plane they fly in.
        //
        // A CARD THAT DECLARES NO `startAlt` IS UNTOUCHED, and that is where the knob keeps its job:
        // the placement then targets `alt0`, the aircraft's own current altitude, so every lane's
        // placement is already dz = 0 and the two decks are both real and safe for the whole run.
        // Outside the CARD-OWNS-SPAWN markers deliberately — this is not a config read, it is what the
        // harness does with one, and `test-card-owns.py` compiles that region against a stub Preflight.
        internal static float DeckSpreadFlown(ScenarioPlayer.Preflight p) =>
            ScenarioPlayer.Card.Declared(p.StartAlt) ? 0f : DeckSpreadM(p);

        // The decks as the OPERATOR needs to read them, for the launch log and the run board — the
        // same shared-wording rule as SpeedText, and for the same reason: those two lines are his
        // only confirmation, and a card declaring `startAlt: 4000` that silently flies at 2500 and
        // 5500 is precisely the mismatch that never refuses and scores fine. Empty string when there
        // is one deck, so neither caller says anything about a feature that is off.
        internal static string DeckText(float altM, float spreadM)
        {
            if (spreadM <= 0f) return "";
            float h = spreadM * 0.5f;
            return $"2 alt decks {altM - h:0}/{altM + h:0} m (spread {spreadM:0} m)";
        }

        private static float SpawnAlt() => AltOf(_plan);
        // No SpawnSpeed() twin: since v0.93 the entry speed is a per-LANE question (see SpeedOfLane),
        // and a no-argument accessor is precisely how the gate and the placement would end up
        // checking different speeds. LaunchDue resolves it once with the lane's key in hand.

        // =========================================================================================
        // AUTORUN (v1.0.7) — the unattended loop: harness/autorun.ps1 sets WTM_AUTORUN=<queue> and boots
        // the game with -autoHost into WTM-Range; this waits for the mission, presses the spawn key once,
        // and when the queue has flown writes BepInEx/wtm-autorun.done and quits. HARNESS build only, and
        // inert without the env var, so neither a player nor a normal launch can reach it (NOMNOM §4).
        // The queue is set IN MEMORY with SaveOnConfigSet off: the operator's cfg file is never touched.
        // =========================================================================================
        // Metres from the game camera: the distance NO 0.35's physics LOD switches on. -1 = no camera.
        internal static float CamDistM(Aircraft ac)
        {
            var csm = SceneSingleton<CameraStateManager>.i;
            return csm == null || ac == null ? -1f : Vector3.Distance(csm.transform.position, ac.transform.position);
        }

        internal const string AutorunEnv = "WTM_AUTORUN";
        private static string _autoQueue;                 // null = autorun off (the normal case)
        internal static bool  AutorunActive => _autoQueue != null;
        private static float  _autoAt = -1f;              // unscaled time of the next autorun step
        private static int    _autoStage;                 // 0 wait mission, 1 settling, 2 launched, 3 armed, 4 done
        // WTM_TIMESCALE=<k> (autorun.ps1 -TimeScale): game seconds per wall second. Fixed dt is untouched,
        // so every physics step is the same size; only the steps per rendered frame grow. The game
        // itself resets Time.timeScale (pause, mission events), so AutorunTick re-applies it rather than
        // setting it once. Certified only by a 1x-vs-k A/B; `index-captures --check` guards each capture.
        internal const string TimeScaleEnv = "WTM_TIMESCALE";
        private static float  _autoScale = 1f;

        internal static void AutorunInit(BepInEx.Configuration.ConfigFile cf)
        {
            string q = System.Environment.GetEnvironmentVariable(AutorunEnv);
            if (string.IsNullOrWhiteSpace(q)) return;
            _autoQueue = q.Trim();
            if (float.TryParse(System.Environment.GetEnvironmentVariable(TimeScaleEnv),
                    System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var k))
                _autoScale = Mathf.Clamp(k, 1f, 8f);
            cf.SaveOnConfigSet = false;
            Application.runInBackground = true;           // an unfocused window must not pause the night
            AudioListener.volume = 0f;                    // silent, and nothing saved: the player's sound settings are untouched
            Cfg.DroneEnabled.Value = true;
            Cfg.ScenarioBatchQueue.Value = _autoQueue;
            Cfg.Enabled.Value = true;
            Cfg.WriteControl.Value = true;
            Cfg.DebugLogging.Value = false;
            WTMouseAimPlugin.Log.LogInfo($"[autorun] armed: queue '{_autoQueue}', timeScale {_autoScale:0.##}. Launching once WTM-Range is live; "
                + "wtm-autorun.done + quit when it has flown.");
        }

        // From Update. Unscaled time: nothing here may depend on the game clock running.
        internal static void AutorunTick()
        {
            if (_autoQueue == null || _autoStage == 4) return;
            float now = Time.unscaledTime;
            // Draw nothing: the GPU is idle and the physics is untouched (it never reads rendering).
            // The camera itself must stay — NO 0.35's physics LOD measures distance from its transform.
            var cam = Camera.main;
            if (cam != null && cam.cullingMask != 0) cam.cullingMask = 0;
            if (AudioListener.volume != 0f) AudioListener.volume = 0f;
            // Rewired hears the keyboard with the window minimised: typing elsewhere paused R229 and slowed R230. No drone needs it.
            if (Rewired.ReInput.isReady && Rewired.ReInput.controllers.Keyboard.enabled)
            {
                Rewired.ReInput.controllers.Keyboard.enabled = false;
                WTMouseAimPlugin.Log.LogInfo("[autorun] keyboard off for this run.");
            }
            // 0 = something paused the game: leave it paused rather than silently resume it.
            if (_autoStage >= 1 && Time.timeScale != 0f && Time.timeScale != _autoScale) Time.timeScale = _autoScale;
            switch (_autoStage)
            {
                case 0:   // the mission is live and we are its server
                    var sp = NetworkSceneSingleton<Spawner>.i;
                    if (sp == null || !sp.IsServer || Encyclopedia.i == null) return;
                    string m = MissionManager.CurrentMission?.LoadKey?.Name;
                    if (GameManager.gameState != GameState.SinglePlayer || m != "WTM-Range")
                    { AutorunFinish($"refused: state {GameManager.gameState}, mission '{m}' (want SinglePlayer, WTM-Range)"); return; }
                    _autoStage = 1; _autoAt = now + 15f;  // let terrain and the spawn UI settle
                    return;
                case 1:
                    if (now < _autoAt) return;
                    FreezeHost();                         // BEFORE the launch: the ring is laid out around it
                    RequestLaunch();
                    _autoStage = 2; _autoAt = now + 30f;
                    return;
                case 2:   // the queue arms inside RequestLaunch; still empty means it never did
                    if (BatchCount > 0) { _autoStage = 3; return; }
                    if (now >= _autoAt) AutorunFinish("refused: the queue never armed (see [drone] lines above)");
                    return;
                case 3:   // EndBatch empties the queue only with the sky empty; let the captures flush
                    if (BatchCount > 0 || _live.Count > 0 || _pending > 0) { _autoAt = now + 5f; return; }
                    if (now >= _autoAt) AutorunFinish("ok");
                    return;
            }
        }

        // THE CAMERA MUST NOT LEAVE THE RING (R47). -autoHost seats the host in a jet, the camera rides
        // it, and NO 0.35 flips an uncrewed aircraft to SIMPLE (merged, one-body) physics past 22 km from
        // the camera and only back to complex inside 15 km. Unflown, that jet dragged the camera off the
        // ring: R47 had lanes 8-10 simple from spawn and every lane simple by t=106 s, so R46 measured the
        // simplified model, not the one a player flies. Freezing every body of the host's jet pins the
        // camera at the ring centre (lanes sit ~9.7 km out), so every drone flies complex physics, as
        // every local aircraft did on 0.34.1. Kinematic bodies take no forces, so nothing else moves.
        private static void FreezeHost()
        {
            if (!GameManager.GetLocalAircraft(out var host) || host == null || host.partLookup == null) return;
            int n = 0;
            foreach (var part in host.partLookup)
                if (part != null && part.rb != null && !part.rb.isKinematic) { part.rb.isKinematic = true; n++; }
            WTMouseAimPlugin.Log.LogInfo($"[autorun] host aircraft '{host.definition?.name}' frozen ({n} bodies): "
                + "the camera stays at the ring centre, so drones keep complex physics.");
        }

        private static void AutorunFinish(string status)
        {
            _autoStage = 4;
            WTMouseAimPlugin.Log.LogInfo($"[autorun] {status} — quitting.");
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "wtm-autorun.done"),
                    $"{status}\n{WTMouseAimPlugin.RunTag}\nR{WTMouseAimPlugin.RunIndex}\n{_autoQueue}\n");
            }
            catch (System.Exception e) { WTMouseAimPlugin.Log.LogError($"[autorun] done-file: {e.Message}"); }
            Application.Quit();
        }

        // =========================================================================================
        // THE FIXED STEP. Called from WTMouseAimPlugin.FixedUpdate — a real fixed-step hook that
        // exists whether or not any drone is alive, which the per-pilot postfix does not (with zero
        // drones there is no pilot of ours for it to fire on). Deliberately NOT a coroutine: the
        // stagger has to be counted on the same clock the run is measured on.
        // =========================================================================================
        public static void FixedTick()
        {
            // BEFORE the interlock below, and that is deliberate: a lane relaunched here is in `_live`
            // by the time the `else` arm is evaluated, so the batch queue cannot step to the next fleet
            // while a lane of THIS one still owes replicates. Drained here rather than spawned at the
            // despawn because both callers of LaneLost are mid-walk over `_live` (PruneDead walks it
            // backwards; Despawn removes from it), and adding an entry underneath an index walk is how
            // one gets skipped.
            if (_relaunch.Count > 0) RelaunchOwedLanes();
            if (_pending > 0) LaunchDue();
            MeasureSeparation();
            if (_live.Count > 0) KeepComplex();   // own line: the PruneDead/else pair below is the interlock
            if (_live.Count > 0) PruneDead();
            // Sky completely empty — nothing alive, nothing still staggering in. That is the ONLY
            // moment a queued fleet is allowed to start, so the two counters are the whole interlock.
            // `> 0`, not `> 1` (v1.0.0): a ONE-entry queue also overwrote ScenarioCardSet, and with the
            // old bound it never reached AdvanceBatch, so it was the one case that could never hand the
            // setting back. Everything else is unchanged — AdvanceBatch's own first line still refuses
            // to launch past the end of the queue, it just calls EndBatch on the way out now.
            else if (_pending == 0 && _batch.Length > 0) AdvanceBatch();
        }

        private static float _hitchArmed;   // Time.time the current hitch was first reported (edge gate)

        // CALLED FROM Update(), NOT FixedTick — and that is the whole content of the v0.92.1 fix.
        //
        // `Time.unscaledDeltaTime` returns the RENDERED-frame delta only when read from a per-frame
        // callback. Read from inside FixedUpdate, Unity substitutes `fixedUnscaledDeltaTime`, which is
        // a CONSTANT — so from v0.86 (when the column was added) to v0.92 this sampled the fixed step
        // and called it frame time.
        //
        // Measured on R27, which is why this is not a theoretical tidy-up: `frameMs` read exactly
        // 16.70 ms on all 223,899 rows of a 352-capture batch. One distinct value, zero variance, on
        // the column whose entire purpose is showing that a frame hitch landed on one replicate's
        // segment and not another's. It also MISSED a 119 ms hitch that the log caught while four
        // recorders were open and sampling through it — the value only ever moved when Unity's
        // catch-up machinery engaged, i.e. it was a coarse stall flag masquerading as a budget meter.
        // The direct cost: the harness could not answer "is there frame headroom for more drones?",
        // which is the question the stagger and this column exist to make answerable.
        //
        // The hitch WARNING is unaffected in kind but becomes far more sensitive here, since it now
        // sees the actual frame times rather than only the ones big enough to distort the fixed clock.
        internal static void SampleFrameTime()
        {
            float dt = Time.unscaledDeltaTime;
            bool rising = dt >= HitchSec && FrameDt < HitchSec;
            FrameDt = dt;   // sampled ALWAYS, harness on or off — it is a recorder signal, not a drone signal
            // The LOG, though, is gated: an installer who never touches the harness should not find
            // warnings about his frame rate in a mouse-aim mod's log.
            if (rising && Cfg.DroneEnabled.Value && Time.time - _hitchArmed > 0.25f)
            {
                _hitchArmed = Time.time;
                WTMouseAimPlugin.Log.LogWarning($"[drone] frame hitch: {dt * 1000f:0} ms (fixed step {Time.fixedDeltaTime * 1000f:0} ms)");
            }
        }

        private static void LaunchDue()
        {
            if (Time.time < _nextAt) return;
            // `_plan` — the Preflight this launch was sized from — so the lane spacing in TIME comes
            // from the same card that sized the ring in SPACE. Re-reading Cfg here would let an F1 edit
            // mid-stagger change the spacing of the lanes still to come (v1.0.2).
            _nextAt = Time.time + Mathf.Max(0f, StaggerSec(_plan));
            _pending--;
            LaunchLane(_slot++, 0, 0);
        }

        // ONE LANE: LAID OUT, GATED AND SPAWNED. Split out of LaunchDue in v1.0.2 so the respawn path
        // reuses the WHOLE thing — ring geometry, deck assignment, per-lane airframe, per-lane entry
        // speed, the envelope gate and the skip-or-cancel refusal policy — rather than growing a second
        // spawn site beside it. A parallel implementation here is the one thing that would make a
        // respawned lane's capture non-comparable with its own earlier ones, since every one of those
        // steps is part of the entry condition.
        //
        // `slot` is a PARAMETER and not `_slot` for exactly that reason: a respawn re-flies the lane it
        // lost (same azimuth, same deck, same airframe), not the next one in line. `_slot` stays the
        // stagger's own cursor and is advanced by the caller above.
        private static void LaunchLane(int slot, int resumeAt, int respawns)
        {
            string key = AirframeForLane(slot);

            // THIS LANE'S OUTWARD RADIAL. `u` is the unit ray at azimuth 2*pi*k/N in the ring basis;
            // it is both where the drone is placed and where it is pointed, which is the property the
            // whole layout rests on (see the header): |pos - base| then depends on t alone, never on
            // which lane you are.
            //
            // `turn` IS THE OVERFLOW GUARD, AND IT IS DELIBERATE. `_slot` starts at `_live.Count`, not
            // 0, so "press it twice" cannot put a new drone where a live one is — on the old infinite
            // LINE that came free, since lane k+1 was simply further out. A ring is finite, so
            // azimuth alone WRAPS: with a previous fleet still up, `_slot % N` aims the new lane 0 at
            // exactly the old lane 0's ray. Pushing each full wrap out by one LaneM keeps that
            // guarantee for the cost of one term, and it costs the matched-distance property NOTHING
            // in the case that measures: `AdvanceBatch` only ever launches into an empty sky, so a
            // batch's own fleet always has turn == 0 and sits on one exact ring. A hand-pressed
            // relaunch over a live fleet is not a measurement, and it is still not a mid-air.
            int turn = slot / _laneN;
            int k    = slot % _laneN;
            // DECK BY LATIN-SQUARE DIAGONAL over (roster pass, airframe) — see DeckOf. Plain
            // alternation (`k % 2`) looks right and is wrong: the airframe of lane k is `k % A`
            // (AirframeForLane wraps), so for an EVEN-length airframe list the parity of k is
            // constant within an airframe and every airframe lands entirely on one deck — deck and
            // airframe 100% confounded, which is exactly the artifact the decks exist to remove.
            int deck = DeckOf(k);
            // The lane's index WITHIN ITS OWN DECK, counted rather than derived: the diagonal is not
            // `k / 2`, so there is no closed form worth trusting here. k < 16 and this runs once per
            // launched lane (seconds apart), so a count is free and cannot be subtly wrong.
            int idx = 0;
            for (int j = 0; j < k; j++) if (DeckOf(j) == deck) idx++;
            // Half a step of azimuth between the decks, so the two rings INTERLEAVE instead of
            // stacking one drone directly above another — and RingRadius is charged for the
            // resulting half-chord, which is what keeps the cross-deck pair at LaneM in 3-D.
            float theta = 2f * Mathf.PI * idx / _lanesPerRing
                        + deck * Mathf.PI / _lanesPerRing;
            Vector3 u   = Mathf.Cos(theta) * _laneRight + Mathf.Sin(theta) * _laneFwd;
            // Converted HERE, at the launch instant, not cached at the press: that is the whole fix.
            // `ToLocalPosition()` adds the CURRENT `Datum.originPosition`, so however many origin
            // shifts have landed during the stagger, this lane is laid out from the same physical
            // point every other lane in the batch was.
            Vector3 pos = _laneBase.ToLocalPosition() + u * (_laneRadius + LaneM * turn);
            // Decks are CENTRED on the card's altitude, so the fleet mean is what it always was: with
            // one deck the offset is identically zero, with two it is -/+ half the spread.
            float deckOff = _laneDeckM * (deck - (_laneDecks - 1) * 0.5f);
            // DroneSpawnAlt is MSL in the DATUM frame — the same frame `Aircraft.GlobalPosition().y`
            // and every card's startAlt are expressed in. Round-tripping a global y through
            // ToLocalPosition converts it without this file needing to know whether the floating
            // origin shifts y at all (ScenarioPlayer's placement dodges the same question).
            pos.y = new GlobalPosition(0f, SpawnAlt() + deckOff, 0f).ToLocalPosition().y;

            // THE LANE'S OWN ENTRY SPEED (v0.93). Resolved once, here, and used by the gate and the
            // spawn velocity both — with a corner-relative card these differ per lane, and asking
            // twice (or asking the batch-wide SpeedOf) is how a lane gets gated on one speed and
            // placed at another.
            float laneSpeed = SpeedOfLane(_plan, key);

            // FEASIBILITY BEFORE THE SPAWN (v0.92). Refusing here rather than after registering the
            // aircraft is the entire value of the check: an unflyable lane then costs nothing and,
            // more to the point, never writes a capture. `null` flows into the SAME skip-or-cancel
            // decision an unknown jsonKey takes below — one policy for "this lane will not happen",
            // not a second one bolted alongside it. Still live under v0.93: a corner multiple is not
            // automatically flyable (2.0x corner is over Vmax on most of the roster), it is just no
            // longer a number chosen without reference to the airframe.
            // EVERY LANE FLIES ITS OWN HEADING — there is no shared `_laneRot` any more. The velocity
            // is still derived FROM the attitude rather than from `u` directly (the two are equal by
            // construction) so that the nose and the velocity vector cannot drift apart if one of
            // them is ever changed.
            Quaternion laneRot = Quaternion.LookRotation(u, Vector3.up);
            var d = EntrySpeedFlyable(key, laneSpeed, _plan.OnNozzles)
                  ? Spawn(key, pos, laneRot, laneRot * Vector3.forward * laneSpeed)
                  : null;
            // THE LANE IDENTITY, stamped on the way out. Same fixed step as the spawn and ahead of any
            // pilot postfix, so `OnPilotStep` cannot read a half-identified drone: `Pilot_OnAeroInputsApplied`
            // fires from JobManager's own pass later in the step, never re-entrantly from SpawnAircraft.
            if (d != null) { d.Slot = slot; d.ResumeAt = resumeAt; d.Respawns = respawns; }
            if (d == null)
            {
                // With ONE airframe the next lane fails identically (no server, bad jsonKey, no
                // Spawner), so drop the rest instead of printing the same warning once per drone.
                // With a LIST the batch is heterogeneous and that inference is wrong — a single bad
                // jsonKey must cost its own lane and nothing else — so skip and carry on. Either way
                // the refusal is a log line, never a silent no-op.
                if (AirframeList().Length > 1)
                {
                    WTMouseAimPlugin.Log.LogWarning(
                        $"[drone] lane {slot} ('{key}') was refused — skipping it; {_pending} lane(s) still to launch.");
                    return;
                }
                _pending = 0;
                // A RESPAWN carries no pending launches with it, so the fleet-wide wording would be a
                // lie there — and the operator needs the other sentence anyway: this lane is out, and
                // its remaining replicates are the shortfall a short capture count will show.
                WTMouseAimPlugin.Log.LogWarning(respawns > 0
                    ? $"[drone] lane {slot} ('{key}') was refused on respawn {respawns} — the lane is out; "
                      + "its remaining replicates will not fly."
                    : "[drone] launch aborted — the remaining drones in this request were cancelled.");
            }
        }

        // PER-DRONE AIRFRAME (v0.86). `Cfg.DroneAirframe` is a COMMA LIST of Encyclopedia jsonKeys,
        // indexed by lane and wrapped — so a single value (every config file that exists today) still
        // puts that one airframe in every lane, byte-identical to v0.85, and "FS12, KR67" flies one of
        // each. Deliberately no new config key and no matrix scheme: `Spawn` already takes the airframe
        // per call, so this is the whole change.
        // ponytail: airframe only. LOADOUT is still `null` at the Spawn call — the game's loadout
        // parameter is a `Loadout` object, not a name, and nobody should write that against a guessed
        // shape. When the API is known, the lane index is the hook: give Drone a per-lane loadout the
        // same way, and the .airframe.json sidecar already records the resulting stations/masses/drag
        // per capture, so the analysis side needs no change.
        // v0.90: a card that names its airframe overrides the whole list, not one lane — the card is
        // one test, and a batch flying it on a mix of airframes is not replicates of anything
        // (compare-runs.py refuses to pool across jsonKeys for exactly that reason). A heterogeneous
        // batch is still available: leave `airframe` out of the card and use the Cfg list.
        // Between markers: debugtests/test-fleet-resolve.py extracts these two verbatim and checks
        // them against ScenarioPlayer.CountKeys, which must count exactly the tokens this splits —
        // they are a deliberate count-only / assignment pair, and a disagreement means the fleet size
        // and the lane assignment come from two different readings of one string.
        // --- FLEET-RESOLVE BEGIN ---
        private static string[] AirframeList()
        {
            // One path, not two: AirframeOf already picks the card's key over the list, and a jsonKey
            // never contains a comma — so splitting a card's single key just yields that key.
            var parts = AirframeOf(_plan).Split(',');
            int n = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                string s = parts[i].Trim();
                if (s.Length > 0) parts[n++] = s;
            }
            if (n == 0) return new[] { "" };   // Spawn refuses an empty key with its own log line
            System.Array.Resize(ref parts, n);
            return parts;
        }

        private static string AirframeForLane(int slot)
        {
            var list = AirframeList();
            return list[slot % list.Length];
        }
        // --- FLEET-RESOLVE END ---

        // =========================================================================================
        // CAN THIS AIRFRAME HOLD THE ENTRY CONDITION AT ALL? (v0.92)
        //
        // A card declares ONE entry speed and a batch may name ten airframes. Nothing refuses the
        // mismatch today: the lane spawns, the placement writes a speed the aircraft cannot hold,
        // and the capture measures the decay back to whatever it CAN hold — which scores perfectly
        // well and answers a different question. That is the failure mode v0.90/v0.91 removed from
        // the airframe/alt/speed knobs, one level down: not a wrong value but an IMPOSSIBLE one.
        // The shipped grid has three of them by construction (AIRFRAMES.md): every `oblique-*`,
        // `sweep-*` and `e1`-`e3` card asks for 250 m/s, and `CAS1` tops out at 205.6, `COIN` at
        // 141.7, the rotorcraft lower still.
        //
        // Asked BEFORE the spawn, off `Encyclopedia.Lookup` (a public static
        // Dictionary<string, UnitDefinition> filled by `Encyclopedia.AfterLoad`, decompile `Encyclopedia.Lookup`) —
        // an aircraft instance would defeat the point, which is to refuse without creating a unit.
        // =========================================================================================

        // What one airframe's definition publishes about its envelope. Nested rather than a
        // top-level type because it is the return shape of the one function below, not a subsystem.
        internal struct Envelope
        {
            public float VStall;   // m/s
            public float VMax;     // m/s
            public float Corner;   // m/s — the speed the devs' own table calls its manoeuvring point
            public float GLimit;   // g
        }

        // FAIL-SOFT, exactly like the FBW/canard/helo probes in ChaseController: `false` means "we
        // could not read it", NEVER "the bounds are zero". A zero Vmax taken as a real bound would
        // refuse every lane on an airframe we merely failed to look up, and a probe that cancels a
        // batch because a field was missing is worse than no probe at all. The out-value is
        // untouched on false by construction, so there is no zero for a caller to mistake for data.
        // The FBW's own corner speed, read off the PREFAB — no aircraft instance, same as everything
        // else in this block. `ControlsFilter.GetFlyByWireParameters()` is public (`ControlsFilter.GetFlyByWireParameters`) and packs
        // cornerSpeed at index 2 (`FlyByWire.GetParameters()`, `ControlsFilter.FlyByWire.GetParameters`), so this needs no reflection —
        // it is the same public accessor the v0.55 FBW probe in ChaseController already reads
        // `_fbwCorner` out of, just asked of a prefab instead of a flying aircraft. `GetComponentInChildren`
        // with `includeInactive` because a prefab's hierarchy is inactive and `HeloControlsFilter`
        // (`HeloControlsFilter`) derives from `ControlsFilter`, so rotorcraft resolve through the same call.
        //
        // FAIL-SOFT, and NaN is the sentinel on purpose: 0 is a speed and would silently become an
        // entry condition. Cached per jsonKey — both to keep this off the per-lane launch path and
        // because the cache IS the once-per-airframe warning: the value (sentinel included) is
        // computed exactly once, so the log line cannot repeat.
        private static readonly Dictionary<string, float> _fbwCornerByKey = new Dictionary<string, float>();

        private static float FbwCornerSpeed(string jsonKey)
        {
            if (_fbwCornerByKey.TryGetValue(jsonKey ?? "", out float cached)) return cached;
            float v = float.NaN;
            try
            {
                if (Encyclopedia.i != null && Encyclopedia.i.TryGetPrefab(jsonKey ?? "", out var prefab) && prefab != null)
                {
                    var cf = prefab.GetComponentInChildren<ControlsFilter>(true);
                    if (cf != null)
                    {
                        var (_, p) = cf.GetFlyByWireParameters();
                        if (p != null && p.Length > 2 && p[2] > 0f) v = p[2];
                    }
                }
            }
            catch { /* fall through to the sentinel — never throw into the launch path */ }
            if (float.IsNaN(v))
                WTMouseAimPlugin.Log.LogWarning(
                    $"[drone] '{jsonKey}': could not read ControlsFilter.FlyByWire.cornerSpeed off the prefab — "
                    + "falling back to the encyclopedia's AI cornerSpeed, which the flight model does not use. "
                    + "A startSpeedCorner card will enter THIS lane at a different aerodynamic state than the rest "
                    + "of the fleet; pin an absolute startSpeed if that matters.");
            _fbwCornerByKey[jsonKey ?? ""] = v;
            return v;
        }

        internal static bool TryEnvelope(string jsonKey, out Envelope e)
        {
            e = default(Envelope);
            try
            {
                // The SAME readiness test the spawn uses, not a second one: `Lookup` is populated by
                // `Encyclopedia.AfterLoad`, the loader callback that also makes `i` non-null, so one
                // question answers both. (The null check on the dictionary itself is the cheap
                // belt — a static field the game clears is not ours to assume about.)
                if (Encyclopedia.i == null || Encyclopedia.Lookup == null) return false;
                if (!Encyclopedia.Lookup.TryGetValue(jsonKey ?? "", out var ud)) return false;
                var ad = ud as AircraftDefinition;
                if (ad == null || ad.aircraftInfo == null || ad.aircraftParameters == null) return false;

                // KM/H -> M/S. `aircraftInfo` is the encyclopedia's display block and is in km/h at
                // every use site in the game (`CameraCockpitState.EnterState`, `EncyclopediaBrowser.DisplayUnitInfo`); `aircraftParameters` is already
                // m/s. Mixing the two is a silent factor of 3.6.
                e.VStall = ad.aircraftInfo.stallSpeed / 3.6f;   // `AircraftInfo.stallSpeed`
                e.VMax   = ad.aircraftInfo.maxSpeed   / 3.6f;   // `AircraftInfo.maxSpeed`
                // NOT `aircraftParameters.maxSpeed`, which is the obvious field and the wrong one:
                // it is a NORMALIZER (`aircraft.speed / maxSpeed` at `AutopilotHelo.AutoAim`, `AutopilotTiltwing.AutoAim`, `TiltWingController.FixedUpdate`) reading
                // a flat 600 for every fast jet, so a check built on it concludes that the 141 m/s
                // Cricket can do 250. The two agree only for rotorcraft.
                // CORNER SPEED: the FLIGHT MODEL's, not the AI's. There are TWO `cornerSpeed` fields
                // and until v0.96 this read the wrong one. `aircraftParameters.cornerSpeed` (`AircraftParameters.cornerSpeed`)
                // is consumed only by the AI — throttle policy (`AIPilotCombatModes.UseFixedGuns`), glideslope (`AIPilotLandingState.JoinPattern`), effort
                // scaling (`AutopilotPlane.AutoAim`) — while the thing that actually shapes the stick is
                // `ControlsFilter.FlyByWire.cornerSpeed` (`ControlsFilter.FlyByWire.cornerSpeed`): it is the pitch-rate demand's
                // saturation speed (`targetPitchAngVel = pitch * gLimitPositive * 9.81 /
                // max(speed, cornerSpeed * 0.75)`, `ControlsFilter.FlyByWire.Filter`) and the G-limit knee (`ControlsFilter.AutoTrimmer.Trim`). Measured
                // over the whole capture corpus (1604 sidecars, both numbers already recorded) they
                // differ by 0.556x (Darkreach 100 vs 180) to 1.417x (AttackHelo1 170 vs 120) — so a
                // `startSpeedCorner` card, whose entire claim is "every lane enters at the same
                // aerodynamic state", was spreading the fleet over 2.2x of true FBW corner. Falls
                // back to the AI value, never to zero.
                float fbwCorner = FbwCornerSpeed(jsonKey);
                e.Corner = float.IsNaN(fbwCorner) ? ad.aircraftParameters.cornerSpeed : fbwCorner;
                e.GLimit = ad.aircraftParameters.aircraftGLimit; // `AircraftParameters.aircraftGLimit`
                // A definition that publishes no Vmax has nothing to check against; report unknown
                // rather than hand back a ceiling of zero that would refuse everything.
                return e.VMax > 0f;
            }
            catch { return false; }   // never throw into the launch path
        }

        // THE MARGINS, and why these rather than the round numbers.
        //   Floor 1.10x Vstall — not "can it stay airborne" but "can it manoeuvre": 1.10 Vs leaves
        //     1.21 g of load before the stall, i.e. ~34 deg of sustained bank, the least that lets a
        //     card measure a control law instead of a stall. The obvious 1.20 was rejected on the
        //     SHIPPED grid: its tightest legitimate pairing is `stol-*` at 90 m/s on `SmallFighter1`
        //     (Vstall exactly 75.0), a ratio of exactly 1.200 — so a 1.2 floor would decide a card
        //     AIRFRAMES.md calls flyable by the float rounding of `stallSpeed / 3.6`. 1.10 gives
        //     that pairing 9% of clearance and still refuses anything genuinely near the stall.
        //   Ceiling 0.95x Vmax — an airframe pinned at Vmax has no energy left to manoeuvre with,
        //     and cannot HOLD the condition either: the placement writes the speed once and thrust
        //     alone has to keep it. The 250 m/s family clears this on every airframe that can fly it
        //     at all (tightest: `Darkreach` at 0.895) and fails it on exactly the three AIRFRAMES.md
        //     names — `CAS1` (0.95 x 205.6 = 195.3), `COIN` (134.6), and all three rotorcraft.
        // ponytail: speed only. Altitude has no per-airframe bound to check against — there is no
        // service ceiling anywhere in the decompile (AIRFRAMES.md trap 5), and `maxEditorHeight` is
        // an editor placement limit, not a physics one.
        //
        // Between markers because debugtests/test-fleet-resolve.py compiles these two verbatim and
        // asserts the documented roster pairings against them — in particular that `stol-*` at
        // 90 m/s on `SmallFighter1` (Vstall exactly 75.0) clears the floor with room to spare, which
        // is the whole reason the floor is not 1.20. A Python copy of the numbers would agree with
        // itself after someone "rounded them up".
        // --- ENTRY-MARGINS BEGIN ---
        private const float StallMargin = 1.10f;
        private const float VMaxMargin  = 0.95f;
        // --- ENTRY-MARGINS END ---

        // Returns false having ALREADY logged the reason, so the caller only has to skip the lane —
        // the same division of labour as the unknown-jsonKey refusal inside `Spawn`. An UNKNOWN
        // envelope never refuses.
        //
        // KNOWN LIMITATION, NOT FIXED HERE: THIS GATE IS DENSITY-BLIND. `aircraftInfo`'s Vstall/Vmax
        // are sea-level figures and the placement writes a TAS, so true stall TAS at 6 km is about
        // sqrt(rho0/rho6000) = sqrt(1.225/0.660) = 1.36x the number checked here — a lane this gate
        // passes can be below stall on a high deck. It has bitten once: `oblique-below-c` put Darkreach
        // at 0.95x corner = 95 m/s at 6000 m, under 1.10x its density-corrected stall, and the lane was
        // dropped (2026-12-21). `debugtests/check-card.py` (stall-density) is density-aware and is what
        // catches this before a flight; this gate still does not. What makes it REACHABLE is v0.99's `Cfg.DroneAltDeckM`, which puts half a fleet
        // above the card's own altitude on the operator's say-so. Fixing it means an ISA density model
        // and the deck altitude in hand at gate time, which is a bigger change than the exposure.
        //
        // v0.99.1 — `internal`, because it had exactly ONE call site and that was the defect. It gated
        // the SPAWN velocity only, i.e. sel[0]'s speed, once. `ScenarioPlayer.PlaceOnCondition` writes
        // a speed too, once per card per replicate, and had no envelope check at all — so card 2 of a
        // multi-card selection could ask 250 m/s of a CAS1 (Vmax 205.6), the placement would write it,
        // and the capture would measure the decay back to what the airframe can hold while scoring
        // perfectly well against a different question. The gate belongs at every write of a speed to
        // an aircraft, not at the first one anybody happened to notice.
        internal static bool EntrySpeedFlyable(string jsonKey, float speed, bool onNozzles = false)
        {
            // A HOVER IS NOT A FIXED-WING SPEED (v1.0.0). `speed <= 0` reaches here only from a card that
            // DECLARES 0 (the rotor pair) or from an operator who set DroneSpawnSpeed to it, and the
            // Vstall floor below is a wing's number — applying it would refuse every rotorcraft hover
            // lane before it spawned. One rule, here, because this is the shared gate: both writes of a
            // speed to an aircraft (the spawn velocity and PlaceOnCondition) go through it, and a copy of
            // the exemption at either call site is how they come to disagree.
            if (speed <= 0f) return true;
            if (!TryEnvelope(jsonKey, out var e)) return true;

            float lo = onNozzles ? 0f : e.VStall * StallMargin, hi = e.VMax * VMaxMargin;
            // Built up front rather than nested in the interpolation below — an interpolated string
            // inside an interpolation hole is legal C# but breaks check-architecture.py's string
            // stripper (see the same note in RequestLaunch).
            string bound = speed < lo ? $"below the {StallMargin:0.00}x Vstall floor of {lo:0.#} m/s (Vstall {e.VStall:0.#})"
                         : speed > hi ? $"above the {VMaxMargin:0.00}x Vmax ceiling of {hi:0.#} m/s (Vmax {e.VMax:0.#})"
                         : null;
            if (bound == null) return true;

            WTMouseAimPlugin.Log.LogWarning(
                $"[drone] refused: '{jsonKey}' cannot fly the {speed:0.#} m/s entry condition — it is {bound}; "
                + $"FBW corner {e.Corner:0.#} m/s, {e.GLimit:0.#} g. Give this airframe its OWN card — a slower "
                + "startSpeed on the shared one re-bands every other lane at once.");
            return false;
        }

        // An aircraft can leave without us: it can be shot down, fly into the sea, or be cleaned up
        // by the mission. Unity reports a destroyed object as `null` WITHOUT throwing, so a stale
        // dictionary entry never announces itself — it just keeps a recycled instance id mapped to a
        // corpse. Prune every fixed step; the list is a handful of entries.
        // The other half of DronePhysicsLodPatch (R55). The game SPAWNS an uncrewed aircraft merged
        // (`SetSimplePhysics`, not routed through SetPhysicsMode) and only `CheckRadarAlt` flips it
        // complex, and only within 15 km of the camera. A 16-lane ring sits at 15.4 km, so in R55 all
        // 32 spawns stayed merged for the whole batch (160/160 captures void, LAW-LEDGER L20). Do the
        // game's own flip ourselves, at the same fixed-update timing its `SetPhysicsMode` awaits, and
        // never from the pilot-step seam, which runs while the aero jobs are scheduled. Once complex,
        // the patch keeps it there.
        // SEPARATION (v1.0.7). Each drone's distance to its nearest live neighbour, every fixed tick,
        // read by the recorder as the `nearM` column. The ring is packed by judgement rather than by a
        // turn-circle bound now, so a near pass or a mid-air has to show up in the data instead of
        // being designed out: filter on `nearM` (and `dmgFrac`, which already catches a hit).
        // -1 = no other live drone. O(N^2) over at most 16 lanes, 120 pairs.
        private static void MeasureSeparation()
        {
            for (int i = 0; i < _live.Count; i++) _live[i].NearM = -1f;
            for (int i = 0; i < _live.Count; i++)
            {
                var a = _live[i].Aircraft; if (a == null) continue;
                for (int j = i + 1; j < _live.Count; j++)
                {
                    var b = _live[j].Aircraft; if (b == null) continue;
                    float m = Vector3.Distance(a.transform.position, b.transform.position);
                    if (_live[i].NearM < 0f || m < _live[i].NearM) _live[i].NearM = m;
                    if (_live[j].NearM < 0f || m < _live[j].NearM) _live[j].NearM = m;
                }
            }
        }

        internal static float NearestM(Aircraft ac) =>
            ac != null && _byAircraftId.TryGetValue(ac.GetInstanceID(), out var d) ? d.NearM : -1f;

        private static void KeepComplex()
        {
            for (int i = 0; i < _live.Count; i++)
            {
                var d = _live[i]; var ac = d.Aircraft;
                // PhysMode >= 0: the drone has taken a pilot step, so the spawn has finished building it
                if (d.PhysMode >= 0 && ac != null && ac.simplePhysics && !ac.disabled) ac.SetComplexPhysics();
            }
        }

        private static void PruneDead()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var d = _live[i];
                if (d.Aircraft == null || d.Aircraft.disabled)
                {
                    WTMouseAimPlugin.Log.LogInfo($"[drone] #{d.Id} is gone (destroyed or disabled by the game) — deregistered.");
                    _live.RemoveAt(i);
                    _byAircraftId.Remove(d.AircraftId);
                    LaneLost(d, "destroyed or disabled by the game");   // BEFORE ForgetState — it drops the queue
                    ForgetState(d.AircraftId);
                    continue;
                }

                // AUTO-DESPAWN WHEN THE CARD IS DONE (v0.90). ONE rule — "not flying a card" — covers
                // suite complete, aborted, refused, and never-started, so there is no path that leaves
                // an aircraft circling unattended. That matters beyond tidiness: a live drone keeps a
                // full complex-physics aero job and all three of its per-aircraft registries alive, and
                // that is the same frame budget the launch stagger exists to protect, measured by the
                // very `frameMs` column added to detect it.
                //
                // The grace window is not politeness — it is the gap between NextCard closing one
                // recorder and StartCard opening the next, during which `Playing` is legitimately
                // false mid-suite. Anything shorter than a placement tick would despawn a drone
                // between its own replicates.
                // Pre-first-pilot-step. This window is legitimate — the drone exists but no pilot has
                // been given a fixed step yet — but it is BOUNDED, and that bound is load-bearing since
                // v0.98. It used to be an unconditional `continue`: a drone whose pilot never steps was
                // never despawnable, `_live.Count` never fell to 0, and the cost was one aircraft
                // circling for the rest of the session. `AdvanceBatch` waits on exactly that counter, so
                // the same stuck drone now stalls the WHOLE batch queue — a ten-fleet unattended night
                // silently flies one fleet and then sits there. No crash and no warning is the worst
                // shape that failure could have.
                //
                // Bounded rather than deleted: the normal path sets CardStarted on the very next fixed
                // step after the spawn, so any threshold above a frame or two is untouched by it, while
                // deleting the guard outright would race a slow spawn and despawn healthy drones — the
                // opposite failure and a worse one. StartGraceSec is deliberately 6x IdleDespawnSec.
                if (!d.CardStarted)
                {
                    if (Time.time - d.SpawnedAt < StartGraceSec) continue;
                    WTMouseAimPlugin.Log.LogWarning(
                        $"[drone] #{d.Id} never took a pilot step in {StartGraceSec:0}s — despawning so it "
                        + "cannot stall the fleet (and, with a batch queue set, the rest of the night).");
                    Despawn(d, "no pilot step");
                    continue;
                }

                bool playing = false;
                try { playing = ScenarioPlayer.For(d.Aircraft).Playing; }
                catch { /* fail-soft: a throwing lookup reads as "not playing" and the grace timer runs */ }

                if (playing) { d.IdleSince = -1f; continue; }
                if (d.IdleSince < 0f) { d.IdleSince = Time.time; continue; }
                if (Time.time - d.IdleSince < IdleDespawnSec) continue;
                Despawn(d, "card finished");
            }
        }

        // =========================================================================================
        // RESPAWNING A LANE THAT LOST ITS AIRCRAFT (v1.0.2)
        //
        // v0.99.1 made an abort end the REPLICATE, but only where the airframe survives (the altitude
        // floor). Where it does not — a part fell off, the pilot was killed, the game removed the
        // aircraft — the lane still ends, because there was nothing left to fly the rest of the queue.
        // R41 lost 6 captures exactly that way (5 Darkreach + 1 EW1, ledger #51).
        //
        // The lost DATA is the smaller half: replicates are armed ABBA and indexed by the lane's own
        // position in its own queue, so a lane that dies at replicate 3 of 9 leaves its OWN sequence
        // truncated and unbalanced, and nothing warns — `SetUpArmSchedule` prints the schedule the lane
        // intended to fly. See ScenarioPlayer's LANE-CONTINUITY note for the full argument.
        //
        // TWO CALLERS, ONE RULE, and both call it BEFORE `ForgetState`: that is what tears the card
        // state down, and the card state is the only record of what the lane still owed.
        // ==========================================================================================
        // LANES OWED A REPLACEMENT. The DEAD drone is the ticket — its Slot/ResumeAt/Respawns are
        // exactly the lane identity a replacement needs, so there is no second type for three ints and
        // no way for a ticket to name the wrong lane. Its `Aircraft` is already gone and is never read.
        private static readonly List<Drone> _relaunch = new List<Drone>();

        // The despawn key is an ABORT, not a mishap. Without this, DespawnAll's teardown loop would
        // route every live lane through LaneLost and queue a full fleet's worth of respawns for the
        // panic key to be followed by — the same surprise the pending-launch cancel exists to prevent.
        private static bool _cancelling;

        private static void LaneLost(Drone d, string reason)
        {
            if (d == null || _cancelling || !Cfg.DroneEnabled.Value) return;
            // YOU CANNOT RESPAWN A HUMAN. Unreachable by construction — an aircraft only enters
            // `_byAircraftId` through `Spawn`, which destroys anything reporting a Player — but the
            // whole crewed/uncrewed separation rests on that one assert, and this is the one place that
            // would otherwise put NEW metal under a card run. Restated rather than assumed.
            if (d.Aircraft != null && d.Aircraft.Player != null)
            {
                WTMouseAimPlugin.Log.LogWarning(
                    $"[drone] #{d.Id} reports a Player — REFUSING to respawn its lane. A crewed card run "
                    + "is the operator's own aircraft and the harness never replaces it.");
                return;
            }

            int owed   = ScenarioPlayer.OwedBy(d.AircraftId);            // -1 = the lane finished its queue
            int resume = ScenarioPlayer.RespawnAt(owed, d.Respawns);     // -1 = that, or the cap said no
            if (resume < 0)
            {
                // THE CAP, SAID OUT LOUD. A lane that cannot stay airborne must not burn the batch:
                // R41's UtilityHelo1 sank on 16 of 16 replicates, and an uncapped rule would have
                // relaunched it sixteen times for nothing. This is the line an unattended batch has to
                // be able to find the next morning, so it is a warning and it names the shortfall.
                if (owed >= 0)
                    WTMouseAimPlugin.Log.LogWarning(
                        $"[drone] LANE {d.Slot} IS OUT — #{d.Id} ('{AirframeForLane(d.Slot)}') was lost "
                        + $"({reason}) still owing queue index {owed} onwards, and "
                        + $"this lane has already used its {ScenarioPlayer.MaxLaneRespawns} respawn(s). "
                        + "Not respawning it again — the remaining replicates will NOT fly and this lane's "
                        + "A/B is short. An airframe that dies this often is a card problem, not bad luck.");
                return;
            }

            d.ResumeAt = resume;
            d.Respawns++;
            _relaunch.Add(d);
            WTMouseAimPlugin.Log.LogWarning(
                $"[drone] lane {d.Slot} lost #{d.Id} ({reason}) — RESPAWNING it (respawn {d.Respawns} of "
                + $"{ScenarioPlayer.MaxLaneRespawns}) to resume at queue index {resume}. The replicate that "
                + "died is still an abort and its capture still says so; the rest of the lane's queue flies "
                + "on fresh metal, all of it SCORED except the resumed replicate itself — that one captures "
                + "the new aircraft's anchor, so it is a warm-up on neither arm (ledger X27). The suite-start "
                + "line names the schedule it will actually fly.");
        }

        // Drained once per fixed step, ahead of everything else — see FixedTick. LaunchLane, not a
        // second spawn path: the lane comes back on its own azimuth, its own deck, its own airframe and
        // its own entry speed, which is the whole reason its capture is comparable with the ones the
        // lost aircraft already wrote.
        private static void RelaunchOwedLanes()
        {
            for (int i = 0; i < _relaunch.Count; i++)
            {
                var d = _relaunch[i];
                LaunchLane(d.Slot, d.ResumeAt, d.Respawns);
            }
            _relaunch.Clear();
        }

        // EVERY per-aircraft subsystem the mod keeps, dropped in one place. Called from BOTH removal
        // paths (deliberate despawn and the prune of a drone the game took from us) and keyed by the
        // CACHED id for the same reason the dictionary is: the aircraft may already be destroyed.
        // One function, not three call sites duplicated twice — the next per-aircraft registry gets
        // added here and cannot be forgotten on one of the two paths (which is how a StreamWriter
        // survives its aircraft and a capture ends with no '# stop' line, reading as a clean run).
        // The card goes first: aborting it is what closes the recorder cleanly with a reason.
        private static void ForgetState(int aircraftId)
        {
            ScenarioPlayer.Forget(aircraftId);      // v0.86: card playback state
            ManeuverRecorder.Forget(aircraftId);    // v0.86: closes an open capture
            ChaseController.Forget(aircraftId);     // v0.82: integrators / filters / probes
            // v0.94: the A/B arm assignment, which deliberately SURVIVES Forget (the per-replicate
            // reset drops the controller every run and must not un-sweep the experiment), so despawn
            // is one of only two places that clears it — the other being the suite's own Finish.
            // Without this line a recycled instance id would inherit a dead batch's arm.
            ChaseController.SetArm(aircraftId, null, false);
        }

        // =========================================================================================
        // SPAWN / DESPAWN
        // =========================================================================================
        // Spawn ONE uncrewed aircraft. Returns null on any failure, having spawned nothing — a
        // half-spawned drone (registered but unflyable, or flying but unregistered) is worse than
        // none, so every failure path either happens before the Instantiate or destroys what it made.
        //
        // The call shape is copied from the encyclopedia browser's throwaway spawn (the game's own
        // "an aircraft nobody owns" call): player=null, loadout=null, livery=default, hangar=null,
        // HQ=null, skill=0, bravery=0. We differ in exactly two places, both deliberate:
        //   * fuelLevel 1.0, not 0 — a museum exhibit does not need to fly and this does. Full tank
        //     also pins mass the same way ScenarioEntryFuel does for a crewed card.
        //   * a unique name per drone, so `UnitRegistry.RegisterCustomID` does not log "2 different
        //     units had the same name".
        //
        // HQ = null IS THE AI SWITCH. `Pilot_OnInitialize` calls `SetStartingAiState()` for a
        // playerless aircraft on the server, and that method's first act is:
        //     if (aircraft.NetworkHQ == null) { SwitchState(parkedState); return; }
        // so with no HQ the AI states are never even constructed — there is no combat brain to fight
        // us for the stick. `PilotParkedState.FixedUpdateState` is empty, so the parked state costs
        // nothing; its `EnterState` sets throttle=0/brake=1 but ONLY below 1 m radar altitude, which
        // is why this spawns airborne. The explicit SwitchState(null) below is belt and braces.
        //
        // NOT the player-facing chain (`CmdRequestSpawnAircraft` / `Airbase.TrySpawnAircraft` /
        // `Hangar.*`): that is a rate-limited [ServerRpc] needing a real Player and a free hangar.
        // The default loadout with the cargo bay filled: the heaviest vehicle that still fits the weight, again and again. The game itself leaves out what does
        // not fit the floor (UnitCargo.TryAddUnit), so read the weight really flown from the capture (sidecar massKg).
        private static NuclearOption.SavedMission.Loadout Laden(GameObject prefab, float share)
        {
            var ac = prefab.GetComponent<Aircraft>(); var sets = ac.weaponManager.hardpointSets; var usual = ac.definition.aircraftParameters.DefaultPlayerLoadout.mounts;
            var mounts = new List<NuclearOption.SavedMission.Loadout.Mount>(); bool any = false;
            for (int i = 0; i < sets.Length; i++)
            {
                var bay = sets[i].weaponOptions.Find(o => o != null && o.Cargo);
                if (bay == null || any) { mounts.Add(bay == null && i < usual.Count ? usual[i].Clone() : NuclearOption.SavedMission.Loadout.Mount.Empty); continue; }
                any = true;   // one bay only: a second one can shut out the first
                float left = share * sets[i].massLimit; var names = new List<string>();
                foreach (var v in Encyclopedia.i.vehicles.OrderByDescending(v => v.mass))
                    while (v.mass > 100f && v.mass <= left && names.Count < 64) { names.Add(v.jsonKey); left -= v.mass; }
                mounts.Add(new NuclearOption.SavedMission.Loadout.Mount(bay, new NuclearOption.SavedMission.CargoLoad(names)));
                WTMouseAimPlugin.Log.LogInfo(WTMouseAimPlugin.Inv($"[drone] laden: {ac.definition.jsonKey} bay {i} '{bay.jsonKey}' limit {sets[i].massLimit:0} kg, asked for {names.Count}: {string.Join(" ", names)}"));
            }
            return any ? new NuclearOption.SavedMission.Loadout(mounts) : null;
        }

        public static Drone Spawn(string jsonKey, Vector3 worldPos, Quaternion rot, Vector3 velocity)
        {
            if (!Cfg.DroneEnabled.Value)
            {
                WTMouseAimPlugin.Log.LogWarning("[drone] refused: Drone/DroneEnabled is off (F1 > Drone).");
                return null;
            }

            GameObject go = null;
            Aircraft ac = null;
            try
            {
                var sp = NetworkSceneSingleton<Spawner>.i;
                if (sp == null)
                {
                    WTMouseAimPlugin.Log.LogWarning("[drone] refused: no Spawner in the scene (not in a mission?).");
                    return null;
                }
                // THE SERVER GATE, asked of the exact object that will enforce it. `SpawnAircraft`
                // carries no [Server] attribute, so nothing stops the call — but its last act is
                // `ServerObjectManager.Spawn`, which needs an active server. Asking the Spawner's own
                // NetworkBehaviour is the same question ServerObjectManager will ask, so a clean
                // refusal here can never disagree with reality.
                if (!sp.IsServer)
                {
                    WTMouseAimPlugin.Log.LogWarning(
                        "[drone] refused: no active server. The harness works in single player and while "
                        + "HOSTING (single player is a host), but never as a multiplayer client.");
                    return null;
                }
                if (Encyclopedia.i == null)
                {
                    WTMouseAimPlugin.Log.LogWarning("[drone] refused: the Encyclopedia has not loaded yet.");
                    return null;
                }
                // TryGetPrefab already writes its own Debug.LogError naming the missing key, so this
                // only has to say which knob to fix.
                if (!Encyclopedia.i.TryGetPrefab(jsonKey, out var prefab) || prefab == null)
                {
                    WTMouseAimPlugin.Log.LogWarning(
                        $"[drone] refused: no aircraft prefab for jsonKey '{jsonKey}' — check Drone/DroneAirframe.");
                    return null;
                }

                int id = _nextId++;
                ac = sp.SpawnAircraft(null, prefab, _plan.Cargo > 0f ? Laden(prefab, _plan.Cargo) : null, 1f, default(LiveryKey), worldPos.ToGlobalPosition(),
                                      rot, velocity, null, null, "wtm-drone-" + id, 0f, 0f);
                if (ac == null)
                {
                    WTMouseAimPlugin.Log.LogWarning("[drone] refused: SpawnAircraft returned nothing.");
                    return null;
                }
                go = ac.gameObject;

                // THE ONE CHECK THAT MUST NEVER BE SKIPPED. The postfix writes ControlInputs for
                // anything in the dictionary, so a player aircraft finding its way in there would
                // have the harness flying the human. A drone is spawned with player=null by
                // construction; verify it rather than trust it, and destroy it if the answer surprises
                // us. `Aircraft.Player` is the same property `CheckIfLocalSim` reads, so it is the
                // game's own definition of "someone is sitting in this", not our approximation of it.
                if (ac.Player != null)
                {
                    WTMouseAimPlugin.Log.LogError("[drone] spawned aircraft reports a Player — refusing to register it and destroying it.");
                    Object.Destroy(go);
                    return null;
                }

                // Belt and braces on top of the HQ=null path above: no pilot state at all. The call
                // site is null-safe (`currentState?.FixedUpdateState(this)`), so this is a legal
                // state, not a hack.
                try
                {
                    if (ac.pilots != null && ac.pilots.Length > 0 && ac.pilots[0] != null)
                        ac.pilots[0].SwitchState(null);
                }
                catch (System.Exception e)
                {
                    WTMouseAimPlugin.Log.LogWarning($"[drone] could not clear the pilot state ({e.GetType().Name}) — the parked state stays, which is harmless.");
                }

                var d = new Drone(id, ac);
                _live.Add(d);
                _byAircraftId[d.AircraftId] = d;
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] #{id} '{jsonKey}' spawned at ({worldPos.x:0}, {worldPos.y:0}, {worldPos.z:0}) local / "
                    + $"{d.HoldAlt:0} m MSL, {velocity.magnitude:0} m/s, hdg {rot.eulerAngles.y:0}deg, "
                    // Crew count is the airframe property that broke R26: every seat fires the pilot
                    // postfix, so a two-seater double-stepped the card clock AND the control law until
                    // the guard in OnPilotStep. It is prefab data with no code-side definition (there
                    // is no `crew` anywhere in the decompile), so the log line is the only place an
                    // operator can learn that `trainer` has two seats and `Fighter1` has one.
                    + $"{(ac.pilots != null ? ac.pilots.Length : 0)} crew. {_live.Count} live.");
                return d;
            }
            catch (System.Exception e)
            {
                // The probe contract: never throw into the game loop, and never leave a half-spawn
                // flying around unowned. Anything already instantiated is destroyed outright (not via
                // DisableUnit — it was never registered with us and may not be fully initialised).
                WTMouseAimPlugin.Log.LogWarning($"[drone] spawn failed ({e.GetType().Name}: {e.Message}) — nothing was left behind.");
                try { if (go != null) Object.Destroy(go); } catch { /* nothing else to try */ }
                return null;
            }
        }

        // Idempotent: a drone already gone, already removed, or null is a no-op.
        //
        // The removal path is the game's own (`RemoveUnitOutcome.RemoveUnit`): DisableUnit, then a
        // deferred Destroy 2 s later so the network layer and the wreck logic see the disable first.
        // `Unit.OnDestroy` unregisters from `UnitRegistry` and the spatial grid by itself.
        //
        // Two things to know rather than fix:
        //   * `Aircraft.ServerDisableUnit` calls `ReportKilled()` unless the aircraft is landed at a
        //     friendly airbase, so despawning posts a kill message to the HUD. Cosmetic.
        //   * `UnitRegistry.persistentUnitLookup` is NEVER pruned by the game, so every spawn leaks
        //     one dictionary entry for the life of the mission. A few hundred entries is nothing;
        //     do NOT reach into that dictionary to "fix" it — the game reads it from several places.
        public static void Despawn(Drone d, string reason = "requested")
        {
            if (d == null) return;
            _live.Remove(d);
            _byAircraftId.Remove(d.AircraftId);
            // BEFORE ForgetState, which aborts the card and drops the queue — and the queue is the only
            // record of what this lane still owed. A lane that finished its queue owes nothing and this
            // is a no-op, which is why the ordinary "card finished" despawn is unaffected.
            LaneLost(d, reason);
            ForgetState(d.AircraftId);
            var ac = d.Aircraft;
            if (ac == null) return;
            try
            {
                ac.DisableUnit();
                Object.Destroy(ac.gameObject, 2f);
                WTMouseAimPlugin.Log.LogInfo($"[drone] #{d.Id} despawned ({reason}). {_live.Count} live.");
            }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[drone] #{d.Id} despawn failed ({e.GetType().Name}: {e.Message}) — dropped from the registry anyway.");
            }
        }

        // Idempotent, and it also cancels a launch still in progress — otherwise the panic key would
        // clear the sky and then watch the stagger refill it. Same reasoning one level up: it drops
        // the whole batch queue, because the panic key is an ABORT and a queue that resumed three
        // seconds later would be the identical surprise the pending-cancel above exists to prevent.
        public static void DespawnAll()
        {
            if (_batch.Length > 1 && _batchIdx + 1 < _batch.Length)
                WTMouseAimPlugin.Log.LogInfo(
                    $"[drone] cancelling the batch queue at entry {_batchIdx + 1}/{_batch.Length} "
                    + $"({_batch.Length - _batchIdx - 1} fleet(s) never flown).");
            _batch = new string[0];
            if (_pending > 0)
            {
                WTMouseAimPlugin.Log.LogInfo($"[drone] cancelling {_pending} pending launch(es).");
                _pending = 0;
            }
            // THE PANIC KEY IS AN ABORT, NOT A MISHAP (v1.0.2). Without this every lane torn down below
            // would route through LaneLost still owing replicates, and the key that clears the sky would
            // be followed one fixed step later by a fleet respawning itself — the same surprise the
            // pending-launch cancel above exists to prevent. Cleared in a finally so a throwing Despawn
            // cannot leave the harness permanently unable to respawn anything.
            _cancelling = true;
            try { for (int i = _live.Count - 1; i >= 0; i--) Despawn(_live[i]); }
            finally { _cancelling = false; _relaunch.Clear(); }
            // AFTER the despawn loop, and that order is the whole reason it is not one line higher.
            // Restoring writes a ConfigEntry, which fires SettingChanged, which stamps a '# cfg' line
            // into every capture still OPEN — and until the loop above has run, every live drone still
            // has one. `Despawn` -> `ForgetState` closes them, so by here the sky and the writer set are
            // both empty, which is the same window ArmBatchEntry argues from. `_batch` is already
            // cleared above; EndBatch clearing it again is why it has to be idempotent.
            EndBatch();
        }

        // =========================================================================================
        // THE PER-DRONE WRITE. Called from the postfix, once per fixed step per pilot.
        // =========================================================================================
        internal static void OnPilotStep(Pilot p)
        {
            if (_byAircraftId.Count == 0 || p == null) return;
            var ac = p.aircraft;
            if (ac == null) return;
            if (!_byAircraftId.TryGetValue(ac.GetInstanceID(), out var d)) return;   // every other aircraft, including the player's

            // A DRONE WHOSE PILOT DIED IS NOT A TEST ARTICLE ANY MORE, AND `PruneDead` CANNOT SEE IT.
            // Its predicate is `Aircraft == null || Aircraft.disabled`, and the game never
            // self-disables an Aircraft on damage: `Unit.disabled` is written only by
            // ServerDisableUnit / ReturnToInventory / OnDestroy, and `WaitRemoveAircraft` is fired
            // FROM the disabled hook — so a shot-down drone keeps a live GameObject with
            // `disabled == false` indefinitely. That is why one stayed registered until the mission
            // quit in R25. Catch it HERE, the one place holding the `Pilot` the damage lands on.
            // (An airframe destroyed without killing the pilot is covered too, one layer out: the
            // card's own altitude floor aborts it on the way down, and the idle rule then despawns.)
            // The dead/ejected check was an early-return before v0.90 — it must stay ahead of every
            // write below, since the original method early-returns on both and only the postfix runs.
            if (p.dead || p.ejected || ac.disabled)
            {
                Despawn(d, p.ejected ? "pilot ejected" : p.dead ? "pilot killed" : "disabled by the game");
                return;
            }

            // ONCE PER AIRCRAFT PER FIXED STEP — NOT once per PILOT. `Aircraft.pilots` is an ARRAY
            // (Aircraft`Aircraft.pilots` in the 0.34.1 decompile), every `Pilot` registers itself with `JobManager`
            // in its own Awake (Pilot`Pilot.Awake`), and `JobManager.PilotAeroInputs` walks that flat list
            // calling `Pilot_OnAeroInputsApplied` on each one (`NuclearOption.Jobs.JobManager.PilotAeroInputs`). So a TWO-SEAT airframe runs
            // this postfix TWICE per fixed step, and everything below it twice with it.
            //
            // Measured in R26, and it is not a cosmetic doubling: `trainer` and `FastBomber1` (two
            // seats) flew a 6 s segment in 2.97 s and a 30 s segment in 14.95 s, against 5.97/29.95
            // for the single-seat `Fighter1`/`Multirole1` — a 2x-rate stimulus. Worse, the control law
            // was double-stepped inside one physics step: integrators and rate filters advanced twice
            // per dt, and every finite difference taken against a cached previous attitude (rollRate =
            // (t.up - _prevUp)/dt) read ZERO on the second call, because nothing had moved. The two
            // airframes' captures are not comparable to the other two and were not measuring the law.
            //
            // The stamp, not the game's own `aircraft.pilots[0] == p` identity idiom (`Pilot.Awake`, `Pilot.Pilot_OnInitialize`):
            // a pilot that dies returns PartResult.Remove and is dropped from JobManager's list
            // (`NuclearOption.Jobs.JobManager.PilotAeroInputs`), so keying on pilot 0 would silently stop ticking a drone whose front-seater
            // was killed — and it would never reach the despawn above either, since that check sits on
            // the INVOKING pilot. The stamp keeps flying on whichever crew member is still alive, and
            // leaving the death check upstream of it means ANY seat's death still despawns.
            if (d.LastStep == Time.fixedTime) return;
            d.LastStep = Time.fixedTime;

            // NO 0.35 PHYSICS LOD (diagnostic, R46). The game spawns an uncrewed aircraft MERGED
            // (simplePhysics) and its timer flips it complex within 15 km of the camera / simple past
            // 22 km, under 2 g (Aircraft.CheckRadarAlt). 0.34.1 kept every local aircraft complex.
            // Log every flip so a capture can be matched to the physics it actually flew.
            int pm = ac.simplePhysics ? 1 : 0;
            if (pm != d.PhysMode)
            {
                if (d.PhysMode >= 0 || pm == 1)
                    WTMouseAimPlugin.Log.LogInfo($"[drone] #{d.Id} '{ac.definition?.name}' physics -> {(pm == 1 ? "SIMPLE" : "complex")} "
                        + $"at t={Time.time:0.0}, {CamDistM(ac):0} m from the camera.");
                d.PhysMode = pm;
            }

            try
            {
                var sp = ScenarioPlayer.For(ac);

                // START THE CARD ON THIS DRONE'S FIRST PILOT STEP (v0.87), not at Spawn. By the time
                // the game gives an aircraft its own fixed step it is fully constructed, and the card's
                // first act is a PLACEMENT that rigid-moves every part rigidbody
                // (ScenarioPlayer.PlaceOnCondition) — not a thing to do to a half-built assembly.
                // Per drone, at ITS OWN spawn instant, which is what preserves the launch stagger: one
                // key that started N cards together would put every replicate on the same segment
                // boundary, precisely what the stagger exists to prevent.
                // StartSuite is the same body the player's run key calls (no second copy to drift), and
                // it refuses with its own [card] log line when no card is enabled for this airframe
                // class — the drone then just level-holds, which is the phase-1 behaviour.
                // ponytail: fire-and-forget, one attempt. A drone whose suite finishes despawns itself
                // `IdleDespawnSec` later — see PruneDead, which owns that clock because it is the one
                // thing that runs every fixed step regardless of which `Fly` delegate is installed.
                // v1.0.2: `ResumeAt`/`Respawns` are 0 for a fresh lane, so this is the same call it
                // always was; on a REPLACEMENT they carry the lane's queue position forward, which is
                // what makes the respawned aircraft finish the lane's sequence rather than restart it.
                if (!d.CardStarted)
                {
                    d.CardStarted = true;
                    sp.StartSuite(ac, d.ResumeAt, d.Respawns);
                }

                // TEST-CARD DEMAND (v0.86) — THIS drone's card, ticked HERE so it gets the same
                // zero-tick property the player's card gets from the seam prefix: the demand for this
                // fixed step is written immediately before Fly reads it, inside the same
                // Pilot_OnAeroInputsApplied invocation. A card ticked from FixedUpdate instead would
                // sit on an unspecified side of JobManager.FixedUpdateEarly's ScheduleJobs, i.e. a
                // frame-rate-dependent zero-order hold between the stimulus and the response — which
                // is exactly the coupling the harness exists to remove. No-op (a dict probe and a
                // null check) when this drone is not flying a card.
                sp.Tick(ac);
                var fly = d.Fly;
                if (fly == null || !fly(d)) return;     // the controller declined to command this tick

                // THROTTLE/BRAKE, exactly as the player's seam postfix does it immediately after
                // Apply (v0.87). A card owns the throttle; without this a drone would fly the whole
                // card at whatever ControlInputs.throttle happened to hold — and 0 is the game's
                // airbrake trigger (Airbrake.Update), which is how R18 read a bad throttle as a
                // control-law energy failure. No-op when this drone is not flying a card.
                // ...and when the card DECLINES it — a declared-hover card, where a pinned throttle
                // would be a commanded climb rather than an entry condition — the harness holds the
                // altitude itself on rotorcraft lanes. Without this the axis simply kept the
                // level-hold's last write, which is one fixed collective for every airframe and is
                // why two of three rotorcraft never hovered in R41. No-op for fixed-wing and for every
                // card that owns its throttle; see HoldCollective.
                if (!sp.OwnInputs(ac)) HoldCollective(d, sp);

                // FBW IS NOT AUTOMATIC. `Aircraft.FilterInputs()` — which runs the
                // RelaxedStabilityController and then ControlsFilter/FlyByWire — is called ONLY from
                // pilot states, and this aircraft has none. Raw ControlInputs would therefore reach
                // the control surfaces unfiltered, which is a DIFFERENT plant from the one the mod's
                // law was tuned against (the FBW reads pitch/yaw as a commanded angular RATE). Call
                // it ourselves, here, immediately after the write and before the next tick's aero job.
                ac.FilterInputs();
            }
            catch (System.Exception e)
            {
                // A throwing controller must not take the game's pilot loop with it. Cut this drone
                // loose rather than repeat the exception 50 times a second.
                WTMouseAimPlugin.Log.LogWarning($"[drone] #{d.Id} controller threw ({e.GetType().Name}: {e.Message}) — despawning it.");
                Despawn(d);
            }
        }

        // =========================================================================================
        // THE BUILT-IN LEVEL-HOLD — DELIBERATELY TRIVIAL, AND NOT THE MOD'S CONTROL LAW.
        //
        // This is a two-gain cascade that holds wings level at the spawn altitude. It shares nothing
        // with `ChaseController` — no probes, no schedules, no achievability cap, no AoA envelope —
        // and it must never be mistaken for it or compared against it. Its ONLY job is to answer
        // "did the inputs land, and is the physics real?" with an aircraft that visibly holds
        // altitude instead of falling out of the sky.
        //
        // ponytail: pure P on both axes, no rate damping of our own, no speed hold. The game's FBW
        // already provides rate damping (that is why FilterInputs is called above). v0.87 keeps it
        // for the ONE job it still has — an idle drone with no card has no demand to chase, and an
        // aircraft nobody is flying falls into the sea. Never tune it, and never compare a level-hold
        // capture against a card capture: they are not the same controller.
        // =========================================================================================
        // `internal` so Drone can seed its collective integrator from it — the harness's one neutral
        // throttle, named once.
        internal const float HoldThrottle = 0.6f;  // fixed position, not a speed hold — one loop, not two
        private const float PitchPerVs   = 0.03f;  // stick per m/s of climb-rate error
        private const float RollGain     = 2.0f;   // stick per unit of t.right.y
        // VsPerAltErr / VsMax — the OUTER half of the cascade — live in the COLLECTIVE-HOLD region
        // below, because both loops share them and that region is what test-collective-hold.py compiles.

        // -----------------------------------------------------------------------------------------
        // THE COLLECTIVE — the harness owns the throttle on a rotorcraft HOVER card.
        //
        // WHY IT HAS TO EXIST. `ScenarioPlayer.OwnInputs` deliberately DECLINES the throttle when the
        // card declares a zero entry speed (its `declared-zero-ok:` note), and that is right: on a
        // rotorcraft the throttle IS the collective, so pinning one number at a hover commands a climb
        // or a descent rather than an entry condition. But declining left the axis at whatever the
        // level-hold last wrote — `HoldThrottle`, 0.60 — and one fixed collective is not a hover for
        // more than one airframe. R41 measured the three-way split at exactly that value: `QuadVTOL1`
        // and `AttackHelo1` CLIMBED at +2.2…+5.7 m/s while `UtilityHelo1` SANK at −25, lost 1.9 km in
        // 78 s and aborted 16 of 16 replicates on the 500 m floor, leaving the whole `rotor-hover`
        // verdict resting on the one airframe that happened to hover (debugtests/R41-rotor.md §5a,
        // §6.2). A card cannot fix it — the throttle pin is read after that early return.
        //
        // WHY IT IS A PI AND NOT A P. The collective that holds a given rotorcraft level is a different
        // number for every airframe, and the ONE-LAW rule forbids writing those numbers down. So the
        // loop MEASURES it instead: `Drone.Collective` is an integrator whose steady state IS this
        // airframe's hover collective, learned from live vertical speed and re-learned as fuel burns
        // off. Nothing here keys off a jsonKey, a mass or a rotor count. A P-only loop structurally
        // cannot do this — it holds altitude only where its fixed trim happens to BE the hover value,
        // and everywhere else it droops by (hoverTrim − trim)/(CollP · VsPerAltErr), i.e. ~250 m for a
        // 0.25 trim error: most of the way back to the floor that started this.
        //
        // WHAT GATES IT, and why the gate is the CARD rather than `_heliBlend` (see HoldCollective).
        // -----------------------------------------------------------------------------------------
        // The gains. SHARED constants, not per-airframe ones — the standing rule bans per-PLANE
        // constants, not shared ones (ScenarioPlayer.EntryThrottle argues the same for its 0.7), and
        // the airframe-specific quantity here is the integrator's steady state, which is measured.
        //
        // Sized off the cascade rather than tuned on a plane. CollP sets the INNER climb-rate loop's
        // time constant, 1/(K·CollP) for the airframe's throttle→vertical-accel gain K — a few seconds
        // across any plausible K. VsPerAltErr sets the OUTER altitude loop's, 20 s, so the two are
        // separated by the usual 4:1. CollI is slower again than the inner loop, which is what stops
        // the trim walk chasing it into a phugoid: the P term arrests the sink, the I term only has to
        // remove the residual droop.
        //
        // ponytail: three consts, no Cfg binds. They are harness-internal and their siblings above are
        // consts too. If a flight shows the trim converging too slowly, CollI is the one to raise —
        // the `thr` and `alt` columns of any rotor capture are already the evidence for it.
        // --- COLLECTIVE-HOLD BEGIN ---
        private const float VsPerAltErr = 0.05f;   // m/s of commanded climb per metre of altitude error
        private const float VsMax       = 25f;     // m/s cap on that command
        private const float CollP       = 0.02f;   // throttle per m/s of climb-rate error (the damping)
        private const float CollI       = 0.002f;  // throttle per m/s per second (the trim it learns)
        private const float MinColl     = 0.05f;   // never write exact 0 — that is the game's airbrake trigger

        // One PI step on the throttle axis. Plain numbers and Mathf only, because
        // debugtests/test-collective-hold.py compiles this region VERBATIM and runs a case table over
        // it — the sign of a collective loop is not a thing to establish by flying it.
        //
        // `trim` is the learned hover collective, carried across ticks by the caller. Clamping it (and
        // not just the return) is the anti-windup: an underpowered airframe pinned at 1.0 stops
        // integrating instead of banking authority it will have to unwind on the way back down.
        internal static float CollectiveStep(ref float trim, float altErr, float velY, float dt)
        {
            // altErr > 0 = BELOW target = climb. velY is the achieved climb rate, so vsErr > 0 means
            // "not climbing as fast as asked" and more collective is the answer on both terms.
            float vsWant = Mathf.Clamp(altErr * VsPerAltErr, -VsMax, VsMax);
            float vsErr  = vsWant - velY;
            trim = Mathf.Clamp(trim + CollI * vsErr * dt, MinColl, 1f);
            return Mathf.Clamp(trim + CollP * vsErr, MinColl, 1f);
        }
        // --- COLLECTIVE-HOLD END ---

        // Called from OnPilotStep when — and only when — the card DECLINED the throttle. Three gates,
        // all necessary:
        //   1. a card is running. With no card the level-hold above already owns the axis.
        //   2. the card did not take the throttle itself. That is the caller's `!OwnInputs(ac)`, and it
        //      is what confines this to DECLARED-HOVER cards: any card with a forward entry speed —
        //      `rotor-transition` included — keeps its pinned throttle and is byte-identical.
        //   3. the airframe is collective-classed (`ChaseController._collective`, the same latch the
        //      hover blend keys off). Fixed-wing lanes never reach the write.
        // Gating on the LIVE `_heliBlend` instead was considered and rejected: it falls as forward
        // speed builds, and a forward-speed runaway is exactly the failure R41 §2 measured — the hold
        // would cut out precisely when the aircraft is diverging. A card's declared hover does not move.
        //
        // Crewed flight is unreachable from here by construction: the only caller is the drone seam.
        internal static void HoldCollective(Drone d, ScenarioPlayer sp)
        {
            if (sp == null || !sp.Playing) return;
            var ac = d.Aircraft;
            var rb = ac != null ? ac.rb : null;
            var ci = ac != null ? ac.GetInputs() : null;
            if (rb == null || ci == null) return;
            if (!ChaseController.For(ac)._collective) return;

            // The altitude the card's placement WROTE, else this drone's spawn altitude — the same
            // reference its level-hold flies. Fail-soft in the same direction as everything else here:
            // a card that never placed holds where the drone was put, rather than not holding at all.
            float tgt = sp.CardAltM;
            if (float.IsNaN(tgt)) tgt = d.HoldAlt;

            ci.throttle = CollectiveStep(ref d.Collective, tgt - ac.GlobalPosition().y,
                                         rb.velocity.y, Time.fixedDeltaTime);
            ci.brake    = 0f;
        }

        internal static bool LevelHold(Drone d)
        {
            var ac = d.Aircraft;
            var rb = ac != null ? ac.rb : null;
            var ci = ac != null ? ac.GetInputs() : null;
            if (rb == null || ci == null) return false;
            var t = ac.transform;

            // ROLL. Sign table (CLAUDE.md): `t.right.y` < 0 = right wing DOWN, positive `ci.roll` =
            // roll right. Right wing UP is a left bank, corrected by rolling right — so the error
            // feeds through with a plus sign and there is no case analysis to get backwards.
            ci.roll = Mathf.Clamp(RollGain * t.right.y, -1f, 1f);

            // PITCH. Altitude error -> commanded climb rate -> stick. Nose-up is NEGATIVE ci.pitch.
            float vsWant = Mathf.Clamp((d.HoldAlt - ac.GlobalPosition().y) * VsPerAltErr, -VsMax, VsMax);
            ci.pitch = Mathf.Clamp(-PitchPerVs * (vsWant - rb.velocity.y), -1f, 1f);

            ci.yaw      = 0f;
            ci.throttle = HoldThrottle;   // exact 0 is the game's airbrake trigger (Airbrake.Update), so never write it
            ci.brake    = 0f;
            return true;
        }

        // =========================================================================================
        // THE MOD'S CONTROL LAW, ON A DRONE (v0.87 — phase 2, and the whole point of the harness).
        //
        // A drone flying a card chases ITS OWN demand through ChaseController.Apply: the same law,
        // the same pipeline, the same one-controller-per-aircraft instance the human flies. That is
        // what makes a drone capture comparable to a crewed one — the alternative (a second
        // controller for uncrewed aircraft) would be measuring something nobody flies.
        //
        // NO CARD, NO CHASE. A drone with no card running has nothing to chase, so it keeps the
        // level-hold above and stays airborne. Deliberately not "hold the last demand": a finished
        // card's final direction is a stale stimulus, and chasing it would fill the log with
        // anomalies about a manoeuvre nobody asked for.
        // =========================================================================================
        internal static bool ChaseCard(Drone d)
        {
            var ac = d.Aircraft;
            if (ac == null) return false;
            var sp = ScenarioPlayer.For(ac);
            if (!sp.Playing) return LevelHold(d);

            // A CARD WITH NO DEMAND. Every path that starts a card writes one before Fly reads it
            // (the placement writes the level forward, an unforced card writes its first segment), so
            // this should be unreachable — which is exactly why it is checked rather than assumed:
            // Vector3.zero does not throw, it reads as "off = 0, already on target" and would fly a
            // whole unattended run as a plausible-looking null result. Abort is self-limiting (the
            // card is gone, so this fires once) and puts the reason in the CSV's own '# stop' line.
            if (sp.AimDemand.sqrMagnitude < 1e-6f)
            {
                sp.Abort("no aim demand written — nothing to chase");
                WTMouseAimPlugin.Log.LogWarning($"[drone] #{d.Id} card is running but wrote no aim demand — aborted.");
                return LevelHold(d);
            }

            if (ChaseController.For(ac).FlyUncrewed(ac, sp.AimDemand)) return true;

            // The instructor declined this tick (Enabled / WriteControl off, a rotorcraft without
            // ControlRotorcraft, a detached cockpit). Every one of those is persistent, so falling
            // back to the level-hold and carrying on would fly the REST of the card with a different
            // controller and still write a capture that reads as a clean run. End it instead, with
            // the reason in the CSV's own '# stop' line, and say so once under [drone].
            sp.Abort("the instructor is not flying this aircraft (Enabled / WriteControl / ControlRotorcraft?)");
            WTMouseAimPlugin.Log.LogWarning(
                $"[drone] #{d.Id} the control law declined to engage — card aborted; level-hold from here.");
            return LevelHold(d);
        }
    }

    // ---------------------------------------------------------------------------------------------
    // One uncrewed aircraft under harness control. Deliberately a class and not a struct: the phase-2
    // controller will hang per-aircraft state off it (that is the other half of making the law
    // parallel-safe), and copying that around by value is exactly the bug that would be hardest to see.
    internal sealed class Drone
    {
        public readonly int      Id;            // stable, human-readable, matches the unit name "wtm-drone-N"
        public readonly Aircraft Aircraft;
        public readonly int      AircraftId;    // cached GetInstanceID(): the dictionary key must survive the aircraft being destroyed
        public readonly float    HoldAlt;       // MSL at spawn — what the built-in level-hold flies
        public readonly float    SpawnedAt;     // Time.time at construction — bounds the pre-first-step wait
        public int               PhysMode = -1; // last seen Aircraft.simplePhysics (1/0), -1 = not yet (NO 0.35 physics LOD)
        public float             NearM = -1f;   // metres to the nearest live drone, -1 = none (MeasureSeparation)

        // Has this drone been offered a test card? One attempt, on its first pilot step (see
        // OnPilotStep), so a suite that finishes — or was refused — is not restarted every tick.
        public bool CardStarted;

        // `Time.time` at which this drone was first seen with no card running, or -1 while it is
        // flying one. PruneDead's auto-despawn clock. Per drone and not a shared timer, because the
        // launch stagger means N drones finish at N different instants — which is the point.
        public float IdleSince = -1f;

        // THE LEARNED HOVER COLLECTIVE (see TestDrone.CollectiveStep). Per drone because it is a
        // property of the airframe in that lane — the whole point is that N lanes flying N different
        // rotorcraft each converge on their OWN number, which a shared static could not represent.
        // Seeded at the harness's neutral throttle, so the first tick of a hover card commands exactly
        // what the pre-v1.0.2 harness commanded for the whole card, and the loop walks off from there.
        // Not reset between replicates on purpose: the airframe does not change, so the trim learned on
        // replicate 1 is a free head start for replicate 2 — and a placement is a position write, not a
        // new aircraft.
        //
        // A RESPAWN *does* reset it, because a respawn IS a new Drone (v1.0.2). The lane re-learns the
        // same trim in a few seconds, and the transient lands on the resumed replicate — which is
        // already armed as a warm-up for an unrelated reason (ArmOfRun, ledger X27), so it is scored by
        // neither arm. Carrying the trim across the respawn was rejected: it would be per-lane state
        // outliving the aircraft it was measured on, for a saving the warm-up already covers.
        public float Collective = TestDrone.HoldThrottle;

        // `Time.fixedTime` of the last step this drone was actually flown. The de-duplicator for a
        // MULTI-CREW airframe, whose every seat fires the pilot postfix independently — see the long
        // note at the guard in TestDrone.OnPilotStep. Per drone because the seats of one aircraft are
        // what collide, and -1 rather than 0 so the very first fixed step of a session is not eaten.
        public float LastStep = -1f;

        // --- LANE IDENTITY (v1.0.2). What a replacement aircraft needs to BE this lane again; see
        // TestDrone.LaneLost. Written by LaunchLane immediately after the spawn (same fixed step,
        // before any pilot postfix can read them) rather than taken as ctor arguments, because Spawn
        // is the crewed/uncrewed gate and its shape is asserted by check-architecture.py.
        public int Slot;        // the ring slot this lane was laid out on — same azimuth, same airframe
        public int ResumeAt;    // queue index the suite starts at: 0 for a fresh lane, the lost aircraft's next replicate otherwise
        public int Respawns;    // how many times THIS LANE has been replaced; the cap counts the lane, not the aircraft

        // WHAT FLIES THIS DRONE. Return true if inputs were written (the caller then runs the game's
        // FBW over them), false to leave this tick alone. It lives HERE, per drone, rather than as one
        // static on TestDrone, because N drones need N independent controllers — a single shared
        // delegate would force every drone through one instance's state, which is the same
        // whole-file-of-statics problem the control law is being unwound from right now.
        //
        // v0.87 (phase 2): ChaseCard — the mod's real control law when this drone is flying a card,
        // and the trivial built-in level-hold when it is not.
        public System.Func<Drone, bool> Fly = TestDrone.ChaseCard;

        public Drone(int id, Aircraft ac)
        {
            Id         = id;
            Aircraft   = ac;
            AircraftId = ac.GetInstanceID();
            SpawnedAt  = Time.time;
            float alt  = 0f;
            try { alt = ac.GlobalPosition().y; } catch { /* fail-soft: 0 just means the hold flies to sea level */ }
            HoldAlt = alt;
        }
    }

    // ---------------------------------------------------------------------------------------------
    // THE DRONE SEAM. `Pilot.Pilot_OnAeroInputsApplied` is where the game gives every pilot its fixed
    // step, and it is the same seam the player path writes from (`PilotPlayerState.FixedUpdateState`
    // is called from inside it) — so a drone's inputs land at exactly the same point in the frame as
    // a human's, which is the only way a capture from one is comparable to a capture from the other.
    //
    // WHY NOT A MonoBehaviour FixedUpdate. `JobManager.FixedUpdateEarly` runs `ScheduleJobs()` — which
    // schedules the aero and control-surface jobs — BEFORE it calls `PilotAeroInputs()`. Writing from
    // an arbitrary FixedUpdate would land on an unspecified side of that boundary depending on Unity's
    // script execution order; writing from here is on the same side as the game's own pilots, always.
    //
    // The original early-returns on `aircraft.remoteSim` and returns Remove for a dead/ejected pilot.
    // A Harmony postfix runs regardless of either, so `OnPilotStep` re-checks both.
    [HarmonyPatch(typeof(Pilot), "Pilot_OnAeroInputsApplied")]
    internal static class TestDronePatch
    {
        private static void Postfix(Pilot __instance)
        {
            if (TestDrone.Idle) return;      // one int compare — the cost of this file with no drone alive
            TestDrone.OnPilotStep(__instance);
        }
    }

    // KEEP DRONES ON FULL PHYSICS (R54). NO 0.35's physics LOD (`Aircraft.CheckRadarAlt`) merges an
    // uncrewed aircraft into one simple body once it is >22 km from the camera, and the camera sits at
    // the ring centre (R47 `FreezeHost`). A long card carries a fast jet ~21 km in one 86 s replicate, so
    // its next re-placement moved a MERGED aircraft and the aircraft was gone: 58 of 58 lanes placed
    // past 22 km lost it, 0 of 109 under 21.1 km (`LAW-LEDGER.md` L19). That voided every `ob-dwell`
    // card on 8 of 10 lanes, and a simple-physics replicate would measure a different flight model even
    // where it survived. 0.34.1 kept every local aircraft complex; this restores exactly that, for
    // harness drones only: a request to go SIMPLE is skipped (`false` leaves the default UniTask, which
    // is already complete). Going complex is untouched, and so is every other aircraft. The spawn-time
    // merge does not come through here; `TestDrone.KeepComplex` undoes it (R55).
    [HarmonyPatch(typeof(Aircraft), "SetPhysicsMode")]
    internal static class DronePhysicsLodPatch
    {
        private static bool Prefix(Aircraft __instance, bool simplePhysics) =>
            !simplePhysics || TestDrone.Idle || !TestDrone.Owns(__instance);
    }
}
