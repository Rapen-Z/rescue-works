using NUnit.Framework;
using UnityEngine;

namespace RescueWorks.Tests
{
    /// <summary>
    /// Editor-side checks of the construction parts (task T04): the geometry test that decides whether two
    /// ramps may lie next to each other, and the kit's ramp as a solid part.
    /// </summary>
    public class ConstructionTests
    {
        private const float W = BuildSystem.RampWidth * 0.5f;
        private const float L = BuildSystem.RampLength * 0.5f;

        private static bool Overlap(Vector3 a, float yawA, Vector3 b, float yawB)
        {
            return BuildSystem.FootprintsOverlap(a, yawA, new Vector2(W, L), b, yawB, new Vector2(W, L));
        }

        [Test]
        public void Footprints_SideBySideIsFine_TouchingIsNot()
        {
            var origin = Vector3.zero;
            Assert.IsFalse(Overlap(origin, 0f, new Vector3(1.51f, 0f, 0f), 0f), "a hair more than a width apart: clear");
            Assert.IsTrue(Overlap(origin, 0f, new Vector3(1.49f, 0f, 0f), 0f), "a hair less: overlapping");
            Assert.IsFalse(Overlap(origin, 0f, new Vector3(0f, 0f, 2.71f), 0f), "end to end with a gap");
            Assert.IsTrue(Overlap(origin, 0f, new Vector3(0f, 0f, 2.69f), 0f), "end to end, overlapping");
            Assert.IsTrue(Overlap(origin, 0f, new Vector3(1.4f, 0f, 2.6f), 0f), "corner over corner");
        }

        [Test]
        public void Footprints_AreComparedAlongTheirOwnAxes_NotByBoundingBoxes()
        {
            // two ramps turned 45 degrees, the second one shifted 2.4 m along X: their upright bounding boxes
            // overlap (each is 2.97 m wide across the turn) but the ramps themselves do not touch
            Assert.IsFalse(Overlap(Vector3.zero, 45f, new Vector3(2.4f, 0f, 0f), 45f), "2.4 m apart: clear");
            Assert.IsTrue(Overlap(Vector3.zero, 45f, new Vector3(2.0f, 0f, 0f), 45f), "2.0 m apart: overlapping");
            // a ramp turned 90 degrees next to one that is not: length against width
            Assert.IsFalse(Overlap(Vector3.zero, 0f, new Vector3(2.2f, 0f, 0f), 90f), "the long side of one beside the short side of the other");
            Assert.IsTrue(Overlap(Vector3.zero, 0f, new Vector3(2.1f, 0f, 0f), 90f), "touching counts as overlapping");
        }

        [Test]
        public void RampBox_StandsOnItsPoint_TurnedAndWithAir()
        {
            Vector3 centre, half;
            Quaternion turn;
            Vector3 point = new Vector3(3f, -1.2f, 7f);
            BuildSystem.RampBox(point, 30f, BuildSystem.RampHeight, out centre, out half, out turn);
            Assert.AreEqual(point + Vector3.up * BuildSystem.RampHeight * 0.5f, centre, "the box stands on the point");
            Assert.Less(Mathf.Abs(Quaternion.Euler(0f, 30f, 0f).eulerAngles.y - turn.eulerAngles.y), 0.01f, "turned about the vertical");
            Assert.AreEqual(BuildSystem.RampWidth * 0.5f + BuildSystem.RampAir, half.x, 0.0001f, "the ramp plus air, across");
            Assert.AreEqual(BuildSystem.RampLength * 0.5f + BuildSystem.RampAir, half.z, 0.0001f, "the ramp plus air, along");
            // the box reaches from just under the ground (the ground itself is not in the way, a buried rock is) to just over the top
            float lowest = float.MaxValue, highest = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = centre + turn * Vector3.Scale(half, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                lowest = Mathf.Min(lowest, corner.y - point.y);
                highest = Mathf.Max(highest, corner.y - point.y);
            }
            Assert.That(lowest, Is.InRange(-BuildSystem.RampAir, 0f), "just under the ground");
            Assert.That(highest, Is.InRange(BuildSystem.RampHeight, BuildSystem.RampHeight + BuildSystem.RampAir), "and just over the top of the ramp");
            // the volume that has to be clear reaches up to where a vehicle's body is
            BuildSystem.RampBox(point, 0f, BuildSystem.RampClearHeight, out centre, out half, out turn);
            Assert.AreEqual(point + Vector3.up * BuildSystem.RampClearHeight * 0.5f, centre);
            Assert.AreEqual(BuildSystem.RampClearHeight * 0.5f + BuildSystem.RampAir * 0.5f, half.y, 0.0001f);
            Assert.Greater(BuildSystem.RampClearHeight, 0.83f + BuildSystem.RampHeight, "a ramp cannot be slid under the truck's body");
        }

        [Test]
        public void RampPrefab_IsASolidPart()
        {
            GameObject prefab = RwResources.Kit.GetPrefab("rw_modular_ramp");
            Assert.IsNotNull(prefab, "the kit's modular ramp");
            MeshCollider mc = prefab.GetComponentInChildren<MeshCollider>(true);
            Assert.IsNotNull(mc, "it has a collider of its own");
            Assert.IsTrue(mc.convex, "a convex one (the kit's rule: simplified collisions, never the visual mesh as a concave collider)");
            Assert.IsFalse(mc.isTrigger, "solid, not a trigger");
            Vector3 size = mc.sharedMesh.bounds.size;
            Assert.Less(Mathf.Abs(size.x - BuildSystem.RampWidth), 0.03f, "1.5 m wide");
            Assert.Less(Mathf.Abs(size.z - BuildSystem.RampLength), 0.03f, "2.7 m long");
            Assert.Less(Mathf.Abs(size.y - BuildSystem.RampHeight), 0.03f, "0.65 m high");
            Assert.GreaterOrEqual(mc.sharedMesh.vertexCount, 4, "with a volume");
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Assert.Greater(r.bounds.size.y, 0.5f, r.name + ": the drawn part is as tall as the collider");
            }
            Assert.IsNotNull(RwResources.Kit.ghostValidMaterial, "a preview material for a good spot");
            Assert.IsNotNull(RwResources.Kit.ghostInvalidMaterial, "and one for a bad spot");
        }
    }
}
