using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// Third-person chase camera that re-frames onto the midpoint between truck and load
    /// while a line is under tension, plus a mouse-orbit survey camera for engineering mode.
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        public enum Mode
        {
            Follow,
            Orbit
        }

        public Transform Subject;
        public Transform Secondary;
        public bool FrameSecondary;
        public Vector3 OrbitTarget;
        public float OrbitYaw = 38f;
        public float OrbitPitch = 50f;
        public float OrbitDistance = 30f;
        public float FollowDistance = 8.8f;
        public float FollowHeight = 3.6f;
        /// <summary>Seconds the camera takes to settle behind what it follows (design seed camera_smooth_seconds).</summary>
        public float SmoothSeconds = 0.18f;
        public LayerMask CollisionMask = ~0;
        /// <summary>Set by the UI; orbit drag is ignored while the pointer is on a control.</summary>
        public Func<bool> PointerOverUi;

        public Mode CurrentMode { get; set; }

        private Vector3 _posVel;
        private Vector3 _lookVel;
        private Vector3 _look = Vector3.zero;
        private Vector3 _pivot = Vector3.zero;
        private bool _init;
        private static readonly RaycastHit[] OccluderHits = new RaycastHit[16];
        /// <summary>How many props the camera is looking through this frame, and therefore keeps hidden.</summary>
        public int HiddenOccluders { get; private set; }

        public void SnapToTarget()
        {
            _init = false;
            Tick(1f, true);
        }

        void LateUpdate()
        {
            Tick(Time.unscaledDeltaTime, false);
        }

        private void Tick(float dt, bool snap)
        {
            if (CurrentMode == Mode.Follow)
            {
                FollowTick(dt, snap);
            }
            else
            {
                OrbitTick(dt, snap);
            }
            RefreshOccluders();
        }

        /// <summary>
        /// Trees that stand between the camera and what it looks at are not drawn (defect D-CAM-1: a
        /// crown covered the truck while winching). Only the crown triggers of <see cref="CameraOccluder"/>
        /// are asked for; everything with a real collider still pushes the camera in front of it.
        /// </summary>
        public void RefreshOccluders()
        {
            HiddenOccluders = 0;
            Vector3 delta = transform.position - _pivot;
            float len = delta.magnitude;
            if (len < 0.2f)
            {
                return;
            }
            int n = Physics.RaycastNonAlloc(_pivot, delta / len, OccluderHits, len, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                Collider c = OccluderHits[i].collider;
                if (!c.isTrigger)
                {
                    continue;
                }
                CameraOccluder occluder = c.GetComponent<CameraOccluder>();
                if (occluder == null)
                {
                    continue;
                }
                occluder.Seen();
                HiddenOccluders++;
            }
        }

        private void FollowTick(float dt, bool snap)
        {
            if (Subject == null)
            {
                return;
            }
            Vector3 fwd = Subject.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            Vector3 pivot = Subject.position + Vector3.up * 1.5f;
            float dist = FollowDistance, height = FollowHeight;
            if (FrameSecondary && Secondary != null)
            {
                Vector3 toOther = Secondary.position - Subject.position;
                toOther.y = 0f;
                float sep = Vector3.Distance(Subject.position, Secondary.position);
                if (toOther.sqrMagnitude > 0.5f)
                {
                    fwd = Vector3.Slerp(fwd, toOther.normalized, 0.75f);
                }
                Vector3 mid = Vector3.Lerp(Subject.position, Secondary.position, 0.42f);
                pivot = Vector3.Lerp(pivot, mid + Vector3.up * 0.6f, 0.8f);
                dist = Mathf.Clamp(6f + sep * 0.5f, FollowDistance, 24f);
                height = dist * 0.52f;
            }
            _pivot = pivot;
            Vector3 desired = pivot - fwd * dist + Vector3.up * height;
            Vector3 dir = desired - pivot;
            float len = dir.magnitude;
            RaycastHit hit;
            if (len > 0.01f && Physics.Raycast(pivot, dir / len, out hit, len, CollisionMask, QueryTriggerInteraction.Ignore))
            {
                desired = hit.point - dir / len * 0.4f;
            }
            Vector3 look = pivot + fwd * (2.5f + dist * 0.12f);
            if (snap || !_init)
            {
                transform.position = desired;
                _look = look;
                _posVel = _lookVel = Vector3.zero;
                _init = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref _posVel, SmoothSeconds, 80f, dt);
                _look = Vector3.SmoothDamp(_look, look, ref _lookVel, SmoothSeconds, 80f, dt);
            }
            transform.LookAt(_look);
        }

        private void OrbitTick(float dt, bool snap)
        {
            _pivot = OrbitTarget;
            bool overUi = PointerOverUi != null && PointerOverUi();
            if (!overUi && Input.GetMouseButton(1))
            {
                OrbitYaw += Input.GetAxis("Mouse X") * 0.28f;
                OrbitPitch = Mathf.Clamp(OrbitPitch - Input.GetAxis("Mouse Y") * 0.2f, 22f, 82f);
            }
            if (!overUi)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    OrbitDistance = Mathf.Clamp(OrbitDistance * (1f - scroll * 0.12f), 9f, 70f);
                }
            }
            Vector3 desired = OrbitTarget + Quaternion.Euler(OrbitPitch, OrbitYaw, 0f) * (Vector3.back * OrbitDistance);
            if (snap || !_init)
            {
                transform.position = desired;
                _look = OrbitTarget;
                _posVel = _lookVel = Vector3.zero;
                _init = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref _posVel, 0.1f, 400f, dt);
                _look = Vector3.SmoothDamp(_look, OrbitTarget, ref _lookVel, 0.1f, 400f, dt);
            }
            transform.LookAt(_look);
        }
    }

}
