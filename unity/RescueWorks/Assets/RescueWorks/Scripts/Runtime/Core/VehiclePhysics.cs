using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    public enum VehicleRole
    {
        Truck,
        Car,
        /// <summary>The S2 pack's 6x6 heavy recovery truck (six wheels on three axles).</summary>
        HeavyTruck,
        /// <summary>The S2 pack's wheel loader (four wheels, boom and bucket move).</summary>
        Loader
    }

    public enum SurfaceType
    {
        Road,
        Gravel,
        Soil,
        Rock,
        Traction
    }

    /// <summary>Throttle -1..1 (negative = brake/reverse), steer -1..1 (positive = right), brake 0..1.</summary>
    public struct DriveCommand
    {
        public float throttle;
        public float steer;
        public float brake;

        public static DriveCommand None => new DriveCommand();
    }

    [Serializable]
    public sealed class FrictionSetup
    {
        public float extremumSlip = 0.3f;
        public float extremumValue = 1.2f;
        public float asymptoteSlip = 0.9f;
        public float asymptoteValue = 0.9f;
        public float stiffness = 1f;

        public WheelFrictionCurve ToCurve()
        {
            return new WheelFrictionCurve
            {
                extremumSlip = extremumSlip,
                extremumValue = extremumValue,
                asymptoteSlip = asymptoteSlip,
                asymptoteValue = asymptoteValue,
                stiffness = stiffness
            };
        }

        public FrictionSetup Clone()
        {
            return new FrictionSetup
            {
                extremumSlip = extremumSlip,
                extremumValue = extremumValue,
                asymptoteSlip = asymptoteSlip,
                asymptoteValue = asymptoteValue,
                stiffness = stiffness
            };
        }
    }

    /// <summary>
    /// Raycast (WheelCollider) vehicle. Owns the Rigidbody, builds one WheelCollider per
    /// functional wheel node of the kit prefab, applies drive / brake / steer and keeps the
    /// visual wheel nodes in sync. Pure simulation work lives in <see cref="Step"/> so tests
    /// can advance it together with Physics.Simulate.
    /// </summary>
    public sealed class VehiclePhysics : MonoBehaviour
    {
        [Serializable]
        public sealed class WheelSetup
        {
            public string wheelNode = "wheel_FL";
            public string steerNode = "steer_FL";
            public bool steerable = true;
            public bool powered = true;
            public float radius = 0.49f;

            public WheelSetup() { }

            public WheelSetup(string wheel, string steer, bool canSteer, bool isPowered, float r)
            {
                wheelNode = wheel;
                steerNode = steer;
                steerable = canSteer;
                powered = isPowered;
                radius = r;
            }
        }

        [Serializable]
        public sealed class Tuning
        {
            public float massKg = 2900f;
            public Vector3 centerOfMass = new Vector3(0f, 1.05f, 0.15f);
            public float suspensionDistance = 0.28f;
            /// <summary>
            /// Sag (m) per 1 g of extra load on a wheel; sets the spring rate together with the static load.
            /// It does not change the resting height (that follows suspensionTargetPosition).
            /// </summary>
            public float springStaticCompression = 0.10f;
            public float dampingRatio = 0.55f;
            public float suspensionTargetPosition = 0.5f;
            public float forceAppPointDistance = 0.25f;
            public float antiRoll = 0.5f;
            public float motorTorqueTotal = 3000f;
            /// <summary>
            /// Torque multiplier at a standstill, fading to 1 at <see cref="ratedSpeed"/>: the drive's
            /// torque curve (an electric drive, or first gear, pulls hardest from rest). It is what lets the
            /// truck start on a slope; the flat-road acceleration above walking pace and the top speed are
            /// set by motorTorqueTotal.
            /// </summary>
            public float stallTorqueFactor = 1.8f;
            /// <summary>Speed (m/s) up to which the full stall torque is available.</summary>
            public float stallTorqueBelowSpeed = 0.8f;
            /// <summary>Speed (m/s) from which the torque is motorTorqueTotal.</summary>
            public float ratedSpeed = 2.5f;
            /// <summary>Share of the forward torque available in reverse: the winch is on the back, so reversing is a working direction.</summary>
            public float reverseTorqueFraction = 0.85f;
            public float brakeTorque = 5200f;
            public float holdBrakeTorque = 4500f;
            /// <summary>
            /// Rolling resistance as a damping rate (1/s) on the wheel's spin. It must not be a brake
            /// torque: a WheelCollider with any brakeTorque above zero and no spin is treated as locked,
            /// so even a few Nm glue the vehicle to the road (measured in Diag_WheelColliderDefaultsAndDriveVariants).
            /// </summary>
            public float wheelDampingRate = 0.4f;
            /// <summary>
            /// Towed vehicles only: motor torque (Nm, per wheel) in the direction of the cable pull. A
            /// WheelCollider that is not spinning holds its vehicle still against any external force
            /// (measured: 15 kN on a 1.25 t car), which is not how a car in neutral behaves. This torque
            /// starts the wheels rolling; it is small next to the pull (30 Nm on four wheels = 340 N).
            /// </summary>
            public float towAssistTorque = 0f;
            /// <summary>Pull (N) below which the assist is off.</summary>
            public float towAssistMinPullN = 150f;
            /// <summary>
            /// Downhill acceleration (m/s2) above which a released towed car starts rolling again.
            /// 2.2 is about a 13 degree slope; gentler slopes behave like a parked car.
            /// </summary>
            public float rollStartAccel = 2.2f;
            /// <summary>
            /// Towed vehicles only: brake torque (Nm, per wheel) while <see cref="VehiclePhysics.ParkingBrake"/>
            /// is on. 220 Nm on the stranded car's wheels stops it from walking pace in about half a metre
            /// (a handbrake stop, no locked wheels) and then holds it against being shoved.
            /// </summary>
            public float parkingBrakeTorque = 220f;
            /// <summary>
            /// Brake torque (Nm, per wheel) for the first steps after a teleport (<see cref="Tuning.settleSeconds"/>):
            /// a WheelCollider's spin cannot be written, and the wheels keep turning at the speed they had
            /// where the vehicle was before. Set down on the road, a towed car whose wheels were turning
            /// was pushed off its bench by its own wheels (measured: 0.5 m/s, defect D-RESET-2).
            /// </summary>
            public float settleBrakeTorque = 6000f;
            /// <summary>How long after a teleport the wheels are held braked and without tyre grip.</summary>
            public float settleSeconds = 0.12f;
            /// <summary>Lifts the wheel colliders above the rest height computed in Setup (calibration only).</summary>
            public float wheelOriginOffset = 0f;
            public float maxSteerDeg = 34f;
            public float highSpeedSteerDeg = 11f;
            public float highSpeedRef = 16f;
            public float steerSpeedDegPerSec = 120f;
            public float maxForwardSpeed = 15f;
            public float maxReverseSpeed = 6f;
            public float wheelMass = 35f;
            public bool drivable = true;
            public bool selfAligningSteer;
            public FrictionSetup forwardFriction = new FrictionSetup();
            public FrictionSetup sidewaysFriction = new FrictionSetup
            {
                extremumSlip = 0.2f,
                extremumValue = 1.4f,
                asymptoteSlip = 0.6f,
                asymptoteValue = 1.0f
            };
            public WheelSetup[] wheels =
            {
                new WheelSetup("wheel_FL", "steer_FL", true, true, 0.49f),
                new WheelSetup("wheel_FR", "steer_FR", true, true, 0.49f),
                new WheelSetup("wheel_RL", "", false, true, 0.49f),
                new WheelSetup("wheel_RR", "", false, true, 0.49f)
            };

            public static Tuning Truck()
            {
                var t = new Tuning
                {
                    massKg = 2900f,
                    motorTorqueTotal = 3000f,
                    drivable = true,
                    forwardFriction = new FrictionSetup { extremumSlip = 0.3f, extremumValue = 1.5f, asymptoteSlip = 0.9f, asymptoteValue = 1.1f },
                    sidewaysFriction = new FrictionSetup { extremumSlip = 0.2f, extremumValue = 1.5f, asymptoteSlip = 0.6f, asymptoteValue = 1.1f }
                };
                return t;
            }

            public static Tuning Car()
            {
                var t = new Tuning
                {
                    massKg = 1250f,
                    centerOfMass = new Vector3(0f, 0.72f, 0.05f),
                    suspensionDistance = 0.22f,
                    springStaticCompression = 0.08f,
                    motorTorqueTotal = 0f,
                    brakeTorque = 0f,
                    holdBrakeTorque = 0f,
                    // a stranded car rolls freely but does not coast forever: about 3 % of its weight
                    wheelDampingRate = 6f,
                    towAssistTorque = 30f,
                    drivable = false,
                    selfAligningSteer = true,
                    forwardFriction = new FrictionSetup { extremumSlip = 0.4f, extremumValue = 1.1f, asymptoteSlip = 0.9f, asymptoteValue = 0.8f },
                    sidewaysFriction = new FrictionSetup { extremumSlip = 0.25f, extremumValue = 1.4f, asymptoteSlip = 0.6f, asymptoteValue = 1.0f },
                    wheels = new WheelSetup[]
                    {
                        new WheelSetup("wheel_FL", "steer_FL", true, false, 0.35f),
                        new WheelSetup("wheel_FR", "steer_FR", true, false, 0.35f),
                        new WheelSetup("wheel_RL", "", false, false, 0.35f),
                        new WheelSetup("wheel_RR", "", false, false, 0.35f)
                    }
                };
                return t;
            }

            /// <summary>
            /// The 6x6 (task T06): 6.5 t on three axles 2.3 / -0.9 / -2.1 m from the model's origin, 0.59 m
            /// wheels. All six are powered, the front pair steers. The wheels are listed axle by axle
            /// (left, right), which is also how the anti-roll bars are paired.
            /// </summary>
            public static Tuning HeavyTruck()
            {
                return new Tuning
                {
                    massKg = 6500f,
                    centerOfMass = new Vector3(0f, 1.2f, 0.2f),
                    suspensionDistance = 0.32f,
                    springStaticCompression = 0.12f,
                    motorTorqueTotal = 6200f,
                    stallTorqueFactor = 2f,
                    brakeTorque = 9000f,
                    holdBrakeTorque = 8000f,
                    maxSteerDeg = 32f,
                    maxForwardSpeed = 13f,
                    maxReverseSpeed = 5f,
                    wheelMass = 60f,
                    wheels = new WheelSetup[]
                    {
                        new WheelSetup("wheel_FL", "steer_FL", true, true, 0.59f),
                        new WheelSetup("wheel_FR", "steer_FR", true, true, 0.59f),
                        new WheelSetup("wheel_ML", "", false, true, 0.59f),
                        new WheelSetup("wheel_MR", "", false, true, 0.59f),
                        new WheelSetup("wheel_RL", "", false, true, 0.59f),
                        new WheelSetup("wheel_RR", "", false, true, 0.59f)
                    }
                };
            }

            /// <summary>
            /// The wheel loader (task T06): 4.8 t, four 0.62 m wheels 1.2 / -1.3 m from the origin, the
            /// engine at the back so the centre of mass sits behind it. It steers far and pulls hard from
            /// rest (the bucket is its working tool, see LoaderArm) and is slower than the trucks.
            /// </summary>
            public static Tuning Loader()
            {
                return new Tuning
                {
                    massKg = 4800f,
                    centerOfMass = new Vector3(0f, 0.95f, -0.3f),
                    suspensionDistance = 0.26f,
                    springStaticCompression = 0.1f,
                    motorTorqueTotal = 5200f,
                    stallTorqueFactor = 2.2f,
                    brakeTorque = 8000f,
                    holdBrakeTorque = 7000f,
                    maxSteerDeg = 45f,
                    highSpeedSteerDeg = 16f,
                    maxForwardSpeed = 8f,
                    maxReverseSpeed = 6f,
                    wheelMass = 55f,
                    wheels = new WheelSetup[]
                    {
                        new WheelSetup("wheel_FL", "steer_FL", true, true, 0.62f),
                        new WheelSetup("wheel_FR", "steer_FR", true, true, 0.62f),
                        new WheelSetup("wheel_RL", "", false, true, 0.62f),
                        new WheelSetup("wheel_RR", "", false, true, 0.62f)
                    }
                };
            }

            /// <summary>The preset named in a level (<c>tuning</c> of a spawn): truck, car, heavy, loader.</summary>
            public static Tuning ForName(string name)
            {
                switch (name)
                {
                    case "heavy":
                        return HeavyTruck();
                    case "loader":
                        return Loader();
                    case "car":
                        return Car();
                    default:
                        return Truck();
                }
            }
        }

        public sealed class WheelState
        {
            public Transform steerNode;
            public Transform wheelNode;
            public WheelCollider collider;
            public bool steerable;
            public bool powered;
            public float radius;
            public Vector3 restLocalPosition;
            /// <summary>Static load (N) and the spring rate (N/m) sized for it at rest.</summary>
            public float staticLoad;
            public float springRate;
            public float grip = 1f;
            public SurfaceType surface = SurfaceType.Road;
        }

        /// <summary>Grip multiplier per surface type (scales both friction curve stiffnesses).</summary>
        public static readonly float[] SurfaceGrip = { 1f, 0.85f, 0.7f, 0.9f, 1.2f };

        /// <summary>
        /// Residual ride-height correction in metres; 0 after the suspension calibration (Diag_SuspensionLawSweep).
        /// </summary>
        public static float SuspensionHeightCorrection = 0f;

        public VehicleRole role;
        public Tuning tuning = new Tuning();
        /// <summary>Written every step by the player controller or by tests.</summary>
        public DriveCommand Command = DriveCommand.None;
        /// <summary>
        /// Force (N, world) the cable exerted on this vehicle since the last step. Summed by CableLink,
        /// read and cleared by Step. Used only to start a towed vehicle's wheels rolling.
        /// </summary>
        [NonSerialized] public Vector3 CablePull;
        /// <summary>Torque currently applied to make a towed vehicle roll (diagnostics).</summary>
        public float TowAssist { get; private set; }

        public Rigidbody Body { get; private set; }
        public IReadOnlyList<WheelState> Wheels => _wheels;
        public bool IsInitialised { get; private set; }
        public float SteerAngleDeg => _steerAngle;
        public float Speed => Body ? Body.linearVelocity.magnitude : 0f;
        public float ForwardSpeed => Body ? Vector3.Dot(Body.linearVelocity, transform.forward) : 0f;
        // SetPose() moved the body: GetGroundHit() still answers with the contacts of the old pose
        private bool _poseChanged;
        private float _settleFor;
        private bool _settleReleased;
        public bool IsFlipped { get; private set; }
        public float FlipSeconds { get; private set; }
        public Vector3 InitialPosition { get; private set; }
        public Quaternion InitialRotation { get; private set; }
        public bool Grounded
        {
            get
            {
                for (int i = 0; i < _wheels.Count; i++)
                {
                    if (_wheels[i].collider.isGrounded)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public event Action Flipped;

        private readonly List<WheelState> _wheels = new List<WheelState>();
        private float _steerAngle;
        private float _spinDeg;
        private bool _hasInitialPose;

        public void Awake()
        {
            if (!IsInitialised)
            {
                Setup();
            }
        }

        public void Setup()
        {
            Body = GetComponent<Rigidbody>();
            if (Body == null)
            {
                Body = gameObject.AddComponent<Rigidbody>();
            }
            Body.mass = tuning.massKg;
            Body.centerOfMass = tuning.centerOfMass;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0.01f;
            Body.angularDamping = 0.3f;
            Body.maxDepenetrationVelocity = 3f;
            Body.sleepThreshold = 0.01f;

            // Setup() is callable more than once (after a tuning change): switch the previous wheel set off
            // right away. Destroy() alone only removes them at the end of the frame, and a test that steps
            // the simulation in the same frame would run on twice the number of wheels.
            for (int i = 0; i < _wheels.Count; i++)
            {
                if (_wheels[i].collider != null)
                {
                    _wheels[i].collider.enabled = false;
                    Destroy(_wheels[i].collider.gameObject);
                }
            }
            _wheels.Clear();

            var all = GetComponentsInChildren<Transform>(true);
            foreach (var setup in tuning.wheels)
            {
                Transform wheel = null, steer = null;
                foreach (var tr in all)
                {
                    if (tr.name == setup.wheelNode)
                    {
                        wheel = tr;
                    }
                    else if (!string.IsNullOrEmpty(setup.steerNode) && tr.name == setup.steerNode)
                    {
                        steer = tr;
                    }
                }
                if (wheel == null)
                {
                    Debug.LogError("[Vehicle] " + name + ": wheel node '" + setup.wheelNode + "' not found");
                    continue;
                }
                if (steer == null)
                {
                    steer = wheel.parent;
                }
                var state = new WheelState
                {
                    wheelNode = wheel,
                    steerNode = steer,
                    steerable = setup.steerable,
                    powered = setup.powered,
                    radius = setup.radius,
                    restLocalPosition = transform.InverseTransformPoint(wheel.position)
                };

                state.staticLoad = StaticLoad(state.restLocalPosition);
                state.springRate = state.staticLoad / Mathf.Max(0.01f, tuning.springStaticCompression);
                float quarterMass = state.staticLoad / 9.81f;
                // WheelCollider convention (measured, see Diag_SuspensionLawSweep): the ray starts at the
                // collider origin and the wheel centre hangs (hit distance - radius) below it. Under its
                // static load the wheel rests with the extension suspensionDistance * (1 - targetPosition)
                // - 0.8 mm, whatever the spring rate (the rate only sets the sag per extra load). So the
                // origin belongs one rest extension above the modelled wheel centre for the chassis to sit
                // at its modelled height.
                float restExtension = tuning.suspensionDistance * (1f - tuning.suspensionTargetPosition);
                float colliderY = state.restLocalPosition.y + restExtension + SuspensionHeightCorrection + tuning.wheelOriginOffset;

                var go = new GameObject("WC_" + setup.wheelNode);
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(state.restLocalPosition.x, colliderY, state.restLocalPosition.z);
                var wc = go.AddComponent<WheelCollider>();
                wc.radius = setup.radius;
                wc.suspensionDistance = tuning.suspensionDistance;
                wc.mass = tuning.wheelMass;
                wc.wheelDampingRate = tuning.wheelDampingRate;
                wc.forceAppPointDistance = tuning.forceAppPointDistance;
                wc.suspensionSpring = new JointSpring
                {
                    spring = state.springRate,
                    damper = 2f * tuning.dampingRatio * Mathf.Sqrt(state.springRate * quarterMass),
                    targetPosition = tuning.suspensionTargetPosition
                };
                wc.forwardFriction = tuning.forwardFriction.ToCurve();
                wc.sidewaysFriction = tuning.sidewaysFriction.ToCurve();
                wc.brakeTorque = tuning.holdBrakeTorque;
                state.collider = wc;
                _wheels.Add(state);
            }
            IsInitialised = true;
        }

        /// <summary>
        /// Static load (N) carried by one wheel from a lever balance of the centre of mass over the
        /// axles, so every wheel's spring is scaled to compress equally at rest and the chassis sits level.
        /// </summary>
        private float StaticLoad(Vector3 restLocal)
        {
            float total = tuning.massKg * 9.81f;
            float comZ = tuning.centerOfMass.z;
            float aheadSum = 0f, behindSum = 0f;
            int ahead = 0, behind = 0;
            foreach (var w in tuning.wheels)
            {
                Transform t = FindChildTransform(w.wheelNode);
                if (t == null)
                {
                    continue;
                }
                float z = transform.InverseTransformPoint(t.position).z - comZ;
                if (z >= 0f)
                {
                    aheadSum += z;
                    ahead++;
                }
                else
                {
                    behindSum -= z;
                    behind++;
                }
            }
            if (ahead == 0 || behind == 0)
            {
                return total / Mathf.Max(1, ahead + behind);
            }
            float aheadMean = aheadSum / ahead, behindMean = behindSum / behind;
            bool isAhead = restLocal.z - comZ >= 0f;
            // the axle nearer the CoM carries more: share = opposite arm / wheelbase, split within the axle
            return total * (isAhead ? behindMean : aheadMean) / Mathf.Max(0.01f, aheadMean + behindMean)
                   / (isAhead ? ahead : behind);
        }

        private Transform FindChildTransform(string nodeName)
        {
            if (string.IsNullOrEmpty(nodeName))
            {
                return null;
            }
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == nodeName)
                {
                    return tr;
                }
            }
            return null;
        }

        public void CaptureInitialPose()
        {
            InitialPosition = transform.position;
            InitialRotation = transform.rotation;
            _hasInitialPose = true;
        }

        public void FixedUpdate()
        {
            if (RwSim.Manual)
            {
                return;
            }
            if (!IsInitialised)
            {
                Setup();
            }
            Step(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Towed vehicles only: the crew has put the parking brake on (the car stands in the safe zone).
        /// Set by the mission; applied as brake torque on every wheel, so the car rolls to a stop
        /// instead of coasting on, and stays put once it has.
        /// </summary>
        public bool ParkingBrake;

        /// <summary>Advance the controller by dt. Call before Physics.Simulate in tests.</summary>
        public void Step(float dt)
        {
            if (!IsInitialised || _wheels.Count == 0)
            {
                return;
            }
            // a vehicle that went to sleep stays asleep until something asks it to move
            bool wantsMotion = tuning.drivable
                ? Mathf.Abs(Command.throttle) > 0.02f || Mathf.Abs(Command.steer) > 0.01f || Command.brake > 0f
                : CablePull.sqrMagnitude > 1f;
            if (wantsMotion && Body.IsSleeping())
            {
                Body.WakeUp();
            }
            UpdateSurfaceGrip(dt);
            // use physics poses (not interpolated transforms) so manual stepping in tests matches play
            Vector3 fwd = Body.rotation * Vector3.forward;
            float speed = Vector3.Dot(Body.linearVelocity, fwd);
            float motor = 0f, brake = 0f;

            if (tuning.drivable)
            {
                float throttle = Mathf.Clamp(Command.throttle, -1f, 1f);
                float torque = tuning.motorTorqueTotal * TorqueAtSpeed(tuning, Mathf.Abs(speed));
                if (throttle > 0.02f)
                {
                    motor = speed < tuning.maxForwardSpeed ? throttle * torque : 0f;
                    brake = 0f;
                }
                else if (throttle < -0.02f)
                {
                    if (speed > 0.6f)
                    {
                        brake = -throttle * tuning.brakeTorque;
                    }
                    else
                    {
                        motor = speed > -tuning.maxReverseSpeed ? throttle * torque * tuning.reverseTorqueFraction : 0f;
                    }
                }
                else
                {
                    brake = tuning.holdBrakeTorque;
                }
                if (Command.brake > 0f)
                {
                    brake = Mathf.Max(brake, Mathf.Clamp01(Command.brake) * tuning.brakeTorque);
                }

                float steerLimit = Mathf.Lerp(tuning.maxSteerDeg, tuning.highSpeedSteerDeg,
                    Mathf.Clamp01(Mathf.Abs(speed) / tuning.highSpeedRef));
                float target = Mathf.Clamp(Command.steer, -1f, 1f) * steerLimit;
                _steerAngle = Mathf.MoveTowards(_steerAngle, target, tuning.steerSpeedDegPerSec * dt);
            }
            float assist = 0f;
            if (!tuning.drivable)
            {
                brake = ParkingBrake ? tuning.parkingBrakeTorque : 0f;
                assist = ParkingBrake ? 0f : TowRollAssist(speed, fwd);
                // released on a steep slope: a sleeping car has to be woken to start rolling
                if (assist != 0f && Body.IsSleeping())
                {
                    Body.WakeUp();
                }
                if (tuning.selfAligningSteer)
                {
                    Vector3 localVel = Quaternion.Inverse(Body.rotation) * Body.linearVelocity;
                    localVel.y = 0f;
                    if (localVel.magnitude > 0.2f)
                    {
                        // wheels line up with the direction of travel so a towed car rolls instead of scrubbing.
                        // The angle is taken against the car's axis irrespective of travel direction: with
                        // localVel.z negative, atan2(x, z) would jump to +-180 degrees and steer the front
                        // wheels to their lock as soon as the car is pulled backwards.
                        float target = Mathf.Clamp(Mathf.Atan2(localVel.x, Mathf.Abs(localVel.z)) * Mathf.Rad2Deg, -38f, 38f);
                        _steerAngle = Mathf.MoveTowards(_steerAngle, target, 110f * dt);
                    }
                }
            }

            if (_settleFor > 0f)
            {
                // the wheels still turn at the speed they had before the teleport: stop them here rather
                // than let the road transfer their spin to the body (see Tuning.settleBrakeTorque)
                brake = tuning.settleBrakeTorque;
                motor = 0f;
                assist = 0f;
            }

            int poweredCount = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                if (_wheels[i].powered)
                {
                    poweredCount++;
                }
            }
            float perWheelMotor = poweredCount > 0 ? motor / poweredCount : 0f;
            for (int i = 0; i < _wheels.Count; i++)
            {
                WheelState w = _wheels[i];
                if (w.steerable)
                {
                    w.collider.steerAngle = _steerAngle;
                }
                w.collider.motorTorque = w.powered ? perWheelMotor : assist;
                // exactly zero when not braking: any residual torque locks a standing wheel (see Tuning.wheelDampingRate)
                w.collider.brakeTorque = brake > 0f ? brake : 0f;
            }

            TowAssist = assist;
            CablePull = Vector3.zero;

            ApplyAntiRoll();
            _poseChanged = false;
            if (_settleFor > 0f)
            {
                _settleFor -= dt;
                if (_settleFor <= 0f)
                {
                    _settleReleased = true;      // the next step puts the grip back at once
                }
            }
            GuardVelocities();

            _spinDeg += speed / Mathf.Max(0.1f, _wheels[0].radius) * Mathf.Rad2Deg * dt;
            if (_spinDeg > 36000f)
            {
                _spinDeg -= 36000f;
            }
            else if (_spinDeg < -36000f)
            {
                _spinDeg += 36000f;
            }

            bool flipped = Vector3.Dot(transform.up, Vector3.up) < 0.2f;
            FlipSeconds = flipped ? FlipSeconds + dt : 0f;
            if (!IsFlipped && FlipSeconds > 2f)
            {
                IsFlipped = true;
                if (Flipped != null)
                {
                    Flipped();
                }
            }
            else if (IsFlipped && !flipped)
            {
                IsFlipped = false;
            }
        }

        /// <summary>
        /// The drive's torque curve: stallTorqueFactor at a standstill, falling to 1 at the tuning's
        /// rated speed. Without it the truck (3000 Nm on 2.9 t) could not start on a 15 degree slope.
        /// </summary>
        public static float TorqueAtSpeed(Tuning tuning, float speed)
        {
            return Mathf.Lerp(tuning.stallTorqueFactor, 1f, Mathf.InverseLerp(tuning.stallTorqueBelowSpeed, Mathf.Max(tuning.stallTorqueBelowSpeed + 0.01f, tuning.ratedSpeed), speed));
        }

        /// <summary>Grade (rise over run) the truck can just start on with full throttle: drive force over weight.</summary>
        public static float ClimbableGrade(Tuning tuning, bool reverse)
        {
            float force = tuning.motorTorqueTotal * tuning.stallTorqueFactor * (reverse ? tuning.reverseTorqueFraction : 1f) / Mathf.Max(0.01f, tuning.wheels[0].radius);
            return force / (tuning.massKg * 9.81f);
        }

        /// <summary>Move the visual wheel nodes onto the physics wheels (uses interpolated transforms).</summary>
        public void SyncVisuals()
        {
            for (int i = 0; i < _wheels.Count; i++)
            {
                WheelState w = _wheels[i];
                Vector3 pos;
                Quaternion rot;
                w.collider.GetWorldPose(out pos, out rot);
                Vector3 localOffset = w.collider.transform.InverseTransformPoint(pos);
                if (w.steerNode != null && w.steerable)
                {
                    w.steerNode.localRotation = Quaternion.Euler(0f, _steerAngle, 0f);
                }
                w.wheelNode.position = w.collider.transform.TransformPoint(localOffset);
                w.wheelNode.localRotation = Quaternion.Euler(_spinDeg, 0f, 0f);
            }
        }

        /// <summary>
        /// Torque that keeps a towed vehicle's wheels rolling: toward the cable pull while there is one,
        /// downhill when it has been released on a steep slope, otherwise none (it stays parked).
        /// </summary>
        private float TowRollAssist(float speed, Vector3 fwd)
        {
            if (tuning.towAssistTorque <= 0f)
            {
                return 0f;
            }
            float pullMag = CablePull.magnitude;
            float sign;
            if (pullMag > tuning.towAssistMinPullN)
            {
                float along = Vector3.Dot(CablePull, fwd);
                // a pull that is almost square to the car still needs the wheels turning to let it move
                sign = Mathf.Abs(along) > 0.05f * pullMag ? Mathf.Sign(along) : 1f;
            }
            else if (speed < 0.15f)
            {
                float downhill = DownhillAccel(fwd);
                if (Mathf.Abs(downhill) <= tuning.rollStartAccel)
                {
                    return 0f;
                }
                sign = Mathf.Sign(downhill);
            }
            else
            {
                return 0f;
            }
            return sign * tuning.towAssistTorque;
        }

        /// <summary>Component (m/s2) of gravity along the slope under the wheels, in the vehicle's forward direction.</summary>
        private float DownhillAccel(Vector3 fwd)
        {
            Vector3 normal = Vector3.zero;
            int grounded = 0;
            for (int i = 0; i < _wheels.Count; i++)
            {
                WheelHit hit;
                if (_wheels[i].collider.GetGroundHit(out hit))
                {
                    normal += hit.normal;
                    grounded++;
                }
            }
            if (grounded == 0)
            {
                return 0f;
            }
            return Vector3.Dot(Vector3.ProjectOnPlane(Physics.gravity, normal / grounded), fwd);
        }

        private void UpdateSurfaceGrip(float dt)
        {
            for (int i = 0; i < _wheels.Count; i++)
            {
                WheelState w = _wheels[i];
                WheelHit hit;
                if (w.collider.GetGroundHit(out hit) && hit.collider != null)
                {
                    w.surface = SurfaceClassifier.Classify(hit.collider, hit.point);
                }
                // after a teleport the wheels are stopped without grip, and the grip comes back at once
                // (a change of surface ramps)
                bool snap = _settleFor > 0f || _settleReleased;
                float target = SurfaceGrip[(int)w.surface] * (_settleFor > 0f ? 0f : 1f);
                if (Mathf.Abs(w.grip - target) > 0.001f)
                {
                    w.grip = snap ? target : Mathf.MoveTowards(w.grip, target, 4f * dt);
                    WheelFrictionCurve f = w.collider.forwardFriction;
                    f.stiffness = tuning.forwardFriction.stiffness * w.grip;
                    w.collider.forwardFriction = f;
                    WheelFrictionCurve s = w.collider.sidewaysFriction;
                    s.stiffness = tuning.sidewaysFriction.stiffness * w.grip;
                    w.collider.sidewaysFriction = s;
                }
            }
            _settleReleased = false;
        }

        private void ApplyAntiRoll()
        {
            // The hits belong to the step before this one. After a teleport they lie metres away from the
            // wheels and a left/right difference of several suspension travels kicks the body: measured as
            // 10.5 rad/s about the roll axis, in mid-air. The bar waits one step for fresh contacts.
            if (_poseChanged)
            {
                return;
            }
            for (int i = 0; i + 1 < _wheels.Count; i += 2)
            {
                WheelState l = _wheels[i], r = _wheels[i + 1];
                WheelHit hit;
                bool gl = l.collider.GetGroundHit(out hit);
                float travelL = 1f;
                if (gl)
                {
                    travelL = Mathf.Clamp01((-l.collider.transform.InverseTransformPoint(hit.point).y - l.radius) / l.collider.suspensionDistance);
                }
                bool gr = r.collider.GetGroundHit(out hit);
                float travelR = 1f;
                if (gr)
                {
                    travelR = Mathf.Clamp01((-r.collider.transform.InverseTransformPoint(hit.point).y - r.radius) / r.collider.suspensionDistance);
                }
                if (!gl || !gr)
                {
                    continue;
                }
                float force = (travelL - travelR) * tuning.antiRoll * l.springRate;
                Body.AddForceAtPosition(l.collider.transform.up * -force, l.collider.transform.position);
                Body.AddForceAtPosition(r.collider.transform.up * force, r.collider.transform.position);
            }
        }

        private void GuardVelocities()
        {
            Vector3 v = Body.linearVelocity;
            Vector3 a = Body.angularVelocity;
            if (float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsNaN(a.x) || float.IsNaN(a.y)
                || float.IsNaN(a.z) || float.IsInfinity(v.sqrMagnitude) || float.IsInfinity(a.sqrMagnitude))
            {
                Debug.LogWarning("[Vehicle] " + name + " had non-finite velocity; reset");
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                return;
            }
            if (v.sqrMagnitude > 45f * 45f)
            {
                Body.linearVelocity = v.normalized * 45f;
            }
            if (a.sqrMagnitude > 12f * 12f)
            {
                Body.angularVelocity = a.normalized * 12f;
            }
        }

        /// <summary>Teleport back to (or to a new) pose without interpolation smear.</summary>
        public void ResetPose()
        {
            if (_hasInitialPose)
            {
                SetPose(InitialPosition, InitialRotation);
            }
        }

        public void SetPose(Vector3 position, Quaternion rotation)
        {
            if (Body == null)
            {
                Setup();
            }
            RigidbodyInterpolation mode = Body.interpolation;
            Body.interpolation = RigidbodyInterpolation.None;
            Body.position = position;
            Body.rotation = rotation;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            transform.position = position;
            transform.rotation = rotation;
            Physics.SyncTransforms();
            Body.interpolation = mode;
            _steerAngle = 0f;
            IsFlipped = false;
            FlipSeconds = 0f;
            _poseChanged = true;
            // Only wheels that were turning need the settle; a vehicle that was already standing is put down
            // as before, tyre grip and all.
            bool turning = false;
            for (int i = 0; i < _wheels.Count; i++)
            {
                turning |= Mathf.Abs(_wheels[i].collider.rpm) > 5f;
            }
            _settleFor = turning ? tuning.settleSeconds : 0f;
        }

        /// <summary>World position of a physics wheel centre (for zone and support tests).</summary>
        public Vector3 WheelWorldPosition(int index)
        {
            Vector3 pos;
            Quaternion rot;
            _wheels[index].collider.GetWorldPose(out pos, out rot);
            return pos - _wheels[index].collider.transform.up * _wheels[index].radius;
        }

        public void LateUpdate()
        {
            if (IsInitialised)
            {
                SyncVisuals();
            }
        }
    }

    public static class SurfaceClassifier
    {
        private static readonly Dictionary<int, SurfaceTag> Cache = new Dictionary<int, SurfaceTag>();

        public static SurfaceType Classify(Collider collider, Vector3 point)
        {
            if (collider == null)
            {
                return SurfaceType.Road;
            }
            SurfaceTag tag;
            if (!Cache.TryGetValue(collider.GetInstanceID(), out tag))
            {
                tag = collider.GetComponentInParent<SurfaceTag>();
                Cache[collider.GetInstanceID()] = tag;
            }
            return tag != null ? tag.Classify(point) : SurfaceType.Road;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
