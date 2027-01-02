using BepInEx.Configuration;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    internal enum FlightPreset { Cruise, Default, Dogfight }

    // ---------------------------------------------------------------------------------------------
    // Live-tunable config (BepInEx.ConfigurationManager can edit these in-game with F1).
    internal static class Cfg
    {
        public static ConfigEntry<bool>  Enabled;
        internal static bool On => Enabled.Value && !PilotPlayerStatePatch.Broken; // what every consumer asks: switched on, and not stopped by an error
        public static ConfigEntry<KeyCode> ToggleKey; // master enable/disable hotkey (default F10)
        public static ConfigEntry<bool>    PresetButtons;
        public static ConfigEntry<KeyCode> CruisePresetKey;
        public static ConfigEntry<KeyCode> DefaultPresetKey;
        public static ConfigEntry<KeyCode> DogfightPresetKey;
        public static ConfigEntry<bool>    TuningGuideInfo;
        public static ConfigEntry<bool>  ShowOverlay;
        public static ConfigEntry<bool>  ShowDebugHud; // show the diagnostic text readouts (off = clean reticle-only HUD)
        public static ConfigEntry<bool>  DebugLogging; // periodic BepInEx-log dump of mouse/aim/chase state (verbose)
        public static ConfigEntry<bool>  AnomalyLogging; // event-only log: fires one line when a command misbehaves
        public static ConfigEntry<bool>  CursorLogging;  // focused [cursor] transition log: our cursor state vs the game's CursorManager cache
        public static ConfigEntry<bool>  GLocFadeEnabled;  // full-screen grey-out as the pilot approaches G-LOC
        public static ConfigEntry<float> GLocFadeOnset;    // pilotStrength at which darkening begins (higher = earlier)
        public static ConfigEntry<float> GLocFadeMaxAlpha; // darkness reached at full G-LOC (1 = fully black)
        public static ConfigEntry<float> MouseSensitivity; // degrees of aim offset per unit of mouse delta
        public static ConfigEntry<float> MouseSmoothing;   // 0..1 one-pole smoothing on the mouse delta
        public static ConfigEntry<float> MaxAimAngle;      // cone half-angle (deg) the marker is clamped within
        public static ConfigEntry<float> AimDistance;      // metres ahead the aim point is placed (projection only)
        public static ConfigEntry<bool>  InvertPitch;
        public static ConfigEntry<KeyCode> RecentreKey;    // puts the marker back on the nose (default unbound)
        public static ConfigEntry<bool>  ZoomSlowdown;     // scale the mouse by the zoom (AimRig.Sens)
        public static ConfigEntry<bool>  TargetReticleFollowsAim; // targets are picked around the marker, not the screen centre (TargetReticlePatch)
        public static ConfigEntry<bool>  TurretsFollowAim; // third person: hand-aimed turrets follow the marker (AimRig.PointTurrets)
        public static ConfigEntry<bool>  AirbrakeOnly;     // ... and leaves the engine running (AirbrakeOnlyPatch)
        public static ConfigEntry<bool>  BrakeKeyAirbrake; // the game's Brake key opens the airbrakes in the air (BrakeKeyPatch)
        public static ConfigEntry<float> AimCircleSize;    // 1 = 26 px across at 1080p; scales up with the screen
        public static ConfigEntry<Color> AimCircleColor;   // alpha is the opacity
        public static ConfigEntry<bool>  AimLine;          // line from the nose cross to the marker
        public static ConfigEntry<bool>  PlaneSymbol;      // the nose cross drawn as wings + fin, showing bank

        // --- Chase law (writes flight controls). Per-axis gains may be negative to flip a sign.
        // (v0.65: the ControlLawMode/ControlLawKey A/B switch was removed — one fixed-wing law now.
        // A stale cfg holding those keys is ignored: BepInEx never binds them, so the orphan lines
        // are left untouched and unread — same fail-soft as the removed Legacy/BankToTurn enum values.)
        public static ConfigEntry<bool>  WriteControl;        // actually drive the stick (off = overlay only)
        public static ConfigEntry<bool>  ControlRotorcraft;   // fly collective aircraft (helis/hover-VTOLs) too, not just fixed-wing
        public static ConfigEntry<float> PitchYawSensitivity; // base chase gain on the body-frame aim direction
        public static ConfigEntry<float> ChaseDamping;        // derivative damping on the nose's rotation rate
        public static ConfigEntry<float> RollDamping;         // derivative damping on the roll rate (anti bank-wobble)
        public static ConfigEntry<float> RollRateSmoothing;   // sec: low-pass time constant on rollRate feeding the damping term (anti high-speed roll PIO)
        public static ConfigEntry<float> RollGain;            // roll output scale (negative flips roll direction)
        public static ConfigEntry<float> PitchGain;           // pitch output scale (negative flips)
        public static ConfigEntry<float> YawGain;             // yaw/rudder output scale (negative flips)
        public static ConfigEntry<float> OutputSlew;          // max stick units/sec (anti-jerk rate limit)
        public static ConfigEntry<float> MaxBankAngle;        // deg: cap on the bank-angle servo's commanded bank
        public static ConfigEntry<float> RollPitchCoordination;// 0..1 gate pitch pull by lift-vector alignment (roll-then-pull)
        public static ConfigEntry<float> AlignAngle;          // deg above which roll-to-align is full (knee of the bigTurn ramp)
        public static ConfigEntry<float> TurnYawScale;        // 0..1 yaw authority fraction during a big turn
        public static ConfigEntry<float> PitchBrake;          // extra rate damping near the target (anti-overshoot)
        public static ConfigEntry<float> AuthorityRamp;       // engage/disengage blend speed (1/sec)
        public static ConfigEntry<bool>  ManualOverride;      // let the stick/keyboard/pedals override the chase per-axis
        public static ConfigEntry<bool>  ManualReorients;     // manual input re-seeds the aim marker to the nose (release holds the NEW heading, not the old aim)
        public static ConfigEntry<float> ManualHandoffTime;   // >0: any input fully disables the instructor on ALL axes until this many sec after the last input (global hard handoff)
        public static ConfigEntry<float> ManualHandoffAimTime; // hold time used instead of ManualHandoffTime while AIMING (RMB/free-look NOT held): instructor resumes toward the untouched marker this many sec after release
        public static ConfigEntry<float> ManualReturnTime;    // sec for an axis to ease back to mouse-aim after release
        public static ConfigEntry<float> ManualDeadzone;      // how far a manual axis must move before it counts as input
        public static ConfigEntry<bool>  RightClickFreeze;    // hold RMB to freeze the reticle + free-look (both views)

        // --- Fine capture (the last few degrees). Log-confirmed v0.22: inside ~5deg the residual is
        // almost pure azimuth with the wings level — roll blends to wings-level, yaw P-term is ~0.05
        // stick, and the heading error decays with a ~6 s time constant ("never quite aligns").
        public static ConfigEntry<float> FineAngle;           // deg: cone inside which the fine-capture aids ramp in
        public static ConfigEntry<float> FineGainBoost;       // extra proportional gain at zero offset (0 = off)
        public static ConfigEntry<float> FineBankGain;        // deg of target bank per deg of azimuth error (the bank-servo gain)
        public static ConfigEntry<float> FineBankDeadzone;    // deg of azimuth error below which the bank servo commands ZERO bank (anti fine-cone roll wobble)

        // --- Fine integrator (kills the steady-state residual the FBW rate-command leaves; v0.24).
        // The game's FlyByWire reads our pitch/yaw as a commanded ANGULAR RATE and PID-tracks it, so a
        // pure-proportional outer loop asymptotes and parks a fraction of a degree short. A small leaky,
        // clamped integrator on the aim error (fine regime only) winds in the bias needed to land on it.
        public static ConfigEntry<float> FineIntegralGain;    // Ki: integrator wind-in rate (0 = off)
        public static ConfigEntry<float> FineIntegralLeak;    // 1/s: bleed toward zero (anti-windup)
        public static ConfigEntry<float> FineIntegralCap;     // max stick units the integrator may add per axis

        // --- Measured-reactive bank-and-pull assist (v0.35). When the rudder is empirically failing to
        // move the heading (low measured yaw effectiveness — happens at high speed / on draggy airframes),
        // the instructor shifts a side correction into bank-and-pull instead of leaning on the weak rudder.
        public static ConfigEntry<bool>  YawAssistEnabled;    // master on/off for the reactive assist
        public static ConfigEntry<float> YawAssistStrength;   // 0..1 overall scale of the assist
        public static ConfigEntry<float> YawAssistResponse;   // sec: low-pass time constant on the yaw-weakness estimate
        public static ConfigEntry<float> CoordPullGain;       // 0..1 coordinating-pull authority (the "pitch into the bank")
        public static ConfigEntry<float> CoordPullCap;        // 0..1 cap on the coordinating-pull stick
        public static ConfigEntry<float> BankAuthGain;        // bank-gain boost per unit assist (steep banks when yaw weak)
        public static ConfigEntry<float> YawWeakFade;         // 0..1 how far the rudder fades out as the assist rises
        public static ConfigEntry<float> AssistTurnRateGain;  // 1/s: turn-rate-targeted bank (self-scales the loaded bank with airspeed)
        public static ConfigEntry<float> CoordPullReleaseAngle;// deg: error cone inside which the coordinating pull eases off
        public static ConfigEntry<float> TurnLeadTime;        // s: anticipatory lead on the turn-rate bank command (v0.51 death-wobble fix)
        // v0.55: AssistOffPitchScale (v0.51's flat 0.5 pitch cut while flight-assist is OFF) was DELETED.
        // The decompiled FBW law showed assist-off changes NOTHING above ~1.2x corner-speed dynamic
        // pressure, so the flat cut just halved high-speed assist-off turns ("3x slower" reports); the
        // ChaseController FBW probe now reads the per-airframe params and normalizes pitch exactly.
        public static ConfigEntry<float> BankSlewRate;        // deg/s: rate limit on EvolvedLegacy's bank target (v0.54 anti-relay)
        // v0.99.1: RelativeTurnLead (v0.83) was DELETED — knob and branch, not defaulted-off. R39-D swept it
        // 8 lanes x n=8 and it moved the standing error 0.2-3.8% against a 0.1-4.7% null contrast, so the
        // A/B is spent; the lead is now unconditionally the relative (true-derivative) rate the default flew.
        // An old cfg line with that key is simply ignored, exactly as BankToTurnVmin's was in v0.60.
        public static ConfigEntry<bool>  IntegralStallGate;     // v0.83: wind the fine integrator on error PERSISTENCE, not error magnitude (A/B lever; default OFF since v1.0.10, R91/L46)
        public static ConfigEntry<bool>  BelowAlignSuppress;    // v0.85: below-nose roll-to-align suppression keyed to ROLL-INVARIANT belowness (A/B lever)
        public static ConfigEntry<bool>  AoaSchedFloorRelative; // #45: terminate the AoA schedule relative to the PROBED envelope, not at an absolute 0.3 (A/B lever)
        public static ConfigEntry<bool>  LeadFloorContinuous;   // #14: the turn-lead floor as a smooth asymptote instead of a hard clamp corner (A/B lever)
        public static ConfigEntry<bool>  PitchEffRelax;         // relax _pitchEff toward 1 while the measuring gate is CLOSED, instead of latching (A/B lever)
        public static ConfigEntry<bool>  RollLearnPeak;         // learn the roll response from the peaks of rate and stick, not from one instant (A/B lever, default on)
        public static ConfigEntry<bool>  SteadyRudder;          // the rudder fade of slow rollers goes by the roll rate of a held stick (A/B lever; harmless on drones, B156, the gain is unproven)
        public static ConfigEntry<bool>  HeliYawTrim;           // helicopters in fast flight: pedal against the game's own pull into the airflow (A/B lever, default on)
        public static ConfigEntry<bool>  HeliBankLead;          // helicopters in fast flight: roll out of a turn as early as this aircraft needs (A/B lever, B155)
        public static ConfigEntry<bool>  HeliYawBrake;          // helicopters in the hover: brake the turn by the distance the nose needs to stop (A/B lever, default on)
        public static ConfigEntry<bool>  NozzleGuard;           // jump jets on their engines: the alpha guard only counts what the wing carries (A/B lever, default on)
        public static ConfigEntry<bool>  HeliPitchLaw;          // helicopters: pitch stick in the game's units + the turn's own pitch rate (A/B lever, default on)
        public static ConfigEntry<bool>  SteadyMarkerRate;      // smooth the marker's own speed over 1 s instead of 0.35 s (A/B lever, default on)
        public static ConfigEntry<bool>  CoordPullFlownBank;    // size the coordinating pull off the bank flown, not the target (A/B lever, backlog #84)
        public static ConfigEntry<bool>  UsageStats, UsageAsked, UsageMore, UsageMoreAsked, FlightSamples, FlightAsked; public static ConfigEntry<int> FlightTerms; // UsageStats.cs; the reset button leaves section Privacy alone
        public static ConfigEntry<KeyCode> FeltWrongKey;
        public static ConfigEntry<bool>  LiftVectorLaw;         // one lift vector drives roll and pitch, instead of the bank/pull/suppressor/align channels (A/B lever, #82)
        public static ConfigEntry<bool>  CrashProtection;       // the new flight model levels the wings when it is about to hit the ground (A/B lever)
        public static ConfigEntry<float> CrashProtectionSeconds; // how early, in seconds to spare
        public static ConfigEntry<float> LiftVectorPushG;       // how many g the lift-vector law may push (its negative-g limit)
        public static ConfigEntry<bool>  PitchTurnFeedForward;  // ask the FBW for the pitch rate of a level turn at the bank flown (A/B lever, L51)
        public static ConfigEntry<bool>  CoordPullLiftSide;     // no coordinating pull while the target is below the wing plane (A/B lever, backlog #82/#84, L51/L52)
        public static ConfigEntry<bool>  PitchRateFeedForward;  // feed the marker's body-pitch rate forward as an FBW rate request (A/B lever; ON in v1.0.8 only, OFF again since v1.0.9)
        public static ConfigEntry<bool>  BelowSuppressClosureGate; // #82: release the below-nose suppressor when its pushover stops closing (A/B lever)
        public static ConfigEntry<bool>  PitchTrueIntegral;     // YawTrueIntegral v4 on the pitch axis, body frame (A/B lever)
        public static ConfigEntry<bool>  YawTrueIntegral;       // #81: the yaw fine integrator stops leaking (and winds faster) inside the fine cone (A/B lever)
        // 2026-12-21: MarkerRateFeedForward (v0.78) and AlignRateLead (v0.85) were DELETED, knob and branch,
        // both hard-wired ON (their shipped default). Their A/Bs are spent (R39-D, ledger D13; A2) and an old
        // cfg line with either key is simply ignored, as RelativeTurnLead's was in v0.99.1.

        // --- Shared bank-target airspeed floor (v0.60, was BankToTurnVmin): the V floor in the
        // atan(omega*V/g) bank math, used at both lockstep sites (Apply's shared bankTR and
        // EvolvedLegacy) so low-speed/hover stays sane.
        public static ConfigEntry<float> BankSpeedFloor;      // m/s: airspeed floor in atan(omega*V/g)

        // --- EvolvedLegacy law: knob for the final-leg align-hold. All other law gains reuse
        // the existing Control/Assist binds.
        public static ConfigEntry<float> EvolvedAlignHoldDeg; // deg: |azErr| below which the align-hold releases (leveling is allowed)

        // --- Hover / "flown-like-a-helicopter" regime (v0.43, EvolvedLegacy only). On collective aircraft
        // (takeoffDistance==0) the bank-to-turn math degenerates at low forward speed, so a regime blend
        // (heliBlend) ramps the law from bank-to-turn -> yaw-to-point as forward speed drops: bank is
        // suppressed (roll becomes a wings-leveler) and yaw authority is raised so the tail rotor swings
        // the nose. Forced fully on while the game's AutoHover is engaged.
        public static ConfigEntry<float> HeliForwardSpeed; // m/s: at/above this forward speed a collective aircraft is full fixed-wing (heliBlend=0)
        public static ConfigEntry<float> HeliHoverSpeed;   // m/s: at/below this forward speed it's full yaw-to-point hover (heliBlend=1)
        public static ConfigEntry<float> HeliYawScale;     // yaw-authority multiplier blended in at full hover so yaw can point the nose

        // --- Maneuver recorder (v0.35): a hotkey dumps a bounded high-rate CSV of the control state so a
        // problem can be captured cleanly across aircraft and the assist calibrated against real data.
        public static ConfigEntry<KeyCode> RecordKey;         // start/stop the CSV capture (default F8)
        public static ConfigEntry<float>   RecordRateHz;      // samples per second written to the CSV

#if HARNESS   // harness config is compiled out of the public build (no F1 entries)
        // --- Scenario player (M1 of plans/instructor-feedback-loop.md): hotkey-gated test cards that
        // drive the AIM DEMAND (never the law) so a maneuver can be re-flown identically against a
        // later build. Idle unless a key is pressed. The per-card enable checkboxes are bound by
        // ScenarioPlayer.BindCards into the "Scenario Cards" section, one per card.
        public static ConfigEntry<KeyCode> ScenarioRunKey;    // start/stop a suite of enabled cards
        public static ConfigEntry<KeyCode> ScenarioRecordKey; // start/stop recording a card from your own flying
        public static ConfigEntry<KeyCode> ScenarioAbortKey;  // panic key: stop whatever card is running
        public static ConfigEntry<KeyCode> ScenarioEntryKey;  // put the aircraft on condition, without running
        public static ConfigEntry<string>  ScenarioCardSet;   // non-empty overrides the checkboxes (scripted runs)
        public static ConfigEntry<string>  ScenarioBatchQueue; // ';'-separated ScenarioCardSet values, one FLEET each
        public static ConfigEntry<bool>    ScenarioForceEntry; // set speed/alt/attitude at card start instead of refusing
        public static ConfigEntry<float>   ScenarioEntryFuel;  // fuel ratio pinned at card start (mass control); <=0 leaves it alone
        public static ConfigEntry<float>   ScenarioThrottle;   // throttle held for the whole card (cruise, deliberately not full)
        public static ConfigEntry<int>     ScenarioRepeat;     // replicate count: the whole selection, flown back to back
        public static ConfigEntry<string>  ScenarioArmToggle;  // v0.84: name of a bool knob to alternate ABBA across replicates (A/B arm)

        // --- Test drone (v0.81, phase 1 of the uncrewed harness): spawn/fly/despawn aircraft nobody is
        // sitting in, so a card suite can run unattended and N replicates can fly side by side.
        // Entirely inert unless DroneEnabled is ticked — the hotkeys are not even read while it is off.
        public static ConfigEntry<bool>    DroneEnabled;     // master on/off for the whole harness
        public static ConfigEntry<KeyCode> DroneSpawnKey;    // launch DroneCount drones, DroneStaggerSec apart
        public static ConfigEntry<KeyCode> DroneDespawnKey;  // remove every live drone + cancel a pending launch
        public static ConfigEntry<string>  DroneAirframe;    // Encyclopedia jsonKey(s), comma list = one per lane
        public static ConfigEntry<float>   DroneSpawnAlt;    // m MSL (datum frame — same as a card's startAlt)
        public static ConfigEntry<float>   DroneAltDeckM;    // v0.99: >0 splits the fleet over two decks, SpawnAlt +- half this
        public static ConfigEntry<float>   DroneSpawnSpeed;  // m/s at spawn
        public static ConfigEntry<int>     DroneCount;       // how many one key press launches
        public static ConfigEntry<float>   DroneStaggerSec;  // gap between consecutive launches

        public static ConfigEntry<KeyCode> BlindKey;         // blind comparison: start a pair, then swap its two sides
        public static ConfigEntry<KeyCode> SandboxKey;       // put ME airborne (place current aircraft, or spawn one)
        public static ConfigEntry<string>  SandboxAirframe;  // jsonKey to spawn when not already in an aircraft
        public static ConfigEntry<float>   SandboxAlt;       // altitude for the above
        public static ConfigEntry<float>   SandboxSpeed;     // airspeed for the above

#endif
        // --- Fly Level autopilot (v0.24): toggle a key to hold wings-level + nose-on-horizon at the
        // heading captured when you pressed it. Ignores the reticle; a stick nudge or re-press releases it.
        public static ConfigEntry<bool>    FlyLevelEnabled;   // master on/off for the feature
        public static ConfigEntry<KeyCode> FlyLevelKey;       // toggle key (default F7)

        // --- Anomaly logging thresholds (v0.25): how far past "fine" a miss must go before the
        // event-only logger flags it. Sensitivity knobs so the log stays quiet in normal flight.
        public static ConfigEntry<float> AnomalyOvershootDeg; // deg the nose must rebound past its closest approach
        public static ConfigEntry<float> AnomalyOverRollDeg;  // deg actual bank may exceed the servo's target before flagging
        public static ConfigEntry<float> AnomalyLowSpeed;     // m/s below which yaw-wag (low-speed nose wander) is flagged
        public static ConfigEntry<float> AnomalyWobbleSpeed;  // m/s above which roll limit-cycle (high-speed bank wobble) is flagged
        public static ConfigEntry<bool>  AnomalyContext;      // dump a recent-frame trail line with each anomaly

        // --- Cockpit camera follow.
        public static ConfigEntry<bool>  CameraFollow;        // smoothly look toward the marker
        public static ConfigEntry<float> CameraFollowAmount;  // 0..1 fraction of the marker offset to look toward
        public static ConfigEntry<float> CameraFollowSmoothing;// seconds-ish smoothing (higher = lazier)
        public static ConfigEntry<float> CameraPitchOffset;   // 3p: deg the view is pitched down off the aim direction
        public static ConfigEntry<float> OrbitAimSmoothing;   // 3p: view-direction smoothing rate (1/s, higher = snappier)
        public static ConfigEntry<float> HorizonDeadzoneDeg;  // 3p: half-width of the no-horizon-level band at the pole (hysteresis)
        public static ConfigEntry<float> FreeLookReturnTime;  // 3p: seconds to ease the view back to the flight dir on release
        public static ConfigEntry<float> CameraDistanceOffset;// 3p: extra orbit distance (units of radius); + = farther back, - = closer/in front
        public static ConfigEntry<float> CameraHeightOffset;  // 3p: extra height vs plane (units of radius); + = higher, - = lower
        public static ConfigEntry<float> CameraSideOffset;    // 3p: lateral shift (units of radius); + = right of plane, - = left

        // --- "I broke it, fix it please" reset button (drawn as a real button in the F1 menu).
        public static ConfigEntry<bool>  ResetToDefaults;
        private static ConfigFile        _file;               // kept so the reset can walk every entry

        // =========================================================================================
        // F1 IS FOR THE OPERATOR; THE CARD IS FOR THE EXPERIMENT (v1.0.2).
        //
        // Every knob that decides WHAT A RUN MEASURES — the roster, the fleet size, the entry state,
        // the decks, the throttle, the mass, the replicate and A/B schedule — is now declared on the
        // test card and the card WINS (see ScenarioPlayer's CARD-OWNS region). Presenting those in the
        // F1 panel as things to set per run is what produced the two defects this release closes:
        // `hs-hold` needing DroneAltDeckM = 3000 against a live 0, and batch R41's whole rotorcraft
        // verdict invalidated by HeliForwardSpeed/HeliHoverSpeed sitting at stale v0.43 values that no
        // card declared. A card whose meaning depends on unstated F1 state is not a repeatable
        // experiment.
        //
        // DEMOTED, NOT DELETED, and the distinction is load-bearing three ways:
        //   1. the bind is what a card's `config[]` PINS — delete the entry and the override channel
        //      has nothing to resolve against (`ResolveEntry` returns null and the pin is skipped);
        //   2. it is still the fallback for a spawn with NO card selected, which is a real thing to
        //      do while setting up;
        //   3. it is still the shipped DEFAULT a migrated card declares, so deleting it would delete
        //      the definition of "what these cards used to inherit".
        // What changes is that F1 no longer offers them at eye level: `IsAdvanced` folds them behind
        // ConfigurationManager's "Advanced settings" tick, and the description says who owns them.
        //
        // KEPT AT EYE LEVEL — the true operator controls, none of which change what is measured:
        // the master enables (DroneEnabled), every hotkey, the logging/HUD switches, and the two that
        // select WHICH card runs (ScenarioCardSet, ScenarioBatchQueue) plus the per-card checkboxes.
        private static readonly ConfigurationManagerAttributes CardOwned =
            new ConfigurationManagerAttributes { IsAdvanced = true };

        // Prefix, so the ownership shows in the tooltip as well as in the panel's fold state.
        private const string Owned =
            "DEFAULT ONLY — THE TEST CARD OWNS THIS (v1.0.2). Editing it here changes nothing about any "
            + "run whose card declares it; it applies only to a spawn with NO card selected. To set it "
            + "for a run, declare it in that card's `config[]` array (F1 > 'Scenario Cards' > hover the "
            + "card to read everything it declares). ";

        // F1 DISPLAY (v1.0.7) — display-only. Category/Order/DispName/IsAdvanced never touch the
        // Section/Key that a cfg line, a card pin or an A/B arm resolves against, so no saved value moves.
        // The public build shows players six categories plus one folded "internals" category; the harness
        // build gets null tags and stays the section-per-heading menu the operator docs describe.
        // New player knob: Ui(category, position) + a plain one- or two-sentence tooltip, no history.
        // New law / lever / log-threshold knob: `Internal + "..."` description + the shared `Dev` tag.
        private const string MouseAimCat = "1 · Mouse Aim", FlightCat = "2 · Flight", CameraCat = "3 · Camera",
                             HudCat = "4 · HUD", DiagCat = "5 · Diagnostics";
#if HARNESS
        private static ConfigurationManagerAttributes Ui(string cat, int pos, bool adv = false, string name = null) => null;
        private static readonly ConfigurationManagerAttributes Dev = null;
        private const string Internal = "";
#else
        // Order sorts DESCENDING in ConfigurationManager, so a top-to-bottom position is negated.
        private static ConfigurationManagerAttributes Ui(string cat, int pos, bool adv = false, string name = null) =>
            new ConfigurationManagerAttributes { Category = cat, Order = -pos, IsAdvanced = adv ? true : (bool?)null, DispName = name };
        private static readonly ConfigurationManagerAttributes Dev =
            new ConfigurationManagerAttributes { Category = "6 · Developer internals (leave alone)", IsAdvanced = true };
        private const string Internal =
            "DEVELOPER INTERNAL: leave this at its default. It is part of the tuned control law or the "
            + "test instruments; changing it makes the mod fly worse, not better, and makes bug reports "
            + "unreadable. 'I broke it, fix it please' restores it. Developer notes follow. ";
#endif

        private static readonly Color CircleYellow = new Color(1f, 0.95f, 0.4f, 0.55f);

        public static void Bind(ConfigFile cf)
{
            // ---- PLAYER MENU (v1.0.7). Grouped by F1 category, in menu order: ConfigurationManager orders
            // categories by first appearance among the entries it shows, so every block here must stay
            // ABOVE the first Dev-tagged bind below. Section/Key are unchanged, so no saved value moves.
            // Tooltips are one or two plain sentences; engineering history lives in CHANGELOG.md.
            Enabled          = cf.Bind("General", "Enabled", true, new ConfigDescription(
                "Turns the whole mod on or off. Off means stock game controls, with no aim circle and no camera follow.",
                null, Ui(MouseAimCat, 1, name: "Mod enabled")));
            ToggleKey        = cf.Bind("General", "ToggleKey", KeyCode.F10, new ConfigDescription(
                "The key that turns the mod on or off in flight. A short on-screen message confirms the change.",
                null, Ui(MouseAimCat, 2)));
            PresetButtons    = cf.Bind("Presets", "Apply Preset", false, new ConfigDescription(
                "Click a button to apply a flight-handling preset immediately without touching your keybinds, camera offsets, or InvertPitch.",
                null, new ConfigurationManagerAttributes { Category = MouseAimCat, Order = -10, CustomDrawer = DrawPresetButtons, HideDefaultButton = true, HideSettingName = true }));
            CruisePresetKey  = cf.Bind("Presets", "CruisePresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the Cruise preset (smoother stick, 45° max bank).",
                null, Ui(MouseAimCat, 11, name: "Cruise preset key")));
            DefaultPresetKey = cf.Bind("Presets", "DefaultPresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the Default preset (balanced all-around tuning).",
                null, Ui(MouseAimCat, 12, name: "Default preset key")));
            DogfightPresetKey = cf.Bind("Presets", "DogfightPresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the Dogfight preset (snappier response, 85° max bank).",
                null, Ui(MouseAimCat, 13, name: "Dogfight preset key")));
            TuningGuideInfo  = cf.Bind("Presets", "Quick Tuning Reference", false, new ConfigDescription(
                "Quick reference for fixing wobbly/oscillating or twitchy/overshooting handling.",
                null, new ConfigurationManagerAttributes { Category = FlightCat, Order = -50, IsAdvanced = true, CustomDrawer = DrawTuningGuide, HideDefaultButton = true, HideSettingName = true }));
            MouseSensitivity = cf.Bind("Aim", "MouseSensitivity", 0.30f, new ConfigDescription(
                "How far the aim circle moves per mouse movement, and the view while you look around. Raise it for faster aiming, lower it for finer aiming.",
                new AcceptableValueRange<float>(0.01f, 2.0f), Ui(MouseAimCat, 3)));
            MouseSmoothing   = cf.Bind("Aim", "MouseSmoothing", 0.20f, new ConfigDescription(
                "Smooths out mouse jitter. 0 is raw and most responsive; above about 0.5 it feels smooth but laggy.",
                new AcceptableValueRange<float>(0f, 0.9f), Ui(MouseAimCat, 4)));
            InvertPitch      = cf.Bind("Aim", "InvertPitch", false, new ConfigDescription(
                "Flips the vertical mouse axis for the aim circle and the camera.",
                null, Ui(MouseAimCat, 5)));
            RightClickFreeze = cf.Bind("Control", "RightClickFreeze", true, new ConfigDescription(
                "Hold the right mouse button to freeze the aim circle and look around with the mouse. The plane keeps flying to the frozen point.",
                null, Ui(MouseAimCat, 6)));
            RecentreKey      = cf.Bind("Aim", "RecentreKey", KeyCode.None, new ConfigDescription(
                "Puts the aim circle back on the nose, so the plane stops turning. No key is set by default.",
                null, Ui(MouseAimCat, 7, name: "Recentre key")));
            ZoomSlowdown     = cf.Bind("Aim", "ZoomSlowdown", true, new ConfigDescription(
                "Slows the mouse down as you zoom in, so the aim circle crosses the screen at the same speed at any zoom.",
                null, Ui(MouseAimCat, 8, name: "Slower aim when zoomed in")));
            TurretsFollowAim = cf.Bind("Aim", "TurretsFollowAim", true, new ConfigDescription(
                "Third person: all turrets of the selected weapon point at the aim circle, or where you look during free look. A dot shows where each one points, green when it is on target. In the cockpit they follow your view, as in the stock game.",
                null, Ui(MouseAimCat, 9, name: "Turrets follow the aim")));
            TargetReticleFollowsAim = cf.Bind("Aim", "TargetReticleFollowsAim", true, new ConfigDescription(
                "The game's target reticle sits on the aim circle, so you select what you aim at. While you hold free-look it stays where it is on your screen, so you select what you look at.",
                null, Ui(MouseAimCat, 10, name: "Select targets at the aim circle")));
            MaxAimAngle      = cf.Bind("Aim", "MaxAimAngle", 180.0f, new ConfigDescription(
                "How far off the nose the aim circle may go, in degrees. 180 means no limit.",
                new AcceptableValueRange<float>(5f, 180f), Ui(MouseAimCat, 11, adv: true)));
            AimDistance      = cf.Bind("Aim", "AimDistance", 800.0f, new ConfigDescription(
                "How far ahead the aim circle is drawn, in metres. Visual only; set it near your usual gun range.",
                new AcceptableValueRange<float>(100f, 3000f), Ui(MouseAimCat, 12, adv: true)));
            UsageStats       = cf.Bind("Privacy", "UsageStats", false, new ConfigDescription(
                "Tells the mod's author, under a random ID, how the mod is used: minutes per aircraft, changed settings, errors. Turn it off and nothing is sent, and the ID is deleted.",
                null, Ui(MouseAimCat, 13, name: "Share usage stats")));
            UsageMore        = cf.Bind("Privacy", "UsageMore", false, new ConfigDescription(
                "Adds how long turns took, warnings per aircraft, minutes with the mod off, your kind of system and your other mods, and sends the first mod error right away. Needs Share usage stats.",
                null, Ui(MouseAimCat, 14, name: "Share more detail")));
            FlightSamples    = cf.Bind("Privacy", "FlightSamples", false, new ConfigDescription(
                "Also sends up to ten 20-second flight samples per session when the plane wobbles, swings past or cannot reach the aim circle, when you switch the mod off in flight, or when you press the key below. They never say where you were. Needs Share usage stats.",
                null, Ui(MouseAimCat, 15, name: "Share flight samples")));
            FeltWrongKey     = cf.Bind("Privacy", "FeltWrongKey", KeyCode.F9, new ConfigDescription(
                "Press it when the plane did something that felt wrong. The last 15 seconds then go to the mod's author, if you share flight samples.",
                null, Ui(MouseAimCat, 16, name: "That felt wrong key")));

            PitchYawSensitivity = cf.Bind("Control", "PitchYawSensitivity", 3.0f, new ConfigDescription(
                "How hard the plane turns toward the aim circle. Raise it for a snappier plane; lower it if the nose starts to wobble. 3 is the tested default.",
                new AcceptableValueRange<float>(0.5f, 8f), Ui(FlightCat, 1)));
            ControlRotorcraft   = cf.Bind("Control", "ControlRotorcraft", true, new ConfigDescription(
                "Mouse aim also flies helicopters and hover VTOLs. Turn it off to keep those on stock controls.",
                null, Ui(FlightCat, 2)));
            FlyLevelKey         = cf.Bind("FlyLevel", "Key", KeyCode.F7, new ConfigDescription(
                "Press to hold wings level on your current heading. Press again, or move the stick, to go back to mouse aim.",
                null, Ui(FlightCat, 3, name: "Fly Level key")));
            ManualOverride      = cf.Bind("Control", "ManualOverride", true, new ConfigDescription(
                "Any stick, keyboard or pedal input takes control from the mouse aim. When you let go, control goes back to the mouse.",
                null, Ui(FlightCat, 4)));
            ManualHandoffTime   = cf.Bind("Control", "ManualHandoffTime", 1.0f, new ConfigDescription(
                "After you touch the stick you get all three axes, and the mod waits this many seconds after your last input before taking over again. 0 hands over only the axis you touched.",
                new AcceptableValueRange<float>(0f, 5f), Ui(FlightCat, 5)));
            FlyLevelEnabled     = cf.Bind("FlyLevel", "Enabled", true, new ConfigDescription(
                "Turns the Fly Level key on or off.",
                null, Ui(FlightCat, 6, adv: true, name: "Fly Level enabled")));
            ManualReorients     = cf.Bind("Control", "ManualReorients", true, new ConfigDescription(
                "If you fly by hand while free-looking, the aim point moves to where you end up instead of pulling you back.",
                null, Ui(FlightCat, 7, adv: true)));
            ManualHandoffAimTime = cf.Bind("Control", "ManualHandoffAimTime", 0.0f, new ConfigDescription(
                "The same hand-off delay, used when you are not free-looking. 0 resumes as soon as you let go.",
                new AcceptableValueRange<float>(0f, 5f), Ui(FlightCat, 8, adv: true)));
            ManualReturnTime    = cf.Bind("Control", "ManualReturnTime", 0.25f, new ConfigDescription(
                "How gently, in seconds, control eases back to the mouse after you let go.",
                new AcceptableValueRange<float>(0.05f, 1f), Ui(FlightCat, 9, adv: true)));
            ManualDeadzone      = cf.Bind("Control", "ManualDeadzone", 0.05f, new ConfigDescription(
                "How far the stick must move before it counts as input. Raise it if a resting joystick keeps taking control.",
                new AcceptableValueRange<float>(0f, 0.3f), Ui(FlightCat, 10, adv: true)));
            LiftVectorLaw    = cf.Bind("Control", "LiftVectorLaw", true, new ConfigDescription(
                "The steering introduced in 1.1.0: faster onto the marker, above all below the nose, with less rocking. Turn it off for the older steering. Helicopters always use the older one.",
                null, Ui(FlightCat, 11, name: "New flight model")));
            CrashProtection  = cf.Bind("Control", "CrashProtection", false, new ConfigDescription(
                "Experimental, off by default. When you are about to fly into the ground, the plane rolls its wings level with the ground, so you can pull straight away from it. It never pulls up for you, is off with the gear down, and is part of the new flight model.",
                null, Ui(FlightCat, 12, name: "Crash protection (experimental)")));
            CrashProtectionSeconds = cf.Bind("Control", "CrashProtectionSeconds", 0.5f, new ConfigDescription(
                "How early crash protection steps in: the seconds to spare before it is too late to pull up. Lower lets you bank closer to the ground, higher is safer.",
                new AcceptableValueRange<float>(0.5f, 6f), Ui(FlightCat, 13, name: "Crash protection margin")));

            BrakeKeyAirbrake = cf.Bind("Control", "BrakeKeyAirbrake", true, new ConfigDescription(
                "In the air, holding the game's brake key cuts the throttle to zero, which opens the airbrakes on planes that have them. Let go and your throttle comes back. Not on helicopters, in auto-hover or below takeoff speed.",
                null, Ui(FlightCat, 14, name: "Brake key opens airbrakes")));
            AirbrakeOnly     = cf.Bind("Control", "AirbrakeOnly", false, new ConfigDescription(
                "The brake key opens the airbrakes but leaves the engine at your throttle. In multiplayer, other players do not see the airbrakes open.",
                null, Ui(FlightCat, 15, name: "Airbrakes without cutting the engine")));
            SteadyMarkerRate = cf.Bind("Control", "SteadyMarkerRate", true, new ConfigDescription(
                "Close to the target, the wings no longer follow every small step of a slow hand. Part of the new flight model. Turn it off for the steering of 1.3.",
                null, Ui(FlightCat, 16, name: "Steadier wings near the target")));
            HeliPitchLaw     = cf.Bind("Control", "HeliPitchLaw", true, new ConfigDescription(
                "Helicopters and tiltwings: the nose no longer bobs up and down in fast flight and in turns. Turn it off for the steering of 1.3.",
                null, Ui(FlightCat, 17, name: "Calmer helicopters")));
            HeliYawBrake     = cf.Bind("Control", "HeliYawBrake", true, new ConfigDescription(
                "Helicopters and tiltwings: a turn in the hover stops at the target instead of swinging past it. Turn it off for the steering of 1.4.0.",
                null, Ui(FlightCat, 18, name: "Hover turns stop on target")));
            NozzleGuard      = cf.Bind("Control", "NozzleGuard", true, new ConfigDescription(
                "Jump jets: with the engines turned down, the stall protection no longer steers against you. Turn it off for the steering of 1.4.",
                null, Ui(FlightCat, 19, name: "Jump jets follow the target on their engines")));
            HeliYawTrim      = cf.Bind("Control", "HeliYawTrim", true, new ConfigDescription(
                "Helicopters in fast flight point exactly at the aim circle instead of a little beside it. Turn it off for the steering of 1.4.",
                null, Ui(FlightCat, 20, name: "Helicopters aim true in fast flight")));

            HeliBankLead     = cf.Bind("Control", "HeliBankLead", true, new ConfigDescription(
                "Helicopters in fast flight stop their turns on the aim circle instead of swinging past it. Turn it off for the steering of 1.4.14.",
                null, Ui(FlightCat, 22, name: "Helicopters stop their turns on target")));

            SteadyRudder     = cf.Bind("Control", "SteadyRudder", true, new ConfigDescription(
                "Heavy aircraft that roll slowly should no longer swing their nose across a still aim circle. Turn it off for the steering of 1.4.14.",
                null, Ui(FlightCat, 23, name: "Steady rudder in heavy aircraft")));

            RollLearnPeak    = cf.Bind("Control", "RollLearnPeak", true, new ConfigDescription(
                "Jets no longer keep rocking from wing to wing on a still aim circle. Turn it off for the steering of 1.4.",
                null, Ui(FlightCat, 21, name: "Steady wings on target")));

            CameraFollow          = cf.Bind("Camera", "CameraFollow", true, new ConfigDescription(
                "The view turns toward where you are steering.",
                null, Ui(CameraCat, 1)));
            CameraFollowAmount    = cf.Bind("Camera", "CameraFollowAmount", 0.5f, new ConfigDescription(
                "How far the view leans toward the aim circle. 0 keeps the view forward; 1 locks the circle to screen centre.",
                new AcceptableValueRange<float>(0f, 1f), Ui(CameraCat, 2)));
            CameraPitchOffset     = cf.Bind("Camera", "CameraPitchOffset", 11f, new ConfigDescription(
                "Third person: tilts the view down, in degrees. Higher puts the plane nearer screen centre and the circle higher.",
                new AcceptableValueRange<float>(0f, 22f), Ui(CameraCat, 3)));
            CameraDistanceOffset  = cf.Bind("Camera", "CameraDistanceOffset", 0f, new ConfigDescription(
                "Third person: positive moves the camera further back, negative closer. 0 is the stock distance.",
                new AcceptableValueRange<float>(-1.8f, 3f), Ui(CameraCat, 4)));
            CameraHeightOffset    = cf.Bind("Camera", "CameraHeightOffset", 0f, new ConfigDescription(
                "Third person: positive raises the camera, negative lowers it.",
                new AcceptableValueRange<float>(-1.5f, 2f), Ui(CameraCat, 5)));
            CameraSideOffset      = cf.Bind("Camera", "CameraSideOffset", 0f, new ConfigDescription(
                "Third person: moves the camera right (positive) or left (negative) for an over-the-shoulder view.",
                new AcceptableValueRange<float>(-2f, 2f), Ui(CameraCat, 6)));
            CameraFollowSmoothing = cf.Bind("Camera", "CameraFollowSmoothing", 0.3f, new ConfigDescription(
                "Higher makes the camera follow more lazily and smoothly.",
                new AcceptableValueRange<float>(0.02f, 1f), Ui(CameraCat, 7, adv: true)));
            FreeLookReturnTime    = cf.Bind("Camera", "FreeLookReturnTime", 0.5f, new ConfigDescription(
                "Third person: how long, in seconds, the view takes to swing back after free look.",
                new AcceptableValueRange<float>(0.05f, 2f), Ui(CameraCat, 8, adv: true)));
            OrbitAimSmoothing     = cf.Bind("Camera", "OrbitAimSmoothing", 8f, new ConfigDescription(
                "Third person: how quickly the camera turns to follow the aim. Higher is snappier.",
                new AcceptableValueRange<float>(1f, 20f), Ui(CameraCat, 9, adv: true)));
            HorizonDeadzoneDeg    = cf.Bind("Camera", "HorizonDeadzoneDeg", 5f, new ConfigDescription(
                "Third person: stops the camera from flipping when you loop through straight up or down.",
                new AcceptableValueRange<float>(0f, 20f), Ui(CameraCat, 10, adv: true)));

            ShowOverlay      = cf.Bind("HUD", "ShowOverlay", true, new ConfigDescription(
                "Shows the aim circle, the nose cross and the turn cone.",
                null, Ui(HudCat, 1)));
            AimCircleSize    = cf.Bind("HUD", "AimCircleSize", 1f, new ConfigDescription(
                "Size of the aim circle. It already grows with your screen resolution.",
                new AcceptableValueRange<float>(0.5f, 4f), Ui(HudCat, 2)));
            AimCircleColor   = cf.Bind("HUD", "AimCircleColor", CircleYellow, new ConfigDescription(
                "Colour of the aim circle, its line and its arrow. The last value (alpha) is how solid it is.",
                null, Ui(HudCat, 3, name: "Aim circle colour")));
            AimLine          = cf.Bind("HUD", "AimLine", true, new ConfigDescription(
                "Draws a faint line from the nose to the aim circle.",
                null, Ui(HudCat, 4, name: "Line from nose to circle")));
            PlaneSymbol      = cf.Bind("HUD", "PlaneSymbol", true, new ConfigDescription(
                "Draws the nose cross as a small plane, with wings and a tail fin, so you can see how you are banked. Off is the plain cross.",
                null, Ui(HudCat, 5, name: "Plane symbol on the nose")));
            GLocFadeEnabled  = cf.Bind("HUD", "GLocFadeEnabled", true, new ConfigDescription(
                "Greys out the screen as you approach blackout, in every view, because the controls cut out in third person too.",
                null, Ui(HudCat, 6)));
            GLocFadeMaxAlpha = cf.Bind("HUD", "GLocFadeMaxAlpha", 0.7f, new ConfigDescription(
                "How dark the screen gets at full blackout. 1 is pure black.",
                new AcceptableValueRange<float>(0f, 1f), Ui(HudCat, 7)));
            GLocFadeOnset    = cf.Bind("HUD", "GLocFadeOnset", 0.4f, new ConfigDescription(
                "When the grey-out starts. Higher warns earlier.",
                new AcceptableValueRange<float>(0.25f, 1.0f), Ui(HudCat, 8, adv: true)));

            ShowDebugHud     = cf.Bind("HUD", "ShowDebugHud", false, new ConfigDescription(
                "Shows the live command and status readouts in the top left, and rings around the nose where the steering changes how it flies.",
                null, Ui(DiagCat, 1, adv: true)));
            AnomalyLogging   = cf.Bind("HUD", "AnomalyLogging", true, new ConfigDescription(
                "Writes one [anomaly] line to LogOutput.log when the mod misbehaves. Please leave it on and attach that log to bug reports.",
                null, Ui(DiagCat, 2, adv: true)));
            DebugLogging     = cf.Bind("HUD", "DebugLogging", false, new ConfigDescription(
                "A very noisy per-tick trace in LogOutput.log. Turn it on for one flight only, when someone asks for it.",
                null, Ui(DiagCat, 3, adv: true)));
            CursorLogging    = cf.Bind("HUD", "CursorLogging", false, new ConfigDescription(
                "Logs mouse-cursor state changes, for cursor bugs.",
                null, Ui(DiagCat, 4, adv: true)));
            RecordKey        = cf.Bind("Recorder", "RecordKey", KeyCode.F8, new ConfigDescription(
                "Starts and stops a flight recording (a CSV saved next to LogOutput.log) that you can attach to a bug report.",
                null, Ui(DiagCat, 5, adv: true)));
            WriteControl     = cf.Bind("Control", "WriteControl", true, new ConfigDescription(
                "When off, the mod shows the overlay and moves the camera but never moves the controls.",
                null, Ui(DiagCat, 6, adv: true)));

            // ---- DEVELOPER INTERNALS (public build: one folded F1 category, `Dev` + the `Internal`
            // tooltip prefix). The tuned law's gains, the A/B levers and the log thresholds. Bound, not
            // hidden: cards pin some by Section/Key, the reset button restores them, and a curious
            // player can still see them under "Advanced settings".


            ChaseDamping        = cf.Bind("Control", "ChaseDamping", 0.25f, new ConfigDescription(
                Internal + "Calms the inputs as the nose nears the circle so it eases in instead of overshooting — opposes the nose's own turn rate (the anti-wobble term). ~0.25 is a smooth default. 0 = off (snappy, but the rudder can hunt side-to-side); raise toward ~0.4 if it still oscillates around the aim direction, lower if it feels sluggish to close.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            RollDamping         = cf.Bind("Control", "RollDamping", 0.1f, new ConfigDescription(
                Internal + "Anti-wobble damping for the ROLL axis — opposes the rolling RATE so the bank eases onto its target instead of blowing through it. Keep it SMALL: the rate feedback is delayed (one-frame finite difference + the RollRateSmoothing low-pass), so too much of it flips from damping to DRIVING a high-speed roll limit cycle — the ±roll-stick buzz/PIO felt at high dynamic pressure. ~0.1 takes the edge off the roll-out jitter without sustaining the cycle; 0 = off (a touch jittery on-heading); raising past ~0.3 brings the high-speed wobble back. Only opposes the rolling MOTION, so it won't fight a held bank.",
                new AcceptableValueRange<float>(0f, 2f), Dev));
            RollRateSmoothing   = cf.Bind("Control", "RollRateSmoothing", 0.06f, new ConfigDescription(
                Internal + "Low-pass time constant (seconds) on the roll RATE that feeds RollDamping. The high-speed roll wobble is a derivative-feedback limit cycle: when level on-heading the roll command is essentially -rollRate*RollDamping, and rollRate is a one-frame finite difference (~60 Hz); at high dynamic pressure the airframe is responsive enough that this delayed rate feedback flips from damping to DRIVING at ~6-7 Hz (a fast roll-stick dither / PIO). Smoothing the rate before the damping term rolls off that high-frequency content so the damping only opposes real, low-frequency roll motion — killing the wobble while keeping turn damping. Higher = more smoothing (more wobble margin, but slightly laggier roll-out damping); 0 = off (raw rate, old behaviour). ~0.05-0.10 is the useful band.",
                new AcceptableValueRange<float>(0f, 0.3f), Dev));
            RollGain            = cf.Bind("Control", "RollGain", 1.0f, new ConfigDescription(
                Internal + "Roll authority scale. Lower if it banks too eagerly, raise for crisper rolls (faster roll-in and roll-out). Negative flips roll direction — if the plane rolls AWAY from level when on-target, set this negative.",
                new AcceptableValueRange<float>(-2f, 2f), Dev));
            PitchGain           = cf.Bind("Control", "PitchGain", 1.0f, new ConfigDescription(
                Internal + "Pitch authority scale. Negative flips pitch direction (nose chases the wrong way vertically).",
                new AcceptableValueRange<float>(-2f, 2f), Dev));
            YawGain             = cf.Bind("Control", "YawGain", 1.0f, new ConfigDescription(
                Internal + "Yaw/rudder authority scale — the lever for fine horizontal alignment while the wings stay level. Raise it if small sideways corrections barely move the nose; lower it if the nose wags or feels twitchy. Negative flips.",
                new AcceptableValueRange<float>(-2f, 3f), Dev));
            OutputSlew          = cf.Bind("Control", "OutputSlew", 6.0f, new ConfigDescription(
                Internal + "Max stick travel per second — the anti-jerk rate limit. Lower = silkier but laggier; higher = sharper and more immediate, but can feel jerky.",
                new AcceptableValueRange<float>(1f, 20f), Dev));
            MaxBankAngle        = cf.Bind("Control", "MaxBankAngle", 72.0f, new ConfigDescription(
                Internal + "Cap (deg) on the bank the instructor will roll into for a turn. The bank-angle servo (v0.25) commands a bank proportional to the heading error (FineBankGain deg per deg) up to THIS limit, then holds it and rolls out as the turn completes — so a hard side command rolls to a firm, BOUNDED bank instead of slamming to full deflection and over-rolling. Lower for gentler max banks; raise toward 85 for very hard turns.",
                new AcceptableValueRange<float>(10f, 85f), Dev));
            RollPitchCoordination = cf.Bind("Control", "RollPitchCoordination", 0.9f, new ConfigDescription(
                Internal + "Roll-then-pull coordination (body-frame law, v0.26). Gates the pitch PULL by how well the lift vector (body-up, the way a pull swings the nose) is aligned with the target during a big turn, so the plane rolls the lift vector ONTO the target first, then pulls up into it — the efficient line — instead of pulling across the wrong plane and bunting. The gate is signed and clamped at zero, so it NEVER pushes (no negative-G). 0 = off (pull immediately); 1 = no pull until the lift vector is on the target, never a push. ~0.9 is a firm roll-then-pull. Lower if turns feel hesitant to pull; raise toward 1 if it pulls before it has rolled. Only active above FineAngle (scaled by the big-turn ramp); inside the fine cone the pull is direct.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            AlignAngle          = cf.Bind("Control", "AlignAngle", 25.0f, new ConfigDescription(
                Internal + "Off-angle (deg) at which the roll-to-align law is at FULL strength — the knee of the 'big turn' ramp that runs from FineAngle (direct nudge) up to here (roll the lift vector onto the target, pull gated). Below FineAngle the law is the fine wings-level/azimuth bank servo; between the two it blends. Lower = commits to the roll-then-pull line sooner (smaller direction changes count as big turns); raise = only the largest reorientations roll first.",
                new AcceptableValueRange<float>(8f, 90f), Dev));
            TurnYawScale        = cf.Bind("Control", "TurnYawScale", 0.35f, new ConfigDescription(
                Internal + "Yaw authority fraction during a big turn (v0.26). At full big-turn strength the yaw/rudder command is scaled to this, so the bank + pull do the work and the rudder stops pinning to its stops and adding to the messy feel. 1 = full yaw always (old behaviour); ~0.35 leaves a little coordinating rudder; 0 = no rudder mid-turn. Full yaw authority always returns inside the fine cone for final alignment.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            PitchBrake          = cf.Bind("Control", "PitchBrake", 0.35f, new ConfigDescription(
                Internal + "Pitch anti-overshoot brake. Adds extra rate damping that ramps in as the nose nears the target while it's still swinging, so a fast large-angle pull (e.g. takeoff climb-out) decelerates ONTO the marker instead of crossing it and settling back. Opposes rotation only, so it vanishes once the nose stops turning and never fights a held attitude. 0 = off; raise if it still overshoots in pitch, lower if it feels like it brakes too early.",
                new AcceptableValueRange<float>(0f, 1.5f), Dev));
            AuthorityRamp       = cf.Bind("Control", "AuthorityRamp", 5.0f, new ConfigDescription(
                Internal + "How fast control blends back to the game when the mod disengages (per second). Higher = snappier handoff.",
                new AcceptableValueRange<float>(1f, 15f), Dev));
            FineAngle           = cf.Bind("Control", "FineAngle", 6.0f, new ConfigDescription(
                Internal + "Cone half-angle (deg) inside which the fine-capture aids (FineGainBoost / FineBankGain) ramp in. They are at full strength with the nose on the circle and fade to nothing at this angle, so the large-angle behaviour is untouched.",
                new AcceptableValueRange<float>(2f, 15f), Dev));
            FineGainBoost       = cf.Bind("Control", "FineGainBoost", 2.5f, new ConfigDescription(
                Internal + "Extra pitch/yaw pull for the last few degrees: multiplies the proportional term by up to (1 + this) as the offset closes. Cures the 'never quite centres' residual where a ~1 deg error left only ~0.05 stick. 0 = off. Raise if the nose still parks short of the circle; lower if it hunts around it.",
                new AcceptableValueRange<float>(0f, 5f), Dev));
            FineBankGain        = cf.Bind("Control", "FineBankGain", 3.0f, new ConfigDescription(
                Internal + "The bank-angle servo gain (v0.25): degrees of commanded bank per degree of heading (azimuth) error, capped at MaxBankAngle. This now drives the bank across the WHOLE range — a small error leans a few degrees, a big side command rolls to a firm bank and holds it — replacing the old proportional roll-rate slam that over-rolled. 0 = no banking (wings-level, leans on the weak rudder). Raise to bank harder/sooner; lower if it over-banks or wing-rocks.",
                new AcceptableValueRange<float>(0f, 10f), Dev));
            FineBankDeadzone    = cf.Bind("Control", "FineBankDeadzone", 2.5f, new ConfigDescription(
                Internal + "Heading-error deadband (deg) for the bank servo. Below this azimuth error the commanded bank is ZERO — the wings stay level and the rudder/yaw does the final fine capture, instead of the bank servo amplifying a sub-few-degree heading hunt into a continuous roll-stick dither (the fine-cone roll wobble). Above it the bank ramps in smoothly (the error past the deadband still feeds FineBankGain) so genuine side commands bank to turn normally. 0 = off (old behaviour); raise if the wings still rock on-heading, lower if small corrections won't bank.",
                new AcceptableValueRange<float>(0f, 15f), Dev));
            FineIntegralGain    = cf.Bind("Control", "FineIntegralGain", 0.8f, new ConfigDescription(
                Internal + "The piece that actually lands the nose ON the circle. The game's fly-by-wire treats our pitch/yaw as a turn-RATE request, not a position, so a plain proportional pull always parks a fraction of a degree short — this small integrator winds in the steady bias needed to close that last bit. Only active inside FineAngle. 0 = off (back to the v0.23 'gets close but never quite centres' behaviour). Raise if it still parks short; lower if it slowly drifts past and hunts.",
                new AcceptableValueRange<float>(0f, 3f), Dev));
            FineIntegralLeak    = cf.Bind("Control", "FineIntegralLeak", 0.5f, new ConfigDescription(
                Internal + "How fast the fine integrator bleeds back toward zero (per second) — the anti-windup safety. Higher = forgets faster (less chance of overshoot/hunt, but may not fully close); lower = holds its bias longer (closes harder, slower to let go). ~0.5 is a calm default.",
                new AcceptableValueRange<float>(0f, 4f), Dev));
            FineIntegralCap     = cf.Bind("Control", "FineIntegralCap", 0.12f, new ConfigDescription(
                Internal + "Hard limit on how much stick (per axis) the fine integrator may add. Keeps it from winding up into a lurch if the nose is held off-target. ~0.12 is enough to defeat the rate-command residual without being felt as a kick.",
                new AcceptableValueRange<float>(0f, 0.3f), Dev));

            YawAssistEnabled    = cf.Bind("Control", "YawAssistEnabled", true,
                new ConfigDescription(Internal + "Reactive bank-and-pull (v0.35). The honest way to move the flight-path heading is to BANK and PULL, not to push rudder — and rudder gets weaker the faster you go, which is why a small sideways nudge 'leaves yaw on the table' at high speed and the nose parks short of the reticle. When ON, the instructor continuously MEASURES how much heading change your yaw command is actually buying; when that's poor it automatically rolls a touch more into the correction AND adds a coordinating pull so the bank turns the nose, instead of leaning on the weak rudder. Self-adapting per airframe and speed — no tuning needed to work. OFF = the v0.34 rudder-led fine capture.", null, Dev));
            YawAssistStrength   = cf.Bind("Control", "YawAssistStrength", 0.7f, new ConfigDescription(
                Internal + "Overall scale of the reactive bank-and-pull assist (YawAssistEnabled). 0 = effectively off; 1 = full authority shift into bank-and-pull when the rudder is measured to be ineffective. ~0.7 is a firm assist that still leaves the rudder doing the final fine alignment. Lower if side corrections now over-bank or feel too eager to roll; raise if the nose still parks short on high-speed sideways nudges. Only acts in the small/mid correction regime — big turns already roll-and-pull, so it fades out there.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            YawAssistResponse   = cf.Bind("Control", "YawAssistResponse", 0.8f, new ConfigDescription(
                Internal + "How quickly (seconds) the measured yaw-weakness estimate reacts. It's a low-pass so a momentary blip doesn't swing the assist — but it has MEMORY, so once it has learned the rudder is weak in this regime (e.g. high speed) the very next nudge already banks-and-pulls. Lower = snappier/twitchier adaptation; higher = smoother but slower to notice the rudder is failing. ~0.8 s is a calm, responsive default.",
                new AcceptableValueRange<float>(0.1f, 3f), Dev));
            CoordPullGain       = cf.Bind("Control", "CoordPullGain", 0.8f, new ConfigDescription(
                Internal + "Coordinating-pull authority — the 'pitch INTO the bank' half of the assist, and the REAL driver of a high-speed correction. Once banked into a side nudge, a level turn needs back-pressure or gravity just drops the nose and the bank does nothing (without it the nose mushes at under 1g and the heading barely moves). This adds a nose-up pull proportional to the commanded bank so the bank becomes a loaded turn that actually slews the nose. Always a PULL (nose-up, positive-G) — clamped so it can never push/bunt, and capped by CoordPullCap. 0 = bank only (the nose sags); ~0.8 loads a firm coordinated turn. Raise if high-speed side nudges still creep, lower if they balloon high or feel grabby.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            CoordPullCap        = cf.Bind("Control", "CoordPullCap", 0.85f, new ConfigDescription(
                Internal + "Cap on the coordinating-pull stick so the assist can load real G for a firm, quick correction without ever pinning the pitch axis (the rest of the pitch budget stays for the normal pull-to-target and the anti-overshoot brake). ~0.85 lets a high-speed nudge pull hard enough to slew the nose in ~1-2 s. Lower if banked corrections pull too hard / bleed too much energy; raise toward 1 if they still feel soft at the very highest speeds.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            BankAuthGain        = cf.Bind("Control", "BankAuthGain", 5.0f, new ConfigDescription(
                Internal + "How much steeper the instructor banks per unit of measured yaw-weakness (the assist). At full assist the fine bank-servo gain is multiplied by (1 + this), so a small side nudge at high speed commands a real loaded-turn bank (~45-60 deg, still capped by MaxBankAngle) instead of the shallow ~20 deg that turns at well under 1 deg/s. Backed by the coordinating pull this becomes an efficient loaded turn. Lower if high-speed nudges over-bank/feel violent; raise if they still don't bank enough to turn.",
                new AcceptableValueRange<float>(0f, 10f), Dev));
            YawWeakFade         = cf.Bind("Control", "YawWeakFade", 1.0f, new ConfigDescription(
                Internal + "How far the rudder is faded OUT as the assist rises. When the rudder is measured ineffective (high speed) it's just sideslip and drag doing nothing for the heading, so the law commits to bank-and-pull instead. At full assist the fine-regime yaw command is scaled by (1 - this), so 1.0 leaves ~30% rudder for a little coordination (never fully zero), 0 = keep full rudder alongside the bank+pull. Low speed (rudder still effective) is unaffected either way. Lower if you want some rudder retained when weak; raise to commit harder to bank+pull.",
                new AcceptableValueRange<float>(0f, 1f), Dev));
            AssistTurnRateGain  = cf.Bind("Control", "AssistTurnRateGain", 0.9f, new ConfigDescription(
                Internal + "THE high-speed fix (v0.37). The old assist banked PROPORTIONAL to the heading error, so a small nudge commanded a shallow bank that turns fast at low speed but barely at all when fast (a 12 deg bank at 400 m/s slews the nose ~0.3 deg/s — the nose mushed the last few degrees). Instead the bank is now sized from a target TURN-RATE (proportional to error, this gain in 1/s) converted to the bank that physically holds it: phi = atan(omega*V/g). Because V is in there, the SAME error commands a steep loaded bank when fast and a gentle one when slow — automatically, no per-speed tuning. Blended in by measured yaw-weakness, so low speed / strong-yaw airframes keep the old gentle servo untouched. Higher = asks for a faster turn (steeper bank, snappier, more G) for a given error; lower = gentler. v0.42: default lowered 1.5 -> 0.9 — on the now-default EvolvedLegacy law (which uses this atan(omega*V/g) bank UNCONDITIONALLY at all speeds, not just when yaw-weak) 1.5 made a small high-speed nudge saturate the bank to ~72-85 deg, overshoot the heading, and rock back and forth; 0.9 keeps the bank proportionate so it settles on aim without the limit cycle. Raise toward 1.2 if the last few high-speed degrees mush; lower if fast nudges still feel violent.",
                new AcceptableValueRange<float>(0f, 4f), Dev));
            CoordPullReleaseAngle = cf.Bind("Control", "CoordPullReleaseAngle", 2.0f, new ConfigDescription(
                Internal + "Heading-error cone (deg) inside which the coordinating pull eases back to zero. Outside it the pull stays at full strength so the loaded turn holds its G right down through the tail of the correction (the v0.36 pull tapered over the whole 6 deg fine cone, so it was already half-gone at 3 deg and the nose mushed); inside it the pull bleeds off so the bank+pull releases cleanly onto aim instead of overshooting. ~2 deg keeps the turn loaded until the nose is nearly on, then lets go. Raise if it overshoots / balloons past aim; lower if the very last degree still creeps.",
                new AcceptableValueRange<float>(0.5f, 8f), Dev));
            TurnLeadTime        = cf.Bind("Control", "TurnLeadTime", 0.65f, new ConfigDescription(
                Internal + "THE death-wobble fix (v0.51). Recordings from 8 wobble reports showed the achieved bank lags the atan(omega*V/g) turn-rate bank command by a constant ~0.68-0.71 s, and that command was pure-proportional in the heading error — at the observed 0.3-0.85 Hz oscillation that lag is ~90-180 deg of phase, so the loop self-sustained a limit cycle (bank rocking +/-80 deg from a +/-6 deg aim error, roll stick railed, at ALL speeds — worse the faster you fly). This subtracts noseHeadingRate*TurnLeadTime from the azimuth error BEFORE it becomes a bank target, so the bank rolls out EARLY, anticipating where the nose will be when the bank catches up — including a brief counter-bank that brakes the turn. 0 = exact old behaviour (the wobble). Default 0.65 deliberately sits just under the measured lag. Raise toward 0.7-0.8 if high-speed corrections still overshoot/rock; lower if turns roll out early and park short of the marker.",
                new AcceptableValueRange<float>(0f, 2f), Dev));
            BankSlewRate        = cf.Bind("Control", "BankSlewRate", 60f, new ConfigDescription(
                Internal + "EvolvedLegacy law only (v0.54). Rate limit (deg/s) on the atan(omega*V/g) bank target the roll servo chases. Nineteen v0.53 recordings (KR67 + AB4 Alcyon, 450-536 m/s) showed the brake-clamped lead rectifying heading-rate ripple into a bank target that BANGED 0<->48-65 deg at ~1.5 Hz from a 1-3 deg aim error — the roll servo faithfully chased it (corr 0.79-0.96) and the wings rocked +/-14-30 deg while station-keeping. A target that can only move this fast can't flap above the airframe's own roll response, and a slower-moving target also shrinks the 15-20 deg bank overshoot that sustained the slower 0.5 Hz cycle in big turns. 60 deg/s still reaches the full 72 deg bank in ~1.2 s (about what a real roll-in takes). 0 = off (instant target, old behaviour). Lower toward 40 if the wings still rock; raise toward 90-120 if turn entry feels lazy.",
                new AcceptableValueRange<float>(0f, 360f), Dev));
            IntegralStallGate   = cf.Bind("Control", "IntegralStallGate", false,
                new ConfigDescription(Internal + "OFF by default since v1.0.10: on a long below-nose leg it winds up a push it carries into the next climb, adding overshoot at the reversal and about half the drift card's bank rocking (R91). Persistence-gated fine integrator (v0.83). The integrator exists to kill steady-state residual (the game's fly-by-wire is a RATE law, so a proportional outer loop always parks short), but it was gated by FineAngle — i.e. by how BIG the error is — so at a 10 degree standing error it was identically zero, switched off precisely where a steady-state residual existed. A 30 s sustained-turn capture measured it at +/-0.001 against its 0.12 cap for the entire turn. The right question is not 'is the error small' but 'has the proportional path FAILED to close this error': ON also winds whenever closure has STALLED, measured as a dimensionless ratio — how much of the nose's own rotation is actually going into shrinking the error — held through a persistence filter so a large error that is closing normally (a fast slew, a roll-in) never accumulates integral. Same cap, same leak, same anti-windup freezes (AoA ceiling, unachievable turn demand). Nothing here is a per-airframe constant: the gate is a ratio of two measured rates. The iGate CSV column records the gate ACTUALLY applied on both sides of this toggle — with this OFF it equals the old FineAngle blend exactly.", null, Dev));
            BelowAlignSuppress  = cf.Bind("Control", "BelowAlignSuppress", true,
                new ConfigDescription(Internal + "Roll-invariant below-nose suppression (v0.85). A target BELOW the nose must be closed by pushing over with the wings level, not by rolling to put it overhead — the v0.67 suppressor exists to say so, and it was measurably disarming itself. It asked 'is the target below the nose' in the AIRCRAFT's own frame, so the moment the aircraft rolled, the same target stopped reading as below (at 90 degrees of bank a straight-down target reads as exactly abeam) and the suppression it had earned went to zero — the roll removed the reason not to roll. It was also multiplied by (1 - lateralHold), i.e. switched off by azimuth error, and rolling to align is what GENERATES azimuth error: measured over 11 captures of a 20-degree-down step, that factor removed 51% of the intended suppression because azimuth error was non-zero on 88% of ticks, blend weight correlated +0.918 with the error it was itself producing, and the step never converged — 6.9 degrees of standing error with the wings rolling +/-43 degrees at 0.3 Hz, where the mirror step in the UPPER hemisphere converges to 0.03 degrees and never touches the stick again. ON asks the same question in a HORIZON-referenced frame around the nose, which no amount of bank can change, and drops the azimuth-error factor entirely — the geometry already tapers itself (a target that is below AND off to the side reads as partly below and gets partly suppressed) and a genuinely large reorientation still hands full roll-and-pull back through the existing big-turn taper. Exactly zero effect on any target at or above the nose, which is where the working hemisphere lives. The bSup and bWt CSV columns record the suppression and the resulting blend weight on BOTH sides of this toggle.", null, Dev));
            AoaSchedFloorRelative = cf.Bind("Control", "AoaSchedFloorRelative", false,
                new ConfigDescription(Internal + "AoA-schedule floor, relative instead of absolute (backlog #45). As the aircraft uses up its AoA the law eases its pitch DEMAND down a schedule, and that schedule stops easing at a floor — it never asks for less than that fraction of the demand. The input to the schedule is already relative: it is measured against THIS airframe's own probed alpha ceiling. The floor is not. It is the same absolute 0.3 for a 27-degree ceiling on an 8.7 tonne fighter and a 10-degree ceiling on a 105 tonne heavy, which is a hardcoded constant deciding an outcome — the thing this mod's one-law rule exists to forbid. Measured over 63 captures: on the heavy the schedule sits at exactly its floor on 100% of the rows past 20 degrees of AoA, against 0% on 31 clean replicates of the same card and airframe, and at that floor the law is still committing 30% of its demand into a plant delivering 7.7 times the commanded pitch rate in the OPPOSITE direction. ON expresses the floor as the share of the airframe's usable AoA range that its own fade band occupies — both numbers come from the same probe, so there is no invented reference anywhere. That lands at 0.26 on a 27-degree ceiling, i.e. essentially the shipped value on the class the constant was originally fitted to, and at 0.47 on a 10-degree ceiling: a coarse envelope has less room to schedule over, so terminating it as low as a fine one asks the law to give up authority it never had. The direction is deliberate. The diagnosed problem is that the law has FIVE terms that only ever reduce authority and nothing anywhere that raises it, so this reallocates the floor across airframes rather than lowering it globally, and it is explicitly not a G-limiter (the airframe cannot be over-G'd in this game — over-G damages the pilot, not the aircraft). OFF is the shipped absolute floor, bit-for-bit. This is a checkbox rather than a rebuild so a card can sweep both sides in one session; the qSched CSV column records the schedule ACTUALLY applied on both arms.", null, Dev));
            LeadFloorContinuous = cf.Bind("Control", "LeadFloorContinuous", false,
                new ConfigDescription(Internal + "Continuous lead-confidence blend instead of a hard floor (backlog #14). The turn loop rolls out of a turn EARLY by subtracting an anticipatory lead from the heading error, and that lead is then clamped so it can never shrink the error below 30% of the real one — without the clamp, heading-rate ripple pins the prediction to zero while degrees of real error remain and the bank target saws between 0 and 65 degrees. The clamp does its job, but it does it with a CORNER: the lead contributes fully, then at one exact point stops contributing at all. That is a discontinuity in the loop's own slope, sitting inside a loop whose entire catalogue of failures is relaying on discontinuities, and it was measured binding on 100.0% of a settled sustained turn and 6.5 to 36 times more often near a sign crossing than away from one. ON keeps the identical floor value and the identical bounds and removes only the corner: the lead's effect decays smoothly toward the floor and approaches it asymptotically instead of arriving at it, so the floor is never a binding constraint and there is nothing for the loop to latch on. A small lead behaves EXACTLY as before (the two forms agree to first order), so ordinary corrections are unchanged; only a lead large enough to have hit the old clamp is different. The safety property the clamp was built for is preserved by construction rather than by clamping: the prediction still keeps the sign of the real error and can still never exceed it, so no marker sweep can command more bank than the raw error already justified. OFF is the shipped step, bit-for-bit. The leadDeg and azPred CSV columns record what was actually applied on both arms.", null, Dev));
            PitchEffRelax       = cf.Bind("Control", "PitchEffRelax", false,
                new ConfigDescription(Internal + "Stop the pitch-authority estimate from LATCHING (the largest measured defect in the law as of R44). The law keeps a running estimate of how much of its commanded pitch the aircraft is actually delivering, and scales its pitch demand by it — so a mushing or stalled aircraft gets asked for less instead of being pumped harder. It can only measure that while there IS a command to measure against, and when there isn't it was written to hold. Hold turned out to mean FREEZE: the held value is fed back into its own filter, so the update is exactly zero, and the measuring gate is open on only 5.3% of rows — the estimate is frozen for about 95% of every flight, and nothing resets it until you re-engage. Worse, what it freezes is not a measure of authority but a measure of LAG. The commanded rate is this instant's target; the achieved rate is always behind it by the airframe's own pitch response, so at the start of any pull the ratio reads low on a perfectly healthy aircraft and only climbs to 1 as the plane catches up — and the estimator's attack is faster than any airframe's pitch response, so it grabs the bottom of that climb and the gate shuts on it. Measured over 48,085 rows on 10 airframes: the estimate is below 0.95 on 97.4% of rows, and it sits frozen at 0.47 to 0.80 depending on airframe and on whether the last measured pull was up or down. One leg has it frozen at 0.606 while the aircraft is over-delivering at 1.048 times what was asked. The result is that pitch demand runs permanently at roughly half to three-quarters, for no reason that is still true. ON relaxes the estimate back toward full while there is no command to measure — no command means no evidence of weakness, so there are no grounds to keep de-rating — using the same recovery rate the estimate already uses everywhere else. The measuring path is completely untouched, so a genuinely weak or reversed plant still de-rates within two or three frames of there being a real command again, and a departure is a LARGE-command regime where the gate is open and the estimator is live. OFF is today's latching behaviour, bit-for-bit. Note when comparing runs that this changes what every test leg STARTS at as well as what it settles at: today each leg inherits the previous leg's frozen value. The pEff CSV column records the estimate ACTUALLY used on both arms.", null, Dev));
            YawTrueIntegral     = cf.Bind("Control", "YawTrueIntegral", false,
                new ConfigDescription(Internal + "A real integrator on the yaw axis near the target (backlog #81). The game's yaw fly-by-wire is proportional only (its pitch loop has an integrator, its yaw loop does not), and this mod's fine integrator leaks at FineIntegralLeak, so near the target it settles at only ~1.6x the error against ~11x of proportional gain: yaw is the one axis with no true integral anywhere in the loop, and the nose parks a fraction of a degree short. Measured on oblique-6-c (R48, 10 airframes): 0.07-0.41 deg of standing azimuth error, largest on the airframes with the softest yaw, and Fighter1 went 0.13 -> 0.35 deg when NO 0.35 cut its FBW yaw gain 4 -> 1. ON, inside the fine cone only: the leak fades out (x (1 - fineBlend)) and the wind rate rises up to 4x (x (1 + 3 fineBlend)), so the integrator time constant drops from ~14 s to ~3.5 s, inside one 8 s leg. Outside the cone it is exactly today's integrator, so whatever winds still bleeds off after a manoeuvre. v2 also bleeds the integrator fast while it opposes an error above 0.5 deg (the wind from the previous leg fighting the next). v3 applies the fade and the 4x only while the error is PARKED (not changing by its own size within a second), so an overshoot or hunt sweeping through the cone gets today's integrator. v4 opens that parked test only after about half a second of being parked (a hunt's turning point no longer counts) and bleeds an opposing integrator at 10/s instead of 2/s, so the bias carried from the previous leg is gone before the nose moves. Same cap, same anti-windup freezes. Fixed-wing only: rotorcraft yaw runs the normalised helo path. OFF is today's behaviour, bit-for-bit. The iYaw CSV column records the integrator on both arms.", null, Dev));
            PitchRateFeedForward = cf.Bind("Control", "PitchRateFeedForward", false,
                new ConfigDescription(Internal + "Feed the marker's own pitch-axis motion forward into the pitch command. The game's pitch fly-by-wire takes the stick as a commanded pitch rate, so when the marker is moving the law can simply ask for that rate. Today it cannot: the only thing producing a tracking turn's pitch rate is the error itself, so the nose trails a moving target by 0.7-1.5 degrees in a banked turn (R57), and the pitch damping actively resists the rate the turn needs. ON adds the stick that asks the fly-by-wire for the marker's rate (using the aircraft's probed rate-per-stick scale and live speed) and damps only the nose's rate relative to the marker. The same idea on the azimuth axis is already shipped. Zero for a still marker, in Fly Level, on rotorcraft and on aircraft without a fly-by-wire probe. A marker jump (any sample faster than the aircraft's own full-stick pitch rate) is ignored, and the rate is smoothed twice so the stick sees no fast noise. Was ON by default in v1.0.8 only (R76: banked-track lag to ~0; R79: no effect on steps); back OFF in v1.0.9 because on the oblique drift card it enlarges the bank oscillation on the climbing legs (R86). OFF is today's behaviour, bit-for-bit.", null, Dev));
            CoordPullFlownBank  = cf.Bind("Control", "CoordPullFlownBank", false,
                new ConfigDescription(Internal + "Size the turn's coordinating pull from the bank the aircraft has actually reached, not the bank it is rolling toward (backlog #84). On a slow roll into a turn the full pull for the final bank used to arrive while the wings were still half-way, so the extra lift went upward and the nose climbed about 2 degrees above the target. ON caps the pull at what the current bank can turn level; once the bank is reached nothing changes. OFF is today's behaviour, bit-for-bit.", null, Dev));
            UsageAsked          = cf.Bind("Privacy", "UsageAsked", false,
                new ConfigDescription(Internal + "True once the question about usage stats has been answered. Until then nothing is sent.", null, Dev));
            UsageMoreAsked      = cf.Bind("Privacy", "UsageMoreAsked", false,
                new ConfigDescription(Internal + "True once the question about the longer list has been answered.", null, Dev));
            FlightAsked         = cf.Bind("Privacy", "FlightAsked", false,
                new ConfigDescription(Internal + "True once the question about flight samples has been answered.", null, Dev));
            FlightTerms         = cf.Bind("Privacy", "FlightTerms", 0,
                new ConfigDescription(Internal + "Which flight samples were agreed to: 2 = the list of 1.4.5, else the shorter one before it. 0 = not asked about the new list yet.", null, Dev));
            LiftVectorPushG     = cf.Bind("Control", "LiftVectorPushG", 2f,
                new ConfigDescription(Internal + "How hard LiftVectorLaw may push the nose down, in negative g. 0 only unloads, 1 pushes to -1 g. The shipped law already reaches about -1.8 g on a straight-down step at 260 m/s, so 2 is no harsher than today. Lower it if the push feels unpleasant: the law then rolls and pulls more often. Does nothing while LiftVectorLaw is off.",
                new AcceptableValueRange<float>(0f, 4f), Dev));
            PitchTurnFeedForward = cf.Bind("Control", "PitchTurnFeedForward", false,
                new ConfigDescription(Internal + "Ask the pitch fly-by-wire directly for the pitch rate a level turn needs at the bank the aircraft is flying. In a steady banked track the nose trails the target by 0.7-4 degrees (Darkreach 3.98 at corner, R95), and that lag is held by the error term alone: the coordinating pull is near zero there and the damping is small (LAW-LEDGER L51). ON adds the stick for the turn's own body pitch rate, g(n - 1/n)/V with n = 1/cos(bank), using the aircraft's probed rate-per-stick scale, and damps only the nose's rate relative to it. Unlike PitchRateFeedForward it reads no marker motion, only the bank and speed, so marker jitter cannot reach the stick. Zero with the wings level, past the bank whose level turn would exceed the probed g-limit, inverted, on rotorcraft, without a fly-by-wire probe, in Fly Level, and whenever PitchRateFeedForward is also on (never stacked). OFF is today's behaviour, bit-for-bit. The ffP CSV column records it.", null, Dev));
            CoordPullLiftSide   = cf.Bind("Control", "CoordPullLiftSide", false,
                new ConfigDescription(Internal + "Drop the turn's coordinating pull while the target is below the wing plane (backlog #82 and #84). The pull exists to hold the nose up in a banked turn, but it is added whatever side of the wings the target is on. Measured: on a 28-degree step down and to the side it outweighs the error's own push on all five slow airframes, so the net command is a pull with the target 10-12 degrees below the nose (R96, LAW-LEDGER L52); on a slow roll into a corner turn it carries 85-98 percent of the nose-up command while the nose climbs 1.5-2 degrees past the target (R95, L51). ON scales the pull by how far the target is above the wing plane: full pull at or above it, none once it is 1 degree below, linear between. Steady turns, where the target sits above the wings, keep the full pull. OFF is today's behaviour, bit-for-bit. The coordPull CSV column records the pull actually applied on both arms.", null, Dev));
            BelowSuppressClosureGate = cf.Bind("Control", "BelowSuppressClosureGate", false,
                new ConfigDescription(Internal + "Release the below-nose roll suppression when it stops working (backlog #82). For a target below the nose the law holds the wings level and pushes over instead of rolling to align, because rolling there finds a false 85-degree equilibrium. On 6 of 10 airframes that pushover barely closes the error: a 28-degree step below the nose takes 9-12 s to reach 2 degrees against 3-4 s above it, and switching the suppression off closes most of that gap (R66) but adds roll reversals on two airframes and slows two others. ON decides once, when each manoeuvre starts, from the shape of the step: a target below and well to the side (which has a real roll solution) is flown roll-and-pull from the first frame, while a target straight below keeps the shipped suppression. The decision holds until the next manoeuvre, so it cannot cycle. OFF is today's behaviour, bit-for-bit. The bSup CSV column records the suppression actually applied on both arms.", null, Dev));
            PitchTrueIntegral   = cf.Bind("Control", "PitchTrueIntegral", false,
                new ConfigDescription(Internal + "YawTrueIntegral v4 applied to the pitch fine integrator, on the body-frame pitch error. In a sustained banked turn the nose sags 0.3-0.9 deg below the target on every airframe measured (R57), and at that bank the lag is almost all body-vertical, which the yaw integrator cannot see (R65). The pitch integrator sits at its leak balance point, well short of its cap. ON, inside the fine cone and only once the pitch error has stayed parked (not changing by its own size within a second) for about half a second: the leak fades out and the wind rate rises up to 4x. ON also bleeds the integrator at 10/s while it opposes a pitch error above 0.5 deg. The manual-override reset and AoA-ceiling freeze are unchanged. Fixed-wing only. OFF is today's behaviour, bit-for-bit. The iPitch CSV column records the integrator on both arms.", null, Dev));
            BankSpeedFloor      = cf.Bind("Control", "BankSpeedFloor", 50f, new ConfigDescription(
                Internal + "Airspeed FLOOR (m/s) used inside the speed-correct bank physics phi=atan(omega*V/g) at both lockstep sites (Apply's shared bank target and the EvolvedLegacy law). The bank is sized in proportion to airspeed V; at very low speed / hover V->0 would collapse the commanded bank to nothing, so V is floored here to keep the maths sane (a gentle, sensible bank rather than zero). Has no effect above this speed. ~50 m/s is a safe floor; raise it if low-speed turns feel too weak, lower it toward true stall speed for more honest slow-flight banking. (v0.60: renamed from BankToTurnVmin — an old cfg line with that key is ignored and this binds at the identical default 50, so behaviour is unchanged.)",
                new AcceptableValueRange<float>(10f, 150f), Dev));
            EvolvedAlignHoldDeg = cf.Bind("Control", "EvolvedAlignHoldDeg", 5.0f, new ConfigDescription(
                Internal + "EvolvedLegacy law. When the total nose-off-marker angle (off) drops inside FineAngle, the roll blend would snap to pure wings-level (bigTurn->0) even if the target is still a few degrees SIDEWAYS — rolling to align stops early and the nose parks short. This knob keeps the roll-to-align contribution alive through the final degrees: the blend weight is MAX(bigTurn, lateralHold) where lateralHold = clamp01(|azErr|/EvolvedAlignHoldDeg), so as long as |azErr| exceeds this value the law keeps rolling to put the target at 12-o'clock instead of leveling early. When BOTH off and |azErr| are near zero the law settles wings-level on target — convergent, no limit cycle. ~5 deg is a reasonable start: raise if the nose still parks short or wings-level too early; lower toward 1-2 if it over-rolls past the target in the final stage.",
                new AcceptableValueRange<float>(0f, 15f), Dev));

            HeliForwardSpeed    = cf.Bind("Control", "HeliForwardSpeed", 60f, new ConfigDescription(
                Internal + "EvolvedLegacy + collective aircraft (takeoffDistance==0: helicopters / hover-VTOLs) only. FORWARD airspeed (m/s, nose-direction component of velocity) at/above which the aircraft is flown as a normal fixed-wing: bank-to-turn at full strength, regime blend heliBlend=0. Between this and HeliHoverSpeed the law smoothly ramps from bank-to-turn toward yaw-to-point. Has no effect on fixed-wing airframes (they're always heliBlend=0). On tilt-wing / swivel-duct VTOLs the live tilt/nozzle angle also drives the blend (the higher of the two wins). Default 60 m/s (v0.58, was 150) = where the game's own helo FBW yaw weathervane is fully faded in (40-60 m/s, decompiled HeloControlsFilter) — above it yaw commands sideslip the game actively fights, so bank-to-turn must own the turn. Raise if a fast heli still feels like it's pedalling the nose around, lower if forward flight feels mushy/over-banked.",
                new AcceptableValueRange<float>(20f, 300f), Dev));
            HeliHoverSpeed      = cf.Bind("Control", "HeliHoverSpeed", 20f, new ConfigDescription(
                Internal + "EvolvedLegacy + collective aircraft only. FORWARD airspeed (m/s) at/below which the aircraft is flown as a pure hover: bank fully suppressed (wings level, roll axis becomes a leveler), yaw authority raised by HeliYawScale so the tail rotor swings the nose onto the marker (heliBlend=1). Must be below HeliForwardSpeed. Also forced on whenever the game's AutoHover is engaged, regardless of speed. Default 20 m/s (v0.58, was 40) — roughly translational-lift speed, below which yaw-to-point is how a helicopter actually turns; raise toward HeliForwardSpeed for an earlier switch to yaw-pointing, lower toward 0 to keep banking down to a crawl.",
                new AcceptableValueRange<float>(0f, 150f), Dev));
            HeliYawScale        = cf.Bind("Control", "HeliYawScale", 2.0f, new ConfigDescription(
                Internal + "EvolvedLegacy + collective aircraft only. Yaw-authority multiplier blended in (by heliBlend) at full hover so the tail rotor becomes the primary heading driver once the wings are held level. The existing yaw term already points the nose toward the marker; in hover it's the only thing turning the aircraft, so it usually needs more authority than coordinated forward flight. 1 = no boost (same yaw as fixed-wing); ~2 is a firm pedal-turn. Raise if the nose swings onto a side target too slowly; lower if the nose wags/overshoots in hover.",
                new AcceptableValueRange<float>(0.5f, 5f), Dev));

            RecordRateHz        = cf.Bind("Recorder", "RecordRateHz", 20f, new ConfigDescription(
                Internal + "How many samples per second the maneuver recorder writes to the CSV. Higher = finer time resolution (bigger files); 20/s resolves a normal correction well without bloating the file. Sampling runs on the physics step, so very high values are capped by the fixed-update rate. THIS IS THE INSTRUMENT'S NYQUIST LIMIT AND IT HAS A MEASURED ALIASING TRAP. This is a bare time-throttle with no anti-alias filter, and against the ~59.8 Hz control loop the default does not even land on a uniform grid: it delivers a measured 16.0 Hz in a repeating 3-sample cycle (60,770 gaps of 0.050 s against 180,953 of 0.066-0.067 s). Because the autocorrelation lag an analyser can report is a whole number of samples, the frequencies it can return are QUANTISED to 1/(k*0.0625) — a comb whose teeth are about 12% apart at 1.9 Hz and 17% apart at 2.7 Hz. The corpus shows the comb directly: 2,706 published wobble-frequency values pile onto 2.29, 2.67 and 3.20 Hz with EMPTY BINS BETWEEN THEM. Those are properties of the sampler, not of the aircraft, so do not read a frequency near them as physics. Any run whose result IS a frequency — a describing-function test, anything where the prediction is that oscillation frequency scales with a gain or a rate limit — should pin this up to 50-60 in the CARD's own config[] rather than rely on the default, which buys 25-30 Hz of Nyquist and tightens the comb to about 3%. It is deliberately NOT raised globally: the recorder is one writer per aircraft on the game's main thread, the flush interval is counted in ROWS (50) rather than seconds, and lane cost is already superlinear, so tripling the row rate across a 16-lane batch spends the frame-time budget that the same batch's own frameMs column exists to protect.",
                new AcceptableValueRange<float>(5f, 60f), Dev));

