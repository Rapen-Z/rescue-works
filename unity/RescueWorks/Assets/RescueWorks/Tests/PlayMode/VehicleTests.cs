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
    /// Vehicle behaviour on its own (no level): the truck must drive, brake and reverse, a towed
    /// car must roll wherever the cable pulls it, and the suspension must carry the chassis at its
    /// modelled height. Each site is a flat box, so a failure here is in VehiclePhysics or CableLink,
    /// not in the terrain. The tests step Physics.Simulate directly; Vehicle_Realtime_* repeats the
    /// drive through the real player loop.
    /// </summary>
    public class VehicleTests
    {
        private const float Dt = 0.02f;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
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

        private VehiclePhysics Spawn(Vector3 position, float yaw, VehicleRole role, VehiclePhysics.Tuning tuning, string id, float pitch = 0f)
        {
            VehiclePhysics v = LevelBuilder.SpawnVehicle(
                new SpawnData(role == VehicleRole.Truck ? "rw_recovery_truck_01" : "rw_stranded_car_01", position, yaw, pitch),
                role, tuning, null, id);
            _spawned.Add(v.gameObject);
            return v;
        }

        private void Settle(IList<VehiclePhysics> vehicles, float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                for (int k = 0; k < vehicles.Count; k++)
                {
                    vehicles[k].Step(Dt);
                }
                Physics.Simulate(Dt);
            }
        }

        /// <summary>Advances vehicles and (optionally) the winch, calling `log` twice a second.</summary>
        private static StringBuilder Run(VehiclePhysics[] vehicles, WinchSystem winch, float seconds, ref float t, Action<StringBuilder> log, float logEvery = 0.5f)
        {
            var trace = new StringBuilder();
            int steps = Mathf.CeilToInt(seconds / Dt);
            float next = logEvery;
            for (int i = 0; i < steps; i++, t += Dt)
            {
                foreach (VehiclePhysics v in vehicles)
                {
                    v.Step(Dt);
                }
                if (winch != null)
                {
                    winch.Step(Dt);
                }
                Physics.Simulate(Dt);
                if (t >= next)
                {
                    next += logEvery;
                    log(trace);
                }
            }
            return trace;
        }

        private static string Wheels(VehiclePhysics v)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < v.Wheels.Count; i++)
            {
                WheelHit hit;
                bool grounded = v.Wheels[i].collider.GetGroundHit(out hit);
                sb.Append(grounded ? (hit.force / 1000f).ToString("0.00") + "kN" : "air")
                  .Append('/').Append(v.Wheels[i].collider.rpm.ToString("0")).Append("rpm")
                  .Append('/').Append(v.Wheels[i].collider.motorTorque.ToString("0")).Append("Nm")
                  .Append('/').Append(v.Wheels[i].collider.brakeTorque.ToString("0")).Append("Nm ");
            }
            return sb.ToString();
        }

        [UnityTest]
        public IEnumerator Vehicle_TruckDrivesBrakesAndReverses()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(10f, -0.5f, 10f), new Vector3(80f, 1f, 160f), Quaternion.identity);
            VehiclePhysics truck = Spawn(new Vector3(0f, 0.3f, 0f), 0f, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), "truck");
            yield return null;
            yield return null;
            Settle(new[] { truck }, 2f);
            Vector3 start = truck.Body.position;
            float t = 0f;
            var trace = new StringBuilder();
            Action<StringBuilder> line = sb => sb.Append("    t=").Append(t.ToString("0.00")).Append(" v=").Append(truck.Speed.ToString("0.00"))
                .Append(" dz=").Append((truck.Body.position.z - start.z).ToString("0.00")).Append(' ').Append(Wheels(truck)).Append('\n');
            truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            trace.Append("-- forward\n").Append(Run(new[] { truck }, null, 2f, ref t, line, 0.25f));
            float forward = truck.Body.position.z - start.z;
            float speed = truck.Speed;
            truck.Command = new DriveCommand { throttle = 0f, steer = 0f, brake = 1f };
            trace.Append("-- brake\n").Append(Run(new[] { truck }, null, 2f, ref t, line, 0.25f));
            float stopped = truck.Speed;
            float brakingDistance = truck.Body.position.z - start.z - forward;
            Vector3 brakeStart = truck.Body.position;
            truck.Command = new DriveCommand { throttle = -1f, steer = 0f, brake = 0f };
            trace.Append("-- reverse\n").Append(Run(new[] { truck }, null, 2f, ref t, line, 0.25f));
            float reverse = truck.Body.position.z - brakeStart.z;
            Debug.Log("[Test] drive: forward " + forward.ToString("0.00") + " m in 2 s (v " + speed.ToString("0.00") + "), full brake from there: stopped (v "
                      + stopped.ToString("0.00") + ") within " + brakingDistance.ToString("0.00") + " m, then reverse " + reverse.ToString("0.00") + " m in 2 s\n" + trace);
            Assert.Greater(forward, 3f, "truck accelerates under full throttle");
            Assert.Less(forward, 12f, "and does not rocket away (about 2 m/s2)");
            Assert.Less(stopped, 0.3f, "full brake stops the truck");
            Assert.Less(brakingDistance, 4f, "within a sensible distance from about 14 km/h");
            Assert.Less(reverse, -1.5f, "truck reverses");
        }

        [UnityTest]
        public IEnumerator Vehicle_TowedCarRollsWhereverTheCablePullsIt()
        {
            // braked truck at the origin facing +Z, its rear winch 12 m in front of a car that faces
            // the truck. Reeling in has to drag the car toward the truck while the truck holds still.
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(10f, -0.5f, 10f), new Vector3(80f, 1f, 160f), Quaternion.identity);
            VehiclePhysics truck = Spawn(Vector3.zero, 0f, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), "truck");
            WinchSystem winch = LevelBuilder.AttachWinch(truck, 60f, 24000f);
            VehiclePhysics car = Spawn(new Vector3(0f, 0.3f, 15f), 180f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "car");
            var holder = new GameObject("Build");
            _spawned.Add(holder);
            BuildSystem build = holder.AddComponent<BuildSystem>();
            build.RegisterNode(winch.Node);
            foreach (var n in car.GetComponentsInChildren<CableNode>(true))
            {
                build.RegisterNode(n);
            }
            yield return null;
            yield return null;
            Settle(new[] { truck, car }, 2f);
            CableLink link = build.CreateLink(new List<CableNode> { winch.Node, build.FindNode("car:front") });
            Assert.IsNotNull(link, "line from the winch to the car's front hook (the car faces the truck)");
            Vector3 carStart = car.Body.position, truckStart = truck.Body.position;
            winch.ReelIn = true;
            float t = 0f;
            var trace = new StringBuilder();
            Run(new[] { truck, car }, winch, 5f, ref t, sb => sb.Append("    t=").Append(t.ToString("0.0")).Append(" T=").Append((winch.Tension / 1000f).ToString("0.0")).Append("kN")
                .Append(" car v=").Append(car.Speed.ToString("0.00")).Append(" moved=").Append(Vector3.Distance(carStart, car.Body.position).ToString("0.00"))
                .Append(" assist=").Append(car.TowAssist.ToString("0")).Append(" | ").Append(Wheels(car)).Append('\n'));
            float moved = Vector3.Distance(carStart, car.Body.position);
            float truckMoved = Vector3.Distance(truckStart, truck.Body.position);
            Debug.Log("[Test] towed car: moved " + moved.ToString("0.00") + " m in 5 s, truck moved " + truckMoved.ToString("0.000") + " m, peak tension "
                      + (winch.PeakTension / 1000f).ToString("0.0") + " kN\n" + trace + "    final car pose " + car.Body.position.ToString("0.00")
                      + " yaw " + car.Body.rotation.eulerAngles.y.ToString("0"));
            Assert.Greater(moved, 4f, "car follows the cable");
            Assert.Less(Vector3.Distance(car.Body.position, truck.Body.position), Vector3.Distance(carStart, truckStart) - 4f, "toward the truck");
            Assert.Less(truckMoved, 1f, "braked truck holds its ground (at most tugged by the line)");
        }

        [UnityTest]
        public IEnumerator Vehicle_ReleasedCarParksOnGentleSlopeAndRollsOnSteepOne()
        {
            // A stranded car is left with its brakes off. On a gentle slope it stays put (like a real
            // car with rolling resistance), on a steep one gravity starts it rolling again.
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(40f, -0.5f, 40f), new Vector3(160f, 1f, 160f), Quaternion.identity);
            const float gentle = 12f * Mathf.Deg2Rad, steep = 20f * Mathf.Deg2Rad;
            Vector3 gentleCentre = new Vector3(0f, 0.4f, 30f), steepCentre = new Vector3(60f, 0.4f, 30f);
            Box("Gentle", gentleCentre, new Vector3(14f, 1f, 30f), Quaternion.Euler(12f, 0f, 0f));
            Box("Steep", steepCentre, new Vector3(14f, 1f, 30f), Quaternion.Euler(20f, 0f, 0f));
            // both cars face downhill (+Z), placed on the surface 6 m uphill of the centre
            VehiclePhysics gentleCar = Spawn(gentleCentre + new Vector3(0f, 0.5f * Mathf.Cos(gentle) + 6f * Mathf.Sin(gentle) + 0.03f, 0.5f * Mathf.Sin(gentle) - 6f * Mathf.Cos(gentle)),
                0f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "gentle", 12f);
            VehiclePhysics steepCar = Spawn(steepCentre + new Vector3(0f, 0.5f * Mathf.Cos(steep) + 6f * Mathf.Sin(steep) + 0.03f, 0.5f * Mathf.Sin(steep) - 6f * Mathf.Cos(steep)),
                0f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "steep", 20f);
            yield return null;
            yield return null;
            Settle(new[] { gentleCar, steepCar }, 3f);
            Vector3 gentleStart = gentleCar.Body.position, steepStart = steepCar.Body.position;
            float t = 0f;
            var trace = new StringBuilder();
            Run(new[] { gentleCar, steepCar }, null, 3f, ref t, sb => sb.Append("    t=").Append(t.ToString("0.0"))
                .Append(" gentle moved ").Append(Vector3.Distance(gentleStart, gentleCar.Body.position).ToString("0.000"))
                .Append(" v=").Append(gentleCar.Speed.ToString("0.00")).Append(" assist=").Append(gentleCar.TowAssist.ToString("0"))
                .Append(" | steep moved ").Append(Vector3.Distance(steepStart, steepCar.Body.position).ToString("0.000"))
                .Append(" v=").Append(steepCar.Speed.ToString("0.00")).Append(" assist=").Append(steepCar.TowAssist.ToString("0")).Append('\n'));
            float gentleMoved = Vector3.Distance(gentleStart, gentleCar.Body.position);
            float steepMoved = Vector3.Distance(steepStart, steepCar.Body.position);
            Debug.Log("[Test] released cars: 12 degree slope moved " + gentleMoved.ToString("0.000") + " m, 20 degree slope moved " + steepMoved.ToString("0.00")
                      + " m in 3 s\n" + trace);
            Assert.Less(gentleMoved, 0.05f, "car stays parked on a 12 degree slope");
            Assert.Greater(steepMoved, 1f, "car rolls down a 20 degree slope");
        }

        [UnityTest]
        public IEnumerator Suspension_RestHeightFollowsTheTargetNotTheSpring()
        {
            // Engine behaviour the collider setup relies on: a WheelCollider under its static load rests
            // with suspensionDistance * (1 - targetPosition) of extension, whatever the spring rate or the
            // load. So the chassis sits at the modelled height when the collider origin is one rest
            // extension above the modelled wheel centre, and it does not move when the spring changes.
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), Quaternion.identity);
            VehiclePhysics truck = Spawn(new Vector3(-8f, 0.3f, 0f), 0f, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), "truck");
            VehiclePhysics car = Spawn(new Vector3(8f, 0.3f, 0f), 0f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "car");
            yield return null;
            yield return null;
            Settle(new[] { truck, car }, 4f);
            float truckY = truck.Body.position.y, carY = car.Body.position.y;
            float truckPitch = truck.Body.rotation.eulerAngles.x;
            if (truckPitch > 180f)
            {
                truckPitch -= 360f;
            }
            foreach (VehiclePhysics v in new[] { truck, car })
            {
                for (int i = 0; i < v.Wheels.Count; i++)
                {
                    JointSpring js = v.Wheels[i].collider.suspensionSpring;
                    js.spring *= 4f;
                    v.Wheels[i].collider.suspensionSpring = js;
                }
            }
            Settle(new[] { truck, car }, 3f);
            float truckStiff = truck.Body.position.y, carStiff = car.Body.position.y;
            var wheelsSb = new StringBuilder();
            for (int i = 0; i < truck.Wheels.Count; i++)
            {
                wheelsSb.Append(truck.Wheels[i].collider.name.Replace("WC_wheel_", "")).Append(" modelY=").Append(truck.Wheels[i].restLocalPosition.y.ToString("0.000"))
                    .Append(" originY=").Append(truck.Wheels[i].collider.transform.position.y.ToString("0.000"))
                    .Append(" ext=").Append((truck.Wheels[i].collider.transform.position.y - truck.Wheels[i].radius).ToString("0.0000")).Append("  ");
            }
            Debug.Log("[Test] ride height: truck y=" + truckY.ToString("0.0000") + " pitch=" + truckPitch.ToString("0.0") + " car y=" + carY.ToString("0.0000")
                      + " | with 4x springs: truck y=" + truckStiff.ToString("0.0000") + " car y=" + carStiff.ToString("0.0000") + "\n[Test] " + wheelsSb);
            Assert.Less(Mathf.Abs(truckY), 0.015f, "truck chassis at its modelled height (ground = y 0)");
            Assert.Less(Mathf.Abs(carY), 0.015f, "car chassis at its modelled height");
            Assert.Less(Mathf.Abs(truckPitch), 2.5f, "truck is level");
            Assert.Less(Mathf.Abs(truckStiff - truckY), 0.003f, "spring rate does not set the rest height (truck)");
            Assert.Less(Mathf.Abs(carStiff - carY), 0.003f, "spring rate does not set the rest height (car)");
        }

        [UnityTest]
        public IEnumerator Vehicle_Realtime_TruckDrivesAndTheCarRollsDownhill()
        {
            // Same site through the real player loop (FixedUpdate), which is how the game runs.
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            Box("Ground", new Vector3(10f, -0.5f, 10f), new Vector3(140f, 1f, 140f), Quaternion.identity);
            Box("Slope", new Vector3(60f, 0.4f, 30f), new Vector3(14f, 1f, 50f), Quaternion.Euler(25f, 0f, 0f));
            VehiclePhysics truck = Spawn(new Vector3(-20f, 0.3f, -20f), 0f, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), "truck");
            const float steepRt = 25f * Mathf.Deg2Rad;
            VehiclePhysics slopeCar = Spawn(new Vector3(60f, 0.4f + 0.5f * Mathf.Cos(steepRt) + 6f * Mathf.Sin(steepRt) + 0.03f, 30f + 0.5f * Mathf.Sin(steepRt) - 6f * Mathf.Cos(steepRt)),
                0f, VehicleRole.Car, VehiclePhysics.Tuning.Car(), "slope", 25f);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(2f);
            Vector3 truckStart = truck.Body.position, slopeStart = slopeCar.Body.position;
            truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            float waited = 0f;
            while (waited < 3f)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            float truckDz = truck.Body.position.z - truckStart.z;
            float slopeMoved = Vector3.Distance(slopeStart, slopeCar.Body.position);
            Debug.Log("[Test] realtime: truck dz=" + truckDz.ToString("0.00") + " v=" + truck.Speed.ToString("0.00") + " | car on a 25 degree slope moved "
                      + slopeMoved.ToString("0.00") + " m in 3 s\n[Test] wheels: " + Wheels(truck));
            Assert.Greater(truckDz, 2.5f, "truck drives in the player loop");
            Assert.Greater(slopeMoved, 3f, "released car rolls down a steep slope in the player loop");
        }
    }
}
