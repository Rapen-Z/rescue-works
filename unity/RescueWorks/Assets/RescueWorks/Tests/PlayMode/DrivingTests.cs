using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RescueWorks.Tests
{
    /// <summary>
    /// Driving on a flat test site (task T02), alongside <see cref="VehicleTests"/>: the truck on a slope,
    /// through a sharp turn, and driven by the game's own input shaping at the frame rates players have.
    /// Each site is a flat box, so a failure here is in VehiclePhysics or InputRouter, not in the level.
    /// </summary>
    public class DrivingTests
    {
        private const float Dt = 0.02f;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            Application.targetFrameRate = -1;
            foreach (GameObject go in _spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }
            _spawned.Clear();
        }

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

        private VehiclePhysics SpawnTruck(Vector3 position, float yaw, string id, float pitch = 0f)
        {
            VehiclePhysics v = LevelBuilder.SpawnVehicle(new SpawnData("rw_recovery_truck_01", position, yaw, pitch),
                VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), null, id);
            _spawned.Add(v.gameObject);
            return v;
        }

        /// <summary>Advance the truck by `seconds`; `before` runs before each step with the step time.</summary>
        private void Run(VehiclePhysics truck, float seconds, Action<float> before = null)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                if (before != null)
                {
                    before(i * Dt);
                }
                truck.Step(Dt);
                Physics.Simulate(Dt);
            }
        }

        private static float Up(VehiclePhysics v)
        {
            return Vector3.Dot(v.Body.rotation * Vector3.up, Vector3.up);
        }

        private static float Heading(VehiclePhysics v)
        {
            Vector3 f = v.Body.rotation * Vector3.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        private static string Pose(VehiclePhysics v)
        {
            Vector3 p = v.Body.position;
            return "(" + p.x.ToString("0.00") + ", " + p.y.ToString("0.00") + ", " + p.z.ToString("0.00") + ") heading=" + Heading(v).ToString("0") + " up=" + Up(v).ToString("0.00");
        }

        /// <summary>
        /// A slope the truck may park on: 15 degrees, facing downhill. Parked with nobody touching the
        /// controls it stays where it is (the wheels are held, it does not creep), it starts uphill in
        /// reverse from standstill, and after stopping on the slope again it does not roll back.
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_HoldsOnASlopeAndStartsOnIt()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(0f, -0.5f, 40f), new Vector3(120f, 1f, 200f), Quaternion.identity);
            const float slope = 15f * Mathf.Deg2Rad;
            // a 15 degree ramp 30 m long: the top surface rises toward -Z
            Vector3 centre = new Vector3(0f, 0.4f, 40f);
            Box("Slope", centre, new Vector3(14f, 1f, 30f), Quaternion.Euler(15f, 0f, 0f));
            // on the surface 8 m uphill of the centre, facing downhill (+Z)
            Vector3 start = centre + new Vector3(0f, 0.5f * Mathf.Cos(slope) + 8f * Mathf.Sin(slope) + 0.05f, 0.5f * Mathf.Sin(slope) - 8f * Mathf.Cos(slope));
            VehiclePhysics truck = SpawnTruck(start, 0f, "truck", 15f);
            yield return null;
            yield return null;

            Run(truck, 2f);
            Vector3 parked = truck.Body.position;
            Run(truck, 5f);
            float creep = Vector3.Distance(parked, truck.Body.position);
            Debug.Log("[Test] slope 15 deg: parked 5 s -> moved " + creep.ToString("0.000") + " m, pitch " + truck.Body.rotation.eulerAngles.x.ToString("0.0") + ", wheels: " + Wheels(truck));
            Assert.Less(creep, 0.05f, "the parked truck does not slide on a 15 degree slope");

            // hill start in reverse: the truck faces downhill, so reverse is uphill
            truck.Command = new DriveCommand { throttle = -1f, steer = 0f, brake = 0f };
            var trace = new StringBuilder();
            Run(truck, 4f, t =>
            {
                if (t % 1f < Dt * 0.5f)
                {
                    trace.Append("    t=").Append(t.ToString("0")).Append(" dz=").Append((truck.Body.position.z - parked.z).ToString("0.00")).Append(" dy=")
                        .Append((truck.Body.position.y - parked.y).ToString("0.00")).Append(" v=").Append(truck.Speed.ToString("0.00")).Append(' ').Append(Wheels(truck)).Append('\n');
                }
            });
            float climbed = truck.Body.position.y - parked.y;
            float uphill = Vector3.Distance(parked, truck.Body.position);
            Debug.Log("[Test] slope: reverse uphill from standstill: " + uphill.ToString("0.00") + " m in 4 s (" + climbed.ToString("0.00") + " m of height), speed "
                      + truck.Speed.ToString("0.00") + " m/s\n" + trace);
            Assert.Greater(uphill, 2.5f, "the truck starts uphill in reverse");
            Assert.Greater(climbed, 0.5f, "and really gains height");

            // stopped on the slope, facing downhill: it holds with the engine off
            truck.Command = DriveCommand.None;
            Run(truck, 1.5f);
            Vector3 stopped = truck.Body.position;
            Run(truck, 3f);
            float rollBack = Vector3.Distance(stopped, truck.Body.position);
            Debug.Log("[Test] slope: stopped, controls released: rolled " + rollBack.ToString("0.000") + " m in 3 s, speed " + truck.Speed.ToString("0.000") + " m/s");
            Assert.Less(truck.Speed, 0.1f, "the truck has stopped");
            Assert.Less(rollBack, 0.05f, "and does not roll back");

            // turned round: facing uphill, parked the other way round it holds too, and it starts forward
            truck.SetPose(start, Quaternion.Euler(-15f, 180f, 0f));
            Run(truck, 2f);
            Vector3 parkedUphill = truck.Body.position;
            Run(truck, 3f);
            float creepUphill = Vector3.Distance(parkedUphill, truck.Body.position);
            float facing = Vector3.Dot(truck.Body.rotation * Vector3.forward, Vector3.up);
            Assert.Greater(facing, 0.2f, "the truck faces uphill (forward points up the slope)");
            Assert.Less(creepUphill, 0.05f, "the parked truck does not slide facing uphill either");
            truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            Run(truck, 4f);
            float climbedForward = truck.Body.position.y - parkedUphill.y;
            float uphillForward = Vector3.Distance(parkedUphill, truck.Body.position);
            Debug.Log("[Test] slope: forward uphill from standstill: " + uphillForward.ToString("0.00") + " m in 4 s (" + climbedForward.ToString("0.00") + " m of height), speed "
                      + truck.Speed.ToString("0.00") + " m/s; climbable grade forward " + (VehiclePhysics.ClimbableGrade(truck.tuning, false) * 100f).ToString("0")
                      + " %, reverse " + (VehiclePhysics.ClimbableGrade(truck.tuning, true) * 100f).ToString("0") + " % (tan 15 deg = " + (Mathf.Tan(15f * Mathf.Deg2Rad) * 100f).ToString("0") + " %)");
            Assert.Greater(uphillForward, 4f, "the truck starts uphill in forward");
            Assert.Greater(climbedForward, 1f, "and gains height");
            truck.Command = DriveCommand.None;
        }

        /// <summary>
        /// The everyday drive on the flat, measured: away from standstill, over the first ten metres,
        /// braking to a stop from about 20 km/h, standing still afterwards, and reversing.
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_StartsBrakesAndReversesOnTheFlat()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(60f, -0.5f, 60f), new Vector3(300f, 1f, 300f), Quaternion.identity);
            VehiclePhysics truck = SpawnTruck(new Vector3(0f, 0.3f, 0f), 0f, "truck");
            yield return null;
            yield return null;
            Run(truck, 2f);
            Vector3 start = truck.Body.position;
            float timeTo10 = -1f, speed2 = 0f, after2 = -1f;
            truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            Run(truck, 12f, t =>
            {
                if (after2 < 0f && t >= 2f - Dt * 0.5f)
                {
                    after2 = Vector3.Distance(start, truck.Body.position);
                    speed2 = truck.Speed;
                }
                if (timeTo10 < 0f && Vector3.Distance(start, truck.Body.position) >= 10f)
                {
                    timeTo10 = t;
                }
            });
            float top = truck.Speed;
            // coast down to about 20 km/h
            truck.Command = DriveCommand.None;
            for (int i = 0; i < 600 && truck.Speed > 5.6f; i++)
            {
                Run(truck, Dt);
            }
            float brakeFrom = truck.Speed;
            Vector3 brakeStart = truck.Body.position;
            truck.Command = new DriveCommand { throttle = 0f, steer = 0f, brake = 1f };
            float brakeTime = 0f;
            while (truck.Speed > 0.15f && brakeTime < 6f)
            {
                Run(truck, Dt);
                brakeTime += Dt;
            }
            float brakeDistance = Vector3.Distance(brakeStart, truck.Body.position);
            truck.Command = DriveCommand.None;
            Vector3 stopped = truck.Body.position;
            Run(truck, 2f);
            float creep = Vector3.Distance(stopped, truck.Body.position);
            truck.Command = new DriveCommand { throttle = -1f, steer = 0f, brake = 0f };
            Run(truck, 2f);
            float reversed = Vector3.Distance(stopped, truck.Body.position);
            Debug.Log("[Test] flat road: full throttle from standstill " + after2.ToString("0.00") + " m in 2 s at " + speed2.ToString("0.00") + " m/s, 10 m in "
                      + (timeTo10 < 0f ? -1f : timeTo10).ToString("0.00") + " s, top speed " + top.ToString("0.00") + " m/s (" + (top * 3.6f).ToString("0") + " km/h); braked from "
                      + (brakeFrom * 3.6f).ToString("0.0") + " km/h to a stop in " + brakeDistance.ToString("0.00") + " m (" + brakeTime.ToString("0.00") + " s); crept " + creep.ToString("0.000")
                      + " m in 2 s while standing; reversed " + reversed.ToString("0.00") + " m in 2 s; " + Pose(truck));
            Assert.That(after2, Is.InRange(3.5f, 8f), "a 2.9 t truck reaches walking-jogging pace within two seconds, not more");
            Assert.Less(timeTo10, 5f, "ten metres from standstill");
            Assert.Greater(top, 8f, "and it reaches its cruising speed on a straight");
            Assert.Less(brakeDistance, 4f, "stops from 20 km/h within a car's length or two");
            Assert.Less(creep, 0.05f, "stays put without the brake pedal");
            Assert.Greater(reversed, 3f, "reverses with purpose");
        }

        /// <summary>
        /// Sharp turns: at parking speed the truck goes round a tight circle on its wheels; with full
        /// throttle and full lock at speed it may slide and lean, but it keeps its wheels on the ground
        /// and its speed within the truck's limit.
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_SharpTurnsStayOnTheirWheels()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(60f, -0.5f, 60f), new Vector3(300f, 1f, 300f), Quaternion.identity);
            VehiclePhysics truck = SpawnTruck(new Vector3(0f, 0.3f, 0f), 0f, "truck");
            yield return null;
            yield return null;
            Run(truck, 2f);

            // parking speed, full lock to the right
            float minUp = 1f;
            float startHeading = Heading(truck);
            Vector3 start = truck.Body.position;
            var arc = new StringBuilder();
            float turned = 0f, prevHeading = startHeading, arcLen = 0f;
            Vector3 prevPos = truck.Body.position;
            truck.Command = new DriveCommand { throttle = 0.35f, steer = 1f, brake = 0f };
            Run(truck, 10f, t =>
            {
                minUp = Mathf.Min(minUp, Up(truck));
                // summed step by step: the heading itself wraps at +-180 degrees
                turned += Mathf.DeltaAngle(prevHeading, Heading(truck));
                prevHeading = Heading(truck);
                arcLen += Vector3.Distance(prevPos, truck.Body.position);
                prevPos = truck.Body.position;
                if (t % 1f < Dt * 0.5f)
                {
                    arc.Append("    t=").Append(t.ToString("0")).Append(" speed=").Append(truck.Speed.ToString("0.00")).Append(" heading=").Append(Heading(truck).ToString("0"))
                        .Append(" steer=").Append(truck.SteerAngleDeg.ToString("0.0")).Append(" up=").Append(Up(truck).ToString("0.000")).Append('\n');
                }
            });
            float path = Vector3.Distance(start, truck.Body.position);
            float radius = arcLen / (Mathf.Abs(turned) * Mathf.Deg2Rad);
            Debug.Log("[Test] tight turn at parking speed: " + turned.ToString("0") + " degrees over " + arcLen.ToString("0.00") + " m of arc (radius " + radius.ToString("0.0")
                      + " m; chord " + path.ToString("0.00") + " m), steer angle " + truck.SteerAngleDeg.ToString("0.0") + " degrees, speed " + truck.Speed.ToString("0.00") + " m/s, lowest up=" + minUp.ToString("0.000") + "\n" + arc);
            Assert.Greater(turned, 140f, "full lock at parking speed keeps turning the truck");
            Assert.Less(radius, 9f, "in a tight circle");
            Assert.Greater(minUp, 0.97f, "level on its wheels");

            // the other way, at speed: accelerate straight, then full lock and full throttle
            truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            Run(truck, 3.5f);
            float entry = truck.Speed;
            startHeading = Heading(truck);
            arc.Length = 0;
            minUp = 1f;
            float top = 0f, turnedFast = 0f;
            prevHeading = startHeading;
            truck.Command = new DriveCommand { throttle = 1f, steer = -1f, brake = 0f };
            Run(truck, 2.5f, t =>
            {
                minUp = Mathf.Min(minUp, Up(truck));
                top = Mathf.Max(top, truck.Speed);
                turnedFast += Mathf.DeltaAngle(prevHeading, Heading(truck));
                prevHeading = Heading(truck);
                if (t % 0.5f < Dt * 0.5f)
                {
                    arc.Append("    t=").Append(t.ToString("0.0")).Append(" speed=").Append(truck.Speed.ToString("0.00")).Append(" heading=").Append(Heading(truck).ToString("0"))
                        .Append(" steer=").Append(truck.SteerAngleDeg.ToString("0.0")).Append(" up=").Append(Up(truck).ToString("0.000")).Append(' ').Append(Pose(truck)).Append('\n');
                }
            });
            Debug.Log("[Test] full lock at speed: entered at " + entry.ToString("0.00") + " m/s, turned " + turnedFast.ToString("0") + " degrees in 2.5 s, top speed " + top.ToString("0.00")
                      + " m/s, lowest up=" + minUp.ToString("0.000") + ", final " + Pose(truck) + "\n" + arc);
            Assert.Greater(minUp, 0.85f, "a hard turn at speed does not roll the truck over");
            Assert.LessOrEqual(top, 15.5f, "and nothing makes it faster than the truck's limit");
            Assert.IsFalse(float.IsNaN(truck.Body.position.x) || float.IsInfinity(truck.Body.position.sqrMagnitude), "finite");

            // and it brakes to a standstill from whatever it is doing
            truck.Command = new DriveCommand { throttle = 0f, steer = 0f, brake = 1f };
            Run(truck, 4f);
            Assert.Less(truck.Speed, 0.3f, "full brake stops the truck after the turn");
        }

        /// <summary>
        /// Regression, found by the rollover test: after a teleport the anti-roll bar used to work with the
        /// ground contacts of the pose before it. Teleported from the road into mid-air lying on its side,
        /// the truck came out of its first step spinning at 10.5 rad/s about its roll axis.
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_TeleportDoesNotKickTheBody()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(60f, -0.5f, 60f), new Vector3(300f, 1f, 300f), Quaternion.identity);
            VehiclePhysics truck = SpawnTruck(new Vector3(0f, 0.3f, 0f), 0f, "truck");
            yield return null;
            yield return null;
            Run(truck, 2f);
            Assert.IsTrue(truck.Grounded, "the truck stands on its wheels before the teleport");
            Quaternion rolled = Quaternion.AngleAxis(100f, Vector3.forward) * truck.Body.rotation;
            truck.SetPose(truck.Body.position + Vector3.up * 3f, rolled);
            float top = 0f;
            // half a second of free fall: still clear of the road, so whatever turns it did not come from the ground
            Run(truck, 0.5f, t => top = Mathf.Max(top, truck.Body.angularVelocity.magnitude));
            float up = Up(truck);
            Debug.Log("[Test] teleport from the road into mid-air on its side: angular velocity at most " + top.ToString("0.00") + " rad/s, up=" + up.ToString("0.000")
                      + " (laid at -0.174), height " + truck.Body.position.y.ToString("0.00") + " m, " + Wheels(truck));
            Assert.Greater(truck.Body.position.y, 1.5f, "still in the air");
            Assert.Less(top, 0.5f, "nothing spins the body after a teleport");
            Assert.That(up, Is.InRange(-0.23f, -0.12f), "it hangs as it was put");
        }

        /// <summary>
        /// 60, 144 and 165 frames per second have to drive the same truck. The game shapes throttle and
        /// steer once per frame and steps the physics at a fixed 50 Hz, so this runs exactly that at the
        /// three frame rates on one scripted drive (throttle, a steering sine, a brake, reverse) and
        /// compares the truck at every physics step.
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_DrivesTheSameAt60And144And165FramesPerSecond()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(60f, -0.5f, 80f), new Vector3(300f, 1f, 300f), Quaternion.identity);
            var runs = new Dictionary<int, List<Vector3[]>>();
            foreach (int rate in new[] { 60, 144, 165 })
            {
                VehiclePhysics truck = SpawnTruck(new Vector3(0f, 0.3f, 0f), 0f, "truck" + rate);
                yield return null;
                yield return null;
                Run(truck, 1.5f);
                var track = new List<Vector3[]>();     // per physics step: position, velocity, throttle/steer/brake, heading/up/steer angle
                float throttle = 0f, steer = 0f, brake = 0f;
                float frame = 1f / rate;
                float accumulator = 0f, clock = 0f;      // clock: game time at the start of the current frame
                int steps = 0;
                const int totalSteps = 10 * 50;         // ten seconds of game time
                while (steps < totalSteps)
                {
                    // --- one frame of the player loop: the inputs are shaped once, from the frame's game time
                    float t = clock;
                    bool up = t > 0.5f && t < 8.0f && !(t > 6.0f && t < 7.0f);
                    bool down = t >= 8.0f;
                    bool left = t > 2f && t < 6f && Mathf.Sin(t * Mathf.PI) < -0.2f;
                    bool right = t > 2f && t < 6f && Mathf.Sin(t * Mathf.PI) > 0.2f;
                    InputRouter.ShapeDrive(frame, up, down, left, right, t > 6.0f && t < 7.0f, ref throttle, ref steer, ref brake);
                    accumulator += frame;
                    clock += frame;
                    // --- the fixed steps that fall into this frame, as in the engine's loop
                    while (accumulator >= Dt && steps < totalSteps)
                    {
                        truck.Command = new DriveCommand { throttle = throttle, steer = steer, brake = brake };
                        truck.Step(Dt);
                        Physics.Simulate(Dt);
                        steps++;
                        accumulator -= Dt;
                        track.Add(new[] { truck.Body.position, truck.Body.linearVelocity, new Vector3(throttle, steer, brake), new Vector3(Heading(truck), Up(truck), truck.SteerAngleDeg) });
                    }
                }
                runs[rate] = track;
            }
            var report = new StringBuilder();
            float worstSpeed = 0f, worstHeading = 0f, worstPosition = 0f;
            foreach (int rate in new[] { 144, 165 })
            {
                List<Vector3[]> a = runs[60], b = runs[rate];
                float speed = 0f, heading = 0f, position = 0f;
                for (int i = 0; i < a.Count; i++)
                {
                    speed = Mathf.Max(speed, Mathf.Abs(a[i][1].magnitude - b[i][1].magnitude));
                    heading = Mathf.Max(heading, Mathf.Abs(Mathf.DeltaAngle(a[i][3].x, b[i][3].x)));
                    position = Mathf.Max(position, Vector3.Distance(a[i][0], b[i][0]));
                }
                worstSpeed = Mathf.Max(worstSpeed, speed);
                worstHeading = Mathf.Max(worstHeading, heading);
                worstPosition = Mathf.Max(worstPosition, position);
                report.Append("    ").Append(rate).Append(" Hz against 60 Hz: speed differs by at most ").Append(speed.ToString("0.000"))
                    .Append(" m/s, heading by ").Append(heading.ToString("0.00")).Append(" degrees, position by ").Append(position.ToString("0.000")).Append(" m\n");
            }
            List<Vector3[]> reference = runs[60];
            float top = 0f, minUp = 1f;
            foreach (Vector3[] s in reference)
            {
                top = Mathf.Max(top, s[1].magnitude);
                minUp = Mathf.Min(minUp, s[3].y);
            }
            Debug.Log("[Test] scripted 10 s drive at three frame rates (" + reference.Count + " physics steps each), 60 Hz run: end " + reference[reference.Count - 1][0].ToString("0.00")
                      + ", top speed " + top.ToString("0.00") + " m/s, lowest up=" + minUp.ToString("0.000") + "\n" + report);
            Assert.AreEqual(runs[60].Count, runs[144].Count, "every run has the same number of physics steps");
            Assert.AreEqual(runs[60].Count, runs[165].Count);
            Assert.Greater(top, 5f, "the script really drives the truck");
            // Inputs are shaped once per frame, so a frame's worth of timing is the most the runs may differ
            // (measured 0.32-0.52 m/s at the top of a 9 m/s drive; run to run the runs land anywhere in that range)
            Assert.Less(worstSpeed, 0.75f, "speed agrees at every physics step");
            Assert.Less(worstHeading, 3f, "heading agrees at every physics step");
            Assert.Less(worstPosition, 0.75f, "position agrees at every physics step");
        }

        /// <summary>
        /// The same through the real player loop: the Editor is asked for 60, 144 and 165 frames per
        /// second and the truck is driven for four seconds at each. It has to stay within its limits at
        /// all three, cover about the same ground, and the measured frame rate has to be near the one
        /// asked for (otherwise this run would say nothing about that rate).
        /// </summary>
        [UnityTest]
        public IEnumerator Vehicle_Realtime_At60And144And165FramesPerSecond()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Box("Ground", new Vector3(60f, -0.5f, 80f), new Vector3(300f, 1f, 300f), Quaternion.identity);
            VehiclePhysics truck = SpawnTruck(new Vector3(0f, 0.3f, 0f), 0f, "truck");
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            int askedBefore = Application.targetFrameRate;
            int[] rates = { 60, 144, 165 };
            var measured = new float[3];
            var ground = new float[3];
            var topSpeed = new float[3];
            var report = new StringBuilder();
            for (int i = 0; i < rates.Length; i++)
            {
                Application.targetFrameRate = rates[i];
                truck.SetPose(new Vector3(0f, 0.3f, 0f), Quaternion.identity);
                yield return new WaitForSecondsRealtime(1.2f);
                int frames = 0;
                float time = 0f, worst = 0f, minUp = 1f;
                Vector3 start = truck.Body.position;
                truck.Command = new DriveCommand { throttle = 1f, steer = 0.25f, brake = 0f };
                while (time < 4f)
                {
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    if (dt < 0.0005f)
                    {
                        continue;
                    }
                    frames++;
                    time += dt;
                    worst = Mathf.Max(worst, dt);
                    minUp = Mathf.Min(minUp, Up(truck));
                    topSpeed[i] = Mathf.Max(topSpeed[i], truck.Speed);
                }
                truck.Command = DriveCommand.None;
                measured[i] = frames / time;
                ground[i] = Vector3.Distance(start, truck.Body.position);
                report.Append("    asked ").Append(rates[i]).Append(" fps: measured ").Append(measured[i].ToString("0.0")).Append(" fps (worst frame ")
                    .Append((worst * 1000f).ToString("0")).Append(" ms), ").Append(ground[i].ToString("0.00")).Append(" m in 4 s, top speed ").Append(topSpeed[i].ToString("0.00"))
                    .Append(" m/s, lowest up=").Append(minUp.ToString("0.000")).Append('\n');
                Assert.Greater(minUp, 0.9f, rates[i] + " fps: the truck stays on its wheels");
            }
            Application.targetFrameRate = askedBefore;
            Debug.Log("[Test] real player loop at three frame rates:\n" + report);
            for (int i = 0; i < rates.Length; i++)
            {
                Assert.LessOrEqual(topSpeed[i], 15.5f, rates[i] + " fps: within the truck's speed limit");
                Assert.That(Mathf.Abs(measured[i] / rates[i] - 1f), Is.LessThan(0.2f), rates[i] + " fps: the Editor ran at about the frame rate asked for (" + measured[i].ToString("0.0") + ")");
                Assert.That(Mathf.Abs(ground[i] / ground[0] - 1f), Is.LessThan(0.15f), rates[i] + " fps: the truck covered about the ground it covers at 60 fps (" + ground[i].ToString("0.00") + " m against " + ground[0].ToString("0.00") + " m)");
                Assert.That(Mathf.Abs(topSpeed[i] - topSpeed[0]), Is.LessThan(1.0f), rates[i] + " fps: and reached about the same speed");
            }
        }

        private static string Wheels(VehiclePhysics v)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < v.Wheels.Count; i++)
            {
                WheelHit hit;
                bool grounded = v.Wheels[i].collider.GetGroundHit(out hit);
                sb.Append(grounded ? (hit.force / 1000f).ToString("0.0") + "kN" : "air").Append('/').Append(v.Wheels[i].collider.rpm.ToString("0")).Append("rpm  ");
            }
            return sb.ToString();
        }
    }
}
