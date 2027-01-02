using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.TestTools;
using UnityEngine.Rendering.Universal;

namespace RescueWorks.Tests
{
    /// <summary>
    /// Physics and mission tests. They boot the real level through GameBootstrap, switch
    /// Unity to script-driven physics (Physics.simulationMode = Script) and advance the same
    /// Step() methods the game uses in FixedUpdate, so every result below is produced by
    /// PhysX on the real level geometry.
    /// </summary>
    public class GameplayTests
    {
        private GameBootstrap _game;
        private const float Dt = 0.02f;
        /// <summary>Rows for the task's tension log (evidence/logs/winch_tension_*_l01.csv); see <see cref="LogTension"/>.</summary>
        private readonly System.Text.StringBuilder _tensionLog = new System.Text.StringBuilder();
        /// <summary>When set, <see cref="Sim"/> writes every fifth step to the tension log under this name.</summary>
        private string _logScenario;

        private static string EvidenceDir
        {
            get
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "evidence", "logs"));
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private IEnumerator Boot()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            _game = new GameObject("Game").AddComponent<GameBootstrap>();
            _game.LevelId = "L01_cliff_rescue";
            _game.CreateUi = false;
            _game.AutoPauseOnFocusLoss = false;
            float waited = 0f;
            while (!_game.IsReady && waited < 60f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_game.IsReady, "level became ready (waited " + waited.ToString("0.0") + "s)");
        }

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            if (_game != null)
            {
                // the level is a separate scene root; detach the line, then remove it along with the bootstrap
                _game.Shutdown();
                UnityEngine.Object.Destroy(_game.gameObject);
            }
            _game = null;
            foreach (var ui in UnityEngine.Object.FindObjectsByType<GameUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(ui.gameObject);
            }
            foreach (var es in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(es.gameObject);
            }
            foreach (var link in UnityEngine.Object.FindObjectsByType<CableLink>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(link.gameObject);
            }
            foreach (var tool in UnityEngine.Object.FindObjectsByType<Placeable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(tool.gameObject);
            }
            if (_tensionLog.Length > 0)
            {
                string file = Path.Combine(EvidenceDir, "winch_tension_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + TestContext.CurrentContext.Test.Name + ".csv");
                File.WriteAllBytes(file, System.Text.Encoding.UTF8.GetBytes(
                    "scenario,t_s,tension_N,spool_m,path_m,load_ratio,reel_in,reel_out,contacts\n" + _tensionLog.ToString()));
                Debug.Log("[Test] tension log written to " + file);
            }
            _tensionLog.Length = 0;
        }

        /// <summary>One row of the tension log: time, tension, spool, path and load, every 0.1 s of simulation.</summary>
        private void LogTension(string scenario, float t)
        {
            WinchSystem w = _game.Winch;
            CableLink l = w != null ? w.Link : null;
            _tensionLog.Append(scenario).Append(',').Append(t.ToString("0.00")).Append(',')
                .Append((w != null ? w.Tension : 0f).ToString("0")).Append(',')
                .Append((l != null ? l.SpoolLength : 0f).ToString("0.000")).Append(',')
                .Append((l != null ? l.PathLength : 0f).ToString("0.000")).Append(',')
                .Append((w != null ? w.Tension / Mathf.Max(1f, w.MaxTension) : 0f).ToString("0.000")).Append(',')
                .Append(w != null && w.ReelIn ? 1 : 0).Append(',').Append(w != null && w.ReelOut ? 1 : 0).Append(',')
                .Append(l != null ? l.ContactCount : 0).Append('\n');
        }

        private delegate bool ReelPolicy(float t);

        /// <summary>Advance the simulation by `seconds`, optionally winching according to `reel`.</summary>
        private void Sim(float seconds, ReelPolicy reel)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            bool reelNow = false;
            for (int i = 0; i < steps; i++)
            {
                float t = i * Dt;
                reelNow = reel != null && reel(t);
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.ReelIn = reelNow;
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                if (_logScenario != null && i % 5 == 0)
                {
                    LogTension(_logScenario, t);
                }
                if (_game.Mission.State != MissionState.Running)
                {
                    break;
                }
            }
        }

        /// <summary>Compact wheel state of a vehicle: tyre load, spin and brake per wheel.</summary>
        private static string Wheels(VehiclePhysics v)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < v.Wheels.Count; i++)
            {
                WheelHit hit;
                bool grounded = v.Wheels[i].collider.GetGroundHit(out hit);
                sb.Append(grounded ? (hit.force / 1000f).ToString("0.0") + "kN" : "air")
                  .Append('/').Append(v.Wheels[i].collider.rpm.ToString("0")).Append("rpm")
                  .Append('/').Append(v.Wheels[i].collider.brakeTorque.ToString("0")).Append(' ');
            }
            return sb.ToString();
        }

        private static string Pose(VehiclePhysics v)
        {
            Vector3 p = v.Body.position;
            Vector3 e = v.Body.rotation.eulerAngles;
            return "(" + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + ", " + p.z.ToString("0.00") + ") yaw=" + (e.y > 180f ? e.y - 360f : e.y).ToString("0") + " pitch=" + (e.x > 180f ? e.x - 360f : e.x).ToString("0");
        }

        [UnityTest]
        public IEnumerator L01_ReferenceSolutions_CompleteTheRescue()
        {
            yield return Boot();
            var log = new List<string>();
            int won = 0;
            foreach (SolutionData s in _game.Level.solutions)
            {
                _game.ResetMission();
                Assert.IsTrue(_game.ApplySolution(s), "solution could be applied: " + s.name);
                Sim(s.settleSeconds, null);
                Vector3 truckStart = _game.Truck.Body.position;
                float peak = 0f;
                int steps = Mathf.CeilToInt(s.winchSeconds / Dt);
                float t = 0f;
                float nextTrace = 0f;
                var trace = new System.Text.StringBuilder();
                var rig = new System.Text.StringBuilder();
                if (_game.Winch.Link != null)
                {
                    foreach (CableNode cn in _game.Winch.Link.Nodes)
                    {
                        rig.Append(cn.nodeId).Append('@').Append(cn.WorldPosition.ToString("0.00"))
                            .Append(cn.body != null ? "[" + cn.body.name + "]" : "[static]").Append(' ');
                    }
                }
                Debug.Log("[Test] " + s.name + " rig: " + rig + "| path=" + _game.Winch.Link.PathLength.ToString("0.00")
                          + " spool=" + _game.Winch.SpoolLength.ToString("0.00") + " contacts=" + _game.Winch.Link.ContactCount
                          + " limit=" + _game.Winch.MaxTension.ToString("0") + "N");
                for (int i = 0; i < steps && _game.Mission.State == MissionState.Running; i++, t += Dt)
                {
                    // reel until every wheel of the car is inside the zone, then let go so it can settle (as the HUD instructs)
                    bool reel = !_game.Mission.TargetInZone;
                    _game.Truck.Step(Dt);
                    _game.Target.Step(Dt);
                    _game.Winch.ReelIn = reel;
                    _game.Winch.Step(Dt);
                    _game.Mission.Step(Dt);
                    if (i % 5 == 0)
                    {
                        LogTension("l01_" + s.name, t);
                    }
                    peak = Mathf.Max(peak, _game.Winch.Tension);
                    Physics.Simulate(Dt);
                    if (t >= nextTrace)
                    {
                        nextTrace += 0.5f;
                        trace.Append("    t=").Append(t.ToString("0.0")).Append("s reel=").Append(reel ? 1 : 0)
                            .Append(" T=").Append((_game.Winch.Tension / 1000f).ToString("0.0")).Append("kN spool=").Append(_game.Winch.SpoolLength.ToString("0.00"))
                            .Append(" path=").Append((_game.Winch.Link != null ? _game.Winch.Link.PathLength : 0f).ToString("0.00"))
                            .Append(" contacts=").Append(_game.Winch.Link != null ? _game.Winch.Link.ContactCount : 0)
                            .Append(" car=").Append(Pose(_game.Target)).Append(" v=").Append(_game.Target.Speed.ToString("0.00"))
                            .Append(_game.Target.Body.IsSleeping() ? " sleep" : "").Append(" inZone=").Append(_game.Mission.TargetInZone ? 1 : 0)
                            .Append(" | carWheels ").Append(Wheels(_game.Target))
                            .Append(" truck=").Append(Pose(_game.Truck)).Append('\n');
                    }
                }
                Debug.Log("[Test] " + s.name + " trace\n" + trace);
                MissionResult r = _game.Mission.CurrentResult();
                string line = s.name + ": state=" + _game.Mission.State + " after " + t.ToString("0.0") + "s"
                              + " stars=" + _game.Mission.Stars
                              + " peakTensionKN=" + (peak / 1000f).ToString("0.0")
                              + " damageCar=" + r.targetDamage.ToString("0.000") + " damageTruck=" + r.truckDamage.ToString("0.000")
                              + " toolsUsed=" + r.toolsUsed
                              + "\n    car=" + Pose(_game.Target) + "\n    truck=" + Pose(_game.Truck)
                              + " truckMoved=" + Vector3.Distance(truckStart, _game.Truck.Body.position).ToString("0.00") + "m"
                              + " inZone=" + _game.Mission.TargetInZone + " fail=" + _game.Mission.FailReasonKind
                              + "\n" + trace;
                Debug.Log("[Test] " + line);
                log.Add(line);
                if (_game.Mission.State == MissionState.Won)
                {
                    won++;
                }
            }
            File.WriteAllBytes(Path.Combine(EvidenceDir, "reference_solutions_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"),
                System.Text.Encoding.UTF8.GetBytes(DateTime.Now.ToString("s") + " L01_cliff_rescue\n" + string.Join("\n", log.ToArray()) + "\n"));
            Assert.AreEqual(_game.Level.solutions.Length, won, "every reference solution completes the rescue:\n" + string.Join("\n", log.ToArray()));
        }

        [UnityTest]
        public IEnumerator L01_ReelReleasedAtTheZoneEarnsThreeStars()
        {
            // The HUD tells the player to release E once the car is in the safe zone, but holding it must
            // not spoil the rescue. Until 2026-12-27 (defect D-BAL-1) the browser smoke test played the
            // direct pull with E held to the end and the winch dragged the arrived car about 4 m into the
            // back of the truck: two stars. Both ways are simulated here and every impact on the car is
            // logged with its time, so a star loss can be traced to what happens after the car has arrived.
            yield return Boot();
            SolutionData s = _game.Level.solutions[0];
            foreach (bool releaseAtZone in new[] { true, false })
            {
                _game.ResetMission();
                Assert.IsTrue(_game.ApplySolution(s), "solution could be applied: " + s.name);
                Sim(s.settleSeconds, null);
                var impacts = new List<string>();
                float reelT = 0f;
                DamageMonitor monitor = _game.Target.GetComponent<DamageMonitor>();
                Action<float> onImpact = add => impacts.Add("t=" + (s.settleSeconds + reelT).ToString("0.00") + "s +" + add.ToString("0.000")
                                                            + " car=" + Pose(_game.Target) + " v=" + _game.Target.Speed.ToString("0.00")
                                                            + (_game.Mission.TargetInZone ? " inZone" : ""));
                monitor.OnImpact += onImpact;
                _logScenario = releaseAtZone ? "l01_direct_pull_released" : "l01_direct_pull_held";
                Sim(60f, t =>
                {
                    reelT = t;
                    return !releaseAtZone || !_game.Mission.TargetInZone;
                });
                _logScenario = null;
                monitor.OnImpact -= onImpact;
                MissionResult r = _game.Mission.CurrentResult();
                string how = releaseAtZone ? "E released at the zone" : "E held to the end";
                Debug.Log("[Test] " + s.name + ", " + how + ": state=" + _game.Mission.State + " after " + (s.settleSeconds + reelT).ToString("0.0")
                          + "s stars=" + _game.Mission.Stars + " damageCar=" + r.targetDamage.ToString("0.000") + " tools=" + r.toolsUsed
                          + " carImpacts=" + impacts.Count + (impacts.Count > 0 ? "\n    " + string.Join("\n    ", impacts.ToArray()) : ""));
                Assert.AreEqual(MissionState.Won, _game.Mission.State, how + ": the rescue completes");
                float gap = Vector3.Distance(_game.Target.Body.position, _game.Truck.Body.position);
                Debug.Log("[Test] " + how + ": car " + Pose(_game.Target) + " truck " + Pose(_game.Truck) + " gap=" + gap.ToString("0.00") + "m");
                Assert.Greater(gap, 3.2f, how + ": the car is not dragged into the truck once it is in the safe zone");
                Assert.AreEqual(3, _game.Mission.Stars, how + ": three stars");
            }
        }

        [UnityTest]
        public IEnumerator L01_LazyPullFromSpawn_JamsAtTheRailAndTheWinchLetsGo()
        {
            // The guard rail funnels the rescue through the gap: a line straight from the spawn pose drags
            // the car into the rail below the road. Holding E there is the overload case of task T03: the
            // winch pulls up to its rated pull, warns, and lets go of the line when the stall lasts. The
            // rescue does not complete: the level is a puzzle, not a "hold E" exercise.
            yield return Boot();
            _game.ResetMission();
            Sim(1.5f, null);
            var nodes = new List<CableNode> { _game.Build.FindNode("winch"), _game.Build.FindNode("target:rear") };
            Assert.IsNotNull(_game.Build.CreateLink(nodes), "line can be attached from the spawn pose");
            float t = 0f, nextTrace = 0f, peak = 0f;
            // The car is dragged 25 m over the scree in fits and starts before it jams for good under the
            // road edge, scraping on at a few centimetres per second under the rated pull. What has to be
            // predictable is the overload on that final jam: mark when the line is at the rated pull to stay.
            // A scraping load flickers around the rated pull; the winch's own stall timer survives a dip of
            // a step or two (it decays at twice the rate only while the load is off), so such a dip does not
            // end the jam here either. Counting every dip ended the jam 0.06 s before the warning on
            // 2027-01-01, although the line had been at the rated pull for half a second (D-RESET-2's settle
            // had moved the car's resting pose by millimetres, and the scrape over the scree is chaotic).
            float jamAt = -1f, jamSinceWarning = -1f, warnedAt = -1f, dipFor = 0f;
            int cutouts = 0;
            _game.Winch.OverloadReleased += w => cutouts++;
            var trace = new System.Text.StringBuilder();
            for (int i = 0; i < 60 * 50 && _game.Mission.State == MissionState.Running && _game.Winch.HasRope; i++, t += Dt)
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.ReelIn = !_game.Mission.TargetInZone;
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                peak = Mathf.Max(peak, _game.Winch.Tension);
                float load = _game.Winch.Tension / _game.Winch.MaxTension;
                if (load >= _game.Winch.StallFraction)
                {
                    if (jamAt < 0f)
                    {
                        jamAt = t;
                    }
                    dipFor = 0f;
                }
                else if (load < _game.Winch.StallFraction - _game.Winch.StallHysteresis)
                {
                    dipFor += Dt;
                    if (dipFor >= 0.05f)
                    {
                        jamAt = -1f;
                    }
                }
                else
                {
                    dipFor = 0f;
                }
                if (warnedAt < 0f && _game.Winch.IsOverloaded)
                {
                    warnedAt = t;
                    jamSinceWarning = jamAt;
                }
                if (i % 5 == 0)
                {
                    LogTension("l01_lazy_pull", t);
                }
                if (t >= nextTrace)
                {
                    nextTrace += 2f;
                    trace.Append("    t=").Append(t.ToString("0.0")).Append("s winch=").Append(_game.Winch.State)
                        .Append(" T=").Append((_game.Winch.Tension / 1000f).ToString("0.0")).Append("kN spool=")
                        .Append(_game.Winch.SpoolLength.ToString("0.00")).Append(" car=").Append(Pose(_game.Target)).Append('\n');
                }
            }
            float releasedAt = _game.Winch.HasRope ? -1f : t;
            Debug.Log("[Test] lazy pull: " + (releasedAt >= 0f ? "the winch let go of the line at t=" + releasedAt.ToString("0.0") + "s" : "the line is still on after " + t.ToString("0.0") + "s")
                      + "; line at the rated pull to stay from t=" + jamSinceWarning.ToString("0.0") + "s, overload warning at t=" + warnedAt.ToString("0.0") + "s, peak " + (peak / 1000f).ToString("0.0")
                      + " kN, cut-outs " + cutouts + ", car=" + Pose(_game.Target) + " state=" + _game.Mission.State + "\n" + trace);
            Assert.IsFalse(_game.Winch.HasRope, "the winch let go of the jammed line");
            Assert.AreEqual(1, cutouts, "one cut-out");
            Assert.Greater(warnedAt - jamSinceWarning, 0.2f, "the overload warning follows the jam");
            Assert.Less(warnedAt - jamSinceWarning, 1.5f, "and follows it promptly (the warning time is 0.35 s of stall)");
            Assert.Greater(releasedAt - warnedAt, 3f, "the warning comes seconds before the line is released");
            Assert.GreaterOrEqual(releasedAt - jamSinceWarning, _game.Winch.OverloadReleaseSeconds - 0.1f, "the line is released only once the stall has lasted the release time");
            Assert.Less(releasedAt - jamSinceWarning, _game.Winch.OverloadReleaseSeconds + 2f, "and not much later");
            Assert.AreEqual(0, _game.Build.Links.Count, "the build system no longer lists the line");
            Assert.AreEqual(WinchState.Detached, _game.Winch.State);
            Assert.AreNotEqual(MissionState.Won, _game.Mission.State, "a pull that ignores the guard-rail gap should not rescue the car");
            // E is still held and nothing happens any more: no line, no pull
            yield return null;
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<CableLink>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "no line object is left behind");
            // The car hangs under the road edge on the scree: with the line gone it slides back down the
            // slope under its own weight. It must not climb, and the truck must not move.
            Vector3 carAtRelease = _game.Target.Body.position, truckAtRelease = _game.Truck.Body.position;
            Sim(2f, t => true);
            Debug.Log("[Test] lazy pull: 2 s after the cut-out with E still held: car " + Pose(_game.Target) + " (was " + carAtRelease.ToString("0.00")
                      + "), truck moved " + Vector3.Distance(truckAtRelease, _game.Truck.Body.position).ToString("0.000") + " m, tension " + _game.Winch.Tension.ToString("0") + " N");
            Assert.LessOrEqual(_game.Target.Body.position.y, carAtRelease.y + 0.05f, "nothing pulls the car up without a line");
            Assert.Less(Vector3.Distance(truckAtRelease, _game.Truck.Body.position), 0.05f, "nothing pulls the truck without a line");
            Assert.AreEqual(0f, _game.Winch.Tension);
            // and the winch is not stuck: the proper rig pulls again
            Assert.IsTrue(_game.ApplySolution(_game.Level.solutions[0]), "a new line can be rigged after the cut-out");
            Sim(4f, t => true);
            Assert.Greater(_game.Winch.Tension, 1000f, "the new line pulls");
        }

        /// <summary>
        /// Task T02, rollover recovery: a truck that lies on its side or roof for two seconds is recognised
        /// and the player is told; the mission is not lost, and a retry puts the truck back on the road,
        /// where it drives again.
        /// </summary>
        [UnityTest]
        public IEnumerator Truck_RolloverIsDetectedAndRetryPutsItBackOnTheRoad()
        {
            yield return Boot();
            Sim(1.0f, null);
            Assert.IsFalse(_game.TruckOverturned);
            // laid on its left side: the body's flank 2 cm above the road, a hair past the balance point
            // (dropped from higher, the truck bounces off its flank and rocks back onto its wheels)
            Vector3 onRoad = _game.Truck.Body.position + Vector3.up * 0.94f;
            Quaternion onItsSide = Quaternion.AngleAxis(92f, Vector3.forward) * _game.Truck.Body.rotation;
            _game.Truck.SetPose(onRoad, onItsSide);
            Sim(1.0f, null);
            Assert.IsFalse(_game.TruckOverturned, "one second on its side does not count as a rollover yet");
            Assert.Less(Vector3.Dot(_game.Truck.Body.rotation * Vector3.up, Vector3.up), 0.35f, "it came to rest on its side");
            Sim(1.5f, null);
            Assert.IsTrue(_game.Truck.IsFlipped, "the truck knows that it is lying on its side");
            Assert.IsTrue(_game.TruckOverturned, "and the game knows it");
            StringAssert.Contains("overturned", _game.Notice);
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "a truck on its side is not a lost mission: the player may retry");
            Debug.Log("[Test] rollover: on its side at " + Pose(_game.Truck) + " up=" + Vector3.Dot(_game.Truck.Body.rotation * Vector3.up, Vector3.up).ToString("0.00")
                      + ", notice \"" + _game.Notice + "\"");

            var sw = new System.Diagnostics.Stopwatch();
            sw.Start();
            _game.Retry();
            sw.Stop();
            Sim(1.0f, null);
            Debug.Log("[Test] rollover: retry took " + ((float)sw.Elapsed.TotalMilliseconds).ToString("0.00") + " ms; truck " + Pose(_game.Truck) + " (spawn " + _game.Truck.InitialPosition.ToString("0.00") + ")");
            Assert.IsFalse(_game.TruckOverturned);
            Assert.IsFalse(_game.Truck.IsFlipped);
            Assert.Less(Vector3.Distance(_game.Truck.InitialPosition, _game.Truck.Body.position), 0.3f, "back on its wheels on the spawn");
            Assert.Greater(Vector3.Dot(_game.Truck.Body.rotation * Vector3.up, Vector3.up), 0.99f, "upright");
            Vector3 start = _game.Truck.Body.position;
            _game.Truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            Sim(2.0f, null);
            _game.Truck.Command = DriveCommand.None;
            Assert.Greater(Vector3.Distance(start, _game.Truck.Body.position), 2f, "and it drives away");
        }

        /// <summary>
        /// Defect D-CAM-1: while winching, a tree crown covered the truck. A tree that stands between the
        /// camera and what it looks at is not drawn; it stays hidden a moment after the camera has moved
        /// on (no flicker at the edge of the view) and is drawn again afterwards.
        /// </summary>
        [UnityTest]
        public IEnumerator Camera_HidesATreeThatStandsBetweenItAndTheTruck()
        {
            yield return Boot();
            CameraOccluder[] trees = UnityEngine.Object.FindObjectsByType<CameraOccluder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(trees.Length, 0, "the level's pines can be looked through");
            CameraOccluder tree = trees[0];
            yield return null;     // the occluder measures its crown in Start
            Renderer[] parts = tree.GetComponentsInChildren<Renderer>();
            Camera cam = _game.Camera;
            _game.Rig.enabled = false;
            Vector3 pivot = _game.Truck.transform.position + Vector3.up * 1.5f;     // the follow camera's look point at boot
            // stand beyond the tree, on the line from the truck through its crown
            Vector3 crown = tree.Crown.center;
            cam.transform.position = crown + (crown - pivot).normalized * 4f + Vector3.up * 0.5f;
            cam.transform.LookAt(pivot);
            _game.Rig.RefreshOccluders();
            Debug.Log("[Test] camera occlusion: " + trees.Length + " pines; crown of " + tree.name + " at " + crown.ToString("0.00") + " radius " + tree.Crown.extents.x.ToString("0.00")
                      + "; camera at " + cam.transform.position.ToString("0.00") + " looking at the truck " + pivot.ToString("0.00") + ": " + _game.Rig.HiddenOccluders + " in the way");
            Assert.GreaterOrEqual(_game.Rig.HiddenOccluders, 1, "the camera notices the crown in its way");
            Assert.IsTrue(tree.Hidden, "the tree is hidden");
            foreach (Renderer r in parts)
            {
                Assert.IsTrue(r.forceRenderingOff, r.name + " is not drawn while it covers the truck");
            }

            // from the road side nothing is in the way; the tree stays hidden a moment, then comes back
            cam.transform.position = pivot + new Vector3(5f, 3f, -7f);
            cam.transform.LookAt(pivot);
            _game.Rig.RefreshOccluders();
            Assert.AreEqual(0, _game.Rig.HiddenOccluders, "nothing between the camera and the truck from the road side");
            Assert.IsTrue(tree.Hidden, "still hidden right after the camera moved on");
            yield return new WaitForSecondsRealtime(0.7f);
            yield return null;
            Assert.IsFalse(tree.Hidden, "drawn again once it has stopped being in the way");
            foreach (Renderer r in parts)
            {
                Assert.IsFalse(r.forceRenderingOff, r.name + " is drawn again");
            }
            // and the trunk is still solid for everything except the camera's query
            foreach (Renderer r in parts)
            {
                r.enabled = true;
            }
            _game.Rig.enabled = true;
        }

        [UnityTest]
        public IEnumerator Pulley_RedirectsThePull()
        {
            // flat synthetic site: truck at the origin facing +Z, car 8 m out in +X and 8 m in +Z,
            // anchor + pulley directly "down-stream" of the car in Z. Through the pulley the car must
            // move along -Z; a straight pull from the winch would move it toward -X as well.
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(5f, -0.5f, 5f);
            ground.transform.localScale = new Vector3(80f, 1f, 80f);
            ground.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            ground.isStatic = true;
            VehiclePhysics truck = LevelBuilder.SpawnVehicle(new SpawnData("rw_recovery_truck_01", Vector3.zero, 0f),
                VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), null, "truck");
            WinchSystem winch = LevelBuilder.AttachWinch(truck, 60f, 32000f);
            VehiclePhysics car = LevelBuilder.SpawnVehicle(new SpawnData("rw_stranded_car_01", new Vector3(8f, 0.02f, 8f), 0f),
                VehicleRole.Car, VehiclePhysics.Tuning.Car(), null, "car");
            var buildGo = new GameObject("Build");
            BuildSystem build = buildGo.AddComponent<BuildSystem>();
            build.Budget = new BudgetData { anchor = 2, pulley = 2 };
            foreach (var n in truck.GetComponentsInChildren<CableNode>(true)) build.RegisterNode(n);
            foreach (var n in car.GetComponentsInChildren<CableNode>(true)) build.RegisterNode(n);
            yield return null;
            yield return null;

            for (int i = 0; i < 100; i++)
            {
                truck.Step(Dt);
                car.Step(Dt);
                Physics.Simulate(Dt);
            }
            Placeable anchor = build.PlaceAnchor(new Vector3(8f, 0f, 0f), 0f);
            Assert.IsNotNull(anchor, "anchor placed");
            Placeable pulley = build.AttachPulley(anchor.Attach);
            Assert.IsNotNull(pulley, "pulley clipped");
            CableLink link = build.CreateLink(new List<CableNode> { winch.Node, pulley.Sheave, build.FindNode("car:rear") });
            Assert.IsNotNull(link, "line routed through the pulley");
            Vector3 carStart = car.Body.position, truckStart = truck.Body.position;
            for (int i = 0; i < 60 * 4; i++)
            {
                truck.Step(Dt);
                car.Step(Dt);
                winch.ReelIn = true;
                winch.Step(Dt);
                Physics.Simulate(Dt);
            }
            Vector3 carDelta = car.Body.position - carStart;
            Debug.Log("[Test] pulley redirect: carDelta=" + carDelta.ToString("0.00") + " truckDelta=" + (truck.Body.position - truckStart).ToString("0.00")
                      + " tension=" + (winch.Tension / 1000f).ToString("0.0") + "kN");
            Assert.Greater(-carDelta.z, 1.0f, "car moved toward the pulley (-Z)");
            Assert.Less(Mathf.Abs(carDelta.x), 0.6f, "car moved straight along Z, not toward the winch (a direct pull would add -X)");
            Assert.Greater(truck.Body.position.z, truckStart.z - 0.05f, "truck stays put");
            UnityEngine.Object.Destroy(buildGo);
            UnityEngine.Object.Destroy(ground);
            UnityEngine.Object.Destroy(truck.gameObject);
            UnityEngine.Object.Destroy(car.gameObject);
        }

        [UnityTest]
        public IEnumerator Mission_RetryKeepsTheRigWithoutPulling()
        {
            // A retry puts both vehicles back on their start poses but keeps the placed gear. The rope
            // wound in during the attempt is far shorter than the distance between the start poses:
            // in the 2026-12-12 build it snapped taut at the 12 kN limit and hauled the reset car off
            // the bench (13.96 m in 3 s, the truck 19.79 m) while nobody touched a key. After a retry
            // nothing may pull; the line stays when it still fits and is disconnected, with a notice,
            // when it does not.
            yield return Boot();
            Vector3 truckSpawn = _game.Truck.Body.position;
            // Both reference lines fit the rope from the spawn: the direct pull is 25 m; anchor_pulley runs
            // from a parking spot 2 m nearer the gap to an anchor on the verge past the zone and needs about
            // 43.6 m of the 46 m rope (defect D-BAL-2: with the 40 m rope of the first build a retry had to
            // disconnect it and the player had to rig it again; the anchor moved off the lane and the rope
            // was lengthened on 2027-01-01, decision D-033).
            var lineSurvives = new Dictionary<string, bool> { { "direct_pull", true }, { "anchor_pulley", true } };
            foreach (SolutionData s in _game.Level.solutions)
            {
                _game.ResetMission();
                Assert.IsTrue(_game.ApplySolution(s), "solution could be applied: " + s.name);
                Vector3 carStart = _game.Target.Body.position;
                float spoolBefore = _game.Winch.SpoolLength;
                for (int i = 0; i < 600 && Vector3.Distance(carStart, _game.Target.Body.position) < 4f; i++)
                {
                    StepWorld(true);
                }
                float moved = Vector3.Distance(carStart, _game.Target.Body.position);
                float woundIn = spoolBefore - _game.Winch.SpoolLength;
                Assert.Greater(moved, 3.5f, s.name + ": the car was pulled away from its start pose before the retry");
                Assert.Greater(woundIn, 3f, s.name + ": rope was wound in before the retry");

                _game.ResetMission();
                bool kept = _game.Winch.HasRope;
                float slackAfter = kept ? _game.Winch.Link.Slack : -1f;
                string notice = _game.RetryNotice;
                float peak = 0f;
                Vector3 carAt1s = carStart;
                for (int i = 0; i < 150; i++)
                {
                    StepWorld(false);
                    peak = Mathf.Max(peak, _game.Winch.Tension);
                    if (i == 49)
                    {
                        carAt1s = _game.Target.Body.position;
                    }
                }
                // The car may settle in the first second after it is set down; rolling afterwards is
                // what the taut rope used to cause and what must stay gone.
                float carSettle = Vector3.Distance(carStart, carAt1s);
                float carCreep = Vector3.Distance(carAt1s, _game.Target.Body.position);
                float truckOffSpawn = Vector3.Distance(truckSpawn, _game.Truck.Body.position);
                Debug.Log("[Test] retry " + s.name + ": woundIn=" + woundIn.ToString("0.00") + "m carMoved=" + moved.ToString("0.00")
                          + "m | after the retry: line=" + (kept ? "kept slack=" + slackAfter.ToString("0.00") + "m" : "removed")
                          + " peakTension=" + peak.ToString("0") + "N"
                          + " carSettle(0-1s)=" + carSettle.ToString("0.000") + "m carCreep(1-3s)=" + carCreep.ToString("0.000") + "m"
                          + " truckOffSpawn=" + truckOffSpawn.ToString("0.000") + "m toolsUsed=" + _game.Build.ToolsUsed
                          + " resetMs=" + _game.LastResetMs.ToString("0.00") + " state=" + _game.Mission.State
                          + (string.IsNullOrEmpty(notice) ? "" : " notice=\"" + notice + "\""));
                Assert.AreEqual(lineSurvives[s.name], kept, s.name + ": whether the line survives the retry");
                if (kept)
                {
                    Assert.Greater(slackAfter, 0.3f, s.name + ": the kept line is slack on the start poses");
                    Assert.AreEqual("", notice, s.name + ": nothing to tell the player");
                }
                else
                {
                    StringAssert.Contains("Not enough cable", notice, s.name + ": the player is told why the line is gone");
                    Assert.AreEqual(s.tools.Length, _game.Build.ToolsUsed, s.name + ": the placed anchors and pulleys are kept");
                }
                Assert.Less(peak, 50f, s.name + ": nothing is under tension after the retry until the winch is used");
                Assert.Less(carSettle, 0.5f, s.name + ": the car waits on its start pose");
                Assert.Less(carCreep, 0.05f, s.name + ": the car does not roll away while nobody touches the controls");
                Assert.Less(truckOffSpawn, 0.5f, s.name + ": the truck is back on its spawn");
                Assert.AreEqual(MissionState.Running, _game.Mission.State, s.name + ": the mission is running again");

                // The rig still works: the kept line pulls again, a disconnected one can be rebuilt.
                if (!kept)
                {
                    Assert.IsTrue(_game.ApplySolution(s), s.name + ": the rig can be rebuilt after the retry");
                }
                for (int i = 0; i < 600 && Vector3.Distance(carStart, _game.Target.Body.position) < 1f; i++)
                {
                    StepWorld(true);
                }
                Assert.Greater(Vector3.Distance(carStart, _game.Target.Body.position), 0.9f, s.name + ": the rig pulls again after the retry");
            }
        }

        /// <summary>One physics step of the whole game with the winch reeling in or idle.</summary>
        private void StepWorld(bool reel)
        {
            _game.Truck.Step(Dt);
            _game.Target.Step(Dt);
            _game.Winch.ReelIn = reel;
            _game.Winch.Step(Dt);
            _game.Mission.Step(Dt);
            Physics.Simulate(Dt);
        }

        [UnityTest]
        public IEnumerator Winch_TensionIsClampedAndPullsTheTruck()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 10f);
            ground.transform.localScale = new Vector3(80f, 1f, 80f);
            ground.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            ground.isStatic = true;
            VehiclePhysics truck = LevelBuilder.SpawnVehicle(new SpawnData("rw_recovery_truck_01", Vector3.zero, 0f),
                VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), null, "truck");
            WinchSystem winch = LevelBuilder.AttachWinch(truck, 60f, 24000f);
            // an immovable load 14 m behind the truck
            var stump = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stump.transform.position = new Vector3(0f, 0.5f, -16.5f);
            stump.transform.localScale = new Vector3(1f, 1f, 1f);
            stump.isStatic = true;
            var endNode = new GameObject("stump").AddComponent<CableNode>();
            endNode.transform.position = new Vector3(0f, 0.6f, -16f);
            endNode.Initialise(CableNodeKind.AnchorAttach, "stump:attach", "Stump");
            var holder = new GameObject("Build");
            BuildSystem build = holder.AddComponent<BuildSystem>();
            build.RegisterNode(winch.Node);
            build.RegisterNode(endNode);
            yield return null;
            yield return null;
            for (int i = 0; i < 100; i++)
            {
                truck.Step(Dt);
                Physics.Simulate(Dt);
            }
            CableLink link = build.CreateLink(new List<CableNode> { winch.Node, endNode });
            Assert.IsNotNull(link);
            // three seconds: long after the overload warning (0.35 s of stall), before the cut-out (4 s)
            float peak = 0f;
            Vector3 start = truck.Body.position;
            for (int i = 0; i < 60 * 3; i++)
            {
                truck.Step(Dt);
                winch.ReelIn = true;
                winch.Step(Dt);
                peak = Mathf.Max(peak, winch.Tension);
                Physics.Simulate(Dt);
            }
            Debug.Log("[Test] clamp: peak=" + (peak / 1000f).ToString("0.0") + "kN limit=24.0kN final=" + (winch.Tension / 1000f).ToString("0.0")
                      + "kN truckDelta=" + (truck.Body.position - start).ToString("0.00") + " overload=" + winch.IsOverloaded
                      + " forceOnTruck=" + link.ForceOn(winch.Node).ToString("0"));
            Assert.LessOrEqual(peak, 24000f * 1.001f, "tension never exceeds the winch limit");
            Assert.Greater(peak, 20000f, "tension reached the limit against the immovable load");
            Assert.IsTrue(winch.IsOverloaded, "overload flag raised");
            // the reaction is really applied to the truck (toward the anchor), and the parked truck absorbs it:
            // wheels that do not turn hold the vehicle still against an external pull
            Vector3 onTruck = link.ForceOn(winch.Node);
            Assert.Greater(onTruck.magnitude, 20000f, "the line pulls the truck back with the clamped tension");
            Assert.Less(onTruck.z, -0.9f * onTruck.magnitude, "toward the anchor");
            Assert.Less(Vector3.Distance(truck.Body.position, start), 0.25f, "parked truck absorbs the reaction");
            UnityEngine.Object.Destroy(holder);
            UnityEngine.Object.Destroy(ground);
            UnityEngine.Object.Destroy(stump);
            UnityEngine.Object.Destroy(truck.gameObject);
        }

        [UnityTest]
        public IEnumerator Cable_RidesOverObstaclesAndPullsAlongTheBentPath()
        {
            // truck at the origin facing +Z, a concrete block between its rear winch and a fixed anchor
            // 16 m behind. The block is higher than the straight chord, so the rope has to bend over it:
            // the pull on the truck must point up and back toward the block, not along the chord.
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 10f);
            ground.transform.localScale = new Vector3(80f, 1f, 80f);
            ground.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            ground.isStatic = true;
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block";
            // 3 m high (top at y 3): the two straight pieces over its top edge are 14.29 m against a 13.58 m chord
            block.transform.position = new Vector3(0f, 1.5f, -8f);
            block.transform.localScale = new Vector3(2f, 3f, 2f);
            block.layer = RwResources.Layer("Prop");
            block.isStatic = true;
            VehiclePhysics truck = LevelBuilder.SpawnVehicle(new SpawnData("rw_recovery_truck_01", Vector3.zero, 0f),
                VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), null, "truck");
            WinchSystem winch = LevelBuilder.AttachWinch(truck, 60f, 24000f);
            var endNode = new GameObject("stump").AddComponent<CableNode>();
            endNode.transform.position = new Vector3(0f, 0.6f, -16f);
            endNode.Initialise(CableNodeKind.AnchorAttach, "stump:attach", "Stump");
            var holder = new GameObject("Build");
            BuildSystem build = holder.AddComponent<BuildSystem>();
            build.RegisterNode(winch.Node);
            build.RegisterNode(endNode);
            yield return null;
            yield return null;
            for (int i = 0; i < 100; i++)
            {
                truck.Step(Dt);
                Physics.Simulate(Dt);
            }
            CableLink link = build.CreateLink(new List<CableNode> { winch.Node, endNode });
            Assert.IsNotNull(link);
            float straight = Vector3.Distance(winch.Node.WorldPosition, endNode.WorldPosition);
            Assert.Greater(link.ContactCount, 0, "rope found the block");
            Assert.Greater(link.PathLength, straight + 0.3f, "path is longer than the straight chord");
            Assert.Greater(link.SpoolLength, link.PathLength, "line starts with slack");
            Assert.Less(link.PathLength, 14.29f + 0.1f, "path is the two straight pieces over the block top (no sampling detours)");
            // take up the slack until the winch pulls at its limit against the fixed anchor
            for (int i = 0; i < 60 * 2; i++)
            {
                truck.Step(Dt);
                winch.ReelIn = true;
                winch.Step(Dt);
                Physics.Simulate(Dt);
            }
            Vector3 onTruck = link.ForceOn(winch.Node);
            Vector3 back = -(truck.Body.rotation * Vector3.forward);
            Debug.Log("[Test] rope over block: straight=" + straight.ToString("0.00") + " path=" + link.PathLength.ToString("0.00")
                      + " contacts=" + link.ContactCount + " T=" + (winch.Tension / 1000f).ToString("0.0") + "kN forceOnTruck=" + onTruck.ToString("0")
                      + " truckMoved=" + (truck.Body.position - Vector3.zero).ToString("0.00"));
            Assert.Greater(winch.Tension, 20000f, "tension reached the limit");
            Assert.Greater(onTruck.y, 0.3f * onTruck.magnitude, "pull on the truck points up along the first rope piece");
            Assert.Greater(Vector3.Dot(onTruck, back), 0.5f * onTruck.magnitude, "pull on the truck points back toward the block");
            UnityEngine.Object.Destroy(holder);
            UnityEngine.Object.Destroy(ground);
            UnityEngine.Object.Destroy(block);
            UnityEngine.Object.Destroy(truck.gameObject);
        }

        [UnityTest]
        public IEnumerator Mission_FailsWhenTheCarFallsAndResetsInstantly()
        {
            yield return Boot();
            Sim(1.0f, null);
            Vector3 carStart = _game.Target.Body.position;
            // drop the car into the valley
            _game.Target.SetPose(carStart + Vector3.down * 12f, _game.Target.Body.rotation);
            Sim(0.1f, null);
            Assert.AreEqual(MissionState.Lost, _game.Mission.State, "falling below the fail line loses the mission");
            Assert.AreEqual(FailReason.TargetFell, _game.Mission.FailReasonKind);
            var sw = new System.Diagnostics.Stopwatch();
            sw.Start();
            _game.ResetMission();
            sw.Stop();
            float ms = (float)sw.Elapsed.TotalMilliseconds;
            Sim(1.0f, null);
            Debug.Log("[Test] reset took " + ms.ToString("0.0") + " ms; car back at " + Pose(_game.Target) + " (start " + carStart.ToString("0.00") + ")");
            Assert.AreEqual(MissionState.Running, _game.Mission.State);
            Assert.Less(ms, 1000f, "retry is effectively instant");
            Assert.Less(Vector3.Distance(_game.Target.Body.position, carStart), 0.5f, "car is back on its start pose");
        }

        /// <summary>
        /// D-RESET-2: a retry after the car had been knocked off its bench put it back on its start pose, but
        /// the car set off on its own at walking pace and rolled off the bench again within 7 s (recording of
        /// 2027-01-01, after the truck had rammed it at 45 km/h: TargetFell twice in a row, and the rescues
        /// rigged after the retry went nowhere because the mission was already lost).
        /// </summary>
        [UnityTest]
        public IEnumerator Mission_AfterAFallAndRetryTheCarStaysOnItsBench()
        {
            yield return Boot();
            Sim(1.0f, null);
            Vector3 carStart = _game.Target.Body.position;
            // shoved off the bench: it rolls along +X (the way the ramp points), over the edge and on down
            // the scree on its wheels, so the wheels are turning when the mission is lost
            _game.Target.Body.linearVelocity = new Vector3(3f, 0f, 0.2f);
            float fallen = 0f;
            while (_game.Mission.State == MissionState.Running && fallen < 12f)
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                fallen += Dt;
            }
            Assert.AreEqual(MissionState.Lost, _game.Mission.State, "the car fell");
            Assert.AreEqual(FailReason.TargetFell, _game.Mission.FailReasonKind);
            float spinning = 0f;
            foreach (var w in _game.Target.Wheels)
            {
                spinning = Mathf.Max(spinning, Mathf.Abs(w.collider.rpm));
            }
            Debug.Log("[Test] the car fell after " + fallen.ToString("0.0") + " s; wheels " + Wheels(_game.Target));
            Assert.Greater(spinning, 120f, "its wheels are still turning when the mission is lost");
            _game.ResetMission();
            Debug.Log("[Test] right after the retry: car " + Pose(_game.Target) + " v=" + _game.Target.Body.linearVelocity.ToString("0.00") + " wheels " + Wheels(_game.Target));
            _game.Truck.Step(Dt);
            _game.Target.Step(Dt);
            _game.Winch.Step(Dt);
            _game.Mission.Step(Dt);
            Physics.Simulate(Dt);
            Debug.Log("[Test] one step on: wheels " + Wheels(_game.Target) + " v=" + _game.Target.Body.linearVelocity.ToString("0.000"));
            var trace = new System.Text.StringBuilder();
            float away = 0f;
            for (int i = 0; i < 350; i++)          // 7 s: in the recording the car was over the edge at 6.6 s
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                away = Mathf.Max(away, Vector3.Distance(_game.Target.Body.position, carStart));
                if (i % 25 == 24)
                {
                    trace.Append("    t=").Append(((i + 1) * Dt).ToString("0.0")).Append(" s  car ").Append(Pose(_game.Target)).Append("  ").Append(Wheels(_game.Target)).Append('\n');
                }
                if (_game.Mission.State != MissionState.Running)
                {
                    break;
                }
            }
            Debug.Log("[Test] after the retry: furthest " + away.ToString("0.00") + " m from the start pose; mission " + _game.Mission.State + "\n" + trace);
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "the car does not fall again by itself");
            Assert.Less(away, 0.1f, "the car stays where the retry put it");
        }

        [UnityTest]
        public IEnumerator Mission_RescueCountsOnlyInsideTheSafeZone()
        {
            yield return Boot();
            // car parked on the road but outside the zone: nothing happens
            _game.Target.SetPose(new Vector3(0.5f, 0.05f, 14f), Quaternion.Euler(0f, 0f, 0f));
            Sim(3.0f, null);
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "a car outside the zone does not end the mission");
            Assert.IsFalse(_game.Mission.TargetInZone);
            // same car inside the zone and at rest: rescue counts after the hold time
            _game.Target.SetPose(new Vector3(0.5f, 0.05f, 0f), Quaternion.Euler(0f, 0f, 0f));
            Sim(1.0f, null);
            Assert.IsTrue(_game.Mission.TargetInZone);
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "hold time not elapsed yet");
            Sim(2.5f, null);
            Assert.AreEqual(MissionState.Won, _game.Mission.State, "rescue completes once the car rests in the zone");
            Assert.AreEqual(3, _game.Mission.Stars, "no tools and no damage earns three stars");
        }

        [UnityTest]
        public IEnumerator Game_BootsInRealtimeAndRunsStable()
        {
            // real player-loop test (no manual stepping): the level settles and nothing explodes for 3 s
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            _game = new GameObject("Game").AddComponent<GameBootstrap>();
            _game.LevelId = "L01_cliff_rescue";
            _game.CreateUi = true;
            _game.AutoPauseOnFocusLoss = false;
            float waited = 0f;
            while (!_game.IsReady && waited < 60f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_game.IsReady);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "nothing fails while the scene settles");
            Vector3 v = _game.Truck.Body.linearVelocity;
            Assert.IsFalse(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), "truck velocity finite");
            Assert.Greater(_game.Truck.Body.position.y, -1f, "truck on the road");
            Assert.Greater(_game.Target.Body.position.y, _game.Level.failY, "car still on the bench");
            Assert.AreEqual(1, _game.Platform.GameplayStarts, "gameplayStart reported once at boot");
            Debug.Log("[Test] realtime boot: loadMs=" + _game.LoadMs.ToString("0") + " truck=" + Pose(_game.Truck) + " car=" + Pose(_game.Target)
                      + " timeScale=" + Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Hud_BarsShowTheirValues()
        {
            // The HUD bars are plain rects. Built as "filled" Images without a sprite they drew their
            // whole rect whatever the value: in the browser screenshots of 2026-12-18 the tension bar
            // and both damage bars were full at 0 kN and 0% damage. Width has to follow the value.
            yield return Boot();
            GameUI.Create(_game);
            Image tensionFill = null, carFill = null, truckFill = null;
            foreach (Image img in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (img.name != "Fill" || img.transform.parent == null)
                {
                    continue;
                }
                string track = img.transform.parent.name;
                if (track == "BarBg")
                {
                    tensionFill = img;
                }
                else if (track == "CarBar")
                {
                    carFill = img;
                }
                else if (track == "TruckBar")
                {
                    truckFill = img;
                }
            }
            Assert.IsNotNull(tensionFill, "the tension bar has a fill");
            Assert.IsNotNull(carFill, "the car damage bar has a fill");
            Assert.IsNotNull(truckFill, "the truck damage bar has a fill");
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }
            Debug.Log("[Test] hud bars at rest: tension " + BarWidth(tensionFill).ToString("0.000") + " car " + BarWidth(carFill).ToString("0.000")
                      + " truck " + BarWidth(truckFill).ToString("0.000"));
            Assert.Less(BarWidth(tensionFill), 0.02f, "the tension bar is empty with no line");
            Assert.Less(BarWidth(carFill), 0.02f, "the car damage bar is empty on an undamaged car");
            Assert.Less(BarWidth(truckFill), 0.02f, "the truck damage bar is empty on an undamaged truck");

            // the car dropped on its side from 3 m hits the ground with the body (about 7.5 m/s):
            // that is what the damage monitor counts (wheel contacts are rays, an upright drop
            // leaves no mark, and tipping over from a metre up lands too softly)
            Vector3 carStart = _game.Target.Body.position;
            Quaternion onItsSide = Quaternion.AngleAxis(90f, _game.Target.Body.transform.forward) * _game.Target.Body.rotation;
            _game.Target.SetPose(carStart + Vector3.up * 3f, onItsSide);
            _game.Target.Body.WakeUp();
            Sim(1.2f, null);
            float damage = _game.Target.GetComponent<DamageMonitor>().Damage;
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }
            Debug.Log("[Test] hud bars after the car dropped on its side from 3 m: car damage " + damage.ToString("0.000") + " -> bar " + BarWidth(carFill).ToString("0.000"));
            Assert.Greater(damage, 0.05f, "the fall damaged the car");
            Assert.AreEqual(damage, BarWidth(carFill), 0.01f, "the car damage bar shows the damage");
            Assert.Less(BarWidth(truckFill), 0.02f, "the truck damage bar is still empty");
            Assert.Less(BarWidth(tensionFill), 0.02f, "the tension bar is still empty");

            // a real pull: the tension bar shows the tension as a fraction of the rated pull
            _game.ResetMission();
            Sim(0.1f, null);
            Assert.IsTrue(_game.ApplySolution(_game.Level.solutions[0]), "solution could be applied: " + _game.Level.solutions[0].name);
            Sim(_game.Level.solutions[0].settleSeconds, null);
            Sim(4.0f, t => true);
            float tension = _game.Winch.Tension;
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }
            float expected = tension / _game.Winch.MaxTension;
            Debug.Log("[Test] hud bars while pulling: tension " + (tension / 1000f).ToString("0.0") + " kN of " + (_game.Winch.MaxTension / 1000f).ToString("0")
                      + " -> bar " + BarWidth(tensionFill).ToString("0.000") + "; car damage " + _game.Target.GetComponent<DamageMonitor>().Damage.ToString("0.000")
                      + " -> bar " + BarWidth(carFill).ToString("0.000"));
            Assert.Greater(expected, 0.3f, "the pull is loaded");
            Assert.AreEqual(expected, BarWidth(tensionFill), 0.03f, "the tension bar shows the load");
            Assert.AreEqual(_game.Target.GetComponent<DamageMonitor>().Damage, BarWidth(carFill), 0.01f, "the car damage bar follows the pull's damage");
        }

        /// <summary>Width of a bar fill as a fraction of its track.</summary>
        private static float BarWidth(Image fill)
        {
            return fill.rectTransform.rect.width / ((RectTransform)fill.transform.parent).rect.width;
        }

        [UnityTest]
        public IEnumerator Rendering_ShadowKeywordsFollowTheRealShadowCasters()
        {
            // L01 has one shadow-casting light (the sun) and no shadow-casting point or spot light,
            // so Lit has to run with the main-light shadow variant only. URP 17.3 strips the
            // shadows-off variants and then forces the additional-lights shadow keyword on; in
            // a Web player the texture that reaches the comparison sampler is a colour texture,
            // the browser rejects every Lit draw and the level renders empty.
            yield return Boot();
            ScriptableRendererData[] renderers = Resources.FindObjectsOfTypeAll<ScriptableRendererData>();
            Assert.Greater(renderers.Length, 0, "the active pipeline's renderer data is loaded");
            foreach (ScriptableRendererData data in renderers)
            {
                Assert.IsTrue(ShadowOffVariants.IsKept(data), data.name + " keeps the shadows-off variants");
            }

            // The batch player loop draws no frames, so the keywords only change when a camera renders.
            Camera cam = _game.Camera;
            _game.Rig.enabled = false;
            Vector3 truck = _game.World.Truck.transform.position;
            cam.transform.position = truck + new Vector3(-7f, 6f, -9f);
            cam.transform.LookAt(truck + Vector3.up);
            cam.Render();
            bool additional = Shader.IsKeywordEnabled("_ADDITIONAL_LIGHT_SHADOWS");
            RenderTexture additionalMap = Shader.GetGlobalTexture("_AdditionalLightsShadowmapTexture") as RenderTexture;
            Debug.Log("[Test] shadow keywords with the truck in view: main=" + MainShadowKeyword() + " additional=" + additional
                      + " soft=" + Shader.IsKeywordEnabled("_SHADOWS_SOFT") + " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()]
                      + " additionalMap=" + DescribeShadowMap(additionalMap));
            Assert.IsTrue(MainShadowKeyword(), "the sun casts shadows and a caster is in view: Lit runs with a main-light shadow keyword");
            Assert.IsFalse(additional, "no shadow-casting additional light in L01: the keyword stays off, so Lit runs the variant without the additional-lights comparison sampler");
            if (additional)
            {
                Assert.IsNotNull(additionalMap, "with the keyword on, a shadow texture must be bound for additional lights");
                Assert.Greater(additionalMap.depth, 0, "the additional-lights shadow texture is a depth texture");
            }

            // with the sun's shadows switched off the keyword has to follow; URP's stock setup would force it on
            Light sun = RenderSettings.sun;
            LightShadows shadows = sun.shadows;
            sun.shadows = LightShadows.None;
            cam.Render();
            bool mainWithoutShadows = MainShadowKeyword();
            sun.shadows = shadows;
            cam.Render();
            bool mainRestored = MainShadowKeyword();
            _game.Rig.enabled = true;
            Debug.Log("[Test] shadow keyword with the sun's shadows off: main=" + mainWithoutShadows + "; switched back on: main=" + mainRestored);
            Assert.IsFalse(mainWithoutShadows, "no shadow-casting main light: the keyword goes off instead of being forced on");
            Assert.IsTrue(mainRestored, "shadow-casting main light again: the keyword is back on");
        }

        /// <summary>
        /// Unloading a level takes its sun away (found 2027-01-01). The sun was a separate scene object that
        /// GameBootstrap.Shutdown did not destroy, so every level loaded into a running game left a shadowless
        /// directional light behind: the next level was lit by two suns, and the one without shadows filled
        /// the shadows in. One level at a time means exactly one directional light.
        /// </summary>
        [UnityTest]
        public IEnumerator Level_UnloadingTakesTheSunWithIt()
        {
            for (int round = 0; round < 2; round++)
            {
                if (_game != null)
                {
                    _game.Shutdown();
                    UnityEngine.Object.Destroy(_game.gameObject);
                    _game = null;
                    yield return null;
                }
                int before = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
                Assert.AreEqual(0, before, "no light survives the previous level (round " + round + ")");
                yield return Boot();
                Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                Assert.AreEqual(1, lights.Length, "one light in the level (round " + round + ")");
                Assert.AreEqual(LightType.Directional, lights[0].type);
                Assert.AreSame(lights[0], RenderSettings.sun);
                Assert.IsTrue(lights[0].transform.IsChildOf(_game.World.Root.transform), "the sun belongs to the level root");
            }
        }

        /// <summary>
        /// Cast shadows reach the ground (D-SHADOW-1, 2026-12-12 to 2027-01-01). The defect was in this test:
        /// ReadShot took the screen point in Game-view pixels (640x480 in batch mode) and read it from the
        /// 1280x720 target, so it never looked at the shadow. With that fixed the pole darkens the quad by
        /// 21 percent under the game's sun; the test stays as the pipeline-only check (a plain receiver and
        /// a plain caster, outside the game's art).
        /// </summary>
        [UnityTest]
        public IEnumerator Rendering_PoleCastsAShadowOnTheRoad()
        {
            yield return Boot();
            Camera cam = _game.Camera;
            Light sun = RenderSettings.sun;
            Vector3 basePos = _game.World.Truck.transform.position + new Vector3(-2.6f, 0f, 0f);
            basePos = Ground(basePos);

            // a plain receiver and a plain caster, both outside the game's own art, so the test only sees the pipeline
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.position = basePos + Vector3.up * 0.06f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(5f, 5f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = new Material(lit) { color = new Color(0.6f, 0.6f, 0.6f) };
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(pole.GetComponent<Collider>());
            pole.transform.position = basePos + Vector3.up * 2.1f;
            pole.transform.localScale = new Vector3(0.25f, 4f, 0.25f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = new Material(lit) { color = Color.gray };

            // the shadow of the pole, 3 m above its foot, lands this far from the base along the light
            Vector3 sunDir = sun.transform.forward;
            Vector3 alongGround = new Vector3(sunDir.x, 0f, sunDir.z).normalized;
            Vector3 shadowPoint = basePos + new Vector3(sunDir.x, 0f, sunDir.z) * (3f / -sunDir.y) + Vector3.up * 0.07f;
            _game.Rig.enabled = false;
            cam.transform.position = basePos + Vector3.Cross(Vector3.up, alongGround) * 7.5f + Vector3.up * 4.5f;
            cam.transform.LookAt(basePos + Vector3.up * 1.5f);
            var shotRt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Render(cam, shotRt);
            float withShadow = Lum(ReadShot(shotRt, cam, shadowPoint));
            LightShadows mode = sun.shadows;
            sun.shadows = LightShadows.None;
            Render(cam, shotRt);
            float withoutShadow = Lum(ReadShot(shotRt, cam, shadowPoint));
            sun.shadows = mode;
            UnityEngine.Object.Destroy(shotRt);
            UnityEngine.Object.Destroy(quad);
            UnityEngine.Object.Destroy(pole);
            _game.Rig.enabled = true;
            Debug.Log("[Test] pole shadow: ground luminance with the sun's shadows=" + withShadow.ToString("F3")
                      + " without=" + withoutShadow.ToString("F3") + " at " + shadowPoint.ToString("F2") + " sunDir=" + sunDir.ToString("F3"));
            Assert.Less(withShadow, 0.85f * withoutShadow,
                "the pole's shadow darkens the ground under it (" + withShadow.ToString("F3") + " vs " + withoutShadow.ToString("F3") + ")");
        }

        /// <summary>
        /// The shadows on the game's own art (task T06): at the start of play the truck darkens the road
        /// beside it, seen from the art baseline's "04_road_shadow" camera, at the quality level the Web
        /// build runs and at the PC level. The samples lie in the band the sun's direction predicts for
        /// the shadow of the cab's left side (the roof is 1.8 m up, so its outline lands about 2.2 m
        /// along the light); the same samples have to be lit road when the sun's shadows are switched off.
        /// </summary>
        [UnityTest]
        public IEnumerator Rendering_TheTruckCastsAShadowOnTheRoad_AtTheWebAndThePCQuality()
        {
            yield return Boot();
            Camera cam = _game.Camera;
            Light sun = RenderSettings.sun;
            Vector3 sunDir = sun.transform.forward;
            Vector3 flat = new Vector3(sunDir.x, 0f, sunDir.z).normalized;
            Vector3 perp = Vector3.Cross(Vector3.up, flat);
            Vector3 foot = _game.Truck.transform.position;
            var points = new List<Vector3>();
            foreach (float along in new[] { 1.7f, 2.0f, 2.3f, 2.6f })
            {
                foreach (float across in new[] { -1.2f, -0.6f, 0f, 0.6f, 1.2f })
                {
                    points.Add(Ground(foot + flat * along + perp * across) + Vector3.up * 0.05f);
                }
            }
            int previous = QualitySettings.GetQualityLevel();
            string[] levels = QualitySettings.names;
            var sb = new System.Text.StringBuilder();
            var shotRt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            foreach (string level in new[] { "Mobile", "PC" })
            {
                int li = Array.IndexOf(levels, level);
                if (li < 0)
                {
                    continue;
                }
                QualitySettings.SetQualityLevel(li);
                foreach (ArtShots.Shot shot in ArtShots.All)
                {
                    if (shot.name == "04_road_shadow")
                    {
                        ArtShots.Apply(_game.Rig, shot);
                    }
                }
                yield return null;
                yield return null;
                Render(cam, shotRt);
                float[] with = points.ConvertAll(p => Lum(ReadShot(shotRt, cam, p))).ToArray();
                LightShadows mode = sun.shadows;
                sun.shadows = LightShadows.None;
                Render(cam, shotRt);
                float[] without = points.ConvertAll(p => Lum(ReadShot(shotRt, cam, p))).ToArray();
                sun.shadows = mode;

                // The road is not equally bright along it (asphalt, paint, distance), so every sample is
                // compared with itself. The median of the samples without shadows stands for plain road;
                // samples far from it are the truck (a few ground look-ups land under it) and are left out.
                var sorted = (float[])without.Clone();
                Array.Sort(sorted);
                float road = sorted[sorted.Length / 2];
                int best = -1, darkened = 0;
                for (int i = 0; i < points.Count; i++)
                {
                    if (Mathf.Abs(without[i] - road) > 0.12f * road)
                    {
                        continue;
                    }
                    if (best < 0 || with[i] < with[best])
                    {
                        best = i;
                    }
                    if (with[i] < 0.9f * without[i])
                    {
                        darkened++;
                    }
                }
                UnityEngine.Rendering.SphericalHarmonicsL2 probe = RenderSettings.ambientProbe;
                sb.Append("[Shadow] quality ").Append(level).Append(" pipeline=").Append(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name)
                  .Append(" sun intensity=").Append(sun.intensity.ToString("F2")).Append(" strength=").Append(sun.shadowStrength.ToString("F2")).Append(" soft=").Append(sun.shadows)
                  .Append(" ambient=").Append(RenderSettings.ambientMode).Append(" probe=").Append(probe[0, 0].ToString("F3")).Append('/').Append(probe[1, 0].ToString("F3")).Append('/').Append(probe[2, 0].ToString("F3"))
                  .Append(" sky=").Append(RenderSettings.ambientSkyColor.ToString("F2"))
                  .Append(" | plain road without shadows=").Append(road.ToString("F4"))
                  .Append(" | darkest shadow sample ").Append(best >= 0 ? points[best].ToString("F2") : "none").Append(": with=").Append(best >= 0 ? with[best].ToString("F4") : "-")
                  .Append(" without=").Append(best >= 0 ? without[best].ToString("F4") : "-").Append(" with/without=").Append(best >= 0 ? (with[best] / without[best]).ToString("F3") : "-")
                  .Append(" | road samples darkened by 10 percent or more: ").Append(darkened).Append('\n');
                Debug.Log(sb.ToString());
                Assert.GreaterOrEqual(best, 0, level + ": some sample lies on plain road (plain road is " + road.ToString("F4") + " without shadows)");
                Assert.Less(with[best], 0.85f * without[best],
                    level + ": the truck's shadow darkens the road by at least 15 percent (" + with[best].ToString("F3") + " with shadows, " + without[best].ToString("F3") + " without)");
                Assert.GreaterOrEqual(darkened, 4,
                    level + ": the shadow is an area, not a pixel (road samples darker by 10 percent or more: " + darkened + ")");
            }
            QualitySettings.SetQualityLevel(previous);
            UnityEngine.Object.Destroy(shotRt);
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Defect D-RENDER-1 (found at the G0 acceptance, 2026-12-19): the road flickered every frame. The kit's
        /// road tile has its top face at the tile's own height and the level lays the tiles on the flat shelf,
        /// which is at that same height. Two coplanar surfaces: every pixel of road showed whichever of the two
        /// won the depth comparison, and that flipped whenever the camera moved by a fraction of a pixel.
        /// What is asked here: under every tile the terrain the camera sees is lower than the tile's top face,
        /// while the surface the vehicles drive on is still the real height, so the wheels rest on the visible road.
        /// </summary>
        [UnityTest]
        public IEnumerator Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace()
        {
            yield return Boot();
            GameObject terrain = _game.World.Terrain;
            Mesh seen = terrain.GetComponent<MeshFilter>().sharedMesh;
            Mesh driven = terrain.GetComponent<MeshCollider>().sharedMesh;
            TerrainData data = _game.Level.terrain;

            // the collision surface is the real height everywhere
            Vector3[] drivenVertices = driven.vertices;
            for (int i = 0; i < drivenVertices.Length; i += 7)
            {
                Vector3 v = drivenVertices[i];
                Assert.Less(Mathf.Abs(v.y - TerrainBuilder.SampleHeight(data, v.x, v.z)), 0.001f, "collision surface at the real height near " + v.ToString("F1"));
            }

            // the rendered terrain on its own collider, so vehicles and props cannot answer the rays
            var probeObject = new GameObject("TerrainProbe");
            var probe = probeObject.AddComponent<MeshCollider>();
            probe.sharedMesh = seen;
            var tiles = new List<Transform>();
            foreach (Transform tr in _game.World.Root.GetComponentsInChildren<Transform>(true))
            {
                // the tile is the parent of its asphalt part; the kit prefab also names the parts "rw_road_segment_8m__…"
                if (tr.Find("rw_road_segment_8m__asphalt") != null)
                {
                    tiles.Add(tr);
                }
            }
            Assert.Greater(tiles.Count, 0, "the level lays road tiles");
            float lowestMiddle = float.MaxValue, lowestEdge = float.MaxValue;
            try
            {
                foreach (Transform tile in tiles)
                {
                    Transform asphalt = tile.Find("rw_road_segment_8m__asphalt");
                    float top = asphalt.GetComponent<MeshRenderer>().bounds.max.y;
                    for (float dx = -2.9f; dx <= 2.91f; dx += 0.58f)
                    {
                        for (float dz = -3.9f; dz <= 3.91f; dz += 0.65f)
                        {
                            Vector3 p = tile.TransformPoint(new Vector3(dx, 0f, dz));
                            float clearance = top - RenderedHeight(probe, p);
                            if (Mathf.Abs(dx) <= 2f)
                            {
                                lowestMiddle = Mathf.Min(lowestMiddle, clearance);
                            }
                            else
                            {
                                lowestEdge = Mathf.Min(lowestEdge, clearance);
                            }
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(probeObject);
            }
            Debug.Log("[Test] road tiles " + tiles.Count + ": the terrain seen under them is " + lowestMiddle.ToString("0.000")
                      + " m below their top face in the middle and " + lowestEdge.ToString("0.000") + " m at the edges");
            Assert.GreaterOrEqual(lowestMiddle, 0.025f, "terrain seen under the middle of the tiles (needs 25 mm of clearance)");
            Assert.GreaterOrEqual(lowestEdge, 0.008f, "terrain seen under the edges of the tiles (needs 8 mm of clearance)");
        }

        /// <summary>
        /// The symptom of D-RENDER-1 as the player sees it: a camera movement far smaller than a pixel must not
        /// change any but edge pixels. With coplanar road surfaces whole areas of road jumped between the tile's
        /// dark asphalt and the terrain's grey.
        /// </summary>
        [UnityTest]
        public IEnumerator Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel()
        {
            yield return Boot();
            Camera cam = _game.Camera;
            _game.Rig.enabled = false;
            Vector3 stand = _game.World.Truck.transform.position + new Vector3(0f, 3.6f, -8.8f);
            cam.transform.position = stand;
            cam.transform.LookAt(_game.World.Truck.transform.position + new Vector3(0f, 1.2f, 8f));
            var shotRt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Color32[] reference = Frame(cam, shotRt);
            var nudges = new[]
            {
                new Vector3(0.0002f, 0f, 0f), new Vector3(0f, 0.0003f, 0.0002f), new Vector3(-0.0004f, -0.0001f, 0.0003f)
            };
            int most = 0;
            string worst = "";
            foreach (Vector3 nudge in nudges)
            {
                cam.transform.position = stand + nudge;
                Color32[] moved = Frame(cam, shotRt);
                int changed = 0;
                for (int i = 0; i < reference.Length; i++)
                {
                    int d = Mathf.Max(Mathf.Abs(reference[i].r - moved[i].r),
                        Mathf.Max(Mathf.Abs(reference[i].g - moved[i].g), Mathf.Abs(reference[i].b - moved[i].b)));
                    if (d > 14)
                    {
                        changed++;
                    }
                }
                if (changed > most)
                {
                    most = changed;
                    worst = nudge.ToString("F5");
                }
            }
            UnityEngine.Object.Destroy(shotRt);
            _game.Rig.enabled = true;
            float fraction = most / (float)reference.Length;
            Debug.Log("[Test] road stability: " + most + " of " + reference.Length + " pixels changed by more than 14/255 after moving the camera by "
                      + worst + " m (" + fraction.ToString("P2") + ")");
            Assert.Less(fraction, 0.001f, "share of pixels that changed when the camera moved by " + worst + " m");
        }

        private static float RenderedHeight(Collider probe, Vector3 p)
        {
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 5f, Vector3.down, 50f))
            {
                if (h.collider == probe)
                {
                    return h.point.y;
                }
            }
            Assert.Fail("no rendered terrain under " + p.ToString("F2"));
            return float.NaN;
        }

        private static Color32[] Frame(Camera cam, RenderTexture target)
        {
            Render(cam, target);
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = prev;
            Color32[] px = tex.GetPixels32();
            UnityEngine.Object.Destroy(tex);
            return px;
        }

        private static Vector3 Ground(Vector3 near)
        {
            RaycastHit hit;
            return Physics.Raycast(near + Vector3.up * 10f, Vector3.down, out hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : near;
        }

        private static void Render(Camera cam, RenderTexture target)
        {
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = prevTarget;
        }

        private static float Lum(Color[] px)
        {
            float sum = 0f;
            foreach (Color c in px)
            {
                sum += 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            }
            return sum / px.Length;
        }

        private static Color[] ReadShot(RenderTexture rt, Camera cam, Vector3 world)
        {
            // 7x7 patch around a world point as the camera sees it (screen origin is bottom-left, like ReadPixels).
            // The screen point has to be taken with the render target set: with it cleared, WorldToScreenPoint
            // answers in Game-view pixels and the patch is read from the wrong place (found 2027-01-01).
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            Vector3 sp = cam.WorldToScreenPoint(world);
            cam.targetTexture = prevTarget;
            var tex = new Texture2D(7, 7, TextureFormat.RGBA32, false);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(Mathf.RoundToInt(sp.x) - 3, Mathf.RoundToInt(sp.y) - 3, 7, 7), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            UnityEngine.Object.Destroy(tex);
            return px;
        }

        private static bool MainShadowKeyword()
        {
            return Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS") || Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS_CASCADE");
        }

        private static string DescribeShadowMap(RenderTexture map)
        {
            return map != null ? map.width + "x" + map.height + " depth=" + map.depth + " " + map.format : "none";

        }
    }
}
