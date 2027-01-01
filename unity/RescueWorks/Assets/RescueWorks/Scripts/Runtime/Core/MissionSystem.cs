using System;
using UnityEngine;

namespace RescueWorks
{
    public enum MissionState
    {
        Running,
        Won,
        Lost
    }

    public enum FailReason
    {
        None,
        TargetFell,
        TruckFell,
    }

    public sealed class MissionResult
    {
        public string levelId;
        public string state;
        public string failReason;
        public float elapsedSec;
        public int stars;
        public int toolsUsed;
        public float targetDamage;
        public float truckDamage;
        public float peakTensionN;
        public string solution;
    }

    /// <summary>
    /// Win/lose logic. The rescue counts only when every wheel of the target is inside the
    /// safe zone, the body is upright and it has been at rest for the hold time.
    /// </summary>
    public sealed class MissionSystem : MonoBehaviour
    {
        public LevelDefinition Level;
        public VehiclePhysics Truck;
        public VehiclePhysics Target;
        public BuildSystem Build;
        public WinchSystem Winch;

        public MissionState State { get; private set; } = MissionState.Running;
        public FailReason FailReasonKind { get; private set; }
        public float Elapsed { get; private set; }
        public float HoldSeconds { get; private set; }
        public int Stars { get; private set; }
        public bool TargetInZone { get; private set; }
        public int Attempts { get; private set; }
        public float LastResetMs { get; private set; }
        public string SolutionName { get; set; }
        public MissionResult Result { get; private set; }

        public event Action<MissionState> StateChanged;

        public void Reset()
        {
            State = MissionState.Running;
            FailReasonKind = FailReason.None;
            Elapsed = 0f;
            HoldSeconds = 0f;
            Stars = 0;
            TargetInZone = false;
            if (Target != null)
            {
                Target.ParkingBrake = false;
            }
            Result = null;
            Attempts++;
            if (StateChanged != null)
            {
                StateChanged(State);
            }
        }

        public MissionResult CurrentResult()
        {
            DamageMonitor td = Target != null ? Target.GetComponent<DamageMonitor>() : null;
            DamageMonitor rd = Truck != null ? Truck.GetComponent<DamageMonitor>() : null;
            return new MissionResult
            {
                levelId = Level != null ? Level.id : "",
                state = State.ToString(),
                failReason = FailReasonKind.ToString(),
                elapsedSec = Elapsed,
                stars = Stars,
                toolsUsed = Build != null ? Build.ToolsUsed : 0,
                targetDamage = td != null ? td.Damage : 0f,
                truckDamage = rd != null ? rd.Damage : 0f,
                peakTensionN = Winch != null ? Winch.PeakTension : 0f,
                solution = SolutionName
            };
        }

        void FixedUpdate()
        {
            if (RwSim.Manual)
            {
                return;
            }
            Step(Time.fixedDeltaTime);
        }

        public void Step(float dt)
        {
            if (State != MissionState.Running || Level == null || Target == null)
            {
                return;
            }
            Elapsed += dt;

            Rigidbody tb = Target.Body;
            if (tb.position.y < Level.failY)
            {
                Lose(FailReason.TargetFell);
                return;
            }
            if (Truck != null && Truck.Body != null && Truck.Body.position.y < Level.failY)
            {
                Lose(FailReason.TruckFell);
                return;
            }

            TargetInZone = IsInSafeZone(Target);
            // Once the car is wholly in the zone it is where it belongs: the winch stops pulling (see the
            // winch's PullBlocked) and the crew puts its parking brake on, so it does not roll on through
            // the zone and out the far side (measured: 6.4 m of free rolling from walking pace).
            Target.ParkingBrake = TargetInZone;
            bool upright = Vector3.Dot(tb.rotation * Vector3.up, Vector3.up) > 0.85f;
            bool atRest = Target.Speed < Level.restSpeedMax && Target.Body.angularVelocity.magnitude < Level.restSpinMax;
            if (TargetInZone && upright && atRest)
            {
                HoldSeconds += dt;
                if (HoldSeconds >= Level.winHoldTime)
                {
                    Win();
                }
            }
            else
            {
                HoldSeconds = Mathf.Max(0f, HoldSeconds - dt * 2f);
            }
        }

        public bool IsInSafeZone(VehiclePhysics v)
        {
            if (v == null || Level == null)
            {
                return false;
            }
            BoxData z = Level.safeZone;
            Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0f, z.yaw, 0f));
            Vector3 c = z.Center;
            Vector3 half = z.Size * 0.5f;
            for (int i = 0; i < v.Wheels.Count; i++)
            {
                Vector3 p = v.WheelWorldPosition(i);
                Vector3 l = inv * (p - c);
                if (Mathf.Abs(l.x) > half.x || Mathf.Abs(l.z) > half.z || p.y < c.y - 0.6f || p.y > c.y + 1.4f)
                {
                    return false;
                }
            }
            return v.Wheels.Count > 0;
        }

        private void Win()
        {
            State = MissionState.Won;
            Stars = 1;
            StarGoals g = Level.stars;
            if (Build != null && Build.ToolsUsed <= g.leanGearMaxTools)
            {
                Stars++;
            }
            DamageMonitor td = Target.GetComponent<DamageMonitor>();
            DamageMonitor rd = Truck != null ? Truck.GetComponent<DamageMonitor>() : null;
            float dmg = (td != null ? td.Damage : 0f) + (rd != null ? rd.Damage : 0f);
            if (dmg < g.zeroDamageBelow)
            {
                Stars++;
            }
            Result = CurrentResult();
            Debug.Log("[Mission] WON " + Level.id + " stars=" + Stars + " t=" + Elapsed.ToString("0.0") + "s tools="
                      + (Build != null ? Build.ToolsUsed : 0) + " damage=" + dmg.ToString("0.000"));
            if (StateChanged != null)
            {
                StateChanged(State);
            }
        }

        private void Lose(FailReason reason)
        {
            State = MissionState.Lost;
            FailReasonKind = reason;
            Result = CurrentResult();
            Debug.Log("[Mission] LOST " + Level.id + " reason=" + reason + " t=" + Elapsed.ToString("0.0") + "s");
            if (StateChanged != null)
            {
                StateChanged(State);
            }
        }
    }
}
