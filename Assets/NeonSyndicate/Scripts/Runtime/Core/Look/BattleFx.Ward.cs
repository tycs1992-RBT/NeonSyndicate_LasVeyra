using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Crystal plates floating around a body: a shield anyone can see. The caller keeps it to tell how much is left, where
    /// it was hit and when it breaks; after Break or Remove every call does nothing.
    /// </summary>
    public sealed class WardLook
    {
        internal BattleFx.WardBody Body;

        /// <summary>How much of the ward is left, 0 to 1: fewer plates as it falls, and the last one of them cracked.</summary>
        public void Set(float share) { if (Body != null) Body.Set(share); }

        /// <summary>The ward was hit at this point: the nearest plate flashes and is pushed in.</summary>
        public void Hit(Vector3 at) { if (Body != null) Body.Hit(at); }

        /// <summary>The ward bursts: every plate left breaks into pieces.</summary>
        public void Break() { if (Body != null) Body.Burst(); }

        /// <summary>Takes the ward away quietly.</summary>
        public void Remove() { if (Body != null) Body.Free(); }
    }

    public static partial class BattleFx
    {
        internal const int Plates = 6;
        private const int WardCap = 14;

        private static readonly List<WardBody> _wards = new List<WardBody>();

        private static readonly Material[] _wardStone = new Material[Families];

        private static void ResetWards()
        {
            _wards.Clear();
            for (int i = 0; i < Families; i++) { _wardStone[i] = null; _wardCrystal[i] = null; }
        }

        private static readonly WardCrystal[] _wardCrystal = new WardCrystal[Families];

        /// <summary>A grown crystal as it floats in a ward: its mesh, how tall that is, and its stone at rest and struck.</summary>
        internal sealed class WardCrystal
        {
            public Mesh Mesh;
            public float High;
            public Material[] Calm, Hot;
        }

        /// <summary>
        /// The crystal the wards of a family are made of. Broad smooth plates read as barrels round the body, and the clusters of
        /// the Blender kit as boulders that hide the fight: a ward is a ring of slim shards. Null without the look.
        /// </summary>
        private static WardCrystal Grown(WarFamily f)
        {
            int at = (int)f & 3;
            if (_wardCrystal[at] == null)
            {
                WardCrystal w = new WardCrystal();
                Material stone = LookKit.On ? LookMats.FightCrystal(MarkFusionRules.StyleOf(f)) : null;
                if (stone != null)
                {
                    w.Calm = new[] { stone };
                    w.Hot = new[] { Lit(f) };
                    w.High = 1f;
                    w.Mesh = WardShard(f);
                }
                _wardCrystal[at] = w;
            }
            return _wardCrystal[at].Mesh != null ? _wardCrystal[at] : null;
        }

        /// <summary>
        /// One crystal of a ward, one unit tall with its zero at the lower point: a slim stone, pointed at both ends, with the small
        /// ones of its family grown to it (barbs of Ember, needles of Storm, a block of Void, thin panes of Glass).
        /// </summary>
        internal static Mesh WardShard(WarFamily f)
        {
            return Kept("ward shard " + f, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<Color> c = new List<Color>();
                List<int> t = new List<int>();
                switch (f)
                {
                    case WarFamily.Ember:
                        Spire(p, n, c, t, Vector3.zero, new Vector3(0.02f, 1f, 0f), 1f, 0.095f, 0.070f, 5, 1);
                        Spire(p, n, c, t, new Vector3(0.05f, 0.24f, 0f), new Vector3(0.42f, 1f, 0.05f), 0.46f, 0.048f, 0.040f, 4, 21);
                        Spire(p, n, c, t, new Vector3(-0.05f, 0.40f, 0.01f), new Vector3(-0.50f, 1f, -0.05f), 0.34f, 0.040f, 0.034f, 4, 41);
                        break;
                    case WarFamily.Storm:
                        Spire(p, n, c, t, Vector3.zero, Vector3.up, 1f, 0.060f, 0.048f, 4, 2);
                        for (int k = 0; k < 4; k++)
                            Spire(p, n, c, t, new Vector3((k & 1) == 0 ? 0.03f : -0.03f, 0.22f + 0.13f * k, 0f), new Vector3((k & 1) == 0 ? 0.75f : -0.75f, 1f, 0.12f * (k - 1.5f)), 0.30f - 0.035f * k, 0.022f, 0.020f, 3, 22 + 20 * k);
                        break;
                    case WarFamily.Void:
                        Spire(p, n, c, t, Vector3.zero, new Vector3(-0.03f, 1f, 0f), 1f, 0.125f, 0.105f, 5, 3);
                        Spire(p, n, c, t, new Vector3(0.09f, 0.14f, 0.02f), new Vector3(0.16f, 1f, 0f), 0.50f, 0.080f, 0.075f, 5, 23);
                        break;
                    default:
                        Spire(p, n, c, t, Vector3.zero, Vector3.up, 1f, 0.110f, 0.040f, 6, 4);
                        Spire(p, n, c, t, new Vector3(0.10f, 0.20f, 0.015f), new Vector3(0.09f, 1f, 0f), 0.60f, 0.062f, 0.026f, 6, 24);
                        Spire(p, n, c, t, new Vector3(-0.09f, 0.30f, -0.010f), new Vector3(-0.08f, 1f, 0f), 0.46f, 0.052f, 0.024f, 6, 44);
                        break;
                }
                Mesh mesh = Bake(p, n, t);
                mesh.SetColors(c);
                return mesh;
            });
        }

        /// <summary>
        /// A cut crystal between two points: a short lower point, a waist, a long body and an upper point beside the axis. Every facet
        /// carries its own tone, and the last colour channel runs from foot to tip (LookCrystal.shader reads both).
        /// </summary>
        private static void Spire(List<Vector3> p, List<Vector3> n, List<Color> c, List<int> t, Vector3 foot, Vector3 way, float tall, float wide, float deep, int sides, int seed)
        {
            way = way.normalized;
            Vector3 x = Vector3.ProjectOnPlane(Vector3.right, way).normalized, z = Vector3.Cross(x, way);
            float[] at = { 0.15f, 0.34f, 0.76f }, thick = { 0.62f, 1f, 0.80f };
            Vector3[,] ring = new Vector3[3, sides];
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < sides; k++)
                {
                    // Each arris leans its own way, so no two faces are alike.
                    float own = Mathf.Repeat(Mathf.Sin((seed + k * 7) * 12.9898f) * 43.7585f, 1f), a = (k + 0.28f * own) * Mathf.PI * 2f / sides, w = thick[r] * (0.86f + 0.28f * own);
                    ring[r, k] = foot + way * (tall * (at[r] + (r == 2 ? 0.07f : 0.03f) * (own - 0.5f))) + x * (Mathf.Cos(a) * wide * w) + z * (Mathf.Sin(a) * deep * w);
                }
            Vector3 tip = foot + way * tall + x * (wide * 0.22f), root = foot;
            for (int k = 0; k < sides; k++)
            {
                int j = (k + 1) % sides;
                Vector3 axis = foot + way * (tall * 0.5f);
                Pane(p, n, c, t, root, ring[0, k], ring[0, j], axis, foot, way, tall, seed + k);
                for (int r = 0; r < 2; r++)
                {
                    Pane(p, n, c, t, ring[r, k], ring[r + 1, k], ring[r, j], axis, foot, way, tall, seed + k + 11 * (r + 1));
                    Pane(p, n, c, t, ring[r, j], ring[r + 1, k], ring[r + 1, j], axis, foot, way, tall, seed + k + 11 * (r + 1));
                }
                Pane(p, n, c, t, ring[2, k], tip, ring[2, j], axis, foot, way, tall, seed + k + 37);
            }
        }

        private static void Pane(List<Vector3> p, List<Vector3> n, List<Color> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 middle, Vector3 foot, Vector3 way, float tall, int seed)
        {
            Vector3 m = Vector3.Cross(b - a, d - a).normalized, mid = (a + b + d) / 3f;
            Vector3 from = middle + way * Vector3.Dot(mid - middle, way);
            // The points themselves look along the axis; the side of the stone decides for all other faces.
            bool turned = Vector3.Dot(m, mid - from) < 0f;
            float tone = Mathf.Repeat(Mathf.Sin(seed * 12.9898f + 4.1f) * 43.7585f, 1f);
            int o = p.Count;
            p.Add(a); p.Add(turned ? d : b); p.Add(turned ? b : d);
            for (int i = 0; i < 3; i++)
            {
                float up = Mathf.Clamp01(Vector3.Dot(p[o + i] - foot, way) / Mathf.Max(0.001f, tall));
                c.Add(new Color(0.94f, 0.46f, tone, 0.77f + 0.23f * up));
                n.Add(turned ? -m : m);
                t.Add(o + i);
            }
        }

        /// <summary>The stone of a ward's plates: grown crystal as in the world around. The fine skin of the weapons looks like felt at this size.</summary>
        private static Material WardStone(WarFamily f)
        {
            int at = (int)f & 3;
            if (_wardStone[at] != null) return _wardStone[at];
            Material grown = LookKit.On ? LookMats.FamilyCrystal(MarkFusionRules.StyleOf(f)) : null;
            if (grown == null) return Stone(f);
            Material m = new Material(grown) { name = "Ward " + f };
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            if (m.HasProperty("_NightLook")) m.SetVector("_NightLook", new Vector4(0f, 0f, 1f, -1f));
            _wardStone[at] = m;
            return m;
        }

        /// <summary>Crystal plates of a family floating around a body. It follows the body by itself and starts whole.</summary>
        public static WardLook Ward(CharacterBase who, WarFamily f)
        {
            WardLook look = new WardLook();
            if (who == null || Root == null) return look;
            WardBody body = null;
            for (int i = 0; i < _wards.Count && body == null; i++) if (_wards[i].Owner == null && _wards[i].Root != null) body = _wards[i];
            if (body == null)
            {
                if (_wards.Count >= WardCap) return look;
                body = new WardBody();
                _wards.Add(body);
            }
            body.Begin(look, who, f);
            return look;
        }

        private static void StepWards(float dt)
        {
            for (int i = 0; i < _wards.Count; i++) if (_wards[i].Owner != null) _wards[i].Step(dt);
        }

        private static void Flat(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 m = Vector3.Cross(b - a, c - a).normalized;
            bool turned = Vector3.Dot(m, (a + b + c) / 3f - inside) < 0f;
            int o = p.Count;
            p.Add(a); p.Add(turned ? c : b); p.Add(turned ? b : c);
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        /// <summary>
        /// One plate of a ward, one unit tall, facing along z: a cut slab whose outline is the sign of its family (a jagged
        /// flame, a forked rod, a heavy block, a smooth petal).
        /// </summary>
        internal static Mesh PlateMesh(WarFamily f)
        {
            return Kept("plate " + f, () =>
            {
                Vector2[] o;
                float thick, bulge;
                switch (f)
                {
                    case WarFamily.Ember:
                        o = new[] { new Vector2(0f, 0.50f), new Vector2(-0.11f, 0.26f), new Vector2(-0.25f, 0.42f), new Vector2(-0.29f, 0.04f), new Vector2(-0.19f, -0.30f), new Vector2(0f, -0.50f), new Vector2(0.19f, -0.30f), new Vector2(0.29f, 0.04f), new Vector2(0.25f, 0.42f), new Vector2(0.11f, 0.26f) };
                        thick = 0.05f; bulge = 0.06f;
                        break;
                    case WarFamily.Storm:
                        o = new[] { new Vector2(0f, 0.30f), new Vector2(-0.10f, 0.50f), new Vector2(-0.19f, 0.18f), new Vector2(-0.15f, -0.26f), new Vector2(-0.06f, -0.50f), new Vector2(0f, -0.34f), new Vector2(0.06f, -0.50f), new Vector2(0.15f, -0.26f), new Vector2(0.19f, 0.18f), new Vector2(0.10f, 0.50f) };
                        thick = 0.035f; bulge = 0.04f;
                        break;
                    case WarFamily.Void:
                        o = new[] { new Vector2(-0.29f, 0.38f), new Vector2(-0.36f, 0f), new Vector2(-0.27f, -0.42f), new Vector2(0.27f, -0.42f), new Vector2(0.36f, 0f), new Vector2(0.29f, 0.38f) };
                        thick = 0.13f; bulge = 0.07f;
                        break;
                    default:
                        o = new Vector2[10];
                        for (int k = 0; k < 10; k++)
                        {
                            float a = k * Mathf.PI * 2f / 10f + Mathf.PI * 0.5f, r = k == 0 || k == 5 ? 0.5f : 0.36f;
                            o[k] = new Vector2(Mathf.Cos(a) * r * 0.62f, Mathf.Sin(a) * r * (k == 0 || k == 5 ? 1f : 1.05f));
                        }
                        thick = 0.022f; bulge = 0.03f;
                        break;
                }
                return CutPlate(o, thick, bulge);
            });
        }

        /// <summary>
        /// A plate cut like a gem: a sharp rim, a ring of tall facets, a ring of small ones and a crown, each facet with its
        /// own tone, dark and lit in the middle, clear towards the rim. Without corner colours the crystal shader takes the
        /// whole plate for one worn edge, and it looks like a painted board.
        /// </summary>
        private static Mesh CutPlate(Vector2[] o, float thick, float bulge)
        {
            int count = o.Length;
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            Vector3[] rim = new Vector3[count], foot = new Vector3[count], ring = new Vector3[count], top = new Vector3[count];
            float face = thick * 0.5f;
            for (int k = 0; k < count; k++)
            {
                Vector2 a = o[k], half = (o[k] + o[(k + 1) % count]) * 0.5f;
                float wave = 0.5f + 0.5f * Mathf.Sin(k * 2.4f + 1.1f), out1 = Mathf.Lerp(0.64f, 0.80f, wave), out2 = Mathf.Lerp(0.40f, 0.26f, wave);
                rim[k] = new Vector3(a.x, a.y, face);
                foot[k] = new Vector3(a.x, a.y, -face);
                ring[k] = new Vector3(half.x * out1, half.y * out1, face + bulge * Mathf.Lerp(0.95f, 0.55f, wave));
                top[k] = new Vector3(a.x * out2, a.y * out2, face + bulge * Mathf.Lerp(1.25f, 1.65f, wave));
            }
            Vector3 crown = new Vector3(0.015f, 0.05f, face + bulge * 1.55f), back = new Vector3(0f, 0f, -face - bulge * 0.5f);
            for (int k = 0; k < count; k++)
            {
                int j = (k + 1) % count;
                Facet(p, n, c, t, rim[k], rim[j], ring[k], 1f, 1f, 0.90f, -1f, k * 5);
                Facet(p, n, c, t, rim[j], ring[j], ring[k], 1f, 0.90f, 0.90f, -1f, k * 5 + 1);
                Facet(p, n, c, t, ring[k], ring[j], top[j], 0.90f, 0.90f, 0.80f, -1f, k * 5 + 2);
                Facet(p, n, c, t, top[k], ring[k], top[j], 0.80f, 0.90f, 0.80f, -1f, k * 5 + 3);
                Facet(p, n, c, t, top[k], top[j], crown, 0.80f, 0.80f, 0.76f, -1f, k * 5 + 4);
                Facet(p, n, c, t, back, foot[k], foot[j], 0.80f, 1f, 1f, 1f, k * 3 + 101);
                Facet(p, n, c, t, rim[k], foot[k], foot[j], 1f, 1f, 1f, 0f, k * 3 + 102);
                Facet(p, n, c, t, rim[k], foot[j], rim[j], 1f, 1f, 1f, 0f, k * 3 + 103);
            }
            Mesh mesh = Bake(p, n, t);
            mesh.SetColors(c);
            return mesh;
        }

        /// <summary>One facet. side says from where it is seen: -1 the front, 1 the back, 0 outwards from the middle.</summary>
        private static void Facet(List<Vector3> p, List<Vector3> n, List<Color> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, float ta, float tb, float td, float side, int seed)
        {
            Vector3 m = Vector3.Cross(b - a, d - a).normalized, mid = (a + b + d) / 3f;
            float facing = side < 0f ? m.z : side > 0f ? -m.z : m.x * mid.x + m.y * mid.y;
            bool turned = facing < 0f;
            float tone = Mathf.Repeat(Mathf.Sin(seed * 12.9898f + 4.1f) * 43.7585f, 1f);
            int o = p.Count;
            p.Add(a); p.Add(turned ? d : b); p.Add(turned ? b : d);
            float t1 = turned ? td : tb, t2 = turned ? tb : td;
            c.Add(new Color(1f, ta > 0.95f ? 0.70f : 0.50f, tone, ta));
            c.Add(new Color(1f, t1 > 0.95f ? 0.70f : 0.50f, tone, t1));
            c.Add(new Color(1f, t2 > 0.95f ? 0.70f : 0.50f, tone, t2));
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        /// <summary>Thin bright slivers that lie on a plate: its cracks.</summary>
        private static Mesh CrackMesh()
        {
            return Kept("plate cracks", () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                Vector3 at = new Vector3(0.02f, 0.05f, 0.075f);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.31f + 0.4f;
                    Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    LookGear.Shard(p, n, t, at, d, 0.010f, 0.20f + 0.05f * (k % 3), a);
                    if ((k & 1) == 0) LookGear.Shard(p, n, t, at + d * 0.13f, new Vector3(Mathf.Cos(a + 0.8f), Mathf.Sin(a + 0.8f), 0f), 0.007f, 0.10f, a);
                }
                return Bake(p, n, t);
            });
        }

        internal sealed class WardBody
        {
            public Transform Root;
            public WardLook Owner;

            private readonly Transform[] _plate = new Transform[Plates];
            private readonly MeshRenderer[] _render = new MeshRenderer[Plates], _crack = new MeshRenderer[Plates];
            private readonly MeshFilter[] _filter = new MeshFilter[Plates];
            private readonly float[] _flash = new float[Plates];
            private readonly bool[] _weak = new bool[Plates], _hot = new bool[Plates];
            private WardCrystal _grown;
            private CharacterBase _who;
            private WarFamily _family;
            private float _turn, _age, _scale, _radius, _height;
            private int _shown;

            public WardBody()
            {
                GameObject go = new GameObject("Ward");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                for (int i = 0; i < Plates; i++)
                {
                    _render[i] = Part("Plate", Root, null, null);
                    _filter[i] = _render[i].GetComponent<MeshFilter>();
                    _plate[i] = _render[i].transform;
                    _crack[i] = Part("Cracks", _plate[i], CrackMesh(), null);
                }
                go.SetActive(false);
            }

            public void Begin(WardLook owner, CharacterBase who, WarFamily f)
            {
                Owner = owner;
                owner.Body = this;
                _who = who;
                _family = f;
                _age = 0f;
                _turn = Random.value * 6.28f;
                _height = who.BodyHeight > 0.2f ? who.BodyHeight : 1.8f;
                _radius = Mathf.Max(0.55f, (who.BodyRadius > 0.05f ? who.BodyRadius : 0.3f) * 1.6f + 0.30f);
                // Beside a giant the plates stay smaller than he is: big ones read as boards.
                _scale = Mathf.Clamp(_height / 1.8f, 0.5f, 1.7f) * (Calm ? 0.85f : 1f);
                _grown = Grown(f);
                Mesh mesh = _grown != null ? _grown.Mesh : PlateMesh(f);
                Material lit = Lit(f);
                for (int i = 0; i < Plates; i++)
                {
                    _filter[i].sharedMesh = mesh;
                    Paint(i, false);
                    _weak[i] = false;
                    _crack[i].sharedMaterial = lit;
                    _crack[i].enabled = false;
                    _render[i].enabled = true;
                    _flash[i] = 0f;
                }
                _shown = Plates;
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            private void Paint(int i, bool hot)
            {
                _hot[i] = hot;
                if (_grown != null) _render[i].sharedMaterials = hot ? _grown.Hot : _grown.Calm;
                else _render[i].sharedMaterial = hot ? Lit(_family) : WardStone(_family);
            }

            /// <summary>The middle of a plate or crystal in the world (a grown crystal has its zero at its foot).</summary>
            private Vector3 Middle(int i)
            {
                return _grown == null ? _plate[i].position : _plate[i].position + _plate[i].up * (_plate[i].localScale.y * _grown.High * 0.5f);
            }

            public void Free()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                _who = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void Set(float share)
            {
                int shown = BattleFxMath.PlatesShown(share, Plates);
                for (int i = 0; i < Plates; i++)
                {
                    bool on = i < shown;
                    if (!on && i < _shown) Lose(i, 0.6f);
                    _render[i].enabled = on;
                    bool cracked = on && BattleFxMath.PlateCracked(i, share, Plates);
                    _crack[i].enabled = cracked && _grown == null;
                    _weak[i] = cracked && _grown != null;
                }
                _shown = shown;
            }

            private void Lose(int i, float power)
            {
                Vector3 at = Middle(i), away = (at - Root.position).normalized;
                Shards(_family, at, away + Vector3.up * 0.4f, 3.5f * power + 1.5f, 0.7f, 0.10f * _scale, 0.7f, 5);
                if (_family == WarFamily.Void) Inward(_family, at, 0.5f * _scale, 4, 0.06f);
                else Motes(_family, at, away, 2.5f, 0.9f, 0.05f, 0.5f, 5);
            }

            public void Hit(Vector3 at)
            {
                int best = -1;
                float near = float.MaxValue;
                for (int i = 0; i < _shown; i++)
                {
                    float d = (Middle(i) - at).sqrMagnitude;
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) return;
                _flash[best] = 0.16f;
                Paint(best, true);
                Vector3 spot = Middle(best);
                BattleFx.Ring(_family, spot, spot - Root.position - Vector3.up * (spot.y - Root.position.y), _family == WarFamily.Void ? 0.5f * _scale : 0.08f, _family == WarFamily.Void ? 0.06f : 0.5f * _scale, 0.05f, 0.2f, true);
                Motes(_family, spot, (spot - Root.position).normalized, 3f, 1f, 0.045f, 0.3f, 4);
            }

            public void Burst()
            {
                for (int i = 0; i < _shown; i++) Lose(i, 1.2f);
                Vector3 mid = Root.position + Vector3.up * (_height * 0.55f);
                BattleFx.Ring(_family, mid, Vector3.up, _family == WarFamily.Void ? _radius * 2.2f : _radius * 0.5f, _family == WarFamily.Void ? 0.15f : _radius * 2.4f, 0.10f, 0.32f, true);
                Glint(mid, _family, 3.5f, 6f, 0.16f);
                Free();
            }

            public void Step(float dt)
            {
                if (Root == null || _who == null) { Free(); return; }
                _age += dt;
                _turn = Mathf.Repeat(_turn + dt * 0.7f, Mathf.PI * 2f);
                Vector3 feet = _who.transform.position;
                Root.position = feet;
                float grown = BattleFxMath.Rise(_age, 0.22f);
                for (int i = 0; i < _shown; i++)
                {
                    Vector3 at = BattleFxMath.Plate(i, Plates, _turn, _radius, _height);
                    float push = 0f;
                    if (_flash[i] > 0f)
                    {
                        _flash[i] -= dt;
                        push = Mathf.Max(0f, _flash[i]) / 0.16f;
                    }
                    // Struck, or the last one left and about to break: its light jumps.
                    bool hot = _flash[i] > 0f || (_weak[i] && Mathf.Repeat(_age * 3.1f + i * 0.37f, 1f) < 0.22f);
                    if (hot != _hot[i]) Paint(i, hot);
                    at.y += 0.04f * _scale * Mathf.Sin(_age * 1.7f + i * 1.1f);
                    Vector3 flat = new Vector3(at.x, 0f, at.z);
                    if (_grown != null)
                    {
                        float tall = 0.44f * _scale * (0.78f + 0.11f * (i * 3 % 5)) * grown * (1f + 0.12f * push);
                        Quaternion lean = Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(-7f, 0f, (i & 1) == 0 ? 9f : -9f) * Quaternion.Euler(0f, i * 73f, 0f);
                        _plate[i].localRotation = lean;
                        _plate[i].localPosition = at - flat.normalized * (0.14f * push) - lean * Vector3.up * (tall * 0.5f);
                        _plate[i].localScale = Vector3.one * Mathf.Max(0.001f, tall / _grown.High);
                        continue;
                    }
                    _plate[i].localPosition = at - flat.normalized * (0.14f * push);
                    _plate[i].localRotation = Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(-8f, 0f, (i & 1) == 0 ? 5f : -5f);
                    _plate[i].localScale = Vector3.one * (0.27f * _scale * grown * (1f + 0.12f * push));
                }
            }
        }
    }
}
