using UnityEngine;

namespace RescueWorks
{
    public enum CableNodeKind
    {
        Winch,
        Hook,
        AnchorAttach,
        PulleySheave,
        PulleyAttach
    }

    /// <summary>
    /// A point a cable can start at, pass through or end at. Lives on the kit prefab's
    /// functional nodes (winch_exit, tow_*, attach, sheave) so the art interface is preserved.
    /// </summary>
    public sealed class CableNode : MonoBehaviour
    {
        public CableNodeKind kind;
        public string displayName;
        /// <summary>Stable name used by level solutions and tests, e.g. "winch", "target:rear".</summary>
        public string nodeId;
        /// <summary>The placed tool this node belongs to (null for vehicles and level fixtures).</summary>
        public Placeable owner;

        [System.NonSerialized] public Rigidbody body;
        /// <summary>The vehicle this node rides on, if any (the cable reports its pull to it).</summary>
        [System.NonSerialized] public VehiclePhysics vehicle;
        /// <summary>Set on the winch exit node so a line starting there is powered.</summary>
        [System.NonSerialized] public WinchSystem winch;

        private Vector3 _localPos;

        /// <summary>Position from the physics pose (reliable while stepping manually; never a frame stale).</summary>
        public Vector3 WorldPosition => body != null ? body.position + body.rotation * _localPos : transform.position;

        /// <summary>Position of the rendered transform (for drawing only).</summary>
        public Vector3 VisualPosition => transform.position;

        public Vector3 WorldVelocity => body != null ? body.GetPointVelocity(WorldPosition) : Vector3.zero;

        public bool IsDynamic => body != null;

        /// <summary>A cable may terminate here (hooks, anchor eyes). Sheaves are pass-through.</summary>
        public bool IsEndCap => kind == CableNodeKind.Hook || kind == CableNodeKind.AnchorAttach;

        public void Initialise(CableNodeKind nodeKind, string id, string label)
        {
            kind = nodeKind;
            nodeId = id;
            displayName = label;
            ResolveBody();
        }

        public void ResolveBody()
        {
            body = GetComponentInParent<Rigidbody>();
            if (body != null)
            {
                _localPos = body.transform.InverseTransformPoint(transform.position);
                vehicle = body.GetComponent<VehiclePhysics>();
            }
        }
    }
}
