using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The pieces a crystal body breaks into, cut from its own outline (ShatterCut): fourteen to twenty-four faceted
    /// crystals for a person, each one the head, a forearm, a piece of the coat. Ember pieces burst upward, trail sparks
    /// and cool to black; Storm pieces are thinned to needles and fly apart flat; Void pieces are pulled to the middle,
    /// shrink and drop as grit; Glass pieces are pressed to panes that tip, slide and ring on the floor. All pieces of
    /// Ember, Storm and Void are one mesh and one draw call, all of Glass another. Also the battle stone itself.
    /// </summary>
    public static partial class BattleFx
    {
        private const int CutVerts = ShatterCut.Faces * 3, CutPools = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct CutVertex
        {
            public Vector3 Pos, Normal;
            public Vector4 Rest, Edge;
        }

        private struct CutPiece
        {
            public bool On, Rings, Down;
            public byte Family;
            public Vector3 Pos, From, Mid, Vel, Axis;
            public float Angle, Spin, Age, Life, Floor, Trail, Seed, Size;
            public int Count;
        }

        private static readonly CutPiece[] _cut = new CutPiece[ShatterRules.CutCap];
        private static readonly Vector3[] _cutP = new Vector3[ShatterRules.CutCap * CutVerts], _cutN = new Vector3[ShatterRules.CutCap * CutVerts];
        private static readonly CutVertex[][] _cutOut = new CutVertex[CutPools][];
        private static readonly Mesh[] _cutMesh = new Mesh[CutPools];
        private static readonly int[] _cutUsed = new int[CutPools];
        private static readonly Vector3[] _cutLow = new Vector3[CutPools], _cutHigh = new Vector3[CutPools];
        private static readonly Vector3[] _cutWorld = new Vector3[ShatterCut.Corners];
        private static readonly Material[] _stoneBody = new Material[Families], _stoneMany = new Material[Families];
        private static readonly int IdStoneFamily = Shader.PropertyToID("_Family"), IdStoneCut = Shader.PropertyToID("_Cut"),
            IdStoneSpread = Shader.PropertyToID("_Spread"), IdStoneInst = Shader.PropertyToID("_Inst");
        private static ShatterCut _cutter;
        private static Vector3[] _cutPts = new Vector3[0];
        private static int[] _cutLabel = new int[0];
        private static Material _cutMat, _cutGlass;
        private static Shader _stoneShader;
        private static bool _stoneAsked;
        private static int _cutNext, _cutTop, _cutAlive, _cutDrawn, _cutTris;

        private static void ResetShatterCut()
        {
            System.Array.Clear(_cut, 0, _cut.Length);
            for (int i = 0; i < CutPools; i++) { _cutMesh[i] = null; _cutUsed[i] = 0; }
            for (int i = 0; i < Families; i++) { _stoneBody[i] = null; _stoneMany[i] = null; }
            _cutMat = null;
            _cutGlass = null;
            _stoneShader = null;
            _stoneAsked = false;
            _cutNext = 0;
            _cutTop = 0;
            _cutAlive = 0;
            _cutDrawn = 0;
            _cutTris = 0;
        }

        // ------------------------------------------------------------------ the battle stone

        /// <summary>The shader of the battle stone, or null where it cannot run (then the older crystal is used).</summary>
        private static Shader StoneShader()
        {
            if (_stoneAsked) return _stoneShader;
            _stoneAsked = true;
            Shader s = null;
            try { s = Resources.Load<Shader>("Look/Shaders/LookStone"); } catch (System.Exception) { s = null; }
            _stoneShader = s != null && s.isSupported && RenderPath.IsURP ? s : null;
            return _stoneShader;
        }

        /// <summary>
        /// The stone a body of a family turns into: dark red glass with glowing cracks, teal prisms with a bright core,
        /// black facets with violet edges. Glass is the clear ice of the gauntlets (BattleFx.Stone), so it changes
        /// with that material by itself.
        /// </summary>
        private static Material BodyStone(WarFamily f)
        {
            int i = (int)f & 3;
            if (_stoneBody[i] != null) return _stoneBody[i];
            Material m = null;
            Shader s = f == WarFamily.Glass ? null : StoneShader();
            if (s != null)
            {
                m = new Material(s) { name = "Battle stone " + f };
                m.SetFloat(IdStoneFamily, i);
                m.SetFloat(IdStoneCut, 0f);
            }
            if (m == null) m = Stone(f);
            if (m == null && f == WarFamily.Glass && StoneShader() != null)
            {
                m = new Material(StoneShader()) { name = "Battle stone Glass stand-in" };
                m.SetFloat(IdStoneFamily, 3f);
            }
            _stoneBody[i] = m;
            return m;
        }

        /// <summary>The same stone for the small shapes that are drawn many at once (they carry facet edges and heat).</summary>
        private static Material ManyStone(WarFamily f)
        {
            int i = (int)f & 3;
            if (_stoneMany[i] != null) return _stoneMany[i];
            Material from = BodyStone(f);
            if (from == null) return null;
            Material m = new Material(from) { name = "Battle shatter " + f };
            if (m.HasProperty(IdStoneCut)) m.SetFloat(IdStoneCut, 1f);
            m.enableInstancing = true;
            _stoneMany[i] = m;
            return m;
        }

        /// <summary>True when bodies can be cut into pieces of their own outline (the battle stone is there).</summary>
        private static bool CutReady { get { return StoneShader() != null; } }

        private static Material CutMaterial(int pool)
        {
            if (pool == 1)
            {
                if (_cutGlass == null) _cutGlass = BodyStone(WarFamily.Glass);
                return _cutGlass;
            }
            if (_cutMat == null && StoneShader() != null)
            {
                _cutMat = new Material(StoneShader()) { name = "Battle stone pieces" };
                _cutMat.SetFloat(IdStoneCut, 1f);
            }
            return _cutMat;
        }

        // ------------------------------------------------------------------ cutting a body

        /// <summary>
        /// Plans the pieces of one frozen body: points holds its corners (in the body's own space, count of them),
        /// skin is the body they were baked from. Corners gets twelve points for each piece. The answer is the number
        /// of pieces. Costs about a millisecond once, in the frame the body freezes.
        /// </summary>
        private static int CutPlan(System.Collections.Generic.List<Vector3> points, SkinnedMeshRenderer skin, int want, Vector3[] corners)
        {
            int n = points.Count;
            if (n < 24 || corners == null) return 0;
            if (_cutPts.Length < n)
            {
                int size = Mathf.NextPowerOfTwo(n);
                _cutPts = new Vector3[size];
                _cutLabel = new int[size];
            }
            points.CopyTo(_cutPts);
            bool bones = false;
            Mesh shared = skin != null ? skin.sharedMesh : null;
            if (shared != null && shared.isReadable)
            {
                try
                {
                    NativeArray<byte> per = shared.GetBonesPerVertex();
                    NativeArray<BoneWeight1> weights = shared.GetAllBoneWeights();
                    if (per.Length == n && weights.Length > 0)
                    {
                        int at = 0;
                        for (int i = 0; i < n; i++)
                        {
                            int count = per[i];
                            _cutLabel[i] = count > 0 && at < weights.Length ? weights[at].boneIndex : 0;
                            at += count;
                        }
                        bones = true;
                    }
                }
                catch (System.Exception) { bones = false; }
            }
            if (!bones) for (int i = 0; i < n; i++) _cutLabel[i] = 0;
            if (_cutter == null) _cutter = new ShatterCut();
            want = Mathf.Clamp(want, 1, corners.Length / ShatterCut.Corners);
            int groups = _cutter.Group(_cutPts, _cutLabel, n, want);
            _cutter.Find(_cutPts, _cutLabel, n, groups, Mathf.Max(1, n / 6000), corners);
            return groups;
        }

        /// <summary>
        /// Lets the planned pieces of one body loose. St is the frozen body, corners its plan, mid the middle of the
        /// whole body, blow the way of the last hit. The answer is the number of pieces made.
        /// </summary>
        private static int CutLoose(WarFamily f, Transform st, Vector3[] corners, int groups, Vector3 mid, Vector3 blow, float size, float floor)
        {
            int made = 0;
            bool rings = f == WarFamily.Glass;
            for (int g = 0; g < groups; g++)
            {
                Vector3 centre = Vector3.zero;
                for (int k = 0; k < ShatterCut.Corners; k++)
                {
                    Vector3 w = st.TransformPoint(corners[g * ShatterCut.Corners + k]);
                    _cutWorld[k] = w;
                    centre += w;
                }
                centre /= ShatterCut.Corners;
                Vector3 away = centre - mid, flat = new Vector3(away.x, 0f, away.z);
                flat = flat.sqrMagnitude > 0.0004f ? flat.normalized : blow;
                int slot = _cutNext;
                Vector3 middle;
                int count = ShatterCut.Build(_cutWorld, 0, flat, f == WarFamily.Glass ? 0.3f : 1f, f == WarFamily.Storm ? 1.3f : 1f, _cutP, _cutN, slot * CutVerts, out middle);
                if (count < 12) continue;
                _cutNext = (slot + 1) % ShatterRules.CutCap;
                if (slot >= _cutTop) _cutTop = slot + 1;
                float a = Random.value, b = Random.value;
                CutPiece p = new CutPiece();
                p.On = true;
                p.Family = (byte)((int)f & 3);
                p.Count = count;
                p.Pos = middle;
                p.From = middle;
                p.Mid = mid;
                p.Size = size;
                p.Seed = Random.value * 9f;
                p.Floor = floor + (f == WarFamily.Glass ? 0.04f : 0.08f);
                p.Life = BattleFxMath.ShardSeconds * Random.Range(0.85f, 1.15f);
                Vector3 vel = ShatterRules.Launch(f, away, blow, size, a, b);
                switch (f)
                {
                    case WarFamily.Ember:
                        // Wedges: up and outward, the higher on the body the further they go.
                        p.Vel = new Vector3(vel.x * 0.9f, vel.y * 0.6f, vel.z * 0.9f);
                        p.Axis = Random.onUnitSphere;
                        p.Spin = Random.Range(160f, 420f);
                        p.Trail = Random.value * 0.08f;
                        break;
                    case WarFamily.Storm:
                        p.Vel = vel * 0.8f;
                        p.Axis = vel.sqrMagnitude > 0.01f ? vel.normalized : Vector3.up;
                        p.Spin = Random.Range(-140f, 140f);
                        break;
                    case WarFamily.Void:
                        p.Vel = Vector3.zero;
                        p.Axis = Random.onUnitSphere;
                        p.Spin = Random.Range(120f, 300f);
                        p.Life = ShatterRules.InwardSeconds * Random.Range(0.85f, 1.1f);
                        break;
                    default:
                        // A pane stands with its face to the outside and tips over onto that face while it slides.
                        p.Vel = vel;
                        p.Axis = Vector3.Cross(Vector3.up, flat);
                        p.Spin = Random.Range(50f, 150f);
                        p.Life *= 1.3f;
                        p.Rings = rings;
                        rings = false;
                        break;
                }
                _cut[slot] = p;
                made++;
            }
            return made;
        }

        // ------------------------------------------------------------------ every frame

        private static void StepCut(float dt)
        {
            for (int i = 0; i < CutPools; i++) _cutUsed[i] = 0;
            int top = 0, alive = 0;
            bool calm = Calm;
            for (int i = 0; i < _cutTop; i++)
            {
                if (!_cut[i].On) continue;
                float age = _cut[i].Age + dt, life = _cut[i].Life;
                WarFamily f = (WarFamily)_cut[i].Family;
                if (age >= life)
                {
                    _cut[i].On = false;
                    // What is left of a Void piece drops as grit.
                    if (f == WarFamily.Void) Piece(f, _cut[i].Pos, _cut[i].Pos, Vector3.zero, _cut[i].Size, _cut[i].Floor - 0.08f, 0.45f);
                    continue;
                }
                _cut[i].Age = age;
                top = i + 1;
                alive++;
                float k = 1f, heat = 1f;
                switch (f)
                {
                    case WarFamily.Ember:
                        {
                            bool down = ShatterRules.Fly(f, ref _cut[i].Pos, ref _cut[i].Vel, _cut[i].Floor, dt);
                            if (!down) _cut[i].Angle += _cut[i].Spin * dt;
                            else if (_cut[i].Vel.sqrMagnitude > 0.01f) _cut[i].Angle += _cut[i].Spin * 0.4f * dt;
                            heat = ShatterRules.Cool(age, life);
                            if (!calm && !down && heat > 0.12f)
                            {
                                // Each wedge trails sparks while it is hot.
                                _cut[i].Trail -= dt;
                                if (_cut[i].Trail <= 0f)
                                {
                                    _cut[i].Trail = 0.07f;
                                    Motes(f, _cut[i].Pos, Vector3.up * 0.4f, 0.7f, 0.5f, 0.03f, 0.32f, 1);
                                }
                            }
                            break;
                        }
                    case WarFamily.Storm:
                        {
                            bool down = ShatterRules.Fly(f, ref _cut[i].Pos, ref _cut[i].Vel, _cut[i].Floor, dt);
                            if (!down) _cut[i].Angle += _cut[i].Spin * dt;
                            heat = 1f - 0.55f * age / life;
                            break;
                        }
                    case WarFamily.Void:
                        {
                            float share;
                            ShatterRules.Inward(age, out share, out k);
                            _cut[i].Pos = Vector3.Lerp(_cut[i].From, _cut[i].Mid, share);
                            _cut[i].Angle += _cut[i].Spin * dt;
                            break;
                        }
                    default:
                        {
                            bool down = ShatterRules.Fly(f, ref _cut[i].Pos, ref _cut[i].Vel, _cut[i].Floor, dt);
                            float angle = _cut[i].Angle;
                            if (angle < 90f)
                            {
                                _cut[i].Spin += 520f * dt;
                                _cut[i].Angle = Mathf.Min(90f, angle + _cut[i].Spin * dt);
                            }
                            if (down && !_cut[i].Down && _cut[i].Rings)
                            {
                                // The first pane of a body that lies flat rings on the floor.
                                _cut[i].Rings = false;
                                BattleSounds.Play(ShatterChimeClip, f, _cut[i].Pos, 0.4f, 1.7f);
                            }
                            _cut[i].Down = down;
                            break;
                        }
                }
                if (f != WarFamily.Void) k = Mathf.Clamp01((life - age) / 0.22f);
                if (k < 0.02f) continue;
                int pool = f == WarFamily.Glass ? 1 : 0;
                CutVertex[] to = _cutOut[pool];
                if (to == null)
                {
                    to = new CutVertex[ShatterRules.CutCap * CutVerts];
                    _cutOut[pool] = to;
                }
                Matrix4x4 m = Matrix4x4.TRS(_cut[i].Pos, Quaternion.AngleAxis(_cut[i].Angle, _cut[i].Axis), new Vector3(k, k, k));
                float inv = 1f / k, family = _cut[i].Family + 1f, seed = _cut[i].Seed;
                int from = i * CutVerts, count = _cut[i].Count, at = _cutUsed[pool];
                for (int v = 0; v < count; v++)
                {
                    Vector3 r = _cutP[from + v], n = _cutN[from + v];
                    int corner = v % 3;
                    to[at].Pos = new Vector3(m.m00 * r.x + m.m01 * r.y + m.m02 * r.z + m.m03, m.m10 * r.x + m.m11 * r.y + m.m12 * r.z + m.m13, m.m20 * r.x + m.m21 * r.y + m.m22 * r.z + m.m23);
                    to[at].Normal = new Vector3((m.m00 * n.x + m.m01 * n.y + m.m02 * n.z) * inv, (m.m10 * n.x + m.m11 * n.y + m.m12 * n.z) * inv, (m.m20 * n.x + m.m21 * n.y + m.m22 * n.z) * inv);
                    to[at].Rest = new Vector4(r.x, r.y, r.z, family);
                    to[at].Edge = new Vector4(corner == 0 ? 1f : 0f, corner == 1 ? 1f : 0f, heat, seed);
                    at++;
                }
                Vector3 pos = _cut[i].Pos;
                if (_cutUsed[pool] == 0) { _cutLow[pool] = pos; _cutHigh[pool] = pos; }
                else { _cutLow[pool] = Vector3.Min(_cutLow[pool], pos); _cutHigh[pool] = Vector3.Max(_cutHigh[pool], pos); }
                _cutUsed[pool] = at;
            }
            _cutTop = top;
            _cutAlive = alive;
            if (top == 0) _cutNext = 0;
        }

        private static Mesh CutMeshOf(int pool)
        {
            Mesh mesh = _cutMesh[pool];
            if (mesh != null) return mesh;
            int cap = ShatterRules.CutCap * CutVerts;
            mesh = new Mesh { name = pool == 1 ? "Battle panes" : "Battle pieces" };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(cap,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            ushort[] index = new ushort[cap];
            for (int i = 0; i < cap; i++) index[i] = (ushort)i;
            mesh.SetIndexBufferParams(cap, IndexFormat.UInt16);
            mesh.SetIndexBufferData(index, 0, 0, cap, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0, MeshTopology.Triangles), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            _cutMesh[pool] = mesh;
            return mesh;
        }

        /// <summary>Draws the cut pieces: one call for Ember, Storm and Void together, one for Glass.</summary>
        private static void DrawCut()
        {
            int drawn = 0, tris = 0;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            for (int pool = 0; pool < CutPools; pool++)
            {
                int n = _cutUsed[pool];
                if (n <= 0) continue;
                Material mat = CutMaterial(pool);
                if (mat == null) continue;
                Mesh mesh = CutMeshOf(pool);
                mesh.SetVertexBufferData(_cutOut[pool], 0, 0, n, 0, quiet);
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, n, MeshTopology.Triangles), quiet);
                Vector3 reach = _cutHigh[pool] - _cutLow[pool] + new Vector3(3f, 3f, 3f);
                mesh.bounds = new Bounds((_cutHigh[pool] + _cutLow[pool]) * 0.5f, reach);
                Graphics.DrawMesh(mesh, Matrix4x4.identity, mat, 0, null, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                drawn++;
                tris += n / 3;
            }
            _cutDrawn = drawn;
            _cutTris = tris;
        }

        /// <summary>Two cut pieces of Storm that are in the air, for an arc to jump between (false when there are none).</summary>
        private static bool CutPair(int nth, out int a, out int b)
        {
            a = -1;
            b = -1;
            int seen = 0;
            for (int i = _cutTop - 1; i >= 0; i--)
            {
                if (!_cut[i].On || _cut[i].Family != (byte)WarFamily.Storm || _cut[i].Age > 0.05f) continue;
                if (seen == nth * 3) a = i;
                else if (seen == nth * 3 + 4) { b = i; return true; }
                seen++;
            }
            return false;
        }
    }
}
