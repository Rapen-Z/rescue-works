using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// One physical cable running through an ordered list of <see cref="CableNode"/>s.
    /// The rope is inextensible up to the paid-out spool length: when the path through the
    /// nodes is longer than the spool, a stiff damped spring produces a tension that is the
    /// same along the whole rope. Every dynamic node receives the vector sum of the pulls of
    /// the segments it joins, so a pulley genuinely redirects the force (and its mount takes
    /// the resultant). Between two nodes the rope also rides over static geometry (cliff lips,
    /// guard rails): it follows the upper convex hull of whatever pokes above the straight
    /// chord, which bends the pull exactly where a real rope would touch the rock.
    /// The LineRenderer only draws what this constraint computed.
    /// </summary>
    public sealed class CableLink : MonoBehaviour
    {
        public const int PointsPerSegment = 12;
        public const float RopeClearance = 0.035f;

        public readonly List<CableNode> Nodes = new List<CableNode>();
        public WinchSystem Winch;

        public float SpoolLength { get; private set; }
        public float PathLength { get; private set; }
        public float Tension { get; private set; }
        public float PeakTension { get; private set; }
        public int ContactCount { get; private set; }

        public void ResetPeak()
        {
            PeakTension = 0f;
        }

        public float MaxTension = 32000f;
        public float Stiffness = 260000f;
        public float Damping = 16000f;

        public float Slack => SpoolLength - PathLength;
        public bool IsTaut => Slack <= 0.001f && Tension > 0f;
        public float LoadRatio => Tension / Mathf.Max(1f, MaxTension);

        private readonly List<Vector3> _pos = new List<Vector3>();
        private readonly List<Vector3> _vel = new List<Vector3>();
        private readonly List<Vector3> _dirIn = new List<Vector3>();
        private readonly List<Vector3> _dirOut = new List<Vector3>();
        private readonly List<Vector3> _force = new List<Vector3>();
        private readonly List<Vector3> _scratch = new List<Vector3>(96);
        private readonly List<RopePoint> _hull = new List<RopePoint>(96);
        private readonly List<Vector3> _draw = new List<Vector3>(256);
        private LineRenderer _line;
        private Material _lineMaterial;
        private int _contactMask;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private struct RopePoint
        {
            public float t, y;
            public Vector3 p;
        }

        public static bool IsValidPath(IList<CableNode> nodes, float maxLength, out float length, out string reason)
        {
            length = 0f;
            reason = "";
            if (nodes == null || nodes.Count < 2)
            {
                reason = "Pick a start point and an end point";
                return false;
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] == null)
                {
                    reason = "A connection point is missing";
                    return false;
                }
                for (int j = i + 1; j < nodes.Count; j++)
                {
                    if (nodes[i] == nodes[j])
                    {
                        reason = "The line cannot pass the same point twice";
                        return false;
                    }
                }
                if (i > 0)
                {
                    length += Vector3.Distance(nodes[i - 1].WorldPosition, nodes[i].WorldPosition);
                }
            }
            if (length < 1f)
            {
                reason = "Too short";
                return false;
            }
            if (!nodes[nodes.Count - 1].IsEndCap)
            {
                reason = "End the line on a tow hook or an anchor";
                return false;
            }
            if (length > maxLength)
            {
                reason = "Not enough cable (" + length.ToString("0") + " m needed)";
                return false;
            }
            return true;
        }

        public void Configure(IList<CableNode> nodes, WinchSystem winch, float maxLength, float maxTension)
        {
            Nodes.Clear();
            foreach (var n in nodes)
            {
                Nodes.Add(n);
            }
            Winch = winch;
            MaxTension = maxTension;
            Tension = 0f;
            PeakTension = 0f;
            SpoolLength = 0f;
            _contactMask = RwResources.Mask("Ground", "Prop");
            foreach (var n in Nodes)
            {
                n.ResolveBody();
            }
            int contacts;
            PathLength = ComputePathLength(out contacts);
            ContactCount = contacts;
            SpoolLength = Mathf.Min(maxLength, PathLength + 0.6f);
            EnsureLine();
            UpdateVisual();
        }

        public void SetSpoolLength(float length)
        {
            SpoolLength = Mathf.Max(1.5f, length);
        }

        /// <summary>
        /// Pays the rope out for the nodes' current positions, as if the line had just been rigged:
        /// the spool holds the path plus its usual slack and the tension is zero.
        /// </summary>
        /// <returns>False when the points no longer make a valid line (missing, too short, too long);
        /// <paramref name="reason"/> then says why, in the build system's wording.</returns>
        public bool Reslack(float maxLength, out string reason)
        {
            float straight;
            if (!IsValidPath(Nodes, maxLength, out straight, out reason))
            {
                return false;
            }
            int contacts;
            PathLength = ComputePathLength(out contacts);
            if (PathLength > maxLength)
            {
                reason = "Not enough cable (" + PathLength.ToString("0") + " m needed)";
                return false;
            }
            ContactCount = contacts;
            Tension = 0f;
            PeakTension = 0f;
            SpoolLength = Mathf.Min(maxLength, PathLength + 0.6f);
            UpdateVisual();
            return true;
        }

        /// <summary>Path length over static geometry (straight-line distance is only a lower bound).</summary>
        private float ComputePathLength(out int contacts)
        {
            float len = 0f;
            contacts = 0;
            for (int i = 1; i < Nodes.Count; i++)
            {
                _scratch.Clear();
                contacts += BuildSegmentPath(Nodes[i - 1].WorldPosition, Nodes[i].WorldPosition, _scratch, true);
                for (int k = 1; k < _scratch.Count; k++)
                {
                    len += Vector3.Distance(_scratch[k - 1], _scratch[k]);
                }
            }
            return len;
        }

        private static float Cross(ref RopePoint o, ref RopePoint a, ref RopePoint b)
        {
            return (a.t - o.t) * (b.y - o.y) - (a.y - o.y) * (b.t - o.t);
        }

        /// <summary>
        /// Fills <paramref name="output"/> with the rope polyline from a to b (inclusive).
        /// Static geometry that rises above the straight chord turns the rope: the rope
        /// follows the upper convex hull of the protruding surface points.
        /// </summary>
        private int BuildSegmentPath(Vector3 a, Vector3 b, List<Vector3> output, bool sample)
        {
            // the output always holds both ends, so a segment that touches nothing still has
            // its length counted and its two directions defined
            output.Clear();
            output.Add(a);
            output.Add(b);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (!sample || len < 1.0f || _contactMask == 0)
            {
                return 0;
            }
            int samples = Mathf.Clamp(Mathf.CeilToInt(len / 0.5f), 4, 80);
            _hull.Clear();
            _hull.Add(new RopePoint { t = 0f, y = a.y, p = a });
            // Cast from above the higher endpoint. A ray started on the chord would begin inside any
            // obstacle the chord cuts through (a guard rail box, the cliff lip), pass its back faces
            // and miss it, letting the rope cut straight through instead of riding over the top.
            float ceiling = Mathf.Max(a.y, b.y) + 3f;
            for (int i = 1; i < samples; i++)
            {
                float t = (float)i / samples;
                Vector3 c = a + d * t;
                RaycastHit hit;
                Vector3 origin = new Vector3(c.x, ceiling, c.z);
                if (!Physics.Raycast(origin, Vector3.down, out hit, 80f, _contactMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }
                // cones and crates are loose objects, not rock: the rope does not bend over them
                if (hit.rigidbody != null)
                {
                    continue;
                }
                float top = hit.point.y + RopeClearance;
                if (top <= c.y)
                {
                    continue;
                }
                PushHull(new RopePoint { t = t, y = top, p = new Vector3(c.x, top, c.z) });
            }
            PushHull(new RopePoint { t = 1f, y = b.y, p = b });
            if (_hull.Count <= 2)
            {
                return 0;
            }
            for (int i = 1; i < _hull.Count - 1; i++)
            {
                output.Insert(output.Count - 1, _hull[i].p);
            }
            return _hull.Count - 2;
        }

        private void PushHull(RopePoint pt)
        {
            // upper hull traversed left to right keeps right turns: pop while the turn is left or flat
            while (_hull.Count >= 2)
            {
                RopePoint o = _hull[_hull.Count - 2], a = _hull[_hull.Count - 1];
                if (Cross(ref o, ref a, ref pt) < 0f)
                {
                    break;
                }
                _hull.RemoveAt(_hull.Count - 1);
            }
            _hull.Add(pt);
        }

        /// <summary>Compute rope state and apply forces. Call before Physics.Simulate in tests.</summary>
        public void PhysicsStep(float dt)
        {
            int n = Nodes.Count;
            ContactCount = 0;
            _force.Clear();
            if (n < 2 || !NodesAlive)
            {
                Tension = 0f;
                return;
            }
            _pos.Clear();
            _vel.Clear();
            _dirIn.Clear();
            _dirOut.Clear();
            _force.Clear();
            for (int i = 0; i < n; i++)
            {
                _pos.Add(Nodes[i].WorldPosition);
                _vel.Add(Nodes[i].WorldVelocity);
                _force.Add(Vector3.zero);
            }
            // degenerate (zero-length) segments take the direction of the rope as a whole
            Vector3 overall = _pos[n - 1] - _pos[0];
            Vector3 fallback = overall.sqrMagnitude > 1e-10f ? overall.normalized : Vector3.forward;
            float len = 0f, lenDot = 0f;
            for (int i = 0; i < n - 1; i++)
            {
                _scratch.Clear();
                ContactCount += BuildSegmentPath(_pos[i], _pos[i + 1], _scratch, true);
                Vector3 first = _scratch[1] - _scratch[0];
                Vector3 last = _scratch[_scratch.Count - 1] - _scratch[_scratch.Count - 2];
                _dirIn.Add(first.sqrMagnitude > 1e-10f ? first.normalized : fallback);
                _dirOut.Add(last.sqrMagnitude > 1e-10f ? last.normalized : fallback);
                for (int k = 1; k < _scratch.Count; k++)
                {
                    len += Vector3.Distance(_scratch[k - 1], _scratch[k]);
                }
                // static contact points have zero velocity, so only the end velocities matter
                lenDot += Vector3.Dot(_dirOut[i], _vel[i + 1]) - Vector3.Dot(_dirIn[i], _vel[i]);
            }
            PathLength = len;

            float stretch = len - SpoolLength;
            if (stretch <= 0f)
            {
                Tension = 0f;
                return;
            }
            float raw = Stiffness * stretch + Damping * lenDot;
            Tension = Mathf.Clamp(raw, 0f, MaxTension);
            if (Tension <= 0f)
            {
                return;
            }
            if (Tension > PeakTension)
            {
                PeakTension = Tension;
            }
            for (int i = 0; i < n; i++)
            {
                Rigidbody body = Nodes[i].body;
                if (body == null)
                {
                    continue;
                }
                Vector3 force = Vector3.zero;
                if (i > 0)
                {
                    force -= Tension * _dirOut[i - 1];
                }
                if (i < n - 1)
                {
                    force += Tension * _dirIn[i];
                }
                // a load that has been sitting still is asleep; the pull has to wake it or it never moves
                if (body.IsSleeping())
                {
                    body.WakeUp();
                }
                body.AddForceAtPosition(force, _pos[i], ForceMode.Force);
                _force[i] = force;
                // the vehicle uses it only to start a towed car's wheels rolling (see VehiclePhysics.TowRollAssist)
                if (Nodes[i].vehicle != null)
                {
                    Nodes[i].vehicle.CablePull += force;
                }
            }
        }

        /// <summary>
        /// Unit vector along which the last physics step pulled the rope away from node
        /// <paramref name="segment"/> toward the next node (zero when the line has not been stepped).
        /// </summary>
        public Vector3 SegmentDirection(int segment)
        {
            return segment >= 0 && segment < _dirIn.Count ? _dirIn[segment] : Vector3.zero;
        }

        /// <summary>Force the last physics step applied at <paramref name="node"/> (zero when it carries none).</summary>
        public Vector3 ForceOn(CableNode node)
        {
            int i = Nodes.IndexOf(node);
            return i >= 0 && i < _force.Count ? _force[i] : Vector3.zero;
        }

        private void EnsureLine()
        {
            if (_line != null)
            {
                return;
            }
            _line = gameObject.AddComponent<LineRenderer>();
            Material baseMat = RwResources.Kit != null ? RwResources.Kit.ropeMaterial : null;
            _lineMaterial = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
            _line.material = _lineMaterial;
            _line.useWorldSpace = true;
            _line.alignment = LineAlignment.View;
            _line.numCapVertices = 2;
            _line.numCornerVertices = 3;
            _line.startWidth = 0.055f;
            _line.endWidth = 0.055f;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.positionCount = 0;
        }

        /// <summary>Draw the rope: over contacts when it touches geometry, sagging in proportion to slack otherwise.</summary>
        public void UpdateVisual()
        {
            if (_line == null || Nodes.Count < 2 || !NodesAlive)
            {
                return;
            }
            float slack = Mathf.Max(0f, Slack);
            float len = Mathf.Max(0.01f, PathLength);
            _draw.Clear();
            for (int s = 0; s < Nodes.Count - 1; s++)
            {
                Vector3 a = Nodes[s].VisualPosition;
                Vector3 b = Nodes[s + 1].VisualPosition;
                _scratch.Clear();
                int contacts = BuildSegmentPath(a, b, _scratch, true);
                if (contacts > 0 || slack < 0.01f)
                {
                    for (int k = 0; k < _scratch.Count; k++)
                    {
                        _draw.Add(_scratch[k]);
                    }
                }
                else
                {
                    float segLen = Vector3.Distance(a, b);
                    float segSlack = slack * (segLen / len);
                    float sag = Mathf.Min(Mathf.Sqrt(0.375f * segLen * segSlack), segLen * 0.4f);
                    for (int i = 0; i < PointsPerSegment; i++)
                    {
                        float t = i / (float)PointsPerSegment;
                        Vector3 p = Vector3.Lerp(a, b, t);
                        p.y -= sag * 4f * t * (1f - t);
                        _draw.Add(p);
                    }
                }
            }
            _draw.Add(Nodes[Nodes.Count - 1].VisualPosition);
            _line.positionCount = _draw.Count;
            _line.SetPositions(_draw.ToArray());

            float load = LoadRatio;
            Color c = Color.Lerp(new Color(0.20f, 0.24f, 0.28f), new Color(1f, 0.52f, 0.16f), Mathf.Clamp01((load - 0.55f) / 0.45f));
            if (load >= 0.98f)
            {
                c = new Color(0.92f, 0.25f, 0.18f);
            }
            if (_lineMaterial != null && _lineMaterial.HasProperty(BaseColorId))
            {
                _lineMaterial.SetColor(BaseColorId, c);
            }
            else if (_lineMaterial != null)
            {
                _lineMaterial.color = c;
            }
        }

        void LateUpdate()
        {
            UpdateVisual();
        }

        private bool NodesAlive
        {
            get
            {
                for (int i = 0; i < Nodes.Count; i++)
                {
                    if (Nodes[i] == null)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public void Release()
        {
            if (_lineMaterial != null)
            {
                Destroy(_lineMaterial);
            }
            if (_line != null)
            {
                Destroy(_line);
            }
            Nodes.Clear();
            Tension = 0f;
        }
    }
}
