using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// The wheel loader's boom and bucket (task T06, model rw_wheel_loader_01): two hinges about the
    /// nodes' local X axis, moved at hydraulic speed towards the commanded angles. Positive boom angle
    /// lifts, positive bucket angle rolls the cutting edge up (curl), negative dumps. Step() is pure
    /// simulation work like VehiclePhysics.Step, so a test advances it together with Physics.Simulate;
    /// in play the component steps itself from FixedUpdate. The bucket carries the prefab's collider
    /// (Art/Source/s2_physics.json), so it pushes what it touches.
    /// </summary>
    public sealed class LoaderArm : MonoBehaviour
    {
        public Transform boom;
        public Transform bucket;
        /// <summary>Boom elevation above the modelled pose (degrees).</summary>
        public float boomMinDeg = -18f;
        public float boomMaxDeg = 45f;
        /// <summary>Bucket angle relative to the boom (degrees).</summary>
        public float bucketMinDeg = -40f;
        public float bucketMaxDeg = 45f;
        public float boomSpeedDegPerSec = 24f;
        public float bucketSpeedDegPerSec = 45f;
        /// <summary>-1 .. 1, written by the game or a test: -1 lowers / dumps, +1 lifts / curls.</summary>
        [NonSerialized] public float BoomCommand;
        [NonSerialized] public float BucketCommand;

        public float BoomDeg { get; private set; }
        public float BucketDeg { get; private set; }
        /// <summary>World point of the bucket's cutting edge (centre of the front lower lip), for tests and the camera.</summary>
        public Vector3 EdgePoint => bucket != null ? bucket.TransformPoint(0f, -0.33f, 1.1f) : transform.position;

        public void Awake()
        {
            if (boom == null)
            {
                boom = FindDeep("boom");
            }
            if (bucket == null)
            {
                bucket = FindDeep("bucket");
            }
            Apply();
        }

        private Transform FindDeep(string name)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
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
            // no command holds the angle; a command runs to the limit (a hydraulic lever, not a dial)
            if (!Mathf.Approximately(BoomCommand, 0f))
            {
                BoomDeg = Mathf.MoveTowards(BoomDeg, BoomCommand > 0f ? boomMaxDeg : boomMinDeg, boomSpeedDegPerSec * dt);
            }
            if (!Mathf.Approximately(BucketCommand, 0f))
            {
                BucketDeg = Mathf.MoveTowards(BucketDeg, BucketCommand > 0f ? bucketMaxDeg : bucketMinDeg, bucketSpeedDegPerSec * dt);
            }
            Apply();
        }

        /// <summary>Sets both angles at once (a reset, a test's starting pose).</summary>
        public void SetAngles(float boomDeg, float bucketDeg)
        {
            BoomDeg = Mathf.Clamp(boomDeg, boomMinDeg, boomMaxDeg);
            BucketDeg = Mathf.Clamp(bucketDeg, bucketMinDeg, bucketMaxDeg);
            Apply();
        }

        private void Apply()
        {
            // a positive rotation about local X tips +Z downwards in Unity, hence the minus
            if (boom != null)
            {
                boom.localRotation = Quaternion.Euler(-BoomDeg, 0f, 0f);
            }
            if (bucket != null)
            {
                bucket.localRotation = Quaternion.Euler(-BucketDeg, 0f, 0f);
            }
        }
    }
}
