using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RescueWorks
{
    /// <summary>Shared asset and layer lookups with safe fallbacks.</summary>
    public static class RwResources
    {
        private static KitLibrary _kit;

        public static KitLibrary Kit
        {
            get
            {
                if (_kit == null)
                {
                    _kit = Resources.Load<KitLibrary>("KitLibrary");
                }
                return _kit;
            }
            set { _kit = value; }
        }

        public static int Layer(string name)
        {
            int idx = LayerMask.NameToLayer(name);
            return idx >= 0 ? idx : 0;
        }

        public static int Mask(params string[] names)
        {
            int mask = 0;
            foreach (var n in names)
            {
                int idx = LayerMask.NameToLayer(n);
                if (idx >= 0)
                {
                    mask |= 1 << idx;
                }
            }
            // without the project layers everything sits on Default: queries must keep working there
            // (an empty mask would silently switch the cable's rope-over-rock sampling off)
            return mask != 0 ? mask : 1;
        }
    }

    public sealed class BuiltLevel
    {
        public LevelDefinition Level;
        public GameObject Root;
        public GameObject Terrain;
        public VehiclePhysics Truck;
        public VehiclePhysics Target;
        public GameObject SafeZoneVisual;
        public WinchSystem Winch;
        /// <summary>The level's parked machines, in level-data order.</summary>
        public readonly List<VehiclePhysics> Parked = new List<VehiclePhysics>();
    }

    /// <summary>Assembles a playable scene from a LevelDefinition at load time.</summary>
    public static class LevelBuilder
    {
        private static PhysicsMaterial _soil;
        private static PhysicsMaterial _vehicle;

        public static BuiltLevel Build(LevelDefinition level)
        {
            if (level == null)
            {
                return null;
            }
            SurfaceClassifier.ClearCache();
            var root = new GameObject("Level_" + level.id);
            var built = new BuiltLevel { Level = level, Root = root };
            built.Terrain = BuildTerrain(level, root.transform);
            BuildProps(level, root.transform);
            for (int i = 0; level.parked != null && i < level.parked.Length; i++)
            {
                SpawnData p = level.parked[i];
                if (p == null)
                {
                    continue;
                }
                VehiclePhysics v = SpawnVehicle(p, RoleOf(p.tuning), VehiclePhysics.Tuning.ForName(p.tuning), root.transform, "parked" + i);
                if (v != null)
                {
                    v.tuning.drivable = false;
                    // a parked machine's brake holds its weight on a slope, unlike the stranded car's handbrake
                    v.tuning.parkingBrakeTorque = 4000f;
                    v.ParkingBrake = true;
                    LoaderArm parkedArm = v.GetComponent<LoaderArm>();
                    if (parkedArm != null)
                    {
                        parkedArm.enabled = false;
                    }
                    built.Parked.Add(v);
                }
            }
            built.Truck = SpawnVehicle(level.truck, VehicleRole.Truck, VehiclePhysics.Tuning.Truck(), root.transform, "truck");
            if (built.Truck != null)
            {
                built.Winch = AttachWinch(built.Truck, level.ropeMaxLength, level.winchMaxTensionN);
            }
            if (level.targets != null && level.targets.Length > 0)
            {
                built.Target = SpawnVehicle(level.targets[0], VehicleRole.Car, VehiclePhysics.Tuning.Car(), root.transform, "target");
                for (int i = 1; i < level.targets.Length; i++)
                {
                    SpawnVehicle(level.targets[i], VehicleRole.Car, VehiclePhysics.Tuning.Car(), root.transform, "target" + i);
                }
            }
            built.SafeZoneVisual = BuildSafeZone(level, root.transform);
            ApplyEnvironment(level, root.transform);
            return built;
        }

        private static PhysicsMaterial SoilMaterial
        {
            get
            {
                if (_soil == null)
                {
                    _soil = new PhysicsMaterial("Soil") { staticFriction = 0.7f, dynamicFriction = 0.55f, bounciness = 0f };
                }
                return _soil;
            }
        }

        public static PhysicsMaterial VehicleMaterial
        {
            get
            {
                if (_vehicle == null)
                {
                    _vehicle = new PhysicsMaterial("VehicleBody") { staticFriction = 0.45f, dynamicFriction = 0.4f, bounciness = 0.02f };
                }
                return _vehicle;
            }
        }

        private static GameObject BuildTerrain(LevelDefinition level, Transform parent)
        {
            TerrainData t = level.terrain;
            // mesh + facet colours + albedo come from one pass (~0.1 s), so no baked texture is needed.
            // The mesh the camera sees has the shelf lowered under the road tiles (TerrainBuilder.ShelfDip).
            Color[] facets;
            Mesh mesh = TerrainBuilder.BuildMesh(t, out facets, true);
            var go = new GameObject("Terrain");
            go.transform.SetParent(parent, false);
            go.layer = RwResources.Layer("Ground");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material baseMat = RwResources.Kit != null ? RwResources.Kit.terrainMaterial : null;
            Material mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Standard"));
            Texture2D albedo = TerrainBuilder.BuildAlbedo(t, facets);
            mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", albedo);
            }
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            SurfaceTag tag = go.AddComponent<SurfaceTag>();
            tag.terrain = t;
            MeshCollider mc = go.AddComponent<MeshCollider>();
            // the vehicles drive on the real heights, so the wheels rest on the tiles' visible surface
            mc.sharedMesh = TerrainBuilder.BuildMesh(t);
            mc.sharedMaterial = SoilMaterial;
            go.isStatic = true;
            return go;
        }

        private static void BuildProps(LevelDefinition level, Transform parent)
        {
            if (level.props == null)
            {
                return;
            }
            foreach (var p in level.props)
            {
                if (p == null)
                {
                    continue;
                }
                GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab(p.prefab) : null;
                if (prefab == null)
                {
                    Debug.LogWarning("[Level] Prefab missing: " + p.prefab);
                    continue;
                }
                Vector3 pos = p.pose.Position;
                Quaternion rot = p.pose.Rotation;
                int count = Mathf.Max(1, p.count);
                for (int c = 0; c < count; c++)
                {
                    Vector3 place = pos;
                    Quaternion placeRot = rot;
                    float placeScale = p.scale;
                    if (p.jitter > 0f || p.yawJitter > 0f || p.scaleJitter > 0f)
                    {
                        float r1 = Scatter(p.seed, c, 1), r2 = Scatter(p.seed, c, 2), r3 = Scatter(p.seed, c, 3), r4 = Scatter(p.seed, c, 4);
                        place.x += (r1 * 2f - 1f) * p.jitter;
                        place.z += (r2 * 2f - 1f) * p.jitter;
                        placeRot = rot * Quaternion.Euler(0f, (r3 * 2f - 1f) * p.yawJitter, 0f);
                        placeScale = p.scale * (1f + (r4 * 2f - 1f) * p.scaleJitter);
                    }
                    if (p.snapToTerrain)
                    {
                        place.y = TerrainBuilder.SampleHeight(level.terrain, place.x, place.z);
                    }
                    if (InKeepOut(level, place))
                    {
                        pos += p.Step;
                        continue;       // cleared for a parked machine (see LevelDefinition.keepOut)
                    }
                    var go = UnityEngine.Object.Instantiate(prefab, place, placeRot);
                    go.name = p.prefab + (count > 1 ? "_" + c : "");
                    go.transform.SetParent(parent, true);
                    int propLayer = RwResources.Layer("Prop");
                    foreach (Transform tr in go.GetComponentsInChildren<Transform>(true))
                    {
                        tr.gameObject.layer = propLayer;
                    }
                    if (Mathf.Abs(placeScale - 1f) > 0.0001f)
                    {
                        go.transform.localScale = Vector3.one * placeScale;
                    }
                    if (p.noCollider)
                    {
                        foreach (var col in go.GetComponentsInChildren<Collider>(true))
                        {
                            col.enabled = false;
                            UnityEngine.Object.Destroy(col);
                        }
                    }
                    // a tree's crown has no collider of its own: give the camera something to notice (D-CAM-1)
                    if (!p.dynamicObject && p.prefab.StartsWith("rw_pine", StringComparison.Ordinal))
                    {
                        go.AddComponent<CameraOccluder>();
                    }
                    if (p.dynamicObject)
                    {
                        Rigidbody rb = go.AddComponent<Rigidbody>();
                        rb.mass = p.mass > 0f ? p.mass : (RwResources.Kit != null ? RwResources.Kit.MassOf(p.prefab) : 50f);
                        rb.interpolation = RigidbodyInterpolation.Interpolate;
                        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    }
                    else
                    {
                        go.isStatic = true;
                    }
                    pos += p.Step;
                }
            }
        }

        /// <summary>True when a world point lies in one of the level's keep-out boxes (their height is not looked at).</summary>
        public static bool InKeepOut(LevelDefinition level, Vector3 point)
        {
            if (level.keepOut == null)
            {
                return false;
            }
            foreach (BoxData b in level.keepOut)
            {
                if (b == null)
                {
                    continue;
                }
                Vector3 d = point - b.Center;
                if (Mathf.Abs(b.yaw) > 0.01f)
                {
                    d = Quaternion.Euler(0f, -b.yaw, 0f) * d;
                }
                Vector3 h = b.Size * 0.5f;
                if (Mathf.Abs(d.x) <= h.x && Mathf.Abs(d.z) <= h.z)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Deterministic 0..1 scatter value for prop instance c.</summary>
        public static float Scatter(int seed, int c, int channel)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093) ^ (uint)(c * 19349663) ^ (uint)(channel * 83492791);
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Attach the powered winch to a truck: the cable start lives on the kit's winch_exit node.</summary>
        public static WinchSystem AttachWinch(VehiclePhysics truck, float maxRope, float maxTension)
        {
            if (truck == null)
            {
                return null;
            }
            WinchSystem w = truck.gameObject.AddComponent<WinchSystem>();
            w.Vehicle = truck;
            Transform exitNode = ToolFactory.FindDeep(truck.transform, "winch_exit");
            if (exitNode != null)
            {
                CableNode wn = ToolFactory.AddNode(exitNode, CableNodeKind.Winch, "winch", "Winch", null);
                wn.ResolveBody();
                w.Node = wn;
                wn.winch = w;
            }
            w.Drum = ToolFactory.FindDeep(truck.transform, "winch_drum");
            w.MaxRopeLength = maxRope;
            w.MaxTension = maxTension;
            return w;
        }

        /// <summary>The role a tuning preset name stands for (used for the parked machines).</summary>
        public static VehicleRole RoleOf(string tuning)
        {
            switch (tuning)
            {
                case "heavy":
                    return VehicleRole.HeavyTruck;
                case "loader":
                    return VehicleRole.Loader;
                case "car":
                    return VehicleRole.Car;
                default:
                    return VehicleRole.Truck;
            }
        }

        public static VehiclePhysics SpawnVehicle(SpawnData s, VehicleRole role, VehiclePhysics.Tuning tuning, Transform parent, string idPrefix)
        {
            if (s == null)
            {
                return null;
            }
            if (!string.IsNullOrEmpty(s.tuning))
            {
                tuning = VehiclePhysics.Tuning.ForName(s.tuning);
                role = RoleOf(s.tuning);
            }
            GameObject prefab = RwResources.Kit != null ? RwResources.Kit.GetPrefab(s.prefab) : null;
            if (prefab == null)
            {
                Debug.LogError("[Level] Vehicle prefab missing: " + s.prefab);
                return null;
            }
            int layer = RwResources.Layer("Vehicle");
            var go = UnityEngine.Object.Instantiate(prefab, s.pose.Position, s.pose.Rotation);
            go.name = role == VehicleRole.Truck ? "Truck" : role == VehicleRole.Car ? "Car" : role == VehicleRole.HeavyTruck ? "HeavyTruck" : "Loader";
            go.transform.SetParent(parent, true);
            foreach (Transform tr in go.GetComponentsInChildren<Transform>(true))
            {
                tr.gameObject.layer = layer;
            }
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
            {
                col.sharedMaterial = VehicleMaterial;
                col.isTrigger = false;
                col.enabled = true;
            }
            go.SetActive(false);
            VehiclePhysics v = go.AddComponent<VehiclePhysics>();
            v.role = role;
            v.tuning = tuning;
            go.AddComponent<DamageMonitor>();
            if (role == VehicleRole.Loader)
            {
                go.AddComponent<LoaderArm>();
            }
            // activating the prefab runs VehiclePhysics.Awake -> Setup with the tuning assigned above;
            // calling Setup() again here would leave a second wheel set alive until the end of the frame
            go.SetActive(true);
            if (!v.IsInitialised)
            {
                v.Setup();
            }
            v.CaptureInitialPose();

            Transform tf = ToolFactory.FindDeep(go.transform, "tow_front");
            if (tf != null)
            {
                CableNode n = ToolFactory.AddNode(tf, CableNodeKind.Hook, idPrefix + ":front", "Front tow hook", null);
                n.ResolveBody();
            }
            Transform tr2 = ToolFactory.FindDeep(go.transform, "tow_rear");
            if (tr2 != null)
            {
                CableNode n = ToolFactory.AddNode(tr2, CableNodeKind.Hook, idPrefix + ":rear", "Rear tow hook", null);
                n.ResolveBody();
            }
            return v;
        }

        private static GameObject BuildSafeZone(LevelDefinition level, Transform parent)
        {
            BoxData z = level.safeZone;
            var go = new GameObject("SafeZoneVisual");
            go.transform.SetParent(parent, false);
            go.transform.position = z.Center + Vector3.up * 0.06f;
            go.transform.rotation = Quaternion.Euler(0f, z.yaw, 0f);
            var mesh = new Mesh { name = "SafeZoneQuad" };
            float w = z.Size.x, d = z.Size.z;
            mesh.vertices = new[]
            {
                new Vector3(-w / 2f, 0f, -d / 2f), new Vector3(-w / 2f, 0f, d / 2f),
                new Vector3(w / 2f, 0f, -d / 2f), new Vector3(w / 2f, 0f, d / 2f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material baseMat = RwResources.Kit != null ? RwResources.Kit.safeZoneMaterial : null;
            Material mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
            Texture2D tex = SafeZoneTexture.Build();
            mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
            }
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// The sun is created under the level root, so unloading the level takes it away. It used to be a
        /// separate scene object that survived Shutdown (found 2027-01-01): every level loaded into a running
        /// game added another shadowless directional light, and a second one doubles the light on everything
        /// outside the shadows.
        /// </summary>
        public static void ApplyEnvironment(LevelDefinition level, Transform parent)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(parent, false);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.shadowResolution = LightShadowResolution.Medium;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.6f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -38f, 0f);
            RenderSettings.sun = sun;

            Material sky = RwResources.Kit != null ? RwResources.Kit.skyboxMaterial : null;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Unity 6 names: the trilight colours carry a *Color suffix
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.60f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.27f, 0.24f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.79f, 0.86f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 260f;
        }
    }

    /// <summary>Paints the safe-zone decal (rounded outline + hatch) at runtime.</summary>
    public static class SafeZoneTexture
    {
        public static Texture2D Build(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SafeZoneDecal",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            Color c = new Color(0.25f, 0.80f, 0.65f);
            float border = 0.035f, radius = 0.07f;
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                    float d = Sdf(x, y, 1f - border * 0.5f, radius);
                    float outline = Mathf.Clamp01((border * 0.5f - Mathf.Abs(d)) * size * 0.5f + 0.5f);
                    float hatch = 0f;
                    if (d < 0f)
                    {
                        float s = (x + y) * 9f;
                        hatch = (1f - Mathf.Clamp01((Mathf.Abs(s - Mathf.Round(s)) - 0.18f) * 12f)) * 0.22f;
                    }
                    float a = Mathf.Max(outline * 0.95f, hatch + (d < 0f ? 0.07f : 0f));
                    px[j * size + i] = new Color(c.r, c.g, c.b, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static float Sdf(float px, float py, float half, float r)
        {
            float qx = Mathf.Abs(px) - (half - r), qy = Mathf.Abs(py) - (half - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