#if HARNESS   // harness config is compiled out of the public build (no F1 entries)
            ScenarioRunKey      = cf.Bind("Scenario", "ScenarioRunKey", KeyCode.F6,
                "Key that runs the enabled TEST CARDS (F1 > 'Scenario Cards') on the aircraft you're flying. A card scripts the AIM MARKER — a fixed sequence of steps, sweeps and fine-tracking segments, world-fixed at card start — while the instructor flies it exactly as it flies your mouse, and the maneuver recorder captures the whole thing with each segment named in the CSV. That makes a change to the mod measurable: run the same card before and after, diff the two CSVs. Press again (or touch the stick) to abort. Default F6.");
            ScenarioRecordKey   = cf.Bind("Scenario", "ScenarioRecordKey", KeyCode.F5,
                "Key that RECORDS a test card from your own flying: press once, fly the maneuver with the mouse as usual, press again to save. What's recorded is the aim demand (where you pointed), sampled on the physics step and stored relative to the heading you started on — so replaying it commands exactly the same maneuver and is indistinguishable from a built-in card. Saved as JSON into BepInEx/config/wtmouseaim-cards/; rename the file to rename the card. Default F5.");
            ScenarioAbortKey    = cf.Bind("Scenario", "ScenarioAbortKey", KeyCode.F11,   // F4 until 2026-12: shared with SandboxKey, so one press aborted AND spawned
                "Panic key: immediately stops any running test card and hands the aim marker back to your mouse. Touching the stick / pedals does the same thing automatically, so this is only for stopping a card while hands-off. Default F11.");
            ScenarioEntryKey    = cf.Bind("Scenario", "ScenarioEntryKey", KeyCode.F3,
                "Key that puts the aircraft ON THE ENTRY CONDITION of the first enabled test card — its declared speed and altitude, wings level, nose on the horizon, heading unchanged, fuel set — WITHOUT starting the run. Use it to set up: press it, look around, press the run key when you're ready. It is the same placement a card start does, so what you get is exactly where the run would have begun. Default F3.");
            ScenarioCardSet     = cf.Bind("Scenario", "ScenarioCardSet", "",
                "Scripted-run override: a comma-separated list of card names to run, IN THIS ORDER, ignoring the per-card checkboxes (e.g. 'fixedwing-v1,rec-20260727-101500'). Leave EMPTY for normal use — then the checkboxes in 'Scenario Cards' decide. Cards whose airframe class doesn't match what you're flying are skipped either way.");
            ScenarioBatchQueue  = cf.Bind("Scenario", "ScenarioBatchQueue", "",
                "UNATTENDED BATCH QUEUE: a SEMICOLON-separated list of ScenarioCardSet values, each flown as its own complete fleet, one after another, from ONE press of the drone launch key (e.g. 'oblique-6-dwell;alpha-step-c;helo-hover'). Empty (default) = off, one press launches one fleet exactly as before. Each entry is a normal launch — its own preview, its own log lines, its own captures — so an entry can change the AIRFRAME ROSTER, the drone count, the replicate count and the A/B knob, none of which a multi-card selection can vary (those are fixed when the metal is spawned; see ScenarioCardSet for what a card CAN vary per card, which is its entry condition and its own overrides). The next entry launches only once the sky is completely empty — no drone alive and none still staggering in — plus a settle gap of DroneStaggerSec (minimum 3 s) so the last capture is closed and flushed before the next fleet spawns. The whole schedule is printed to the log before the first fleet flies, so a wrong entry is visible in the first ten seconds rather than six hours later. The drone despawn key CANCELS the rest of the queue: it is an abort, not a pause. Note this WRITES ScenarioCardSet as it goes, so whatever you had typed there is replaced by the last entry when the queue finishes.");
            ScenarioForceEntry  = cf.Bind("Scenario", "ScenarioForceEntry", true,
                new ConfigDescription(Owned + "PUT THE AIRCRAFT ON CONDITION when a card starts, instead of refusing to run until you fly there yourself. The card's declared entry speed and altitude are applied directly (wings level, nose on the horizon, heading unchanged) and the card's first segment absorbs the transient. Hand-flying to 'roughly 250 m/s at roughly 4000 m' is not repeatable to the 1-3% the metrics now resolve, so this removes the largest remaining run-to-run variable. Turn OFF to go back to the old behaviour, where a card outside its entry window simply refuses to start. Cards that declare no entry condition are unaffected either way.", null, CardOwned));
            ScenarioEntryFuel   = cf.Bind("Scenario", "ScenarioEntryFuel", 1.0f, new ConfigDescription(
                Owned + "Fuel ratio (0..1) set at card start, so every run of a card flies at the SAME MASS. Fuel burn is otherwise a one-way drift across a session: four back-to-back Ifrit runs lost 1255 kg (5.1% of gross), which is larger than the 1-3% run-to-run spread the metrics resolve — so an uncontrolled tank turns a mass trend into what looks like a law difference. 1.0 (full) is the default because it is a well-defined anchor every run can reach. Lower it to test the same card at a lighter weight. Set to 0 to leave fuel untouched. Requires ScenarioForceEntry. Does not touch stores: a card fires nothing, so loadout mass is already constant within a session.",
                new AcceptableValueRange<float>(0f, 1f), CardOwned));
            ScenarioThrottle    = cf.Bind("Scenario", "ScenarioThrottle", 0.7f, new ConfigDescription(
                Owned + "Throttle held for the WHOLE card, overriding your throttle axis so the energy profile is identical every run (your physical throttle is ignored while a card plays, and yours again the moment it ends). 0.7 is a CRUISE setting, chosen so the aircraft can still manoeuvre: v0.73 used the airframe's own cruiseThrottle, which turned out to be the AI's cruise-hold setpoint (0.9 on the Ifrit), lit the afterburner, and the card then over-G'd itself trying to fly a turn at a speed the airframe could not turn at. A baseline has to be a speed the plane can manoeuvre at, not its fastest. This is a fixed position, not a speed hold: entry speed is already forced and the demand sequence is fixed, so a fixed throttle makes the run repeatable without adding a second control loop fighting the one being measured. NOTE: exactly 0 is the game's airbrake trigger, so this is floored just above it.",
                new AcceptableValueRange<float>(0f, 1f), CardOwned));
            ScenarioRepeat      = cf.Bind("Scenario", "ScenarioRepeat", 1, new ConfigDescription(
                Owned + "REPLICATE COUNT: how many times the whole selection is flown, back to back, from ONE press of the run key. A single run of a card measures nothing on its own — every metric needs a spread before a change can be called real — and replicates were previously only reachable by typing a card name repeatedly into ScenarioCardSet, which is a text field nobody finds. Each replicate re-applies the entry condition (speed, altitude, attitude, fuel) and writes its OWN capture file, so 4 replicates give 4 independent CSVs, not one long one. The selection repeats as a BLOCK (A,B,A,B — not A,A,B,B) so that any one-way drift across the session lands on every card equally instead of stacking on the last one.",
                new AcceptableValueRange<int>(1, 20), CardOwned));
            ScenarioArmToggle   = cf.Bind("Scenario", "ScenarioArmToggle", "",
                new ConfigDescription(Owned + "A/B ARM: the name of an ON/OFF setting to alternate BETWEEN REPLICATES, so one press of the run key flies both sides of a change. Empty (default) = off, every run flies whatever the config says. Give it a setting name as it appears in the F1 panel — 'IntegralStallGate', 'BelowAlignSuppress', 'YawTrueIntegral' — or 'Section/Key' if it is not in the Control section. The arms run ABBA (off, on, on, off, off, on, on, off...), NOT A-times-N then B-times-N: a session drifts one way (the aircraft is somewhere else on the map, the air is different, the airframe is older), and a blocked design turns that drift into what reads as a real effect. Measured on ten identical replicates of one card: a first-half/second-half split produced 0.077 deg of pure drift against that split's own 0.073 deg detection threshold, i.e. changing NOTHING scored as significant. ABBA lands the drift on both arms equally. Use a run count that is a multiple of 4 (cards x ScenarioRepeat) or the balance is only approximate — the schedule and its A/B tally are printed to the log before the batch flies. Each capture names its own arm on the '# config' header line (arm=0 is A / arm=1 is B, armKnob= names the setting), so the arm is recoverable from the file with no filename convention. SINCE v0.94 THIS RUNS ON A WHOLE FLEET AT ONCE: the arm is per-aircraft state read through that aircraft's controller, so every drone flies its own independent ABBA and a 10-airframe attribution batch is one launch instead of ten serial ones. Nothing writes this setting any more — its own value is only the DEFAULT for anything not being swept, so your own aircraft keeps flying whatever you left in F1 while a batch sweeps around you, and there is nothing to put back at the end. Named here only when the card does not name its own 'armToggle', which wins.", null, CardOwned));

            DroneEnabled        = cf.Bind("Drone", "DroneEnabled", false,
                "Master ON/OFF for the UNCREWED TEST HARNESS (v0.81). When ON, a hotkey spawns aircraft nobody is sitting in, flies them, and despawns them — the point being that a test card no longer needs a human in a cockpit for its full length, and that several replicates can fly SIDE BY SIDE instead of back to back. OFF by default and genuinely inert while off: the spawn/despawn keys are not even read, no aircraft is created, and the per-aircraft seam that writes drone controls costs one integer compare per aircraft per physics step. Requires an ACTIVE SERVER — single player counts (single player is a host) and so does hosting a multiplayer game, but as a multiplayer CLIENT the spawn is refused with a log line rather than attempted. v0.87: each drone STARTS A TEST CARD as soon as it is airborne (whichever cards are ticked in 'Scenario Cards' for its airframe class) and flies it with THIS MOD'S CONTROL LAW, writing its own CSV — so a drone capture and a hand-flown capture measure the same thing. With no card enabled for that airframe it says so in the log and just holds wings-level; that trivial hold is NOT the control law and must never be compared against one.");
            DroneSpawnKey       = cf.Bind("Drone", "DroneSpawnKey", KeyCode.F2,
                "Key that launches DroneCount test drones, DroneStaggerSec apart, in parallel lanes abeam of you (8 km out, 6 km between lanes, on your current heading — so they can never converge on you or on each other; the gap is sized by the sustained-turn cards, whose 360 at the bank clamp is a 4.1 km circle). Only read while DroneEnabled is on. Each drone appears at DroneSpawnAlt / DroneSpawnSpeed, starts its own test card (v0.87 — wings-level if no card is enabled for its airframe class), and shows on the map as an unaffiliated icon. Default F2.");
            DroneDespawnKey     = cf.Bind("Drone", "DroneDespawnKey", KeyCode.F9,
                "Key that removes EVERY live test drone and cancels any launch still staggering in. Safe to press when there are none. Only read while DroneEnabled is on. Note that removing a unit posts a kill message to the HUD — that is the game's own removal path, not a bug. Default F9.");
            DroneAirframe       = cf.Bind("Drone", "DroneAirframe", "Multirole1",
                new ConfigDescription(Owned + "Which airframe the drones spawn as, by its Encyclopedia jsonKey — the SAME key a mission file uses in its 'aircraft[].type' field (see harness/WTM-Range/WTM-Range.json). 'Multirole1' is the key the test range already flies. A COMMA LIST spawns a MIXED batch, one key per lane, wrapping if the list is shorter than DroneCount ('Multirole1, CAS1' with DroneCount 4 gives two of each). The 13 real keys are Fighter1, Multirole1, SmallFighter1, trainer, VTOLTrainer1, CAS1, COIN, EW1, FastBomber1, Darkreach (fixed-wing), AttackHelo1, UtilityHelo1, QuadVTOL1 (rotary/tiltwing) — read them off Encyclopedia.Lookup, not off a doc example. NOTE that since v0.91 a CARD's own airframe field is also a comma list and overrides this one entirely, which is the intended way to drive a batch. An unknown key refuses that lane with a log line naming it: with a single key that cancels the launch (the next lane would fail identically), with a list only that lane is skipped and the rest fly. Each capture records the airframe it ACTUALLY flew, in its .airframe.json sidecar and its filename — compare-runs.py groups on that and refuses to pool across airframes.", null, CardOwned));
            DroneSpawnAlt       = cf.Bind("Drone", "DroneSpawnAlt", 4000f, new ConfigDescription(
                Owned + "Altitude (m MSL) the drones are placed at. Expressed in the same frame as a card's startAlt and the recorder's alt column, so a drone card and a hand-flown card can be compared directly. Keep it well clear of the ground: the drones spawn AIRBORNE on purpose — the game's parked pilot state cuts the throttle and sets the wheel brake below 1 m radar altitude, and a drone that lands in that state never takes off again.",
                new AcceptableValueRange<float>(500f, 12000f), CardOwned));
            DroneAltDeckM       = cf.Bind("Drone", "DroneAltDeckM", 3000f, new ConfigDescription(
                Owned + "ALTITUDE DECKS (v0.99). 0 = off, and off is byte-identical to the single-ring layout: every lane at DroneSpawnAlt. Above 0 the fleet is split over TWO decks, half the lanes at DroneSpawnAlt minus half this value and half at plus half of it — assigned on a Latin-square diagonal over (roster pass, airframe), so every airframe flies BOTH decks whatever the length of the airframe list. The 3000 default puts a card declaring 4500 m onto decks at 3000 and 6000 m, the band the roster is characterised over. Two things it buys. (1) PACKING: the lane ring's radius is set by the 6 km gap between neighbours, so halving the lanes per ring roughly halves the radius, and radius is a measured noise axis (float32 grain scales with distance to the world origin: r(origDist, gJitterG) = 0.948). (2) AIR DENSITY AS A BALANCED FACTOR: rho(3 km)/rho(6 km) = 1.38, crossed with airframe rather than confounded with it — a far cleaner dynamic-pressure lever than throttle, which straddles a mixed fleet. Both deck altitudes must stay inside what the airframes can fly: this is applied ON TOP OF the card's own startAlt, and the entry-speed gate reads SEA-LEVEL stall numbers, so a big spread over a high card can put the upper deck near its stall.",
                new AcceptableValueRange<float>(0f, 8000f), CardOwned));
            DroneSpawnSpeed     = cf.Bind("Drone", "DroneSpawnSpeed", 250f, new ConfigDescription(
                Owned + "Airspeed (m/s) the drones are given at spawn, along their spawn heading. 250 matches the built-in cards' entry condition, so a drone starts where a crewed run starts. Too low and the airframe mushes before the hold establishes; too high and it is above the speed its own turn demand would be derived at.",
                new AcceptableValueRange<float>(50f, 500f), CardOwned));
            DroneCount          = cf.Bind("Drone", "DroneCount", 1, new ConfigDescription(
                Owned + "How many drones ONE press of the spawn key launches. This is the whole reason the harness exists: replicates flown back to back cost wall clock linearly, replicates flown side by side cost one card length total. Start at 1 while you are checking the harness behaves, then raise it — every extra drone is a full-fidelity aircraft in the physics job, so the frame cost is real.",
                new AcceptableValueRange<int>(1, 16), CardOwned));
            DroneStaggerSec     = cf.Bind("Drone", "DroneStaggerSec", 3f, new ConfigDescription(
                Owned + "Seconds between consecutive drone launches. NOT cosmetic, and not about spawn cost: replicates are only independent samples if a disturbance cannot hit them all in the same place. A frame hitch lands on whatever segment is running when it happens, so launching N drones on the same instant means one hitch corrupts the same segment in all N runs identically — which destroys exactly the independence the replicates were flown for. Offsetting the launches offsets their segment boundaries. 0 = simultaneous (don't, unless you are deliberately testing that claim); a few seconds is plenty, since it only has to exceed the length of a typical hitch. Hitches over 50 ms are logged as '[drone] frame hitch' so this stays a measurement rather than an article of faith.",
                new AcceptableValueRange<float>(0f, 30f), CardOwned));

            // SANDBOX (v0.95). Nothing to do with the drone harness — this is for HAND-flying the law.
            // Deliberately its own section and its own key: overloading DroneSpawnKey would mean the
            // operator's "put me in the air" and the batch launcher fire on the same press, and the
            // alt/speed knobs are separate for the same reason — reusing DroneSpawnAlt would make
            // setting up a hand-flight silently re-band the next batch.
            BlindKey            = cf.Bind("Sandbox", "BlindKey", KeyCode.Home,
                "Blind comparison of LiftVectorLaw with the shipped law, hand-flown. The first press starts a pair, each further press swaps between its two sides in flight. Once both are flown: PageUp = the one you are flying is better, PageDown = it is worse, End = same. Which was which shows after 10 pairs.");
            SandboxKey          = cf.Bind("Sandbox", "SandboxKey", KeyCode.F4,
                "Key that puts YOU airborne, for hand-flying the control law without setting up a mission. IN AN AIRCRAFT ALREADY: it is placed at SandboxAlt/SandboxSpeed, wings level, on its current heading and over its current position — nothing is spawned and nothing is lost. NOT IN ONE (spectating, ejected, on the ramp): an aircraft of type SandboxAirframe is spawned around you, airborne and already at speed, and the game puts you in it. Requires an ACTIVE SERVER, exactly like the drone harness — single player is a host, so single player and hosting both work; as a multiplayer client it refuses with a log line. Unlike the drone keys this is read whether or not DroneEnabled is on, because it is not part of the harness. Default F4.");
            SandboxAirframe     = cf.Bind("Sandbox", "SandboxAirframe", "Multirole1", new ConfigDescription(
                "Which airframe to spawn you into when you are NOT already in one, by Encyclopedia jsonKey. Ignored when you are already flying — that case places the aircraft you are in, whatever it is. This is a single key, NOT a comma list: it is one aircraft for one pilot, unlike DroneAirframe which is a per-lane list for a fleet.",
                new AcceptableValueList<string>(
                    "Fighter1", "Multirole1", "SmallFighter1", "trainer", "VTOLTrainer1",
                    "CAS1", "COIN", "EW1", "FastBomber1", "Darkreach",
                    "AttackHelo1", "UtilityHelo1", "QuadVTOL1")));
            SandboxAlt          = cf.Bind("Sandbox", "SandboxAlt", 4000f, new ConfigDescription(
                "Altitude (m MSL) you are placed or spawned at. Same frame as a card's startAlt and the recorder's alt column, so a hand-flown capture lines up with a drone capture. Well clear of the ground on purpose: the game's parked pilot state cuts throttle and sets the wheel brake below 1 m radar altitude.",
                new AcceptableValueRange<float>(500f, 12000f)));
            SandboxSpeed        = cf.Bind("Sandbox", "SandboxSpeed", 250f, new ConfigDescription(
                "Airspeed (m/s) you are given, along your current heading. 250 matches the shipped cards' entry condition. NOT envelope-checked the way a drone lane is (v0.92 gates those pre-spawn): you are a pilot, not a batch, and refusing to place you would be more annoying than a slow acceleration — but a value outside the airframe's envelope will simply decay or overspeed, so check AIRFRAMES.md if the number matters.",
                new AcceptableValueRange<float>(0f, 500f)));

