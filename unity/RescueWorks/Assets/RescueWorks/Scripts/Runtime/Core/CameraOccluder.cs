using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// A prop the camera may have to look through: a tree, whose crown has no collider of its own
    /// (the kit gives a pine only a trunk capsule). A trigger volume covers the crown; nothing physical
    /// collides with it and every raycast of the game ignores triggers, so only the camera's occlusion
    /// query finds it. While the camera looks through it the prop is not drawn, and it comes back a
    /// moment after it has stopped being in the way so it does not flicker at the edge of the view.
    /// </summary>
    public sealed class CameraOccluder : MonoBehaviour
    {
        /// <summary>Share of the prop's height, counted from its top, that is crown.</summary>
        public float CrownFraction = 0.45f;
        /// <summary>How long the prop stays hidden after the camera has stopped looking through it.</summary>
        public float HoldSeconds = 0.4f;

        public bool Hidden { get; private set; }
        /// <summary>World-space volume of the crown this component covered on start (tests).</summary>
        public Bounds Crown { get; private set; }

        private Renderer[] _renderers;
        private float _showAt = -1f;

        void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            // from the meshes and the transforms, not Renderer.bounds: those are only refreshed when the
            // engine culls, which a headless run never does
            Bounds b = default(Bounds);
            bool any = false;
            Physics.SyncTransforms();
            foreach (Renderer r in _renderers)
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }
                Bounds local = mf.sharedMesh.bounds;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                Vector3 min = local.min, max = local.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                    Vector3 world = m.MultiplyPoint3x4(corner);
                    if (!any)
                    {
                        b = new Bounds(world, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        b.Encapsulate(world);
                    }
                }
            }
            if (!any)
            {
                enabled = false;
                return;
            }
            Vector3 centre = new Vector3(b.center.x, b.max.y - b.extents.y * 2f * CrownFraction, b.center.z);
            float radius = Mathf.Max(0.3f, Mathf.Max(b.extents.x, b.extents.z));
            Crown = new Bounds(centre, Vector3.one * (radius * 2f));
            var trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = transform.InverseTransformPoint(centre);
            trigger.radius = radius / Mathf.Max(0.01f, transform.lossyScale.x);
        }

        /// <summary>Tells the prop that the camera is looking through it this frame.</summary>
        public void Seen()
        {
            _showAt = Time.unscaledTime + HoldSeconds;
            if (Hidden || _renderers == null)
            {
                return;
            }
            Hidden = true;
            foreach (Renderer r in _renderers)
            {
                if (r != null)
                {
                    r.forceRenderingOff = true;
                }
            }
        }

        void Update()
        {
            if (Hidden && Time.unscaledTime >= _showAt)
            {
                Show();
            }
        }

        private void Show()
        {
            Hidden = false;
            if (_renderers == null)
            {
                return;
            }
            foreach (Renderer r in _renderers)
            {
                if (r != null)
                {
                    r.forceRenderingOff = false;
                }
            }
        }

        void OnDisable()
        {
            Show();
        }
    }
}
