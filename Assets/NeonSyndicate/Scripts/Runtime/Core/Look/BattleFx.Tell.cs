using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A sign that an attack is coming. It fills up, and full means the attack lands now. The caller keeps it only to aim
    /// or cancel it; when it has ended every call does nothing.
    /// </summary>
    public sealed class TellMark
    {
        internal BattleFx.TellBody Body;

        /// <summary>True while the sign is still filling or flashing.</summary>
        public bool Live { get { return Body != null; } }

        /// <summary>Moves the sign while it fills: a line from one point to another, a cone from a point towards another, a ring to a new centre (the second point is ignored).</summary>
        public void Aim(Vector3 from, Vector3 to) { if (Body != null) Body.Aim(from, to); }

        /// <summary>Takes the sign away at once, without its flash.</summary>
        public void Cancel() { if (Body != null) Body.End(); }
    }

    public static partial class BattleFx
    {
        private const int TellCap = 24, FlareCap = 14;
        private const float Lift = 0.06f;

        private static readonly List<TellBody> _tells = new List<TellBody>();
        private static readonly TellPlan[] _plans = new TellPlan[12];
        private static readonly Mesh[] _flareMesh = new Mesh[Families];

        private static void ResetTells()
        {
            _tells.Clear();
            for (int i = 0; i < _plans.Length; i++) _plans[i] = null;
            for (int i = 0; i < Families; i++) _flareMesh[i] = null;
        }

        /// <summary>A line on the ground that fills from its start to its end; full means it lands now.</summary>
        public static TellMark Line(Vector3 from, Vector3 to, float width, WarFamily f, float seconds)
        {
            // A line's length comes from its two points; its width is the second measure (BattleFxMath.Point).
            return Sign(BattleFxMath.Line, from, to, 1f, Mathf.Max(0.2f, width), f, seconds);
        }

        /// <summary>A ring on the ground that fills from its centre to its rim.</summary>
        public static TellMark Ring(Vector3 centre, float radius, WarFamily f, float seconds)
        {
            return Sign(BattleFxMath.Ring, centre, centre + Vector3.forward, Mathf.Max(0.3f, radius), 0f, f, seconds);
        }

        /// <summary>A cone on the ground that fills from its point outwards. The half angle is in degrees.</summary>
        public static TellMark Cone(Vector3 from, Vector3 ahead, float reach, float halfAngle, WarFamily f, float seconds)
        {
            Vector3 flat = new Vector3(ahead.x, 0f, ahead.z);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
            return Sign(BattleFxMath.Cone, from, from + flat.normalized, Mathf.Max(0.5f, reach), Mathf.Clamp(halfAngle, 4f, 170f), f, seconds);
        }

        /// <summary>Crystal that swells and lights up on a fist or a muzzle; at its full size the attack leaves.</summary>
        public static TellMark Flare(Transform hand, WarFamily f, float size, float seconds)
        {
            TellMark mark = new TellMark();
            if (hand == null || Root == null) return mark;
            TellBody b = FreeTell(true);
            if (b == null) return mark;
            b.Begin(mark, 3, f, seconds);
            b.Hand = hand;
            b.Size = Mathf.Max(0.05f, size) * (Calm ? 0.7f : 1f);
            b.ShowFlare();
            return mark;
        }

        private static TellMark Sign(int shape, Vector3 from, Vector3 to, float a, float b, WarFamily f, float seconds)
        {
            TellMark mark = new TellMark();
            if (Root == null) return mark;
            TellBody body = FreeTell(false);
            if (body == null) return mark;
            body.Begin(mark, shape, f, seconds);
            body.A = a;
            body.B = b;
            body.ShowSign(from, to);
            return mark;
        }

        private static TellBody FreeTell(bool flare)
        {
            int count = 0;
            for (int i = 0; i < _tells.Count; i++)
            {
                TellBody b = _tells[i];
                if (b.IsFlare != flare) continue;
                count++;
                if (b.Owner == null && b.Root != null) return b;
            }
            if (count >= (flare ? FlareCap : TellCap)) return null;
            TellBody made = new TellBody(flare);
            _tells.Add(made);
            return made;
        }

        private static void StepTells(float dt)
        {
            for (int i = 0; i < _tells.Count; i++) if (_tells[i].Owner != null) _tells[i].Step(dt);
        }

        // ------------------------------------------------------------------ the pattern of each family, drawn once

        /// <summary>The drawing of one sign: corners in (u, v) with offsets in metres, their colours and how each follows the fill.</summary>
        internal sealed class TellPlan
        {
            public readonly List<float> U = new List<float>(), V = new List<float>(), Du = new List<float>(), Dv = new List<float>();
            public readonly List<byte> Mode = new List<byte>();
            public readonly List<Color32> Col = new List<Color32>();
            public readonly List<int> Tris = new List<int>();
            public int[] TriArray;
            public int Nu, Nv;

            public int Corner(float u, float v, float du, float dv, Color32 c, byte mode)
            {
                U.Add(u); V.Add(v); Du.Add(du); Dv.Add(dv); Col.Add(c); Mode.Add(mode);
                return U.Count - 1;
            }

            /// <summary>A band between two u and two v, cut into pieces so it follows a curve and the ground.</summary>
            public void Band(float u0, float u1, float v0, float v1, float du0, float du1, Color32 c, byte mode)
            {
                int su = mode == 2 ? 1 : Mathf.Max(1, Mathf.CeilToInt((u1 - u0) * Nu - 0.001f)), sv = Mathf.Max(1, Mathf.CeilToInt((v1 - v0) * Nv - 0.001f));
                for (int i = 0; i < su; i++)
                    for (int j = 0; j < sv; j++)
                    {
                        float a0 = Mathf.Lerp(u0, u1, i / (float)su), a1 = Mathf.Lerp(u0, u1, (i + 1) / (float)su);
                        float b0 = Mathf.Lerp(v0, v1, j / (float)sv), b1 = Mathf.Lerp(v0, v1, (j + 1) / (float)sv);
                        float d0 = su == 1 ? du0 : Mathf.Lerp(du0, du1, i / (float)su), d1 = su == 1 ? du1 : Mathf.Lerp(du0, du1, (i + 1) / (float)su);
                        int o = Corner(a0, b0, d0, 0f, c, mode);
                        Corner(a1, b0, d1, 0f, c, mode);
                        Corner(a1, b1, d1, 0f, c, mode);
                        Corner(a0, b1, d0, 0f, c, mode);
                        Tris.Add(o); Tris.Add(o + 1); Tris.Add(o + 2); Tris.Add(o); Tris.Add(o + 2); Tris.Add(o + 3);
                    }
            }

            /// <summary>A stroke from one point to another, this many metres thick across v.</summary>
            public void Stroke(float u0, float v0, float u1, float v1, float thick, Color32 c)
            {
                int o = Corner(u0, v0, 0f, -thick * 0.5f, c, 0);
                Corner(u1, v1, 0f, -thick * 0.5f, c, 0);
                Corner(u1, v1, 0f, thick * 0.5f, c, 0);
                Corner(u0, v0, 0f, thick * 0.5f, c, 0);
                Tris.Add(o); Tris.Add(o + 1); Tris.Add(o + 2); Tris.Add(o); Tris.Add(o + 2); Tris.Add(o + 3);
            }

            public void Tri(float u0, float v0, float u1, float v1, float u2, float v2, Color32 c)
            {
                int o = Corner(u0, v0, 0f, 0f, c, 0);
                Corner(u1, v1, 0f, 0f, c, 0);
                Corner(u2, v2, 0f, 0f, c, 0);
                Tris.Add(o); Tris.Add(o + 1); Tris.Add(o + 2);
            }
        }

        private static Color32 Paint(Color c, float bright, float cover)
        {
            return new Color(Mathf.Clamp01(c.r * bright), Mathf.Clamp01(c.g * bright), Mathf.Clamp01(c.b * bright), cover);
        }

        internal static TellPlan Plan(int shape, WarFamily f)
        {
            int key = shape * 4 + ((int)f & 3);
            if (_plans[key] != null) return _plans[key];
            TellPlan p = new TellPlan();
            bool ring = shape == BattleFxMath.Ring, line = shape == BattleFxMath.Line;
            p.Nu = line ? 6 : 3;
            p.Nv = ring ? 20 : line ? 1 : 6;
            Color light = Tint(f), hot = Hot(f);
            // Void is black stone first: a heavy dark bed and little light. Glass is the lightest of the four.
            float bed = f == WarFamily.Void ? 0.66f : f == WarFamily.Glass ? 0.24f : 0.46f;
            Color32 dark = new Color(light.r * 0.05f, light.g * 0.05f, light.b * 0.05f, bed);
            // The pattern is brighter than the fill and lies on top of it, so it is read in the full part as well.
            Color32 mark = Paint(Color.Lerp(light, hot, f == WarFamily.Ember ? 0.2f : f == WarFamily.Void ? 0.15f : f == WarFamily.Storm ? 0.25f : 0.5f), 1f, f == WarFamily.Glass ? 0.60f : 0.82f);
            Color32 edge = Paint(light, 1f, 0.92f);
            Color32 fill = f == WarFamily.Void ? Paint(light, 0.22f, 0.58f) : Paint(light, 0.62f, 0.38f);
            Color32 front = Paint(hot, 1f, 0.96f);
            int cols = ring ? 10 : line ? 2 : 3, rows = line ? 6 : 3;

            p.Band(0f, 1f, 0f, 1f, 0f, 0f, dark, 0);
            int under = p.Tris.Count;
            switch (f)
            {
                case WarFamily.Ember:
                    // Rows of spikes that point the way the attack travels.
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            float u = (r + 0.12f) / rows, v = (c + ((r & 1) == 0 ? 0f : 0.5f)) / cols;
                            float w = 0.62f / cols;
                            if (!ring && (v + w > 1f)) continue;
                            p.Tri(u, v + 0.08f / cols, u, v + w, u + 0.80f / rows, v + (0.08f / cols + w) * 0.5f, mark);
                        }
                    break;
                case WarFamily.Storm:
                    // Zigzag lines from the start to the end, and a broken ring of sparks half way.
                    for (int c = 0; c < cols; c++)
                    {
                        float mid = (c + 0.5f) / cols, swing = 0.30f / cols;
                        const int steps = 8;
                        for (int s = 0; s < steps; s++)
                            p.Stroke((s + 0.3f) / (steps + 0.3f), mid + ((s & 1) == 0 ? -swing : swing), (s + 1.3f) / (steps + 0.3f), mid + ((s & 1) == 0 ? swing : -swing), 0.085f, mark);
                    }
                    for (int c = 0; c < cols * 2; c++) p.Band(0.50f, 0.50f, (c + 0.2f) / (cols * 2), (c + 0.55f) / (cols * 2), -0.045f, 0.045f, mark, 0);
                    break;
                case WarFamily.Void:
                    // Heavy blocks, laid like stones of a wall, that grow smaller towards the start: things are pulled inward.
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            float u = (r + 0.30f) / rows, deep = Mathf.Lerp(0.28f, 0.52f, (r + 1f) / rows) / rows;
                            float v = (c + ((r & 1) == 0 ? 0.10f : 0.60f)) / cols, w = 0.55f / cols;
                            if (!ring && v + w > 1f) continue;
                            p.Band(u, u + deep, v, v + w, 0f, 0f, mark, 0);
                        }
                    break;
                default:
                    // Thin crossing blades: a lattice of diamonds.
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            float u0 = r / (float)rows, u1 = (r + 1f) / rows, v0 = c / (float)cols, v1 = (c + 1f) / cols;
                            p.Stroke(u0, v0, u1, v1, 0.05f, mark);
                            p.Stroke(u0, v1, u1, v0, 0.05f, mark);
                        }
                    break;
            }
            // The rim: where it will land.
            p.Band(1f, 1f, 0f, 1f, -0.085f, 0f, edge, 0);
            if (!ring)
            {
                p.Band(0f, 1f, 0f, 0f, 0f, 0f, edge, 0);
                p.Band(0f, 1f, 1f, 1f, 0f, 0f, edge, 0);
                int n = p.U.Count, side = p.Nu * 4;
                // The two side rims get their thickness in metres across v.
                for (int i = n - side * 2; i < n; i++)
                {
                    bool second = i >= n - side;
                    int corner = (i - (n - side * 2)) % 4;
                    bool outer = corner == 2 || corner == 3;
                    p.Dv[i] = second ? (outer ? 0f : -0.07f) : (outer ? 0.07f : 0f);
                }
                if (line) p.Band(0f, 0f, 0f, 1f, 0f, 0.07f, edge, 0);
            }
            // The corners of the fill and its bright front come last (they are the ones that move), but the fill is drawn
            // right after the dark bed, under the pattern and the rim; only the front lies on top of everything.
            int before = p.Tris.Count;
            p.Band(0f, 1f, 0f, 1f, 0f, 0f, fill, 1);
            List<int> moved = p.Tris.GetRange(before, p.Tris.Count - before);
            p.Tris.RemoveRange(before, p.Tris.Count - before);
            p.Tris.InsertRange(under, moved);
            p.Band(0f, 0f, 0f, 1f, -0.13f, 0f, front, 2);
            p.TriArray = p.Tris.ToArray();
            _plans[key] = p;
            return p;
        }

        internal static Mesh FlareMesh(WarFamily f)
        {
            int i = (int)f & 3;
            if (_flareMesh[i] != null) return _flareMesh[i];
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            // A hand may point any way, so the crystal grows to all sides: many thin spikes for Ember and Storm, a few
            // heavy blocks for Void, six clean blades for Glass.
            int count = f == WarFamily.Ember ? 11 : f == WarFamily.Storm ? 16 : f == WarFamily.Void ? 6 : 8;
            float thick = f == WarFamily.Ember ? 0.085f : f == WarFamily.Storm ? 0.042f : f == WarFamily.Void ? 0.23f : 0.065f;
            for (int k = 0; k < count; k++)
            {
                float y = 1f - 2f * (k + 0.5f) / count, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), turn = k * 2.39996f;
                Vector3 d = new Vector3(Mathf.Cos(turn) * r, y, Mathf.Sin(turn) * r);
                float h = f == WarFamily.Void ? 0.55f + 0.12f * (k % 2) : f == WarFamily.Glass ? 0.85f + 0.15f * (k % 2) : 0.55f + 0.15f * (k % 4);
                LookGear.Shard(p, n, t, d * -0.06f, d, thick, h, turn);
            }
            Mesh mesh = Bake(p, n, t);
            mesh.name = "Battle flare " + f;
            _flareMesh[i] = mesh;
            return mesh;
        }

        // ------------------------------------------------------------------ one pooled sign

        internal sealed class TellBody
        {
            public readonly bool IsFlare;
            public Transform Root;
            public TellMark Owner;
            public Transform Hand;
            public float A, B, Size;

            private readonly MeshRenderer _render, _halo;
            private readonly MeshFilter _filter;
            private readonly Mesh _mesh;
            private Vector3[] _verts = new Vector3[0];
            private Color32[] _cols = new Color32[0];
            private readonly float[] _grid = new float[64];
            private TellPlan _plan;
            private int _shape, _gu, _gv, _first;
            private WarFamily _family;
            private float _age, _seconds, _full, _lastBright;
            private Vector3 _from, _right, _ahead;

            public TellBody(bool flare)
            {
                IsFlare = flare;
                GameObject go = new GameObject(flare ? "Flare" : "Sign");
                go.transform.SetParent(BattleFx.Root, false);
                Root = go.transform;
                if (flare)
                {
                    _render = Part("Crystal", Root, null, null);
                    _filter = _render.GetComponent<MeshFilter>();
                    _halo = Part("Halo", Root, Square(), null);
                }
                else
                {
                    _mesh = new Mesh { name = "Battle sign" };
                    _mesh.MarkDynamic();
                    _filter = go.AddComponent<MeshFilter>();
                    _filter.sharedMesh = _mesh;
                    _render = go.AddComponent<MeshRenderer>();
                    _render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _render.receiveShadows = false;
                }
                go.SetActive(false);
            }

            public void Begin(TellMark owner, int shape, WarFamily f, float seconds)
            {
                Owner = owner;
                owner.Body = this;
                _shape = shape;
                _family = f;
                _seconds = Mathf.Max(0.02f, seconds);
                _age = 0f;
                _full = -1f;
                _lastBright = -1f;
            }

            public void End()
            {
                if (Owner != null) Owner.Body = null;
                Owner = null;
                Hand = null;
                if (Root != null) Root.gameObject.SetActive(false);
            }

            public void ShowFlare()
            {
                _filter.sharedMesh = FlareMesh(_family);
                _render.sharedMaterial = Lit(_family);
                _halo.sharedMaterial = Glow(_family);
                Root.gameObject.SetActive(true);
                Step(0f);
            }

            public void ShowSign(Vector3 from, Vector3 to)
            {
                _plan = Plan(_shape, _family);
                int n = _plan.U.Count;
                if (_verts.Length != n)
                {
                    _verts = new Vector3[n];
                    _cols = new Color32[n];
                }
                _first = n;
                for (int i = 0; i < n; i++) if (_plan.Mode[i] != 0) { _first = i; break; }
                _render.sharedMaterial = TellMat;
                Place(from, to);
                Colours(1f);
                _mesh.Clear();
                Shape(true);
                _mesh.vertices = _verts;
                _mesh.colors32 = _cols;
                _mesh.triangles = _plan.TriArray;
                float reach = (_shape == BattleFxMath.Line ? Mathf.Max(A, B) : A) + 1f;
                _mesh.bounds = new Bounds(_shape == BattleFxMath.Ring ? Vector3.zero : _ahead * (A * 0.5f), new Vector3(reach * 2f, 6f, reach * 2f));
                Root.gameObject.SetActive(true);
            }

            public void Aim(Vector3 from, Vector3 to)
            {
                if (IsFlare || _plan == null || _full >= 0f) return;
                Place(from, to);
                Shape(true);
                _mesh.vertices = _verts;
            }

            private void Place(Vector3 from, Vector3 to)
            {
                Vector3 normal;
                _from = Ground(from, out normal);
                Vector3 flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
                if (_shape == BattleFxMath.Line) A = Mathf.Max(0.3f, flat.magnitude);
                _ahead = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
                _right = new Vector3(_ahead.z, 0f, -_ahead.x);
                Root.SetPositionAndRotation(_from, Quaternion.identity);
                bool ring = _shape == BattleFxMath.Ring;
                _gu = _shape == BattleFxMath.Line ? Mathf.Clamp(Mathf.CeilToInt(A / 1.4f) + 1, 2, 8) : 4;
                _gv = ring ? 10 : _shape == BattleFxMath.Line ? 2 : 4;
                RaycastHit hit;
                for (int i = 0; i < _gu; i++)
                    for (int j = 0; j < _gv; j++)
                    {
                        float h = 0f;
                        if (i > 0 || _shape == BattleFxMath.Line)
                        {
                            float x, z;
                            BattleFxMath.Point(_shape, i / (float)(_gu - 1), ring ? j / (float)_gv : j / (float)(_gv - 1), A, B, out x, out z);
                            Vector3 at = _from + _right * x + _ahead * z;
                            if (Physics.Raycast(at + Vector3.up * 1.3f, Vector3.down, out hit, 3.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) h = hit.point.y - _from.y;
                        }
                        _grid[i * _gv + j] = h;
                    }
            }

            /// <summary>Lays the corners on the ground. With all false only the corners that follow the fill are moved.</summary>
            private void Shape(bool all)
            {
                float fill = BattleFxMath.Fill(_age, _seconds);
                bool ring = _shape == BattleFxMath.Ring;
                int n = _verts.Length;
                for (int i = all ? 0 : _first; i < n; i++)
                {
                    byte mode = _plan.Mode[i];
                    float u = _plan.U[i] + _plan.Du[i] / A, v = _plan.V[i];
                    if (mode == 1) u = Mathf.Min(u, fill);
                    else if (mode == 2) u = Mathf.Clamp01(fill + _plan.Du[i] / A);
                    else u = Mathf.Clamp01(u);
                    float dv = _plan.Dv[i];
                    if (dv != 0f) v += dv / BattleFxMath.Across(_shape, u, A, B);
                    float x, z;
                    BattleFxMath.Point(_shape, u, v, A, B, out x, out z);
                    float y = BattleFxMath.Height(_grid, _gu, _gv, ring, u, v) + Lift;
                    _verts[i] = new Vector3(_right.x * x + _ahead.x * z, y, _right.z * x + _ahead.z * z);
                }
            }

            private void Colours(float bright)
            {
                bool plain = BattleFx._tellPlain;
                for (int i = 0; i < _cols.Length; i++)
                {
                    Color32 c = _plan.Col[i];
                    // The dark bed never brightens; it only leaves with the rest at the very end.
                    bool bed = i < _first && c.r < 20 && c.g < 20 && c.b < 20;
                    float k = bed ? Mathf.Min(1f, bright) : bright;
                    if (plain || bed) c.a = (byte)Mathf.Clamp(c.a * Mathf.Min(1f, k), 0f, 255f);
                    else
                    {
                        c.r = (byte)Mathf.Clamp(c.r * k, 0f, 255f);
                        c.g = (byte)Mathf.Clamp(c.g * k, 0f, 255f);
                        c.b = (byte)Mathf.Clamp(c.b * k, 0f, 255f);
                        if (k < 1f) c.a = (byte)(c.a * k);
                    }
                    _cols[i] = c;
                }
            }

            public void Step(float dt)
            {
                if (Root == null) { End(); return; }
                _age += dt;
                float fill = BattleFxMath.Fill(_age, _seconds);
                if (fill >= 1f && _full < 0f) _full = 0f;
                else if (_full >= 0f) _full += dt;
                if (_full >= BattleFxMath.FlashSeconds) { End(); return; }
                if (IsFlare)
                {
                    if (Hand == null) { End(); return; }
                    // The crystal swells out of the hand, slowly at first and fast at the end; the halo tells how close it is.
                    float grown = _full >= 0f ? 1.25f * (1f - _full / BattleFxMath.FlashSeconds) : 0.25f + 0.75f * fill * fill;
                    Root.SetPositionAndRotation(Hand.position, Hand.rotation);
                    _render.transform.localScale = Vector3.one * (Size * grown);
                    Camera cam = Camera.main;
                    if (cam != null) _halo.transform.rotation = cam.transform.rotation;
                    _halo.transform.localScale = Vector3.one * (Size * (_full >= 0f ? 3.4f * (1f - _full / BattleFxMath.FlashSeconds) : 0.6f + 1.5f * fill));
                    return;
                }
                float bright = BattleFxMath.Bright(fill, Mathf.Max(0f, _full));
                Shape(false);
                _mesh.vertices = _verts;
                if (bright != _lastBright)
                {
                    _lastBright = bright;
                    Colours(bright);
                    _mesh.colors32 = _cols;
                }
            }
        }
    }
}
