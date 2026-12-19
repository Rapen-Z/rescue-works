using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RescueWorks.Editor
{
    [Serializable]
    public sealed class KitCollider
    {
        public string type;
        public float[] center;
        public float[] size;
        public float radius;
        public float height;
    }

    [Serializable]
    public sealed class KitPhysicsEntry
    {
        public string id;
        public List<KitCollider> colliders;
        public bool hasMass;
        public float massKg;
        public float wheelRadius;
        public float wheelWidth;
    }

    [Serializable]
    public sealed class KitPhysicsDoc
    {
        public List<KitPhysicsEntry> entries;
    }

    /// <summary>
    /// Turns every GLB in Art/Models into a Unity prefab with native meshes, a shared URP
    /// material library and simplified colliders from the kit's physics suggestions.
    /// Functional empty nodes (wheel_*, steer_*, winch_*, tow_*, attach, sheave) are kept.
    /// </summary>
    public static class ArtKitImporter
    {
        public const string ModelsDir = "Assets/RescueWorks/Art/Models";
        public const string PrefabsDir = "Assets/RescueWorks/Art/Prefabs";
        public const string MeshesDir = "Assets/RescueWorks/Art/Meshes";
        public const string MaterialsDir = "Assets/RescueWorks/Art/Materials";
        public const string UiDir = "Assets/RescueWorks/Art/UI";
        public const string ResourcesDir = "Assets/RescueWorks/Resources";
        public const string PhysicsPath = "Assets/RescueWorks/Art/Source/kit_physics.json";

        /// <summary>Tools and thin surface props: no solid collision (placement rules prevent overlaps).</summary>
        private static readonly HashSet<string> NoCollider = new HashSet<string>
        {
            "rw_road_segment_8m", "rw_pulley", "rw_ground_anchor", "rw_tow_hook"
        };

        [MenuItem("Rescue Works/1. Import Art Kit (GLB -> Prefabs)")]
        public static void ImportAll()
        {
            EnsureFolder(PrefabsDir);
            EnsureFolder(MeshesDir);
            EnsureFolder(MaterialsDir);
            EnsureFolder(ResourcesDir);
            KitPhysicsDoc physics = LoadPhysics();
            var report = new List<string>();
            string[] files = Directory.GetFiles(ModelsDir, "*.glb");
            Array.Sort(files);
            AssetDatabase.Refresh();
            int totalTris = 0;
            foreach (var file in files)
            {
                int tris = ImportOne(file, physics, report);
                totalTris += tris;
            }
            foreach (var png in Directory.GetFiles(UiDir, "*.png"))
            {
                AssetDatabase.ImportAsset(png.Replace('\\', '/'));
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            KitLibraryBuilder.Rebuild();
            AssetManifestWriter.Write(physics, report);
            Debug.Log("[Import] " + files.Length + " GLB -> prefabs, " + totalTris + " triangles\n" + string.Join("\n", report.ToArray()));
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static KitPhysicsDoc LoadPhysics()
        {
            if (!File.Exists(PhysicsPath))
            {
                Debug.LogWarning("[Import] kit_physics.json missing; colliders skipped");
                return new KitPhysicsDoc { entries = new List<KitPhysicsEntry>() };
            }
            var doc = JsonUtility.FromJson<KitPhysicsDoc>(File.ReadAllText(PhysicsPath));
            if (doc.entries == null)
            {
                doc.entries = new List<KitPhysicsEntry>();
            }
            return doc;
        }

        public static string Sanitize(string name)
        {
            return name.Replace('/', '_').Replace('\\', '_').Replace(' ', '_');
        }

        private static Vector3 Mirror(float[] v)
        {
            return new Vector3(v != null && v.Length > 0 ? -v[0] : 0f, v != null && v.Length > 1 ? v[1] : 0f, v != null && v.Length > 2 ? v[2] : 0f);
        }

        private static int ImportOne(string file, KitPhysicsDoc physics, List<string> report)
        {
            GlbDocument doc = GlbReader.Read(file);
            var scene = EditorSceneManager.NewPreviewScene();
            var holder = new GameObject("__import_root");
            SceneManager.MoveGameObjectToScene(holder, scene);
            int n = doc.nodes.Count;
            var gos = new GameObject[n];
            for (int i = 0; i < n; i++)
            {
                GlbNode node = doc.nodes[i];
                gos[i] = new GameObject(Sanitize(node.name));
                Transform tr = gos[i].transform;
                tr.localPosition = node.local.GetPosition();
                tr.localRotation = node.local.rotation;
                tr.localScale = node.local.lossyScale;
            }
            foreach (int rootIndex in doc.sceneNodes)
            {
                gos[rootIndex].transform.SetParent(holder.transform, false);
            }
            for (int i = 0; i < n; i++)
            {
                foreach (int c in doc.nodes[i].children)
                {
                    gos[c].transform.SetParent(gos[i].transform, false);
                }
            }

            string meshFolder = MeshesDir + "/" + doc.id;
            EnsureFolder(meshFolder);
            // one asset per glTF mesh (nodes may share meshes or reuse names); the index keeps paths unique
            var meshAssets = new Mesh[doc.meshes.Count];
            for (int k = 0; k < doc.meshes.Count; k++)
            {
                meshAssets[k] = SaveMesh(doc.meshes[k].mesh,
                    meshFolder + "/" + k + "_" + Sanitize(doc.meshes[k].name) + ".asset");
            }
            for (int i = 0; i < n; i++)
            {
                if (doc.nodes[i].mesh < 0)
                {
                    continue;
                }
                GlbMesh gm = doc.meshes[doc.nodes[i].mesh];
                Mesh asset = meshAssets[doc.nodes[i].mesh];
                gos[i].AddComponent<MeshFilter>().sharedMesh = asset;
                MeshRenderer mr = gos[i].AddComponent<MeshRenderer>();
                var mats = new Material[gm.materials.Count];
                for (int k = 0; k < gm.materials.Count; k++)
                {
                    int mi = gm.materials[k];
                    mats[k] = GetMaterial(doc.materials[mi >= 0 && mi < doc.materials.Count ? mi : 0]);
                }
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // the kit wraps every asset in a "world" node; the prefab root is the asset node itself
            Transform prefabRoot = holder.transform;
            while (prefabRoot.childCount == 1 && prefabRoot.GetComponents<Component>().Length == 1)
            {
                prefabRoot = prefabRoot.GetChild(0);
            }
            GameObject rootGo = prefabRoot.gameObject;
            rootGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            AddColliders(rootGo, doc, physics);

            string prefabPath = PrefabsDir + "/" + doc.id + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
            EditorSceneManager.ClosePreviewScene(scene);

            var named = new List<string>();
            foreach (Transform t in saved.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<MeshFilter>() == null && t != saved.transform)
                {
                    named.Add(t.name);
                }
            }
            report.Add(doc.id + ": tris=" + doc.TotalTriangles + " meshes=" + doc.meshes.Count + " nodes=" + n
                       + " named=" + string.Join(",", named.ToArray())
                       + " bounds=" + doc.boundsMin.ToString("0.000") + ".." + doc.boundsMax.ToString("0.000")
                       + " -> " + prefabPath);
            return doc.TotalTriangles;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material GetMaterial(GlbMaterial src)
        {
            string path = MaterialsDir + "/rw_mat_" + Sanitize(src.name) + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            var mat = new Material(shader) { name = "rw_mat_" + src.name, enableInstancing = true };
            Color linear = src.baseColorSrgb.linear;
            // stylised polish on top of the kit's flat colours: glass reads as glossy, steel keeps a soft sheen
            float smoothness = 1f - src.roughness;
            if (src.name == "glass") smoothness = 0.88f;
            else if (src.name == "blackglass") smoothness = 0.72f;
            else if (src.metallic > 0.01f) smoothness = Mathf.Max(smoothness, 0.42f);
            mat.SetColor("_BaseColor", linear);
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", linear);
            }
            mat.SetFloat("_Metallic", src.metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness"))
            {
                mat.SetFloat("_Glossiness", smoothness);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddColliders(GameObject root, GlbDocument doc, KitPhysicsDoc physics)
        {
            if (NoCollider.Contains(doc.id))
            {
                return;
            }
            KitPhysicsEntry entry = physics.entries.Find(e => e.id == doc.id);
            if (entry == null || entry.colliders == null)
            {
                return;
            }
            foreach (var c in entry.colliders)
            {
                if (c == null)
                {
                    continue;
                }
                switch (c.type)
                {
                    case "box":
                        BoxCollider box = root.AddComponent<BoxCollider>();
                        box.center = Mirror(c.center);
                        box.size = new Vector3(c.size != null && c.size.Length > 0 ? c.size[0] : 1f,
                            c.size != null && c.size.Length > 1 ? c.size[1] : 1f, c.size != null && c.size.Length > 2 ? c.size[2] : 1f);
                        break;
                    case "capsule":
                        CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
                        cap.center = Mirror(c.center);
                        cap.radius = c.radius;
                        cap.height = c.height;
                        cap.direction = 1;
                        break;
                    case "convex_mesh":
                        MeshCollider mc = root.AddComponent<MeshCollider>();
                        mc.convex = true;
                        mc.sharedMesh = BuildCombinedCollisionMesh(root, doc.id);
                        break;
                    default:
                        Debug.LogWarning("[Import] " + doc.id + ": unknown collider type " + c.type);
                        break;
                }
            }
            if (doc.id == "rw_traction_plate")
            {
                root.AddComponent<SurfaceTag>().surface = SurfaceType.Traction;
                PhysicsMaterial pm = TractionMaterial();
                foreach (var col in root.GetComponents<Collider>())
                {
                    col.sharedMaterial = pm;
                }
            }
        }

        public static PhysicsMaterial TractionMaterial()
        {
            string path = MaterialsDir + "/Physic_Traction.physicMaterial";
            PhysicsMaterial existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null)
            {
                return existing;
            }
            var pm = new PhysicsMaterial("Traction") { staticFriction = 1.0f, dynamicFriction = 0.9f, bounciness = 0f };
            AssetDatabase.CreateAsset(pm, path);
            return pm;
        }

        private static Mesh BuildCombinedCollisionMesh(GameObject root, string id)
        {
            var positions = new List<Vector3>();
            var indices = new List<int>();
            Matrix4x4 inv = root.transform.worldToLocalMatrix;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null)
                {
                    continue;
                }
                Matrix4x4 ltw = inv * mf.transform.localToWorldMatrix;
                Vector3[] verts = m.vertices;
                int baseIndex = positions.Count;
                for (int i = 0; i < verts.Length; i++)
                {
                    positions.Add(ltw.MultiplyPoint3x4(verts[i]));
                }
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    int[] tris = m.GetTriangles(s);
                    for (int i = 0; i < tris.Length; i++)
                    {
                        indices.Add(tris[i] + baseIndex);
                    }
                }
            }
            var mesh = new Mesh { name = id + "_collision" };
            mesh.SetVertices(positions);
            mesh.SetTriangles(indices.ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = MeshesDir + "/" + id + "/" + id + "_collision.asset";
            return SaveMesh(mesh, path);
        }
    }

    /// <summary>Get-or-create helper for the project's generic materials.</summary>
    public static class MaterialFactory
    {
        public delegate Material Build(Shader shader);

        public static Material Ensure(string name, string shaderName, Build build)
        {
            ArtKitImporter.EnsureFolder(ArtKitImporter.MaterialsDir);
            string path = ArtKitImporter.MaterialsDir + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Materials] Shader not found: " + shaderName);
                return null;
            }
            Material m = build(shader);
            m.name = name;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static Material Lit(string name, Color color, float smoothness)
        {
            return Ensure(name, "Universal Render Pipeline/Lit", shader =>
            {
                var m = new Material(shader);
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", 0f);
                return m;
            });
        }

        public static Material Unlit(string name, Color color, bool transparent)
        {
            return Ensure(name, "Universal Render Pipeline/Unlit", shader =>
            {
                var m = new Material(shader);
                m.SetColor("_BaseColor", color);
                if (transparent)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                return m;
            });
        }

        public static Material Skybox()
        {
            return Ensure("rw_skybox", "Skybox/Procedural", shader =>
            {
                var m = new Material(shader);
                m.SetColor("_SkyTint", new Color(0.42f, 0.55f, 0.72f));
                m.SetColor("_GroundColor", new Color(0.40f, 0.45f, 0.42f));
                m.SetFloat("_AtmosphereThickness", 0.55f);
                m.SetFloat("_SunSize", 0.035f);
                m.SetFloat("_SunDisk", 0f);
                m.SetFloat("_Exposure", 1.15f);
                return m;
            });
        }
    }

    public static class KitLibraryBuilder
    {
        public const string LibraryPath = "Assets/RescueWorks/Resources/KitLibrary.asset";

        [MenuItem("Rescue Works/2. Rebuild Kit Library")]
        public static void Rebuild()
        {
            ArtKitImporter.EnsureFolder(ArtKitImporter.ResourcesDir);
            var lib = AssetDatabase.LoadAssetAtPath<KitLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<KitLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.prefabs.Clear();
            KitPhysicsDoc physics = ArtKitImporter.LoadPhysics();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { ArtKitImporter.PrefabsDir });
            Array.Sort(guids, (a, b) => string.CompareOrdinal(
                Path.GetFileName(AssetDatabase.GUIDToAssetPath(a)), Path.GetFileName(AssetDatabase.GUIDToAssetPath(b))));
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string id = Path.GetFileNameWithoutExtension(path);
                var entry = new KitLibrary.PrefabEntry { id = id, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) };
                KitPhysicsEntry pe = physics.entries.Find(x => x.id == id);
                if (pe != null)
                {
                    entry.hasMass = pe.hasMass;
                    entry.massKg = pe.massKg;
                }
                lib.prefabs.Add(entry);
            }
            lib.sprites.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtKitImporter.UiDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                lib.sprites.Add(new KitLibrary.SpriteEntry
                {
                    id = Path.GetFileNameWithoutExtension(path),
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path)
                });
            }
            lib.terrainMaterial = MaterialFactory.Lit("rw_terrain", Color.white, 0.04f);
            lib.ropeMaterial = MaterialFactory.Unlit("rw_rope", new Color(0.20f, 0.24f, 0.28f), false);
            lib.markerMaterial = MaterialFactory.Unlit("rw_marker", Color.white, false);
            lib.ghostValidMaterial = MaterialFactory.Unlit("rw_ghost_valid", new Color(0.30f, 0.85f, 0.45f, 0.45f), true);
            lib.ghostInvalidMaterial = MaterialFactory.Unlit("rw_ghost_invalid", new Color(0.95f, 0.25f, 0.20f, 0.45f), true);
            lib.safeZoneMaterial = MaterialFactory.Unlit("rw_safezone", Color.white, true);
            lib.skyboxMaterial = MaterialFactory.Skybox();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log("[KitLibrary] " + lib.prefabs.Count + " prefabs, " + lib.sprites.Count + " sprites");
        }
    }

    /// <summary>Writes the in-project asset index (ASSET_MANIFEST.json) from what is actually imported.</summary>
    public static class AssetManifestWriter
    {
        [Serializable]
        public sealed class NamedNode
        {
            public string name;
            public float[] worldPosition;
        }

        [Serializable]
        public sealed class AssetEntry
        {
            public string id;
            public string source;
            public string prefab;
            public int triangles;
            public int meshes;
            public int materials;
            public float[] boundsMin;
            public float[] boundsMax;
            public string[] colliders;
            public NamedNode[] namedNodes;
            public string status;
            public string license;
            public string notes;
        }

        [Serializable]
        public sealed class SpriteEntry
        {
            public string id;
            public string path;
            public string status;
        }

        [Serializable]
        public sealed class Manifest
        {
            public string project;
            public string version;
            public string coordinateSystem;
            public List<AssetEntry> assets = new List<AssetEntry>();
            public List<SpriteEntry> sprites = new List<SpriteEntry>();
        }

        public const string ManifestPath = "Assets/RescueWorks/ASSET_MANIFEST.json";

        public static void Write(KitPhysicsDoc physics, List<string> importLog)
        {
            var manifest = new Manifest
            {
                project = "Rescue Works",
                version = "0.1.0",
                coordinateSystem = "Unity (left-handed, Y up, +Z forward). glTF X mirrored, winding reversed."
            };
            string[] glbs = Directory.GetFiles(ArtKitImporter.ModelsDir, "*.glb");
            Array.Sort(glbs);
            foreach (var glb in glbs)
            {
                string id = Path.GetFileNameWithoutExtension(glb);
                string prefabPath = ArtKitImporter.PrefabsDir + "/" + id + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                GlbDocument doc = GlbReader.Read(glb);
                var entry = new AssetEntry
                {
                    id = id,
                    source = "artkit_v0.1/RescueWorks_ArtKit/models/" + id + ".glb",
                    prefab = prefab != null ? prefabPath : "",
                    triangles = doc.TotalTriangles,
                    meshes = doc.meshes.Count,
                    boundsMin = new[] { doc.boundsMin.x, doc.boundsMin.y, doc.boundsMin.z },
                    boundsMax = new[] { doc.boundsMax.x, doc.boundsMax.y, doc.boundsMax.z },
                    status = prefab != null ? "imported" : "missing",
                    license = "Procedural, generated for this project (see docs/ASSET_LICENSES.md)",
                    notes = "Static composition reference only; rebuilt as separate objects by LevelBuilder"
                };
                if (prefab != null)
                {
                    var cols = new List<string>();
                    var mats = new HashSet<string>();
                    var named = new List<NamedNode>();
                    foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                    {
                        MeshRenderer mr = t.GetComponent<MeshRenderer>();
                        if (mr != null)
                        {
                            foreach (var m in mr.sharedMaterials)
                            {
                                if (m != null)
                                {
                                    mats.Add(m.name);
                                }
                            }
                        }
                        else if (t != prefab.transform)
                        {
                            named.Add(new NamedNode { name = t.name, worldPosition = new[] { t.position.x, t.position.y, t.position.z } });
                        }
                    }
                    foreach (var c in prefab.GetComponents<Collider>())
                    {
                        string type = c.GetType().Name;
                        if (c is MeshCollider && ((MeshCollider)c).convex)
                        {
                            type = "convex_mesh";
                        }
                        cols.Add(type);
                    }
                    entry.colliders = cols.ToArray();
                    entry.materials = mats.Count;
                    entry.namedNodes = named.ToArray();
                }
                else
                {
                    entry.colliders = new string[0];
                    entry.namedNodes = new NamedNode[0];
                }
                manifest.assets.Add(entry);
            }
            foreach (var png in Directory.GetFiles(ArtKitImporter.UiDir, "*.png"))
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(png.Replace('\\', '/'));
                manifest.sprites.Add(new SpriteEntry
                {
                    id = Path.GetFileNameWithoutExtension(png),
                    path = png.Replace('\\', '/'),
                    status = s != null ? "imported" : "missing"
                });
            }
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(manifest, true));
            AssetDatabase.ImportAsset(ManifestPath);
            Debug.Log("[Manifest] wrote " + ManifestPath + " (" + manifest.assets.Count + " assets, "
                      + manifest.sprites.Count + " sprites)");
        }
    }

    /// <summary>Imports the kit's UI PNGs as crisp alpha sprites with nine-slice borders.</summary>
    public sealed class UiTexturePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtKitImporter.UiDir + "/", StringComparison.Ordinal))
            {
                return;
            }
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 256;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (name == "button_primary" || name == "button_secondary")
            {
                ti.spriteBorder = new Vector4(23f, 20f, 23f, 20f);
            }
            else if (name == "panel_nineslice")
            {
                ti.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            }
            else
            {
                ti.spriteBorder = Vector4.zero;
            }
        }
    }
}
