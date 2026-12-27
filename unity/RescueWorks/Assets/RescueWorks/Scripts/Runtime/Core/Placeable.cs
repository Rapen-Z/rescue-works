using UnityEngine;

namespace RescueWorks
{
    /// <summary>An anchor, pulley or ramp the player placed (or a level fixture).</summary>
    public sealed class Placeable : MonoBehaviour
    {
        public ToolType type;
        /// <summary>Anchor: the attach eye. Pulley: [sheave, attach]. Ramp: none.</summary>
        public CableNode[] nodes;
        public Placeable mountedOn;
        public Placeable mounted;
        public int index;
        public bool isFixture;

        private Material[][] _originalMaterials;
        private Renderer[] _renderers;
        private Collider[] _colliders;

        public CableNode Sheave => type == ToolType.Pulley && nodes.Length > 0 ? nodes[0] : null;
        public CableNode Attach => nodes != null && nodes.Length > 0 ? nodes[nodes.Length - 1] : null;

        public void CacheVisuals()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _originalMaterials = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalMaterials[i] = _renderers[i].sharedMaterials;
            }
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        public void SetGhost(Material ghost)
        {
            if (_renderers == null)
            {
                CacheVisuals();
            }
            foreach (Renderer r in _renderers)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = ghost;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (Collider c in _colliders)
            {
                c.enabled = false;
            }
        }

        public void MakeSolid()
        {
            if (_renderers == null)
            {
                CacheVisuals();
            }
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].sharedMaterials = _originalMaterials[i];
                _renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            foreach (Collider c in _colliders)
            {
                c.enabled = true;
            }
        }
    }
}
