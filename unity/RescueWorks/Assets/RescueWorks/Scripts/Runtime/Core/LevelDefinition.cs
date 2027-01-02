using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>Position + Euler rotation in degrees, JSON friendly.</summary>
    [Serializable]
    public sealed class PoseData
    {
        public float[] position = { 0f, 0f, 0f };
        public float pitch;
        public float yaw;
        public float roll;

        public Vector3 Position => new Vector3(At(position, 0), At(position, 1), At(position, 2));
        public Quaternion Rotation => Quaternion.Euler(pitch, yaw, roll);

        public PoseData() { }

        public PoseData(Vector3 pos, float yawDeg, float pitchDeg = 0f)
        {
            position = new[] { pos.x, pos.y, pos.z };
            yaw = yawDeg;
            pitch = pitchDeg;
        }

        private static float At(float[] a, int i)
        {
            return a != null && a.Length > i ? a[i] : 0f;
        }
    }

    [Serializable]
    public sealed class BoxData
    {
        public float[] center = { 0f, 0f, 0f };
        public float[] size = { 1f, 1f, 1f };
        public float yaw;

        public Vector3 Center => new Vector3(Center0, Center1, Center2);
        public Vector3 Size => new Vector3(Size0, Size1, Size2);

        private float Center0 => center != null && center.Length > 0 ? center[0] : 0f;
        private float Center1 => center != null && center.Length > 1 ? center[1] : 0f;
        private float Center2 => center != null && center.Length > 2 ? center[2] : 0f;
        private float Size0 => size != null && size.Length > 0 ? size[0] : 1f;
        private float Size1 => size != null && size.Length > 1 ? size[1] : 1f;
        private float Size2 => size != null && size.Length > 2 ? size[2] : 1f;
    }

    /// <summary>A repeated placement of one kit prefab (road tiles, guardrail runs).</summary>
    [Serializable]
    public sealed class PropData
    {
        public string prefab;
        public PoseData pose = new PoseData();
        public float scale = 1f;
        public int count = 1;
        public float[] step = { 0f, 0f, 0f };
        /// <summary>Give the instance a Rigidbody so it can be pushed (mass from kit physics).</summary>
        public bool dynamicObject;
        /// <summary>Mass override for dynamic props (0 = kit value).</summary>
        public float mass;
        /// <summary>Ignore the collider baked into the prefab (purely decorative).</summary>
        public bool noCollider;
        /// <summary>Drop the instance onto the procedural terrain (y from the heightfield).</summary>
        public bool snapToTerrain;
        /// <summary>Deterministic per-instance scatter: position radius (m), yaw (deg), scale (fraction).</summary>
        public float jitter;
        public float yawJitter;
        public float scaleJitter;
        public int seed = 1;

        public Vector3 Step => new Vector3(At(step, 0), At(step, 1), At(step, 2));

        private static float At(float[] a, int i)
        {
            return a != null && a.Length > i ? a[i] : 0f;
        }
    }

    [Serializable]
    public sealed class TerrainBench
    {
        public float cx, cz, inner = 2f, outer = 4.5f, y;
    }

    /// <summary>
    /// A straight debris ramp cut into the cliff along +X between (x0, y0) and (x1, y1), confined
    /// to a band of half width around z. It is what makes the cliff recoverable: the stranded
    /// vehicle is dragged up it instead of up the raw cliff face.
    /// </summary>
    [Serializable]
    public sealed class TerrainRamp
    {
        public float x0, y0, x1 = 10f, y1 = -5f;
        public float z;
        public float halfWidth = 3.5f;
    }

    /// <summary>
    /// Parameters of the procedural heightfield. Unity axes: X right, Y up, Z along the road.
    /// The road shelf spans [wallX, edgeX] at y = 0; the cliff drops beyond +X.
    /// </summary>
    [Serializable]
    public sealed class TerrainData
    {
        public float[] origin = { -70f, -100f };         // min corner (x, z)
        public float[] size = { 220f, 200f };            // extent (x, z)
        public float cell = 1f;
        public float edgeX = 4.5f;                       // end of the flat shoulder
        public float wallX = -7.5f;                      // rock wall starts rising here
        public float wallSlope = 1.9f;
        public float wallMaxHeight = 26f;
        public float valleyDepth = 24f;
        /// <summary>Far side of the valley: terrain rises again from here.</summary>
        public float farWallX = 62f;
        public float farWallSlope = 0.85f;
        public float farWallMaxHeight = 62f;
        /// <summary>Piecewise-linear drop beyond the edge: dx points (same length as drop).</summary>
        public float[] profileDx = { 0f, 0.9f, 1.4f, 3.1f, 3.8f };
        public float[] profileDrop = { 0f, 0.5f, 1.0f, 6.4f, 7.2f };
        public float talusSlope = 0.5f;                  // rise per metre of x (tan of the scree angle)
        public float noiseAmp = 0.45f;
        public float noiseScale = 0.11f;
        public int seed = 11;
        public float texelSize = 0.5f;
        public TerrainBench[] benches = new TerrainBench[0];
        public TerrainRamp[] ramps = new TerrainRamp[0];

        public float OriginX => origin != null && origin.Length > 0 ? origin[0] : 0f;
        public float OriginZ => origin != null && origin.Length > 1 ? origin[1] : 0f;
        public float SizeX => size != null && size.Length > 0 ? size[0] : 1f;
        public float SizeZ => size != null && size.Length > 1 ? size[1] : 1f;
    }

    [Serializable]
    public sealed class SpawnData
    {
        public string prefab = "rw_recovery_truck_01";
        public PoseData pose = new PoseData();
        /// <summary>Tuning preset by name (truck, car, heavy, loader); empty keeps the role's default.</summary>
        public string tuning = "";

        public SpawnData() { }

        public SpawnData(string prefabId, Vector3 position, float yawDeg, float pitchDeg = 0f)
        {
            prefab = prefabId;
            pose = new PoseData(position, yawDeg, pitchDeg);
        }
    }

    [Serializable]
    public sealed class BudgetData
    {
        public int anchor = 2;
        public int pulley = 2;
        public int ramp = 2;
    }

    [Serializable]
    public sealed class StarGoals
    {
        /// <summary>Tools placed (anchors + pulleys) must not exceed this for the gear star.</summary>
        public int leanGearMaxTools = 2;
        /// <summary>Combined normalised damage (0..1 per vehicle) must stay below this.</summary>
        public float zeroDamageBelow = 0.06f;
        public float timeTargetSec = 180f;
    }

    [Serializable]
    public sealed class ToolPlacement
    {
        public string type = "anchor";           // anchor | pulley | ramp
        public float[] position = { 0f, 0f, 0f }; // for anchors
        public float yaw;
        public int onAnchor = 0;                  // for pulleys: index of the anchor in this list
    }

    /// <summary>
    /// A scripted, test-verified way to finish the level. Node names: "winch", "target:front",
    /// "target:rear", "truck:front", "truck:rear", "anchor{i}:attach", "pulley{i}:sheave".
    /// </summary>
    [Serializable]
    public sealed class SolutionData
    {
        public string name = "direct_pull";
        public string summary = "";
        public PoseData truck = new PoseData();
        public ToolPlacement[] tools = new ToolPlacement[0];
        public string[] link = { "winch", "target:rear" };
        public float winchSeconds = 60f;
        public float settleSeconds = 1.5f;
    }

    [Serializable]
    public sealed class LevelDefinition
    {
        public string id = "L00";
        public string title = "Untitled";
        public string region = "mountain_road";
        public string briefing = "";
        public SpawnData truck = new SpawnData();
        public SpawnData[] targets = { new SpawnData() };
        public BoxData safeZone = new BoxData();
        public BudgetData budget = new BudgetData();
        public float failY = -30f;
        /// <summary>Seconds the car has to rest in the safe zone before the rescue counts (design seed stable_seconds).</summary>
        public float winHoldTime = 2f;
        /// <summary>Speed (m/s) below which the car counts as at rest (design seed target_speed_mps).</summary>
        public float restSpeedMax = 0.35f;
        /// <summary>Spin (rad/s) below which the car counts as at rest.</summary>
        public float restSpinMax = 0.6f;
        public float ropeMaxLength = 40f;
        public float winchMaxTensionN = 32000f;
        public StarGoals stars = new StarGoals();
        public TerrainData terrain = new TerrainData();
        public PropData[] props = new PropData[0];
        /// <summary>Vehicles standing on the scene (support machines): real bodies with their parking brake on, nobody drives them.</summary>
        public SpawnData[] parked = new SpawnData[0];
        /// <summary>Boxes (world space) where no scattered prop is placed: a lay-by cleared for the parked machines.</summary>
        public BoxData[] keepOut = new BoxData[0];
        public SpawnData[] staticAnchors = new SpawnData[0];
        public SolutionData[] solutions = new SolutionData[0];
        public string[] hints = new string[0];

        public int ToolCount(ToolType type)
        {
            if (type == ToolType.Anchor)
            {
                return budget.anchor;
            }
            return type == ToolType.Pulley ? budget.pulley : budget.ramp;
        }
    }

    public enum ToolType
    {
        Anchor,
        Pulley,
        Ramp
    }

    public static class LevelLoader
    {
        public const string Folder = "Levels/";

        public static LevelDefinition Load(string id)
        {
            var asset = Resources.Load<TextAsset>(Folder + id);
            if (asset == null)
            {
                Debug.LogError("[Level] Missing level TextAsset: " + Folder + id);
                return null;
            }
            // defaults from the C# initialisers apply to anything the JSON leaves out
            LevelDefinition level = new LevelDefinition();
            try
            {
                JsonUtility.FromJsonOverwrite(asset.text, level);
            }
            catch (Exception e)
            {
                Debug.LogError("[Level] JSON parse failed for " + id + ": " + e.Message);
                return null;
            }
            if (string.IsNullOrEmpty(level.id) || level.targets == null || level.targets.Length == 0)
            {
                Debug.LogError("[Level] Level JSON incomplete: " + id);
                return null;
            }
            return level;
        }

        public static string[] AllIds()
        {
            return new[] { "L01_cliff_rescue" };
        }
    }

}
