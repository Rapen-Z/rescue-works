using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace RescueWorks.Tests
{
    /// <summary>
    /// Winch and cable behaviour (task T03). The first tests run on a flat site: the truck at the origin
    /// facing +Z, optionally an immovable stump 16 m behind it and a car behind the truck, so a failure
    /// there is in WinchSystem, CableLink or VehiclePhysics, not in the terrain. The others boot the real
    /// level through GameBootstrap. Every simulated pull writes its tension to a CSV
    /// (evidence/logs/winch_tension_*.csv): the task's tension log.
    /// </summary>
    public class WinchTests
    {
        private const float Dt = 0.02f;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly StringBuilder _tensionLog = new StringBuilder();
        private GameBootstrap _game;

        private sealed class Site
        {
            public VehiclePhysics Truck;
            public VehiclePhysics Car;
            public WinchSystem Winch;
            public BuildSystem Build;
            public CableNode Stump;
        }

        private delegate bool ReelPolicy(float t);

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            SaveTensionLog();
            foreach (GameObject go in _spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }
            _spawned.Clear();
            if (_game != null)
            {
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
        }

        private static string EvidenceDir
        {
            get
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "evidence", "logs"));
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static int Count<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        /// <summary>One row of the tension log: scenario, time, tension, spool, path and load, every 0.1 s of simulation.</summary>
        private void LogTension(string scenario, float t, WinchSystem w)
        {
            CableLink l = w != null ? w.Link : null;
            _tensionLog.Append(scenario).Append(',').Append(t.ToString("0.00")).Append(',')
                .Append((w != null ? w.Tension : 0f).ToString("0")).Append(',')
                .Append((l != null ? l.SpoolLength : 0f).ToString("0.000")).Append(',')
                .Append((l != null ? l.PathLength : 0f).ToString("0.000")).Append(',')
                .Append((w != null ? w.Tension / Mathf.Max(1f, w.MaxTension) : 0f).ToString("0.000")).Append(',')
                .Append(w != null && w.ReelIn ? 1 : 0).Append(',').Append(w != null && w.ReelOut ? 1 : 0).Append(',')
                .Append(l != null ? l.ContactCount : 0).Append('\n');
        }

        private void SaveTensionLog()
        {
            if (_tensionLog.Length == 0)
            {
                return;
            }
            // the test name is part of the file name: several tests finish within the same second
            string file = Path.Combine(EvidenceDir, "winch_tension_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + TestContext.CurrentContext.Test.Name + ".csv");
            File.WriteAllBytes(file, System.Text.Encoding.UTF8.GetBytes("scenario,t_s,tension_N,spool_m,path_m,load_ratio,reel_in,reel_out,contacts\n" + _tensionLog.ToString()));
            Debug.Log("[Test] tension log written to " + file);
            _tensionLog.Length = 0;
        }

        // ------------------------------------------------------------------ flat site helpers

        private GameObject Box(string name, Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = rotation;
            go.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            go.isStatic = true;
            _spawned.Add(go);
            return go;
        }

        private VehiclePhysics Spawn(Vector3 position, float yaw, VehicleRole role, VehiclePhysics.Tuning tuning, string id)
        {
            VehiclePhysics v = LevelBuilder.SpawnVehicle(
                new SpawnData(role == VehicleRole.Truck ? "rw_recovery_truck_01" : "rw_stranded_car_01", position, yaw),
                role, tuning, null, id);
            _spawned.Add(v.gameObject);
            return v;
        }

        /// <summary>Flat site with a braked truck; the stump is an immovable load 16 m behind it, the car 15 m behind it facing the truck.</summary>
        private Site MakeSite(bool stump, bool car, float ropeLength = 60f, float maxTension = 12000f)
        {
            var s = new Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f), Quaternion.identity);
            s.Truck = Spawn(Vector3.zero, 0f, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), "truck");
            s.Winch = LevelBuilder.AttachWinch(s.Truck, ropeLength, maxTension);
            if (stump)
            {
                Box("Stump", new Vector3(0f, 0.5f, -16.5f), Vector3.one, Quaternion.identity);
                var nodeGo = new GameObject("stump");
                _spawned.Add(nodeGo);
                s.Stump = nodeGo.AddComponent<CableNode>();
                s.Stump.transform.position = new Vector3(0f, 0.6f, -16f);
                s.Stump.Initialise(CableNodeKind.AnchorAttach, "stump:attach", "Stump");
            }
            if (car)
            {
                s.Car = Spawn(new Vector3(0f, 0.3f, -15f), 0f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "car");
            }
            var holder = new GameObject("Build");
            _spawned.Add(holder);
            s.Build = holder.AddComponent<BuildSystem>();
            s.Build.RegisterNode(s.Winch.Node);
            if (s.Stump != null)
            {
                s.Build.RegisterNode(s.Stump);
            }
            if (s.Car != null)
            {
                foreach (var n in s.Car.GetComponentsInChildren<CableNode>(true))
                {
                    s.Build.RegisterNode(n);
                }
            }
            return s;
        }

        /// <summary>Advance the site by `seconds`; `before` runs before each step with the step time.</summary>
        private void Run(Site s, float seconds, Action<float> before = null)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                if (before != null)
                {
                    before(i * Dt);
                }
                s.Truck.Step(Dt);
                if (s.Car != null)
                {
                    s.Car.Step(Dt);
                }
                s.Winch.Step(Dt);
                Physics.Simulate(Dt);
            }
        }

        private static string Pose(VehiclePhysics v)
        {
            Vector3 p = v.Body.position;
            Vector3 e = v.Body.rotation.eulerAngles;
            return "(" + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + ", " + p.z.ToString("0.00") + ") yaw=" + (e.y > 180f ? e.y - 360f : e.y).ToString("0");
        }

        // ------------------------------------------------------------------ level helpers

        private IEnumerator Boot()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            _game = new GameObject("Game").AddComponent<GameBootstrap>();
            _game.LevelId = "L01_cliff_rescue";
            _game.CreateUi = false;
            _game.AutoPauseOnFocusLoss = true;
            float waited = 0f;
            while (!_game.IsReady && waited < 60f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_game.IsReady, "level became ready (waited " + waited.ToString("0.0") + "s)");
        }

        /// <summary>One physics step of the whole level with the winch reeling in or idle.</summary>
        private void StepWorld(bool reel)
        {
            _game.Truck.Step(Dt);
            _game.Target.Step(Dt);
            _game.Winch.ReelIn = reel;
            _game.Winch.Step(Dt);
            _game.Mission.Step(Dt);
            Physics.Simulate(Dt);
        }

        /// <summary>Advance the level by `seconds`, optionally winching according to `reel`.</summary>
        private void Sim(float seconds, ReelPolicy reel)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                StepWorld(reel != null && reel(i * Dt));
                if (_game.Mission.State != MissionState.Running)
                {
                    break;
                }
            }
        }

        /// <summary>Reel (or follow `reel`) until the car has moved `metres` from its pose now; returns how far it got.</summary>
        private float PullUntilMoved(float metres, float maxSeconds, ReelPolicy reel)
        {
            Vector3 start = _game.Target.Body.position;
            for (int i = 0; i < maxSeconds / Dt; i++)
            {
                StepWorld(reel == null || reel(i * Dt));
                if (Vector3.Distance(start, _game.Target.Body.position) >= metres || !_game.Winch.HasRope
                    || _game.Mission.State != MissionState.Running)
                {
                    break;
                }
            }
            return Vector3.Distance(start, _game.Target.Body.position);
        }

        // ------------------------------------------------------------------ flat site

        /// <summary>
        /// Defect D-PHYS-1: with the line on an immovable load and E held, the drum went on winding at
        /// 0.3 m/s after the tension had reached the rated pull. A winch cannot pull harder than its
        /// rating: when the load does not move the drum has to stop. What is asked here: once the
        /// tension is at the rated pull the spool length stays put (within a few centimetres) while the
        /// load stays stuck, the winch reports a stall, and the line keeps holding the rated pull.
        /// </summary>
        [UnityTest]
        public IEnumerator Winch_StallsAtTheRatedPullInsteadOfEatingRope()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Site s = MakeSite(true, false);
            yield return null;
            yield return null;
            Run(s, 2f);
            CableLink link = s.Build.CreateLink(new List<CableNode> { s.Winch.Node, s.Stump });
            Assert.IsNotNull(link, "line from the winch to the stump");
            // the cut-out is not what this test is about: give the winch all the time in the world
            s.Winch.OverloadReleaseSeconds = 1000f;
            float stretchAtLimit = s.Winch.MaxTension / link.Stiffness;
            float spoolAtLimit = -1f;
            var trace = new StringBuilder();
            s.Winch.ReelIn = true;
            Run(s, 8f, t =>
            {
                if (s.Winch.Tension >= 0.98f * s.Winch.MaxTension && spoolAtLimit < 0f)
                {
                    spoolAtLimit = s.Winch.SpoolLength;
                }
                LogTension("stall_stump", t, s.Winch);
                if (t % 1f < Dt * 0.5f)
                {
                    trace.Append("    t=").Append(t.ToString("0.0")).Append("s winch=").Append(s.Winch.State).Append(" T=").Append((s.Winch.Tension / 1000f).ToString("0.0")).Append("kN spool=")
                        .Append(s.Winch.SpoolLength.ToString("0.000")).Append(" path=").Append(link.PathLength.ToString("0.000")).Append('\n');
                }
            });
            float eaten = spoolAtLimit - s.Winch.SpoolLength;
            Debug.Log("[Test] stall: rated pull " + (s.Winch.MaxTension / 1000f).ToString("0") + " kN, stretch at the limit " + stretchAtLimit.ToString("0.000")
                      + " m; spool when the limit was first reached " + spoolAtLimit.ToString("0.000") + ", 8 s later " + s.Winch.SpoolLength.ToString("0.000")
                      + " (path " + link.PathLength.ToString("0.000") + "): " + eaten.ToString("0.000") + " m wound in while the load was stuck; state "
                      + s.Winch.State + " stalled=" + s.Winch.IsStalled + " drumSpeed=" + s.Winch.DrumSpeed.ToString("0.000") + " m/s\n" + trace);
            Assert.Greater(spoolAtLimit, 0f, "the line reached the rated pull against the stump");
            Assert.Less(eaten, 0.06f, "rope wound in after the tension reached the rated pull while the load did not move");
            Assert.AreEqual(link.PathLength - stretchAtLimit, s.Winch.SpoolLength, 0.02f, "the spool stops where the rated pull is reached (a load at rest: the spring alone carries it)");
            Assert.Greater(s.Winch.Tension, 0.9f * s.Winch.MaxTension, "the line still holds the rated pull");
            Assert.IsTrue(s.Winch.IsStalled, "the winch reports the stall");
            Assert.AreEqual(0f, s.Winch.DrumSpeed, 0.001f, "the drum is not turning");
            Assert.AreEqual(WinchState.Overload, s.Winch.State, "held at the rated pull without turning: the overload warning is up");
        }

        /// <summary>
        /// Overload has to be predictable (task T03): a drum that is asked to pull at the rated pull and
        /// cannot turn first warns, then, only if E stays held for several more seconds, lets go of the
        /// line. Letting go of E inside the countdown keeps the line. After a cut-out the same two clicks
        /// rig a line again and the winch pulls to its rating as before.
        /// </summary>
        [UnityTest]
        public IEnumerator Winch_OverloadWarnsBeforeTheCutOut_AndLettingGoInTimeKeepsTheLine()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Site s = MakeSite(true, false);
            yield return null;
            yield return null;
            Run(s, 2f);
            Assert.IsNotNull(s.Build.CreateLink(new List<CableNode> { s.Winch.Node, s.Stump }), "line from the winch to the stump");
            int cutouts = 0;
            s.Winch.OverloadReleased += w => cutouts++;
            var states = new List<string>();
            WinchState last = s.Winch.State;
            Action<float> track = t =>
            {
                if (s.Winch.State != last)
                {
                    last = s.Winch.State;
                    states.Add(t.ToString("0.00") + "s " + last);
                }
            };
            float stalledAt = -1f, warnedAt = -1f;
            s.Winch.ReelIn = true;
            Run(s, 2f, t =>
            {
                track(t);
                if (stalledAt < 0f && s.Winch.IsStalled)
                {
                    stalledAt = t;
                }
                if (warnedAt < 0f && s.Winch.IsOverloaded)
                {
                    warnedAt = t;
                }
                LogTension("overload_key_held_2s", t, s.Winch);
            });
            Assert.IsTrue(s.Winch.HasRope, "no cut-out while the player is still inside the countdown");
            Assert.AreEqual(WinchState.Overload, s.Winch.State, "the overload warning is up");
            Assert.Greater(s.Winch.ReleaseCountdown, 1.5f, "with time left to let go of E");
            Assert.Greater(warnedAt - stalledAt, 0.2f, "the overload warning follows the stall");
            Assert.Less(warnedAt - stalledAt, 0.6f, "and follows it promptly");

            // let go of E inside the countdown: the warning clears and the line stays
            s.Winch.ReelIn = false;
            Run(s, 1.5f, t =>
            {
                track(t);
                LogTension("overload_key_released", t, s.Winch);
            });
            Assert.IsTrue(s.Winch.HasRope, "letting go in time keeps the line");
            Assert.IsFalse(s.Winch.IsOverloaded, "the warning clears");
            Assert.AreEqual(WinchState.Attached, s.Winch.State);
            Assert.AreEqual(0, cutouts, "no cut-out");

            // E held and the warning ignored: the winch lets go
            float secondStall = -1f, secondWarn = -1f, releasedAt = -1f;
            s.Winch.ReelIn = true;
            Run(s, 6f, t =>
            {
                track(t);
                if (secondStall < 0f && s.Winch.IsStalled)
                {
                    secondStall = t;
                }
                if (secondWarn < 0f && s.Winch.IsOverloaded)
                {
                    secondWarn = t;
                }
                if (releasedAt < 0f && !s.Winch.HasRope)
                {
                    releasedAt = t;
                }
                LogTension("overload_key_held_to_cutout", t, s.Winch);
            });
            Debug.Log("[Test] overload: first stall at " + stalledAt.ToString("0.00") + " s, warning at " + warnedAt.ToString("0.00") + " s; E released, then held again: stall at "
                      + secondStall.ToString("0.00") + " s, warning at " + secondWarn.ToString("0.00") + " s, line released at " + releasedAt.ToString("0.00") + " s ("
                      + (releasedAt - secondWarn).ToString("0.00") + " s after the warning); states: " + string.Join(", ", states.ToArray()));
            Assert.AreEqual(1, cutouts, "one cut-out");
            Assert.AreEqual(1, s.Winch.OverloadReleases, "counted by the winch");
            Assert.IsFalse(s.Winch.HasRope, "the winch let go of the line");
            Assert.AreEqual(WinchState.Detached, s.Winch.State);
            Assert.AreEqual(0, s.Build.Links.Count, "the build system dropped its record of the line");
            Assert.Greater(releasedAt - secondWarn, 3f, "the warning comes seconds before the line is released");
            Assert.Greater(releasedAt - secondStall, s.Winch.OverloadReleaseSeconds - 0.1f, "not before the release time has elapsed");
            int retracting = states.FindIndex(x => x.EndsWith("Retracting"));
            int overload = states.FindIndex(x => x.EndsWith("Overload"));
            int attached = states.FindIndex(x => x.EndsWith("Attached"));
            int detached = states.FindIndex(x => x.EndsWith("Detached"));
            Assert.GreaterOrEqual(retracting, 0, "the winch started winding");
            Assert.Greater(overload, retracting, "Retracting -> Overload when the drum stalled");
            Assert.Greater(attached, overload, "Overload -> Attached when E was let go in time");
            Assert.Greater(detached, attached, "Overload -> Detached when E was held past the release time");

            // the same two clicks rig a new line, and it pulls to the rating again
            CableLink again = s.Build.CreateLink(new List<CableNode> { s.Winch.Node, s.Stump });
            Assert.IsNotNull(again, "a new line can be rigged after the cut-out");
            Assert.AreEqual(1, s.Build.Links.Count, "the build system lists the new line");
            Assert.AreEqual(WinchState.Attached, s.Winch.State);
            s.Winch.ReelIn = true;
            float peak = 0f;
            Run(s, 2f, t =>
            {
                peak = Mathf.Max(peak, s.Winch.Tension);
                LogTension("overload_rerigged", t, s.Winch);
            });
            Assert.Greater(peak, 0.9f * s.Winch.MaxTension, "the new line pulls up to the rated pull");
            Assert.IsTrue(s.Winch.HasRope, "and is still on");
        }

        /// <summary>
        /// A slack line pulls nothing: with several metres paid out neither vehicle moves and the
        /// tension stays zero, however long the line hangs. Only when the path has grown to the spool
        /// length does the line pull, and from then on the car's travel is the rope the truck has
        /// taken up: the displacement comes from the constraint, not from a scripted move.
        /// </summary>
        [UnityTest]
        public IEnumerator Winch_SlackLinePullsNothingUntilTaut()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Site s = MakeSite(false, true);
            yield return null;
            yield return null;
            Run(s, 2f);
            CableLink link = s.Build.CreateLink(new List<CableNode> { s.Winch.Node, s.Build.FindNode("car:front") });
            Assert.IsNotNull(link, "line from the winch to the car's front hook");
            s.Winch.ReelOut = true;
            Run(s, 2.5f);
            s.Winch.ReelOut = false;
            float slack = link.Slack;
            Vector3 carStart = s.Car.Body.position, truckStart = s.Truck.Body.position;
            float peak = 0f;
            Run(s, 3f, t =>
            {
                peak = Mathf.Max(peak, s.Winch.Tension);
                LogTension("slack_idle", t, s.Winch);
            });
            Debug.Log("[Test] slack line: " + slack.ToString("0.00") + " m paid out; 3 s idle: tension peak " + peak.ToString("0") + " N, car moved "
                      + Vector3.Distance(carStart, s.Car.Body.position).ToString("0.000") + " m, truck moved " + Vector3.Distance(truckStart, s.Truck.Body.position).ToString("0.000") + " m");
            Assert.Greater(slack, 2.5f, "the line hangs slack");
            Assert.Less(peak, 1f, "a slack line carries no tension");
            Assert.Less(Vector3.Distance(carStart, s.Car.Body.position), 0.02f, "the slack line does not move the car");
            Assert.Less(Vector3.Distance(truckStart, s.Truck.Body.position), 0.02f, "the slack line does not move the truck");
            Assert.AreEqual(Vector3.zero, link.ForceOn(s.Build.FindNode("car:front")), "no force is applied anywhere on a slack line");

            // the truck drives off: nothing until the rope is taut, then the car is towed
            s.Truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            float towStarted = -1f, mostAhead = 0f;
            float meanCar = 0f, meanTruck = 0f;
            int meanSteps = 0;
            Run(s, 6f, t =>
            {
                if (towStarted < 0f && s.Winch.Tension > 50f)
                {
                    towStarted = Vector3.Distance(truckStart, s.Truck.Body.position);
                }
                peak = Mathf.Max(peak, s.Winch.Tension);
                // the car surges and settles on the rope: the fastest it ever runs compared with the truck
                mostAhead = Mathf.Max(mostAhead, s.Car.Speed - s.Truck.Speed);
                if (t > 5f)
                {
                    meanCar += s.Car.Speed;
                    meanTruck += s.Truck.Speed;
                    meanSteps++;
                }
                LogTension("slack_tow", t, s.Winch);
            });
            float truckMoved = Vector3.Distance(truckStart, s.Truck.Body.position);
            float carMoved = Vector3.Distance(carStart, s.Car.Body.position);
            float expected = truckMoved - slack;
            Debug.Log("[Test] slack line tow: tension first rose with the truck " + towStarted.ToString("0.00") + " m from its start (" + slack.ToString("0.00")
                      + " m of slack); after 6 s: truck " + truckMoved.ToString("0.00") + " m, car " + carMoved.ToString("0.00") + " m (path minus slack: "
                      + expected.ToString("0.00") + " m), peak tension " + (peak / 1000f).ToString("0.0") + " kN; over the last second: car "
                      + (meanCar / Mathf.Max(1, meanSteps)).ToString("0.00") + " m/s, truck " + (meanTruck / Mathf.Max(1, meanSteps)).ToString("0.00")
                      + " m/s; the car ran at most " + mostAhead.ToString("0.00") + " m/s faster than the truck");
            Assert.Greater(towStarted, slack - 0.3f, "the line stays slack until the truck has taken up the paid-out rope");
            Assert.Greater(carMoved, 5f, "then the car is towed");
            // the rope is stretched and the car is still surging when the window closes: 3 % of the way (measured
            // 2.5-2.8 % on 21-24 m, before and after the drive got its torque curve)
            Assert.AreEqual(expected, carMoved, Mathf.Max(0.6f, 0.03f * expected), "the car travelled as far as the rope was shortened");
            // the snatch when the slack is taken up at about 7 m/s lets the car overshoot by 3.2-3.5 m/s (peak 12 kN);
            // a car that was thrown ahead would run far faster than that
            Assert.Less(mostAhead, 4.5f, "the car only surges on the rope (its travel matches the rope above): it is never thrown ahead of the truck");
        }

        // ------------------------------------------------------------------ the level

        /// <summary>
        /// Twenty times over: rig a line through the build system, pull, and get rid of it the four ways
        /// the game has (gear cleared, retry with the line kept, line removed with the delete tool,
        /// overload cut-out). After every round no line object, renderer, body or joint may be left over,
        /// the build system's records must be clean, nothing may pull while nobody touches the controls,
        /// and the next round must work as the first.
        /// </summary>
        [UnityTest]
        public IEnumerator Winch_TwentyConnectDisconnectResetCyclesLeaveNothingBehind()
        {
            yield return Boot();
            SolutionData direct = _game.Level.solutions[0], pulley = _game.Level.solutions[1];
            yield return null;
            int lines0 = Count<LineRenderer>(), bodies0 = Count<Rigidbody>(), joints0 = Count<Joint>(), winches0 = Count<WinchSystem>();
            string[] how = { "gear cleared", "retry with the line kept", "line removed with the delete tool", "overload cut-out" };
            var trace = new StringBuilder();
            for (int cycle = 0; cycle < 20; cycle++)
            {
                int kind = cycle % 4;
                _game.ResetMission();
                if (kind == 3)
                {
                    Assert.IsNotNull(_game.Build.CreateLink(new List<CableNode> { _game.Build.FindNode("winch"), _game.Build.FindNode("target:rear") }),
                        "cycle " + cycle + ": lazy line rigged");
                }
                else
                {
                    Assert.IsTrue(_game.ApplySolution(kind == 1 ? pulley : direct), "cycle " + cycle + ": solution applied");
                }
                yield return null;
                Assert.AreEqual(1, Count<CableLink>(), "cycle " + cycle + ": exactly one line object");
                Assert.AreEqual(1, _game.Build.Links.Count, "cycle " + cycle + ": the build system lists one line");
                Assert.AreSame(_game.Winch.Link, _game.Build.Links[0], "cycle " + cycle + ": it is the winch's line");
                Assert.AreEqual(WinchState.Attached, _game.Winch.State, "cycle " + cycle + ": a freshly rigged line waits");
                Assert.IsFalse(_game.Winch.IsStalled);

                Sim(direct.settleSeconds, null);
                // the cut-out rounds pull until the winch lets go: the lazy line drags the car 17 m over the scree first
                float moved = PullUntilMoved(kind == 3 ? 1000f : 1f, 45f, kind == 3 ? (ReelPolicy)(t => !_game.Mission.TargetInZone) : null);
                if (kind == 3)
                {
                    Assert.IsFalse(_game.Winch.HasRope, "cycle " + cycle + ": the winch let go of the jammed line (car " + moved.ToString("0.00") + " m from its start)");
                }
                else
                {
                    Assert.GreaterOrEqual(moved, 0.99f, "cycle " + cycle + ": the car was pulled");
                    Assert.IsTrue(_game.Winch.HasRope, "cycle " + cycle + ": and the line is still on");
                    if (kind == 0)
                    {
                        _game.Build.ClearAll();
                    }
                    else if (kind == 2)
                    {
                        _game.Build.RemoveLink(_game.Winch.Link, false);
                    }
                }

                _game.ResetMission();
                if (kind == 1)
                {
                    Assert.IsTrue(_game.Winch.HasRope, "cycle " + cycle + ": the retry keeps the line");
                    Assert.AreEqual("", _game.RetryNotice, "cycle " + cycle + ": and has nothing to complain about");
                    Assert.AreEqual(WinchState.Attached, _game.Winch.State);
                }
                else
                {
                    Assert.IsFalse(_game.Winch.HasRope, "cycle " + cycle + ": no line after " + how[kind] + " and a retry");
                }
                yield return null;
                if (kind == 1)
                {
                    _game.Build.RemoveLink(_game.Winch.Link, false);
                    yield return null;
                }
                Assert.AreEqual(0, Count<CableLink>(), "cycle " + cycle + ": no line object left after " + how[kind]);
                Assert.AreEqual(0, _game.Build.Links.Count, "cycle " + cycle + ": the build system lists no line");
                Assert.AreEqual(lines0, Count<LineRenderer>(), "cycle " + cycle + ": no line renderer left");
                Assert.AreEqual(bodies0, Count<Rigidbody>(), "cycle " + cycle + ": no body left");
                Assert.AreEqual(joints0, Count<Joint>(), "cycle " + cycle + ": no joint left");
                Assert.AreEqual(winches0, Count<WinchSystem>(), "cycle " + cycle + ": one winch, as before");
                foreach (CableNode n in _game.Build.Nodes)
                {
                    Assert.IsNotNull(n, "cycle " + cycle + ": every registered connection point still exists");
                }
                Assert.AreEqual(WinchState.Detached, _game.Winch.State, "cycle " + cycle + ": the winch is idle");
                Assert.IsFalse(_game.Winch.IsStalled);
                Assert.AreEqual(0f, _game.Winch.Tension, "cycle " + cycle + ": no tension without a line");

                // nothing pulls while nobody touches the controls (the first second is the set-down settling)
                Sim(1.0f, null);
                Vector3 car0 = _game.Target.Body.position, truck0 = _game.Truck.Body.position;
                float peak = 0f;
                for (int i = 0; i < 75; i++)
                {
                    StepWorld(false);
                    peak = Mathf.Max(peak, _game.Winch.Tension);
                }
                float carDrift = Vector3.Distance(car0, _game.Target.Body.position), truckDrift = Vector3.Distance(truck0, _game.Truck.Body.position);
                trace.Append("    cycle ").Append(cycle).Append(" (").Append(how[kind]).Append("): car pulled ").Append(moved.ToString("0.00")).Append(" m, after the reset: car drift ")
                    .Append(carDrift.ToString("0.000")).Append(" m, truck drift ").Append(truckDrift.ToString("0.000")).Append(" m, peak tension ").Append(peak.ToString("0")).Append(" N\n");
                Assert.Less(carDrift, 0.03f, "cycle " + cycle + ": the car waits on its start pose");
                Assert.Less(truckDrift, 0.03f, "cycle " + cycle + ": the truck waits on its spawn");
                Assert.Less(peak, 1f, "cycle " + cycle + ": nothing is under tension");
                Assert.AreEqual(MissionState.Running, _game.Mission.State, "cycle " + cycle + ": the mission is running");
            }
            Debug.Log("[Test] twenty cycles done (baseline: " + lines0 + " line renderers, " + bodies0 + " bodies, " + joints0 + " joints, " + winches0 + " winches)\n" + trace);

            // and the winch is not worn out: the twenty-first rig pulls as the first did
            _game.ResetMission();
            Assert.IsTrue(_game.ApplySolution(direct), "a new line can be rigged after twenty cycles");
            Sim(direct.settleSeconds, null);
            Assert.Greater(PullUntilMoved(1f, 15f, null), 0.99f, "and it pulls the car");
        }

        /// <summary>
        /// Task T03: focus loss and pause must release what is held. A window that loses focus never
        /// delivers the key-up events; without a release the winch would go on pulling by itself once
        /// the player comes back and unpauses.
        /// </summary>
        [UnityTest]
        public IEnumerator Winch_FocusLossAndPauseReleaseHeldInputs()
        {
            yield return Boot();
            Sim(1f, null);
            Assert.IsTrue(_game.ApplySolution(_game.Level.solutions[0]), "line rigged");
            Sim(_game.Level.solutions[0].settleSeconds, null);

            // the player holds the on-screen winch button and the brake when the window loses focus
            _game.InputRig.SetVirtual(InputRouter.VButton.WinchIn, true);
            _game.InputRig.SetVirtual(InputRouter.VButton.Brake, true);
            yield return null;
            yield return null;
            Assert.IsTrue(_game.Winch.ReelIn, "winching before the focus loss");
            Assert.AreEqual(1f, _game.InputRig.Brake, "braking before the focus loss");
            _game.SendMessage("OnApplicationFocus", false, SendMessageOptions.RequireReceiver);
            yield return null;
            Assert.IsTrue(_game.Paused, "the game pauses when the window loses focus");
            Assert.IsFalse(_game.Winch.ReelIn, "the winch is not reeling while paused");
            Assert.IsFalse(_game.InputRig.WinchIn, "the held winch button was released");
            Assert.IsFalse(_game.InputRig.VirtualHeld(InputRouter.VButton.Brake), "the held brake was released");
            Assert.AreEqual(0f, _game.InputRig.Brake);

            // the player comes back and unpauses: nothing is stuck
            _game.SetPaused(false);
            yield return null;
            yield return null;
            Assert.IsFalse(_game.Paused);
            Assert.IsFalse(_game.Winch.ReelIn, "the winch does not resume by itself after the pause");
            Assert.IsFalse(_game.InputRig.WinchIn);
            Assert.IsTrue(_game.Winch.HasRope, "the line survived the pause");
            Assert.AreEqual(WinchState.Attached, _game.Winch.State);
            float peak = 0f;
            for (int i = 0; i < 100; i++)
            {
                StepWorld(false);
                peak = Mathf.Max(peak, _game.Winch.Tension);
            }
            Assert.Less(peak, 1f, "the line does not pull after the pause until the player asks for it");

            // pausing by hand releases too
            _game.InputRig.SetVirtual(InputRouter.VButton.WinchIn, true);
            yield return null;
            yield return null;
            Assert.IsTrue(_game.Winch.ReelIn, "winching again");
            _game.SetPaused(true);
            yield return null;
            Assert.IsFalse(_game.InputRig.WinchIn, "pausing by hand releases the held button");
            Assert.IsFalse(_game.Winch.ReelIn);
            _game.SetPaused(false);
            yield return null;
            yield return null;
            Assert.IsFalse(_game.Winch.ReelIn, "and it stays released after the pause");

            // pressing the button again reels again: the input path is intact
            _game.InputRig.SetVirtual(InputRouter.VButton.WinchIn, true);
            yield return null;
            yield return null;
            Assert.IsTrue(_game.Winch.ReelIn, "a new press reels again");
            Assert.Greater(PullUntilMoved(0.5f, 15f, null), 0.49f, "and the car moves");
        }
    }
}
