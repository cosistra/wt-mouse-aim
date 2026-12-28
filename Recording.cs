using System.Collections.Generic;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    // ---------------------------------------------------------------------------------------------
    // Maneuver recorder (v0.35). A hotkey-gated, bounded high-rate capture of the control state to its
    // OWN timestamped CSV (one file per recording, next to LogOutput.log) — so a feel problem can be
    // recorded cleanly across several aircraft and the reactive assist calibrated against real numbers,
    // without the always-on [anomaly] log or the verbose [chase] trace. Start/stop with RecordKey.
    // All file IO is guarded: a failure aborts the recording and never throws into the game loop.
    //
    // ONE INSTANCE PER AIRCRAFT (v0.86), same registry pattern as ChaseController (v0.82) and for the
    // same reason: the drone harness flies N aircraft at once, and N flights sharing one StreamWriter
    // is not a slightly worse capture — it is one file with N aircraft's rows interleaved under one
    // header, i.e. N runs destroyed. Get one with For(aircraft), release it with Forget, and never
    // `new` one. The audit that decides static-vs-instance is: DOES THIS VALUE REACH A CSV ROW OR A
    // PER-FLIGHT DECISION? If yes it is per-aircraft, because sharing it writes one aircraft's state
    // into another aircraft's file (that is exactly the trap `ChaseController.LastPhase` was in
    // before v0.82). Only _recSeq stays static and says why at its declaration.
    internal sealed class ManeuverRecorder
    {
        private System.IO.StreamWriter _w;   // open while recording, null otherwise
        private float _startTime;            // Time.time at start (elapsed + summary)
        private float _lastSample;           // throttle stamp (Time.time of last written row)
        private int   _samples;              // rows written this recording
        private int   _sinceFlush;           // rows since the last disk flush (see Start)
        private const int FlushRows = 50;    // ~1 s at the fixed step: crash-loss bound, not per-row I/O
        private string _path;                // current file path (for the summary line)

        // THE LAST 20 SECONDS (v1.3.0), kept while the mod flies whether or not anyone records: F8 starts its file with 15 s of it, and
        // UsageStats takes a flight sample from it. Finished CSV rows, so both can never disagree with a recording. About 200 KB.
        internal const float BeforeSec = 15f, AfterSec = 5f;
        private readonly Queue<(float t, string row, Vector2 aim, Vector2 nose, float roll, string more)> _recent = new Queue<(float t, string row, Vector2 aim, Vector2 nose, float roll, string more)>();
#if HARNESS
        private bool KeepsRecent => TestDrone.DroneIdOf(_acId) == 0;   // a drone batch pays nothing for it
#else
        private const bool KeepsRecent = true;
#endif
        internal bool Wants => _w != null || KeepsRecent;

        // Azimuth and elevation of a direction, degrees.
        private static Vector2 AzEl(Vector3 d) => new Vector2(Mathf.Atan2(d.x, d.z), Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f))) * Mathf.Rad2Deg;

        // What a flight sample holds. Never position, velocity vector, datum or clock time: they say where and when somebody flew. The five
        // AimColumns are what debugtests/flight-card.py replays; azimuth counts from the nose at the first row, so no compass heading either.
        private const string AimColumns = "aimAz,aimEl,noseAz,noseEl,roll";
        // v1.4.5, behind its own yes (UsageStats.Longer): sideways slip, engine nozzles (0 = back, 90 = down, -1 = fixed), weight, frame rate.
        private const string MoreColumns = "slip,nozzle,massKg,fps";
        private static string More(Aircraft ac, Transform tr)
        {
            Vector3 v = ac.rb != null ? tr.InverseTransformDirection(ac.rb.velocity) : Vector3.zero;
            float nozzle = -1f; try { nozzle = ChaseController.For(ac)._nozzles?.GetNozzleAngle() ?? -1f; } catch (System.Exception) { }
            return WTMouseAimPlugin.Inv($"{(v.magnitude > 5f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : 0f):0.0},{nozzle:0},{ac.GetMass():0},{1f / Mathf.Max(0.001f, Time.smoothDeltaTime):0}");
        }
        private const string FlightColumns = "t,off,azErr,elevErr,phi,bank,tBankE,outP,outR,outY,pitchRate,yawRate,rollRate,spd,aoa,g,alt,airDensity,thr,aimRate,engP,engR,engY,heliBlend,phase,flyLevel";
        internal string FlightSample(out float t0, bool longer)
        {
            var names = Header.Split(','); var want = FlightColumns.Split(',');
            var sb = new System.Text.StringBuilder(FlightColumns).Append(',').Append(AimColumns); if (longer) sb.Append(',').Append(MoreColumns);
            float az0 = 0f;
            t0 = -1f;
            foreach (var (t, row, aim, nose, roll, more) in _recent)
            {
                if (Time.time - t > BeforeSec + AfterSec) continue;
                if (t0 < 0f) { t0 = t; az0 = nose.x; }
                var cells = row.Split(',');
                sb.Append('\n').Append((t - t0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                for (int i = 1; i < want.Length; i++) sb.Append(',').Append(cells[System.Array.IndexOf(names, want[i])]);
                sb.Append(WTMouseAimPlugin.Inv($",{Mathf.DeltaAngle(az0, aim.x):0.00},{aim.y:0.00},{Mathf.DeltaAngle(az0, nose.x):0.00},{nose.y:0.00},{roll:0.0}"));
                if (longer) sb.Append(',').Append(more ?? ",,,");   // empty: a row from before the yes
            }
            return t0 < 0f ? null : sb.ToString();
        }
        private int   _recIndex;             // v0.63: the take number THIS recording drew from _recSeq

        // TAKE COUNTER — deliberately STATIC, and it is not the LastPhase trap. It carries no aircraft
        // state: it counts FILES OPENED this run, one artifact stream numbering per process, the same
        // argument as AnomalyLog's session file. Two consequences, both wanted: every capture's take
        // number is unique even when N recorders are open at once (so two drones can never land on the
        // same filename), and `rec=` stays MONOTONIC IN TIME across the whole batch — which is what
        // compare-runs.py's _run_order sorts the A/B balance check by. A per-aircraft counter would
        // hand it N runs all claiming rec=1.
        private static int _recSeq;

        public bool IsRecording => _w != null;
        public int  Samples     => _samples;
        public float Elapsed    => IsRecording ? Time.time - _startTime : 0f;
        // Bare filename of the active recording (for the anomaly file's rec= tag); "" when not recording.
        public string CurrentFile => _w != null ? System.IO.Path.GetFileName(_path) : "";
        // "R<run>-<take>" identity of the current/just-finished take (the R2-05 part of the CSV name) —
        // surfaced on the HUD indicator + stop toast so the maintainer can note which take they're on.
        // _recIndex survives Stop(), so it's valid in the stop feedback too.
        public string Tag => $"R{WTMouseAimPlugin.RunIndex}-{_recIndex:00}";

        // =========================================================================================
        // THE REGISTRY (v0.86) — one recorder per aircraft, keyed by Aircraft.GetInstanceID(), the
        // same key ChaseController and TestDrone use.
        // =========================================================================================
        private static readonly Dictionary<int, ManeuverRecorder> _byAc = new Dictionary<int, ManeuverRecorder>();
        private Aircraft _ac;     // this recorder's aircraft — read by Start's header/sidecar and the sweep
        private int      _acId;   // cached id: Forget must work after the aircraft is destroyed

        // The recorder for this aircraft, created on first use. One dictionary probe per aircraft per
        // fixed step on the Apply path — the whole registry holds single digits (DroneCount caps at 16).
        internal static ManeuverRecorder For(Aircraft ac)
        {
            int id = ac.GetInstanceID();
            if (_byAc.TryGetValue(id, out var r)) return r;
            Sweep();   // eviction on the MISS path only — a miss is once per aircraft, not once per tick
            r = new ManeuverRecorder { _ac = ac, _acId = id };
            _byAc[id] = r;
            return r;
        }

        // THE HUD'S / HOTKEY'S RECORDER: the LOCAL PLAYER's, never a drone's. Derived rather than
        // published, because unlike ChaseController nothing here runs on the fixed step to publish it
        // — and GetLocalAircraft is the game's own definition of "local", which an uncrewed drone can
        // never satisfy. Null before the player has an aircraft, so every call site is null-checked.
        internal static ManeuverRecorder Player =>
            GameManager.GetLocalAircraft(out var ac) && ac != null && _byAc.TryGetValue(ac.GetInstanceID(), out var r)
                ? r : null;

        // Drop an aircraft's recorder, CLOSING an open capture first — a drone that despawns mid-card
        // would otherwise leave a StreamWriter open with no writer and no '# stop' line, i.e. a capture
        // that reads as a clean completion. Idempotent.
        internal static void Forget(Aircraft ac) { if (ac != null) Forget(ac.GetInstanceID()); }

        internal static void Forget(int aircraftId)
        {
            if (!_byAc.TryGetValue(aircraftId, out var r)) return;
            r.Stop("aircraft gone");
            _byAc.Remove(aircraftId);
        }

        // ponytail: linear scan on a path that runs once per new aircraft. Unity reports a destroyed
        // object as null WITHOUT throwing, so a dead entry never announces itself — it just keeps a
        // corpse (and its open file handle) mapped forever.
        private static void Sweep()
        {
            List<int> dead = null;
            foreach (var kv in _byAc)
                if (kv.Value._ac == null) (dead ?? (dead = new List<int>())).Add(kv.Key);
            if (dead == null) return;
            foreach (int k in dead) Forget(k);
        }

        // CSV header — keep in lockstep with the Sample() row below. v0.55 adds assist (the game's
        // flight-assist toggle, 0/1 — closes the "was assist on?" ambiguity in every report) and the
        // FBW's own target/actual pitch rate (rad/s, GAME frame: + = nose down) for direct law fits.
        private const string Header =
            // COLUMN 8 IS DEAD AND IS NAMED SO. `targetBank` is the shared yawWeak-gated linear/atan blend,
            // which NO LIVE LAW HAS FLOWN SINCE v0.60 removed Legacy — `tBankE` (col 35) is what the roll
            // servo actually flies. Measured disagreement: 17.6% of `place-390` rows have targetBank < 0.05
            // while tBankE > 2 deg (place-375 11.7%, oblique-6-c 11.3%), which has already produced one wrong
            // inference in a field report. RENAMED, NOT DELETED, and that is the whole point: deleting it
            // would shift every column index in 3,098 archived captures, whereas a rename makes stale offline
            // code fail LOUDLY (no such column) instead of silently reading a live column by its old offset.
            // Still written, so the column count stays 72 and old captures stay index-compatible.
            "t,off,azErr,elevErr,phi,bigTurn,bank,targetBankDead,outP,outR,outY," +
            "pitchRate,yawRate,rollRate,yawEff,yawWeak,spd,aoa,g,phase,flyLevel,engP,engR,engY,controlLaw," +
            "heliBlend,vFwd,rollRateF,iPitch,iYaw,bankTR,bankBlend,headingRateFilt,azErrPred,tBankE," +
            "assist,fbwTgtPR,fbwPR," +
            // v0.63 INTERNAL PITCH TERMS. Everything above is an INPUT or an OUTPUT; none of it says WHY
            // the law produced the pitch it did, so diagnosing the FS-12 wobble meant re-deriving the AoA
            // gate/bias offline from the AoA trace and hoping the reimplementation matched. These six are
            // the actual decision variables, logged as computed: tgtPRaw = the law's pitch BEFORE the AoA
            // block, aoaGU/aoaGD = the two ceiling gates (1 = open), aoaRec = the recovery bias input,
            // qSched = the final demand schedule after the AoA fold-in, pEff = the measured pitch
            // effectiveness. With these, tgtPRaw -> outP is fully reconstructible from the CSV alone.
            // v0.65 adds settleOn (0/1): did the B2 fine-settle micro-bank inject this frame — proves the
            // gate engaged during a settle and stood down during a marker sweep (runtime-only, not derivable).
            "tgtPRaw,aoaGU,aoaGD,aoaRec,qSched,pEff,settleOn," +
            // M0 (instructor loop — plans/instructor-feedback-loop.md §8). The scorer grades
            // achieved-vs-physically-achievable, and none of that is derivable from the 45 columns above:
            // alt+airDensity give TRUE dynamic pressure q = 0.5*airDensity*V^2 and energy height
            // Eh = h + V^2/2g; pos/vel give the hover/translate metrics and the turn geometry; segTag names
            // the test-card segment a row belongs to (empty in a hand-flown capture). Appended at the END
            // on purpose — every existing analyzer indexes by column position and must keep working.
            // NOTE: the control law still schedules on v^2, unchanged. This is instrumentation only.
            "alt,airDensity,posX,posY,posZ,velX,velY,velZ,segTag," +
            // Two more clocks beside `t` (scaled game time since level load), because one clock
            // can't answer everything a sweep asks. tSeg = seconds since the current segTag began,
            // so a card segment's metrics don't depend on when in the session it ran. tWall =
            // UNSCALED wall clock (Time.realtimeSinceStartup); the "# started" header line and the
            // sidecar's `utc` pin it to absolute time. The PAIR is also the diagnostic: dt/dtWall
            // should equal timeScale, so a run whose physics got clamped by a CPU stall shows up
            // in its own capture instead of having to be inferred.
            "tSeg,tWall," +
            // v0.77. The one input the mod does not command during a hand-flown capture and DOES
            // command during a card — and the only flight input that was invisible here. R18 flew a
            // whole card at idle because a stale config value meant something different in the build
            // that wrote it; the capture showed speed bleeding 250 -> 116 m/s with no way to tell a
            // bad throttle from a bad control law. Commanded, not achieved: the engine lags it through
            // its own spool (Turbojet minRPM/spoolRate), so a disagreement between this column and the
            // speed trace is itself the signal. ponytail: commanded only — add Turbojet.GetSpoolPercentage()
            // (public, via Aircraft.engineStates) if a capture ever needs to show a damaged/flamed-out engine.
            "thr," +
            // v0.78. The marker's own SIGNED azimuth rate (deg/s, + = sweeping right), filtered — i.e.
            // exactly the quantity the marker-rate feed-forward adds to the turn demand. Without it the
            // loop cannot distinguish "the feed-forward fired and helped" from "the feed-forward never
            // fired": both look like a smaller azimuth lag in a turn segment, and the second one is a
            // measurement artefact. It is also the falsifier for the A/B — the column must be ~0 through
            // every step-and-hold segment and ~the card's sweep rate through turn360, on BOTH sides of
            // the old MarkerRateFeedForward toggle (hard-wired ON since 2026-12-21).
            "aimRate," +
            // v0.83. The two decision variables behind the sustained-turn fixes, for exactly the reason
            // aimRate exists: both changes make a standing azimuth lag smaller, and so does the fix never
            // having fired, so without these a capture cannot tell them apart.
            //   iGate   = the wind gate the fine integrator ACTUALLY used this frame. With
            //             IntegralStallGate OFF this equals the old fineBlend = clamp01(1 - off/FineAngle)
            //             exactly, so a run where the gate never opened is visible as iGate == 0 at a
            //             standing error instead of having to be inferred from iPitch being flat.
            //   leadDeg = the anticipatory lead ACTUALLY subtracted from azErr (deg, signed). Since
            //             v0.99.1 it is unconditionally the RELATIVE form,
            //             (headingRateFilt - aimRate)*TurnLeadTime — Cfg.RelativeTurnLead was deleted
            //             once R39-D spent its A/B (it moved the standing error 0.2-3.8% against a
            //             0.1-4.7% null contrast, and only because bankTR was on the MaxBank wall).
            //             Captures from v0.83..v0.99.0 carry either form and say which on their own
            //             '# config' line (relLead=0/1). Since all three of azErr, headingRateFilt and
            //             aimRate are columns the term stays checkable by arithmetic either way, and
            //             predFloor binding is recoverable as azErrPred vs azErr-leadDeg.
            "iGate,leadDeg," +
            // v0.85. The roll-to-align loop, for the same reason as aimRate and iGate/leadDeg — the v0.85
            // changes and the v0.85 changes NEVER FIRING both read as a smaller roll oscillation.
            //   bSup    = the below-nose suppression ACTUALLY applied [0,1]. With BelowAlignSuppress OFF it
            //             is the old clamp01(-alignFrac)*(1-lateralHold)*taper; ON it is the roll-invariant
            //             belowness * taper. alignFrac is not a column and the roll-invariant one never was,
            //             so unlike leadDeg this is NOT recoverable by arithmetic from the other columns.
            //   bWt     = the roll blend weight after suppression — the loop gain the +0.918 correlation with
            //             |azErr| was measured on, and therefore the single number that says whether the
            //             positive feedback path is still open. Recomputing it offline needs bSup anyway.
            //   phiLead = degrees of bearing lead added to phi before the eAlign map (0 when the lever is
            //             off, and 0 inside the dead-astern wrap region where the lead stands down).
            "bSup,bWt,phiLead," +
            // v0.86. The RENDERED frame time (ms) that fixed step saw — TestDrone.FrameDt, which is
            // sampled every fixed step whether or not the harness is on. The drone launch stagger
            // exists BECAUSE a frame hitch lands on whatever segment is running when it happens: N
            // replicates flying the same segment at that instant are corrupted identically and stop
            // being independent samples. That was an assumption backed only by a '[drone] frame hitch'
            // warning in a log nobody diffs; as a column it is per-row evidence, so a batch can drop
            // (or covary out) the rows that were actually stalled instead of arguing about them. Also
            // the honest reading of tWall: dt/dtWall says timeScale slipped, this says WHY.
            "frameMs," +
            // v0.96. AIRFRAME DAMAGE — the fraction of THIS aircraft's parts that have DETACHED,
            // straight off the game's own aggregate (Aircraft.partDamageTracker is a public field,
            // decompile `Aircraft.partDamageTracker`, constructed for every aircraft at `Aircraft.OnStartClient`; PartDamageTracker at
            // `PartDamageTracker`). Free to read on every row: GetDetachedRatio (`PartDamageTracker.GetDetachedRatio`) is event-driven and
            // self-throttled to 1 Hz — it returns a CACHED float and walks nothing at all until a
            // part actually falls off.
            // Why a column at all: over-G damages the PILOT only (Pilot.TakeGForceDamage), so
            // joint-break detachment is the only in-flight airframe damage this harness produces —
            // and a replicate flying with a part missing is not the same airframe the previous
            // replicate flew, so it cannot contribute a comparable sample. v0.84 named damage as
            // one of the two things the per-replicate reset CANNOT undo and therefore has to be
            // recorded instead of removed; until now it was the one of those two with no record.
            // -1 = COULD NOT READ IT (no aircraft, no tracker, or the read threw). Never 0: 0 is
            // "intact", and reporting a failed probe as zero is the exact confusion the fail-soft
            // rule exists to prevent. The sidecar's aeroPartCount is NOT a substitute — nothing on
            // the detach path calls RemoveFromUnit(), the only caller of DeregisterAeroPart
            // (AeroPart`AeroPart.RemoveFromUnit`), so it never decreases and a constant 35 is not evidence that
            // nothing fell off.
            "dmgFrac," +
            // v0.96.2. Metres from the UNITY WORLD ORIGIN — deliberately the one quantity `posX/Y/Z`
            // cannot express. Those are DATUM-relative by design (see the M0 block), which makes them
            // immune to a floating-origin rebase; this is the same position measured in the frame the
            // physics solver actually runs in, and it is the ONLY thing here that moves when the datum
            // does. Why it earns a column: float32 grain at distance d is ~d*1.2e-7 m, so a lane 62 km
            // out resolves position 8x more coarsely than one at 8 km, and `Aircraft.gForce` is
            // |v-vPrev|/(dt*9.81) off the cockpit part's rigidbody, which multiplies that grain by 60.
            // R33 measured the consequence: replicate scatter in terminalOffDeg tracks gJitterG at
            // r = 0.886, and the game re-centres the origin on the OPERATOR'S CAMERA (OriginShift,
            // `FloatingOrigin.OriginShift`), so one operator moving mid-batch re-bands every lane at once. That is not a
            // hypothesis about geometry — R29 and R33 have the per-lane jitter ordering INVERTED
            // across the same ten lanes at the same distances, which rules distance out as the driver
            // and leaves the datum. It was recoverable then only by grepping spawn lines out of
            // LogOutput.log, a file overwritten every session; as a column it is per-row, survives
            // archival, and a STEP in it IS an origin shift with no log to consult.
            "origDist," +
            // v0.97. The datum origin itself, as a VECTOR. `origDist` says an origin shift HAPPENED;
            // these three say by how much and in which direction — which is the difference between
            // "the lane moved" and "the origin moved", and R35 could not separate those two at all.
            // `Datum.originPosition` (`Datum.originPosition`, a public static on the static class at `Datum`) is
            // exactly what the game subtracts to produce `GlobalPosition`, i.e. the `posX/Y/Z` above,
            // so recording both makes the whole frame recoverable: world = pos + datum. A step in
            // `datum` with no step in `pos` is an OriginShift; a step in `pos` with none in `datum` is
            // the aircraft actually moving. R35 needed exactly that distinction 237 times in one card
            // and had to reconstruct it from spawn lines in a log that is overwritten every session.
            //
            // CORRECTION to the v0.96.2 note above, which concluded the R29/R33 inversion "rules
            // distance out as the driver and leaves the datum." Half right, and the wrong half is
            // load-bearing. R35 measured r(origDist, gJitterG) = 0.948 across 16 lanes with a log-log
            // slope of 0.885 — the d*1.2e-7 float-grain prediction. Distance IS the driver. The
            // inversion was measuring the wrong RADIUS: distance to the lane base and distance to the
            // world origin acquire opposite orderings once the origin drifts, and within R35's near
            // six lanes they correlate with jitter at -0.810 and +0.962 respectively.
            "datumX," +
            "datumY," +
            "datumZ," +
            // v1.0.0. PROBE LIVENESS, one bit each — did the FBW / canard / helo probe actually RESOLVE
            // for this aircraft? Every one of them is fail-soft by design, which is right, and which is
            // exactly why a silent miss looks like nothing: the law falls back to the pre-probe path and
            // writes a perfectly plausible capture. The v0.58 rotorcraft branch was dead on ALL 48 drone
            // rotorcraft captures for 40 versions (debugtests/R39-rotor.md §1a) and establishing that took
            // a row-by-row reconstruction of outY against both candidate formulas plus a grep of a log
            // file that is overwritten every session — because the probe's own log line sits AFTER the
            // early return that was firing, so its absence was the only evidence and absence is not
            // greppable per capture. Three bits make it `select heloOk from rows limit 1`.
            //   fbwOk  = ResolveFbw()'s RETURN — the probe. NOTE it is deliberately NOT Apply's local
            //            `fbwOk`, which is this AND !collective: on a rotorcraft this column reads 1
            //            while every v0.55 fixed-wing normalization stays correctly off. Two different
            //            quantities, so read this one as "the FBW block was readable", nothing more.
            //   canOk  = CONSTANT 0 since v1.0.6 (column kept so the schema does not move). It used to
            //            mean the v0.57 canard probe bound a RelaxedStabilityController (1 on the Ifrit
            //            only); Nuclear Option 0.35 deleted that class and the probe went with it.
            //   heloOk = the helo FBW resolved, Enabled and sane, i.e. the gate on the v0.58 rate
            //            normalization and authority bound. 0 on a rotorcraft means the capture measures
            //            the PRE-v0.58 law and must not be quoted as evidence about the shipped one.
            // Constant for a whole capture in every normal case, and that is fine — the dead-column
            // invariant withdraws an identically-zero column, which is itself the finding here.
            "fbwOk,canOk,heloOk," +
            // v1.0.7. yawCapped = the yaw turn-rate demand hit omegaMax this frame, which FREEZES
            // _iYaw (ChaseController). L19 could not tell whether Darkreach's hunt ran capped; this
            // makes that one query. nearM = metres to the nearest other harness drone (TestDrone.
            // MeasureSeparation), -1 = none or the public build. Filter near passes on it.
            "yawCapped,nearM," +
            // v1.0.11 LAW TERMS. Two overnight mechanisms were wrong for ~5 batches
            // because the pitch command's parts were not in the CSV. tgtP = ((pErrTerm - coordPull) * qSched +
            // iPitch + damping) * PitchGain + ffP, so with qSched/iPitch already logged the damping term is the
            // remainder. pErrTerm = the error P term AFTER the pEff scaling; coordPull = the turn's coordinating
            // pull; ffP = PitchRateFeedForward's stick (0 when the lever is off); yawAssistW = the yaw-assist
            // weight `assist` (_yawWeak x (1 - bigTurn) x strength). NOT the `assist` column, which is the GAME's
            // flight-assist flag. iPitch, yawWeak and bSup (= _belowSup) were already columns, so they are not repeated.
            "pErrTerm,coordPull,ffP,yawAssistW," +
            // v1.1.0 crash protection: 0..1 how close to crashing, -1 when only a roll-over is refused.
            "crash";

        // Segment tag stamped into every row (empty by default). The M1 ScenarioPlayer sets this per test
        // card segment ("az30", "reversal", "arm", …) so the offline scorer can slice one capture into
        // scored segments. Sanitised on assignment: a comma/quote/newline would corrupt the CSV.
        private string _segTag = "";
        private float  _segStart;                   // Time.time when the current tag began (drives tSeg)
        public string SegmentTag
        {
            get => _segTag;
            set
            {
                string v = string.IsNullOrEmpty(value) ? ""
                         : value.Replace(',', '_').Replace('"', '_').Replace('\r', '_').Replace('\n', '_');
                if (v == _segTag) return;           // only a real change restarts the segment clock
                _segTag   = v;
                _segStart = Time.time;
            }
        }

        // Card identity folded into the NEXT recording's filename (M1). The ScenarioPlayer sets it
        // around a card run and clears it afterwards, so a scripted capture is
        // "mouseaim-rec-v0.70.0-R8-03-fixedwing-v1-<stamp>.csv" and a hand-flown one keeps the old
        // name — which is what makes two builds' runs of the same card sort together and diff.
        // Sanitised on assignment: it lands in a filename.
        private string _cardTag = "";
        public string CardTag
        {
            get => _cardTag;
            set => _cardTag = FileSafe(value);
        }

        // v0.90. The config knobs THIS CARD pinned for itself, as "Section/Key=value" pairs — written
        // as one '# override' header line and nothing else.
        //
        // NOT A COLUMN, deliberately, and not merely to keep the count at 64: the value is constant for
        // the whole capture by construction (a card pins its knobs before the recorder opens and hands
        // them back after it closes), and a constant belongs in the header, not repeated on 9000 rows.
        //
        // It is also NOT redundant with '# config', which reports the live value of every knob and so
        // already shows the pinned ones — what it cannot show is that the CARD chose them rather than
        // the operator. That distinction is the whole point: it is what lets a batch tell "this run was
        // configured by its card" from "someone left a knob set". Empty for a hand-flown capture and
        // for a card that pins nothing, in which case no line is written at all. Sanitised on
        // assignment, same as EntryNote: a newline here would corrupt the header block.
        private string _overrideNote = "";
        public string OverrideNote
        {
            get => _overrideNote;
            set => _overrideNote = string.IsNullOrEmpty(value) ? ""
                                 : value.Replace('\r', ' ').Replace('\n', ' ');
        }

        // Everything that lands in a filename goes through this.
        private static string FileSafe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char ch in s)
                sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == '.' ? ch : '-');
            return sb.ToString();
        }

        // v0.84. One '#' header line the ScenarioPlayer fills in at its entry placement, emitted into
        // the capture that opens immediately after. It carries the per-replicate reset provenance —
        // the state the aircraft was in BEFORE being put on condition, how far it had to be snapped
        // back to the run's anchor, the fuel write, and that the controller was dropped. That is the
        // record of what the reset had to undo, so a batch can covary out whatever it could not undo
        // (airframe damage, session age) instead of being silently poisoned by it. Empty for a
        // hand-flown capture, in which case no line is written and the header is byte-identical to
        // before. Sanitised on assignment: a newline here would corrupt the header block.
        private string _entryNote = "";
        public string EntryNote
        {
            get => _entryNote;
            set => _entryNote = string.IsNullOrEmpty(value) ? ""
                              : value.Replace('\r', ' ').Replace('\n', ' ');
        }

        // Toggle THIS aircraft's capture. Returns the new state (true = now recording).
        public bool Toggle()
        {
            if (IsRecording) { Stop("toggled off"); return false; }
            return Start();
        }

        // The RecordKey hotkey door: the LOCAL player's recorder, never a drone's. Stopping works even
        // if the aircraft went away mid-capture (the instance outlives it until Forget/Sweep); starting
        // needs an aircraft, because the header, the FBW line and the sidecar are all read off it.
        public static bool ToggleLocal()
        {
            var r = Player;
            if (r != null && r.IsRecording) { r.Stop("toggled off"); return false; }
            if (!GameManager.GetLocalAircraft(out var ac) || ac == null)
            {
                WTMouseAimPlugin.Log.LogWarning("[rec] no local aircraft — nothing to record.");
                return false;
            }
            return For(ac).Start();
        }

        private bool Start()
        {
            try
            {
                string dir  = BepInEx.Paths.BepInExRootPath; // folder that holds LogOutput.log
                // v0.63 FILENAME = self-identifying. Was "mouseaim-rec-<wallclock>.csv", which forced you
                // to open the file to learn which build produced it and gave no ordering across boots —
                // a folder of 17 of them is unsortable by eye and easy to mis-attribute to the wrong build
                // (exactly the v0.61-vs-v0.62 confusion this is meant to end). Now: mod version, run index
                // (survives restarts), and the 1-based recording index within that run, wallclock last.
                // M1 adds the card name when a test card is driving the run (empty otherwise), so a
                // scripted capture says WHICH card it is without opening it — that is what makes two
                // builds' runs of the same card sort next to each other and diff.
                // v0.86 THE DRONE DISCRIMINATOR. N recorders are open at once now, so the name has to
                // say WHICH aircraft flew it — the take number alone is unique (see _recSeq) but
                // anonymous, and a folder of eight concurrent captures is unreadable without it. The
                // airframe rides along too, because a batch can now be HETEROGENEOUS (DroneAirframe
                // is a per-lane list), so "which drone" no longer implies "which aircraft"; the
                // sidecar's jsonKey stays the authoritative grouping key for compare-runs.py, this is
                // just so the folder is readable without opening anything. Both are empty for the
                // player, so a crewed capture's filename is byte-identical to v0.85.
#if HARNESS
                int drone = TestDrone.DroneIdOf(_acId);
#else
                const int drone = 0;   // no drones exist in the public build
#endif
                string frame = "";
                try { if (drone > 0 && _ac != null && _ac.definition != null) frame = _ac.definition.jsonKey; }
                catch { /* naming is a bonus; the header and sidecar carry the real identity */ }
                _recIndex = ++_recSeq;
                string name = $"mouseaim-rec-{WTMouseAimPlugin.RunTag}-"
                            + (drone > 0 ? $"d{drone}-" : "")
                            + (string.IsNullOrEmpty(frame) ? "" : FileSafe(frame) + "-")
                            + $"{_recIndex:00}-"
                            + (string.IsNullOrEmpty(_cardTag) ? "" : _cardTag + "-")
                            + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv";
                _path = System.IO.Path.Combine(dir, name);
                // NOT AutoFlush. That flushed to disk on every one of ~50 rows/second, on the game's main
                // thread — a stall there stalls the sim, and the v0.71 captures show multi-second holes
                // with position continuous across them (a freeze, not a teleport). Flushing on an
                // interval keeps the crash-resilience that AutoFlush was there for (worst case one
                // FlushRows window of data lost) at a fraction of the syscalls.
                _w = new System.IO.StreamWriter(_path, false) { AutoFlush = false };
                _sinceFlush = 0;
                // Self-describing header block (v0.44): '#' comment lines (ignored as non-data by CSV
                // tooling and parsers) so the recording alone explains "what we were dealing with" — the
                // full gain set, active law, aircraft and the session id that ties it to the anomaly file.
                // v0.86: THIS recorder's aircraft, not GameManager's local one — a drone's capture must
                // describe the drone, and the drone is never the local aircraft by construction.
                string acName = "<unknown>", fbwLine = "<unavailable>";
                Aircraft acRef = _ac;
                // v0.94: held for the '# config' line below too — it is what knows which A/B arm THIS
                // aircraft is flying, and the five swept levers have to be printed as flown, not as
                // configured. Same instance the FBW header comes from, so one lookup covers both.
                ChaseController cc = null;
                try
                {
                    if (acRef != null)
                    {
                        if (acRef.definition != null) acName = acRef.definition.name;
                        cc = ChaseController.For(acRef);
                        fbwLine = cc.FbwHeader(acRef); // v0.55: per-airframe FBW params (fail-soft)
                    }
                }
                catch { /* aircraft not resolvable right now — leave <unknown> */ }
                _w.WriteLine($"# mouseaim recording  v{WTMouseAimPlugin.PluginVersion}  run=R{WTMouseAimPlugin.RunIndex}"
                           + $"  rec={_recIndex}  session={WTMouseAimPlugin.SessionId}");
                _w.WriteLine(WTMouseAimPlugin.Inv($"# started {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}  t={Time.time:0.000}"));
                _w.WriteLine($"# aircraft '{acName}'");
                // Own line, not appended to '# aircraft': scorecard.py matches that one with a greedy
                // `'(.*)'` and a header line is a contract. Absent entirely for a crewed capture.
                if (drone > 0) _w.WriteLine($"# drone {drone}");
                if (!string.IsNullOrEmpty(_cardTag)) _w.WriteLine($"# card {_cardTag}"); // M1: scripted run
                // Directly under '# card' because it only ever exists for one: it says what that card
                // set, so reading it apart from the card name is meaningless.
                if (!string.IsNullOrEmpty(_overrideNote)) _w.WriteLine($"# override {_overrideNote}"); // v0.90: what the CARD pinned
                if (!string.IsNullOrEmpty(_entryNote)) _w.WriteLine($"# entry {_entryNote}"); // v0.84: reset provenance
#if HARNESS
                _w.WriteLine($"# config {Cfg.SnapshotString(cc, ScenarioPlayer.ArmTagFor(acRef))}");
#else
                _w.WriteLine($"# config {Cfg.SnapshotString(cc, "")}");
#endif
                _w.WriteLine($"# fbw {fbwLine}");
                _w.WriteLine(Header);
                _startTime  = Time.time;
                _segStart   = Time.time;   // tSeg is measured from the recording start until a tag is set
                _lastSample = -999f; // force the first frame to sample
                _samples    = 0;
                if (string.IsNullOrEmpty(_cardTag))   // a card's file holds the card and nothing else
                    foreach (var r in _recent)
                        if (Time.time - r.t <= BeforeSec) { _w.WriteLine(r.row); _samples++; }
                WTMouseAimPlugin.Log.LogInfo($"[rec] recording -> {_path}");
                WriteAirframeSidecar(_path, acRef); // M0: capability dump next to the CSV (fail-soft, never throws)
                return true;
            }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[rec] could not start recording: {e.Message}");
                CloseQuietly();
                return false;
            }
        }

        // Stop and close, emitting a one-line summary. Safe to call when not recording (no-op).
        public void Stop(string reason)
        {
            if (_w == null) return;
            float dur = Time.time - _startTime;
            int   n   = _samples;
            string path = _path;
            // Why the run ended goes into the CAPTURE, not just the log. A run aborted at the altitude
            // floor or by a stick touch is otherwise indistinguishable from a clean completion to
            // anything reading the CSV — it just has fewer rows — so a batch would silently average
            // truncated runs in with whole ones. The scorer keys off this line to exclude them.
            try { _w.WriteLine(WTMouseAimPlugin.Inv($"# stop t={Time.time:0.000} dur={dur:0.0} samples={n} reason={reason}")); }
            catch { /* the summary is a bonus; never let it break the close path */ }
            CloseQuietly();
            WTMouseAimPlugin.Log.LogInfo(WTMouseAimPlugin.Inv($"[rec] done ({reason}) dur={dur:0.0}s samples={n} -> {path}"));
            // v1.0.1 — a header-only capture is the ONE outcome the line above reads as success: it names a
            // file that exists and has a size. Four such files arrived in the v0.68 Discord bundle
            // (debugtests/DISCORD-V68-TRIAGE.md §4) — three stamped the SAME Time.time three wall-clock
            // seconds apart, i.e. the clock was frozen (paused / menu), so Sample's `now - _lastSample <
            // minDt` rate limiter never passed and the recorder wrote a header and nothing else, silently,
            // three times in four seconds. The user only found out when the analyzer said "no data rows".
            if (n == 0)
                WTMouseAimPlugin.Log.LogWarning(
                    $"[rec] NO DATA ROWS — header only. The clock did not advance while recording "
                  + $"(game paused, a menu open, or no aircraft): {path}");
        }

        private void CloseQuietly()
        {
            try { _w?.Flush(); _w?.Dispose(); } catch { /* ignore */ }
            _w = null;
        }

        // Write a live config-change marker into EVERY open recording so a mid-run tuning edit is inline
        // with the data. Called from Cfg's SettingChanged hook. Broadcast on purpose: every knob in Cfg
        // is process-global, so a live edit lands on every aircraft flying — a capture that did not
        // record it would be describing gains it was not flown with.
        public static void NoteConfigChange(string section, string key, object value)
        {
            foreach (var kv in _byAc) kv.Value.NoteConfigChangeInst(section, key, value);
        }

        private void NoteConfigChangeInst(string section, string key, object value)
        {
            if (_w == null) return;
            try { _w.WriteLine(WTMouseAimPlugin.Inv($"# cfg t={Time.time:0.000} {section}/{key} = {value}")); }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[rec] config-note write failed, stopping: {e.Message}");
                CloseQuietly();
            }
        }

        // Write one row if recording and the per-second throttle (RecordRateHz) allows it. Called from
        // ChaseController.Apply with the already-computed control state — no recompute. A write failure
        // stops the recording cleanly rather than throwing.
        public void Sample(
            float off, float azErr, float elevErr, float phi, float bigTurn, float bank, float targetBank,
            float outP, float outR, float outY, float pitchRate, float yawRate, float rollRate,
            float yawEff, float yawWeak, float spd, float aoa, float g, string phase, bool flyLevel,
            float engP, float engR, float engY, float heliBlend, float vFwd,
            float rollRateF, float iPitch, float iYaw, float bankTR, float bankBlend,
            float headingRateFilt, float azErrPred, float tBankE,
            bool assist, float fbwTgtPR, float fbwPR,
            float tgtPRaw, float aoaGU, float aoaGD, float aoaRec, float qSched, float pEff, bool settleOn,
            float aimRate, float iGate, float leadDeg,
            float bSup, float bWt, float phiLead,
            bool fbwOk, bool canOk, bool heloOk, bool yawCapped,
            float pErrTerm, float coordPull, float ffP, float yawAssistW, float crash,
            Aircraft ac)
        {
            if (!Wants) return;
            float now = Time.time;
            float minDt = 1f / Mathf.Clamp(Cfg.RecordRateHz.Value, 1f, 1000f);
            if (now - _lastSample < minDt) return;
            _lastSample = now;
            // M0 state block. Read here rather than at the call site so the caller stays one argument
            // wider instead of nine. Position is the game's DATUM-relative GlobalPosition (world minus
            // Datum.originPosition) so a floating-origin rebase mid-flight can't put a step in the trace;
            // its .y IS the game's own altitude MSL. Velocity comes from rb like the spd column, so
            // |vel| == spd exactly. Any failure leaves zeros — telemetry never breaks the recording.
            float alt = 0f, rho = 0f, thr = 0f;
            Vector3 pos = Vector3.zero, vel = Vector3.zero;
            try
            {
                if (ac != null)
                {
                    var gp = ac.GlobalPosition();
                    pos = new Vector3(gp.x, gp.y, gp.z);
                    alt = gp.y;
                    rho = ac.airDensity;
                    if (ac.rb != null) vel = ac.rb.velocity;
                    var ci = ac.GetInputs();
                    if (ci != null) thr = ci.throttle;
                }
            }
            catch { /* leave zeros */ }
            // SEPARATE from the block above, and initialised to the sentinel rather than to 0: a
            // failure up there is allowed to leave zeros because 0 is a plausible reading of every
            // one of those signals, whereas 0 detached parts means INTACT. See the header comment.
            float dmg = -1f;
            try { if (ac != null && ac.partDamageTracker != null) dmg = ac.partDamageTracker.GetDetachedRatio(); }
            catch { /* leave the -1 sentinel */ }
            // The Unity-frame twin of `pos`. Zero on failure is right here and wrong for `dmg` above:
            // 0 m from the origin is not a plausible reading (a lane spawns 8-68 km out), so it is
            // self-evidently "not measured" rather than a value that could be mistaken for data.
            float origDist = 0f;
            try { if (ac != null) origDist = ac.transform.position.magnitude; }
            catch { /* leave 0 */ }
            // The datum that `pos` above is measured against. Unlike `origDist`, zero here IS a
            // plausible reading — `Datum.originPosition` is genuinely Vector3.zero before the first
            // shift and after a reset (`Datum.OnDatumDestroyed`) — so this one carries no failure sentinel and cannot
            // have one. That costs nothing: the pairing is what carries the signal, and `origDist`
            // failing to 0 alongside a plausible datum is already self-evidently a failed probe.
            Vector3 datum = Vector3.zero;
            try { datum = Datum.originPosition; }
            catch { /* leave zero */ }
            float nearM = -1f;
#if HARNESS
            nearM = TestDrone.NearestM(ac);
#endif
            // v1.0.1 — SCOPED culture swap rather than 12 WTMouseAimPlugin.Inv() wraps, and the choice is
            // load-bearing: this row is the artifact the comma-decimal bug actually DESTROYS (a comma
            // decimal inside a comma-delimited file), and the column list has grown 45 -> 72 and will grow
            // again. A wrap-per-piece leaves every future column one forgotten `Inv(` away from silently
            // re-breaking the file; enclosing the write covers the columns that exist and the ones that do
            // not yet. Restored in `finally`, so an IO throw cannot leak the invariant culture into the
            // game's own formatting. Main thread, synchronous, no awaits — the swap cannot escape.
            var _prevCulture = System.Globalization.CultureInfo.CurrentCulture;
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            try
            {
                string row = (
                    $"{now:0.000},{off:0.00},{azErr:0.00},{elevErr:0.00},{phi:0.0},{bigTurn:0.000}," +
                    $"{bank:0.0},{targetBank:0.0},{outP:0.000},{outR:0.000},{outY:0.000}," +
                    $"{pitchRate:0.000},{yawRate:0.000},{rollRate:0.000},{yawEff:0.000},{yawWeak:0.000}," +
                    $"{spd:0.0},{aoa:0.00},{g:0.00},{phase},{(flyLevel ? 1 : 0)},{engP:0.0},{engR:0.0},{engY:0.0},EvolvedLegacy," +
                    $"{heliBlend:0.000},{vFwd:0.0},{rollRateF:0.000},{iPitch:0.000},{iYaw:0.000},{bankTR:0.0},{bankBlend:0.000}," +
                    $"{headingRateFilt:0.00},{azErrPred:0.00},{tBankE:0.0},{(assist ? 1 : 0)},{fbwTgtPR:0.000},{fbwPR:0.000}," +
                    $"{tgtPRaw:0.000},{aoaGU:0.000},{aoaGD:0.000},{aoaRec:0.000},{qSched:0.000},{pEff:0.000},{(settleOn ? 1 : 0)}," +
                    $"{alt:0.0},{rho:0.0000},{pos.x:0.0},{pos.y:0.0},{pos.z:0.0},{vel.x:0.00},{vel.y:0.00},{vel.z:0.00},{_segTag}," +
                    $"{(now - _segStart):0.000},{Time.realtimeSinceStartup:0.000},{thr:0.000},{aimRate:0.000}," +
                    $"{iGate:0.000},{leadDeg:0.00},{bSup:0.000},{bWt:0.000},{phiLead:0.00}," +
                    $"{WTMouseAimPlugin.FrameDt * 1000f:0.0},{dmg:0.000},{origDist:0.0}," +
                    $"{datum.x:0.0},{datum.y:0.0},{datum.z:0.0}," +
                    $"{(fbwOk ? 1 : 0)},{(canOk ? 1 : 0)},{(heloOk ? 1 : 0)},{(yawCapped ? 1 : 0)},{nearM:0}," +
                    $"{pErrTerm:0.0000},{coordPull:0.0000},{ffP:0.0000},{yawAssistW:0.000},{crash:0.00}");
                if (KeepsRecent)
                {
                    var tr = ac != null ? ac.transform : null;
                    if (tr != null) _recent.Enqueue((now, row, AzEl(AimRig.AimForward), AzEl(tr.forward), Mathf.Atan2(tr.right.y, tr.up.y) * Mathf.Rad2Deg, UsageStats.Longer ? More(ac, tr) : null));
                    while (_recent.Count > 0 && now - _recent.Peek().t > BeforeSec + AfterSec) _recent.Dequeue();
                }
                if (_w == null) return;
                _w.WriteLine(row);
                _samples++;
                if (++_sinceFlush >= FlushRows) { _sinceFlush = 0; _w.Flush(); }
            }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[rec] write failed, stopping: {e.Message}");
                CloseQuietly();
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = _prevCulture; }
        }

        // -----------------------------------------------------------------------------------------
        // AIRFRAME CAPABILITY SIDECAR (M0 — plans/instructor-feedback-loop.md §4, §5.1). One JSON file
        // per recording, same basename as the CSV with a .airframe.json extension. The CSV records what
        // the aircraft DID; this records what it COULD do — every per-airframe capability number the game
        // publishes (envelope, FBW authority, mass/fuel/stores, thrust, wing area, tilt/nozzle limits and
        // the SAMPLED Cl(a)/Cd(a) curves that make Clmax and the stall break computable offline). Without
        // it a score can only be compared against a fixed threshold; with it the grade is
        // achieved / physically-achievable-for-this-airframe-at-this-state, which is what makes cells
        // comparable across airframes.
        //
        // Fail-soft contract, same as the control law's probes: every read is wrapped, and a missing
        // component / renamed field / null curve drops THAT ONE FIELD and nothing else. A consumer must
        // treat every key as optional. Nothing here is allowed to disturb the recording it accompanies.
        // Hand-rolled JSON on purpose (no dependency); numbers are InvariantCulture so a non-dot locale
        // can't emit malformed JSON.
        // Airfoil sweep, 1-degree steps. Upper bound is 60, not 40: the KR-67 Ifrit's wing curve was
        // still RISING at the old +40 limit (Clmax landed exactly on the last sample), so the stall
        // break — the thing the offline n_max bound actually needs — fell outside the capture. Deltas
        // stall late; sample past it rather than guess where it is.
        private const int AlphaLoDeg = -5, AlphaHiDeg = 60;

        private static void Try(System.Action a) { try { a(); } catch { /* one field lost, sidecar lives */ } }
        private static string F(float v) => v.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
        private static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

        // The build stamps SourceRevisionId from HEAD, which the SDK folds into the assembly's
        // InformationalVersion as "<version>+<sha>". Returns the sha, or null on a build without it.
        private static string BuildRevision()
        {
            var attrs = typeof(WTMouseAimPlugin).Assembly.GetCustomAttributes(
                typeof(System.Reflection.AssemblyInformationalVersionAttribute), false);
            if (attrs == null || attrs.Length == 0) return null;
            string v = ((System.Reflection.AssemblyInformationalVersionAttribute)attrs[0]).InformationalVersion;
            int plus = v == null ? -1 : v.IndexOf('+');
            return plus >= 0 ? v.Substring(plus + 1) : null;
        }

        private void WriteAirframeSidecar(string csvPath, Aircraft ac)
        {
            if (ac == null || string.IsNullOrEmpty(csvPath)) return;
            string path = null;
            try
            {
                path = System.IO.Path.ChangeExtension(csvPath, ".airframe.json");
                var sb = new System.Text.StringBuilder(16384);
                bool first = true;
                sb.Append("{");
                void Key(string k) { sb.Append(first ? "\n  \"" : ",\n  \""); first = false; sb.Append(k).Append("\": "); }
                void Num(string k, float v) { if (float.IsNaN(v) || float.IsInfinity(v)) return; Key(k); sb.Append(F(v)); }
                void Str(string k, string v) { if (string.IsNullOrEmpty(v)) return; Key(k); sb.Append('"').Append(Esc(v)).Append('"'); }
                void Bit(string k, bool v) { Key(k); sb.Append(v ? "true" : "false"); }
                void Raw(string k, string json) { Key(k); sb.Append(json); }
                // Private serialized float, read by name — the only per-field reflection here.
                void NumRef(string k, object o, string field) => Try(() =>
                {
                    var t = HarmonyLib.Traverse.Create(o).Field(field);
                    if (t.FieldExists()) Num(k, t.GetValue<float>());
                });

                // --- provenance (plan §5.1): which mod, which build, which game, which capture ---
                Str("modVersion", WTMouseAimPlugin.PluginVersion);
                Try(() => Str("modRevision", BuildRevision()));
                Try(() => Str("gameVersion", Application.version));
                Num("timeScale", Time.timeScale);          // index-captures --check expects game/wall = this
                Num("fixedDeltaTime", Time.fixedDeltaTime);
                Str("session", WTMouseAimPlugin.SessionId);
                Num("run", WTMouseAimPlugin.RunIndex);
                Num("rec", _recIndex);
                Str("csv", System.IO.Path.GetFileName(csvPath));
                Str("utc", System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ",
                    System.Globalization.CultureInfo.InvariantCulture));

                // --- identity: pilotType replaces every archetype heuristic (research-A §1) ---
                Try(() =>
                {
                    var d = ac.definition;
                    if (d == null) return;
                    Str("unitName", d.unitName); Str("jsonKey", d.jsonKey);
                    Str("code", d.code); Str("definitionName", d.name);

                    // THE PUBLISHED SPEED ENVELOPE, in m/s (v0.92). Until now no capture could
                    // answer "could this airframe fly the entry condition it was given?" from its
                    // own artifacts — the exact question the v0.92 pre-spawn refusal asks, and the
                    // one an unflyable lane's capture looks innocent under.
                    //
                    // Separate key names from the `maxSpeed` written below ON PURPOSE: that one is
                    // `aircraftParameters.maxSpeed`, which is a NORMALIZER (`aircraft.speed /
                    // maxSpeed`, decompile `AutopilotHelo.AutoAim`) reading a flat 600 for every fast jet, not a
                    // Vmax. Two different quantities must never share a key.
                    // `aircraftInfo` is the encyclopedia's display block and is in KM/H at every use
                    // site in the game (`CameraCockpitState.EnterState`, `EncyclopediaBrowser.DisplayUnitInfo`) — converted here so the sidecar stays
                    // one unit throughout.
                    var ad = d as AircraftDefinition;   // `Unit.definition` is a UnitDefinition
                    if (ad == null || ad.aircraftInfo == null) return;
                    Num("infoStallSpeed", ad.aircraftInfo.stallSpeed / 3.6f);   // `AircraftInfo.stallSpeed`
                    Num("infoMaxSpeed",   ad.aircraftInfo.maxSpeed   / 3.6f);   // `AircraftInfo.maxSpeed`
                    // Free (same block) and recorded for completeness, but read it as ADVISORY: its
                    // sibling `emptyWeight` is documented template junk — 10700 shared by three
                    // airframes, 5200 by three more (AIRFRAMES.md trap 3) — so this block's masses
                    // have not earned the trust `massKg` above has. Normalise by `massKg`.
                    Num("infoMaxWeight",  ad.aircraftInfo.maxWeight);
                });
                Try(() => { if (ac.pilots != null && ac.pilots.Length > 0 && ac.pilots[0] != null)
                                Str("pilotType", ac.pilots[0].pilotType.ToString()); });

                // --- mass / fuel / stores / thrust: the live state a bound must be normalised by ---
                // Did this replicate START bent? The dmgFrac column says when damage appeared WITHIN
                // a capture and cannot say the aircraft already had a part missing when the recorder
                // opened — which for a drone on its seventh replicate is the likelier case. Absent
                // (not 0) when the tracker cannot be read, like every other fail-soft key here.
                Try(() => { if (ac.partDamageTracker != null) Num("detachedRatioAtStart", ac.partDamageTracker.GetDetachedRatio()); });
                Try(() => Num("massKg", ac.GetMass()));           // whole aircraft (rb.mass is the root part only)
                Try(() => Num("fuelLevel", ac.GetFuelLevel()));   // 0..1
                Try(() => Num("fuelKg", ac.GetFuelQuantity()));
                Try(() => { if (ac.GetMaxThrust(out float mt)) Num("maxThrustN", mt); });
                Try(() =>
                {
                    // NO 0.35: Loadout.weapons -> Loadout.mounts (a Mount wraps a WeaponMount OR a cargo load;
                    // cargo stations have no WeaponMount and are skipped like an empty station).
                    if (ac.loadout == null || ac.loadout.mounts == null) return;
                    var lb = new System.Text.StringBuilder("[");
                    for (int i = 0; i < ac.loadout.mounts.Count; i++)
                    {
                        var w = ac.loadout.mounts[i].WeaponMount;
                        if (w == null) continue;                       // empty station
                        if (lb.Length > 1) lb.Append(", ");
                        lb.Append("{\"station\": ").Append(i)
                          .Append(", \"name\": \"").Append(Esc(string.IsNullOrEmpty(w.mountName) ? w.name : w.mountName))
                          .Append("\", \"mass\": ").Append(F(w.mass))
                          .Append(", \"emptyMass\": ").Append(F(w.emptyMass))
                          .Append(", \"drag\": ").Append(F(w.drag))
                          .Append(", \"emptyDrag\": ").Append(F(w.emptyDrag)).Append("}");
                    }
                    lb.Append("]");
                    Raw("loadout", lb.ToString());
                });

                // --- the devs' own capability table + the buffet schedule ---
                Try(() =>
                {
                    var p = ac.GetAircraftParameters();
                    if (p == null) return;
                    Num("aircraftGLimit", p.aircraftGLimit);
                    Num("cornerSpeed", p.cornerSpeed);
                    Num("turningRadius", p.turningRadius);
                    Num("maxSpeed", p.maxSpeed);
                    Num("takeoffDistance", p.takeoffDistance);
                    Bit("verticalLanding", p.verticalLanding);
                    Num("PIDReferenceAirspeed", p.PIDReferenceAirspeed);
                    if (p.AoAEffects != null)
                    {
                        Num("buffetOnsetAlpha", p.AoAEffects.OnsetAlpha);
                        Num("buffetFullVolumeAlpha", p.AoAEffects.FullVolumeAlpha);
                    }
                });

                // --- wing/drag area: Clmax is useless for an n_max bound without S (plan §4) ---
                // Source is Aircraft's PRIVATE `partsWithAero` list, not a hierarchy scan. Parts
                // register themselves via RegisterAeroPart and a complex-physics aircraft is
                // multi-rigidbody, so GetComponentsInChildren finds only the root part — v0.69.0
                // shipped exactly that bug and reported aeroPartCount=1 / wingAreaTotal=2 for a
                // 18 t jet (needs S ~= 20 m^2 to hold level flight). The game's own aero job sums
                // these same parts: lift = Cl * 0.5*rho*v^2 * wingArea per part.
                Try(() =>
                {
                    var list = HarmonyLib.Traverse.Create(ac).Field("partsWithAero")
                                         .GetValue() as System.Collections.Generic.List<AeroPart>;
                    // Fall back to the (incomplete) scan rather than emitting nothing.
                    var parts = (list != null && list.Count > 0)
                              ? list.ToArray() : ac.GetComponentsInChildren<AeroPart>(true);
                    if (parts == null || parts.Length == 0) return;
                    float s = 0f, da = 0f;
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (parts[i] == null) continue;
                        s += parts[i].WingArea; da += parts[i].dragArea;
                    }
                    Num("wingAreaTotal", s); Num("dragAreaTotal", da); Num("aeroPartCount", parts.Length);
                    Str("aeroPartSource", (list != null && list.Count > 0) ? "partsWithAero" : "childScan");
                });

                // --- FBW authority. 15 public params (index map in research-A §5) + the private fields.
                // maxRollAngularVel is the one that matters most: the game's roll command is pinned at
                // 0.5*maxRollAngularVel regardless of speed, so it is a CLOSED-FORM roll-rate ceiling.
                Try(() =>
                {
                    var cf = ac.GetControlsFilter();
                    if (cf == null) return;
                    Try(() =>
                    {
                        var (enabled, pr) = cf.GetFlyByWireParameters();
                        Bit("fbwEnabled", enabled);
                        if (pr == null) return;
                        var pb = new System.Text.StringBuilder("[");
                        for (int i = 0; i < pr.Length; i++) { if (i > 0) pb.Append(", "); pb.Append(F(pr[i])); }
                        Raw("fbwParameters", pb.Append("]").ToString());
                        if (pr.Length > 2) { Num("maxPitchAngularVel", pr[1]); Num("fbwCornerSpeed", pr[2]); }
                    });
                    var fbw = cf.GetFlyByWire();
                    if (fbw != null)
                    {
                        NumRef("gLimitPositive", fbw, "gLimitPositive");
                        NumRef("alphaLimiter", fbw, "alphaLimiter");
                        NumRef("alphaLimiterStrength", fbw, "alphaLimiterStrength");
                        NumRef("maxRollAngularVel", fbw, "maxRollAngularVel");
                        NumRef("maxRollSpeed", fbw, "maxRollSpeed");
                    }
                    // Rotorcraft never run the base FlyByWire — HeloControlsFilter overrides Filter and
                    // uses a private nested heloFlyByWire, so its rate ceilings need Traverse (as the
                    // v0.58 probe does). Without these the rotorcraft cells have no rate bound at all.
                    Try(() =>
                    {
                        if (!(cf is HeloControlsFilter hcf)) return;
                        object hfbw = HarmonyLib.Traverse.Create(hcf).Field("heloFlyByWire").GetValue();
                        if (hfbw == null) return;
                        NumRef("heloGLimit", hfbw, "gLimit");
                        var mav = HarmonyLib.Traverse.Create(hfbw).Field("maxAngularVel");
                        if (mav.FieldExists())
                        {
                            Vector3 m = mav.GetValue<Vector3>();   // x=pitch, y=yaw, z=roll (rad/s per unit stick)
                            Raw("heloMaxAngularVel", $"[{F(m.x)}, {F(m.y)}, {F(m.z)}]");
                        }
                    });
                });

                // --- tilt / nozzle travel (VTOL, tiltwing, STOVL) ---
                Try(() =>
                {
                    var wg = ac.GetComponentInChildren<IWingAngleGauge>(true);
                    if (wg == null) return;
                    Num("wingAngleDeg", wg.GetWingAngle());
                    Num("wingAngleMinDeg", wg.GetLowerAngleLimit());
                    Num("wingAngleMaxDeg", wg.GetUpperAngleLimit());
                });
                Try(() =>
                {
                    var ng = ac.GetComponentInChildren<INozzleGauge>(true);
                    if (ng != null) Num("nozzleAngleDeg", ng.GetNozzleAngle());
                });

                // --- sampled lift/drag curves: the ONLY clean source of Clmax and the stall break.
                // Evaluate() takes RADIANS and its alpha is the game's per-part airfoil frame
                // (alpha = Atan2(vLocal.y, vLocal.z)) — the NEGATION of the HUD/mod AoA sign. Recorded
                // raw; the offline scorer applies the sign. All airfoils are dumped (wing/tail/fuselage
                // each have their own) — the consumer picks, the mod does not guess which is "main".
                Try(() =>
                {
                    var p = ac.GetAircraftParameters();
                    if (p == null || p.airfoils == null || p.airfoils.Length == 0) return;
                    var ab = new System.Text.StringBuilder("[");
                    for (int d = AlphaLoDeg; d <= AlphaHiDeg; d++) { if (d > AlphaLoDeg) ab.Append(", "); ab.Append(d); }
                    Raw("airfoilAlphaDeg", ab.Append("]").ToString());

                    var fb = new System.Text.StringBuilder("[");
                    for (int i = 0; i < p.airfoils.Length; i++)
                    {
                        var af = p.airfoils[i];
                        if (af == null || af.liftCoef == null || af.dragCoef == null) continue;
                        if (fb.Length > 1) fb.Append(",");
                        fb.Append("\n    {\"name\": \"").Append(Esc(af.name)).Append("\", \"cl\": [");
                        for (int d = AlphaLoDeg; d <= AlphaHiDeg; d++)
                        { if (d > AlphaLoDeg) fb.Append(", "); fb.Append(F(af.liftCoef.Evaluate(d * Mathf.Deg2Rad))); }
                        fb.Append("], \"cd\": [");
                        for (int d = AlphaLoDeg; d <= AlphaHiDeg; d++)
                        { if (d > AlphaLoDeg) fb.Append(", "); fb.Append(F(af.dragCoef.Evaluate(d * Mathf.Deg2Rad))); }
                        fb.Append("]}");
                    }
                    Raw("airfoils", fb.Append("\n  ]").ToString());
                });

                sb.Append("\n}\n");
                System.IO.File.WriteAllText(path, sb.ToString());
                WTMouseAimPlugin.Log.LogInfo($"[rec] airframe sidecar -> {path}");
            }
            catch (System.Exception e)
            {
                // The recording itself is unaffected — the sidecar is a bonus artifact, not a dependency.
                WTMouseAimPlugin.Log.LogWarning($"[rec] airframe sidecar failed ({path ?? "<no path>"}): {e.Message}");
            }
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Anomaly file (v0.44). The always-on companion to the maneuver recorder: a dedicated, session-scoped
    // file (mouseaim-anomalies-<session>.log next to LogOutput.log) that collects ONLY the [anomaly] and
    // [anomaly:trail] lines, separated from the noisy shared BepInEx log so a session's misbehaviours can
    // be read on their own. Opens lazily on the first anomaly while flying and stays open (AutoFlush, so
    // nothing is lost) for the rest of the session; the OS closes the handle on quit. Each line is also
    // tagged with the session id (header) + active control law + the recording it belongs to (in Anomaly),
    // so it cross-references the CSV and the BepInEx config log. All IO guarded — never throws into the loop.
    internal static class AnomalyLog
    {
        private static System.IO.StreamWriter _w;
        private static string _path;
        private static bool   _failed; // give up after a failure rather than retry every anomaly

        private static void EnsureOpen()
        {
            if (_w != null || _failed) return;
            try
            {
                string dir  = BepInEx.Paths.BepInExRootPath; // folder that holds LogOutput.log
                // v0.63: same self-identifying scheme as the recordings (version + run index) so the whole
                // artifact set for one boot sorts and greps together.
                string name = $"mouseaim-anomalies-{WTMouseAimPlugin.RunTag}-{WTMouseAimPlugin.SessionId}.log";
                _path = System.IO.Path.Combine(dir, name);
                _w = new System.IO.StreamWriter(_path, true) { AutoFlush = true }; // append: one file per session
                _w.WriteLine($"# mouseaim anomalies  v{WTMouseAimPlugin.PluginVersion}  run=R{WTMouseAimPlugin.RunIndex}"
                           + $"  session={WTMouseAimPlugin.SessionId}");
                _w.WriteLine(WTMouseAimPlugin.Inv($"# opened {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}  t={Time.time:0.000}"));
                WTMouseAimPlugin.Log.LogInfo($"[anomaly] file -> {_path}");
            }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[anomaly] could not open anomaly file: {e.Message}");
                _failed = true;
                try { _w?.Dispose(); } catch { /* ignore */ }
                _w = null;
            }
        }

        // Append one already-formatted [anomaly]/[anomaly:trail] line. The caller still writes its own
        // BepInEx warning; this only mirrors it to the dedicated file. A failure disables the file for the
        // session (the BepInEx line keeps working) rather than retrying every event.
        public static void Write(string line)
        {
            EnsureOpen();
            if (_w == null) return;
            try { _w.WriteLine(line); }
            catch (System.Exception e)
            {
                WTMouseAimPlugin.Log.LogWarning($"[anomaly] file write failed, disabling: {e.Message}");
                _failed = true;
                try { _w?.Dispose(); } catch { /* ignore */ }
                _w = null;
            }
        }
    }
}
