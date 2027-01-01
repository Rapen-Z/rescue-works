using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    public static class ToolFactory
    {
        public static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
        }

        public static CableNode AddNode(Transform at, CableNodeKind kind, string id, string label, Placeable owner)
        {
            if (at == null)
            {
                Debug.LogError("[Tools] Functional node missing for " + id);
                return null;
            }
            CableNode node = at.GetComponent<CableNode>();
            if (node == null)
            {
                node = at.gameObject.AddComponent<CableNode>();
            }
            node.Initialise(kind, id, label);
            node.owner = owner;
            return node;
        }

        /// <summary>A solid box of a placed tool, in the prefab's own frame (centre and size in metres).</summary>
        public struct SolidBox
        {
            public readonly Vector3 centre, size;

            public SolidBox(Vector3 centre, Vector3 size)
            {
                this.centre = centre;
                this.size = size;
            }
        }

        /// <summary>
        /// What a placed anchor and the pulley on it are solid with. The kit's prefabs carry no collider
        /// (the importer leaves the tools without one), so until the owner's G1 feedback a vehicle drove
        /// straight through both. The boxes are added here when a tool is placed; the winch line takes no
        /// notice of them (it looks at the Ground and Prop layers only).
        /// </summary>
        public static readonly SolidBox AnchorPlate = new SolidBox(new Vector3(0f, 0.11f, 0f), new Vector3(0.52f, 0.22f, 0.52f));
        /// <summary>
        /// The anchor's post and eye, which the kit's box leaves out (it covers the base plate only): from
        /// the top of the plate to the top of the eye, as wide as the cap under the eye. The model has a
        /// 0.15 m post up to 0.65 m and a ring up to 0.93 m; a vehicle's underbody catches these.
        /// </summary>
        public static readonly SolidBox AnchorPost = new SolidBox(new Vector3(0f, 0.525f, 0f), new Vector3(0.40f, 0.81f, 0.40f));
        /// <summary>The pulley's block: the kit's own suggestion, from the ground to the eye it hangs from.</summary>
        public static readonly SolidBox PulleyBlock = new SolidBox(new Vector3(0f, 0.36f, 0f), new Vector3(0.37f, 0.72f, 0.38f));

        /// <summary>
        /// Turn a freshly instantiated kit tool prefab into a rigged placeable. A preview (the ghost under
        /// the pointer) gets the nodes but no collision: it must not block the checks the placement makes.
        /// </summary>
        public static Placeable Setup(GameObject go, ToolType type, int index, bool fixture, bool preview = false)
        {
            var p = go.AddComponent<Placeable>();
            p.type = type;
            p.index = index;
            p.isFixture = fixture;
            var list = new List<CableNode>();
            if (type == ToolType.Anchor)
            {
                list.Add(AddNode(FindDeep(go.transform, "attach"), CableNodeKind.AnchorAttach,
                    "anchor" + index + ":attach", "Anchor " + (index + 1), p));
            }
            else if (type == ToolType.Pulley)
            {
                list.Add(AddNode(FindDeep(go.transform, "sheave"), CableNodeKind.PulleySheave,
                    "pulley" + index + ":sheave", "Pulley " + (index + 1), p));
                list.Add(AddNode(FindDeep(go.transform, "attach"), CableNodeKind.PulleyAttach,
                    "pulley" + index + ":attach", "Pulley " + (index + 1) + " mount", p));
            }
            p.nodes = list.ToArray();
            if (!preview)
            {
                if (type == ToolType.Anchor)
                {
                    AddBox(go, AnchorPlate);
                    AddBox(go, AnchorPost);
                }
                else if (type == ToolType.Pulley)
                {
                    AddBox(go, PulleyBlock);
                }
            }
            p.CacheVisuals();
            return p;
        }

        private static BoxCollider AddBox(GameObject go, SolidBox box)
        {
            BoxCollider c = go.AddComponent<BoxCollider>();
            c.center = box.centre;
            c.size = box.size;
            return c;
        }

        /// <summary>The solid boxes a placed tool of this type is made of, outside-in: plate and post for an anchor, the block for a pulley.</summary>
        public static SolidBox[] BoxesOf(ToolType type)
        {
            if (type == ToolType.Anchor)
            {
                return new[] { AnchorPlate, AnchorPost };
            }
            return type == ToolType.Pulley ? new[] { PulleyBlock } : new SolidBox[0];
        }
    }

    public enum BuildTool
    {
        Link,
        Anchor,
        Pulley,
        Delete,
        Ramp
    }

    /// <summary>
    /// Engineering mode: place anchors, clip pulleys to them, route the winch line through
    /// connection points, undo. All actions are also exposed as plain methods so reference
    /// solutions and tests can drive the same code path the player uses.
    /// </summary>
    public sealed class BuildSystem : MonoBehaviour
    {
        public Camera ViewCamera;
        public LayerMask GroundMask;
        public BudgetData Budget = new BudgetData();
        /// <summary>Set by the UI so clicks on buttons never reach the world.</summary>
        public Func<bool> PointerOverUi;

        public bool Active { get; private set; }
        public BuildTool Tool { get; private set; }
        public string StatusMessage { get; private set; }
        public CableNode Hovered { get; private set; }
        public bool GhostShown { get; private set; }
        public bool GhostValid { get; private set; }
        public Vector3 GhostPosition { get; private set; }
        public string GhostReason { get; private set; }
        public Placeable HoveredTool { get; private set; }
        public IReadOnlyList<CableNode> Path => _path;
        public IReadOnlyList<Placeable> Tools => _tools;
        public IReadOnlyList<CableLink> Links => _links;
        public IReadOnlyList<CableNode> Nodes => _nodes;
        public int AnchorsLeft => Mathf.Max(0, Budget.anchor - CountPlaced(ToolType.Anchor));
        public int PulleysLeft => Mathf.Max(0, Budget.pulley - CountPlaced(ToolType.Pulley));
        public int RampsLeft => Mathf.Max(0, Budget.ramp - CountPlaced(ToolType.Ramp));
        public int RampsPlaced => CountPlaced(ToolType.Ramp);
        public int ToolsUsed => CountPlaced(ToolType.Anchor) + CountPlaced(ToolType.Pulley) + CountPlaced(ToolType.Ramp);
        /// <summary>How far round the ramp preview is turned (degrees); a right-click turns it by 15.</summary>
        public float RampYaw => _rampYaw;
        /// <summary>Size of the kit's modular ramp: 1.5 m wide, 2.7 m long, 0.65 m high.</summary>
        public const float RampWidth = 1.5f;
        public const float RampLength = 2.7f;
        public const float RampHeight = 0.65f;
        /// <summary>Air left around a ramp when the world is checked against it, so nothing touches it (metres).</summary>
        public const float RampAir = 0.05f;
        /// <summary>
        /// How much of the space over a ramp's footprint has to be clear: up to a truck's windscreen. The
        /// truck's body starts 0.83 m above the road and its wheels have no collision shape, so a check of
        /// the ramp's own height would let one be slid under a vehicle.
        /// </summary>
        public const float RampClearHeight = 2.4f;
        /// <summary>Steepest ground a ramp may be laid on (degrees): beyond this one end would hang or sink by more than 24 cm.</summary>
        public const float RampMaxSlopeDeg = 10f;
        private const float RampTurnDegrees = 15f;
        private static readonly Vector2 RampFootprint = new Vector2(RampWidth * 0.5f, RampLength * 0.5f);
        public bool HasPendingPath => _path.Count > 0;
        public bool CanUndo => _undo.Count > 0;

        public event Action Changed;

        private readonly List<Placeable> _tools = new List<Placeable>();
        private readonly List<CableLink> _links = new List<CableLink>();
        private readonly List<CableNode> _nodes = new List<CableNode>();
        private readonly List<CableNode> _path = new List<CableNode>();
        private readonly Stack<Action> _undo = new Stack<Action>();
        private readonly List<WinchSystem> _wired = new List<WinchSystem>();
        private int _anchorCount, _pulleyCount, _rampCount, _fixtureCount;
        private float _rampYaw;
        private Vector3 _rmbDown;
        private float _rmbDownAt = -10f;
        private readonly Collider[] _overlap = new Collider[32];
        private Placeable _ghost;
        private LineRenderer _previewLine;
        private int _obstructionMask;
        private int _toolLayer;
        private float _statusTimer;

        void Awake()
        {
            _obstructionMask = SafeMask("Vehicle", "Prop", "Default", "Tool");
            _toolLayer = LayerMask.NameToLayer("Tool");
        }

        private static int SafeMask(params string[] layers)
        {
            int mask = 0;
            foreach (var l in layers)
            {
                int idx = LayerMask.NameToLayer(l);
                if (idx >= 0)
                {
                    mask |= 1 << idx;
                }
            }
            return mask;
        }

        private int CountPlaced(ToolType type)
        {
            int n = 0;
            foreach (var t in _tools)
            {
                if (t != null && !t.isFixture && t.type == type)
                {
                    n++;
                }
            }
            return n;
        }

        public void SetActive(bool active)
        {
            if (Active == active)
            {
                return;
            }
            Active = active;
            CancelPath();
            DestroyGhost();
            Hovered = null;
            HoveredTool = null;
            if (active)
            {
                SetStatus(ToolHint(Tool));
            }
            NotifyChanged();
        }

        public static string ToolHint(BuildTool tool)
        {
            switch (tool)
            {
                case BuildTool.Anchor:
                    return "Anchor: click flat ground to plant it";
                case BuildTool.Pulley:
                    return "Pulley: click an anchor's eye to clip it on";
                case BuildTool.Delete:
                    return "Remove: click a placed tool or the line";
                case BuildTool.Ramp:
                    return "Ramp: click flat ground to lay it; right-click turns it; two side by side take the truck";
                default:
                    return "Winch line: click the winch, optional pulleys, then a tow hook";
            }
        }

        public void SelectTool(BuildTool tool)
        {
            Tool = tool;
            CancelPath();
            DestroyGhost();
            if (Active)
            {
                SetStatus(ToolHint(tool));
                NotifyChanged();
            }
        }

        public void SetStatus(string message)
        {
            StatusMessage = message ?? "";
            _statusTimer = 3.5f;
        }

        public void NotifyChanged()
        {
            if (Changed != null)
            {
                Changed();
            }
        }

        public void RegisterNode(CableNode node)
        {
            if (node != null && !_nodes.Contains(node))
            {
                _nodes.Add(node);
            }
        }

        public void UnregisterNode(CableNode node)
        {
            if (node != null)
            {
                _nodes.Remove(node);
                _path.Remove(node);
            }
        }

        public CableNode FindNode(string id)
        {
            foreach (var n in _nodes)
            {
                if (n != null && n.nodeId == id)
                {
                    return n;
                }
            }
            return null;
        }

        // ---------------------------------------------------------------- placement

        /// <summary>Place a ground anchor on the first ground surface under the world point.</summary>
        public Placeable PlaceAnchorAt(Vector3 over, float yawDeg)
        {
            RaycastHit hit;
            Vector3 pos = over;
            if (Physics.Raycast(over + Vector3.up * 3f, Vector3.down, out hit, 12f, GroundMask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point;
            }
            return PlaceAnchor(pos, yawDeg);
        }

        public Placeable PlaceAnchor(Vector3 position, float yawDeg)
        {
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab("rw_ground_anchor") : null;
            if (prefab == null)
            {
                Debug.LogError("[Build] rw_ground_anchor prefab missing from KitLibrary");
                return null;
            }
            var go = Instantiate(prefab, position, Quaternion.Euler(0f, yawDeg, 0f));
            go.name = "Anchor" + _anchorCount;
            ApplyLayer(go, _toolLayer);
            Placeable p = ToolFactory.Setup(go, ToolType.Anchor, _anchorCount, false);
            _anchorCount++;
            p.transform.SetParent(transform, true);
            _tools.Add(p);
            foreach (var n in p.nodes)
            {
                RegisterNode(n);
            }
            Placeable placed = p;
            _undo.Push(() => RemoveTool(placed, false));
            SetStatus("Anchor planted");
            NotifyChanged();
            return p;
        }

        /// <summary>A ground anchor that belongs to the level (not counted against the budget).</summary>
        public Placeable PlaceFixtureAnchor(Vector3 position, float yawDeg, string prefabId)
        {
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab(prefabId) : null;
            if (prefab == null)
            {
                return null;
            }
            var go = Instantiate(prefab, position, Quaternion.Euler(0f, yawDeg, 0f));
            go.name = "AnchorFixture" + _fixtureCount;
            ApplyLayer(go, _toolLayer);
            Placeable p = ToolFactory.Setup(go, ToolType.Anchor, 1000 + _fixtureCount, true);
            _fixtureCount++;
            p.transform.SetParent(transform, true);
            _tools.Add(p);
            foreach (var n in p.nodes)
            {
                RegisterNode(n);
            }
            return p;
        }

        /// <summary>Clip a pulley onto an anchor's eye.</summary>
        public Placeable AttachPulley(CableNode anchorAttach)
        {
            Placeable anchor = anchorAttach != null ? anchorAttach.owner : null;
            if (anchor == null || anchor.type != ToolType.Anchor || anchor.mounted != null)
            {
                return null;
            }
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab("rw_pulley") : null;
            if (prefab == null)
            {
                Debug.LogError("[Build] rw_pulley prefab missing from KitLibrary");
                return null;
            }
            var go = Instantiate(prefab);
            go.name = "Pulley" + _pulleyCount;
            Placeable p = ToolFactory.Setup(go, ToolType.Pulley, _pulleyCount, false);
            _pulleyCount++;
            ApplyLayer(go, _toolLayer);
            p.transform.SetParent(anchor.transform, false);
            Transform mount = p.nodes[1] != null ? p.nodes[1].transform : p.transform;
            p.transform.localPosition = anchorAttach.transform.localPosition - mount.localPosition;
            p.transform.localRotation = Quaternion.identity;
            p.mountedOn = anchor;
            anchor.mounted = p;
            _tools.Add(p);
            foreach (var n in p.nodes)
            {
                RegisterNode(n);
            }
            Placeable placed = p;
            _undo.Push(() => RemoveTool(placed, false));
            SetStatus("Pulley clipped to " + anchor.name);
            NotifyChanged();
            return p;
        }

        private static void ApplyLayer(GameObject go, int layer)
        {
            if (layer < 0)
            {
                return;
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = layer;
            }
        }

        public void RemoveTool(Placeable p, bool pushUndo)
        {
            if (p == null || p.isFixture)
            {
                return;
            }
            var linksToRemove = new List<CableLink>();
            foreach (var l in _links)
            {
                foreach (var n in l.Nodes)
                {
                    if (n != null && n.owner == p)
                    {
                        linksToRemove.Add(l);
                        break;
                    }
                }
            }
            foreach (var l in linksToRemove)
            {
                RemoveLink(l, false);
            }
            if (p.type == ToolType.Pulley && p.mountedOn != null)
            {
                p.mountedOn.mounted = null;
            }
            if (p.type == ToolType.Anchor && p.mounted != null)
            {
                Placeable pulley = p.mounted;
                pulley.mountedOn = null;
                _tools.Remove(pulley);
                foreach (var n in pulley.nodes)
                {
                    UnregisterNode(n);
                }
                Retire(pulley);
            }
            _tools.Remove(p);
            foreach (var n in p.nodes)
            {
                UnregisterNode(n);
            }
            Retire(p);
            SetStatus(p.type + " removed");
            NotifyChanged();
        }

        private void OnWinchLineReleased(WinchSystem winch)
        {
            OnWinchReleased(winch);
        }

        /// <summary>
        /// The box a ramp takes: its footprint standing on <paramref name="point"/>, turned by
        /// <paramref name="yawDeg"/>, from just under the ground to <paramref name="height"/>, with
        /// <see cref="RampAir"/> of air on every side.
        /// </summary>
        public static void RampBox(Vector3 point, float yawDeg, float height, out Vector3 centre, out Vector3 halfExtents, out Quaternion turn)
        {
            turn = Quaternion.Euler(0f, yawDeg, 0f);
            halfExtents = new Vector3(RampWidth * 0.5f + RampAir, height * 0.5f + RampAir * 0.5f, RampLength * 0.5f + RampAir);
            centre = point + Vector3.up * height * 0.5f;
        }

        /// <summary>
        /// Do the ground footprints of two boxes, each turned about the vertical, overlap? (Separating axes:
        /// the two side directions of each box.) Ramps all stand on the ground, so their footprints decide.
        /// </summary>
        public static bool FootprintsOverlap(Vector3 a, float yawA, Vector2 halfA, Vector3 b, float yawB, Vector2 halfB)
        {
            float ra = yawA * Mathf.Deg2Rad, rb = yawB * Mathf.Deg2Rad;
            // Unity yaw: local +X points to (cos, -sin) on the ground, local +Z to (sin, cos)
            var axes = new Vector2[] { new Vector2(Mathf.Cos(ra), -Mathf.Sin(ra)), new Vector2(Mathf.Sin(ra), Mathf.Cos(ra)),
                                       new Vector2(Mathf.Cos(rb), -Mathf.Sin(rb)), new Vector2(Mathf.Sin(rb), Mathf.Cos(rb)) };
            Vector2 delta = new Vector2(b.x - a.x, b.z - a.z);
            for (int i = 0; i < 4; i++)
            {
                Vector2 axis = axes[i];
                float reachA = halfA.x * Mathf.Abs(Vector2.Dot(axes[0], axis)) + halfA.y * Mathf.Abs(Vector2.Dot(axes[1], axis));
                float reachB = halfB.x * Mathf.Abs(Vector2.Dot(axes[2], axis)) + halfB.y * Mathf.Abs(Vector2.Dot(axes[3], axis));
                if (Mathf.Abs(Vector2.Dot(delta, axis)) > reachA + reachB)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// A ramp can be laid where the ground is level enough, nothing solid is in the space it takes
        /// up to <see cref="RampClearHeight"/> (a vehicle, a prop, a tool; another ramp by its footprint)
        /// and the truck still has one. The preview shows
        /// exactly this: what is refused here is refused when clicked.
        /// </summary>
        public bool ValidateRamp(Vector3 point, Vector3 normal, float yawDeg, out string reason)
        {
            if (RampsLeft <= 0)
            {
                reason = "No ramps left on the truck";
                return false;
            }
            if (normal.y < Mathf.Cos(RampMaxSlopeDeg * Mathf.Deg2Rad))
            {
                reason = "Too steep for a ramp";
                return false;
            }
            Vector3 centre, half;
            Quaternion turn;
            RampBox(point, yawDeg, RampClearHeight, out centre, out half, out turn);
            int n = Physics.OverlapBoxNonAlloc(centre, half, _overlap, turn, _obstructionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (_overlap[i] != null && _overlap[i].enabled && !_overlap[i].isTrigger)
                {
                    reason = "Something is in the way";
                    return false;
                }
            }
            // ramps lie on the Ground layer (wheels drive on them, the rope rides over them), which the mask above leaves out: by hand
            for (int i = 0; i < _tools.Count; i++)
            {
                Placeable t = _tools[i];
                if (t != null && t.type == ToolType.Ramp
                    && FootprintsOverlap(t.transform.position, t.transform.eulerAngles.y, RampFootprint, point, yawDeg, RampFootprint))
                {
                    reason = "Overlaps another ramp";
                    return false;
                }
            }
            reason = "";
            return true;
        }

        /// <summary>Turn the ramp preview by <paramref name="degrees"/> (a right-click without dragging turns it 15 degrees at a time).</summary>
        public void TurnRamp(float degrees)
        {
            _rampYaw = Mathf.Repeat(_rampYaw + degrees, 360f);
            SetStatus("Ramp turned to " + _rampYaw.ToString("0") + " degrees");
            NotifyChanged();
        }

        /// <summary>Lay a ramp on the ground, turned by <paramref name="yawDeg"/>. A solid part: wheels can drive on it and the rope rides over it.</summary>
        public Placeable PlaceRamp(Vector3 position, float yawDeg)
        {
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab("rw_modular_ramp") : null;
            if (prefab == null)
            {
                Debug.LogError("[Build] rw_modular_ramp prefab missing from KitLibrary");
                return null;
            }
            var go = Instantiate(prefab, position, Quaternion.Euler(0f, yawDeg, 0f));
            go.name = "Ramp" + _rampCount;
            Placeable p = ToolFactory.Setup(go, ToolType.Ramp, _rampCount, false);
            _rampCount++;
            ApplyLayer(go, RwResources.Layer("Ground"));
            if (go.GetComponent<SurfaceTag>() == null)
            {
                go.AddComponent<SurfaceTag>().surface = SurfaceType.Road;
            }
            p.transform.SetParent(transform, true);
            _tools.Add(p);
            Placeable placed = p;
            _undo.Push(() => RemoveTool(placed, false));
            SetStatus("Ramp laid");
            NotifyChanged();
            return p;
        }

        /// <summary>
        /// A removed part stops colliding at once. Destroy() alone takes effect at the end of the frame, and
        /// nothing may rest on a part that is gone (the test that removes a ramp under a wheel steps the
        /// physics in the same frame).
        /// </summary>
        private static void Retire(Placeable p)
        {
            foreach (Collider c in p.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            Destroy(p.gameObject);
        }

        /// <summary>The winch's overload cut-out let go of its line: drop it from the build's records.</summary>
        public void OnWinchReleased(WinchSystem winch)
        {
            for (int i = _links.Count - 1; i >= 0; i--)
            {
                if (_links[i] == null || _links[i].Winch == winch)
                {
                    _links.RemoveAt(i);
                }
            }
            CancelPath();
            SetStatus("Winch overload: line released");
            NotifyChanged();
        }

        public void RemoveLink(CableLink link, bool pushUndo)
        {
            if (link == null)
            {
                return;
            }
            var copy = new List<CableNode>(link.Nodes);
            _links.Remove(link);
            if (link.Winch != null)
            {
                link.Winch.Detach();
            }
            else
            {
                link.Release();
                Destroy(link.gameObject);
            }
            SetStatus("Line detached");
            NotifyChanged();
        }

        // ---------------------------------------------------------------- linking

        public CableLink CreateLink(IList<CableNode> nodes)
        {
            if (nodes == null || nodes.Count < 2)
            {
                SetStatus("Pick a start and an end point");
                return null;
            }
            float len;
            string reason;
            if (!CableLink.IsValidPath(nodes, float.MaxValue, out len, out reason))
            {
                SetStatus(reason);
                return null;
            }
            WinchSystem winch = nodes[0] != null ? nodes[0].winch : null;
            if (winch != null && len > winch.MaxRopeLength)
            {
                SetStatus("Not enough cable: " + len.ToString("0") + " m needed, " + winch.MaxRopeLength.ToString("0") + " m on the drum");
                return null;
            }
            var replaced = new List<CableLink>();
            foreach (var l in _links)
            {
                bool shares = false;
                foreach (var n in l.Nodes)
                {
                    if (nodes.Contains(n))
                    {
                        shares = true;
                        break;
                    }
                }
                if (shares)
                {
                    replaced.Add(l);
                }
            }
            foreach (var l in replaced)
            {
                RemoveLink(l, false);
            }

            CableLink link;
            if (winch != null)
            {
                // from now on the winch can also lose this line by itself (overload cut-out): follow it
                if (!_wired.Contains(winch))
                {
                    _wired.Add(winch);
                    winch.OverloadReleased += OnWinchLineReleased;
                }
                link = winch.Attach(nodes);
            }
            else
            {
                var go = new GameObject("Rope");
                go.transform.SetParent(transform, false);
                link = go.AddComponent<CableLink>();
                link.Configure(nodes, null, len + 0.2f, 32000f);
                link.SetSpoolLength(len + 0.15f);
            }
            if (link == null)
            {
                SetStatus("Could not attach the line");
                return null;
            }
            _links.Add(link);
            NotifyChanged();
            return link;
        }

        public CableLink LinkThrough(CableNode node)
        {
            foreach (var l in _links)
            {
                if (l.Nodes.Contains(node))
                {
                    return l;
                }
            }
            return null;
        }

        public void Undo()
        {
            if (_undo.Count == 0)
            {
                SetStatus("Nothing to undo");
                return;
            }
            _undo.Pop()();
            SetStatus("Undone");
        }

        public void ClearAll()
        {
            CancelPath();
            foreach (var l in new List<CableLink>(_links))
            {
                RemoveLink(l, false);
            }
            foreach (var t in new List<Placeable>(_tools))
            {
                RemoveTool(t, false);
            }
            _undo.Clear();
            // every player tool is gone: start numbering from zero again so node ids stay stable for scripted solutions
            if (CountPlaced(ToolType.Anchor) == 0 && CountPlaced(ToolType.Pulley) == 0 && CountPlaced(ToolType.Ramp) == 0)
            {
                _anchorCount = 0;
                _pulleyCount = 0;
                _rampCount = 0;
            }
            SetStatus("Gear cleared");
            NotifyChanged();
        }

        public void CancelPath()
        {
            if (_path.Count > 0)
            {
                _path.Clear();
                NotifyChanged();
            }
        }

        public void CancelLast()
        {
            if (_path.Count > 0)
            {
                _path.RemoveAt(_path.Count - 1);
                NotifyChanged();
            }
        }

        // ---------------------------------------------------------------- frame loop

        void Update()
        {
            if (!Active || ViewCamera == null)
            {
                return;
            }
            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.unscaledDeltaTime;
                if (_statusTimer <= 0f)
                {
                    StatusMessage = "";
                }
            }
            UpdateHoverAndGhost();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
            {
                CancelLast();
            }
            // with the ramp tool a right-click turns the preview; a right-button drag still orbits the camera
            if (Tool == BuildTool.Ramp)
            {
                if (Input.GetMouseButtonDown(1))
                {
                    _rmbDown = Input.mousePosition;
                    _rmbDownAt = Time.unscaledTime;
                }
                else if (Input.GetMouseButtonUp(1) && Time.unscaledTime - _rmbDownAt < 0.35f && (Input.mousePosition - _rmbDown).sqrMagnitude < 25f)
                {
                    TurnRamp(RampTurnDegrees);
                }
            }
            if (!(PointerOverUi != null && PointerOverUi()) && Input.GetMouseButtonDown(0))
            {
                PrimaryClick();
            }
        }

        public bool RaycastGround(Vector3 screenPos, out RaycastHit hit)
        {
            Ray ray = ViewCamera.ScreenPointToRay(screenPos);
            return Physics.Raycast(ray, out hit, 500f, GroundMask, QueryTriggerInteraction.Ignore);
        }

        private bool NodeIsCandidate(CableNode n)
        {
            if (n == null || n.kind == CableNodeKind.PulleyAttach || !n.gameObject.activeInHierarchy)
            {
                return false;
            }
            if (Tool == BuildTool.Link)
            {
                return _path.Count == 0 || _path[_path.Count - 1] != n;
            }
            if (Tool == BuildTool.Pulley)
            {
                return n.kind == CableNodeKind.AnchorAttach && n.owner != null && n.owner.mounted == null;
            }
            if (Tool == BuildTool.Delete)
            {
                return n.owner != null && !n.owner.isFixture;
            }
            return false;
        }

        /// <summary>Nearest connection point to a screen position, within a finger-friendly radius.</summary>
        public CableNode PickNode(Vector3 screenPos)
        {
            CableNode best = null;
            float radius = 36f * Mathf.Clamp(Screen.height / 900f, 0.8f, 2.2f);
            float bestD = radius;
            foreach (var n in _nodes)
            {
                if (!NodeIsCandidate(n))
                {
                    continue;
                }
                Vector3 sp = ViewCamera.WorldToScreenPoint(n.WorldPosition);
                if (sp.z <= 0f)
                {
                    continue;
                }
                float d = Vector2.Distance(new Vector2(sp.x, sp.y), new Vector2(screenPos.x, screenPos.y));
                if (d < bestD)
                {
                    bestD = d;
                    best = n;
                }
            }
            return best;
        }

        public bool ValidateAnchor(Vector3 point, Vector3 normal, out string reason)
        {
            if (AnchorsLeft <= 0)
            {
                reason = "No anchors left in the truck";
                return false;
            }
            if (normal.y < Mathf.Cos(28f * Mathf.Deg2Rad))
            {
                reason = "Too steep for an anchor";
                return false;
            }
            if (_obstructionMask != 0 && Physics.CheckSphere(point + Vector3.up * 0.4f, 0.7f, _obstructionMask, QueryTriggerInteraction.Ignore))
            {
                reason = "Something is in the way";
                return false;
            }
            foreach (var t in _tools)
            {
                if (t != null && t.type == ToolType.Anchor && (t.transform.position - point).sqrMagnitude < 1.2f * 1.2f)
                {
                    reason = "Too close to another anchor";
                    return false;
                }
            }
            reason = "";
            return true;
        }

        private void UpdateHoverAndGhost()
        {
            UpdateHoverAndGhostAt(Input.mousePosition);
        }

        /// <summary>Hover and preview for a pointer position in screen pixels (public so a test can point anywhere).</summary>
        public void UpdateHoverAndGhostAt(Vector3 screenPos)
        {
            Hovered = null;
            HoveredTool = null;
            GhostShown = false;
            if (Tool == BuildTool.Link)
            {
                Hovered = PickNode(screenPos);
                EnsurePreviewLine();
                _previewLine.enabled = _path.Count > 0;
                if (_path.Count > 0)
                {
                    Vector3 a = _path[_path.Count - 1].WorldPosition;
                    RaycastHit hit;
                    Vector3 b = Hovered != null
                        ? Hovered.WorldPosition
                        : RaycastGround(screenPos, out hit) ? hit.point : a + Vector3.up * 0.3f;
                    _previewLine.positionCount = 2;
                    _previewLine.SetPosition(0, a);
                    _previewLine.SetPosition(1, b);
                    _previewLine.startColor = _previewLine.endColor = Hovered != null
                        ? new Color(1f, 0.62f, 0.2f)
                        : new Color(0.75f, 0.78f, 0.8f, 0.7f);
                }
            }
            else if (_previewLine != null)
            {
                _previewLine.enabled = false;
            }

            if (Tool == BuildTool.Anchor)
            {
                RaycastHit hit;
                if (RaycastGround(screenPos, out hit))
                {
                    string reason;
                    GhostShown = true;
                    GhostPosition = hit.point;
                    GhostValid = ValidateAnchor(hit.point, hit.normal, out reason);
                    GhostReason = reason;
                    EnsureGhost(ToolType.Anchor);
                    _ghost.transform.position = hit.point;
                    _ghost.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                    _ghost.SetGhost(GhostValid
                        ? RwResources.Kit.ghostValidMaterial
                        : RwResources.Kit.ghostInvalidMaterial);
                }
                else
                {
                    DestroyGhost();
                }
            }
            else if (Tool == BuildTool.Pulley)
            {
                CableNode n = PickNode(screenPos);
                Hovered = n;
                GhostShown = n != null;
                GhostValid = n != null && PulleysLeft > 0;
                GhostReason = PulleysLeft <= 0 ? "No pulleys left" : "";
            }
            else if (Tool == BuildTool.Ramp)
            {
                RaycastHit hit;
                if (RaycastGround(screenPos, out hit))
                {
                    string reason;
                    GhostShown = true;
                    GhostPosition = hit.point;
                    GhostValid = ValidateRamp(hit.point, hit.normal, _rampYaw, out reason);
                    GhostReason = reason;
                    EnsureGhost(ToolType.Ramp);
                    _ghost.transform.position = hit.point;
                    _ghost.transform.rotation = Quaternion.Euler(0f, _rampYaw, 0f);
                    _ghost.SetGhost(GhostValid
                        ? RwResources.Kit.ghostValidMaterial
                        : RwResources.Kit.ghostInvalidMaterial);
                }
                else
                {
                    DestroyGhost();
                }
            }
            else if (Tool == BuildTool.Delete)
            {
                Hovered = PickNode(screenPos);
                HoveredTool = Hovered != null ? Hovered.owner : null;
                // a ramp has no node to click: it is picked by its body
                if (HoveredTool == null)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(ViewCamera.ScreenPointToRay(screenPos), out hit, 500f, GroundMask, QueryTriggerInteraction.Ignore))
                    {
                        Placeable ramp = hit.collider.GetComponentInParent<Placeable>();
                        if (ramp != null && ramp.type == ToolType.Ramp && !ramp.isFixture)
                        {
                            HoveredTool = ramp;
                        }
                    }
                }
            }
        }

        /// <summary>What a left-click does with the current tool at the current pointer position (public so a test can click).</summary>
        public void PrimaryClick()
        {
            switch (Tool)
            {
                case BuildTool.Link:
                    HandleLinkClick();
                    break;
                case BuildTool.Anchor:
                    HandleAnchorClick();
                    break;
                case BuildTool.Pulley:
                    if (Hovered != null)
                    {
                        if (PulleysLeft > 0)
                        {
                            AttachPulley(Hovered);
                        }
                        else
                        {
                            SetStatus("No pulleys left in the truck");
                        }
                    }
                    else
                    {
                        SetStatus("Pulley: click an anchor's eye (the ring on top)");
                    }
                    break;
                case BuildTool.Ramp:
                    HandleRampClick();
                    break;
                case BuildTool.Delete:
                    if (HoveredTool != null)
                    {
                        RemoveTool(HoveredTool, false);
                    }
                    else if (RopeUnderCursor() != null)
                    {
                        RemoveLink(RopeUnderCursor(), false);
                    }
                    else
                    {
                        SetStatus("Click a placed tool or the winch line to remove it");
                    }
                    break;
            }
        }

        private CableLink RopeUnderCursor()
        {
            foreach (var l in _links)
            {
                for (int i = 1; i < l.Nodes.Count; i++)
                {
                    Vector3 a = l.Nodes[i - 1].WorldPosition, b = l.Nodes[i].WorldPosition;
                    for (int k = 0; k <= 10; k++)
                    {
                        Vector3 sp = ViewCamera.WorldToScreenPoint(Vector3.Lerp(a, b, k / 10f));
                        if (sp.z > 0f && Vector2.Distance(new Vector2(sp.x, sp.y), new Vector2(Input.mousePosition.x, Input.mousePosition.y)) < 18f)
                        {
                            return l;
                        }
                    }
                }
            }
            return null;
        }

        private void HandleLinkClick()
        {
            if (Hovered == null)
            {
                if (_path.Count == 0)
                {
                    SetStatus("Click a connection point: start at the winch on the back of the truck");
                }
                else
                {
                    CancelLast();
                }
                return;
            }
            int existing = _path.IndexOf(Hovered);
            if (existing >= 0)
            {
                // clicking an earlier point in the path steps back to it
                _path.RemoveRange(existing + 1, _path.Count - existing - 1);
                NotifyChanged();
                return;
            }
            _path.Add(Hovered);
            NotifyChanged();
            if (Hovered.IsEndCap)
            {
                FinishPath();
            }
            else
            {
                SetStatus(_path.Count == 1
                    ? "Now click a pulley or a tow hook"
                    : "Routed through " + Hovered.displayName + " - now pick a tow hook or anchor");
            }
        }

        public void FinishPath()
        {
            if (_path.Count < 2)
            {
                SetStatus("The line needs a start and an end");
                return;
            }
            var nodes = new List<CableNode>(_path);
            _path.Clear();
            CableLink link = CreateLink(nodes);
            if (link != null)
            {
                SetStatus(nodes[0].winch != null
                    ? "Winch line connected - hold the winch key to pull"
                    : "Rope connected");
            }
            NotifyChanged();
        }

        private void HandleRampClick()
        {
            if (!GhostShown)
            {
                SetStatus("Aim at the ground to lay a ramp");
                return;
            }
            if (!GhostValid)
            {
                SetStatus(string.IsNullOrEmpty(GhostReason) ? "Cannot lay a ramp here" : GhostReason);
                return;
            }
            PlaceRamp(GhostPosition, _rampYaw);
        }

        private void HandleAnchorClick()
        {
            RaycastHit hit;
            if (!RaycastGround(Input.mousePosition, out hit))
            {
                SetStatus("Aim at the ground to plant an anchor");
                return;
            }
            string reason;
            if (!ValidateAnchor(hit.point, hit.normal, out reason))
            {
                SetStatus(reason);
                return;
            }
            PlaceAnchor(hit.point, 0f);
        }

        private void EnsureGhost(ToolType type)
        {
            if (_ghost != null)
            {
                return;
            }
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab(type == ToolType.Ramp ? "rw_modular_ramp" : "rw_ground_anchor") : null;
            if (prefab == null)
            {
                return;
            }
            var go = Instantiate(prefab);
            go.name = "Ghost_" + type;
            go.layer = _toolLayer >= 0 ? _toolLayer : 2; // IgnoreRaycast when the layer is missing
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = go.layer;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            _ghost = ToolFactory.Setup(go, type, 0, true, preview: true);
            _ghost.enabled = false;
        }

        private void DestroyGhost()
        {
            if (_ghost != null)
            {
                Destroy(_ghost.gameObject);
                _ghost = null;
            }
            GhostShown = false;
        }

        private void EnsurePreviewLine()
        {
            if (_previewLine != null)
            {
                return;
            }
            var go = new GameObject("LinkPreview");
            go.transform.SetParent(transform, false);
            _previewLine = go.AddComponent<LineRenderer>();
            Material baseMat = RwResources.Kit != null ? RwResources.Kit.markerMaterial : null;
            _previewLine.material = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
            _previewLine.useWorldSpace = true;
            _previewLine.startWidth = 0.07f;
            _previewLine.endWidth = 0.07f;
            _previewLine.positionCount = 0;
            _previewLine.numCapVertices = 2;
            _previewLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            // turn each pulley so the rope runs through its block, and spin its sheave with the rope
            foreach (var l in _links)
            {
                for (int i = 1; i + 1 < l.Nodes.Count; i++)
                {
                    CableNode n = l.Nodes[i];
                    Placeable p = n.owner;
                    if (p == null || p.type != ToolType.Pulley)
                    {
                        continue;
                    }
                    Vector3 dirIn = (n.WorldPosition - l.Nodes[i - 1].WorldPosition).normalized;
                    Vector3 dirOut = (l.Nodes[i + 1].WorldPosition - n.WorldPosition).normalized;
                    Vector3 fwd = dirOut - dirIn;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude > 0.0001f)
                    {
                        p.transform.rotation = Quaternion.RotateTowards(p.transform.rotation,
                            Quaternion.LookRotation(fwd.normalized, Vector3.up), 220f * Time.deltaTime);
                    }
                    // the sheave turns with the rope actually moving, not with the key: it stands still while the winch stalls or holds
                    if (l.Winch != null && Mathf.Abs(l.Winch.DrumSpeed) > 0.001f)
                    {
                        n.transform.Rotate(Vector3.right, l.Winch.DrumSpeed / 0.1f * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
                    }
                }
            }
        }
    }
}
