using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace NuclearOptionMouseAim
{
    // Input the self-test makes up. While On, the mod takes its mouse movement from here and nothing in the game or the mod touches the
    // real pointer, so a test can run while somebody works at the PC. Harness build only.
    internal static class FakeInput
    {
        internal static bool On;
        internal static Vector2 Mouse;                                    // the next frame's movement, in the units of ReadMouseDelta
        internal static readonly HashSet<string> Held = new HashSet<string>();   // the game's own action names, "Brake", "Free Look"
        internal static Vector2 TakeMouse() { var m = Mouse; Mouse = Vector2.zero; return m; }
    }

    [HarmonyPatch(typeof(Rewired.Player), nameof(Rewired.Player.GetButton), typeof(string))]
    internal static class FakeButtonPatch
    {
        private static void Postfix(string actionName, ref bool __result) { if (FakeInput.On) __result = FakeInput.Held.Contains(actionName); }
    }

    // THE PLAYER-SIDE SELF-TEST (v1.2.0). Test cards fly drones, which have no pointer, overlay, brake key or target reticle. This flies the
    // player's own aircraft in WTM-Range with FakeInput and logs one [selftest] PASS or FAIL line per feature. harness/autorun.ps1
    // -SelfTest sets WTM_SELFTEST to a folder for screenshots; without it nothing here runs.
    internal static class SelfTest
    {
        private static string _dir;
        private static int _failed;
        private static readonly List<string> _results = new List<string>();   // for the done-file: the game can quit before BepInEx flushes its log

        internal static void Init(WTMouseAimPlugin plugin, Harmony harmony, BepInEx.Configuration.ConfigFile cf)
        {
            _dir = Environment.GetEnvironmentVariable("WTM_SELFTEST");
            if (string.IsNullOrWhiteSpace(_dir)) return;
            FakeInput.On = true;
            harmony.PatchAll(typeof(FakeButtonPatch));
            cf.SaveOnConfigSet = false;                    // the player's settings file is never written
            foreach (var kv in cf) if (kv.Key.Section != "Privacy") kv.Value.BoxedValue = kv.Value.DefaultValue;
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            plugin.StartCoroutine(Guarded(Run()));
        }

        private static void Log(string s) => WTMouseAimPlugin.Log.LogInfo("[selftest] " + s);
        private static void Check(string what, bool ok, string measured) { if (!ok) _failed++; _results.Add($"{(ok ? "PASS" : "FAIL")}  {what}  ({measured})"); Log(_results[_results.Count - 1]); }
        private static void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"), 2);
        private static WaitForSeconds Wait(float s) => new WaitForSeconds(s);
        private static Aircraft Mine() => GameManager.GetLocalAircraft(out var a) ? a : null;
        private static Camera Cam => SceneSingleton<CameraStateManager>.i.mainCamera;

        // A test that throws must still finish: the launcher waits for the done-file.
        private static IEnumerator Guarded(IEnumerator run)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(run);
            while (stack.Count > 0)
            {
                object next;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } next = stack.Peek().Current; }
                catch (Exception e) { Check("no exception", false, e.ToString()); break; }
                if (next is IEnumerator inner) stack.Push(inner); else yield return next;
            }
            File.WriteAllText(Path.Combine(BepInEx.Paths.BepInExRootPath, "wtm-autorun.done"), $"{(_failed == 0 ? "ok" : _failed + " failed")}\n{WTMouseAimPlugin.RunTag}\nR{WTMouseAimPlugin.RunIndex}\nselftest\n{string.Join("\n", _results)}\n");
            Application.Quit();
        }

        private static IEnumerator Spawn(string key, float speed)
        {
            var old = Mine(); float t0 = Time.realtimeSinceStartup;
            Cfg.SandboxAirframe.Value = key; Cfg.SandboxSpeed.Value = speed; Cfg.SandboxAlt.Value = 1500f;
            PlayerSpawn.SpawnAround();
            while ((Mine() == null || Mine() == old) && Time.realtimeSinceStartup - t0 < 15f) yield return null;
            yield return Wait(2.5f);
            if (Mine() == null || Mine() == old) throw new InvalidOperationException("spawn failed: " + key);
        }

        private static void Aim(Aircraft a, float right, float up)
        {
            Vector3 f = Vector3.ProjectOnPlane(a.transform.forward, Vector3.up).normalized;
            AimRig.SetAimForward(Quaternion.AngleAxis(right, Vector3.up) * Quaternion.AngleAxis(-up, Vector3.Cross(Vector3.up, f)) * f);
        }

        // How far the brakes are open, 0 to 1: airbrake panels, or the split surfaces of the planes without them.
        private static float Brakes(Aircraft a)
        {
            float open = 0f;
            foreach (var b in UnityEngine.Object.FindObjectsByType<Airbrake>(FindObjectsSortMode.None))
                if (Traverse.Create(b).Field("attachedAircraft").GetValue<Aircraft>() == a) open = Mathf.Max(open, Traverse.Create(b).Field("openAmount").GetValue<float>());
            foreach (var c in UnityEngine.Object.FindObjectsByType<ControlSurface>(FindObjectsSortMode.None))
            {
                var t = Traverse.Create(c); float max = t.Field("maxSplit").GetValue<float>();
                if (max > 0f && t.Field("aircraft").GetValue<Aircraft>() == a)
                    open = Mathf.Max(open, Quaternion.Angle(t.Field("splitUpper").GetValue<Transform>().localRotation, t.Field("splitLower").GetValue<Transform>().localRotation) / (2f * max));
            }
            return open;
        }

        private static bool Throwing() => throw new InvalidOperationException("selftest: made to fail on purpose");

        private static IEnumerator Questions(string name)
        {
            for (int q = 1; q <= 2; q++) { UsageStats.Preview = q; UsageStats._tickFlights = q == 1; yield return Wait(1.2f); Shot(name + q); yield return Wait(0.3f); }
            UsageStats.Preview = 0; UsageStats._tickFlights = true;
        }

        // autorun.ps1 -Shots: pictures for the mod's pages, a jet turning towards the circle. Several each; a person picks one.
        private static IEnumerator Pictures(CameraStateManager csm)
        {
            foreach (var key in new[] { "Multirole1", "Fighter1", "SmallFighter1" })
                foreach (var way in new[] { new Vector2(35f, 8f), new Vector2(-50f, 2f) })
                {
                    yield return Spawn(key, 230f);
                    csm.SwitchState(csm.orbitState); yield return Wait(1f);
                    Aim(Mine(), way.x, way.y);
                    for (int i = 1; i <= 5; i++) { yield return Wait(0.5f); Shot($"page-{key}-{(way.x > 0 ? "right" : "left")}-{i}"); }
                }
            UsageStats.TestStart(); yield return Questions("page-question-"); UsageStats.TestEnd();   // the text at a size a player sees it
        }

        // autorun.ps1 -Takeoff "key:fuel:rotate m/s:climb deg;...": the player's own aircraft from the end of a runway, so the game's take-off
        // logic (gear, ground, a jump jet's nozzles) runs as it does for a player; drones have none of it. One CSV row every 0.1 s.
        private static IEnumerator Takeoffs(string plan)
        {
            var way = UnityEngine.Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None).Where(b => b.runways != null).SelectMany(b => b.runways)
                .Where(r => r != null && r.Takeoff && !r.SkiJump && r.Start != null && r.End != null).OrderByDescending(r => (r.End.position - r.Start.position).magnitude).First();
            Vector3 dir = Vector3.ProjectOnPlane(way.End.position - way.Start.position, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, dir);
            Log($"runway of {(way.End.position - way.Start.position).magnitude:0} m, height {way.Start.position.y:0}");
            var csv = new List<string> { "flight,key,fuel,rotate,climb,t,spd,height,vy,nose,aimEl,aoa,g,bank,off,outP,pitchRate,trim,nozzle,gear,thr,massKg,parts" };
            int n = 0;
            foreach (var one in plan.Split(';'))
            {
                var w = one.Split(':'); string key = w[0].Trim();
                float fuel = float.Parse(w[1], CultureInfo.InvariantCulture), vr = float.Parse(w[2], CultureInfo.InvariantCulture), el = float.Parse(w[3], CultureInfo.InvariantCulture);
                Encyclopedia.i.TryGetPrefab(key, out var prefab);
                PlayerSpawn.Fuel = fuel;
                PlayerSpawn.At = new Pose(way.Start.position + dir * (30f + 80f * n) + Vector3.up * (prefab.GetComponent<Aircraft>().definition.spawnOffset.y + 0.2f), Quaternion.LookRotation(dir, Vector3.up));
                yield return Spawn(key, 0f);
                var a = Mine(); var chase = ChaseController.For(a); var ci = a.GetInputs(); n++;
                a.SetGear(true); yield return Wait(2f);
                float t0 = Time.time, worst = 0f, top = 0f, up = -1f; int parts = a.partLookup.Count(p => p != null && !p.IsDetached());
                float lean = Vector3.Angle(a.transform.up, Vector3.up); Shot($"takeoff-{n}-start");
                if (lean > 8f || parts < a.partLookup.Count) { Check($"take-off {n} {one}: stands straight and whole", false, $"leans {lean:0} deg, {parts} of {a.partLookup.Count} parts"); continue; }
                while (Time.time - t0 < 28f && Mine() == a && !a.disabled)
                {
                    float t = Time.time - t0, climb = a.speed < vr ? 0f : el;
                    Traverse.Create(a.pilots[0].currentState).Field("simulatedThrottle").SetValue(1f);   // PilotPlayerState writes the throttle from this on every frame
                    AimRig.SetAimForward(Quaternion.AngleAxis(-climb, side) * dir);
                    if (a.gearDeployed && a.radarAlt > 6f && up < 0f) { a.SetGear(false); up = t; Shot($"takeoff-{n}-up"); }
                    Vector3 v = a.transform.InverseTransformDirection(a.rb.linearVelocity);
                    float aoa = a.speed > 5f ? -Mathf.Atan2(v.y, v.z) * Mathf.Rad2Deg : 0f, nose = Mathf.Asin(a.transform.forward.y) * Mathf.Rad2Deg;
                    float trim = Traverse.Create(chase).Field("_fbwFbw").GetValue<ControlsFilter.FlyByWire>()?.GetPitchTrim() ?? 0f, noz = -1f; try { noz = chase._nozzles?.GetNozzleAngle() ?? -1f; } catch { }
                    if (up >= 0f) { worst = Mathf.Max(worst, Mathf.Abs(aoa)); top = Mathf.Max(top, a.radarAlt); }
                    csv.Add(string.Join(",", new object[] { n, key, fuel, vr, el }) + FormattableString.Invariant($",{t:0.00},{a.speed:0.0},{a.radarAlt:0.0},{a.rb.linearVelocity.y:0.0},{nose:0.00},{climb:0.0},{aoa:0.00},{a.gForce:0.00},{-Mathf.Asin(a.transform.right.y) * Mathf.Rad2Deg:0.0},{Vector3.Angle(a.transform.forward, AimRig.AimForward):0.00},{chase.LastPitch:0.000},{-(Quaternion.Inverse(a.transform.rotation) * a.rb.angularVelocity).x:0.000},{trim:0.000},{noz:0},{(a.gearDeployed ? 1 : 0)},{ci.throttle:0.00},{a.GetMass():0},{a.partLookup.Count(p => p != null && !p.IsDetached())}"));
                    yield return Wait(0.1f);
                }
                Check($"take-off {n} {one}", up >= 0f && worst < 30f && Mine() == a, FormattableString.Invariant($"gear up at {up:0.0} s, worst angle to the airflow {worst:0} deg, top height {top:0} m, parts {parts}"));
                File.WriteAllLines(Path.Combine(_dir, "takeoff.csv"), csv);
            }
        }

        private static IEnumerable<CodeInstruction> Outdated(IEnumerable<CodeInstruction> code) => throw new InvalidOperationException("looks for something this game version no longer has");

        private static IEnumerator Run()
        {
            float t0 = Time.realtimeSinceStartup;
            while (NetworkSceneSingleton<Spawner>.i == null || !GameManager.GetLocalPlayer<NuclearOption.Networking.Player>(out var p) || p == null || p.HQ == null)
            {
                if (Time.realtimeSinceStartup - t0 > 120f) throw new TimeoutException("the mission never started");
                yield return null;
            }
            yield return Wait(6f);
            var csm = SceneSingleton<CameraStateManager>.i;
            if (Environment.GetEnvironmentVariable("WTM_SHOTS") == "1") { yield return Pictures(csm); yield break; }
            if (Environment.GetEnvironmentVariable("WTM_TAKEOFF") is string plan && plan != "") { yield return Takeoffs(plan); yield break; }

            // --- mouse, brake key
            foreach (var key in new[] { "SmallFighter1", "Multirole1" })
            {
                yield return Spawn(key, 250f);
                var a = Mine(); var ci = a.GetInputs();
                Vector3 m = AimRig.AimForward; FakeInput.Mouse = new Vector2(20f, 0f); yield return Wait(0.5f);
                float moved = Vector3.Angle(m, AimRig.AimForward);
                m = AimRig.AimForward; yield return Wait(2f);
                float drift = Vector3.Angle(m, AimRig.AimForward);
                Check($"{key}: the mouse moves the circle, and it stays put after that", moved > 1f && drift < 0.01f, $"moved {moved:0.0} deg, then {drift:0.000}");

                Aim(a, 0f, 0f); yield return Wait(1f);
                float before = ci.throttle, shut = Brakes(a);
                Cfg.BrakeKeyAirbrake.Value = false; FakeInput.Held.Add("Brake"); yield return Wait(1f);
                Check($"{key}: brake key does nothing with the setting off", ci.throttle == before && Brakes(a) < 0.5f, $"throttle {before:0.00} -> {ci.throttle:0.00}, brakes {shut:0.00} -> {Brakes(a):0.00}");
                Cfg.BrakeKeyAirbrake.Value = true;
                foreach (bool only in new[] { false, true })
                {
                    Cfg.AirbrakeOnly.Value = only; FakeInput.Held.Add("Brake"); yield return Wait(2f);
                    float held = ci.throttle, open = Brakes(a), v = a.speed; Shot($"brake-{key}{(only ? "-only" : "")}"); FakeInput.Held.Remove("Brake"); yield return Wait(2f);
                    Check($"{key}: brake key opens the brakes {(only ? "and leaves the engine alone" : "and cuts the throttle")}, and shuts them again",
                        before > 0f && held == (only ? before : 0f) && Mathf.Abs(ci.throttle - before) < 0.01f && open > 0.8f && Brakes(a) < 0.5f,
                        $"throttle {before:0.00} -> {held:0.00} -> {ci.throttle:0.00}, brakes {shut:0.00} -> {open:0.00} -> {Brakes(a):0.00}, speed {v:0}");
                }
                Cfg.AirbrakeOnly.Value = false;
            }

            // --- target reticle and selection
            {
                var a = Mine(); var hud = SceneSingleton<CombatHUD>.i; var hmd = SceneSingleton<NuclearOption.PhysicalHUD.PhysicalHMDCenter>.i;
                foreach (bool orbit in new[] { false, true })
                {
                    string view = orbit ? "third person" : "cockpit";
                    if (orbit) { csm.SwitchState(csm.orbitState); yield return Wait(1.5f); }
                    Aim(a, 12f, 4f); yield return Wait(0.5f); yield return new WaitForEndOfFrame();
                    Vector2 circle = Cam.WorldToScreenPoint(AimRig.MouseAimPos(a));
                    float pick = Vector2.Distance(circle, hud.targetDesignator.transform.position), seen = Vector2.Distance(circle, Cam.WorldToScreenPoint(hmd.TargetDesignator.transform.position));
                    // The selection point is placed before the camera moves, so it trails by a frame; the game's radius is 100 px.
                    Check($"{view}: the diamond is on the circle", seen < 2f && pick < 20f, $"diamond {seen:0.0} px off, selection point {pick:0.0} px off, circle at {circle}");
                    Shot("reticle-" + (orbit ? "orbit" : "cockpit"));

                    // The nearest building, once the plane has turned to it: the game marks, and so selects, only what is near enough and in view.
                    var u = UnitRegistry.allUnits.Where(x => x is Building && !x.disabled).OrderBy(x => (x.transform.position - a.transform.position).sqrMagnitude).First();
                    for (float t = 0f; t < 25f; t += Time.deltaTime)
                    {
                        Vector3 to = u.transform.position - a.transform.position; AimRig.SetAimForward(to.normalized); yield return null;
                        if (t > 1f && Vector3.Angle(a.transform.forward, to) < 15f) break;
                    }
                    yield return null;
                    AccessTools.Method(typeof(CombatHUD), "TargetSelect").Invoke(hud, new object[] { false }); yield return null;
                    var got = a.weaponManager.GetTargetList();
                    Check($"{view}: selects the unit under the circle", got.Contains(u), $"aimed at {u.unitName}, {(u.transform.position - a.transform.position).magnitude / 1000f:0.0} km, at {Cam.WorldToScreenPoint(u.transform.position)}, selection point {(Vector2)hud.targetDesignator.transform.position}, selected {string.Join(", ", got.Select(x => x.unitName))}");
                    hud.DeselectAll(false);

                    // Free-look at the same building with the circle parked elsewhere: what you look at is what you select.
                    Aim(a, -18f, 6f); yield return Wait(0.7f); yield return new WaitForEndOfFrame();
                    Vector2 mid = Cam.WorldToScreenPoint(hmd.TargetDesignator.transform.position);   // where the diamond is when free-look begins: it must stay there
                    float off = Vector2.Distance(mid, new Vector2(Screen.width, Screen.height) * 0.5f); FakeInput.Held.Add("Free Look");
                    for (float t = 0f; t < 3f; t += Time.deltaTime)
                    {
                        Vector3 to = Cam.transform.InverseTransformDirection(u.transform.position - Cam.transform.position);
                        Vector3 h = Cam.transform.InverseTransformDirection(Cam.ScreenPointToRay(mid).direction);
                        FakeInput.Mouse = new Vector2(Mathf.Atan2(to.x, to.z) - Mathf.Atan2(h.x, h.z), Mathf.Atan2(to.y, to.z) - Mathf.Atan2(h.y, h.z)) * Mathf.Rad2Deg; yield return null;
                    }
                    yield return new WaitForEndOfFrame();
                    seen = Vector2.Distance(mid, Cam.WorldToScreenPoint(hmd.TargetDesignator.transform.position)); pick = Vector2.Distance(mid, hud.targetDesignator.transform.position);
                    float away = Vector2.Distance(mid, Cam.WorldToScreenPoint(AimRig.MouseAimPos(a)));
                    Check($"{view}, free-look: the diamond stays where it was on the screen", seen < 2f && pick < 2f && away > 100f && off > 5f, $"at {mid}, {off:0} px from the screen centre; diamond {seen:0.0} px off, selection point {pick:0.0} px off, circle {away:0} px away");
                    Shot("freelook-" + (orbit ? "orbit" : "cockpit")); yield return null;
                    AccessTools.Method(typeof(CombatHUD), "TargetSelect").Invoke(hud, new object[] { false }); yield return null;
                    got = a.weaponManager.GetTargetList();
                    // Identical hangars stand side by side, and the game ranks all it marks within 100 px: any one of them near the middle, and not at the circle, is right.
                    Vector2 at = got.Count == 1 ? (Vector2)Cam.WorldToScreenPoint(got[0].transform.position) : new Vector2(-999f, -999f), ring = Cam.WorldToScreenPoint(AimRig.MouseAimPos(a));
                    Check($"{view}, free-look: selects what you look at", Vector2.Distance(at, mid) < 100f && Vector2.Distance(at, ring) > 100f,
                        $"looked at {u.unitName} {Vector2.Distance(Cam.WorldToScreenPoint(u.transform.position), mid):0} px from the diamond, selected {string.Join(", ", got.Select(x => x.unitName))} {Vector2.Distance(at, mid):0} px from the diamond and {Vector2.Distance(at, ring):0} px from the circle, the same one: {got.Contains(u)}");
                    hud.DeselectAll(false); FakeInput.Held.Remove("Free Look"); yield return Wait(1f);
                }
                Aim(a, 12f, 4f); yield return Wait(0.3f); yield return new WaitForEndOfFrame(); Vector2 was = Cam.WorldToScreenPoint(hmd.TargetDesignator.transform.position);
                FakeInput.Held.Add("Free Look"); yield return Wait(0.3f);
                Vector3 view0 = Cam.transform.forward; FakeInput.Mouse = new Vector2(400f, 0f); yield return Wait(0.5f);
                float turned = Vector3.Angle(view0, Cam.transform.forward), moved = Vector2.Distance(hud.targetDesignator.transform.position, was);
                Check("free-look: the mouse turns the view, and the reticle stays where it was on the screen", turned > 60f && moved < 2f, $"turned {turned:0} deg, {moved:0.0} px off");
                FakeInput.Held.Remove("Free Look");
            }

            // --- an error in the law, or in the mouse code, hands the controls back
            foreach (bool mouse in new[] { false, true })
            {
                var h = new Harmony("com.no.wtmouseaim.selftest");
                foreach (var target in AccessTools.GetDeclaredMethods(mouse ? typeof(AimRig) : typeof(ChaseController)).Where(x => x.Name == (mouse ? "Update" : "Apply")))
                    h.Patch(target, prefix: new HarmonyMethod(typeof(SelfTest), nameof(Throwing)));
                yield return Wait(0.6f); bool stopped = PilotPlayerStatePatch.Broken && !Cfg.On; Shot(mouse ? "stopped-mouse" : "stopped"); yield return Wait(0.2f);
                h.UnpatchSelf(); PilotPlayerStatePatch.Retry(); yield return Wait(1f);
                Check($"an error in the {(mouse ? "mouse code" : "law")} gives the stock controls back, and a retry works", stopped && Cfg.On && !PilotPlayerStatePatch.Broken, $"stopped {stopped}, on again {Cfg.On}");
            }

            // --- other mods: one with an outdated patch on the same game function, one with the same key, one that adds a vehicle
            {
                var ours = new Harmony(WTMouseAimPlugin.PluginGuid); var other = new Harmony("selftest.other");
                var hook = AccessTools.Method(typeof(CameraStateManager), "LateUpdate");
                yield return Spawn("SmallFighter1", 250f); csm.SwitchState(csm.cockpitState); yield return Wait(1f);
                FakeInput.Held.Add("Free Look"); yield return Wait(0.5f); bool owned = CockpitCameraPatch.OwnsView && AimRig.Captured;
                // Theirs loads first and fails, then ours: on the cockpit view's own function (seen at players) ours must not notice; on our own hook ours is gone.
                foreach (var target in new[] { AccessTools.Method(typeof(CameraCockpitState), "UpdateState"), hook })
                {
                    ours.Unpatch(hook, HarmonyPatchType.All, WTMouseAimPlugin.PluginGuid);
                    bool theirs = false, mine = false; string blame = "";
                    try { other.Patch(target, transpiler: new HarmonyMethod(typeof(SelfTest), nameof(Outdated))); } catch { theirs = true; }
                    try { ours.CreateClassProcessor(typeof(CockpitCameraPatch)).Patch(); } catch { mine = true; blame = WTMouseAimPlugin.AlsoPatchedBy(typeof(CockpitCameraPatch)); }
                    yield return Wait(0.5f); bool still = CockpitCameraPatch.OwnsView && AimRig.Captured, released = !CockpitCameraPatch.OwnsView && !AimRig.Captured;
                    other.Unpatch(target, HarmonyPatchType.All, "selftest.other");
                    if (target != hook)
                        Check("another mod's outdated patch on the cockpit view: ours still works", owned && theirs && !mine && still, $"ours before {owned}, their patch failed {theirs}, ours failed {mine}, ours still {still}");
                    else
                    {
                        ours.Unpatch(hook, HarmonyPatchType.All, WTMouseAimPlugin.PluginGuid);
                        ours.CreateClassProcessor(typeof(CockpitCameraPatch)).Patch(); yield return Wait(0.5f);
                        bool back = CockpitCameraPatch.OwnsView && AimRig.Captured;
                        Check("another mod's outdated patch on our own hook: free-look gets its mouse back, and the log says who", theirs && mine && released && blame.Contains("selftest.other") && back,
                            $"their patch failed {theirs}, then ours failed {mine}, mouse released {released}, ours again {back}, '{blame.Trim()}'");
                    }
                }
                FakeInput.Held.Remove("Free Look");

                var cfg = new BepInEx.Configuration.ConfigFile(Path.Combine(BepInEx.Paths.ConfigPath, "wtmouseaim-selftest-keys.cfg"), false) { SaveOnConfigSet = false };
                cfg.Bind("a", "plain", KeyCode.F6); cfg.Bind("a", "shortcut", new BepInEx.Configuration.KeyboardShortcut(KeyCode.F7, KeyCode.LeftControl));
                bool f6 = WTMouseAimPlugin.Uses(cfg, KeyCode.F6), f7 = WTMouseAimPlugin.Uses(cfg, KeyCode.F7), f5 = WTMouseAimPlugin.Uses(cfg, KeyCode.F5);
                Check("another mod's key is seen in its settings", f6 && f7 && !f5, $"plain {f6}, with Ctrl {f7}, unused {f5}");

                bool jet = Guards.CanFly(Mine()), glider = Guards.Flies(false, false, 20f, 8000f, 200f), tank = Guards.Flies(false, false, 3f, 26000f, 25f), unread = Guards.Flies(false, false, 0f, 0f, 0f);
                Check("only what can fly is steered", jet && glider && !tank && unread, $"jet {jet}, no computer but wings {glider}, 26 t on 3 m2 at 25 m/s {tank}, nothing could be read {unread}");
            }

            // --- turret
            {
                yield return Spawn("AttackHelo1", 50f);
                var a = Mine(); csm.SwitchState(csm.orbitState); yield return Wait(1f);
                // Aimed relative to the airframe, inside the gun's own limits (-60 to 10 deg), whatever the helicopter is doing.
                for (float t = 0f; t < 4f; t += Time.deltaTime) { AimRig.SetAimForward(a.transform.rotation * Quaternion.Euler(15f, 25f, 0f) * Vector3.forward); yield return null; }
                yield return new WaitForFixedUpdate();
                var gun = a.weaponManager.currentWeaponStation.Turrets[0]; float miss = Vector3.Angle(gun.GetDirection() - gun.transform.position, AimRig.AimForward);
                Check("third person: the gun points at the circle", miss < 3f, $"{miss:0.0} deg off, following a moving point"); Shot("turret"); yield return Wait(0.3f);
                // Blades are not parts to the game, so its own count of lost parts stays 0 here.
                bool whole = !UsageStats.Broken(a); int hanging = a.GetComponentsInChildren<SwashRotor>(true).Length; UsageStats.Blades(a.engines.First(e => e is RotorShaft))[0].BreakRandomSegment(); yield return Wait(0.2f);
                bool rotor = UsageStats.Broken(a); float parts = a.partDamageTracker.GetDetachedRatio();
                yield return Spawn("QuadVTOL1", 50f); a = Mine(); var prop = a.engines.FirstOrDefault(e => e is ConstantSpeedProp); whole &= !UsageStats.Broken(a);
                if (prop != null) AccessTools.Method(typeof(ConstantSpeedProp), "ApplyBladeDamage").Invoke(prop, null);
                Check("usage stats: a broken rotor or propeller blade counts as damage", whole && rotor && UsageStats.Broken(a), $"whole before {whole}, rotor {rotor} with {parts:0.00} of the parts lost, propeller {UsageStats.Broken(a)}, blades under the aircraft {hanging}, engines of the second {string.Join(" ", a.engines.Select(e => e.GetType().Name))}");
            }
            {
                // The way the mouse is read where user32.dll is missing. Nobody can move it here, so this proves only that it works without an error.
                var missing = AccessTools.Field(typeof(AimRig), "_noUser32"); missing.SetValue(null, true); string error = "none";
                try { AccessTools.Method(typeof(AimRig), "ReadMouse").Invoke(null, null); } catch (Exception e) { error = (e.InnerException ?? e).GetType().Name; }
                missing.SetValue(null, false);
                Check("without user32.dll the mouse is read through Unity", error == "none", $"error {error}");
            }
            // --- F8 with its 15 seconds, and the usage stats with a yes to everything. Nothing is sent: the harness build has no network code
            {
                UsageStats.TestStart();
                Check("usage stats: nothing without a yes", !UsageStats.Mark("felt wrong", true).StartsWith("Noted") && UsageStats.Outbox.Count == 0, $"{UsageStats.Outbox.Count} messages");
                yield return Questions("question-");
                UsageStats.Answer(true, true, true);
                yield return Spawn("Multirole1", 250f);
                var a = Mine();
                for (int i = 0; i < 4; i++) { Aim(a, i % 2 == 0 ? 40f : -40f, 3f); yield return Wait(4f); }
                // An overshoot in the seconds AFTER a turn ended belongs to that turn. The closest approach is made up, the rest is the real path.
                var chase = ChaseController.For(a); var closest = AccessTools.Field(typeof(ChaseController), "_offMin"); var ended = AccessTools.Field(typeof(ChaseController), "_manvDone"); float limit = Cfg.AnomalyOvershootDeg.Value;
                Aim(a, 40f, 3f); yield return Wait(0.5f);   // the turn before this one is reported now
                for (float t = 0f; t < 8f && ended.GetValue(chase) == null; t += Time.deltaTime) yield return null;
                bool waiting = ended.GetValue(chase) != null; Cfg.AnomalyOvershootDeg.Value = 0.5f; closest.SetValue(chase, -1f); yield return Wait(0.3f); Cfg.AnomalyOvershootDeg.Value = limit; yield return Wait(4f);
                string said = UsageStats.Mark("felt wrong", true);
                ManeuverRecorder.ToggleLocal(); yield return Wait(2f);
                string file = Path.Combine(BepInEx.Paths.BepInExRootPath, ManeuverRecorder.For(a).CurrentFile);
                ManeuverRecorder.ToggleLocal();
                var rows = File.ReadAllLines(file).Where(l => l.Length > 0 && char.IsDigit(l[0])).Select(l => float.Parse(l.Split(',')[0], System.Globalization.CultureInfo.InvariantCulture)).ToList();
                float gap = 0f; for (int i = 1; i < rows.Count; i++) gap = Mathf.Max(gap, rows[i] - rows[i - 1]);
                Check("F8 starts 15 seconds before the key", rows[rows.Count - 1] - rows[0] > 16f && gap < 0.2f, $"{rows[rows.Count - 1] - rows[0]:0.0} s in a 2 s recording, biggest gap {gap:0.00} s");
                File.Copy(file, Path.Combine(_dir, "f8.csv"), true); File.Delete(file);
                yield return Wait(4f);
                UsageStats.Problem("error Made up in SelfTest"); yield return Wait(0.2f);
                Cfg.Enabled.Value = false; yield return Wait(1f); Cfg.Enabled.Value = true;
                UsageStats.TestNextGameStart();
                var got = UsageStats.Outbox.ToDictionary(o => o.what, o => o.p);
                File.WriteAllText(Path.Combine(_dir, "flight.json"), got["flight"].ToString());
                File.WriteAllLines(Path.Combine(_dir, "usage.txt"), UsageStats.Outbox.Select(o => o.what + " " + o.p.ToString(Newtonsoft.Json.Formatting.Indented)));
                Check("usage stats: joined, error, session and flight, in that order", string.Join(" ", UsageStats.Outbox.Select(o => o.what)) == "joined error session flight" && said.StartsWith("Noted"), string.Join(" ", UsageStats.Outbox.Select(o => o.what)));
                var miss = new[] { "system", "mods", "turns", "aircraftLimits", "minutesOff" }.Where(k => got["session"][k] == null).ToList();
                Check("usage stats: the session holds the longer list", miss.Count == 0 && got["session"]["flights"] == null, miss.Count == 0 ? $"system {got["session"]["system"]}, turns {got["session"]["turns"]}".Replace("\n", "").Replace("\r", "") : "missing " + string.Join(", ", miss));
                string turns = got["session"]["turns"]?.ToString() ?? ""; Check("usage stats: an overshoot just after a turn is counted", waiting && turns.Contains("\"overshot\": 1"), $"turn had ended {waiting}, {turns}".Replace("\n", "").Replace("\r", ""));
                var data = ((string)got["flight"]["data"]).Split('\n'); float at = (float)got["flight"]["at"];
                float last = float.Parse(data[data.Length - 1].Split(',')[0], System.Globalization.CultureInfo.InvariantCulture);
                Check("flight sample: 15 s before and 5 s after, no position", at > 14f && at < 15.5f && last - at > 4.5f && last - at < 5.5f && !data[0].Contains("pos") && data[0].EndsWith("slip,nozzle,massKg,fps") && !data[data.Length / 2].EndsWith(",,,") && data.All(l => l.Split(',').Length == data[0].Split(',').Length),
                    $"{data.Length} rows, {string.Join("\n", data).Length / 1024} KB, marked at {at:0.0} of {last:0.0} s");
                var agreed = new List<string>();   // a yes to the old list stays a yes to the old list
                foreach (var (y, tick) in new[] { (false, true), (true, false), (true, true) })
                {
                    Cfg.FlightTerms.Value = 0; bool before = UsageStats.Longer; UsageStats.Answer(y, true, tick);
                    agreed.Add($"{before} {UsageStats.Longer} {Cfg.FlightSamples.Value} {(ManeuverRecorder.For(a).FlightSample(out _, UsageStats.Longer) ?? "").Split('\n')[0].EndsWith("fps")}");
                }
                Check("flight samples: the longer list only after its own yes", string.Join(", ", agreed) == "False False True False, False False True False, False True True True", string.Join(", ", agreed));
                UsageStats.TestEnd();
                Check("usage stats: off deletes the ID and the file, and forgets every yes", !Directory.GetFiles(BepInEx.Paths.ConfigPath, "wtmouseaim-selftest-*").Any() && !Cfg.UsageMore.Value && !Cfg.FlightSamples.Value, $"more {Cfg.UsageMore.Value}, flights {Cfg.FlightSamples.Value}");
            }
            Check("the real pointer was left alone", Cursor.lockState == CursorLockMode.None, $"lock {Cursor.lockState}");
        }
    }
}
