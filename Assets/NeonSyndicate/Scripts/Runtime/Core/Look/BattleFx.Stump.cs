using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What is left where a crystal body broke: a stump of three to five crystals that stands for twenty seconds and
    /// sinks, and one to three crystals that arc out, wait and fly into the main gauntlet (looks only: the crystals are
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
            List<Vector2> uv = new List<Vector2>(p.Count);
            List<Color> white = new List<Color>(p.Count);
            for (int k = 0; k < p.Count; k++)
            {
                uv.Add(new Vector2(p[k].x + 0.5f, p[k].y + 0.5f));
                white.Add(Color.white);
            }
            Mesh mesh = new Mesh { name = "Battle shatter " + f };
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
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
            s.Count = (byte)ShatterRules.StumpCount(size, ShatterRules.Roll(seed, 2));
            float start = ShatterRules.Roll(seed, 3) * 6.28f, wide = Mathf.Lerp(1f, size, 0.5f);
            Vector3 tipA = at + Vector3.up * s.Height, tipB = at;
            for (int k = 0; k < s.Count; k++)
            {
                float turn = start + k * 2.4f, r1 = ShatterRules.Roll(seed, 10 + k), r2 = ShatterRules.Roll(seed, 20 + k);
                Vector3 side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float h = k == 0 ? s.Height : s.Height * (0.5f + 0.38f * r1), sink;
                Quaternion rot;
                Vector3 pos, scale;
                if (f == WarFamily.Glass && k >= 3)
                {
                    // Slivers that stay lying where the panes slid to.
                    rot = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(90f, Vector3.right);
                    scale = new Vector3(0.30f + 0.14f * r1, 0.34f + 0.16f * r2, 1f);
                    pos = at + side * ((0.30f + 0.22f * r2) * wide) + Vector3.up * 0.03f;
                }
                else
                {
                    float lean = k == 0 ? 3f + 5f * r2 : f == WarFamily.Storm ? 26f + 22f * r2 : f == WarFamily.Void ? 6f + 10f * r2 : 13f + 15f * r2;
                    rot = Quaternion.AngleAxis(lean, new Vector3(side.z, 0f, -side.x)) * Quaternion.AngleAxis(r1 * 360f, Vector3.up);
                    scale = StumpScale(f, h, k, r1, r2, out sink);
                    Vector3 foot = at + side * (k == 0 ? 0f : (0.12f + 0.08f * r2) * wide);
                    pos = foot + rot * new Vector3(0f, scale.y * (0.5f - sink), 0f);
                    if (k == 1) tipB = foot + rot * new Vector3(0f, scale.y * (1f - sink), 0f);
                }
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

        /// <summary>
        /// The size of one crystal of a stump that stands this tall above the ground, and the share of it below the
        /// ground. Stump crystals are stout: a cluster of faceted points, thick needles, heavy blocks, clear prisms.
        /// </summary>
        private static Vector3 StumpScale(WarFamily f, float tall, int k, float r1, float r2, out float sink)
        {
            float length;
            switch (f)
            {
                case WarFamily.Ember:
                    sink = 0.30f;
                    length = tall / (1f - sink);
                    return new Vector3(length * 1.45f, length, length * 1.25f);
                case WarFamily.Storm:
                    sink = 0.12f;
                    length = tall / (1f - sink);
                    return new Vector3(length * 2f, length, length * 2f);
                case WarFamily.Void:
                    sink = 0.20f;
                    length = tall / (1f - sink);
                    return new Vector3(length * (1f + 0.3f * r2), length * (k == 0 ? 1f : 0.75f), length * (0.9f + 0.3f * r1));
                default:
                    sink = 0.15f;
                    length = tall / (1f - sink);
                    return new Vector3(length * 1.1f, length, Mathf.Clamp(length * 6f, 1.5f, 3.5f));
            }
        }

        private static void Arc(Vector3 a, Vector3 b)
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
                    l.sharedMaterial = LineMat;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    l.receiveShadows = false;
                    l.positionCount = ArcPoints;
                    l.startWidth = 0.035f;
                    l.endWidth = 0.012f;
                    l.startColor = Hot(WarFamily.Storm);
                    l.endColor = Tint(WarFamily.Storm);
                    arc = new StumpArc { Line = l };
                    _stArc[i] = arc;
                }
                arc.A = a;
                arc.B = b;
                arc.Left = StumpExtraSeconds;
                arc.Jag = 0f;
                return;
            }
        }

        private static void StepStumps(float dt)
        {
            for (int i = 0; i < ArcCap; i++)
            {
                StumpArc arc = _stArc[i];
                if (arc == null || arc.Line == null || arc.Left <= 0f) continue;
                arc.Left -= dt;
                if (arc.Left <= 0f) { arc.Line.enabled = false; continue; }
                arc.Jag -= dt;
                if (arc.Jag > 0f) continue;
                arc.Jag = 0.05f;
                // It flickers: on for most blinks, off for some.
                arc.Line.enabled = Random.value > 0.3f;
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
                float down = ShatterRules.StumpBuried(age) * (_stStump[i].Height + 0.12f);
                for (int k = 0; k < _stStump[i].Count; k++)
                {
                    Matrix4x4 m = _stBase[i * ShatterRules.StumpCrystals + k];
                    m.m13 -= down;
                    PutWhole(family, ref m);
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
