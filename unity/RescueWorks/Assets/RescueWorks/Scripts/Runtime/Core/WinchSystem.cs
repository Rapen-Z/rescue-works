using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>The truck's powered winch: owns the active cable and controls its spool length.</summary>
    public sealed class WinchSystem : MonoBehaviour
    {
        public VehiclePhysics Vehicle;
        public CableNode Node;
        public Transform Drum;

        public CableLink Link { get; private set; }
        public float MaxRopeLength = 40f;
        public float MaxTension = 32000f;
        /// <summary>Spool speed (m/s) at the rated pull: a stalled or maximum load only creeps.</summary>
        public float InSpeed = 0.3f;
        /// <summary>Spool speed (m/s) on a slack line.</summary>
        public float UnloadedSpeed = 2.0f;
        public float OutSpeed = 1.2f;
        /// <summary>Held input flags, written by the player controller or tests.</summary>
        public bool ReelIn;
        public bool ReelOut;

        public float Tension => Link != null ? Link.Tension : 0f;
        public float PeakTension { get; private set; }
        public float OverloadSeconds { get; private set; }
        public bool IsOverloaded => OverloadSeconds > 0.35f;
        public float SpoolLength => Link != null ? Link.SpoolLength : 0f;
        public bool HasRope => Link != null;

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
            OverloadSeconds = 0f;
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
            OverloadSeconds = 0f;
            if (Link != null)
            {
                Link.ResetPeak();
            }
        }

        public void Step(float dt)
        {
            if (Link == null)
            {
                return;
            }
            if (ReelIn && !ReelOut)
            {
                // a winch spools fast on slack and slows as the load approaches its rated pull
                Link.SetSpoolLength(Link.SpoolLength - ReelSpeed(Link.LoadRatio) * dt);
            }
            else if (ReelOut && !ReelIn)
            {
                Link.SetSpoolLength(Mathf.Min(MaxRopeLength, Link.SpoolLength + OutSpeed * dt));
            }
            Link.PhysicsStep(dt);
            if (Link.Tension > PeakTension)
            {
                PeakTension = Link.Tension;
            }
            OverloadSeconds = Link.LoadRatio >= 0.9f ? OverloadSeconds + dt : Mathf.Max(0f, OverloadSeconds - dt * 2f);
        }

        /// <summary>Spool speed for a given fraction of the rated pull (0 = slack .. 1 = rated).</summary>
        public float ReelSpeed(float loadRatio)
        {
            float t = Mathf.Clamp01(loadRatio / 0.9f);
            return Mathf.Lerp(UnloadedSpeed, InSpeed, t * t);
        }

        void Update()
        {
            if (Drum == null || Link == null)
            {
                return;
            }
            float spin = 0f;
            if (ReelIn && !ReelOut)
            {
                spin = -ReelSpeed(Link.LoadRatio);
            }
            else if (ReelOut && !ReelIn)
            {
                spin = OutSpeed;
            }
            if (Mathf.Abs(spin) > 0.001f)
            {
                Drum.Rotate(Vector3.right, spin / 0.11f * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
            }
        }
    }
}
