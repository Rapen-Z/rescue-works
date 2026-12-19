using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>Tags a collider's surface type. Terrain uses its heightfield data to classify by position.</summary>
    public sealed class SurfaceTag : MonoBehaviour
    {
        public SurfaceType surface = SurfaceType.Road;
        public TerrainData terrain;

        public SurfaceType Classify(Vector3 point)
        {
            if (terrain == null)
            {
                return surface;
            }
            if (Mathf.Abs(point.x) <= 3.05f)
            {
                return SurfaceType.Road;
            }
            return point.x <= terrain.edgeX ? SurfaceType.Gravel : SurfaceType.Soil;
        }
    }
}
