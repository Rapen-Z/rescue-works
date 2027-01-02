using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RescueWorks.Editor;
using UnityEditor;
using UnityEngine;

namespace RescueWorks.Tests
{
    /// <summary>Editor-side integrity checks: what was imported must equal what the kit declares.</summary>
    public class AssetTests
    {
        private static readonly string[] KitIds =
        {
            "rw_recovery_truck_01", "rw_stranded_car_01", "rw_ground_anchor", "rw_pulley", "rw_modular_ramp",
            "rw_traction_plate", "rw_road_barrier", "rw_warning_cone", "rw_supply_crate", "rw_road_segment_8m",
            "rw_guardrail_4m", "rw_rock_01", "rw_rock_02", "rw_rock_03", "rw_pine_01", "rw_pine_02",
            "rw_cliff_chunk", "rw_tow_hook"
        };

        private static string GlbPath(string id)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "artkit_v0.1",
                "RescueWorks_ArtKit", "models", id + ".glb"));
        }

        private static int PrefabTriangles(GameObject prefab)
        {
            int tris = 0;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    tris += m.GetTriangles(s).Length / 3;
                }
            }
            return tris;
        }

        private static Transform Find(Transform root, string name)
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

        [Test]
        public void KitLibrary_ContainsEveryStandaloneAsset()
        {
            KitLibrary kit = RwResources.Kit;
            Assert.IsNotNull(kit, "KitLibrary.asset is in Resources");
            foreach (string id in KitIds)
            {
                Assert.IsNotNull(kit.GetPrefab(id), "prefab for " + id);
            }
            foreach (string sprite in new[] { "button_primary", "button_secondary", "panel_nineslice", "icon_anchor", "icon_winch", "icon_retry", "icon_pause", "icon_star" })
            {
                Assert.IsNotNull(kit.GetSprite(sprite), "sprite " + sprite);
            }
            Assert.IsNotNull(kit.terrainMaterial);
            Assert.IsNotNull(kit.ropeMaterial);
            Assert.IsNotNull(kit.skyboxMaterial, "skybox material is an asset so the shader survives stripping");
        }

        [Test]
        public void ImportedPrefabs_MatchSourceTriangleCounts()
        {
            foreach (string id in KitIds)
            {
                string path = GlbPath(id);
                Assert.IsTrue(File.Exists(path), "source GLB exists: " + path);
                GlbDocument doc = RescueWorks.Editor.GlbReader.Read(path);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/" + id + ".prefab");
                Assert.IsNotNull(prefab, "prefab " + id);
                Assert.AreEqual(doc.TotalTriangles, PrefabTriangles(prefab), id + " triangle count");
            }
        }

        [Test]
        public void TruckPrefab_KeepsFunctionalNodesAtModelledPositions()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/rw_recovery_truck_01.prefab");
            Assert.IsNotNull(prefab);
            // glTF is right-handed (+X = the vehicle's left); after the Unity mirror the node
            // called *_FL sits at +X. Positions are taken from the kit manifest (metres).
            string[,] expected =
            {
                { "steer_FL", "0.99", "0.49", "1.41" }, { "steer_FR", "-0.99", "0.49", "1.41" },
                { "wheel_RL", "0.99", "0.49", "-1.40" }, { "wheel_RR", "-0.99", "0.49", "-1.40" },
                { "winch_exit", "0", "1.30", "-2.44" }, { "winch_drum", "0", "1.72", "-1.78" },
                { "tow_front", "0", "0.91", "2.31" }, { "tow_rear", "0", "0.81", "-2.42" },
                { "camera_target", "0", "1.60", "0" }
            };
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < expected.GetLength(0); i++)
            {
                Transform t = Find(prefab.transform, expected[i, 0]);
                Assert.IsNotNull(t, "node " + expected[i, 0]);
                // world space of the prefab asset (root sits at the origin with identity rotation)
                Assert.AreEqual(new Vector3(float.Parse(expected[i, 1], inv), float.Parse(expected[i, 2], inv), float.Parse(expected[i, 3], inv)).ToString("0.00"),
                    t.position.ToString("0.00"), expected[i, 0] + " position");
            }
            Assert.AreEqual("steer_FL", Find(prefab.transform, "wheel_FL").parent.name, "front wheel hangs under its steering pivot");
            Assert.Greater(prefab.transform.GetChild(0).lossyScale.x, 0.9f, "no giant scale compensation");
            BoxCollider[] boxes = prefab.GetComponents<BoxCollider>();
            Assert.AreEqual(2, boxes.Length, "two chassis boxes from the kit physics sheet");
        }

        [Test]
        public void VehiclePrefabs_StandOnTheGroundPlane()
        {
            // real renderer bounds of the imported prefab: wheels touch y = 0 and nothing is below it
            foreach (string id in new[] { "rw_recovery_truck_01", "rw_stranded_car_01" })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/" + id + ".prefab");
                Assert.IsNotNull(prefab, id);
                Bounds total = new Bounds();
                bool first = true;
                int renderers = 0;
                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    renderers++;
                    if (first)
                    {
                        total = r.bounds;
                        first = false;
                    }
                    else
                    {
                        total.Encapsulate(r.bounds);
                    }
                }
                Debug.Log("[Test] " + id + " world bounds " + total.min.ToString("0.000") + " .. " + total.max.ToString("0.000") + " (" + renderers + " renderers)");
                Assert.IsFalse(first, id + " has renderers");
                Assert.Greater(total.min.y, -0.02f, id + ": nothing below the ground plane");
                Assert.Less(total.min.y, 0.02f, id + ": wheels touch the ground plane");
            }
        }

        [Test]
        public void CarPrefab_HasFourWheelsAndTwoHooks()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/rw_stranded_car_01.prefab");
            Assert.IsNotNull(prefab);
            foreach (string n in new[] { "wheel_FL", "wheel_FR", "wheel_RL", "wheel_RR", "steer_FL", "steer_FR", "tow_front", "tow_rear" })
            {
                Assert.IsNotNull(Find(prefab.transform, n), n);
            }
        }

        [Test]
        public void RoadTilesTowHooksAndTheToolPrefabs_HaveNoSolidColliders_VehiclesAndObstaclesDo()
        {
            // The tool prefabs stay without a collider (the preview under the pointer must not block the
            // placement checks); the boxes a placed anchor or pulley is solid with are added by
            // ToolFactory.Setup, pinned by ToolBoxes_MatchTheKitAndTheModels.
            foreach (string id in new[] { "rw_pulley", "rw_ground_anchor", "rw_road_segment_8m", "rw_tow_hook" })
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/" + id + ".prefab");
                Assert.AreEqual(0, p.GetComponentsInChildren<Collider>(true).Length, id + " has no solid collider on the prefab");
            }
            foreach (string id in new[] { "rw_guardrail_4m", "rw_road_barrier", "rw_supply_crate", "rw_rock_01", "rw_pine_01", "rw_traction_plate" })
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/" + id + ".prefab");
                Assert.Greater(p.GetComponentsInChildren<Collider>(true).Length, 0, id + " has a collider");
            }
        }

        [Test]
        public void ToolBoxes_MatchTheKitAndTheModels()
        {
            // The owner's G1 feedback: a vehicle drove straight over a placed anchor and pulley. The boxes
            // a placed tool is solid with (ToolFactory) are checked here against the kit's own suggestions
            // and against the models, so that neither can drift.
            // the file is pretty-printed; compare it without whitespace
            string text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText("Assets/RescueWorks/Art/Source/kit_physics.json"), @"\s+", "");
            int a = text.IndexOf("\"id\":\"rw_ground_anchor\"", System.StringComparison.Ordinal), p = text.IndexOf("\"id\":\"rw_pulley\"", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(a, 0, "the kit suggests a box for the anchor");
            Assert.Greater(p, a, "and one for the pulley, further down the file");
            StringAssert.Contains("\"type\":\"box\",\"center\":[0,0.11,0],\"size\":[0.52,0.22,0.52]", text.Substring(a, p - a), "the kit's box for the anchor's plate");
            StringAssert.Contains("\"type\":\"box\",\"center\":[0,0.36,0],\"size\":[0.37,0.72,0.38]", text.Substring(p), "the kit's box for the pulley");
            ToolFactory.SolidBox plate = ToolFactory.BoxesOf(ToolType.Anchor)[0], post = ToolFactory.BoxesOf(ToolType.Anchor)[1], block = ToolFactory.BoxesOf(ToolType.Pulley)[0];
            Assert.AreEqual(new Vector3(0f, 0.11f, 0f), plate.centre, "the plate: the kit's centre");
            Assert.AreEqual(new Vector3(0.52f, 0.22f, 0.52f), plate.size, "the kit's size");
            Assert.AreEqual(new Vector3(0f, 0.36f, 0f), block.centre, "the pulley's block: the kit's centre");
            Assert.AreEqual(new Vector3(0.37f, 0.72f, 0.38f), block.size, "the kit's size");
            Assert.AreEqual(0, ToolFactory.BoxesOf(ToolType.Ramp).Length, "a ramp brings its own collider on the prefab");

            // the models: the anchor's eye is the attach node, 0.73 m up; its ring reaches higher. The post's
            // box stands on the plate and ends no lower than the eye, and the truck's body (0.77 m off the
            // ground) cannot pass over it
            GameObject anchor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/rw_ground_anchor.prefab");
            GameObject pulley = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RescueWorks/Art/Prefabs/rw_pulley.prefab");
            Bounds anchorBounds = BoundsOf(anchor), pulleyBounds = BoundsOf(pulley);
            Assert.AreEqual(0f, anchorBounds.min.y, 0.05f, "the anchor stands on the ground");
            Assert.Greater(anchorBounds.max.y, 0.85f, "and is as tall as its eye (0.73 m) and ring");
            Assert.LessOrEqual(post.centre.y - post.size.y * 0.5f, plate.centre.y + plate.size.y * 0.5f, "the post's box stands on the plate");
            Assert.GreaterOrEqual(post.centre.y + post.size.y * 0.5f, ToolFactory.FindDeep(anchor.transform, "attach").localPosition.y, "and reaches the eye");
            Assert.LessOrEqual(post.centre.y + post.size.y * 0.5f, anchorBounds.max.y + 0.001f, "but not above the model");
            Assert.GreaterOrEqual(post.size.x, 0.36f, "as wide as the cap under the eye");
            Assert.LessOrEqual(post.size.x, anchorBounds.size.x, "and no wider than the model");
            Assert.LessOrEqual(block.centre.y - block.size.y * 0.5f, pulleyBounds.min.y, "the pulley's box reaches the ground");
            Assert.GreaterOrEqual(block.centre.y + block.size.y * 0.5f, pulleyBounds.max.y - 0.001f, "and the top of the model");
            Assert.GreaterOrEqual(block.size.x, pulleyBounds.size.x - 0.05f, "as wide as the model");
            Assert.GreaterOrEqual(block.size.z, pulleyBounds.size.z - 0.05f, "and as deep");
        }

        private static Bounds BoundsOf(GameObject prefab)
        {
            Bounds b = default(Bounds);
            bool first = true;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null)
                {
                    continue;
                }
                Bounds local = mf.sharedMesh.bounds;
                Vector3 min = prefab.transform.InverseTransformPoint(mf.transform.TransformPoint(local.min));
                Vector3 max = prefab.transform.InverseTransformPoint(mf.transform.TransformPoint(local.max));
                if (first)
                {
                    b = new Bounds((min + max) * 0.5f, max - min);
                    first = false;
                }
                else
                {
                    b.Encapsulate(min);
                    b.Encapsulate(max);
                }
            }
            return b;
        }

        [Test]
        public void Level_L01_DataIsValid()
        {
            LevelDefinition level = LevelLoader.Load("L01_cliff_rescue");
            Assert.IsNotNull(level);
            Assert.AreEqual("L01_cliff_rescue", level.id);
            Assert.IsNotNull(level.targets);
            Assert.IsTrue(level.targets.Length >= 1);
            Assert.Greater(level.ropeMaxLength, 10f);
            Assert.IsNotNull(level.solutions);
            Assert.GreaterOrEqual(level.solutions.Length, 2, "the first level ships with at least two scripted solutions");
            foreach (SolutionData s in level.solutions)
            {
                Assert.IsNotNull(s.link);
                Assert.GreaterOrEqual(s.link.Length, 2, s.name + " link");
                Assert.AreEqual("winch", s.link[0], s.name + " starts at the winch");
                foreach (string nodeId in s.link)
                {
                    Assert.IsTrue(nodeId == "winch" || nodeId.StartsWith("target:") || nodeId.Contains("anchor") || nodeId.Contains("pulley"),
                        s.name + ": node id '" + nodeId + "' follows the naming scheme");
                }
                bool usesPulley = false;
                foreach (ToolPlacement t in s.tools)
                {
                    usesPulley |= t.type == "pulley";
                }
                foreach (string nodeId in s.link)
                {
                    if (nodeId.Contains("pulley"))
                    {
                        Assert.IsTrue(usesPulley, s.name + ": a line through a pulley needs a pulley in tools");
                    }
                }
            }
            // the two scripted routes must differ in the rigging, not only in truck placement
            Assert.IsTrue(level.solutions[0].link.Length != level.solutions[1].link.Length
                          || level.solutions[0].tools.Length != level.solutions[1].tools.Length,
                "solutions use different rigging");
            // every parking pose of a scripted solution stands on the flat road shelf under all four wheels
            foreach (SolutionData s in level.solutions)
            {
                Vector3 pos = s.truck.Position;
                Quaternion rot = s.truck.Rotation;
                foreach (Vector2 wheel in new[] { new Vector2(-0.99f, 1.41f), new Vector2(0.99f, 1.41f), new Vector2(-0.99f, -1.4f), new Vector2(0.99f, -1.4f) })
                {
                    Vector3 w = pos + rot * new Vector3(wheel.x, 0f, wheel.y);
                    float h = TerrainBuilder.SampleHeight(level.terrain, w.x, w.z);
                    Assert.Less(Mathf.Abs(h), 0.02f, s.name + ": wheel at (" + w.x.ToString("0.0") + ", " + w.z.ToString("0.0") + ") is on the road shelf");
                }
            }
        }

        [Test]
        public void Level_L01_DragPathIsClimbable()
        {
            // The winch drags the car along z = 0 from its bench to the safe zone. That line must be one
            // continuous slope: a step (steeper than 42 degrees over a 0.25 m sample) would stall the pull.
            LevelDefinition level = LevelLoader.Load("L01_cliff_rescue");
            Assert.IsNotNull(level);
            const float z = 0f, step = 0.25f, maxRise = 0.9f; // rise per metre, tan(42 deg) ~ 0.9
            float start = level.safeZone.Center.x + 1f;
            float end = level.targets[0].pose.Position.x - 0.5f;
            float x = start;
            float worst = 0f, worstAt = 0f;
            var profile = new System.Text.StringBuilder();
            while (x < end)
            {
                float y0 = TerrainBuilder.SampleHeight(level.terrain, x, z);
                float y1 = TerrainBuilder.SampleHeight(level.terrain, x + step, z);
                float rise = (y0 - y1) / step; // positive when the path climbs toward the car
                if (rise > worst)
                {
                    worst = rise;
                    worstAt = x;
                }
                if (Mathf.Abs(x - Mathf.Round(x)) < 0.01f)
                {
                    profile.Append(x.ToString("0")).Append(':').Append(y0.ToString("0.00")).Append(' ');
                }
                Assert.LessOrEqual(rise, maxRise, "step in the drag path at x=" + x.ToString("0.00") + " (y " + y0.ToString("0.00") + " -> " + y1.ToString("0.00") + ")");
                x += step;
            }
            float road = TerrainBuilder.SampleHeight(level.terrain, 0.5f, z);
            float bench = TerrainBuilder.SampleHeight(level.terrain, level.targets[0].pose.Position.x, z);
            Debug.Log("[Test] drag path z=0: " + profile + "| worst climb " + worst.ToString("0.00") + " at x=" + worstAt.ToString("0.00")
                      + " | road y=" + road.ToString("0.00") + " bench y=" + bench.ToString("0.00") + " car spawn y=" + level.targets[0].pose.Position.y.ToString("0.00"));
            Assert.Less(Mathf.Abs(road), 0.01f, "safe zone sits on the flat road");
            Assert.Less(Mathf.Abs(bench + 9.9f), 0.01f, "bench is at its designed height under the car");
        }

        [Test]
        public void Project_GameLayersExist()
        {
            // Without these layers every object sits on Default and the cable's contact mask is empty:
            // the rope then ignores the cliff lip and pulls through the rock.
            foreach (string layerName in RescueWorks.Editor.ProjectSetup.GameLayers)
            {
                Assert.GreaterOrEqual(LayerMask.NameToLayer(layerName), 0, "layer is configured: " + layerName);
            }
            Assert.AreEqual(LayerMask.GetMask("Ground", "Prop"), RwResources.Mask("Ground", "Prop"), "contact mask is Ground | Prop");
            Assert.AreEqual(LayerMask.NameToLayer("Ground"), RwResources.Layer("Ground"));
        }

        [Test]
        public void AssetManifest_IsWrittenAndCountsMatch()
        {
            const string path = "Assets/RescueWorks/ASSET_MANIFEST.json";
            Assert.IsTrue(File.Exists(path), "ASSET_MANIFEST.json exists");
            string json = File.ReadAllText(path);
            Assert.IsTrue(json.Contains("\"id\""), "manifest lists assets");
            foreach (string id in KitIds)
            {
                Assert.IsTrue(json.Contains(id), "manifest contains " + id);
            }
            Assert.IsTrue(json.Contains("\"status\": \"imported\""), "assets are marked imported (verified only after tests)");
        }

        /// <summary>
        /// The S2 stage pack's models and icons (task T06) are in the project like the V0.1 kit's: prefabs, sprites,
        /// and an index entry each with the pack's SHA-256 of the source file.
        /// </summary>
        [Test]
        public void S2ModelsAndIcons_AreImportedAndIndexed()
        {
            KitLibrary kit = RwResources.Kit;
            Assert.IsNotNull(kit);
            string[] models = { "rw_heavy_recovery_6x6", "rw_wheel_loader_01", "rw_bridge_deck", "rw_support_stand", "rw_machinery_crate", "rw_mud_patch" };
            foreach (string id in models)
            {
                GameObject prefab = kit.GetPrefab(id);
                Assert.IsNotNull(prefab, "prefab for " + id);
                Assert.IsTrue(File.Exists("Assets/RescueWorks/Art/Models/" + id + ".glb"), "source GLB of " + id);
            }
            foreach (string sprite in new[] { "icon_pulley", "icon_build", "icon_sound", "icon_tension", "icon_touch" })
            {
                Assert.IsNotNull(kit.GetSprite(sprite), "sprite " + sprite);
            }
            const string path = "Assets/RescueWorks/ASSET_MANIFEST.json";
            string json = File.ReadAllText(path);
            Assert.IsTrue(json.Contains("\"sourcePack\": \"S2 stage pack\""), "the S2 models are told apart by pack");
            Assert.IsTrue(json.Contains("6d9391816abaed80cb5bfe139626552ed11586cd57b56a140bd537fc0aecb8e1"), "the heavy 6x6's SHA-256 is the pack's");
            Assert.IsTrue(json.Contains("8d96b636877e88a58efc6e1c37fc9bcc10d01a0cbb25c80a488dbd536cda9b87"), "the loader's SHA-256 is the pack's");
            // the loader's arm parts carry their colliders; the index names them by node
            Assert.IsTrue(json.Contains("BoxCollider@bucket") && json.Contains("BoxCollider@boom"), "the boom and bucket colliders are indexed");
            GameObject loader = kit.GetPrefab("rw_wheel_loader_01");
            Transform bucket = null, boom = null;
            foreach (Transform t in loader.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "bucket") bucket = t;
                if (t.name == "boom") boom = t;
            }
            Assert.IsNotNull(bucket, "bucket node");
            Assert.IsNotNull(boom, "boom node");
            Assert.IsNotNull(bucket.GetComponent<Collider>(), "the bucket has a collider");
            Assert.IsNotNull(boom.GetComponent<Collider>(), "the boom has a collider");
            Assert.AreEqual(6, CountWheels(kit.GetPrefab("rw_heavy_recovery_6x6")), "six wheel nodes on the heavy truck");
            Assert.AreEqual(4, CountWheels(loader), "four wheel nodes on the loader");
        }

        private static int CountWheels(GameObject prefab)
        {
            int n = 0;
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("wheel_", System.StringComparison.Ordinal) && t.GetComponent<MeshFilter>() == null)
                {
                    n++;
                }
            }
            return n;
        }
    }
}
