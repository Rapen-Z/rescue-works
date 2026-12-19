using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>Accumulates normalised damage (0..1) from collision impulses.</summary>
    public sealed class DamageMonitor : MonoBehaviour
    {
        public float Damage { get; private set; }
        public float Scale = 1f;
        public int Impacts { get; private set; }
        public event Action<float> OnImpact;

        private Rigidbody _body;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>(); // the body may have been added after Awake ran
            }
            float rel = collision.relativeVelocity.magnitude;
            if (rel < 1.6f || _body == null)
            {
                return;
            }
            Rigidbody other = collision.rigidbody;
            float otherMass = other != null ? other.mass : 2000f;
            // how much of the impact this body feels: 1 against the world, ~1 against an equal mass, ~0 against a feather
            float share = Mathf.Clamp01(otherMass / (otherMass + _body.mass) * 2f);
            float add = ((rel - 1.6f) / 8f) * share * Scale;
            Damage = Mathf.Min(1f, Damage + add);
            Impacts++;
            if (OnImpact != null)
            {
                OnImpact(add);
            }
        }

        public void Reset()
        {
            Damage = 0f;
            Impacts = 0;
        }
    }
}
