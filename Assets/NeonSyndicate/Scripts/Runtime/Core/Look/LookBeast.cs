using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the creatures sculpted in Blender (tools/look/blender/beasts.py). Each file holds one body hung on the
    /// skeleton the game's own builder made, so movement, hit areas and breakable parts stay as they were. A creature that
    /// came out a little bigger, longer or smaller gets the same body moved bone by bone onto its own skeleton.
    /// </summary>
    public static class LookBeast
    {
        private sealed class Beast
        {
            public float Unit;
            public string[] Names;
            public Vector3[] At, P;
            public Vector3[] N;
            public Vector2[] Uv;
            public byte[] Slot, Kind;
            public Color32[] Shade;
            public BoneWeight[] W;
            public int[] T;
            /// <summary>The body without the crystals only an elite grows.</summary>
            public int[] Calm;
            /// <summary>A pet only: the triangles shown at heart level 1 to 5 (null when the file has no steps).</summary>
            public int[][] Level;
        }

        private static readonly Dictionary<string, Beast> All = new Dictionary<string, Beast>(StringComparer.Ordinal);
        private static Material _drake;
        private static Material _glint;
        private static Material _skein;
        private static bool _maps;

        public static void ResetStatics()
        {
            All.Clear();
            _drake = null;
            _glint = null;
            _skein = null;
            _maps = false;
            LookOneBody.ResetStatics();
        }

        /// <summary>The sculpted mesh for a creature body, or null when there is none for it (the old body is used then).</summary>
        public static Mesh For(CreatureBody body)
        {
            if (body == null || body.Look == null || string.IsNullOrEmpty(body.Look.Species)) return null;
            CreatureSkeleton sk = body.Skeleton;
            Vector3[] at = new Vector3[sk.Count];
            for (int i = 0; i < at.Length; i++) at[i] = sk.ModelPosition(i);
            CreatureLook k = body.Look;
            Vector2Int[] cells = { k.Hide, k.Belly, k.Crystal, k.Glow, k.Claw, k.Accent, k.Membrane, k.Mouth };
            Mesh mesh = Build(k.Species, sk.Names, at, cells, k.Shard);
            if (mesh == null) return null;
            Matrix4x4[] bind = new Matrix4x4[at.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-at[i]);
            mesh.bindposes = bind;
            return mesh;
        }

        /// <summary>
        /// The body of him and a grown pet as one (LookOneBody), in the colours of that pet: the whole of it, or only what a Senior gives
        /// him. Null when there is no such file on this PC.
        /// </summary>
        public static Mesh One(string archetype, CreatureLook k, Vector3[] at, bool whole)
        {
            string key = "one_" + archetype;
            // The big crystals of Glint and Hob wear the shining colour, the small ones the pale one. As one he has only big ones.
            bool shines = archetype == BondIds.QuartzGuide || archetype == BondIds.AshWarden;
            Vector2Int[] cells = { k.Hide, k.Belly, shines ? k.Glow : k.Crystal, k.Glow, k.Claw, k.Accent, k.Membrane, k.Mouth };
            Mesh mesh = Build(key, OneBodyRig.Names, at, cells, false);
            if (mesh == null) return null;
            Matrix4x4[] bind = new Matrix4x4[at.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-at[i]);
            mesh.bindposes = bind;
            if (whole) return mesh;
            Beast b = All[key];
            List<int> part = new List<int>(b.Calm.Length);
            for (int i = 0; i < b.Calm.Length; i += 3)
            {
                int c = b.Calm[i];
                if (!OneBodyRig.Given(b.W[c].boneIndex0, b.Slot[c])) continue;
                part.Add(c);
                part.Add(b.Calm[i + 1]);
                part.Add(b.Calm[i + 2]);
            }
            mesh.name += " part";
            mesh.SetTriangles(part, 0);
            return mesh;
        }

        /// <summary>The sculpted mesh for a creature that walks like a person (golems, hollows, wraiths), without bind poses.</summary>
        public static Mesh For(HumanoidCreature kind, RigLayout layout, string own = null)
        {
            if (kind == HumanoidCreature.None) return null;
            Vector3[] at = new Vector3[RigLayout.BodyBoneCount];
            for (int i = 0; i < at.Length; i++) at[i] = layout.Local[i] + (RigLayout.Parent[i] < 0 ? Vector3.zero : at[RigLayout.Parent[i]]);
            Mesh special = own != null ? Build(own, BodyNames, at, null, false) : null;
            return special != null ? special : Build(kind.ToString(), BodyNames, at, null, false);
        }

        /// <summary>The bones a person-shaped creature has: the body alone, its hands have no finger bones.</summary>
        private static readonly string[] BodyNames = Body();

        private static string[] Body()
        {
            string[] names = new string[RigLayout.BodyBoneCount];
            Array.Copy(RigLayout.Names, names, names.Length);
            return names;
        }

        /// <summary>True when there is a sculpted body for this kind and it belongs to the skeleton the game gives it (for the tests).</summary>
        public static bool Fits(HumanoidCreature kind)
        {
            Beast b = Load(kind.ToString());
            return b != null && Match(kind.ToString(), b.Names, BodyNames) != null;
        }

        /// <summary>The small dragon keeps its pearl and cyan colours but gets the shared creature surface.</summary>
        public static Material Drake(Material old)
        {
            if (!LookMats.On || old == null) return old;
            if (_drake != null) return _drake;
            _drake = new Material(Mats.CharacterMaterial) { name = "Look drake" };
            foreach (string map in new[] { "_MainTex", "_MGTex", "_EmTex" }) if (old.HasProperty(map) && old.GetTexture(map) != null) _drake.SetTexture(map, old.GetTexture(map));
            _drake.SetColor("_LookTone", new Color(0.50f, 0.60f, 0.70f, 1f));
            return _drake;
        }

        /// <summary>Two companions wear colours of their own: Glint is pearl white with clear crystal, Skein silver blue with teal wings.</summary>
        public static Material Pet(string mesh, Material old)
        {
            if (!LookMats.On || mesh == null) return old;
            if (mesh.StartsWith("Look pet_quartz_guide", StringComparison.Ordinal))
            {
                LookPetGrow.Wake();
                if (_glint != null) return _glint;
                // The body with real scale shingles wears a deep clear ice blue on the scale faces only (wing alpha 1 tells the shader);
                // the older smooth body keeps its pearl.
                bool scaled = Stepped(mesh);
                if (!scaled) Log.Warn("Look pets: Glint's body has no scale shingles (an older file): the pearl look is kept.");
                return _glint = scaled ? Own("Look glint", Drake(old), new Color(0.50f, 0.66f, 0.86f, 0.80f), new Color(0.40f, 0.68f, 0.88f, 1f))
                    : Own("Look glint", Drake(old), new Color(0.84f, 0.91f, 1.0f, 0.94f), new Color(0.90f, 0.80f, 0.83f, 0f));
            }
            if (mesh.StartsWith("Look pet_storm_skimmer", StringComparison.Ordinal))
            {
                LookPetGrow.Wake();
                return _skein != null ? _skein : _skein = Own("Look skein", Mats.CharacterMaterial, new Color(0.33f, 0.46f, 0.56f, 0.86f), new Color(0.20f, 0.60f, 0.68f, 0f));
            }
            if (mesh.StartsWith("Look pet_", StringComparison.Ordinal)) LookPetGrow.Wake();
            return old;
        }

        private static Material Own(string name, Material from, Color hide, Color wing)
        {
            Material m = new Material(from) { name = name };
            m.SetColor("_LookPearl", hide);
            m.SetColor("_LookWing", wing);
            return m;
        }

        /// <summary>True when the body behind this mesh name carries the crystal steps of the heart levels (the bodies of sprint F4).</summary>
        private static bool Stepped(string mesh)
        {
            Beast b;
            return mesh != null && mesh.Length > 5 && All.TryGetValue(mesh.Substring(5), out b) && b != null && b.Level != null;
        }

        /// <summary>
        /// Shows the crystal a pet's heart has grown: level 1 is the plain body, each level up to 5 adds one visible step.
        /// False when this mesh is no pet body with steps (nothing is changed then).
        /// </summary>
        public static bool Grow(Mesh mesh, int level)
        {
            if (mesh == null || mesh.name == null || !mesh.name.StartsWith("Look pet_", StringComparison.Ordinal)) return false;
            Beast b;
            if (!All.TryGetValue(mesh.name.Substring(5), out b) || b == null || b.Level == null) return false;
            mesh.SetTriangles(b.Level[Mathf.Clamp(level, 1, 5) - 1], 0, false);
            return true;
        }

        /// <summary>The triangles of a mesh at a heart level, for the numbers of the debug page (0 when it has no steps).</summary>
        public static int Triangles(Mesh mesh, int level)
        {
            Beast b;
            if (mesh == null || mesh.name == null || mesh.name.Length <= 5 || !All.TryGetValue(mesh.name.Substring(5), out b) || b == null || b.Level == null) return 0;
            return b.Level[Mathf.Clamp(level, 1, 5) - 1].Length / 3;
        }

        /// <summary>
        /// Debug: stands Glint, Hob and Skein in a row three steps before the camera, grown, with heart levels 1, 3 and 5.
        /// Call it again to take them away.
        /// </summary>
        public static void DebugRow() { LookPetGrow.Row(); }

        private static Mesh Build(string key, IList<string> names, Vector3[] at, Vector2Int[] cells, bool grown)
        {
            if (!LookMats.On) return null;
            Beast b;
            if (!All.TryGetValue(key, out b))
            {
                try { b = Load(key); }
                catch (Exception e)
                {
                    Log.Exception("Look beast " + key, e);
                    b = null;
                }
                All[key] = b;
            }
            if (b == null) return null;
            int[] to = Match(key, b.Names, names);
            if (to == null) return null;
            Maps();

            // How much bigger this one is, and how far each bone moved.
            float mine = 0f, theirs = 0f;
            for (int i = 1; i < to.Length; i++)
            {
                if (to[i] < 0) continue;
                mine += (at[to[i]] - at[0]).magnitude;
                theirs += (b.At[i] - b.At[0]).magnitude;
            }
            float grow = theirs > 1e-4f ? mine / theirs : 1f;
            // A limb this one does not have is folded away into the core (bone 1).
            Vector3[] move = new Vector3[to.Length];
            bool folded = false;
            for (int i = 0; i < to.Length; i++)
            {
                move[i] = at[to[i] < 0 ? 1 : to[i]] - b.At[i] * grow;
                folded |= to[i] != i;
            }

            int n = b.P.Length;
            Vector3[] p = new Vector3[n];
            Vector2[] uv = new Vector2[n];
            Vector4[] rest = new Vector4[n];
            for (int i = 0; i < n; i++)
            {
                BoneWeight w = b.W[i];
                p[i] = b.P[i] * grow + move[w.boneIndex0] * w.weight0 + move[w.boneIndex1] * w.weight1 + move[w.boneIndex2] * w.weight2 + move[w.boneIndex3] * w.weight3;
                int s = b.Slot[i];
                uv[i] = cells != null && s < cells.Length ? BodyBuilder.Pal(cells[s].y, cells[s].x) : b.Uv[i];
                rest[i] = new Vector4(b.P[i].x * b.Unit, b.P[i].y * b.Unit, b.P[i].z * b.Unit, b.Kind[i] & 31);
            }
            Mesh mesh = new Mesh { name = "Look " + key };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(p);
            mesh.SetNormals(b.N);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, uv);
            mesh.SetUVs(2, rest);
            mesh.SetUVs(3, b.N);
            mesh.SetColors(b.Shade);
            mesh.boneWeights = folded ? Moved(b.W, to) : b.W;
            mesh.SetTriangles(grown && b.Level == null ? b.T : b.Calm, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The live bone of every bone in the file. Creatures must match exactly; only the shades differ among themselves, in how many
        /// tendrils they trail (-1: this one has fewer). Null when the skeletons do not belong together.
        /// </summary>
        internal static int[] Match(string key, IList<string> file, IList<string> live)
        {
            int[] to = new int[file.Count];
            bool same = file.Count == live.Count;
            for (int i = 0; i < to.Length; i++)
            {
                to[i] = i < live.Count && string.Equals(file[i], live[i], StringComparison.Ordinal) ? i : live.IndexOf(file[i]);
                same &= to[i] == i;
            }
            if (same) return to;
            return key == "hollow_shade" && live.Count > 1 && to[0] == 0 && to[1] == 1 ? to : null;
        }

        private static BoneWeight[] Moved(BoneWeight[] from, int[] to)
        {
            BoneWeight[] w = (BoneWeight[])from.Clone();
            for (int i = 0; i < w.Length; i++)
            {
                w[i].boneIndex0 = Mathf.Max(1, to[w[i].boneIndex0]);
                w[i].boneIndex1 = Mathf.Max(1, to[w[i].boneIndex1]);
                w[i].boneIndex2 = Mathf.Max(1, to[w[i].boneIndex2]);
                w[i].boneIndex3 = Mathf.Max(1, to[w[i].boneIndex3]);
            }
            return w;
        }

        /// <summary>Scanned rock, rusty iron and leather for the hides, shared by every creature.</summary>
        private static void Maps()
        {
            if (_maps) return;
            _maps = true;
            LookFlesh.Hide();
            Shader.SetGlobalTexture("_LookRockC", LookMats.Map("RockCliff", "C"));
            Shader.SetGlobalTexture("_LookRockN", LookMats.Map("RockCliff", "N"));
            Shader.SetGlobalTexture("_LookIronC", LookMats.Map("MetalRust", "C"));
            Shader.SetGlobalTexture("_LookIronN", LookMats.Map("MetalRust", "N"));
            Shader.SetGlobalTexture("_LookLeatherN", LookMats.Map("Leather", "N"));
        }

        private static Beast Load(string key)
        {
            TextAsset file = Resources.Load<TextAsset>("Look/Beasts/" + key);
            if (file == null) return null;
            byte[] raw;
            using (MemoryStream packed = new MemoryStream(file.bytes))
            using (DeflateStream open = new DeflateStream(packed, CompressionMode.Decompress))
            using (MemoryStream all = new MemoryStream())
            {
                open.CopyTo(all);
                raw = all.ToArray();
            }
            Resources.UnloadAsset(file);
            using (BinaryReader r = new BinaryReader(new MemoryStream(raw)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LKB1") return null;
                Beast b = new Beast { Unit = r.ReadSingle() };
                int bones = r.ReadInt32();
                b.Names = new string[bones];
                b.At = new Vector3[bones];
                for (int i = 0; i < bones; i++)
                {
                    b.Names[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    b.At[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                }
                r.ReadInt32();
                int n = r.ReadInt32(), t = r.ReadInt32();
                b.P = new Vector3[n];
                b.N = new Vector3[n];
                b.Uv = new Vector2[n];
                b.Slot = new byte[n];
                b.Kind = new byte[n];
                b.Shade = new Color32[n];
                b.W = new BoneWeight[n];
                for (int i = 0; i < n; i++)
                {
                    b.P[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    b.N[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                    byte tint = (byte)r.ReadSByte();
                    b.Uv[i] = new Vector2(r.ReadUInt16() / 65535f, r.ReadUInt16() / 65535f);
                    b.Slot[i] = r.ReadByte();
                    b.Kind[i] = r.ReadByte();
                    b.Shade[i] = new Color32(r.ReadByte(), r.ReadByte(), (byte)PetCoat.Tint(key, b.Slot[i], b.Kind[i], tint), 255);
                    BoneWeight w = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte() };
                    w.weight0 = r.ReadByte() / 255f;
                    w.weight1 = r.ReadByte() / 255f;
                    w.weight2 = r.ReadByte() / 255f;
                    w.weight3 = r.ReadByte() / 255f;
                    b.W[i] = w;
                }
                b.T = new int[t * 3];
                for (int i = 0; i < b.T.Length; i++) b.T[i] = (int)r.ReadUInt32();
                List<int> calm = new List<int>(b.T.Length);
                for (int i = 0; i < b.T.Length; i += 3) if (b.Kind[b.T[i]] < 32) { calm.Add(b.T[i]); calm.Add(b.T[i + 1]); calm.Add(b.T[i + 2]); }
                b.Calm = calm.Count == b.T.Length ? b.T : calm.ToArray();
                if (key.StartsWith("pet_", StringComparison.Ordinal) && calm.Count != b.T.Length)
                {
                    // The step of a triangle rides in the high bits of its kind: 0 always, 1 to 4 from heart level 2 to 5.
                    b.Level = new int[5][];
                    b.Level[0] = b.Calm;
                    b.Level[4] = b.T;
                    for (int level = 2; level < 5; level++)
                    {
                        List<int> shown = new List<int>(b.T.Length);
                        for (int i = 0; i < b.T.Length; i += 3) if (b.Kind[b.T[i]] >> 5 < level) { shown.Add(b.T[i]); shown.Add(b.T[i + 1]); shown.Add(b.T[i + 2]); }
                        b.Level[level - 1] = shown.ToArray();
                    }
                }
                return b;
            }
        }
    }
}
