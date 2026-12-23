using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the player's hair as thousands of fine strands (tools/look/blender/hair.py) in the place of the thick
    /// sculpted locks. It hangs on the same renderer, bones and bind pose, so it moves, hides and dies with the old hair.
    /// </summary>
    public static class LookHair
    {
        private static Mesh _mesh;
        private static Material _material;
        private static bool _failed;

        public static void ResetStatics()
        {
            _mesh = null;
            _material = null;
            _failed = false;
        }

        /// <summary>Swaps the near hair of the player's body. Safe to call more than once; keeps the old hair when anything is missing.</summary>
        internal static void Dress(GameObject visual)
        {
            if (visual == null || _failed || !LookMats.On) return;
            foreach (SkinnedMeshRenderer r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name != "LOD0_Hair" || r.sharedMesh == null || r.sharedMesh == _mesh) continue;
                Material old = r.sharedMaterial;
                if (old == null || !old.name.ToLowerInvariant().Contains("malik_hair")) continue;
                try
                {
                    if (_mesh == null) _mesh = Read(r);
                    if (_material == null) _material = Paint(old);
                    if (_mesh == null || _material == null) { _failed = true; return; }
                    Bounds bounds = r.localBounds;
                    r.sharedMesh = _mesh;
                    r.sharedMaterials = new[] { _material };
                    r.localBounds = bounds;
                    r.quality = SkinQuality.Bone4;
                }
                catch (Exception e)
                {
                    _failed = true;
                    Log.Exception("Look hair", e);
                    return;
                }
            }
        }

        private static Material Paint(Material old)
        {
            Shader shader = Resources.Load<Shader>("Look/Shaders/LookHair");
            if (shader == null || !shader.isSupported) return null;
            Material m = new Material(shader) { name = "Malik_hair strands", hideFlags = HideFlags.DontSave };
            if (old.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", old.GetTexture("_BaseMap"));
            if (old.HasProperty("_BaseColor")) m.SetColor("_BaseColor", old.GetColor("_BaseColor"));
            return m;
        }

        private static string Text(BinaryReader r) { return System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }

        private static Vector3 Small(BinaryReader r)
        {
            float x = r.ReadSByte() / 127f, y = r.ReadSByte() / 127f, z = r.ReadSByte() / 127f;
            r.ReadSByte();
            return new Vector3(x, y, z);
        }

        private static Mesh Read(SkinnedMeshRenderer on)
        {
            TextAsset file = Resources.Load<TextAsset>("Look/Wardrobe/malik_hair");
            if (file == null) return null;
            using (BinaryReader r = new BinaryReader(new MemoryStream(file.bytes)))
            {
                if (new string(r.ReadChars(4)) != "LKH1") return null;
                Dictionary<string, int> have = new Dictionary<string, int>();
                Transform[] bones = on.bones;
                for (int i = 0; i < bones.Length; i++) if (bones[i] != null) have[bones[i].name] = i;
                int[] map = new int[r.ReadInt32()];
                for (int i = 0; i < map.Length; i++)
                {
                    int to;
                    map[i] = have.TryGetValue(Text(r), out to) ? to : -1;
                }
                int points = r.ReadInt32(), triangles = r.ReadInt32();
                Vector3[] p = new Vector3[points], n = new Vector3[points];
                Vector4[] t = new Vector4[points];
                Vector2[] uv = new Vector2[points];
                Color32[] c = new Color32[points];
                BoneWeight[] w = new BoneWeight[points];
                for (int i = 0; i < points; i++)
                {
                    p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    n[i] = Small(r);
                    Vector3 d = Small(r);
                    t[i] = new Vector4(d.x, d.y, d.z, 1f);
                    uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    int a = map[r.ReadByte()], b = map[r.ReadByte()], e = map[r.ReadByte()], f = map[r.ReadByte()];
                    float wa = r.ReadByte() / 255f, wb = r.ReadByte() / 255f, we = r.ReadByte() / 255f, wf = r.ReadByte() / 255f;
                    if ((a < 0 && wa > 0f) || (b < 0 && wb > 0f) || (e < 0 && we > 0f) || (f < 0 && wf > 0f)) return null;
                    w[i] = new BoneWeight { boneIndex0 = Mathf.Max(a, 0), boneIndex1 = Mathf.Max(b, 0), boneIndex2 = Mathf.Max(e, 0), boneIndex3 = Mathf.Max(f, 0), weight0 = wa, weight1 = wb, weight2 = we, weight3 = wf };
                }
                int[] tri = new int[triangles * 3];
                for (int i = 0; i < tri.Length; i++) tri[i] = (int)r.ReadUInt32();
                Mesh mesh = new Mesh { name = "Malik strand hair", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
                mesh.vertices = p;
                mesh.normals = n;
                mesh.tangents = t;
                mesh.uv = uv;
                mesh.colors32 = c;
                mesh.boneWeights = w;
                mesh.bindposes = on.sharedMesh.bindposes;
                mesh.triangles = tri;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(false);
                return mesh;
            }
        }
    }
}
