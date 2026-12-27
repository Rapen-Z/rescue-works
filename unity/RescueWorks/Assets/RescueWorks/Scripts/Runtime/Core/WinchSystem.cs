using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// Winch states (task T03). The line is only shortened in <see cref="Retracting"/>;
    /// <see cref="Overload"/> is a drum that is asked to pull but cannot turn because the line is
    /// already at the rated pull. That warns first and lets go of the line if it lasts.
    /// </summary>
    public enum WinchState
    {
        /// <summary>No line on the drum.</summary>
        Detached,
        /// <summary>Line rigged, drum not turning (also while the pull is blocked because the car has reached the safe zone).</summary>
        Attached,
        /// <summary>Winding in, below the overload threshold.</summary>
        Retracting,
        /// <summary>Paying out.</summary>
        PayingOut,
        /// <summary>Asked to wind in, at the rated pull, drum stopped for longer than <see cref="WinchSystem.OverloadWarnSeconds"/>.</summary>
        Overload
    }

    /// <summary>The truck's powered winch: owns the active cable and controls its spool length.</summary>
    public sealed class WinchSystem : MonoBehaviour
    {
        public VehiclePhysics Vehicle;
        public CableNode Node;
        public Transform Drum;

        public CableLink Link { get; private set; }
        public float MaxRopeLength = 40f;
        /// <summary>Rated pull (N). The line's tension is clamped to it and the drum stalls when it is reached.</summary>
        public float MaxTension = 32000f;
        /// <summary>Drum speed (m/s) at the rated pull: a load that needs the full pull only moves this fast.</summary>
        public float InSpeed = 0.3f;
        /// <summary>Drum speed (m/s) on a slack line (design seed <c>winch_speed_mps</c>).</summary>
        public float UnloadedSpeed = 1.5f;
        public float OutSpeed = 1.2f;
        /// <summary>Share of the rated pull from which the HUD warns (design seed <c>tension_warn_fraction</c>).</summary>
        public float WarnFraction = 0.75f;
        /// <summary>Share of the rated pull from which a load that does not come along counts as stuck.</summary>
        public float StallFraction = 0.95f;
        /// <summary>
        /// The load counts as stuck when the path through the nodes does not get shorter faster than
        /// this (m/s). A load that really yields follows the drum at the rated speed (0.3 m/s); a car
        /// scraping along an obstacle under the rated pull manages 3 to 7 cm/s, which is not a rescue.
        /// </summary>
        public float StuckSpeed = 0.1f;
        /// <summary>
        /// Hysteresis: a stall that has begun goes on while the load stays within this of the stall
        /// level (the tension of a scraping load flickers a few per cent around the rated pull).
        /// </summary>
        public float StallHysteresis = 0.1f;
        /// <summary>Seconds of stall before the winch reports an overload.</summary>
        public float OverloadWarnSeconds = 0.35f;
        /// <summary>Seconds of stall under a held reel-in command before the winch lets go of the line.</summary>
        public float OverloadReleaseSeconds = 4f;
        /// <summary>Held input flags, written by the player controller or tests.</summary>
        public bool ReelIn;
        public bool ReelOut;
        /// <summary>
        /// Set by the game: while this returns true the winch holds its spool instead of pulling, however
        /// long the reel-in key is held (the car has reached the safe zone; defect D-BAL-1).
        /// </summary>
        public Func<bool> PullBlocked;

        /// <summary>
        /// Where the winch is, from its line and the last inputs it was given:
        /// Detached (no line), Attached (holding), Retracting, PayingOut, or Overload (asked to pull, stalled past the warning time).
        /// </summary>
        public WinchState State
        {
            get
            {
                if (Link == null)
                {
                    return WinchState.Detached;
                }
                if (_reeling)
                {
                    return IsOverloaded ? WinchState.Overload : WinchState.Retracting;
                }
                return _paying ? WinchState.PayingOut : WinchState.Attached;
            }
        }
        private bool _reeling, _paying;
        public float Tension => Link != null ? Link.Tension : 0f;
        public float PeakTension { get; private set; }
        /// <summary>
        /// Reeling is asked for, the line is at the rated pull and the load is not coming: the drum holds
        /// the spool instead of winding in rope that cannot come in.
        /// </summary>
        public bool IsStalled { get; private set; }
        /// <summary>How long the stall has lasted (falls twice as fast once the drum turns again).</summary>
        public float StallSeconds { get; private set; }
        /// <summary>The stall lasted longer than <see cref="OverloadWarnSeconds"/>: the overload warning.</summary>
        public bool IsOverloaded => StallSeconds > OverloadWarnSeconds;
        /// <summary>Seconds until the winch lets go of the line; zero without a stall.</summary>
        public float ReleaseCountdown => IsStalled ? Mathf.Max(0f, OverloadReleaseSeconds - StallSeconds) : 0f;
        /// <summary>The line has carried at least <see cref="WarnFraction"/> of the rated pull for a moment.</summary>
        public bool IsWarning { get; private set; }
        /// <summary>Drum surface speed over the last step in m/s: negative winding in, positive paying out, zero when stalled.</summary>
        public float DrumSpeed { get; private set; }
        /// <summary>How many times the overload cut-out has let go of the line.</summary>
        public int OverloadReleases { get; private set; }
        /// <summary>Raised when the overload cut-out lets go of the line, just before the line is detached.</summary>
        public event Action<WinchSystem> OverloadReleased;

        public float SpoolLength => Link != null ? Link.SpoolLength : 0f;
        public bool HasRope => Link != null;

        /// <summary>The load has to stay above the warning level this long before the HUD warns (the snatch at the start of a pull does not count).</summary>
        private const float WarnHoldSeconds = 0.25f;
        private float _warnFor;
        /// <summary>Path length through the nodes as it was at the end of the step before the last one.</summary>
        private float _pathBefore;

        void Awake()
        {
            if (Vehicle == null)
            {
                Vehicle = GetComponent<VehiclePhysics>();
            }
        }

        public CableLink Attach(IList<CableNode> nodes)
        {
            float length;
            string reason;
            if (!CableLink.IsValidPath(nodes, MaxRopeLength, out length, out reason))
            {
                Debug.LogWarning("[Winch] Cannot attach: " + reason);
                return null;
            }
            Detach();
            var go = new GameObject("WinchLine");
            go.transform.SetParent(transform, false);
            Link = go.AddComponent<CableLink>();
            Link.Configure(nodes, this, MaxRopeLength, MaxTension);
            PeakTension = 0f;
            ClearOverload();
            _pathBefore = Link.PathLength;
            return Link;
        }

        public void Detach()
        {
            if (Link != null)
            {
                Link.Release();
                Destroy(Link.gameObject);
                Link = null;
            }
            ClearOverload();
        }

        void FixedUpdate()
        {
            if (RwSim.Manual)
            {
                return;
            }
            Step(Time.fixedDeltaTime);
        }

        public void ResetPeak()
        {
            PeakTension = 0f;
            ClearOverload();
            if (Link != null)
            {
                Link.ResetPeak();
            }
        }

        /// <summary>Back to a line at rest: no stall, no warning, drum and inputs cleared (also what a retry does).</summary>
        private void ClearOverload()
        {
            IsStalled = false;
            StallSeconds = 0f;
            IsWarning = false;
            _warnFor = 0f;
            DrumSpeed = 0f;
            _reeling = _paying = false;
        }

        public void Step(float dt)
        {
            if (Link == null)
            {
                IsStalled = false;
                StallSeconds = 0f;
                DrumSpeed = 0f;
                _reeling = _paying = false;
                return;
            }
            bool reel = ReelIn && !ReelOut && (PullBlocked == null || !PullBlocked());
            bool pay = ReelOut && !ReelIn;
            _reeling = reel;
            _paying = pay;
            float before = Link.SpoolLength;
            float load = Link.LoadRatio;
            // The drum spools fast on slack and slows as the load approaches its rated pull. A winch cannot
            // pull harder than that, so when the load is stuck - the line is at the rated pull and the path
            // through the nodes is not getting any shorter - the drum stands still instead of winding in
            // rope that cannot come in (defect D-PHYS-1). A load that yields is followed at its rated speed.
            float stallLevel = IsStalled ? StallFraction - StallHysteresis : StallFraction;
            bool stuck = load >= stallLevel && Link.PathLength > _pathBefore - StuckSpeed * dt;
            if (reel && !stuck)
            {
                Link.SetSpoolLength(before - ReelSpeed(load) * dt);
            }
            else if (pay)
            {
                Link.SetSpoolLength(Mathf.Min(MaxRopeLength, before + OutSpeed * dt));
            }
            DrumSpeed = (Link.SpoolLength - before) / dt;
            Link.PhysicsStep(dt);
            if (Link.Tension > PeakTension)
            {
                PeakTension = Link.Tension;
            }
            load = Link.LoadRatio;
            IsStalled = reel && stuck;
            StallSeconds = IsStalled ? StallSeconds + dt : Mathf.Max(0f, StallSeconds - dt * 2f);
            _warnFor = load >= WarnFraction ? _warnFor + dt : Mathf.Max(0f, _warnFor - dt * 2f);
            IsWarning = _warnFor > WarnHoldSeconds;
            _pathBefore = Link.PathLength;
            if (IsStalled && StallSeconds >= OverloadReleaseSeconds)
            {
                ReleaseOnOverload();
            }
        }

        /// <summary>Spool speed for a given fraction of the rated pull (0 = slack .. 1 = rated).</summary>
        public float ReelSpeed(float loadRatio)
        {
            float t = Mathf.Clamp01(loadRatio / 0.9f);
            return Mathf.Lerp(UnloadedSpeed, InSpeed, t * t);
        }

        /// <summary>
        /// The overload cut-out: the drum was asked to pull at the rated pull for
        /// <see cref="OverloadReleaseSeconds"/> without turning. The winch lets go of the line; whoever
        /// keeps records of it is told first, so nothing is left pointing at it.
        /// </summary>
        private void ReleaseOnOverload()
        {
            OverloadReleases++;
            IsStalled = false;
            StallSeconds = 0f;
            DrumSpeed = 0f;
            _reeling = _paying = false;
            Debug.Log("[Winch] overload cut-out: line released after " + OverloadReleaseSeconds.ToString("0.0") + " s at the rated pull ("
                      + (MaxTension / 1000f).ToString("0") + " kN)");
            if (OverloadReleased != null)
            {
                OverloadReleased(this);
            }
            Detach();
        }

        void Update()
        {
            if (Drum == null || Link == null)
            {
                return;
            }
            if (Mathf.Abs(DrumSpeed) > 0.001f)
            {
                Drum.Rotate(Vector3.right, DrumSpeed / 0.11f * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
            }
        }
    }
}
