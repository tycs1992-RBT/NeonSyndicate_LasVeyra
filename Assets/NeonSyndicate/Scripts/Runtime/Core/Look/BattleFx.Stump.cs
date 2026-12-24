using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What is left where a crystal body broke: a stump of three to six blades in the growth of its family (thick Ember
    /// wedges, a bush of Storm needles, stacked black Void slabs, a thin fan of Glass) that stands for eight seconds
    /// while its light goes out from the top down, and sinks, and one to three crystals that arc out, wait and fly into the main gauntlet (looks only: the crystals are
    /// counted the moment the enemy falls). Also the one small shape of each family that all of this is made of.
    /// </summary>
    public static partial class BattleFx
    {
        private const int ArcCap = 6, ArcPoints = 5;
        private const float StumpExtraSeconds = 2f;

        private struct StumpData
        {
            public bool On, Extra, Dropped;
            public byte Family, Count;
            public float Age, Height, Tick;
            public Vector3 At;
            public int Seed;
        }

        private struct GemData
        {
            public bool On;
            public byte Family, Index;
            public float Age, Turn;
            public Vector3 From, Rest;
        }

        private sealed class StumpArc
        {
            public LineRenderer Line;
            public float Left, Jag;
            public Vector3 A, B;
            public int FromPiece = -1, ToPiece = -1;
        }

        private static readonly StumpData[] _stStump = new StumpData[ShatterRules.StumpCap];
        private static readonly Matrix4x4[] _stBase = new Matrix4x4[ShatterRules.StumpCap * ShatterRules.StumpCrystals];
        private static readonly GemData[] _stGem = new GemData[ShatterRules.GemCap];
        private static readonly StumpArc[] _stArc = new StumpArc[ArcCap];
        private static readonly Vector3[] _stArcPts = new Vector3[ArcPoints];
        private static readonly float[] _stChime = new float[3];
        private static int _stSeed, _stGems;

        private static void ResetStumps()
        {
            System.Array.Clear(_stStump, 0, _stStump.Length);
            System.Array.Clear(_stGem, 0, _stGem.Length);
            for (int i = 0; i < ArcCap; i++) _stArc[i] = null;
            for (int i = 0; i < _stChime.Length; i++) _stChime[i] = -100f;
            _stSeed = 0;
            _stGems = 0;
        }

        private static int StumpsAlive()
        {
            int n = 0;
            for (int i = 0; i < _stStump.Length; i++) if (_stStump[i].On) n++;
            return n;
        }

        // ------------------------------------------------------------------ the one shape of each family

        /// <summary>
        /// The shape every loose piece, growing crystal and stump of a family is made of: a wedge with six sides for
        /// Ember, a needle with a branch for Storm, a skewed block for Void, a thin pane for Glass. Each has exactly
        /// twelve triangles with flat faces, is one unit tall and stands along y around its middle.
        /// </summary>
        internal static Mesh ShatterMesh(WarFamily f)
        {
            int i = (int)f & 3;
            if (_sqMesh[i] != null) return _sqMesh[i];
            List<Vector3> p = new List<Vector3>(36), n = new List<Vector3>(36);
            List<int> t = new List<int>(36);
            switch (f)
            {
                case WarFamily.Ember:
                    {
                        Vector3 top = new Vector3(0.04f, 0.5f, 0f), low = new Vector3(0f, -0.5f, 0f), mid = new Vector3(0f, -0.16f, 0f);
                        for (int k = 0; k < 6; k++)
                        {
                            Vector3 a = EmberRim(k), b = EmberRim(k + 1);
                            Face(p, n, t, top, a, b, mid);
                            Face(p, n, t, low, b, a, mid);
                        }
                        break;
                    }
                case WarFamily.Storm:
                    Needle(p, n, t, new Vector3(0f, -0.5f, 0f), new Vector3(0f, 0.5f, 0f), 0.38f, 0.06f);
                    Needle(p, n, t, new Vector3(0f, -0.02f, 0f), new Vector3(0.30f, 0.34f, 0.08f), 0.25f, 0.04f);
                    break;
                case WarFamily.Void:
                    {
                        Vector3 a = new Vector3(-0.31f, -0.5f, -0.27f), b = new Vector3(0.31f, -0.5f, -0.27f), c = new Vector3(0.31f, -0.5f, 0.27f), d = new Vector3(-0.31f, -0.5f, 0.27f);
                        Vector3 e = new Vector3(-0.25f, 0.5f, -0.31f), g = new Vector3(0.37f, 0.38f, -0.31f), h = new Vector3(0.37f, 0.5f, 0.23f), j = new Vector3(-0.25f, 0.44f, 0.23f);
                        Quad(p, n, t, a, b, c, d, Vector3.zero);
                        Quad(p, n, t, e, g, h, j, Vector3.zero);
                        Quad(p, n, t, a, b, g, e, Vector3.zero);
                        Quad(p, n, t, b, c, h, g, Vector3.zero);
                        Quad(p, n, t, c, d, j, h, Vector3.zero);
                        Quad(p, n, t, d, a, e, j, Vector3.zero);
                        break;
                    }
                default:
                    {
                        const float z = 0.03f;
                        Vector3 mid = new Vector3(-0.05f, -0.06f, 0f);
                        Vector2[] rim = { new Vector2(-0.20f, -0.5f), new Vector2(0.22f, -0.34f), new Vector2(0.06f, 0.5f), new Vector2(-0.30f, 0.08f) };
                        Quad(p, n, t, new Vector3(rim[0].x, rim[0].y, z), new Vector3(rim[1].x, rim[1].y, z), new Vector3(rim[2].x, rim[2].y, z), new Vector3(rim[3].x, rim[3].y, z), mid);
                        Quad(p, n, t, new Vector3(rim[0].x, rim[0].y, -z), new Vector3(rim[1].x, rim[1].y, -z), new Vector3(rim[2].x, rim[2].y, -z), new Vector3(rim[3].x, rim[3].y, -z), mid);
                        for (int k = 0; k < 4; k++)
                        {
                            Vector2 a = rim[k], b = rim[(k + 1) & 3];
                            Quad(p, n, t, new Vector3(a.x, a.y, -z), new Vector3(b.x, b.y, -z), new Vector3(b.x, b.y, z), new Vector3(a.x, a.y, z), mid);
                        }
                        break;
                    }
            }
            // Every face has three corners of its own, so each corner can say how far the edges of its face are
            // (the battle stone draws light or shade along them) and that the shape is lit.
            List<Vector4> uv = new List<Vector4>(p.Count), edge = new List<Vector4>(p.Count);
            List<Color> white = new List<Color>(p.Count);
            for (int k = 0; k < p.Count; k++)
            {
                uv.Add(new Vector4(p[k].x + 0.5f, p[k].y + 0.5f, 0f, 0f));
                edge.Add(new Vector4(k % 3 == 0 ? 1f : 0f, k % 3 == 1 ? 1f : 0f, 1f, 0f));
                white.Add(Color.white);
            }
            Mesh mesh = new Mesh { name = "Battle shatter " + f };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, edge);
            mesh.SetColors(white);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            _sqMesh[i] = mesh;
            return mesh;
        }

        private static Vector3 EmberRim(int k)
        {
            float a = (k % 6) * Mathf.PI / 3f, r = (k & 1) == 0 ? 0.21f : 0.15f;
            return new Vector3(Mathf.Cos(a) * r, -0.16f, Mathf.Sin(a) * r * 0.8f);
        }

        /// <summary>One flat triangle that looks away from a point inside the shape.</summary>
        private static void Face(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
                normal = -normal;
            }
            int at = p.Count;
            p.Add(a); p.Add(b); p.Add(c);
            n.Add(normal); n.Add(normal); n.Add(normal);
            t.Add(at); t.Add(at + 1); t.Add(at + 2);
        }

        private static void Quad(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Face(p, n, t, a, b, c, inside);
            Face(p, n, t, a, c, d, inside);
        }

        /// <summary>A needle with three sides between two points, widest at a share of its length: six triangles.</summary>
        private static void Needle(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 from, Vector3 to, float widest, float radius)
        {
            Vector3 axis = (to - from).normalized, side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(axis, side);
            Vector3 mid = Vector3.Lerp(from, to, widest);
            Vector3[] rim = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI * 2f / 3f;
                rim[k] = mid + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * radius;
            }
            for (int k = 0; k < 3; k++)
            {
                Face(p, n, t, to, rim[k], rim[(k + 1) % 3], mid);
                Face(p, n, t, from, rim[(k + 1) % 3], rim[k], mid);
            }
        }

        // ------------------------------------------------------------------ stumps

        /// <summary>
        /// Leaves a stump of the family on the ground. There are at most 24; the oldest gives way. With extra, a Storm
        /// stump carries two arcs and a Void stump three floating stones for two seconds.
        /// </summary>
        internal static void Stump(WarFamily f, Vector3 at, float size, bool extra)
        {
            int slot = -1;
            float oldest = -1f;
            for (int i = 0; i < _stStump.Length; i++)
            {
                if (!_stStump[i].On) { slot = i; break; }
                if (_stStump[i].Age > oldest) { oldest = _stStump[i].Age; slot = i; }
            }
            if (slot < 0) return;
            int seed = ++_stSeed;
            StumpData s = new StumpData();
            s.On = true;
            s.Family = (byte)((int)f & 3);
            s.At = at;
            s.Seed = seed;
            s.Extra = extra;
            s.Height = ShatterRules.StumpHeight(size, ShatterRules.Roll(seed, 1));
            s.Count = (byte)ShatterRules.StumpCount(f, size, ShatterRules.Roll(seed, 2));
            float start = ShatterRules.Roll(seed, 3) * 6.28f, wide = Mathf.Lerp(1f, size, 0.5f);
            Vector3 tipA = at + Vector3.up * s.Height, tipB = at;
            Vector3 fan = new Vector3(Mathf.Cos(start), 0f, Mathf.Sin(start));
            for (int k = 0; k < s.Count; k++)
            {
                float turn = start + k * 2.4f, r1 = ShatterRules.Roll(seed, 10 + k), r2 = ShatterRules.Roll(seed, 20 + k);
                Vector3 side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float h = s.Height * ShatterRules.StumpBlade(k, s.Count, r1), sink, length;
                Quaternion rot;
                Vector3 pos, scale, foot;
                switch (f)
                {
                    case WarFamily.Ember:
                        // Thick wedges that lean away from the tallest one.
                        sink = 0.30f;
                        length = h / (1f - sink);
                        rot = Quaternion.AngleAxis(k == 0 ? 3f + 5f * r2 : 15f + 17f * r2, new Vector3(side.z, 0f, -side.x)) * Quaternion.AngleAxis(r1 * 360f, Vector3.up);
                        scale = new Vector3(length * 1.3f, length, length * 1.1f);
                        foot = at + side * (k == 0 ? 0f : (0.11f + 0.07f * r2) * wide);
                        pos = foot + rot * new Vector3(0f, scale.y * (0.5f - sink), 0f);
                        break;
                    case WarFamily.Storm:
                        // A bush of needles from one root, each its own way.
                        sink = 0.12f;
                        length = h / (1f - sink);
                        rot = Quaternion.AngleAxis(k == 0 ? 5f + 5f * r2 : 20f + 32f * r2, new Vector3(side.z, 0f, -side.x)) * Quaternion.AngleAxis(r1 * 360f, Vector3.up);
                        scale = new Vector3(length * 1.5f, length, length * 1.5f);
                        foot = at + side * (k == 0 ? 0f : (0.04f + 0.06f * r2) * wide);
                        pos = foot + rot * new Vector3(0f, scale.y * (0.5f - sink), 0f);
                        break;
                    case WarFamily.Void:
                        {
                            // Black slabs one on the other, each smaller and turned against the one below.
                            float each = s.Height / s.Count, thick = each * 1.12f;
                            float across = (0.46f - 0.25f * k / s.Count) * wide * (0.85f + 0.3f * r1);
                            sink = 0f;
                            rot = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(3f + 7f * r2, Vector3.right);
                            scale = new Vector3(across / 0.62f, thick, across * (0.7f + 0.3f * r2) / 0.54f);
                            foot = at + side * (0.035f * k * wide) + Vector3.up * (each * k);
                            pos = foot + Vector3.up * (thick * 0.5f - (k == 0 ? thick * 0.15f : 0f));
                            break;
                        }
                    default:
                        {
                            // A thin fan: panes from one root line, spread in their own plane like the fingers of a hand.
                            float across = k - (s.Count - 1) * 0.5f;
                            sink = 0.15f;
                            length = h / (1f - sink);
                            rot = Quaternion.LookRotation(new Vector3(-fan.z, 0f, fan.x), Vector3.up) * Quaternion.AngleAxis(across * 9f, Vector3.up)
                                * Quaternion.AngleAxis(-across * 24f + (r2 - 0.5f) * 8f, Vector3.forward);
                            scale = new Vector3(length * 0.62f, length, 0.75f);
                            foot = at + fan * (across * 0.045f * wide);
                            pos = foot + rot * new Vector3(0f, scale.y * (0.5f - sink), 0f);
                            break;
                        }
                }
                if (k == 1) tipB = foot + rot * new Vector3(0f, scale.y * (1f - sink), 0f);
                _stBase[slot * ShatterRules.StumpCrystals + k] = Matrix4x4.TRS(pos, rot, scale);
            }
            _stStump[slot] = s;
            if (!extra) return;
            if (f == WarFamily.Storm)
            {
                Arc(tipA, tipB);
                Arc(tipA, at + new Vector3(Mathf.Cos(start + 3f), 0.02f, Mathf.Sin(start + 3f)) * (0.45f * wide));
            }
            else if (f == WarFamily.Glass) Motes(f, at + Vector3.up * 0.2f, Vector3.down, 0.5f, 1f, 0.04f, 0.9f, 4);
        }

        /// <summary>An arc that jumps between two cut pieces of Storm for a third of a second and follows them.</summary>
        private static void ArcBetween(int from, int to)
        {
            StumpArc arc = Arc(_cut[from].Pos, _cut[to].Pos);
            if (arc == null) return;
            arc.FromPiece = from;
            arc.ToPiece = to;
            arc.Left = 0.32f;
        }

        private static StumpArc Arc(Vector3 a, Vector3 b)
        {
            for (int i = 0; i < ArcCap; i++)
            {
                StumpArc arc = _stArc[i];
                if (arc != null && arc.Left > 0f) continue;
                if (arc == null || arc.Line == null)
                {
                    GameObject go = new GameObject("Stump arc");
                    go.transform.SetParent(Root, false);
                    LineRenderer l = go.AddComponent<LineRenderer>();
                    l.useWorldSpace = true;
                    // Laid over the picture, not added to it: added light turns white before a bright sky.
                    l.sharedMaterial = DarkMat;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    l.receiveShadows = false;
                    l.positionCount = ArcPoints;
                    l.startWidth = 0.05f;
                    l.endWidth = 0.022f;
                    l.startColor = new Color(0.55f, 1f, 0.97f, 1f);
                    l.endColor = new Color(0.04f, 0.86f, 0.80f, 1f);
                    arc = new StumpArc { Line = l };
                    _stArc[i] = arc;
                }
                arc.A = a;
                arc.B = b;
                arc.Left = StumpExtraSeconds;
                arc.Jag = 0f;
                arc.FromPiece = -1;
                arc.ToPiece = -1;
                return arc;
            }
            return null;
        }

        private static void StepStumps(float dt)
        {
            for (int i = 0; i < ArcCap; i++)
            {
                StumpArc arc = _stArc[i];
                if (arc == null || arc.Line == null || arc.Left <= 0f) continue;
                arc.Left -= dt;
                if (arc.Left <= 0f) { arc.Line.enabled = false; continue; }
                bool follows = arc.FromPiece >= 0 && arc.ToPiece >= 0;
                if (follows)
                {
                    if (!_cut[arc.FromPiece].On || !_cut[arc.ToPiece].On) { arc.Left = 0f; arc.Line.enabled = false; continue; }
                    arc.A = _cut[arc.FromPiece].Pos;
                    arc.B = _cut[arc.ToPiece].Pos;
                }
                arc.Jag -= dt;
                if (arc.Jag > 0f && !follows) continue;
                if (arc.Jag <= 0f) arc.Jag = 0.05f;
                // It flickers: on for most blinks, off for some.
                arc.Line.enabled = follows || Random.value > 0.3f;
                for (int k = 0; k < ArcPoints; k++)
                {
                    float u = k / (ArcPoints - 1f);
                    _stArcPts[k] = Vector3.Lerp(arc.A, arc.B, u) + (k == 0 || k == ArcPoints - 1 ? Vector3.zero : Random.insideUnitSphere * 0.08f);
                }
                arc.Line.SetPositions(_stArcPts);
            }

            for (int i = 0; i < _stStump.Length; i++)
            {
                if (!_stStump[i].On) continue;
                float age = _stStump[i].Age + dt;
                _stStump[i].Age = age;
                if (ShatterRules.StumpGone(age)) { _stStump[i].On = false; continue; }
                int family = _stStump[i].Family;
                float down = ShatterRules.StumpBuried(age) * (_stStump[i].Height + 0.12f), glow = ShatterRules.StumpGlow(age);
                int count = _stStump[i].Count;
                for (int k = 0; k < count; k++)
                {
                    Matrix4x4 m = _stBase[i * ShatterRules.StumpCrystals + k];
                    m.m13 -= down;
                    // The light leaves from the top down: within each blade, and for stacked slabs the top slab first.
                    if (family == (int)WarFamily.Void) PutWhole(family, ref m, Mathf.Clamp01(glow * count - (count - 1 - k)), 0f, k * 1.7f + (_stStump[i].Seed & 7));
                    else PutWhole(family, ref m, glow, 1f, k * 1.7f + (_stStump[i].Seed & 7));
                }
                if (age > StumpExtraSeconds + 0.6f) continue;
                Vector3 at = _stStump[i].At;
                if (family == (int)WarFamily.Ember && !Calm)
                {
                    // It cools: a few last embers leave it.
                    _stStump[i].Tick -= dt;
                    if (_stStump[i].Tick <= 0f)
                    {
                        _stStump[i].Tick = 0.28f;
                        Motes(WarFamily.Ember, at + Vector3.up * (_stStump[i].Height * 0.6f), Vector3.up, 0.7f, 0.5f, 0.035f, 0.7f, 1);
                    }
                }
                else if (family == (int)WarFamily.Void && _stStump[i].Extra && !_stStump[i].Dropped)
                {
                    // Three stones hang over it, then drop.
                    bool drop = age >= StumpExtraSeconds;
                    for (int k = 0; k < 3; k++)
                    {
                        float turn = ShatterRules.Roll(_stStump[i].Seed, 40 + k) * 6.28f + age * 0.5f, far = 0.22f + 0.14f * k;
                        float lift = Mathf.Min(1f, age / 0.3f) * (_stStump[i].Height + 0.22f + 0.13f * k) + 0.05f * Mathf.Sin(age * 3f + k * 2f);
                        Vector3 pos = at + new Vector3(Mathf.Cos(turn) * far, lift, Mathf.Sin(turn) * far);
                        float big = 0.08f + 0.035f * k;
                        if (drop) Piece(WarFamily.Void, pos, pos, Vector3.zero, 0.5f, at.y);
                        else Put(family, pos, Quaternion.AngleAxis(age * 50f + k * 70f, new Vector3(0.3f, 1f, 0.2f)), new Vector3(big * 1.2f, big, big * 1.1f));
                    }
                    if (drop) _stStump[i].Dropped = true;
                }
            }
            StepGems(dt);
        }

        // ------------------------------------------------------------------ crystals for the gauntlet

        /// <summary>One to three crystals leave the body, wait, and fly into the player's main gauntlet. Looks only.</summary>
        internal static void Gems(WarFamily f, ShatterTier tier, Vector3 mid, Vector3 feet, Vector3 blow)
        {
            if (Game.Player == null || MathUtil.FlatDistance(feet, Game.PlayerPosition) > 40f) return;
            int count = ShatterRules.Gems(tier, Random.value), made = 0;
            Vector3 side = new Vector3(blow.z, 0f, -blow.x);
            for (int i = 0; i < _stGem.Length && made < count; i++)
            {
                if (_stGem[i].On) continue;
                float turn = (made - (count - 1) * 0.5f) * 0.9f + Random.Range(-0.25f, 0.25f);
                Vector3 way = blow * Mathf.Cos(turn) + side * Mathf.Sin(turn);
                GemData g = new GemData();
                g.On = true;
                g.Family = (byte)((int)f & 3);
                g.Index = (byte)made;
                g.Age = -0.06f * made;
                g.Turn = Random.value * 360f;
                g.From = mid;
                g.Rest = feet + way * Random.Range(0.6f, 1.1f) + Vector3.up * Random.Range(0.8f, 1.1f);
                _stGem[i] = g;
                made++;
            }
            _stGems += made;
        }

        private static void StepGems(float dt)
        {
            if (_stGems <= 0) return;
            PlayerController player = Game.Player;
            bool has = player != null;
            Vector3 hand = Vector3.zero;
            if (has) hand = player.Rig != null && player.Rig.HandR != null ? player.Rig.HandR.position : player.ChestPosition;
            int left = 0;
            for (int i = 0; i < _stGem.Length; i++)
            {
                if (!_stGem[i].On) continue;
                float age = _stGem[i].Age + dt;
                _stGem[i].Age = age;
                if (age < 0f) { left++; continue; }
                WarFamily f = (WarFamily)_stGem[i].Family;
                Vector3 at;
                bool flying = ShatterRules.Gem(age, _stGem[i].From, _stGem[i].Rest, has ? hand : _stGem[i].Rest, out at);
                if (!flying)
                {
                    _stGem[i].On = false;
                    if (!has) continue;
                    Motes(f, hand, Vector3.up, 1.2f, 1f, 0.04f, 0.3f, 3);
                    if (ShatterRules.Allow(_stChime, Time.unscaledTime, ShatterRules.VoiceWindow))
                        BattleSounds.Play(ShatterChimeClip, f, hand, 0.35f, ShatterRules.ChimePitch(_stGem[i].Index));
                    continue;
                }
                left++;
                float size = ShatterRules.GemSize(age) * (f == WarFamily.Ember ? 0.24f : f == WarFamily.Storm ? 0.30f : f == WarFamily.Void ? 0.15f : 0.26f);
                Quaternion rot = Quaternion.AngleAxis(_stGem[i].Turn + age * 420f, Vector3.up) * Quaternion.AngleAxis(18f, Vector3.right);
                Put(_stGem[i].Family, at, rot, new Vector3(size, size, size));
                // A thin trail of its light on the way home, so the eye follows it into the hand.
                if (age > ShatterRules.GemOutSeconds + ShatterRules.GemWaitSeconds && dt > 0f) Motes(f, at, Vector3.zero, 0.2f, 1f, 0.035f, 0.22f, 1);
            }
            _stGems = left;
        }
    }
}
