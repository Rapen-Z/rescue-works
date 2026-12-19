// Dependency-free GLB (binary glTF 2.0) reader that produces Unity meshes.
// glTF is right-handed; Unity is left-handed. Positions/normals are mirrored on X and the
// triangle winding is reversed so front faces stay on the same physical side.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace RescueWorks.Editor
{
    public sealed class GlbMaterial
    {
        public string name;
        public Color baseColorSrgb = Color.white;
        public float metallic;
        public float roughness = 0.8f;
        public bool doubleSided;
        public string alphaMode = "OPAQUE";
        public bool hasTexture;
    }

    public sealed class GlbMesh
    {
        public string name;
        public Mesh mesh;
        public List<int> materials = new List<int>();
        public int triangles;
    }

    public sealed class GlbNode
    {
        public string name;
        public int mesh = -1;
        public Matrix4x4 local;
        public Matrix4x4 world;
        public readonly List<int> children = new List<int>();
    }

    public sealed class GlbDocument
    {
        public string id;
        public readonly List<GlbNode> nodes = new List<GlbNode>();
        public readonly List<GlbMesh> meshes = new List<GlbMesh>();
        public readonly List<GlbMaterial> materials = new List<GlbMaterial>();
        public readonly List<int> sceneNodes = new List<int>();
        public int TotalTriangles;
        public Vector3 boundsMin;
        public Vector3 boundsMax;
        public bool hasBounds;
    }

    public static class GlbReader
    {
        private const uint GlbMagic = 0x46546C67;
        private const int ChunkJson = 0x4E4F534A;
        private const int ChunkBin = 0x004E4942;

        public static Matrix4x4 MirrorX(Matrix4x4 m)
        {
            // P * m * P with P = diag(-1,1,1,1) negates m01, m02, m03, m10, m20, m30.
            // Unity's int indexer is column-major (m[1] = m10, m[12] = m03).
            m[1] = -m[1];
            m[2] = -m[2];
            m[3] = -m[3];
            m[4] = -m[4];
            m[8] = -m[8];
            m[12] = -m[12];
            return m;
        }

        public static GlbDocument Read(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != GlbMagic)
            {
                throw new InvalidDataException("Not a GLB container: " + path);
            }
            byte[] bin = null;
            string json = null;
            int offset = 12;
            while (offset + 8 <= bytes.Length)
            {
                int len = (int)BitConverter.ToUInt32(bytes, offset);
                int type = (int)BitConverter.ToUInt32(bytes, offset + 4);
                var data = new byte[len];
                if (len > 0)
                {
                    Buffer.BlockCopy(bytes, offset + 8, data, 0, len);
                }
                if (type == ChunkJson)
                {
                    json = Encoding.UTF8.GetString(data).TrimEnd('\0', ' ', '\n', '\r', '\t');
                }
                else if (type == ChunkBin)
                {
                    bin = data;
                }
                offset += 8 + len;
            }
            if (json == null)
            {
                throw new InvalidDataException("GLB has no JSON chunk: " + path);
            }
            var root = MiniJson.Obj(MiniJson.Parse(json));
            var doc = new GlbDocument { id = Path.GetFileNameWithoutExtension(path) };

            foreach (object m in MiniJson.GetList(root, "materials") ?? new List<object>())
            {
                var md = MiniJson.Obj(m);
                var pbr = MiniJson.Obj(md.ContainsKey("pbrMetallicRoughness") ? md["pbrMetallicRoughness"] : null);
                var mat = new GlbMaterial
                {
                    name = MiniJson.Str(md.ContainsKey("name") ? md["name"] : null) ?? ("mat" + doc.materials.Count),
                    metallic = (float)MiniJson.GetNum(pbr, "metallicFactor", 1.0),
                    roughness = (float)MiniJson.GetNum(pbr, "roughnessFactor", 1.0),
                    doubleSided = md.ContainsKey("doubleSided") && (bool)md["doubleSided"],
                    alphaMode = MiniJson.Str(md.ContainsKey("alphaMode") ? md["alphaMode"] : null) ?? "OPAQUE",
                    hasTexture = pbr != null && pbr.ContainsKey("baseColorTexture")
                };
                if (pbr != null && pbr.ContainsKey("baseColorFactor"))
                {
                    float[] c = MiniJson.Floats(pbr["baseColorFactor"]);
                    if (c.Length >= 3)
                    {
                        mat.baseColorSrgb = new Color(c[0], c[1], c[2], c.Length > 3 ? c[3] : 1f);
                    }
                }
                doc.materials.Add(mat);
            }

            var accessors = MiniJson.GetList(root, "accessors") ?? new List<object>();
            var bufferViews = MiniJson.GetList(root, "bufferViews") ?? new List<object>();

            foreach (object me in MiniJson.GetList(root, "meshes") ?? new List<object>())
            {
                var meshDef = MiniJson.Obj(me);
                var gm = new GlbMesh { name = MiniJson.Str(meshDef.ContainsKey("name") ? meshDef["name"] : null) ?? ("mesh" + doc.meshes.Count) };
                var combined = new MeshData();
                var subMeshes = new List<int[]>();
                foreach (object pe in MiniJson.GetList(meshDef, "primitives") ?? new List<object>())
                {
                    var prim = MiniJson.Obj(pe);
                    var attrs = MiniJson.Obj(prim.ContainsKey("attributes") ? prim["attributes"] : null);
                    if (attrs == null || !attrs.ContainsKey("POSITION"))
                    {
                        continue;
                    }
                    MeshData part = ReadPrimitive(bin, accessors, bufferViews, prim, attrs);
                    int[] local = part.indices;
                    var global = new int[local.Length];
                    for (int i = 0; i < local.Length; i++)
                    {
                        global[i] = local[i] + combined.positions.Count;
                    }
                    combined.Append(part);
                    subMeshes.Add(global);
                    gm.materials.Add(prim.ContainsKey("material") ? MiniJson.Int(prim["material"]) : 0);
                    gm.triangles += local.Length / 3;
                }
                gm.mesh = combined.ToMesh(gm.name, subMeshes);
                doc.meshes.Add(gm);
                doc.TotalTriangles += gm.triangles;
            }

            int count = MiniJson.GetList(root, "nodes") != null ? MiniJson.GetList(root, "nodes").Count : 0;
            for (int i = 0; i < count; i++)
            {
                doc.nodes.Add(new GlbNode());
            }
            var nodeList = MiniJson.GetList(root, "nodes");
            var parents = new int[count];
            for (int i = 0; i < count; i++)
            {
                var nd = MiniJson.Obj(nodeList[i]);
                GlbNode node = doc.nodes[i];
                node.name = MiniJson.Str(nd.ContainsKey("name") ? nd["name"] : null) ?? ("node" + i);
                node.mesh = nd.ContainsKey("mesh") ? MiniJson.Int(nd["mesh"]) : -1;
                if (nd.ContainsKey("matrix"))
                {
                    float[] m = MiniJson.Floats(nd["matrix"]);
                    var mtx = new Matrix4x4(
                        new Vector4(m[0], m[1], m[2], m[3]), new Vector4(m[4], m[5], m[6], m[7]),
                        new Vector4(m[8], m[9], m[10], m[11]), new Vector4(m[12], m[13], m[14], m[15]));
                    node.local = MirrorX(mtx);
                }
                else
                {
                    float[] t = nd.ContainsKey("translation") ? MiniJson.Floats(nd["translation"]) : new float[] { 0, 0, 0 };
                    float[] q = nd.ContainsKey("rotation") ? MiniJson.Floats(nd["rotation"]) : new float[] { 0, 0, 0, 1 };
                    float[] s = nd.ContainsKey("scale") ? MiniJson.Floats(nd["scale"]) : new float[] { 1, 1, 1 };
                    Matrix4x4 trs = Matrix4x4.TRS(new Vector3(-t[0], t[1], t[2]),
                        new Quaternion(-q[0], q[1], q[2], -q[3]), new Vector3(s[0], s[1], s[2]));
                    node.local = trs;
                }
                foreach (object c in MiniJson.GetList(nd, "children") ?? new List<object>())
                {
                    int ci = MiniJson.Int(c);
                    node.children.Add(ci);
                    parents[ci] = i + 1; // stored as index+1 so 0 means "no parent"
                }
            }
            foreach (object si in MiniJson.GetList(root, "scenes") ?? new List<object>())
            {
                var scene = MiniJson.Obj(si);
                foreach (object ni in MiniJson.GetList(scene, "nodes") ?? new List<object>())
                {
                    doc.sceneNodes.Add(MiniJson.Int(ni));
                }
            }
            if (doc.sceneNodes.Count == 0)
            {
                for (int i = 0; i < count; i++)
                {
                    if (parents[i] == 0)
                    {
                        doc.sceneNodes.Add(i);
                    }
                }
            }
            foreach (int rootIndex in doc.sceneNodes)
            {
                ComputeWorld(doc, rootIndex, Matrix4x4.identity);
            }

            bool first = true;
            Vector3 mn = Vector3.zero, mx = Vector3.zero;
            foreach (var node in doc.nodes)
            {
                if (node.mesh < 0)
                {
                    continue;
                }
                Mesh m = doc.meshes[node.mesh].mesh;
                Bounds b = m.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 p = node.world * new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    if (first)
                    {
                        mn = mx = p;
                        first = false;
                    }
                    else
                    {
                        mn = Vector3.Min(mn, p);
                        mx = Vector3.Max(mx, p);
                    }
                }
            }
            doc.boundsMin = mn;
            doc.boundsMax = mx;
            doc.hasBounds = !first;
            return doc;
        }

        private static void ComputeWorld(GlbDocument doc, int index, Matrix4x4 parent)
        {
            GlbNode n = doc.nodes[index];
            n.world = parent * n.local;
            foreach (int c in n.children)
            {
                ComputeWorld(doc, c, n.world);
            }
        }

        private sealed class MeshData
        {
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public int[] indices;

            public void Append(MeshData other)
            {
                positions.AddRange(other.positions);
                normals.AddRange(other.normals);
                uvs.AddRange(other.uvs);
            }

            public Mesh ToMesh(string name, List<int[]> subMeshes)
            {
                var mesh = new Mesh
                {
                    name = name,
                    indexFormat = positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                };
                mesh.SetVertices(positions);
                if (normals.Count == positions.Count)
                {
                    mesh.SetNormals(normals);
                }
                else
                {
                    mesh.RecalculateNormals();
                }
                if (uvs.Count == positions.Count)
                {
                    mesh.SetUVs(0, uvs);
                }
                mesh.subMeshCount = subMeshes.Count;
                for (int i = 0; i < subMeshes.Count; i++)
                {
                    mesh.SetTriangles(subMeshes[i], i, false);
                }
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static MeshData ReadPrimitive(byte[] bin, List<object> accessors, List<object> bufferViews,
            Dictionary<string, object> prim, Dictionary<string, object> attrs)
        {
            var data = new MeshData();
            Dictionary<string, object> posAcc = MiniJson.Obj(accessors[MiniJson.Int(attrs["POSITION"])]);
            int count = MiniJson.Int(posAcc["count"]);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = ReadVec(bin, bufferViews, posAcc, i, 3);
                data.positions.Add(new Vector3(-p.x, p.y, p.z));
            }
            if (attrs.ContainsKey("NORMAL"))
            {
                Dictionary<string, object> nAcc = MiniJson.Obj(accessors[MiniJson.Int(attrs["NORMAL"])]);
                for (int i = 0; i < count; i++)
                {
                    Vector3 n = ReadVec(bin, bufferViews, nAcc, i, 3);
                    data.normals.Add(new Vector3(-n.x, n.y, n.z));
                }
            }
            if (attrs.ContainsKey("TEXCOORD_0"))
            {
                Dictionary<string, object> uAcc = MiniJson.Obj(accessors[MiniJson.Int(attrs["TEXCOORD_0"])]);
                for (int i = 0; i < count; i++)
                {
                    Vector3 u = ReadVec(bin, bufferViews, uAcc, i, 2);
                    data.uvs.Add(new Vector2(u.x, u.y));
                }
            }
            int[] idx;
            if (prim.ContainsKey("indices"))
            {
                Dictionary<string, object> iAcc = MiniJson.Obj(accessors[MiniJson.Int(prim["indices"])]);
                int n = MiniJson.Int(iAcc["count"]);
                idx = new int[n];
                for (int i = 0; i < n; i++)
                {
                    idx[i] = ReadScalar(bin, bufferViews, iAcc, i);
                }
            }
            else
            {
                idx = new int[count];
                for (int i = 0; i < count; i++)
                {
                    idx[i] = i;
                }
            }
            for (int i = 0; i + 2 < idx.Length; i += 3)
            {
                int t = idx[i + 1];
                idx[i + 1] = idx[i + 2];
                idx[i + 2] = t;
            }
            data.indices = idx;
            return data;
        }

        private static int StrideOf(List<object> bufferViews, Dictionary<string, object> acc, int elementSize)
        {
            int bv = MiniJson.Int(acc.ContainsKey("bufferView") ? acc["bufferView"] : null);
            if (bv >= 0 && bv < bufferViews.Count)
            {
                Dictionary<string, object> view = MiniJson.Obj(bufferViews[bv]);
                double stride = MiniJson.GetNum(view, "byteStride", 0);
                if (stride > 0)
                {
                    return (int)stride;
                }
            }
            return elementSize;
        }

        private static int BaseOffset(List<object> bufferViews, Dictionary<string, object> acc)
        {
            int bv = MiniJson.Int(acc.ContainsKey("bufferView") ? acc["bufferView"] : null);
            int baseOffset = 0;
            if (bv >= 0 && bv < bufferViews.Count)
            {
                baseOffset = (int)MiniJson.GetNum(MiniJson.Obj(bufferViews[bv]), "byteOffset", 0);
            }
            return baseOffset + (int)MiniJson.GetNum(acc, "byteOffset", 0);
        }

        private static int ComponentSize(int componentType)
        {
            switch (componentType)
            {
                case 5120: return 1; // byte
                case 5121: return 1; // ubyte
                case 5122: return 2; // short
                case 5123: return 2; // ushort
                case 5125: return 4; // uint
                default: return 4;   // float
            }
        }

        private static float ReadComponent(byte[] bin, int offset, int componentType, bool normalized)
        {
            float v;
            switch (componentType)
            {
                case 5126: v = BitConverter.ToSingle(bin, offset); break;
                case 5121: v = bin[offset]; break;
                case 5123: v = BitConverter.ToUInt16(bin, offset); break;
                case 5125: v = BitConverter.ToUInt32(bin, offset); break;
                default: v = BitConverter.ToSingle(bin, offset); break;
            }
            return v;
        }

        private static Vector3 ReadVec(byte[] bin, List<object> bufferViews, Dictionary<string, object> acc, int index, int comps)
        {
            int componentType = MiniJson.Int(acc.ContainsKey("componentType") ? acc["componentType"] : null);
            int size = ComponentSize(componentType);
            int stride = StrideOf(bufferViews, acc, comps * size);
            int offset = BaseOffset(bufferViews, acc) + index * stride;
            Vector3 v = Vector3.zero;
            if (comps > 0) v.x = ReadComponent(bin, offset, componentType, false);
            if (comps > 1) v.y = ReadComponent(bin, offset + size, componentType, false);
            if (comps > 2) v.z = ReadComponent(bin, offset + size * 2, componentType, false);
            return v;
        }

        private static int ReadScalar(byte[] bin, List<object> bufferViews, Dictionary<string, object> acc, int index)
        {
            int componentType = MiniJson.Int(acc.ContainsKey("componentType") ? acc["componentType"] : null);
            int size = ComponentSize(componentType);
            int stride = StrideOf(bufferViews, acc, size);
            int offset = BaseOffset(bufferViews, acc) + index * stride;
            return (int)ReadComponent(bin, offset, componentType, false);
        }
    }
}
