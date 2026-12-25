using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp faces: real heads for the townspeople, guards, raiders and elders (tools/look/blender/faces.py). A head is one
    /// skinned mesh on the body's own bones: the skin with its picture, and the hair, beard and lashes as fine ribbons. The old
    /// painted head is left out of the body, the hands take the tone of the new face, and hats and hoods hide the hair below them.
    /// </summary>
    public static class LookFaces
    {
        /// <summary>One head as it was made in Blender, with the meshes built from it so far.</summary>
        private sealed class Face
        {
            public string Id;
            public byte[] Raw;
            public string[] Bones, Covers;
            public int[] LevelAt;
            public Color Tone, Hair;
            public Texture2D Picture;
            public readonly Dictionary<int, Mesh[]> Built = new Dictionary<int, Mesh[]>();
        }

        private const float HairWide = 0.022f, OneHair = 0.0009f, OldHead = 0.55f;
        private static readonly string[] Men = { "smith", "scholar", "miner", "kofi", "jin" }, Women = { "seller", "docker", "noble", "amara", "mei" };
        private static readonly string[] Heavy = { "bruno", "osei" }, Elder = { "ada", "noriko" };
        /// <summary>The heads of ninety years for an old person on a grown body (when their files are missing, a grown head is used).</summary>
        private static readonly string[] OldMen = { "aldric", "baako" }, OldWomen = { "edda", "lien" };
        private static readonly float[] Tones = { 1f, 0.90f, 1.07f }, Shades = { 1f, 0.72f, 1.35f };

        private static readonly Dictionary<string, Face> Faces = new Dictionary<string, Face>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Color> Under = new Dictionary<string, Color>(StringComparer.Ordinal);
        private static Shader _skin, _hair;
        private static bool _tried;
        private static readonly List<NpcController> Lined = new List<NpcController>();

        /// <summary>Forgets every loaded head (called from LookMats.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Lined.Clear();
            Faces.Clear();
            Materials.Clear();
            Under.Clear();
            _skin = _hair = null;
            _tried = false;
        }

        /// <summary>
        /// Debug: the six nearest grown townspeople with a new head stand still in a row a good metre in front of the camera and look at
        /// it; each is given a head by its place in the row, so the faces are mixed. A second call lets them walk on.
        /// </summary>
        public static string Row()
        {
            if (Lined.Count > 0)
            {
                for (int i = 0; i < Lined.Count; i++) if (Lined[i] != null) Lined[i].enabled = true;
                Lined.Clear();
                return "The row of townspeople walks on.";
            }
            if (Game.Player == null) return "No player yet.";
            Transform who = Game.Player.transform;
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : MathUtil.Flat(who.forward);
            ahead = ahead.sqrMagnitude < 0.01f ? Vector3.forward : ahead.normalized;
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x);
            Vector3 from = Game.Cam != null ? Game.Cam.transform.position : who.position;
            List<NpcController> near = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
            {
                if (n == null || n.Rig == null || !n.isActiveAndEnabled || n.Rig.Look.Age == AgeClass.Child) continue;
                LookWardrobeBody worn = n.GetComponentInChildren<LookWardrobeBody>(true);
                if (worn != null && worn.Face != null && worn.Body != "malik") near.Add(n);
            }
            near.Sort((a, b) => (a.transform.position - who.position).sqrMagnitude.CompareTo((b.transform.position - who.position).sqrMagnitude));
            int count = Mathf.Min(6, near.Count);
            for (int i = 0; i < count; i++)
            {
                NpcController n = near[i];
                Vector3 at = PedManager.Ground(new Vector3(from.x, who.position.y, from.z) + ahead * 1.6f + right * ((i - (count - 1) * 0.5f) * 0.62f));
                n.CreatureTeleport(at, MathUtil.YawOf(-ahead) + (i % 3 - 1) * 14f);
                if (n.Anim != null) n.Anim.Velocity = Vector3.zero;
                LookWardrobeBody worn = n.GetComponentInChildren<LookWardrobeBody>(true);
                Put(worn, i * 7 + 1);
                n.enabled = false;
                Lined.Add(n);
            }
            return count == 0 ? "No townsperson with a new head is out right now (is the look on?). Walk into the town and call LookFaces.Row() again."
                : count + " townspeople stand in a row in front of the camera" + (LookMats.On ? "." : " (the look is off).") + " Call it again to let them go.";
        }

        private static string[] List(string body)
        {
            switch (body)
            {
                case "men": return Men;
                case "women": return Women;
                case "heavy": return Heavy;
                case "elder": return Elder;
                default: return null;
            }
        }

        private static bool Ready()
        {
            if (!_tried)
            {
                _tried = true;
                _skin = Resources.Load<Shader>("Look/Shaders/LookSkin");
                _hair = Resources.Load<Shader>("Look/Shaders/LookHair");
                if (_skin != null && !_skin.isSupported) _skin = null;
                if (_hair != null && !_hair.isSupported) _hair = null;
            }
            return _skin != null && _hair != null;
        }

        /// <summary>
        /// Adds the head renderer to a fresh body, before the body caches its renderers. Nothing happens (and the old head stays)
        /// when this body has no new heads or its old meshes cannot be read.
        /// </summary>
        internal static void Prepare(LookWardrobeBody worn, SkinnedMeshRenderer like)
        {
            string[] list = List(worn.Body);
            if (list == null || !Ready()) return;
            Face first = null;
            for (int i = 0; i < list.Length && first == null; i++) first = Load(worn.Body + "_" + list[i]);
            if (first == null) return;
            foreach (KeyValuePair<string, SkinnedMeshRenderer> pair in worn.Skins) if (pair.Value.sharedMesh == null || !pair.Value.sharedMesh.isReadable) return;
            GameObject node = new GameObject("Look face");
            node.layer = Layers.IgnoreRaycast;
            node.transform.SetParent(worn.transform, false);
            SkinnedMeshRenderer face = node.AddComponent<SkinnedMeshRenderer>();
            face.bones = like.bones;
            face.rootBone = like.rootBone;
            Bounds bounds = like.localBounds;
            bounds.Expand(0.6f);
            face.localBounds = bounds;
            face.quality = SkinQuality.Bone4;
            face.sharedMaterials = new[] { Skin(first, 0), Strands(first, 0) };
            worn.Face = face;
        }

        /// <summary>Gives a dressed body one of its heads. The same seed always brings the same person.</summary>
        internal static void Put(LookWardrobeBody worn, int seed)
        {
            if (worn == null || worn.Face == null || worn.Worn == null) return;
            string[] list = List(worn.Body);
            int mix = (int)(((uint)seed * 2654435761u) >> 9);
            Face face = null;
            string[] aged = Old(worn);
            for (int i = 0; aged != null && i < aged.Length && face == null; i++) face = Load(worn.Body + "_" + aged[(mix + i) % aged.Length]);
            for (int i = 0; i < list.Length && face == null; i++) face = Load(worn.Body + "_" + list[(mix + i) % list.Length]);
            if (face == null) return;
            try
            {
                Mesh[] levels = Build(face, worn.Outfit, worn.Bind, worn.Face.bones);
                if (levels == null) return;
                int tone = mix / 7 % Tones.Length, shade = mix / 29 % Shades.Length;
                worn.Face.sharedMaterials = new[] { Skin(face, tone), Strands(face, shade) };
                worn.Head(levels);
                Tint(worn, face, tone);
            }
            catch (Exception e)
            {
                Log.Exception("Look faces", e);
            }
        }

        /// <summary>The old heads for this body when the person who wears it is old, else null.</summary>
        private static string[] Old(LookWardrobeBody worn)
        {
            try
            {
                HumanoidRig rig = worn.GetComponentInParent<HumanoidRig>();
                if (rig == null || rig.Look.Age != AgeClass.Elder) return null;
                return worn.Body == "men" ? OldMen : worn.Body == "women" ? OldWomen : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---------------------------------------------------------------- colours

        private static Material Skin(Face face, int tone)
        {
            string key = face.Id + " skin " + tone;
            Material m;
            if (Materials.TryGetValue(key, out m) && m != null) return m;
            m = new Material(_skin) { name = "Look head a", hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", face.Picture);
            m.SetTexture("_PoreN", LookMats.Map("Leather", "N"));
            m.SetVector("_Tone", new Vector4(Tones[tone], Tones[tone], Tones[tone], 1f));
            m.SetFloat("_Face", 1f);
            m.SetFloat("_Pores", 17f);
            m.SetFloat("_Lift", 0.92f);
            Materials[key] = m;
            return m;
        }

        private static Material Strands(Face face, int shade)
        {
            string key = face.Id + " hair " + shade;
            Material m;
            if (Materials.TryGetValue(key, out m) && m != null) return m;
            m = new Material(_hair) { name = "Look head b", hideFlags = HideFlags.DontSave };
            // Grey hair keeps close to the grey that is painted on the skin below it.
            float tone = Mathf.Lerp(Shades[shade], 1f, Mathf.InverseLerp(0.12f, 0.35f, face.Hair.g) * 0.7f);
            m.SetVector("_Tone", new Vector4(face.Hair.r * tone, face.Hair.g * tone, face.Hair.b * tone, 1f));
            Materials[key] = m;
            return m;
        }

        /// <summary>Hands, arms and the base of the neck are still the old skin: they take the tone of the new face.</summary>
        private static void Tint(LookWardrobeBody worn, Face face, int tone)
        {
            foreach (KeyValuePair<string, SkinnedMeshRenderer> pair in worn.Skins)
            {
                Material now;
                if (pair.Value == null) continue;
                if (!worn.Flesh.TryGetValue(pair.Key, out now)) { now = pair.Value.sharedMaterial; worn.Flesh[pair.Key] = now; }
                if (now == null || now.shader != _skin) continue;
                Color old = OldTone(worn, pair.Key, now);
                string key = worn.Body + " " + pair.Key + " " + face.Id + " " + tone;
                Material m;
                if (!Materials.TryGetValue(key, out m) || m == null)
                {
                    m = new Material(now) { name = now.name, hideFlags = HideFlags.DontSave };
                    float k = Tones[tone];
                    m.SetVector("_Tone", new Vector4(Mathf.Clamp(face.Tone.r * k / old.r, 0.03f, 4f), Mathf.Clamp(face.Tone.g * k / old.g, 0.03f, 4f), Mathf.Clamp(face.Tone.b * k / old.b, 0.03f, 4f), 1f));
                    Materials[key] = m;
                }
                pair.Value.sharedMaterial = m;
            }
        }

        /// <summary>The usual colour of the old painted skin on the hands and lower arms, read once per body from a small copy of its picture.</summary>
        private static Color OldTone(LookWardrobeBody worn, string part, Material skin)
        {
            Color tone;
            string key = worn.Body + " " + part;
            if (Under.TryGetValue(key, out tone)) return tone;
            tone = new Color(0.50f, 0.27f, 0.17f, 1f);
            Mesh mesh;
            Texture map = skin.GetTexture("_BaseMap");
            if (map != null && worn.First.TryGetValue(part, out mesh) && mesh != null)
            {
                const int size = 128;
                RenderTexture page = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), before = RenderTexture.active;
                Graphics.Blit(map, page);
                RenderTexture.active = page;
                Texture2D copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                copy.Apply();
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(page);
                Transform[] bones = worn.Skins[part].bones;
                Vector2[] uv = mesh.uv;
                BoneWeight[] weights = mesh.boneWeights;
                List<float> r = new List<float>(), g = new List<float>(), b = new List<float>();
                for (int i = 0; i < weights.Length && i < uv.Length; i++)
                {
                    string bone = weights[i].boneIndex0 < bones.Length && bones[weights[i].boneIndex0] != null ? bones[weights[i].boneIndex0].name : "";
                    if (weights[i].weight0 < 0.6f || !(bone.StartsWith("hand_", StringComparison.Ordinal) || bone.StartsWith("lowerarm_", StringComparison.Ordinal))) continue;
                    Color c = copy.GetPixelBilinear(Mathf.Repeat(uv[i].x, 1f), Mathf.Repeat(uv[i].y, 1f)).linear;
                    r.Add(c.r); g.Add(c.g); b.Add(c.b);
                }
                UnityEngine.Object.Destroy(copy);
                if (r.Count > 8) { r.Sort(); g.Sort(); b.Sort(); tone = new Color(Mathf.Max(0.01f, r[r.Count / 2]), Mathf.Max(0.01f, g[g.Count / 2]), Mathf.Max(0.01f, b[b.Count / 2]), 1f); }
            }
            Under[key] = tone;
            return tone;
        }

        // ---------------------------------------------------------------- meshes

        /// <summary>The body without the old head: every triangle that hangs on the head and the upper neck is left out.</summary>
        internal static Mesh Behead(Mesh mesh, Transform[] bones)
        {
            if (mesh == null || !mesh.isReadable) return null;
            int head = -1, neck = -1;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                if (bones[i].name == "Head") head = i; else if (bones[i].name == "neck_01") neck = i;
            }
            BoneWeight[] weights = mesh.boneWeights;
            if (head < 0 || weights.Length == 0) return null;
            bool[] gone = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight w = weights[i];
                float sum = (w.boneIndex0 == head || w.boneIndex0 == neck ? w.weight0 : 0f) + (w.boneIndex1 == head || w.boneIndex1 == neck ? w.weight1 : 0f)
                    + (w.boneIndex2 == head || w.boneIndex2 == neck ? w.weight2 : 0f) + (w.boneIndex3 == head || w.boneIndex3 == neck ? w.weight3 : 0f);
                gone[i] = sum >= OldHead;
            }
            Mesh cut = UnityEngine.Object.Instantiate(mesh);
            cut.name = mesh.name + " no head";
            cut.hideFlags = HideFlags.DontSave;
            List<int> kept = new List<int>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] all = mesh.GetTriangles(s);
                kept.Clear();
                for (int i = 0; i < all.Length; i += 3)
                {
                    if (gone[all[i]] && gone[all[i + 1]] && gone[all[i + 2]]) continue;
                    kept.Add(all[i]); kept.Add(all[i + 1]); kept.Add(all[i + 2]);
                }
                cut.SetTriangles(kept, s, false);
            }
            return cut;
        }

        private static Face Load(string id)
        {
            Face face;
            if (Faces.TryGetValue(id, out face)) return face;
            Faces[id] = null;
            TextAsset asset = Resources.Load<TextAsset>("Look/Faces/face_" + id);
            Texture2D picture = Resources.Load<Texture2D>("Look/Faces/face_" + id);
            if (asset == null || picture == null) { Log.Warn("Look faces: no head " + id); return null; }
            try
            {
                face = new Face { Id = id, Raw = asset.bytes, Picture = picture };
                using (BinaryReader r = new BinaryReader(new MemoryStream(face.Raw)))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LKF1") throw new InvalidDataException("not an LKF1 file");
                    face.Tone = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
                    face.Hair = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f);
                    face.Bones = Names(r);
                    face.Covers = Names(r);
                    face.LevelAt = new int[r.ReadInt32()];
                    for (int i = 0; i < face.LevelAt.Length; i++)
                    {
                        face.LevelAt[i] = (int)r.BaseStream.Position;
                        int points = r.ReadInt32(), triangles = r.ReadInt32(), strands = r.ReadInt32(), dots = r.ReadInt32();
                        r.BaseStream.Position += points * 40L + triangles * 14L + strands * 8L + dots * 28L;
                    }
                }
                Faces[id] = face;
                return face;
            }
            catch (Exception e)
            {
                Log.Exception("Look faces", e);
                return null;
            }
        }

        private static string[] Names(BinaryReader r)
        {
            string[] names = new string[r.ReadInt32()];
            for (int i = 0; i < names.Length; i++) names[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            return names;
        }

        private static Vector3 Small(BinaryReader r) { return new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f); }

        private static BoneWeight Weight(BinaryReader r, int[] map)
        {
            BoneWeight w = new BoneWeight { boneIndex0 = map[r.ReadByte()], boneIndex1 = map[r.ReadByte()], boneIndex2 = map[r.ReadByte()], boneIndex3 = map[r.ReadByte()] };
            w.weight0 = r.ReadByte() / 255f;
            w.weight1 = r.ReadByte() / 255f;
            w.weight2 = r.ReadByte() / 255f;
            w.weight3 = r.ReadByte() / 255f;
            return w;
        }

        /// <summary>The levels of a head under one outfit. Outfits that cover nothing share one set.</summary>
        private static Mesh[] Build(Face face, string outfit, Matrix4x4[] bind, Transform[] bones)
        {
            int cover = LookClothRules.BareHeaded(outfit) ? -1 : Array.IndexOf(face.Covers, outfit);
            Mesh[] levels;
            if (face.Built.TryGetValue(cover, out levels)) return levels;
            face.Built[cover] = null;
            int[] map = new int[face.Bones.Length];
            for (int i = 0; i < map.Length; i++)
            {
                map[i] = -1;
                for (int j = 0; j < bones.Length && map[i] < 0; j++) if (bones[j] != null && bones[j].name == face.Bones[i]) map[i] = j;
                if (map[i] < 0) { Log.Warn("Look faces: bone " + face.Bones[i] + " is missing for " + face.Id); return null; }
            }
            levels = new Mesh[face.LevelAt.Length];
            int mask = cover >= 0 ? 1 << cover : 0;
            for (int level = 0; level < levels.Length; level++)
                using (BinaryReader r = new BinaryReader(new MemoryStream(face.Raw)))
                {
                    r.BaseStream.Position = face.LevelAt[level];
                    levels[level] = Read(r, mask, map, bind, "Look face " + face.Id + " " + outfit + " " + level);
                }
            face.Built[cover] = levels;
            return levels;
        }

        private static Mesh Read(BinaryReader r, int mask, int[] map, Matrix4x4[] bind, string name)
        {
            int points = r.ReadInt32(), triangles = r.ReadInt32(), strands = r.ReadInt32(), dots = r.ReadInt32(), room = points + dots * 2;
            List<Vector3> at = new List<Vector3>(room), normal = new List<Vector3>(room);
            List<Vector4> tangent = new List<Vector4>(room);
            List<Vector2> uv = new List<Vector2>(room);
            List<Color32> colour = new List<Color32>(room);
            List<BoneWeight> weight = new List<BoneWeight>(room);
            for (int i = 0; i < points; i++)
            {
                at.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                normal.Add(Small(r).normalized);
                r.ReadSByte();
                Vector3 t = Small(r).normalized;
                tangent.Add(new Vector4(t.x, t.y, t.z, r.ReadSByte() < 0 ? -1f : 1f));
                uv.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
                colour.Add(new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()));
                weight.Add(Weight(r, map));
            }
            int[] all = new int[triangles * 3];
            for (int i = 0; i < all.Length; i++) all[i] = r.ReadInt32();
            List<int> skin = new List<int>(all.Length);
            for (int i = 0; i < triangles; i++)
            {
                if ((r.ReadUInt16() & mask) != 0) continue;
                skin.Add(all[i * 3]); skin.Add(all[i * 3 + 1]); skin.Add(all[i * 3 + 2]);
            }
            int[] start = new int[strands], count = new int[strands], hides = new int[strands];
            for (int i = 0; i < strands; i++) { start[i] = r.ReadInt32(); count[i] = r.ReadUInt16(); hides[i] = r.ReadUInt16(); }
            Vector3[] p = new Vector3[dots], n = new Vector3[dots];
            float[] roll = new float[dots];
            Color32[] c = new Color32[dots];
            BoneWeight[] w = new BoneWeight[dots];
            for (int i = 0; i < dots; i++)
            {
                p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                n[i] = Small(r).normalized;
                roll[i] = r.ReadSByte() / 127f;
                c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                w[i] = Weight(r, map);
            }
            List<int> hair = new List<int>(dots * 6);
            for (int s = 0; s < strands; s++)
            {
                if ((hides[s] & mask) != 0 || count[s] < 2) continue;
                int from = start[s], end = from + count[s], first = at.Count, widest = 0;
                for (int i = from; i < end; i++) widest = Mathf.Max(widest, c[i].a);
                float fine = Mathf.Max(1f, Mathf.Round(widest / 255f * HairWide / OneHair)), length = 0f;
                for (int i = from; i < end; i++)
                {
                    Vector3 d = (p[Mathf.Min(i + 1, end - 1)] - p[Mathf.Max(i - 1, from)]).normalized;
                    Vector3 side = Vector3.Cross(d, n[i]).normalized, up = Vector3.Cross(side, d);
                    float turn = roll[i] * 0.55f, half = c[i].a / 255f * HairWide * 0.5f;
                    side = side * Mathf.Cos(turn) + up * Mathf.Sin(turn);
                    if (i > from) length += (p[i] - p[i - 1]).magnitude;
                    for (int e = 0; e < 2; e++)
                    {
                        at.Add(p[i] + side * (e == 0 ? -half : half));
                        normal.Add(n[i]);
                        tangent.Add(new Vector4(d.x, d.y, d.z, 1f));
                        uv.Add(new Vector2(fine, length));
                        colour.Add(new Color32(c[i].r, c[i].g, c[i].b, e == 0 ? (byte)0 : (byte)255));
                        weight.Add(w[i]);
                    }
                    if (i == from) continue;
                    int k = first + (i - from) * 2;
                    hair.Add(k - 2); hair.Add(k); hair.Add(k - 1); hair.Add(k - 1); hair.Add(k); hair.Add(k + 1);
                }
            }
            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(at);
            mesh.SetNormals(normal);
            mesh.SetTangents(tangent);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colour);
            mesh.boneWeights = weight.ToArray();
            mesh.bindposes = bind;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(skin, 0, false);
            mesh.SetTriangles(hair, 1, false);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
