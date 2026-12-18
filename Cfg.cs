using BepInEx.Configuration;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    // ---------------------------------------------------------------------------------------------
    // Live-tunable config (BepInEx.ConfigurationManager can edit these in-game with F1).
    internal static class Cfg
    {
        internal enum FlightPreset
        {
            Cruise,
            Default,
            Dogfight
        }

        public static ConfigEntry<bool>    Enabled;
        public static ConfigEntry<KeyCode> ToggleKey; // master enable/disable hotkey (default F10)

        // --- Presets (Cruise / Default / Dogfight) — unbound by default (KeyCode.None)
        public static ConfigEntry<KeyCode> CruisePresetKey;
        public static ConfigEntry<KeyCode> DefaultPresetKey;
        public static ConfigEntry<KeyCode> DogfightPresetKey;
        public static ConfigEntry<bool>    PresetButtons;   // F1-menu custom drawer carrier
        public static ConfigEntry<bool>    TuningGuideInfo; // F1-menu custom drawer carrier (wobbly / sharp info)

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

        // --- Chase law (writes flight controls). Per-axis gains may be negative to flip a sign.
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
        public static ConfigEntry<float> ManualHandoffTime;   // >0: any input fully disables the instructor on ALL axes until this many sec after the last input (global hard handoff)
        public static ConfigEntry<float> ManualHandoffAimTime; // hold time used instead of ManualHandoffTime while AIMING (RMB/free-look NOT held): instructor resumes toward the untouched marker this many sec after release
        public static ConfigEntry<float> ManualReturnTime;    // sec for an axis to ease back to mouse-aim after release
        public static ConfigEntry<float> ManualDeadzone;      // how far a manual axis must move before it counts as input

        // --- Fine capture (the last few degrees).
        public static ConfigEntry<float> FineAngle;           // deg: cone inside which the fine-capture aids ramp in
        public static ConfigEntry<float> FineGainBoost;       // extra proportional gain at zero offset (0 = off)
        public static ConfigEntry<float> FineBankGain;        // deg of target bank per deg of azimuth error (the bank-servo gain)
        public static ConfigEntry<float> FineBankDeadzone;    // deg of azimuth error below which the bank servo commands ZERO bank (anti fine-cone roll wobble)

        // --- Fine integrator (kills the steady-state residual the FBW rate-command leaves; v0.24).
        public static ConfigEntry<float> FineIntegralGain;    // Ki: integrator wind-in rate (0 = off)
        public static ConfigEntry<float> FineIntegralLeak;    // 1/s: bleed toward zero (anti-windup)
        public static ConfigEntry<float> FineIntegralCap;     // max stick units the integrator may add per axis

        // --- Measured-reactive bank-and-pull assist (v0.35).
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
        public static ConfigEntry<float> BankSlewRate;        // deg/s: rate limit on EvolvedLegacy's bank target (v0.54 anti-relay)
        public static ConfigEntry<bool>  MarkerRateFeedForward; // v0.78: feed the marker's own azimuth rate into the turn demand (A/B lever)
        // v0.99.1: RelativeTurnLead (v0.83) was DELETED — knob and branch, not defaulted-off. R39-D swept it
        // 8 lanes x n=8 and it moved the standing error 0.2-3.8% against a 0.1-4.7% null contrast, so the
        // A/B is spent; the lead is now unconditionally the relative (true-derivative) rate the default flew.
        // An old cfg line with that key is simply ignored, exactly as BankToTurnVmin's was in v0.60.
        public static ConfigEntry<bool>  IntegralStallGate;     // v0.83: wind the fine integrator on error PERSISTENCE, not error magnitude (A/B lever)
        public static ConfigEntry<bool>  BelowAlignSuppress;    // v0.85: below-nose roll-to-align suppression keyed to ROLL-INVARIANT belowness (A/B lever)
        public static ConfigEntry<bool>  AlignRateLead;         // v0.85: rate lead on the roll-to-align bearing channel (A/B lever)
        public static ConfigEntry<bool>  AoaSchedFloorRelative; // #45: terminate the AoA schedule relative to the PROBED envelope, not at an absolute 0.3 (A/B lever)
        public static ConfigEntry<bool>  LeadFloorContinuous;   // #14: the turn-lead floor as a smooth asymptote instead of a hard clamp corner (A/B lever)
        public static ConfigEntry<bool>  PitchEffRelax;         // relax _pitchEff toward 1 while the measuring gate is CLOSED, instead of latching (A/B lever)

        // --- Shared bank-target airspeed floor (v0.60).
        public static ConfigEntry<float> BankSpeedFloor;      // m/s: airspeed floor in atan(omega*V/g)

        // --- EvolvedLegacy law: knob for the final-leg align-hold.
        public static ConfigEntry<float> EvolvedAlignHoldDeg; // deg: |azErr| below which the align-hold releases (leveling is allowed)

        // --- Hover / "flown-like-a-helicopter" regime (v0.43).
        public static ConfigEntry<float> HeliForwardSpeed; // m/s: at/above this forward speed a collective aircraft is full fixed-wing (heliBlend=0)
        public static ConfigEntry<float> HeliHoverSpeed;   // m/s: at/below this forward speed it's full yaw-to-point hover (heliBlend=1)
        public static ConfigEntry<float> HeliYawScale;     // yaw-authority multiplier blended in at full hover so yaw can point the nose
        public static ConfigEntry<bool>  EasyHeliMode;     // calmer, wings-level yaw-to-point rotorcraft control (default OFF)

        // --- Side-turret / AC-130 gunship alignment assist (default OFF).
        public static ConfigEntry<bool>    SideTurretAssist;         // toggleable align-to-lead-square assist for side turrets
        public static ConfigEntry<KeyCode> SideTurretAssistKey;      // optional hotkey to toggle SideTurretAssist in-flight
        public static ConfigEntry<float>   SideTurretAssistStrength; // 0.1..1.5 blend strength
        public static ConfigEntry<float>   SideTurretMaxBank;        // deg max bank while aiming a side turret

        // --- Maneuver recorder (v0.35).
        public static ConfigEntry<KeyCode> RecordKey;         // start/stop the CSV capture (default F8)
        public static ConfigEntry<float>   RecordRateHz;      // samples per second written to the CSV

        // --- Fly Level autopilot (v0.24).
        public static ConfigEntry<bool>    FlyLevelEnabled;   // master on/off for the feature
        public static ConfigEntry<KeyCode> FlyLevelKey;       // toggle key (default F7)

        // --- Anomaly logging thresholds (v0.25).
        public static ConfigEntry<float> AnomalyOvershootDeg; // deg the nose must rebound past its closest approach
        public static ConfigEntry<float> AnomalyOverRollDeg;  // deg actual bank may exceed the servo's target before flagging
        public static ConfigEntry<float> AnomalyLowSpeed;     // m/s below which yaw-wag (low-speed nose wander) is flagged
        public static ConfigEntry<float> AnomalyWobbleSpeed;  // m/s above which roll limit-cycle (high-speed bank wobble) is flagged
        public static ConfigEntry<bool>  AnomalyContext;      // dump a recent-frame trail line with each anomaly

        // --- Cockpit & orbit camera follow.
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
        public static ConfigEntry<bool>  SkipCinematicView;   // skip TV/cinematic view when cycling cameras (Cockpit <-> Orbit)

        // --- "I broke it, fix it please" reset button (drawn as a real button in the F1 menu).
        public static ConfigEntry<bool>  ResetToDefaults;
        private static ConfigFile        _file;               // kept so the reset can walk every entry

        private static ConfigurationManagerAttributes Ord(int order, string dispName = null, bool advanced = false) =>
            new ConfigurationManagerAttributes { Order = order, DispName = dispName, IsAdvanced = advanced };

        public static void Bind(ConfigFile cf)
        {
            const string SGeneral   = "01. General";
            const string SPresets   = "02. Presets";
            const string SGuide     = "03. Tuning Guide (Wobbly / Sharp)";
            const string SAim       = "04. Aim & Reticle";
            const string SCore      = "05. Flight Control - Core";
            const string SRoll      = "06. Flight Control - Roll & Banking";
            const string SFine      = "07. Flight Control - Fine Aim & Integrator";
            const string SYawAssist = "08. Flight Control - Yaw Assist";
            const string SHeli      = "09. Flight Control - Rotorcraft & Hover";
            const string SManual    = "10. Manual Override & Fly Level";
            const string SCamera    = "11. Camera - Cockpit & 3rd Person";
            const string SHud       = "12. HUD & G-LOC";
            const string SDiag      = "13. Diagnostics & Recorder";
            const string SReset     = "99. Reset";

            // --- 01. General -------------------------------------------------------------------------
            Enabled   = cf.Bind(SGeneral, "Enabled", true, new ConfigDescription(
                "Master ON/OFF for the whole mod. Off = stock game controls, no overlay, no camera follow.",
                null, Ord(20, "Enabled")));
            ToggleKey = cf.Bind(SGeneral, "ToggleKey", KeyCode.Insert, new ConfigDescription(
                "Key that enables/disables the whole mod in-flight (flips Enabled). Default Insert. A brief on-screen toast confirms the change. Pick any single key.",
                null, Ord(10, "Toggle Key")));

            // --- 02. Presets -------------------------------------------------------------------------
            PresetButtons = cf.Bind(SPresets, "Apply Preset", false, new ConfigDescription(
                "Click a button to apply a flight-handling preset immediately. Presets tune sensitivity, damping, bank limits, and turn coordination without touching your keybinds, camera offsets, or InvertPitch.",
                null, new ConfigurationManagerAttributes { Order = 40, CustomDrawer = DrawPresetButtons, HideDefaultButton = true, HideSettingName = true }));
            CruisePresetKey = cf.Bind(SPresets, "CruisePresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the CRUISE preset (gentler sensitivity, higher damping, 45 deg max bank, smoother stick). Unbound (None) by default.",
                null, Ord(30, "Cruise Preset Key")));
            DefaultPresetKey = cf.Bind(SPresets, "DefaultPresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the DEFAULT preset (balanced all-around flight tuning). Unbound (None) by default.",
                null, Ord(20, "Default Preset Key")));
            DogfightPresetKey = cf.Bind(SPresets, "DogfightPresetKey", KeyCode.None, new ConfigDescription(
                "Hotkey to switch to the DOGFIGHT preset (snappier response, 85 deg max bank, faster roll-in and slew, higher turn-rate demand). Unbound (None) by default.",
                null, Ord(10, "Dogfight Preset Key")));

            // --- 03. Tuning Guide --------------------------------------------------------------------
            TuningGuideInfo = cf.Bind(SGuide, "Quick Tuning Reference", false, new ConfigDescription(
                "Quick reference for fixing oscillation (wobbly) or twitchy/overshooting (too sharp) handling.",
                null, new ConfigurationManagerAttributes { Order = 10, CustomDrawer = DrawTuningGuide, HideDefaultButton = true, HideSettingName = true }));

            // --- 04. Aim & Reticle -------------------------------------------------------------------
            MouseSensitivity = cf.Bind(SAim, "MouseSensitivity", 0.30f, new ConfigDescription(
                "Degrees the aim circle moves per unit of mouse motion. ~0.3 is a sane start. Higher = the circle races with small hand movements; lower = finer, calmer aiming.",
                new AcceptableValueRange<float>(0.01f, 2.0f), Ord(50, "Mouse Sensitivity")));
            MouseSmoothing = cf.Bind(SAim, "MouseSmoothing", 0.20f, new ConfigDescription(
                "Smooths raw mouse motion to kill jitter/stepping. 0 = raw (most responsive, can feel jumpy); ~0.2 = light; 0.5+ = very smooth but laggy. [Too sharp -> INCREASE]",
                new AcceptableValueRange<float>(0f, 0.9f), Ord(40, "Mouse Smoothing")));
            InvertPitch = cf.Bind(SAim, "InvertPitch", false, new ConfigDescription(
                "Flips vertical mouse so the circle (and the plane) aim up vs. down. Also flips the camera-follow tilt, since both follow the same circle.",
                null, Ord(30, "Invert Pitch")));
            MaxAimAngle = cf.Bind(SAim, "MaxAimAngle", 180.0f, new ConfigDescription(
                "Half-angle (deg) the aim circle can sit off the nose. 180 = effectively unlimited (aim anywhere); lower it to cap how far off-boresight you can command. The cone ring is hidden above 89.",
                new AcceptableValueRange<float>(5f, 180f), Ord(20, "Max Aim Angle (°)")));
            AimDistance = cf.Bind(SAim, "AimDistance", 800.0f, new ConfigDescription(
                "How far ahead (m) the aim circle is drawn. Visual only — does not change handling. Set near your typical gun/engagement range.",
                new AcceptableValueRange<float>(100f, 3000f), Ord(10, "Aim Distance (m)")));

            // --- 05. Flight Control - Core -----------------------------------------------------------
            WriteControl = cf.Bind(SCore, "WriteControl", true, new ConfigDescription(
                "Let the mod actually fly the plane (drive the stick). Off = overlay/camera only, you keep manual control — handy for A/B comparing the feel.",
                null, Ord(110, "Write Control")));
            ControlRotorcraft = cf.Bind(SCore, "ControlRotorcraft", true, new ConfigDescription(
                "Also fly helicopters and hover-VTOLs (collective aircraft — the game flags them by takeoffDistance==0). Collective stays on your throttle, untouched. Turn OFF to leave rotorcraft on stock controls while keeping mouse-aim for fixed-wing.",
                null, Ord(100, "Control Rotorcraft")));
            EasyHeliMode = cf.Bind(SCore, "EasyHeliMode", false, new ConfigDescription(
                "Rotorcraft only: calmer wings-level yaw-to-point flight with softer rate gain and extra damping instead of jet-style bank-to-turn. Off by default.",
                null, Ord(90, "Easy Heli Mode")));
            PitchYawSensitivity = cf.Bind(SCore, "PitchYawSensitivity", 3.0f, new ConfigDescription(
                "How hard the instructor pulls the nose toward the circle. ~3 is balanced. [Wobbly -> REDUCE | Too sharp -> REDUCE]",
                new AcceptableValueRange<float>(0.5f, 8f), Ord(80, "Pitch/Yaw Sensitivity")));
            ChaseDamping = cf.Bind(SCore, "ChaseDamping", 0.25f, new ConfigDescription(
                "Calms the inputs as the nose nears the circle so it eases in instead of overshooting — opposes the nose's own turn rate (anti-wobble). ~0.25 is balanced. [Wobbly -> INCREASE | Too sharp -> INCREASE]",
                new AcceptableValueRange<float>(0f, 1f), Ord(70, "Chase Damping")));
            PitchBrake = cf.Bind(SCore, "PitchBrake", 0.35f, new ConfigDescription(
                "Pitch anti-overshoot brake. Adds extra rate damping as the nose nears the target while still swinging, so fast pulls settle ONTO the marker instead of crossing it. [Too sharp / overshoots -> INCREASE]",
                new AcceptableValueRange<float>(0f, 1.5f), Ord(60, "Pitch Brake")));
            OutputSlew = cf.Bind(SCore, "OutputSlew", 6.0f, new ConfigDescription(
                "Max stick travel per second — the anti-jerk rate limit. Lower = silkier but laggier; higher = sharper and more immediate, but can feel jerky. [Too sharp -> REDUCE]",
                new AcceptableValueRange<float>(1f, 20f), Ord(50, "Output Slew")));
            AuthorityRamp = cf.Bind(SCore, "AuthorityRamp", 5.0f, new ConfigDescription(
                "How fast control blends back to the game when the mod disengages (per second). Higher = snappier handoff.",
                new AcceptableValueRange<float>(1f, 15f), Ord(40, "Authority Ramp", true)));
            PitchGain = cf.Bind(SCore, "PitchGain", 1.0f, new ConfigDescription(
                "Pitch authority scale. Negative flips pitch direction (nose chases the wrong way vertically).",
                new AcceptableValueRange<float>(-2f, 2f), Ord(30, "Pitch Gain", true)));
            YawGain = cf.Bind(SCore, "YawGain", 1.0f, new ConfigDescription(
                "Yaw/rudder authority scale — the lever for fine horizontal alignment while wings stay level. Raise if small sideways corrections barely move the nose; lower if the nose wags. Negative flips.",
                new AcceptableValueRange<float>(-2f, 3f), Ord(20, "Yaw Gain", true)));
            RollGain = cf.Bind(SCore, "RollGain", 1.0f, new ConfigDescription(
                "Roll authority scale. Lower if it banks too eagerly, raise for crisper rolls. Negative flips roll direction. [Too sharp -> REDUCE]",
                new AcceptableValueRange<float>(-2f, 2f), Ord(10, "Roll Gain", true)));

            // --- 06. Flight Control - Roll & Banking -------------------------------------------------
            MaxBankAngle = cf.Bind(SRoll, "MaxBankAngle", 72.0f, new ConfigDescription(
                "Cap (deg) on the bank the instructor will roll into for a turn. Lower for gentler max banks; raise toward 85 for very hard turns.",
                new AcceptableValueRange<float>(10f, 85f), Ord(110, "Max Bank Angle (°)")));
            RollPitchCoordination = cf.Bind(SRoll, "RollPitchCoordination", 0.9f, new ConfigDescription(
                "Roll-then-pull coordination. Gates pitch PULL by how well the lift vector is aligned with the target during a big turn (never pushes negative-G). ~0.9 is a firm roll-then-pull. [Too sharp -> INCREASE]",
                new AcceptableValueRange<float>(0f, 1f), Ord(100, "Roll/Pitch Coordination")));
            AlignAngle = cf.Bind(SRoll, "AlignAngle", 25.0f, new ConfigDescription(
                "Off-angle (deg) at which the roll-to-align law is at FULL strength — the knee of the 'big turn' ramp from FineAngle up to here. Lower = commits to roll-then-pull sooner.",
                new AcceptableValueRange<float>(8f, 90f), Ord(90, "Align Angle (°)")));
            RollDamping = cf.Bind(SRoll, "RollDamping", 0.4f, new ConfigDescription(
                "Anti-wobble damping for the ROLL axis — opposes rolling rate. ~0.4 provides firm roll-out damping; lower for snappier roll reversals, or reduce if you feel high-speed roll PIO/buzz. [High-speed roll buzz -> REDUCE]",
                new AcceptableValueRange<float>(0f, 2f), Ord(80, "Roll Damping")));
            FineBankGain = cf.Bind(SRoll, "FineBankGain", 3.0f, new ConfigDescription(
                "Bank-angle servo gain: degrees of commanded bank per degree of heading error (low-speed/linear path), capped at MaxBankAngle. Raise to bank harder/sooner; lower if it over-banks or wing-rocks.",
                new AcceptableValueRange<float>(0f, 10f), Ord(70, "Fine Bank Gain")));
            FineBankDeadzone = cf.Bind(SRoll, "FineBankDeadzone", 2.5f, new ConfigDescription(
                "Heading-error deadband (deg) for the bank servo. Below this azimuth error the wings stay level and rudder does final alignment. [Wobbly wings on-heading -> INCREASE]",
                new AcceptableValueRange<float>(0f, 15f), Ord(60, "Fine Bank Deadzone (°)")));
            BankSlewRate = cf.Bind(SRoll, "BankSlewRate", 60f, new ConfigDescription(
                "Rate limit (deg/s) on the speed-aware bank target. Stops rapid wing-rocking from small aim errors; 0 = off. [Wobbly -> REDUCE]",
                new AcceptableValueRange<float>(0f, 360f), Ord(50, "Bank Slew Rate (°/s)")));
            TurnYawScale = cf.Bind(SRoll, "TurnYawScale", 0.35f, new ConfigDescription(
                "Yaw authority fraction during a big turn. 1 = full yaw always; ~0.35 leaves a little coordinating rudder; 0 = no rudder mid-turn.",
                new AcceptableValueRange<float>(0f, 1f), Ord(40, "Turn Yaw Scale", true)));
            RollRateSmoothing = cf.Bind(SRoll, "RollRateSmoothing", 0.06f, new ConfigDescription(
                "Low-pass time constant (sec) on the roll rate feeding RollDamping. Kills high-speed ~6-7 Hz roll-stick dither/PIO while keeping turn damping. ~0.05-0.10 is the useful band. [Wobbly -> INCREASE]",
                new AcceptableValueRange<float>(0f, 0.3f), Ord(30, "Roll Rate Smoothing (s)", true)));
            BankSpeedFloor = cf.Bind(SRoll, "BankSpeedFloor", 50f, new ConfigDescription(
                "Airspeed FLOOR (m/s) used inside phi=atan(omega*V/g) so low-speed/hover banking stays sane. Has no effect above this speed.",
                new AcceptableValueRange<float>(10f, 150f), Ord(20, "Bank Speed Floor (m/s)", true)));
            EvolvedAlignHoldDeg = cf.Bind(SRoll, "EvolvedAlignHoldDeg", 5.0f, new ConfigDescription(
                "Azimuth error (deg) below which big-turn roll-to-align releases so the wings can level on target. Raise if the nose parks short; lower toward 1-2 if it over-rolls past the target.",
                new AcceptableValueRange<float>(0f, 15f), Ord(10, "Align Hold Release (°)", true)));

            // --- 07. Flight Control - Fine Aim & Integrator ------------------------------------------
            FineAngle = cf.Bind(SFine, "FineAngle", 6.0f, new ConfigDescription(
                "Cone half-angle (deg) inside which the fine-capture aids (FineGainBoost / FineBankGain / integrator) ramp in.",
                new AcceptableValueRange<float>(2f, 15f), Ord(50, "Fine Angle (°)")));
            FineGainBoost = cf.Bind(SFine, "FineGainBoost", 2.5f, new ConfigDescription(
                "Extra pitch/yaw pull for the last few degrees: multiplies P-term by up to (1 + this) as offset closes. 0 = off. [Wobbly / hunts near center -> REDUCE | Too sharp -> REDUCE]",
                new AcceptableValueRange<float>(0f, 5f), Ord(40, "Fine Gain Boost")));
            FineIntegralGain = cf.Bind(SFine, "FineIntegralGain", 0.8f, new ConfigDescription(
                "Leaky integrator Ki inside FineAngle to kill steady-state rate-command residual so the nose lands ON the circle. 0 = off.",
                new AcceptableValueRange<float>(0f, 3f), Ord(30, "Fine Integral Gain")));
            FineIntegralLeak = cf.Bind(SFine, "FineIntegralLeak", 0.5f, new ConfigDescription(
                "How fast the fine integrator bleeds toward zero (1/s) — anti-windup safety. Higher = forgets faster (less overshoot); lower = holds bias longer.",
                new AcceptableValueRange<float>(0f, 4f), Ord(20, "Fine Integral Leak (1/s)", true)));
            FineIntegralCap = cf.Bind(SFine, "FineIntegralCap", 0.12f, new ConfigDescription(
                "Hard limit on how much stick (per axis) the fine integrator may add.",
                new AcceptableValueRange<float>(0f, 0.3f), Ord(10, "Fine Integral Cap", true)));

            // --- 08. Flight Control - Yaw Assist -----------------------------------------------------
            YawAssistEnabled = cf.Bind(SYawAssist, "YawAssistEnabled", true, new ConfigDescription(
                "Reactive bank-and-pull. Continuously measures how much heading change yaw is buying; when rudder is weak (high speed), rolls and pulls into corrections instead of leaning on weak rudder.",
                null, Ord(100, "Yaw Assist Enabled")));
            YawAssistStrength = cf.Bind(SYawAssist, "YawAssistStrength", 0.7f, new ConfigDescription(
                "Overall scale of the reactive bank-and-pull assist. 0 = off; 1 = full authority shift when rudder is ineffective.",
                new AcceptableValueRange<float>(0f, 1f), Ord(90, "Yaw Assist Strength")));
            AssistTurnRateGain = cf.Bind(SYawAssist, "AssistTurnRateGain", 0.9f, new ConfigDescription(
                "Turn-rate-targeted bank gain (1/s) in phi=atan(omega*V/g). Automatically sizes steeper banks at high speed. [Wobbly -> REDUCE | Too sharp -> REDUCE]",
                new AcceptableValueRange<float>(0f, 4f), Ord(80, "Turn-Rate Bank Gain")));
            TurnLeadTime = cf.Bind(SYawAssist, "TurnLeadTime", 0.65f, new ConfigDescription(
                "Anticipatory lead (sec) on the turn-rate bank command — subtracts noseHeadingRate*TurnLeadTime so the bank rolls out early instead of oscillating. [High-speed roll wobble -> INCREASE]",
                new AcceptableValueRange<float>(0f, 2f), Ord(70, "Turn Lead Time (s)")));
            CoordPullGain = cf.Bind(SYawAssist, "CoordPullGain", 0.8f, new ConfigDescription(
                "Coordinating-pull authority ('pitch into the bank'). Adds nose-up pull proportional to commanded bank so banked corrections turn cleanly instead of sagging.",
                new AcceptableValueRange<float>(0f, 1f), Ord(60, "Coord Pull Gain")));
            YawAssistResponse = cf.Bind(SYawAssist, "YawAssistResponse", 0.8f, new ConfigDescription(
                "Low-pass time constant (sec) on the measured yaw-weakness estimate. Lower = snappier adaptation; higher = smoother.",
                new AcceptableValueRange<float>(0.1f, 3f), Ord(50, "Yaw Assist Response (s)", true)));
            CoordPullCap = cf.Bind(SYawAssist, "CoordPullCap", 0.85f, new ConfigDescription(
                "Cap on the coordinating-pull stick so the assist can load real G without pinning the pitch axis.",
                new AcceptableValueRange<float>(0f, 1f), Ord(40, "Coord Pull Cap", true)));
            CoordPullReleaseAngle = cf.Bind(SYawAssist, "CoordPullReleaseAngle", 2.0f, new ConfigDescription(
                "Heading-error cone (deg) inside which the coordinating pull eases back to zero so the turn releases cleanly onto aim.",
                new AcceptableValueRange<float>(0.5f, 8f), Ord(30, "Coord Pull Release (°)", true)));
            BankAuthGain = cf.Bind(SYawAssist, "BankAuthGain", 5.0f, new ConfigDescription(
                "Fine bank-servo gain multiplier per unit of measured yaw-weakness.",
                new AcceptableValueRange<float>(0f, 10f), Ord(20, "Bank Authority Gain", true)));
            YawWeakFade = cf.Bind(SYawAssist, "YawWeakFade", 1.0f, new ConfigDescription(
                "How far the rudder fades out as the assist rises (reduces high-speed sideslip/drag).",
                new AcceptableValueRange<float>(0f, 1f), Ord(10, "Yaw Weak Fade", true)));

            // --- 09. Flight Control - Rotorcraft & Hover ---------------------------------------------
            HeliForwardSpeed = cf.Bind(SHeli, "HeliForwardSpeed", 60f, new ConfigDescription(
                "Collective aircraft only: forward airspeed (m/s) at/above which it flies as fixed-wing bank-to-turn (heliBlend=0).",
                new AcceptableValueRange<float>(20f, 300f), Ord(70, "Heli Forward Speed (m/s)")));
            HeliHoverSpeed = cf.Bind(SHeli, "HeliHoverSpeed", 20f, new ConfigDescription(
                "Collective aircraft only: forward airspeed (m/s) at/below which it flies as pure hover yaw-to-point (wings level, heliBlend=1). Also forced on by AutoHover.",
                new AcceptableValueRange<float>(0f, 150f), Ord(60, "Heli Hover Speed (m/s)")));
            HeliYawScale = cf.Bind(SHeli, "HeliYawScale", 2.0f, new ConfigDescription(
                "Collective aircraft only (fallback when helo FBW probe is unavailable): yaw-authority multiplier in hover.",
                new AcceptableValueRange<float>(0.5f, 5f), Ord(50, "Heli Yaw Scale")));
            SideTurretAssist = cf.Bind(SHeli, "SideTurretAssist", false, new ConfigDescription(
                "AC-130 / gunship assist: gently rolls, pitches, and yaws to point side/offset turrets toward the game's ballistic lead square (high-arc aware). Off by default.",
                null, Ord(40, "Side Turret Assist")));
            SideTurretAssistKey = cf.Bind(SHeli, "SideTurretAssistKey", KeyCode.None, new ConfigDescription(
                "Optional hotkey to toggle SideTurretAssist in-flight. Unbound (None) by default.",
                null, Ord(30, "Side Turret Toggle Key")));
            SideTurretAssistStrength = cf.Bind(SHeli, "SideTurretAssistStrength", 0.75f, new ConfigDescription(
                "How strongly SideTurretAssist aligns the aircraft to the turret's ballistic lead direction.",
                new AcceptableValueRange<float>(0.1f, 1.5f), Ord(20, "Side Turret Strength")));
            SideTurretMaxBank = cf.Bind(SHeli, "SideTurretMaxBank", 45f, new ConfigDescription(
                "Max bank angle (deg) SideTurretAssist will hold when aligning a side turret for high-arc shots.",
                new AcceptableValueRange<float>(10f, 70f), Ord(10, "Side Turret Max Bank (°)")));

            // --- 10. Manual Override & Fly Level -----------------------------------------------------
            ManualOverride = cf.Bind(SManual, "ManualOverride", true, new ConfigDescription(
                "Let your stick / keyboard / rudder pedals take over while mouse-aim flies. Off = the mod fully owns the stick.",
                null, Ord(70, "Manual Override")));
            ManualHandoffTime = cf.Bind(SManual, "ManualHandoffTime", 1.0f, new ConfigDescription(
                "Global hard handoff (sec): when > 0, any manual input disables the whole instructor on all 3 axes until this long after your last input while free-looking. Set to 0 for per-axis blend.",
                new AcceptableValueRange<float>(0f, 5f), Ord(60, "Handoff Time (s)")));
            ManualReturnTime = cf.Bind(SManual, "ManualReturnTime", 0.25f, new ConfigDescription(
                "How long (sec) a released axis takes to ease back to mouse-aim.",
                new AcceptableValueRange<float>(0.05f, 1f), Ord(50, "Return Time (s)")));
            FlyLevelEnabled = cf.Bind(SManual, "FlyLevelEnabled", true, new ConfigDescription(
                "Enable the 'Fly Level' toggle key. Locks current heading and holds true level flight (zero climb rate, wings level), ignoring the aim circle until toggled off or stick nudged.",
                null, Ord(40, "Fly Level Enabled")));
            FlyLevelKey = cf.Bind(SManual, "FlyLevelKey", KeyCode.Home, new ConfigDescription(
                "Key that toggles Fly Level on/off. Default Home. Pick any single key.",
                null, Ord(30, "Fly Level Key")));
            ManualHandoffAimTime = cf.Bind(SManual, "ManualHandoffAimTime", 0.0f, new ConfigDescription(
                "Hold time (sec) after manual input before the instructor re-engages while AIMING (RMB/free-look NOT held). Only used when ManualHandoffTime > 0.",
                new AcceptableValueRange<float>(0f, 5f), Ord(20, "Handoff Time While Aiming (s)", true)));
            ManualDeadzone = cf.Bind(SManual, "ManualDeadzone", 0.05f, new ConfigDescription(
                "How far a manual axis must move before it counts as you taking over (ignores stick noise).",
                new AcceptableValueRange<float>(0f, 0.3f), Ord(10, "Manual Deadzone", true)));

            // --- 11. Camera - Cockpit & 3rd Person ---------------------------------------------------
            CameraFollow = cf.Bind(SCamera, "CameraFollow", true, new ConfigDescription(
                "Smoothly turn the cockpit / orbit view toward the aim circle, so you look where you're steering.",
                null, Ord(110, "Camera Follow")));
            SkipCinematicView = cf.Bind(SCamera, "SkipCinematicView", true, new ConfigDescription(
                "Skip the cinematic TV/flyby view when switching cameras, toggling directly between Cockpit and Orbit.",
                null, Ord(100, "Skip Cinematic View")));
            CameraFollowAmount = cf.Bind(SCamera, "CameraFollowAmount", 0.5f, new ConfigDescription(
                "Cockpit only: how far the view leans toward the circle (0 = forward, 1 = glued to circle).",
                new AcceptableValueRange<float>(0f, 1f), Ord(90, "Cockpit Follow Amount")));
            CameraFollowSmoothing = cf.Bind(SCamera, "CameraFollowSmoothing", 0.3f, new ConfigDescription(
                "Cockpit only: view-follow lag (sec). Higher = lazier, smoother camera; lower = snappier.",
                new AcceptableValueRange<float>(0.02f, 1f), Ord(80, "Cockpit Follow Smoothing (s)")));
            OrbitAimSmoothing = cf.Bind(SCamera, "OrbitAimSmoothing", 8f, new ConfigDescription(
                "3rd-person only: how quickly the orbit camera chases the aim circle (1/s). Higher = snappier.",
                new AcceptableValueRange<float>(1f, 20f), Ord(70, "Orbit Aim Smoothing")));
            CameraPitchOffset = cf.Bind(SCamera, "CameraPitchOffset", 0f, new ConfigDescription(
                "3rd-person only: degrees the view is pitched DOWN off the aim direction. 0 = circle dead-centre; ~11 = circle slightly above centre, plane below.",
                new AcceptableValueRange<float>(0f, 22f), Ord(60, "Orbit Pitch Offset (°)")));
            FreeLookReturnTime = cf.Bind(SCamera, "FreeLookReturnTime", 0.5f, new ConfigDescription(
                "3rd-person only: seconds for the view to smoothly swing back when you release free-look.",
                new AcceptableValueRange<float>(0.05f, 2f), Ord(50, "Free-Look Return Time (s)")));
            CameraDistanceOffset = cf.Bind(SCamera, "CameraDistanceOffset", 0f, new ConfigDescription(
                "3rd-person only: extra orbit distance (orbit-radius units). Positive = farther back, negative = closer.",
                new AcceptableValueRange<float>(-1.8f, 3f), Ord(40, "Orbit Distance Offset")));
            CameraHeightOffset = cf.Bind(SCamera, "CameraHeightOffset", -0.35f, new ConfigDescription(
                "3rd-person only: extra camera height (orbit-radius units). Positive = higher, negative = lower.",
                new AcceptableValueRange<float>(-1.5f, 2f), Ord(30, "Orbit Height Offset")));
            CameraSideOffset = cf.Bind(SCamera, "CameraSideOffset", 0f, new ConfigDescription(
                "3rd-person only: lateral camera shift (orbit-radius units). Positive = right, negative = left.",
                new AcceptableValueRange<float>(-2f, 2f), Ord(20, "Orbit Side Offset")));
            HorizonDeadzoneDeg = cf.Bind(SCamera, "HorizonDeadzoneDeg", 5f, new ConfigDescription(
                "3rd-person only: half-width (deg) of the no-horizon-level band straight up/down to prevent gimbal flip over loops.",
                new AcceptableValueRange<float>(0f, 20f), Ord(10, "Horizon Deadzone (°)", true)));

            // --- 12. HUD & G-LOC ---------------------------------------------------------------------
            ShowOverlay = cf.Bind(SHud, "ShowOverlay", true, new ConfigDescription(
                "Show the on-screen aim circle, boresight cross, and turn cone. Purely visual — no effect on handling.",
                null, Ord(50, "Show Aim Overlay")));
            GLocFadeEnabled = cf.Bind(SHud, "GLocFadeEnabled", true, new ConfigDescription(
                "Progressively grey the screen out as the pilot approaches G-LOC (blackout) in all views.",
                null, Ord(40, "G-LOC Fade Enabled")));
            GLocFadeOnset = cf.Bind(SHud, "GLocFadeOnset", 0.4f, new ConfigDescription(
                "Pilot G-tolerance (1 = fine, 0.2 = blacked out) at which the grey-out begins.",
                new AcceptableValueRange<float>(0.25f, 1.0f), Ord(30, "G-LOC Fade Onset")));
            GLocFadeMaxAlpha = cf.Bind(SHud, "GLocFadeMaxAlpha", 0.7f, new ConfigDescription(
                "Darkness reached at full G-LOC (when controls cut out). 1 = fully black.",
                new AcceptableValueRange<float>(0f, 1f), Ord(20, "G-LOC Max Darkness")));
            ShowDebugHud = cf.Bind(SHud, "ShowDebugHud", false, new ConfigDescription(
                "Show diagnostic text readouts in top-left (off/cone, instructor P/Y/R, ANOMALY flash, PHASE). Turn ON for tuning/debugging.",
                null, Ord(10, "Show Debug HUD")));

            // --- 13. Diagnostics & Recorder ----------------------------------------------------------
            AnomalyLogging = cf.Bind(SDiag, "AnomalyLogging", false, new ConfigDescription(
                "Event-only logging: stays silent until a command misbehaves, then writes ONE compact [anomaly] line. Cheap and useful for bug reports.",
                null, Ord(100, "Anomaly Logging")));
            RecordKey = cf.Bind(SDiag, "RecordKey", KeyCode.None, new ConfigDescription(
                "Key that starts/stops the maneuver CSV recorder (writes mouseaim-rec-*.csv next to LogOutput.log). Unbound (None) by default.",
                null, Ord(90, "Recorder Toggle Key")));
            AnomalyContext = cf.Bind(SDiag, "AnomalyContext", true, new ConfigDescription(
                "When an anomaly fires, also emit one compact [anomaly:trail] line with the last ~20 frames of state.",
                null, Ord(80, "Anomaly Context Trail", true)));
            AnomalyOvershootDeg = cf.Bind(SDiag, "AnomalyOvershootDeg", 5.0f, new ConfigDescription(
                "Overshoot sensitivity (deg rebound past closest approach before flagging).",
                new AcceptableValueRange<float>(0.5f, 20f), Ord(70, "Anomaly Overshoot (°)", true)));
            AnomalyOverRollDeg = cf.Bind(SDiag, "AnomalyOverRollDeg", 12.0f, new ConfigDescription(
                "Over-roll sensitivity (deg bank past servo target before flagging).",
                new AcceptableValueRange<float>(2f, 45f), Ord(60, "Anomaly Over-Roll (°)", true)));
            AnomalyLowSpeed = cf.Bind(SDiag, "AnomalyLowSpeed", 70.0f, new ConfigDescription(
                "Speed (m/s) below which yaw-wag is flagged (0 disables).",
                new AcceptableValueRange<float>(0f, 200f), Ord(50, "Anomaly Low Speed (m/s)", true)));
            AnomalyWobbleSpeed = cf.Bind(SDiag, "AnomalyWobbleSpeed", 200.0f, new ConfigDescription(
                "Speed (m/s) above which high-speed roll limit-cycle is flagged.",
                new AcceptableValueRange<float>(50f, 600f), Ord(40, "Anomaly Wobble Speed (m/s)", true)));
            DebugLogging = cf.Bind(SDiag, "DebugLogging", false, new ConfigDescription(
                "VERBOSE periodic trace in BepInEx log (~2.5-5/sec). Leave OFF normally.",
                null, Ord(30, "Verbose Debug Logging", true)));
            CursorLogging = cf.Bind(SDiag, "CursorLogging", false, new ConfigDescription(
                "Focused transition-only [cursor] log for diagnosing pointer visibility issues. Leave OFF normally.",
                null, Ord(20, "Cursor Regime Logging", true)));
            RecordRateHz = cf.Bind(SDiag, "RecordRateHz", 20f, new ConfigDescription(
                "Samples per second written by the maneuver recorder.",
                new AcceptableValueRange<float>(5f, 60f), Ord(10, "Recorder Sample Rate (Hz)", true)));

            // --- 99. Reset ---------------------------------------------------------------------------
            ResetToDefaults = cf.Bind(SReset, "I broke it, fix it please", false, new ConfigDescription(
                "Click to reset ALL of this mod's settings (camera, control law, keybinds, HUD — everything) back to their defaults.",
                null, new ConfigurationManagerAttributes { CustomDrawer = DrawResetButton, HideDefaultButton = true, HideSettingName = true }));
            _file = cf;

            // Config logging (v0.29): dump the full control law ONCE at startup, then log just the
            // changed entry whenever a value is edited live (F1 menu).
            cf.SettingChanged += (_, e) =>
            {
                var s = e.ChangedSetting;
                WTMouseAimPlugin.Log.LogInfo($"[config] {s.Definition.Section}/{s.Definition.Key} = {s.BoxedValue}");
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

        // Apply one of the three flight-handling presets (Cruise / Default / Dogfight).
        // Leaves keybinds, camera offsets, HUD toggles, and InvertPitch untouched.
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

        // One compact line with every control-law knob — the single source of truth for the gain dump.
        public static string SnapshotString()
        {
            bool mrFF      = arm != null ? arm.Arm(MarkerRateFeedForward) : MarkerRateFeedForward.Value;
            bool iStall    = arm != null ? arm.Arm(IntegralStallGate)     : IntegralStallGate.Value;
            bool belowSup  = arm != null ? arm.Arm(BelowAlignSuppress)    : BelowAlignSuppress.Value;
            bool alignLead = arm != null ? arm.Arm(AlignRateLead)         : AlignRateLead.Value;
            bool aoaFloorR = arm != null ? arm.Arm(AoaSchedFloorRelative) : AoaSchedFloorRelative.Value;
            bool leadCont  = arm != null ? arm.Arm(LeadFloorContinuous)   : LeadFloorContinuous.Value;
            bool pEffRelax = arm != null ? arm.Arm(PitchEffRelax)         : PitchEffRelax.Value;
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
                $"leadT={TurnLeadTime.Value:0.00} bankSlew={BankSlewRate.Value:0} mrFF={(mrFF ? 1 : 0)} " +
                // v0.99.1: relLead= is gone with the knob. Deliberately NOT replaced by a constant `1` —
                // a header field that can only take one value is noise, and archived captures keep theirs.
                $"iStall={(iStall ? 1 : 0)} " +
                $"belowSup={(belowSup ? 1 : 0)} alignLead={(alignLead ? 1 : 0)} " +
                // The two hypothesis levers. Printed through Arm() for the same reason the four above are:
                // a swept aircraft must not put the operator's F1 setting on the same line as its own arm=.
                $"aoaFloorR={(aoaFloorR ? 1 : 0)} leadCont={(leadCont ? 1 : 0)} pEffRelax={(pEffRelax ? 1 : 0)} " +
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

        public static void LogSnapshot()
        {
            WTMouseAimPlugin.Log.LogInfo($"[config {SnapshotString()}]");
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
            var style = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                richText = true
            };
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("<b>Wobbly / oscillating?</b>", style);
            GUILayout.Label("• <b>Increase:</b> Chase Damping, Roll Rate Smoothing, Turn Lead Time, Fine Bank Deadzone", style);
            GUILayout.Label("• <b>Reduce:</b> Pitch/Yaw Sensitivity, Fine Gain Boost, Bank Slew Rate, Turn-Rate Bank Gain, Roll Damping (if high-speed roll buzz)", style);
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

        // Walk every bound entry and restore its default.
        private static void ResetAllToDefaults()
        {
            if (_file == null) return;
            var defs = new System.Collections.Generic.List<ConfigDefinition>(_file.Keys);
            foreach (var def in defs)
            {
                var entry = _file[def];
                if (entry == null || entry == ResetToDefaults || entry == PresetButtons || entry == TuningGuideInfo)
                    continue; // skip UI-only button/guide carriers
                if (!Equals(entry.BoxedValue, entry.DefaultValue))
                    entry.BoxedValue = entry.DefaultValue;
            }
            WTMouseAimPlugin.Log.LogInfo("[config] ALL settings reset to defaults.");
            LogSnapshot();
        }
    }

    // Minimal stand-in for BepInEx.ConfigurationManager's attributes class. ConfigurationManager finds
    // it in a ConfigDescription's tags by TYPE NAME via reflection (no hard assembly reference needed).
    internal sealed class ConfigurationManagerAttributes
    {
        public string DispName;
        public System.Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
        public bool? HideSettingName;
        public int?  Order;
        public bool? IsAdvanced;
    }
}
