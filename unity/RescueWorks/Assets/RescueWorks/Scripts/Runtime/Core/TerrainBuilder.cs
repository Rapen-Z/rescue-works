using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RescueWorks
{
    /// <summary>
    /// Procedural heightfield for the mountain-road archetype: a flat road shelf cut into a
    /// rock wall, a cliff dropping beyond +X onto a scree slope and a valley floor, with the
    /// far valley wall rising again so the scene is enclosed. The collision mesh is the same
    /// faceted mesh that is rendered (flat-shaded, vertex positions shared 1:1 with physics).
    /// </summary>
    public static class TerrainBuilder
    {
        public static readonly Color Grass = Srgb("#759B68");
        public static readonly Color Rock = Srgb("#798A88");
        public static readonly Color RockLight = Srgb("#9DA99F");
        public static readonly Color RockDark = Srgb("#5F6D6C");
        public static readonly Color Soil = Srgb("#9E795B");
        public static readonly Color Scree = Srgb("#8F8A7C");
        public static readonly Color Asphalt = Srgb("#505C64");
        public static readonly Color Gravel = Srgb("#A79B82");
        public static readonly Color Valley = Srgb("#4F7357");

        /// <summary>Half width of the kit's road tile (rw_road_segment_8m is 6 m wide; its top face is at the tile's own height).</summary>
        public const float RoadTileHalfWidth = 3f;

        /// <summary>
        /// How far the shelf that the camera sees sits below its real height under the road tiles. The level lays
        /// the tiles on the flat shelf, so their top face and the shelf are the same plane: without this every
        /// pixel of road showed whichever of the two won the depth comparison, and that flipped whenever the camera
        /// moved by a fraction of a pixel (defect D-RENDER-1). Only the rendered mesh is lowered; the collision mesh
        /// keeps the real height, so the wheels rest on the tiles' visible surface.
        /// </summary>
        public const float RoadTileDip = 0.04f;

        /// <summary>
        /// The same at the tile's edge. The mesh has a line a metre outside the tile and the guardrail posts stand
        /// at 3.35 m, so the dip fades out over that metre instead of ending in a step.
        /// </summary>
        public const float RoadTileEdgeDip = 0.01f;

        private const float DenseMinX = -14f, DenseMaxX = 30f, DenseMinZ = -52f, DenseMaxZ = 52f;
        private const float DenseStep = 1f, CoarseStepX = 5f, CoarseStepZ = 7f;

        private static Color Srgb(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        /// <summary>
        /// Depth of the lowered shelf at x: full under the middle of the road tile, a quarter of it at the tile's
        /// edge, gone at the next mesh line outside it. Zero everywhere else.
        /// </summary>
        public static float ShelfDip(float x)
        {
            float a = Mathf.Abs(x);
            if (a >= RoadTileHalfWidth + 1f)
            {
                return 0f;
            }
            if (a <= RoadTileHalfWidth - 1f)
            {
                return RoadTileDip;
            }
            float u = a - (RoadTileHalfWidth - 1f);    // 0 one metre inside the tile edge, 1 at the edge, 2 at the next mesh line
            return u <= 1f ? Mathf.Lerp(RoadTileDip, RoadTileEdgeDip, u) : Mathf.Lerp(RoadTileEdgeDip, 0f, u - 1f);
        }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float Hash2(int ix, int iz, int seed)
        {
            unchecked
            {
                uint h = ((uint)ix * 73856093u) ^ ((uint)iz * 19349663u) ^ ((uint)seed * 83492791u);
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float ValueNoise(float x, float z, int seed)
        {
            int ix = (int)Mathf.Floor(x), iz = (int)Mathf.Floor(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            float a = Hash2(ix, iz, seed), b = Hash2(ix + 1, iz, seed);
            float c = Hash2(ix, iz + 1, seed), d = Hash2(ix + 1, iz + 1, seed);
            return (a + (b - a) * fx) * (1f - fz) + (c + (d - c) * fx) * fz;
        }

        public static float Fbm(float x, float z, int seed)
        {
            float s = 0f, amp = 1f, norm = 0f;
            for (int o = 0; o < 3; o++)
            {
                s += amp * ValueNoise(x, z, seed + o * 31);
                norm += amp;
                x = x * 2.03f + 17.1f;
                z = z * 1.97f + 9.7f;
                amp *= 0.5f;
            }
            return s / norm * 2f - 1f;
        }

        public static float ProfileDrop(TerrainData t, float dx)
        {
            float[] xs = t.profileDx, ys = t.profileDrop;
            if (xs == null || ys == null || xs.Length == 0 || ys.Length != xs.Length)
            {
                return dx * 0.6f;
            }
            if (dx <= xs[0])
            {
                return ys[0];
            }
            for (int i = 1; i < xs.Length; i++)
            {
                if (dx <= xs[i])
                {
                    float u = (dx - xs[i - 1]) / Mathf.Max(1e-4f, xs[i] - xs[i - 1]);
                    return Mathf.Lerp(ys[i - 1], ys[i], u);
                }
            }
            return ys[ys.Length - 1] + (dx - xs[xs.Length - 1]) * t.talusSlope;
        }

        /// <summary>World height of the terrain at (x, z) without benches or ramps applied.</summary>
        public static float BaseHeight(TerrainData t, float x, float z)
        {
            float y;
            if (x > t.edgeX)
            {
                float drop = ProfileDrop(t, x - t.edgeX);
                y = -Mathf.Min(drop, t.valleyDepth);
                float far = t.farWallX;
                if (x > far)
                {
                    y += Mathf.Min((x - far) * t.farWallSlope, t.farWallMaxHeight);
                }
            }
            else if (x < t.wallX)
            {
                y = Mathf.Min((t.wallX - x) * t.wallSlope, t.wallMaxHeight);
            }
            else
            {
                y = 0f;
            }

            // noise: never on the road shelf, fading in outside it
            float mask = 1f;
            if (x >= t.wallX - 3f && x <= t.edgeX + 3f)
            {
                float outer = Smooth(t.edgeX + 0.02f, t.edgeX + 3f, x);
                float inner = 1f - Smooth(t.wallX - 3f, t.wallX - 0.02f, x);
                mask = Mathf.Min(outer, inner);
            }
            float amp = t.noiseAmp * mask;
            if (x < t.wallX)
            {
                amp *= 1f + 1.5f * Smooth(t.wallX, t.wallX - 10f, x); // craggier higher on the wall
            }
            if (y < -t.valleyDepth + 0.5f)
            {
                amp *= 0.6f;
            }
            y += Fbm(x * t.noiseScale, z * t.noiseScale, t.seed) * amp;
            return y;
        }

        public static float SampleHeight(TerrainData t, float x, float z)
        {
            float y = BaseHeight(t, x, z);
            if (t.benches != null)
            {
                foreach (var b in t.benches)
                {
                    if (b == null)
                    {
                        continue;
                    }
                    float dx = x - b.cx, dz = z - b.cz;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dist < b.outer)
                    {
                        float w = 1f - Smooth(b.inner, b.outer, dist);
                        y = Mathf.Lerp(y, b.y, w);
                    }
                }
            }
            if (t.ramps != null)
            {
                foreach (var r in t.ramps)
                {
                    if (r == null || r.x1 <= r.x0 || r.halfWidth <= 0f)
                    {
                        continue;
                    }
                    float dz = Mathf.Abs(z - r.z);
                    float fade = 1f - Smooth(r.x1, r.x1 + 2.5f, x);
                    if (dz >= r.halfWidth || fade <= 0f || x <= r.x0 - 1.5f)
                    {
                        continue;
                    }
                    // blend in over the first metres so the ramp meets the lip without a crease
                    float startFade = Smooth(r.x0 - 1.5f, r.x0 + 1.0f, x);
                    float w = (1f - Smooth(r.halfWidth * 0.6f, r.halfWidth, dz)) * fade * startFade;
                    if (w <= 0f)
                    {
                        continue;
                    }
                    float u = Mathf.Clamp01((x - r.x0) / (r.x1 - r.x0));
                    y = Mathf.Lerp(y, Mathf.Lerp(r.y0, r.y1, u), w);
                }
            }
            return y;
        }

        public static float SlopeAt(TerrainData t, float x, float z)
        {
            const float e = 0.45f;
            float hx = SampleHeight(t, x + e, z) - SampleHeight(t, x - e, z);
            float hz = SampleHeight(t, x, z + e) - SampleHeight(t, x, z - e);
            return Mathf.Sqrt(hx * hx + hz * hz) / (2f * e);
        }

        /// <summary>Base albedo (sRGB) for a location, before the per-facet shade.</summary>
        public static Color SampleColor(TerrainData t, float x, float z)
        {
            float slope = SlopeAt(t, x, z);
            float y = SampleHeight(t, x, z);
            float n = ValueNoise(x * 0.08f, z * 0.08f, t.seed + 7);
            float n2 = ValueNoise(x * 0.35f, z * 0.35f, t.seed + 13);
            Color c;
            if (x < t.wallX - 0.4f)
            {
                // cut rock wall: banded grey with lighter faces
                float band = 0.5f + 0.5f * Mathf.Sin(y * 0.9f + n * 3f);
                c = Color.Lerp(RockDark, RockLight, Mathf.Clamp01(0.25f + band * 0.45f + n2 * 0.25f));
            }
            else if (x <= t.edgeX)
            {
                if (Mathf.Abs(x) <= 3.02f)
                {
                    c = Asphalt;
                }
                else
                {
                    float grass = Smooth(0.0f, 0.6f, t.edgeX - x) * 0.85f;
                    c = Color.Lerp(Gravel, Grass, Mathf.Clamp01(grass + (n2 - 0.5f) * 0.4f));
                }
            }
            else if (y > -t.valleyDepth + 1.2f && x < t.farWallX + 8f)
            {
                c = Color.Lerp(Valley, Soil, Mathf.Clamp01(n * 0.7f + n2 * 0.2f));
            }
            else
            {
                float rockness = Mathf.Clamp01((slope - 0.75f) / 0.7f);
                Color scree = Color.Lerp(Soil, Scree, Mathf.Clamp01(0.35f + (n - 0.5f) * 0.8f));
                Color rock = Color.Lerp(Rock, RockLight, n2);
                c = Color.Lerp(scree, rock, rockness);
                if (y < -t.valleyDepth + 4f)
                {
                    c = Color.Lerp(c, Valley, 0.35f);
                }
            }
            return c;
        }

        private static float[] BuildAxis(float origin, float size, float denseMin, float denseMax, float dense, float coarse)
        {
            var list = new List<float>();
            float end = origin + size;
            float x = origin;
            list.Add(x);
            int guard = 0;
            while (x < end - 1e-4f && guard++ < 4000)
            {
                float step = (x >= denseMin - 1e-4f && x < denseMax) ? dense : coarse;
                if (x < denseMin && x + step > denseMin)
                {
                    step = denseMin - x;
                }
                else if (x >= denseMin && x < denseMax && x + step > denseMax)
                {
                    step = denseMax - x;
                }
                x = Mathf.Min(end, x + step);
                list.Add(x);
            }
            return list.ToArray();
        }

        // axis samples of the mesh that was built last; the albedo fill maps texels back onto its cells
        private static TerrainData _axesFor;
        private static float[] _xs, _zs;

        private static void EnsureAxes(TerrainData t)
        {
            if (_axesFor != t || _xs == null)
            {
                _xs = BuildAxis(t.OriginX, t.SizeX, DenseMinX, DenseMaxX, DenseStep, CoarseStepX);
                _zs = BuildAxis(t.OriginZ, t.SizeZ, DenseMinZ, DenseMaxZ, DenseStep, CoarseStepZ);
                _axesFor = t;
            }
        }

        /// <summary>
        /// Builds the collision/render mesh and returns one flat colour per triangle (3 vertices each,
        /// in mesh order). Each facet is shaded from its own centroid and gets a small tonal jitter,
        /// which is what gives the low-poly terrain its faceted read.
        /// With <paramref name="lowerShelfUnderRoad"/> the flat shelf is lowered under the road tiles
        /// (see <see cref="ShelfDip"/>): that is the mesh for the camera, not for collision.
        /// </summary>
        public static Mesh BuildMesh(TerrainData t, out Color[] facetColors, bool lowerShelfUnderRoad = false)
        {
            EnsureAxes(t);
            float[] xs = _xs, zs = _zs;
            int nx = xs.Length, nz = zs.Length;
            int quads = (nx - 1) * (nz - 1);
            var verts = new Vector3[quads * 6];
            var uvs = new Vector2[quads * 6];
            var indices = new int[quads * 6];
            facetColors = new Color[quads * 6];
            int k = 0;
            for (int j = 0; j < nz - 1; j++)
            {
                for (int i = 0; i < nx - 1; i++)
                {
                    float x0 = xs[i], x1 = xs[i + 1], z0 = zs[j], z1 = zs[j + 1];
                    var p00 = Corner(t, x0, z0, lowerShelfUnderRoad);
                    var p10 = Corner(t, x1, z0, lowerShelfUnderRoad);
                    var p01 = Corner(t, x0, z1, lowerShelfUnderRoad);
                    var p11 = Corner(t, x1, z1, lowerShelfUnderRoad);
                    // clockwise seen from above = front face in Unity
                    Put(verts, uvs, indices, ref k, t, p00, p01, p10);
                    Put(verts, uvs, indices, ref k, t, p10, p01, p11);
                    facetColors[k - 6] = facetColors[k - 5] = facetColors[k - 4] = Shade(t, p00, p01, p10, i, j, 0);
                    facetColors[k - 3] = facetColors[k - 2] = facetColors[k - 1] = Shade(t, p10, p01, p11, i, j, 1);
                }
            }
            var mesh = new Mesh
            {
                name = "Terrain",
                indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = facetColors;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildMesh(TerrainData t)
        {
            Color[] ignored;
            return BuildMesh(t, out ignored);
        }

        private static Vector3 Corner(TerrainData t, float x, float z, bool lowerShelf)
        {
            float y = SampleHeight(t, x, z);
            // only the flat shelf carries road tiles; slopes, the bench and the ramp stay as they are
            if (lowerShelf && Mathf.Abs(y) < 1e-5f)
            {
                y -= ShelfDip(x);
            }
            return new Vector3(x, y, z);
        }

        private static Color Shade(TerrainData t, Vector3 a, Vector3 b, Vector3 c, int i, int j, int tri)
        {
            Color baseColor = SampleColor(t, (a.x + b.x + c.x) / 3f, (a.z + b.z + c.z) / 3f);
            float jitter = Hash2(i, j, t.seed * 3 + tri) - 0.5f;
            float shade = 1f + jitter * 0.09f;
            return new Color(Mathf.Clamp01(baseColor.r * shade), Mathf.Clamp01(baseColor.g * shade), Mathf.Clamp01(baseColor.b * shade));
        }

        private static void Put(Vector3[] verts, Vector2[] uvs, int[] indices, ref int k, TerrainData t, Vector3 a, Vector3 b, Vector3 c)
        {
            verts[k] = a;
            verts[k + 1] = b;
            verts[k + 2] = c;
            uvs[k] = Uv(t, a);
            uvs[k + 1] = Uv(t, b);
            uvs[k + 2] = Uv(t, c);
            indices[k] = k;
            indices[k + 1] = k + 1;
            indices[k + 2] = k + 2;
            k += 3;
        }

        private static Vector2 Uv(TerrainData t, Vector3 p)
        {
            return new Vector2((p.x - t.OriginX) / t.SizeX, (p.z - t.OriginZ) / t.SizeZ);
        }

        private static int CellIndex(float[] axis, float v)
        {
            int lo = 0, hi = axis.Length - 2;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (axis[mid] <= v)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid - 1;
                }
            }
            return lo;
        }

        /// <summary>
        /// Albedo texture of the terrain: every texel takes the flat colour of the mesh triangle that
        /// contains it (same facet colours as the mesh's vertex colours), so the texture and the
        /// collision facets line up exactly.
        /// </summary>
        public static Texture2D BuildAlbedo(TerrainData t, Color[] facetColors, int maxTexels = 1024)
        {
            EnsureAxes(t);
            float[] xs = _xs, zs = _zs;
            int nx = xs.Length;
            int w = Mathf.Clamp(Mathf.RoundToInt(t.SizeX / t.texelSize), 32, maxTexels);
            int h = Mathf.Clamp(Mathf.RoundToInt(t.SizeZ / t.texelSize), 32, maxTexels);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "TerrainAlbedo",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 2
            };
            var px = new Color32[w * h];
            bool flat = facetColors != null && facetColors.Length == (nx - 1) * (zs.Length - 1) * 6;
            for (int j = 0; j < h; j++)
            {
                float z = t.OriginZ + (j + 0.5f) * t.SizeZ / h;
                int cz = CellIndex(zs, z);
                float v = (z - zs[cz]) / Mathf.Max(1e-5f, zs[cz + 1] - zs[cz]);
                for (int i = 0; i < w; i++)
                {
                    float x = t.OriginX + (i + 0.5f) * t.SizeX / w;
                    if (!flat)
                    {
                        px[j * w + i] = SampleColor(t, x, z);
                        continue;
                    }
                    int cx = CellIndex(xs, x);
                    float u = (x - xs[cx]) / Mathf.Max(1e-5f, xs[cx + 1] - xs[cx]);
                    int tri = u + v < 1f ? 0 : 1;
                    px[j * w + i] = facetColors[(cz * (nx - 1) + cx) * 6 + tri * 3];
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D BuildAlbedo(TerrainData t, int maxTexels = 1024)
        {
            return BuildAlbedo(t, null, maxTexels);
        }

        public static Vector2 WorldToTexel(TerrainData t, float x, float z, int w, int h)
        {
            return new Vector2((x - t.OriginX) / t.SizeX * w, (z - t.OriginZ) / t.SizeZ * h);
        }
    }
}
