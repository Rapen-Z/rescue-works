using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>Central registry of kit prefabs, materials and sprites (asset references).</summary>
    [CreateAssetMenu(menuName = "Rescue Works/Kit Library")]
    public sealed class KitLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class PrefabEntry
        {
            public string id;
            public GameObject prefab;
            public float massKg;
            public bool hasMass;
        }

        [Serializable]
        public sealed class SpriteEntry
        {
            public string id;
            public Sprite sprite;
        }

        public List<PrefabEntry> prefabs = new List<PrefabEntry>();
        public List<SpriteEntry> sprites = new List<SpriteEntry>();
        public Material terrainMaterial;
        public Material ropeMaterial;
        public Material ghostValidMaterial;
        public Material ghostInvalidMaterial;
        public Material safeZoneMaterial;
        public Material markerMaterial;
        public Material skyboxMaterial;

        private Dictionary<string, GameObject> _prefabMap;
        private Dictionary<string, Sprite> _spriteMap;

        public GameObject GetPrefab(string id)
        {
            if (_prefabMap == null)
            {
                _prefabMap = new Dictionary<string, GameObject>();
                foreach (var p in prefabs)
                {
                    if (p != null && p.prefab != null && !string.IsNullOrEmpty(p.id))
                    {
                        _prefabMap[p.id] = p.prefab;
                    }
                }
            }
            GameObject go;
            return !string.IsNullOrEmpty(id) && _prefabMap.TryGetValue(id, out go) ? go : null;
        }

        public Sprite GetSprite(string id)
        {
            if (_spriteMap == null)
            {
                _spriteMap = new Dictionary<string, Sprite>();
                foreach (var s in sprites)
                {
                    if (s != null && s.sprite != null && !string.IsNullOrEmpty(s.id))
                    {
                        _spriteMap[s.id] = s.sprite;
                    }
                }
            }
            Sprite sp;
            return !string.IsNullOrEmpty(id) && _spriteMap.TryGetValue(id, out sp) ? sp : null;
        }

        public float MassOf(string id)
        {
            foreach (var p in prefabs)
            {
                if (p != null && p.id == id && p.hasMass)
                {
                    return p.massKg;
                }
            }
            return 50f;
        }
    }
}
