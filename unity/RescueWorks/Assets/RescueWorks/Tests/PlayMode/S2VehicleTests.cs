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
    /// The S2 machines on their own, on a flat box (task T06): the heavy 6x6 stands on six wheels at the
    /// model's axles and drives on all of them, the loader's boom and bucket move as real hinges and its
    /// bucket pushes what it touches, and both keep their modelled size. The last test boots the real
    /// level and checks the two parked machines stand in their lay-by, clear of the road and of props.
    /// Physics.Simulate advances everything; nothing here depends on frame rate.
    /// </summary>
    public class S2VehicleTests
    {
        private const float Dt = 0.02f;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private GameBootstrap _game;

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            if (_game != null)
            {
                _game.Shutdown();
                UnityEngine.Object.Destroy(_game.gameObject);
                _game = null;
            }
            foreach (GameObject go in _spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }
            _spawned.Clear();
            foreach (var link in UnityEngine.Object.FindObjectsByType<CableLink>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(link.gameObject);
            }
            foreach (var node in UnityEngine.Object.FindObjectsByType<CableNode>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(node.gameObject);
            }
        }

        private GameObject Box(string name, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            go.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            go.isStatic = true;
            _spawned.Add(go);
            return go;
        }

        private VehiclePhysics Spawn(string prefab, string tuning, Vector3 position, float yaw = 0f, string id = "v")
        {
            VehiclePhysics v = LevelBuilder.SpawnVehicle(new SpawnData(prefab, position, yaw) { tuning = tuning },
                LevelBuilder.RoleOf(tuning), VehiclePhysics.Tuning.ForName(tuning), null, id);
            _spawned.Add(v.gameObject);
            return v;
        }

        private void Run(VehiclePhysics[] vehicles, LoaderArm arm, float seconds, Action<int> eachStep = null)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                if (arm != null)
                {
                    arm.Step(Dt);
                }
                foreach (VehiclePhysics v in vehicles)
                {
                    v.Step(Dt);
                }
                Physics.Simulate(Dt);
                if (eachStep != null)
                {
                    eachStep(i);
                }
            }
        }

        private static void Site()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
        }

        private static string WheelLine(VehiclePhysics v)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < v.Wheels.Count; i++)
            {
                VehiclePhysics.WheelState w = v.Wheels[i];
                WheelHit hit;
                bool grounded = w.collider.GetGroundHit(out hit);
                sb.Append(w.wheelNode.name).Append(grounded ? (hit.force / 1000f).ToString("0.0") + "kN" : "air")
                  .Append('/').Append(w.collider.rpm.ToString("0")).Append("rpm")
                  .Append('/').Append(w.collider.steerAngle.ToString("0.0")).Append("deg ")
                  .Append("xy=(").Append(w.restLocalPosition.x.ToString("0.00")).Append(',').Append(w.restLocalPosition.z.ToString("0.00")).Append(") ");
            }
            return sb.ToString();
        }

        /// <summary>World-space bounds of every mesh under the vehicle that is not a wheel (wheel meshes hang off wheel_* nodes).</summary>
        private static Bounds BodyBounds(VehiclePhysics v)
        {
            Bounds b = default(Bounds);
            bool first = true;
            foreach (MeshFilter mf in v.GetComponentsInChildren<MeshFilter>(true))
            {
                bool isWheel = false;
                for (Transform t = mf.transform; t != null && t != v.transform; t = t.parent)
                {
                    if (t.name.StartsWith("wheel_", StringComparison.Ordinal))
                    {
                        isWheel = true;
                    }
                }
                if (isWheel)
                {
                    continue;
                }
                Bounds wb = mf.sharedMesh.bounds;
                Vector3 min = mf.transform.TransformPoint(wb.min), max = mf.transform.TransformPoint(wb.max);
                Vector3 c = (min + max) * 0.5f, s = max - min;
                // the mesh is axis-aligned with the vehicle here, so the transformed box is a box
                if (first)
                {
                    b = new Bounds(c, s);
                    first = false;
                }
                else
                {
                    b.Encapsulate(new Bounds(c, s));
                }
            }
            return b;
        }

        private static Bounds ColliderBounds(VehiclePhysics v)
        {
            Bounds b = default(Bounds);
            bool first = true;
            foreach (Collider c in v.GetComponentsInChildren<Collider>(true))
            {
                if (c is WheelCollider)
                {
                    continue;
                }
                Bounds cb = c.bounds;
                if (first)
                {
                    b = cb;
                    first = false;
                }
                else
                {
                    b.Encapsulate(cb);
                }
            }
            return b;
        }

        [UnityTest]
        public IEnumerator HeavyTruck_StandsOnSixWheelsAtTheModelsAxles()
        {
            Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f));
            VehiclePhysics v = Spawn("rw_heavy_recovery_6x6", "heavy", new Vector3(0f, 0.3f, 0f));
            yield return null;
            Run(new[] { v }, null, 1.5f);
            Debug.Log("[S2] heavy: " + WheelLine(v) + " body=" + BodyBounds(v).ToString("F2"));

            Assert.AreEqual(6, v.Wheels.Count, "six wheels");
            string[] names = { "wheel_FL", "wheel_FR", "wheel_ML", "wheel_MR", "wheel_RL", "wheel_RR" };
            float[] axleZ = { 2.3f, 2.3f, -0.9f, -0.9f, -2.1f, -2.1f };
            // the names are the file's; the import mirrors X (as for the S1 kit), so wheel_FL stands at +x
            float[] sideX = { 1.12f, -1.12f, 1.12f, -1.12f, 1.12f, -1.12f };
            float[] axleLoad = new float[3];
            for (int i = 0; i < 6; i++)
            {
                VehiclePhysics.WheelState w = v.Wheels[i];
                Assert.AreEqual(names[i], w.wheelNode.name, "wheel " + i);
                Assert.AreEqual(axleZ[i], w.restLocalPosition.z, 0.02f, names[i] + " sits on its axle");
                Assert.AreEqual(sideX[i], w.restLocalPosition.x, 0.02f, names[i] + " sits on its side of the axle");
                Assert.AreEqual(0.59f, w.collider.radius, 0.001f, names[i] + " radius");
                Assert.AreEqual(i < 2, w.steerable, names[i] + " steers only on the front axle");
                Assert.IsTrue(w.powered, names[i] + " is powered");
                WheelHit hit;
                Assert.IsTrue(w.collider.GetGroundHit(out hit), names[i] + " is on the ground");
                axleLoad[i / 2] += hit.force;
                // the modelled wheel centre is one radius above the ground: the chassis sits at its modelled height
                Assert.AreEqual(0.59f, w.wheelNode.position.y, 0.03f, names[i] + " centre height");
            }
            // WheelHit.force is the spring force alone and sums to about four fifths of the weight on the S1
            // truck as well (Vehicle_TruckDrivesBrakesAndReverses: 22.9 of 28.4 kN at rest); what matters is
            // the split. With the centre of mass 2.1 m behind the front axle and 1.1 / 2.3 m ahead of the
            // others, the front axle carries the most and the rear the least.
            float carried = axleLoad[0] + axleLoad[1] + axleLoad[2];
            float[] share = { axleLoad[0] / carried, axleLoad[1] / carried, axleLoad[2] / carried };
            Debug.Log("[S2] heavy axle shares front/middle/rear = " + share[0].ToString("0.00") + "/" + share[1].ToString("0.00") + "/" + share[2].ToString("0.00")
                      + " (spring force " + carried.ToString("0") + " N of " + (6500f * 9.81f).ToString("0") + " N)");
            Assert.GreaterOrEqual(carried, 0.75f * 6500f * 9.81f, "the wheels carry the machine (WheelHit.force reads low, as on the S1 truck)");
            Assert.AreEqual(0.44f, share[0], 0.06f, "front axle share");
            Assert.Greater(share[1], share[2], "the middle axle carries more than the rear one");
        }

        [UnityTest]
        public IEnumerator HeavyTruck_CollisionFollowsTheModel()
        {
            Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f));
            VehiclePhysics v = Spawn("rw_heavy_recovery_6x6", "heavy", new Vector3(0f, 0.3f, 0f));
            yield return null;
            Run(new[] { v }, null, 1f);
            Bounds body = BodyBounds(v);
            Bounds col = ColliderBounds(v);
            Vector3 localMin = v.transform.InverseTransformPoint(body.min), localMax = v.transform.InverseTransformPoint(body.max);
            Debug.Log("[S2] heavy body meshes " + body.size.ToString("F2") + " colliders " + col.size.ToString("F2") + " collider count "
                      + v.GetComponentsInChildren<Collider>(true).Length);

            // the pack manifest's bounds: 2.88 wide over the wheels (2.25 over the body), 2.82 tall from the
            // ground, 6.89 long; the body meshes start at 0.72 m, above the wheels' centres
            Assert.AreEqual(2.25f, body.size.x, 0.05f, "body width (m)");
            Assert.AreEqual(2.82f, localMax.y, 0.05f, "height over the ground (m)");
            Assert.AreEqual(0.72f, localMin.y, 0.05f, "the body meshes start above the wheels' centres (m)");
            Assert.AreEqual(6.89f, body.size.z, 0.1f, "length (m)");
            // the colliders cover the body meshes and do not stick out
            Assert.LessOrEqual(col.min.x, body.min.x + 0.02f);
            Assert.GreaterOrEqual(col.max.x, body.max.x - 0.02f);
            Assert.LessOrEqual(col.min.y, body.min.y + 0.02f);
            Assert.GreaterOrEqual(col.max.y, body.max.y - 0.02f);
            Assert.LessOrEqual(col.min.z, body.min.z + 0.02f);
            Assert.GreaterOrEqual(col.max.z, body.max.z - 0.02f);
            Assert.LessOrEqual(col.size.x, 2.4f, "the collision is no wider than the body");
            Assert.LessOrEqual(col.size.y, 2.9f, "the collision is no taller than the body");
            Assert.LessOrEqual(col.size.z, 7.0f, "the collision is no longer than the model");
        }

        [UnityTest]
        public IEnumerator HeavyTruck_DrivesOnAllSixWheels_AndSteersWithTheFrontPair()
        {
            Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f));
            VehiclePhysics v = Spawn("rw_heavy_recovery_6x6", "heavy", new Vector3(0f, 0.3f, 0f));
            yield return null;
            Run(new[] { v }, null, 1f);
            v.Command = new DriveCommand { throttle = 1f };
            Run(new[] { v }, null, 3f);
            // WheelCollider.rpm swings from step to step under power (the S1 truck's four wheels read
            // 103/66/105/105 one moment and 55/79/92/62 the next at a steady speed), so it is averaged over
            // the following second, wheel by wheel.
            var rpm = new float[6];
            int samples = 0;
            Run(new[] { v }, null, 1f, eachStep =>
            {
                samples++;
                for (int i = 0; i < 6; i++)
                {
                    rpm[i] += v.Wheels[i].collider.rpm;
                }
            });
            for (int i = 0; i < 6; i++)
            {
                rpm[i] /= samples;
            }
            Debug.Log("[S2] heavy after 4 s of full throttle: " + WheelLine(v) + " speed=" + v.Speed.ToString("F2") + " rpm averaged over " + samples + " steps: "
                      + string.Join(" ", Array.ConvertAll(rpm, r => r.ToString("0"))));
            Assert.GreaterOrEqual(v.ForwardSpeed, 4f, "3 s of full throttle bring 6.5 t to walking pace and beyond");
            float rollingRpm = v.ForwardSpeed / (2f * Mathf.PI * 0.59f) * 60f;
            for (int i = 0; i < 6; i++)
            {
                Assert.Greater(v.Wheels[i].collider.motorTorque, 0f, v.Wheels[i].wheelNode.name + " is driven");
                WheelHit hit;
                Assert.IsTrue(v.Wheels[i].collider.GetGroundHit(out hit), v.Wheels[i].wheelNode.name + " is on the ground under power");
                Assert.Greater(rpm[i], 0.4f * rollingRpm, v.Wheels[i].wheelNode.name + " rolls forward at about the machine's speed (" + rpm[i].ToString("0") + " vs " + rollingRpm.ToString("0") + " rpm)");
            }

            float yawBefore = v.transform.eulerAngles.y;
            v.Command = new DriveCommand { throttle = 0.6f, steer = 1f };
            Run(new[] { v }, null, 1.5f);
            Debug.Log("[S2] heavy steering right: " + WheelLine(v) + " yaw " + yawBefore.ToString("F1") + " -> " + v.transform.eulerAngles.y.ToString("F1"));
            for (int i = 0; i < 6; i++)
            {
                if (i < 2)
                {
                    Assert.Greater(v.Wheels[i].collider.steerAngle, 10f, v.Wheels[i].wheelNode.name + " steers");
                }
                else
                {
                    Assert.AreEqual(0f, v.Wheels[i].collider.steerAngle, 0.01f, v.Wheels[i].wheelNode.name + " does not steer");
                }
            }
            float turn = Mathf.DeltaAngle(yawBefore, v.transform.eulerAngles.y);
            // Unity yaw grows clockwise seen from above: +x is the right of +z
            Assert.Greater(turn, 10f, "steering right turns the machine to the right (yaw change " + turn.ToString("F1") + " deg)");

            v.Command = new DriveCommand { brake = 1f };
            Run(new[] { v }, null, 2.5f);
            Assert.Less(v.Speed, 0.3f, "brakes stop it (speed " + v.Speed.ToString("F2") + " m/s)");
        }

        [UnityTest]
        public IEnumerator Loader_BoomLifts_BucketCurls_AndBothHoldTheirAngle()
        {
            Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f));
            VehiclePhysics v = Spawn("rw_wheel_loader_01", "loader", new Vector3(0f, 0.3f, 0f));
            yield return null;
            LoaderArm arm = v.GetComponent<LoaderArm>();
            Assert.IsNotNull(arm, "the loader has an arm");
            Assert.IsNotNull(arm.boom);
            Assert.IsNotNull(arm.bucket);
            Run(new[] { v }, arm, 1f);
            Vector3 edge0 = arm.EdgePoint;
            Vector3 pivot0 = arm.bucket.position;
            Assert.AreEqual(0.62f, v.Wheels[0].wheelNode.position.y, 0.03f, "the loader sits on its 0.62 m wheels");
            Debug.Log("[S2] loader rest: edge=" + edge0.ToString("F2") + " bucket pivot=" + pivot0.ToString("F2") + " " + WheelLine(v));

            arm.BoomCommand = 1f;
            Run(new[] { v }, arm, 2.2f);
            Vector3 edgeUp = arm.EdgePoint;
            Debug.Log("[S2] loader boom up: " + arm.BoomDeg.ToString("F1") + " deg, edge=" + edgeUp.ToString("F2"));
            Assert.AreEqual(45f, arm.BoomDeg, 0.5f, "the boom stops at its upper limit");
            Assert.GreaterOrEqual(edgeUp.y - edge0.y, 1.8f, "the cutting edge rises nearly two metres");
            Assert.LessOrEqual(edgeUp.z - edge0.z, -0.3f, "and swings back over the machine");

            arm.BoomCommand = 0f;
            Run(new[] { v }, arm, 1f);
            Assert.AreEqual(edgeUp.y, arm.EdgePoint.y, 0.01f, "with no command the boom holds its angle");

            float edgeBeforeCurl = arm.EdgePoint.y;
            arm.BucketCommand = 1f;
            Run(new[] { v }, arm, 1.2f);
            Assert.AreEqual(45f, arm.BucketDeg, 0.5f, "the bucket stops at its curl limit");
            // the edge stands 1.1 m ahead of and 0.33 m below the bucket pivot; with the boom at 45 degrees,
            // a 45 degree curl lifts it 0.56 m
            Assert.GreaterOrEqual(arm.EdgePoint.y - edgeBeforeCurl, 0.5f, "curling rolls the edge up relative to the bucket pivot");
            arm.BucketCommand = -1f;
            Run(new[] { v }, arm, 2.5f);
            Assert.AreEqual(-40f, arm.BucketDeg, 0.5f, "the bucket stops at its dump limit");
            Debug.Log("[S2] loader dumped: edge=" + arm.EdgePoint.ToString("F2") + " bucketDeg=" + arm.BucketDeg.ToString("F1"));

            arm.BucketCommand = 0f;
            arm.BoomCommand = -1f;
            Run(new[] { v }, arm, 3f);
            Collider bucketCollider = arm.bucket.GetComponent<Collider>();
            Assert.IsNotNull(bucketCollider, "the bucket carries its collider");
            Debug.Log("[S2] loader boom down: " + arm.BoomDeg.ToString("F1") + " deg, edge=" + arm.EdgePoint.ToString("F2") + " bucket collider min y=" + bucketCollider.bounds.min.y.ToString("F2"));
            Assert.AreEqual(-18f, arm.BoomDeg, 0.5f, "the boom stops at its lower limit");
            Assert.GreaterOrEqual(bucketCollider.bounds.min.y, -0.02f, "at the lower limit the bucket reaches the ground and no further");
        }

        [UnityTest]
        public IEnumerator Loader_BucketPushesACrate_AndItsColliderTravelsWithTheArm()
        {
            Site();
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 160f));
            VehiclePhysics v = Spawn("rw_wheel_loader_01", "loader", new Vector3(0f, 0.3f, 0f));
            GameObject crateGo = UnityEngine.Object.Instantiate(RwResources.Kit.GetPrefab("rw_supply_crate"), new Vector3(0f, 0.5f, 4.3f), Quaternion.identity);
            crateGo.name = "Crate";
            Rigidbody crate = crateGo.AddComponent<Rigidbody>();
            crate.mass = 60f;
            crate.interpolation = RigidbodyInterpolation.Interpolate;
            _spawned.Add(crateGo);
            yield return null;
            LoaderArm arm = v.GetComponent<LoaderArm>();
            Run(new[] { v }, arm, 1f);
            Collider bucketCollider = arm.bucket.GetComponent<Collider>();
            Vector3 crateStart = crate.position;
            Vector3 colliderStart = bucketCollider.bounds.center;
            Debug.Log("[S2] loader push: crate at " + crateStart.ToString("F2") + ", bucket collider " + bucketCollider.bounds.min.ToString("F2") + ".." + bucketCollider.bounds.max.ToString("F2"));

            v.Command = new DriveCommand { throttle = 0.5f };
            Run(new[] { v }, arm, 2.5f);
            v.Command = DriveCommand.None;
            Run(new[] { v }, arm, 1f);
            Debug.Log("[S2] loader pushed: crate moved to " + crate.position.ToString("F2") + " (moved " + (crate.position - crateStart).magnitude.ToString("F2") + " m), loader z=" + v.transform.position.z.ToString("F2"));
            Assert.GreaterOrEqual(crate.position.z - crateStart.z, 0.5f, "driving up to the crate, the bucket pushes it ahead of the loader");
            Assert.GreaterOrEqual(v.transform.position.z, 0.3f, "the loader itself moved forward");

            arm.BoomCommand = 1f;
            Run(new[] { v }, arm, 2.2f);
            Debug.Log("[S2] loader lifted: bucket collider centre " + colliderStart.ToString("F2") + " -> " + bucketCollider.bounds.center.ToString("F2"));
            Assert.GreaterOrEqual(bucketCollider.bounds.center.y - colliderStart.y, 1.5f, "the bucket's collider rises with the arm");
        }

        private IEnumerator BootLevel()
        {
            Site();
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
            Assert.IsTrue(_game.IsReady, "level became ready");
        }

        /// <summary>
        /// The two support machines stand in the lay-by behind the start (task T06): on their wheels,
        /// where the level put them, with the road's edge and every prop clear of them. The lay-by is
        /// cut out of the scattered trees by the level's keep-out box.
        /// </summary>
        [UnityTest]
        public IEnumerator Level_ParkedMachinesStandInTheLayBy_ClearOfRoadAndProps()
        {
            yield return BootLevel();
            BuiltLevel world = _game.World;
            Assert.AreEqual(2, world.Parked.Count, "two parked machines");
            VehiclePhysics heavy = world.Parked.Find(p => p.role == VehicleRole.HeavyTruck);
            VehiclePhysics loader = world.Parked.Find(p => p.role == VehicleRole.Loader);
            Assert.IsNotNull(heavy, "the heavy 6x6");
            Assert.IsNotNull(loader, "the loader");
            Assert.IsFalse(heavy.tuning.drivable);
            Assert.IsTrue(heavy.ParkingBrake);
            Assert.IsFalse(loader.GetComponent<LoaderArm>().enabled, "a parked loader's arm is not stepped by the frame loop");

            // the frame loop steps the parked machines in play; here they are stepped like the others
            Run(new[] { world.Truck, heavy, loader }, null, 2f);
            foreach (VehiclePhysics p in new[] { heavy, loader })
            {
                Vector3 moved = p.transform.position - p.InitialPosition;
                float sideways = new Vector2(moved.x, moved.z).magnitude;
                Debug.Log("[S2] parked " + p.name + ": " + WheelLine(p) + " moved " + moved.magnitude.ToString("F3") + " m (down " + moved.y.ToString("F3") + ")");
                Assert.Less(sideways, 0.03f, p.name + " stays where it was parked (moved " + sideways.ToString("F3") + " m sideways)");
                Assert.Greater(moved.y, -0.12f, p.name + " settled onto its suspension, no further");
                for (int i = 0; i < p.Wheels.Count; i++)
                {
                    WheelHit hit;
                    Assert.IsTrue(p.Wheels[i].collider.GetGroundHit(out hit), p.name + " wheel " + i + " is on the ground");
                }
                // nothing of the scene (props, terrain) is inside the machine's body volume
                Bounds col = ColliderBounds(p);
                col.Expand(-0.1f);
                Collider[] overlaps = Physics.OverlapBox(col.center, col.extents, Quaternion.identity, RwResources.Mask("Ground", "Prop"), QueryTriggerInteraction.Ignore);
                Assert.AreEqual(0, overlaps.Length, p.name + " stands clear of props and terrain" + (overlaps.Length > 0 ? " (" + overlaps[0].name + ")" : ""));
                // its right-hand side keeps a metre to the road's edge (x = -3.05) so the player's truck passes freely
                Assert.LessOrEqual(col.max.x, -3.05f - 0.6f, p.name + " is off the road");
            }

            // the lay-by: no tree inside the keep-out box
            int treesInLayBy = 0;
            foreach (Transform t in world.Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("rw_pine", StringComparison.Ordinal) && LevelBuilder.InKeepOut(_game.Level, t.position))
                {
                    treesInLayBy++;
                }
            }
            Assert.AreEqual(0, treesInLayBy, "the trees were cleared for the machines");
        }
    }
}
