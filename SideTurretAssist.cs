using UnityEngine;

namespace NuclearOptionMouseAim
{
    // ---------------------------------------------------------------------------------------------
    // Optional AC-130 / side-turret alignment assist (toggleable, OFF by default).
    //
    // When the active weapon station has a side/offset turret with a locked target, Nuclear Option's
    // AimSolver writes the ballistic lead-compensated, high-arc aim direction into turret.aimVector.
    // This helper computes the aircraft-body rotation error (pitch, roll, yaw) needed to point the
    // turret's firing-cone center toward turret.aimVector while respecting SideTurretMaxBank so high
    // ballistic arcs never roll the aircraft inverted.
    //
    // Applied before slew-limiting and manual override, so stick/keyboard input always wins.
    internal static class SideTurretAssist
    {
        // Only engage for side/offset turrets whose neutral firing cone sits more than this off the nose.
        private const float MinSideAngleDeg = 20f;
        // Soft deadband (deg): ease off smoothly once the cone center is comfortably aligned.
        private const float DeadbandDeg = 2.0f;
        private const float FullGainDeg = 25.0f;

        private static bool _refTried, _refOk;
        private static HarmonyLib.AccessTools.FieldRef<Turret, Vector3> _fAimVector;

        private static bool TryGetAimVector(Turret turret, out Vector3 aimVec)
        {
            if (!_refTried)
            {
                _refTried = true;
                try
                {
                    _fAimVector = HarmonyLib.AccessTools.FieldRefAccess<Turret, Vector3>("aimVector");
                    _refOk = true;
                }
                catch { _refOk = false; }
            }
            if (!_refOk) { aimVec = Vector3.zero; return false; }
            aimVec = _fAimVector(turret);
            return aimVec.sqrMagnitude >= 1e-4f;
        }

        public static bool Apply(
            Aircraft aircraft,
            Transform t,
            ref float tgtP,
            ref float tgtR,
            ref float tgtY)
        {
            if (!Cfg.SideTurretAssist.Value || aircraft == null || t == null) return false;
            var wm = aircraft.weaponManager;
            if (wm == null) return false;
            var ws = wm.currentWeaponStation;
            if (ws == null || !ws.HasTurret()) return false;

            Turret turret = ws.GetTurret();
            if (turret == null || turret.GetTarget() == null) return false;

            if (!TryGetAimVector(turret, out Vector3 wantWorld)) return false;
            wantWorld.Normalize();

            Vector3 coneWorld;
            float coneAngle;
            if (!ws.GetFiringConeDirection(out coneWorld, out coneAngle) || coneWorld.sqrMagnitude < 1e-4f)
            {
                coneWorld = turret.transform != null ? turret.transform.forward : t.forward;
                coneAngle = 30f;
            }
            coneWorld.Normalize();

            // Local-frame vectors: +X right, +Y up, +Z forward.
            Vector3 coneL = t.InverseTransformDirection(coneWorld);
            if (Vector3.Angle(coneL, Vector3.forward) < MinSideAngleDeg)
                return false; // forward-facing turret: normal nose mouse-aim handles it

            Vector3 wantL = t.InverseTransformDirection(wantWorld);
            float errDeg = Vector3.Angle(coneL, wantL);
            if (errDeg < DeadbandDeg) return false;

            // Smooth ramp: 0 at DeadbandDeg .. 1 at FullGainDeg.
            float ramp = Mathf.Clamp01((errDeg - DeadbandDeg) / Mathf.Max(1f, FullGainDeg - DeadbandDeg));
            float strength = Cfg.SideTurretAssistStrength.Value * ramp;

            // Rotation axis in aircraft body frame that rotates coneL onto wantL.
            // Unity left-handed conventions matching ChaseController:
            //   pitch nose UP   = Cross(+Z, +Y) = -X  => tgtP negative
            //   yaw nose RIGHT  = Cross(+Z, +X) = +Y  => tgtY positive
            //   roll right DOWN = Cross(+X, -Y) = -Z  => tgtR positive
            Vector3 axisL = Vector3.Cross(coneL, wantL);
            float pitchCmd = Mathf.Clamp(axisL.x * 2.0f, -1f, 1f);
            float yawCmd   = Mathf.Clamp(axisL.y * 2.0f, -1f, 1f);
            float rollCmd  = Mathf.Clamp(-axisL.z * 2.0f, -1f, 1f);

            // Guard bank angle so high-arc gunship shots never roll the aircraft upside-down.
            // bankNow > 0 means right wing down (matching ChaseController).
            float bankNow = -Mathf.Asin(Mathf.Clamp(t.right.y, -1f, 1f)) * Mathf.Rad2Deg;
            float maxBank = Cfg.SideTurretMaxBank.Value;
            if ((bankNow >= maxBank && rollCmd > 0f) || (bankNow <= -maxBank && rollCmd < 0f))
                rollCmd = 0f;

            // Blend gently over normal flight commands (high-arc aiming prioritizes rolling/pitching the
            // shooting side toward turret.aimVector while keeping the aircraft flyable).
            float w = Mathf.Clamp01(strength);
            tgtP = Mathf.Clamp(Mathf.Lerp(tgtP, pitchCmd * Cfg.PitchGain.Value, w), -1f, 1f);
            tgtR = Mathf.Clamp(Mathf.Lerp(tgtR, rollCmd  * Cfg.RollGain.Value,  w), -1f, 1f);
            tgtY = Mathf.Clamp(Mathf.Lerp(tgtY, yawCmd   * Cfg.YawGain.Value,   w), -1f, 1f);
            return true;
        }
    }
}