#endif
            AnomalyOvershootDeg = cf.Bind("HUD", "AnomalyOvershootDeg", 5.0f, new ConfigDescription(
                Internal + "Overshoot sensitivity: how far (deg) the nose must rebound past its closest approach to the marker before the anomaly log flags an overshoot. Only counts once the nose actually arrived (closest approach < 5deg), so it flags a genuine crossing of the marker rather than mid-manoeuvre wobble. Lower = flags smaller overshoots (noisier log); higher = only flags gross ones.",
                new AcceptableValueRange<float>(0.5f, 20f), Dev));
            AnomalyOverRollDeg  = cf.Bind("HUD", "AnomalyOverRollDeg", 12.0f, new ConfigDescription(
                Internal + "Over-roll sensitivity: how far (deg) the actual bank may exceed the bank-angle servo's target before the anomaly log flags an over-roll. Lower = stricter; higher = only flags large bank overshoots.",
                new AcceptableValueRange<float>(2f, 45f), Dev));
            AnomalyLowSpeed     = cf.Bind("HUD", "AnomalyLowSpeed", 70.0f, new ConfigDescription(
                Internal + "Speed (m/s) below which the anomaly log flags YAW-WAG — the nose wagging left/right on the takeoff roll / low-speed regime, where rudder authority is low and the cruise-tuned yaw loop over-corrects. Set near your typical rotation/climb-out speed; 0 disables the check in practice.",
                new AcceptableValueRange<float>(0f, 200f), Dev));
            AnomalyWobbleSpeed  = cf.Bind("HUD", "AnomalyWobbleSpeed", 200.0f, new ConfigDescription(
                Internal + "Speed (m/s) ABOVE which the anomaly log flags ROLL-WOBBLE — a small roll limit-cycle (the bank rocking back and forth a little, the +/-0.1-ish roll output you see jittering in the top-left at high speed) that the cruise-tuned roll loop falls into at high dynamic pressure, where the ailerons are far more effective than at the tuning speed. Flagged only while roughly on-heading (small off) so a normal hard turn doesn't trip it. Set near the speed where you first feel the bank get twitchy; very high = effectively disables the check.",
                new AcceptableValueRange<float>(50f, 600f), Dev));
            AnomalyContext      = cf.Bind("HUD", "AnomalyContext", true,
                new ConfigDescription(Internal + "When an anomaly fires, also emit one compact [anomaly:trail] line with the last ~20 frames of state (off, bank vs target, P/R/Y outputs, yaw rate, speed) so the LEAD-UP to the event is visible without any continuous logging. Throttled to once per second. Turn off for the leanest possible log.", null, Dev));


            // "I broke it, fix it please" — a real button in the F1 (ConfigurationManager) menu that
            // restores every MouseAim setting to its default. The custom drawer below replaces the usual
            // checkbox with the button; the bound bool is just a carrier (its value is never read).
            ResetToDefaults = cf.Bind("ZZZ - Panic Button", "I broke it, fix it please", false, new ConfigDescription(
                "Click to reset ALL of this mod's settings (camera, control law, keybinds, HUD — everything) back to their defaults. Use this if you've tuned yourself into a corner and want a clean slate.",
                null, new ConfigurationManagerAttributes { CustomDrawer = DrawResetButton, HideDefaultButton = true, HideSettingName = true }));
            _file = cf;

            // Config logging (v0.29): dump the full control law ONCE at startup, then log just the
            // changed entry whenever a value is edited live (F1 menu) — so the log always shows what
            // gains produced any [anomaly]/[maneuver] line, without bloating each event line.
            cf.SettingChanged += (_, e) =>
            {
                var s = e.ChangedSetting;
                WTMouseAimPlugin.Log.LogInfo($"[config] {s.Definition.Section}/{s.Definition.Key} = {s.BoxedValue}");
                // Mirror the change into any active recording so a mid-run tuning edit is inline with
                // the data (no-op when not recording). Lets the CSV alone explain a feel change.
                ManeuverRecorder.NoteConfigChange(s.Definition.Section, s.Definition.Key, s.BoxedValue);
            };
            // One ConfigEntry<bool> per test card (built-in + every JSON in the cards folder), so the
            // F1 panel is the enable/disable checklist without a line of custom UI. Fail-soft: a bad
            // card file is skipped with a log line. Bound last so the descriptions can quote the keys.
#if HARNESS
            ScenarioPlayer.BindCards(cf);
#endif
            LogSnapshot();
        }

        // One compact line with every control-law knob — the single source of truth for the gain dump,
        // reused by the startup/reset log line (LogSnapshot) AND the maneuver-recorder CSV header so a
        // recording is self-describing without cross-referencing the BepInEx log. Includes the active law.
        //
        // v0.94 — TAKES THE AIRCRAFT'S CONTROLLER, and that is not decoration. The five `(A/B lever)`
        // bools are no longer read off these entries by the law: a swept aircraft reads its own arm
        // through ChaseController.Arm(). Printing `Value` here would put the operator's F1 setting on
        // the same line as `arm=1`, i.e. a capture contradicting itself about the one knob the whole
        // run is measuring. So the levers are printed through the SAME Arm() the law used — one
        // definition of "what did this aircraft actually fly", not a second one that can drift.
        // A null controller (the startup log line, a capture whose aircraft could not be resolved)
        // falls back to the live config, which is the truth when nothing is being swept.
        public static string SnapshotString(ChaseController arm = null, string armTag = "")
        {
            bool iStall    = arm != null ? arm.Arm(IntegralStallGate)     : IntegralStallGate.Value;
            bool belowSup  = arm != null ? arm.Arm(BelowAlignSuppress)    : BelowAlignSuppress.Value;
            bool aoaFloorR = arm != null ? arm.Arm(AoaSchedFloorRelative) : AoaSchedFloorRelative.Value;
            bool leadCont  = arm != null ? arm.Arm(LeadFloorContinuous)   : LeadFloorContinuous.Value;
            bool pEffRelax = arm != null ? arm.Arm(PitchEffRelax)         : PitchEffRelax.Value;
            bool yawInt    = arm != null ? arm.Arm(YawTrueIntegral)       : YawTrueIntegral.Value;
            bool pitchInt  = arm != null ? arm.Arm(PitchTrueIntegral)     : PitchTrueIntegral.Value;
            bool bsGate    = arm != null ? arm.Arm(BelowSuppressClosureGate) : BelowSuppressClosureGate.Value;
            bool pitchFF   = arm != null ? arm.Arm(PitchRateFeedForward)  : PitchRateFeedForward.Value;
            bool pullFlown = arm != null ? arm.Arm(CoordPullFlownBank)    : CoordPullFlownBank.Value;
            bool pullLift  = arm != null ? arm.Arm(CoordPullLiftSide)     : CoordPullLiftSide.Value;
            bool liftVec   = arm != null ? arm.Arm(LiftVectorLaw)         : LiftVectorLaw.Value;
            bool crash     = arm != null ? arm.Arm(CrashProtection)       : CrashProtection.Value;
            bool turnFF    = arm != null ? arm.Arm(PitchTurnFeedForward)  : PitchTurnFeedForward.Value;
            // v1.0.1 — scoped culture swap, same reasoning as ManeuverRecorder.Sample: this builds the
            // '# config' header EVERY offline tool parses (scorecard.py's cfg_params() regex reads the
            // numbers straight out of it), and it is one return expression of a dozen concatenated
            // interpolated pieces. Wrapping each piece would be a dozen chances to forget one on the next
            // knob added; enclosing the whole build cannot be forgotten. Restored in `finally`.
            var prevCulture = System.Globalization.CultureInfo.CurrentCulture;
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            try
            {
            return
                $"law=EvolvedLegacy sens={PitchYawSensitivity.Value:0.0} chaseDamp={ChaseDamping.Value:0.00} " +
                $"pitchG={PitchGain.Value:0.0} yawG={YawGain.Value:0.0} rollG={RollGain.Value:0.00} rollDamp={RollDamping.Value:0.00} rollSm={RollRateSmoothing.Value:0.00} " +
                $"bankGain={FineBankGain.Value:0.0} bankDz={FineBankDeadzone.Value:0.0} maxBank={MaxBankAngle.Value:0} " +
                $"fineAng={FineAngle.Value:0} fineBoost={FineGainBoost.Value:0.0} align={AlignAngle.Value:0} " +
                $"coord={RollPitchCoordination.Value:0.00} brake={PitchBrake.Value:0.00} yawSc={TurnYawScale.Value:0.00} slew={OutputSlew.Value:0.0} " +
                $"iGain={FineIntegralGain.Value:0.00} iLeak={FineIntegralLeak.Value:0.00} iCap={FineIntegralCap.Value:0.00} " +
                $"yawAssist={(YawAssistEnabled.Value ? 1 : 0)} yaStr={YawAssistStrength.Value:0.00} yaResp={YawAssistResponse.Value:0.00} " +
                $"coordPull={CoordPullGain.Value:0.00} coordCap={CoordPullCap.Value:0.00} bankAuth={BankAuthGain.Value:0.0} yawFade={YawWeakFade.Value:0.00} " +
                $"trGain={AssistTurnRateGain.Value:0.00} pullRel={CoordPullReleaseAngle.Value:0.0} alignHold={EvolvedAlignHoldDeg.Value:0.0} " +
                $"leadT={TurnLeadTime.Value:0.00} bankSlew={BankSlewRate.Value:0} " +
                // v0.99.1: relLead= is gone with the knob. Deliberately NOT replaced by a constant `1` —
                // a header field that can only take one value is noise, and archived captures keep theirs.
                $"iStall={(iStall ? 1 : 0)} " +
                $"belowSup={(belowSup ? 1 : 0)} " +
                // The two hypothesis levers. Printed through Arm() for the same reason the four above are:
                // a swept aircraft must not put the operator's F1 setting on the same line as its own arm=.
                $"aoaFloorR={(aoaFloorR ? 1 : 0)} leadCont={(leadCont ? 1 : 0)} pEffRelax={(pEffRelax ? 1 : 0)} yawInt={(yawInt ? 1 : 0)} pitchInt={(pitchInt ? 1 : 0)} bsGate={(bsGate ? 1 : 0)} pitchFF={(pitchFF ? 1 : 0)} pullFlown={(pullFlown ? 1 : 0)} pullLift={(pullLift ? 1 : 0)} pitchTurnFF={(turnFF ? 1 : 0)} liftVec={(liftVec ? 1 : 0)} crash={(crash ? 1 : 0)} crashSec={CrashProtectionSeconds.Value:0.##} liftPushG={LiftVectorPushG.Value:0.0} " +
                // v0.84 A/B ARM, empty unless a suite is interleaving one. Here rather than on its own
                // header line because '# config' is the line every offline tool already parses — the
                // bare `arm=` number falls straight out of scorecard.py's existing cfg_params() regex
                // with no Python change, and `armKnob=` (non-numeric, so that regex skips it) says
                // which knob, because "arm=1" is only meaningful next to the name of what was swept.
                // v0.94: passed IN (per aircraft) rather than read from a static — see ArmTagFor.
                armTag +
                $"heliFwd={HeliForwardSpeed.Value:0} heliHover={HeliHoverSpeed.Value:0} heliYawSc={HeliYawScale.Value:0.00}";
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = prevCulture; }
        }

        // Emit the gain dump to the BepInEx log at startup/reset so the log is self-describing for tuning.
        // Live edits are logged per-entry via SettingChanged above.
        public static void LogSnapshot()
        {
            WTMouseAimPlugin.Log.LogInfo($"[config {SnapshotString()}]");
        }

        public static void ApplyPreset(FlightPreset preset)
        {
            bool prevSave = _file != null && _file.SaveOnConfigSet;
            if (_file != null) _file.SaveOnConfigSet = false;
            try
            {
                switch (preset)
                {
                    case FlightPreset.Cruise:
                        SetIfChanged(PitchYawSensitivity,   2.00f);
                        SetIfChanged(ChaseDamping,          0.35f);
                        SetIfChanged(PitchBrake,            0.45f);
                        SetIfChanged(OutputSlew,            4.00f);
                        SetIfChanged(MaxBankAngle,         45.00f);
                        SetIfChanged(RollGain,              0.75f);
                        SetIfChanged(RollDamping,           0.48f);
                        SetIfChanged(RollPitchCoordination, 0.95f);
                        SetIfChanged(AlignAngle,           30.00f);
                        SetIfChanged(FineBankGain,          2.20f);
                        SetIfChanged(FineBankDeadzone,      3.50f);
                        SetIfChanged(FineGainBoost,         2.00f);
                        SetIfChanged(AssistTurnRateGain,    0.65f);
                        SetIfChanged(CoordPullGain,         0.65f);
                        SetIfChanged(CoordPullCap,          0.65f);
                        SetIfChanged(BankSlewRate,         45.00f);
                        break;

                    case FlightPreset.Default:
                        SetIfChanged(PitchYawSensitivity,   3.00f);
                        SetIfChanged(ChaseDamping,          0.25f);
                        SetIfChanged(PitchBrake,            0.35f);
                        SetIfChanged(OutputSlew,            6.00f);
                        SetIfChanged(MaxBankAngle,         72.00f);
                        SetIfChanged(RollGain,              1.00f);
                        SetIfChanged(RollDamping,           0.40f);
                        SetIfChanged(RollPitchCoordination, 0.90f);
                        SetIfChanged(AlignAngle,           25.00f);
                        SetIfChanged(FineBankGain,          3.00f);
                        SetIfChanged(FineBankDeadzone,      2.50f);
                        SetIfChanged(FineGainBoost,         2.50f);
                        SetIfChanged(AssistTurnRateGain,    0.90f);
                        SetIfChanged(CoordPullGain,         0.80f);
                        SetIfChanged(CoordPullCap,          0.85f);
                        SetIfChanged(BankSlewRate,         60.00f);
                        break;

                    case FlightPreset.Dogfight:
                        SetIfChanged(PitchYawSensitivity,   4.50f);
                        SetIfChanged(ChaseDamping,          0.20f);
                        SetIfChanged(PitchBrake,            0.25f);
                        SetIfChanged(OutputSlew,           11.00f);
                        SetIfChanged(MaxBankAngle,         85.00f);
                        SetIfChanged(RollGain,              1.35f);
                        SetIfChanged(RollDamping,           0.28f);
                        SetIfChanged(RollPitchCoordination, 0.75f);
                        SetIfChanged(AlignAngle,           16.00f);
                        SetIfChanged(FineBankGain,          4.00f);
                        SetIfChanged(FineBankDeadzone,      1.50f);
                        SetIfChanged(FineGainBoost,         3.00f);
                        SetIfChanged(AssistTurnRateGain,    1.25f);
                        SetIfChanged(CoordPullGain,         0.95f);
                        SetIfChanged(CoordPullCap,          1.00f);
                        SetIfChanged(BankSlewRate,         95.00f);
                        break;
                }
            }
            finally
            {
                if (_file != null)
                {
                    _file.SaveOnConfigSet = prevSave;
                    if (prevSave) _file.Save();
                }
            }
            WTMouseAimPlugin.Log.LogInfo($"[config] Applied preset: {preset}");
            LogSnapshot();
        }

        private static void SetIfChanged(ConfigEntry<float> entry, float value)
        {
            if (entry != null && !Mathf.Approximately(entry.Value, value))
                entry.Value = value;
        }

        private static void DrawPresetButtons(ConfigEntryBase _)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Cruise", "Smooth, gentle banks (45° max) and calmer sensitivity for transit."), GUILayout.ExpandWidth(true), GUILayout.Height(24f)))
                ApplyPreset(FlightPreset.Cruise);
            GUILayout.Space(4f);
            if (GUILayout.Button(new GUIContent("Default", "Balanced all-around flight control settings."), GUILayout.ExpandWidth(true), GUILayout.Height(24f)))
                ApplyPreset(FlightPreset.Default);
            GUILayout.Space(4f);
            if (GUILayout.Button(new GUIContent("Dogfight", "Snappy response, 85° max bank, faster roll-in and slew for BFM."), GUILayout.ExpandWidth(true), GUILayout.Height(24f)))
                ApplyPreset(FlightPreset.Dogfight);
            GUILayout.EndHorizontal();
        }

        private static void DrawTuningGuide(ConfigEntryBase _)
        {
            var style = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true };
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("<b>Wobbly / oscillating?</b>", style);
            GUILayout.Label("• <b>Increase:</b> Chase Damping, Roll Rate Smoothing, Turn Lead Time, Fine Bank Deadzone", style);
            GUILayout.Label("• <b>Reduce:</b> Pitch/Yaw Sensitivity, Fine Gain Boost, Bank Slew Rate, Turn-Rate Bank Gain", style);
            GUILayout.Space(4f);
            GUILayout.Label("<b>Too sharp / twitchy / overshooting?</b>", style);
            GUILayout.Label("• <b>Reduce:</b> Pitch/Yaw Sensitivity, Output Slew, Roll Gain, Turn-Rate Bank Gain, Fine Gain Boost", style);
            GUILayout.Label("• <b>Increase:</b> Chase Damping, Pitch Brake, Mouse Smoothing, Roll/Pitch Coordination", style);
            GUILayout.EndVertical();
        }

        // Custom F1-menu widget for ResetToDefaults: a single button instead of a checkbox.
        private static void DrawResetButton(ConfigEntryBase _)
        {
            if (GUILayout.Button(new GUIContent("Reset All Settings to Defaults",
                    "Reset every MouseAim setting back to its default."), GUILayout.ExpandWidth(true), GUILayout.Height(24f)))
                ResetAllToDefaults();
        }

        // Walk every bound entry and restore its default. Setting BoxedValue fires SettingChanged, so
        // each restored knob is logged via the hook in Bind(); we add one summary line + a fresh snapshot.
        // Player settings that are not at their default, for UsageStats.cs. Switches and numbers only: no key binds, no free text.
        internal static System.Collections.Generic.Dictionary<string, string> ChangedPlayerSettings()
        {
            var d = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var def in _file.Keys)
            {
                var e = _file[def];
                if (e.SettingType != typeof(bool) && e.SettingType != typeof(float) && e.SettingType != typeof(int)) continue;
                if (def.Section == "Privacy" || def.Section == "Presets" || System.Array.IndexOf(e.Description.Tags, Dev) >= 0 || Equals(e.BoxedValue, e.DefaultValue)) continue;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                // Two digits: a slider's seven would make a player recognisable by their settings alone.
                d[def.Section + "/" + def.Key] = e.BoxedValue is float f ? double.Parse(f.ToString("G2", inv), inv).ToString(inv) : System.Convert.ToString(e.BoxedValue, inv);
            }
            return d;
        }

        private static void ResetAllToDefaults()
        {
            if (_file == null) return;
            var defs = new System.Collections.Generic.List<ConfigDefinition>(_file.Keys);
            foreach (var def in defs)
            {
                var entry = _file[def];
                if (entry == null || entry == ResetToDefaults || entry == PresetButtons || entry == TuningGuideInfo || def.Section == "Privacy") continue; // UI carriers; privacy choice is not tuning
                if (!Equals(entry.BoxedValue, entry.DefaultValue))
                    entry.BoxedValue = entry.DefaultValue;
            }
            WTMouseAimPlugin.Log.LogInfo("[config] ALL settings reset to defaults.");
            LogSnapshot();
        }
    }

    // Minimal stand-in for BepInEx.ConfigurationManager's attributes class. ConfigurationManager finds
    // it in a ConfigDescription's tags by TYPE NAME via reflection (no hard assembly reference needed),
    // then reads these fields — so a local copy carrying just the bits we use drives the in-menu button.
    internal sealed class ConfigurationManagerAttributes
    {
        public System.Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
        public bool? HideSettingName;
        // ConfigurationManager binds these by REFLECTION on the field name, so adding one is the whole
        // integration. `IsAdvanced` folds a setting away unless the operator ticks "Advanced settings"
        // — which is how the v1.0.2 card-owned knobs are demoted without being deleted. See Cfg.CardOwned.
        public bool? IsAdvanced;
        // v1.0.7 player menu: display category, in-category position (sorted DESCENDING) and label.
        public string Category;
        public int? Order;
        public string DispName;
    }
}
