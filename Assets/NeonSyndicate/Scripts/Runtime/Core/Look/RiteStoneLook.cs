using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a rite stone remembers: its family, its three renderers, its own meshes and the points arcs run between.</summary>
    public sealed class RiteStoneBody : MonoBehaviour
    {
        internal WarFamily Family;
        internal MeshRenderer Rock, Crystal, Glow;
        internal Mesh[] Meshes;
        internal Transform Top;
        internal Transform[] Ring;
        internal float Share, Clock;
        internal int Next;

        private void OnDestroy()
        {
            if (Meshes == null) return;
            for (int i = 0; i < Meshes.Length; i++) if (Meshes[i] != null) Destroy(Meshes[i]);
            Meshes = null;
        }
    }

    /// <summary>
    /// A rite stone of the Veyari, the old people who grew crystal: a dark standing stone 4 m high and 1.6 m wide at the foot with a spiral band of
    /// runes, a seam of the family's crystal on its front and back, a crown of grown crystal, a hand hollow at 1.3 m on
    /// its front (local +z), a floor plate r 3 m with a paw inside a hand carved before the stone, six low stones at
    /// r 5 m and three broken pillars. Three draw calls: rock, crystal, light. No collider.
    /// </summary>
    public static class RiteStoneLook
    {
        private static readonly List<RiteStoneBody> _all = new List<RiteStoneBody>();
        private static Material _light;
        private static MaterialPropertyBlock _block;
        private static GameObject _row;
        private static float _time;
        private static readonly Vector3 Up = Vector3.up;

        /// <summary>Destroys the debug row and forgets every stone (the stones themselves belong to the world).</summary>
        public static void ResetStatics()
        {
            if (_row != null) Object.Destroy(_row);
            _row = null;
            _all.Clear();
            BigMats.ResetStatics();
            _light = null;
            _block = null;
            _time = 0f;
        }

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        private static float R(int i) { return BigKit.Rnd(i); }

        private static float Girth(float y) { return Mathf.Lerp(0.8f, 0.48f, Mathf.Clamp01(y / 4f)); }

        // ------------------------------------------------------------------ building

        /// <summary>One stone with everything round it, under parent, facing along its local +z. The pet's place is local (0, 0, 3).</summary>
        public static GameObject Build(Transform parent, WarFamily f, int seed)
        {
            GameObject go = new GameObject("Rite stone " + f);
            if (parent != null) go.transform.SetParent(parent, false);
            RiteStoneBody body = go.AddComponent<RiteStoneBody>();
            body.Family = f;
            try
            {
                float lift = f == WarFamily.Void ? 0.3f : 0f;
                Mesh rock = RockMesh(f, seed, lift), crystal = CrystalMesh(f, seed, lift), glow = GlowMesh(f, seed, lift);
                body.Meshes = new Mesh[] { rock, crystal, glow };
                Material stone = BigMats.Stone(f);
                body.Rock = BattleFx.Part("Rock", go.transform, rock, Mats.Rock);
                body.Rock.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                body.Rock.receiveShadows = true;
                body.Crystal = BattleFx.Part("Crystal", go.transform, crystal, stone);
                if (_light == null) _light = BattleFx.LightMat("Rite stone light", Color.white, null);
                body.Glow = BattleFx.Part("Runes", go.transform, glow, _light);
                if (_block == null) _block = new MaterialPropertyBlock();
                Color dark = new Color(0.34f, 0.34f, 0.38f, 1f);
                body.Rock.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", dark);
                _block.SetColor("_Color", dark);
                body.Rock.SetPropertyBlock(_block);
                body.Top = new GameObject("Top").transform;
                body.Top.SetParent(go.transform, false);
                body.Top.localPosition = Up * (5.6f + lift);
                body.Ring = new Transform[6];
                for (int k = 0; k < 6; k++)
                {
                    body.Ring[k] = new GameObject("Ring stone " + k).transform;
                    body.Ring[k].SetParent(go.transform, false);
                    body.Ring[k].localPosition = Dir(k * 1.0472f) * 5f + Up * 0.8f;
                }
                _all.Add(body);
                Wake(go, 0f);
            }
            catch (System.Exception e) { Log.Warn("Rite stone could not be built: " + e.Message); }
            return go;
        }

        private static void Tri(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 m = Vector3.Cross(b - a, c - a).normalized;
            bool turned = Vector3.Dot(m, (a + b + c) / 3f - inside) < 0f;
            int o = p.Count;
            p.Add(a); p.Add(turned ? c : b); p.Add(turned ? b : c);
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        /// <summary>A rough standing block: uneven sides, getting thinner, with a slanted broken top.</summary>
        private static void Prism(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 foot, float h, float r0, float r1, int sides, int rings, int seed, float slant)
        {
            Vector3 axis = foot + Up * (h * 0.5f);
            Vector3[] lo = new Vector3[sides], hi = new Vector3[sides];
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings, rad = Mathf.Lerp(r0, r1, v);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + 0.3f * R(seed + r * 13 + s)) * Mathf.PI * 2f / sides, rr = rad * (0.88f + 0.24f * R(seed + r * 7 + s * 3));
                    hi[s] = foot + Dir(a) * rr + Up * (v * h + (r == rings ? slant * Mathf.Cos(a) * rad : 0f));
                }
                if (r > 0)
                    for (int s = 0; s < sides; s++)
                    {
                        int s1 = (s + 1) % sides;
                        Tri(p, n, t, lo[s], lo[s1], hi[s], axis);
                        Tri(p, n, t, lo[s1], hi[s1], hi[s], axis);
                    }
                for (int s = 0; s < sides; s++) lo[s] = hi[s];
            }
            Vector3 cap = foot + Up * (h + 0.08f * r1);
            for (int s = 0; s < sides; s++) Tri(p, n, t, lo[s], lo[(s + 1) % sides], cap, axis);
        }

        private static Mesh RockMesh(WarFamily f, int seed, float lift)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            Prism(p, n, t, Up * lift, 4f - lift, 0.8f, 0.48f, 7, 6, seed, 0.25f);
            if (lift > 0f) Prism(p, n, t, Vector3.zero, 0.2f, 0.88f, 0.66f, 7, 1, seed + 5, 0.3f);
            // The frame of the hand hollow on the front.
            for (int k = 0; k < 6; k++) Prism(p, n, t, new Vector3(Mathf.Cos(k * 1.047f) * 0.19f, 1.3f + lift + Mathf.Sin(k * 1.047f) * 0.19f - 0.04f, Girth(1.3f) * 0.93f), 0.08f, 0.06f, 0.04f, 4, 1, seed + 20 + k, 0f);
            // The floor plate: twelve slabs of slightly different height.
            Vector3 under = Up * -1f;
            for (int k = 0; k < 12; k++)
            {
                float a0 = k * 0.5236f, a1 = (k + 1) * 0.5236f, top = 0.05f + 0.04f * R(seed + 40 + k), rim = 3f * (0.96f + 0.06f * R(seed + 60 + k));
                Vector3 c = Up * top, v0 = Dir(a0 + 0.012f) * rim + Up * top, v1 = Dir(a1 - 0.012f) * rim + Up * top;
                Tri(p, n, t, c, v0, v1, under);
                Tri(p, n, t, v0, v1, v0 - Up * (top + 0.1f), Vector3.zero);
                Tri(p, n, t, v1, v1 - Up * (top + 0.1f), v0 - Up * (top + 0.1f), Vector3.zero);
            }
            // The front stays free: the pet that grows stands there.
            for (int k = 0; k < 6; k++) Prism(p, n, t, Dir(k * 1.0472f) * 5f - Up * 0.05f, 0.6f * (0.85f + 0.35f * R(seed + 80 + k)), 0.40f, 0.24f, 5, 2, seed + 90 + k * 7, 0.3f);
            float[] where = { 0.30f, 3.49f, 5.41f };
            for (int k = 0; k < 3; k++) Prism(p, n, t, Dir(where[k]) * 6.6f - Up * 0.05f, 1.5f + R(seed + 120 + k), 0.36f, 0.31f, 6, 3, seed + 130 + k * 11, 0.7f);
            if (f == WarFamily.Void)
                for (int k = 0; k < 8; k++)
                    Prism(p, n, t, Dir(k * 0.83f + 0.4f) * (1f + 1.2f * R(seed + 150 + k)) + Up * (0.4f + 2.1f * R(seed + 160 + k)), 0.16f, 0.07f + 0.08f * R(seed + 170 + k), 0.04f, 5, 1, seed + 180 + k, 0.2f);
            return BattleFx.Bake(p, n, t);
        }

        private static void PaneAt(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 at, Quaternion turn, float wide, float high, float seed)
        {
            int from = p.Count;
            LookGear.Shard(p, n, t, Vector3.zero, Up, wide, high, seed);
            for (int i = from; i < p.Count; i++)
            {
                p[i] = at + turn * new Vector3(p[i].x, p[i].y, p[i].z * 0.12f);
                n[i] = turn * new Vector3(n[i].x, n[i].y, n[i].z * 8f).normalized;
            }
        }

        private static Mesh CrystalMesh(WarFamily f, int seed, float lift)
        {
            List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            List<int> t = new List<int>();
            // The seam, front and back, foot to top.
            for (float y = 0.3f; y < 3.85f; y += 0.21f)
                for (int s = -1; s <= 1; s += 2)
                {
                    int id = seed + (int)(y * 40f) + s;
                    LookGear.Shard(p, n, t, new Vector3((R(id) - 0.5f) * 0.06f, y + lift, s * Girth(y) * 0.9f), new Vector3((R(id + 3) - 0.5f) * 0.5f, 0.6f, s).normalized, 0.05f, 0.18f + 0.1f * R(id + 1), y);
                }
            // The crown: two metres of grown crystal, so the colour of the family is seen from far.
            Vector3 head = Up * (3.9f + lift);
            LookGear.Shard(p, n, t, head - Up * 0.1f, Up, 0.32f, 2.1f, 0.3f);
            for (int k = 0; k < 6; k++) LookGear.Shard(p, n, t, head + Dir(k * 1.047f) * 0.26f, (Dir(k * 1.047f) * 0.55f + Up).normalized, 0.16f, 0.9f + 0.6f * R(seed + 200 + k), k);
            for (int k = 0; k < 6; k++) LookGear.Shard(p, n, t, Dir(k * 1.0472f) * 5f + Up * 0.45f, (Dir(k * 2.1f) * 0.25f + Up).normalized, 0.05f, 0.34f, k);
            switch (f)
            {
                case WarFamily.Ember:
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 at = Dir(k * 1.257f + 0.9f) * (0.85f + 0.5f * R(seed + 210 + k)) + Up * 0.05f;
                        for (int j = 0; j < 3; j++) LookGear.Shard(p, n, t, at + Dir(j * 2.1f) * 0.08f, (Dir(j * 2.1f + k) * 0.5f + Up).normalized, 0.09f, 0.45f + 0.45f * R(seed + 220 + k * 3 + j), j);
                    }
                    break;
                case WarFamily.Storm:
                    for (int k = 0; k < 9; k++)
                    {
                        float y = 0.9f + 0.3f * k, a = k * 2.4f + 1f;
                        LookGear.Shard(p, n, t, Dir(a) * (Girth(y) * 0.8f) + Up * y, (Dir(a) + Up * 0.55f).normalized, 0.045f, 0.6f + 0.3f * R(seed + 230 + k), k);
                    }
                    break;
                case WarFamily.Void:
                    Vector3 hollow = new Vector3(0f, 1.3f + lift, Girth(1.3f) * 0.97f);
                    LookGear.Shard(p, n, t, hollow - Vector3.forward * 0.04f, Vector3.forward, 0.13f, 0.10f, 0.3f);
                    for (int k = 0; k < 5; k++) LookGear.Shard(p, n, t, Dir(k * 1.3f) * (0.9f + 0.2f * k) + Up * (0.6f + 0.45f * k), (Dir(k * 2f) * 0.3f + Up).normalized, 0.05f, 0.22f, k);
                    break;
                default:
                    for (int k = 0; k < 12; k++)
                    {
                        float y = 0.02f + 0.2f * k, a = 2.2f + 0.16f * k + 0.5f * R(seed + 240 + k);
                        Vector3 d = Dir(a);
                        PaneAt(p, n, t, d * (Girth(y) * 0.86f) + Up * y, Quaternion.LookRotation(d, Up) * Quaternion.Euler(18f * (R(seed + 250 + k) - 0.3f), 0f, 30f * (R(seed + 260 + k) - 0.5f)), 0.24f + 0.12f * R(seed + 270 + k), 0.8f + 0.6f * R(seed + 280 + k), k);
                    }
                    break;
            }
            return BattleFx.Bake(p, n, t);
        }

        private static void Stroke(List<Vector3> p, List<Color> c, List<int> t, Vector3 a, Vector3 b, Vector3 normal, float width, float alpha)
        {
            Vector3 side = Vector3.Cross(b - a, normal).normalized * (width * 0.5f);
            int o = p.Count;
            p.Add(a - side); p.Add(a + side); p.Add(b - side); p.Add(b + side);
            for (int i = 0; i < 4; i++) c.Add(new Color(1f, 1f, 1f, alpha));
            t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o + 1); t.Add(o + 2); t.Add(o + 3);
        }

        private static Mesh GlowMesh(WarFamily f, int seed, float lift)
        {
            List<Vector3> p = new List<Vector3>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            // The spiral band of runes: three strokes each, between two thin lines.
            Vector3 lastLo = Vector3.zero, lastHi = Vector3.zero;
            for (int i = 0; i < 30; i++)
            {
                float a = i * 0.62f + 2.4f, y = 0.45f + i * 0.108f + lift;
                Vector3 d = Dir(a), tan = Dir(a + 1.5708f), mid = d * (Girth(y - lift) * 1.07f + 0.02f) + Up * y;
                for (int s = 0; s < 3; s++)
                {
                    int id = seed + i * 5 + s;
                    Vector3 from = mid + tan * ((R(id) - 0.5f) * 0.19f) + Up * ((R(id + 1) - 0.5f) * 0.17f);
                    Vector3 to = mid + tan * ((R(id + 2) - 0.5f) * 0.19f) + Up * ((R(id + 3) - 0.5f) * 0.17f);
                    if ((to - from).sqrMagnitude < 0.003f) to = from + Up * 0.1f;
                    Stroke(p, c, t, from, to, d, 0.035f, 1f);
                }
                Vector3 lo = mid - Up * 0.11f, hi = mid + Up * 0.11f;
                if (i > 0) { Stroke(p, c, t, lastLo, lo, d, 0.02f, 0.7f); Stroke(p, c, t, lastHi, hi, d, 0.02f, 0.7f); }
                lastLo = lo;
                lastHi = hi;
            }
            // The hand in the hollow.
            Vector3 hand = new Vector3(0f, 1.3f + lift, Girth(1.3f) * 0.97f + 0.03f), fw = Vector3.forward;
            for (int k = 0; k < 5; k++)
            {
                float a = 0.5f + k * 0.535f;
                Vector3 root = hand + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.07f;
                Stroke(p, c, t, root, root + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.08f, fw, 0.018f, 1f);
                Stroke(p, c, t, hand + new Vector3(Mathf.Cos(a - 0.3f), Mathf.Sin(a - 0.3f), 0f) * 0.06f, hand + new Vector3(Mathf.Cos(a + 0.3f), Mathf.Sin(a + 0.3f), 0f) * 0.06f, fw, 0.014f, 0.8f);
            }
            // A paw inside a hand, carved into the plate before the stone.
            Vector3 carve = new Vector3(0f, 0.11f, 1.75f);
            for (int k = 0; k < 9; k++)
            {
                float a0 = 3.3f + k * 0.35f, a1 = a0 + 0.35f;
                Stroke(p, c, t, carve + Dir(a0) * 0.75f, carve + Dir(a1) * 0.75f, Up, 0.05f, 0.9f);
            }
            for (int k = 0; k < 5; k++)
            {
                float a = 0.45f + k * 0.56f;
                Stroke(p, c, t, carve + Dir(a) * 0.78f, carve + Dir(a) * (k == 0 || k == 4 ? 1.1f : 1.3f), Up, 0.06f, 0.9f);
            }
            Vector3 pad = carve - Vector3.forward * 0.12f;
            Stroke(p, c, t, pad + Dir(3.67f) * 0.26f, pad + Dir(5.76f) * 0.26f, Up, 0.05f, 1f);
            Stroke(p, c, t, pad + Dir(5.76f) * 0.26f, pad + Dir(1.571f) * 0.2f, Up, 0.05f, 1f);
            Stroke(p, c, t, pad + Dir(1.571f) * 0.2f, pad + Dir(3.67f) * 0.26f, Up, 0.05f, 1f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 toe = pad + Dir(0.72f + k * 0.57f) * 0.42f;
                Stroke(p, c, t, toe - Dir(0.72f + k * 0.57f) * 0.07f, toe + Dir(0.72f + k * 0.57f) * 0.07f, Up, 0.1f, 1f);
            }
            // Teeth on the rim of the plate (never a plain circle).
            for (int k = 0; k < 24; k++)
            {
                float a = k * 0.2618f + 0.13f;
                Stroke(p, c, t, Dir(a) * 2.55f + Up * 0.11f, Dir(a) * ((k & 1) == 0 ? 2.9f : 2.75f) + Up * 0.11f, Up, 0.05f, 0.7f);
            }
            if (f == WarFamily.Ember)
                for (int k = 0; k < 7; k++)
                {
                    float a = k * 0.9f + 0.2f;
                    Vector3 last = Dir(a) * 0.7f + Up * 0.12f;
                    for (int s = 1; s <= 4; s++)
                    {
                        Vector3 next = Dir(a + (R(seed + 300 + k * 4 + s) - 0.5f) * 0.5f) * (0.7f + 0.5f * s) + Up * 0.12f;
                        Stroke(p, c, t, last, next, Up, 0.06f - 0.012f * s, 1f - 0.18f * s);
                        last = next;
                    }
                }
            else if (f == WarFamily.Glass)
                for (int k = 0; k < 36; k++)
                {
                    float a = k * 0.1745f;
                    Stroke(p, c, t, Dir(a) * 3.3f + Up * 0.03f, Dir(a + 0.06f) * (3.5f + 0.35f * R(seed + 320 + k)) + Up * 0.03f, Up, 0.04f, 0.7f);
                    if ((k & 1) == 0) Stroke(p, c, t, Dir(a) * 3.3f + Up * 0.03f, Dir(a + 0.1745f) * 3.32f + Up * 0.03f, Up, 0.02f, 0.5f);
                }
            else if (f == WarFamily.Void)
                for (int k = 0; k < 8; k++)
                    Stroke(p, c, t, Dir(k * 0.785f) * 0.5f + Up * 0.25f, Dir(k * 0.785f + 0.5f) * 0.5f + Up * 0.25f, Up, 0.03f, 0.9f);
            Mesh m = new Mesh();
            m.SetVertices(p);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ waking

        /// <summary>
        /// The light of the runes, the carving and the seam: share 0 asleep (a faint trace), 0.3 when a pet is ready,
        /// 1 in the rite. From 0.25 on the seam and the crown turn from plain to lit crystal.
        /// </summary>
        public static void Wake(GameObject stone, float share)
        {
            if (stone == null) return;
            RiteStoneBody body = stone.GetComponent<RiteStoneBody>();
            if (body == null) return;
            body.Share = Mathf.Clamp01(share);
            Apply(body, 1f);
        }

        private static void Apply(RiteStoneBody body, float pulse)
        {
            if (body.Glow != null)
            {
                if (_block == null) _block = new MaterialPropertyBlock();
                Color tint = BattleFx.Tint(body.Family);
                float k = (0.08f + 2.1f * body.Share) * pulse;
                Color c = new Color(tint.r * k, tint.g * k, tint.b * k, 1f);
                body.Glow.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                _block.SetColor("_TintColor", c);
                body.Glow.SetPropertyBlock(_block);
            }
            if (body.Crystal != null)
            {
                Material want = body.Share >= 0.25f ? BigMats.Lit(body.Family) : BigMats.Stone(body.Family);
                if (want != null && body.Crystal.sharedMaterial != want) body.Crystal.sharedMaterial = want;
            }
        }

        /// <summary>A beam of light from the crown of a stone, 30 m high, that stands for seconds and fades (design second 6.4 of the rite). An extra.</summary>
        public static void Beam(GameObject stone, float seconds)
        {
            if (stone == null || BattleFx.Root == null) return;
            RiteStoneBody body = stone.GetComponent<RiteStoneBody>();
            if (body == null || body.Top == null) return;
            BigKit.Owner = 1;
            PetUnleashFx.Column(body.Family, body.Top.position, 0.5f, 30f, 0f, Mathf.Max(0.2f, seconds), 0.55f, false);
            PetUnleashFx.Column(body.Family, body.Top.position, 0.16f, 30f, 0f, Mathf.Max(0.2f, seconds), 0.5f, true);
        }

        /// <summary>One frame: woken stones breathe, a Storm stone throws a small arc from its crown to a ring stone every 4 s.</summary>
        public static void Step(float dt)
        {
            _time += dt;
            Vector3 eye = Game.Player != null ? Game.Player.transform.position : Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                RiteStoneBody body = _all[i];
                if (body == null) { _all.RemoveAt(i); continue; }
                if ((body.transform.position - eye).sqrMagnitude > 80f * 80f) continue;
                if (body.Crystal != null && body.Crystal.sharedMaterial == null) Apply(body, 1f);
                if (body.Share > 0.01f && !BattleFx.Calm) Apply(body, 1f + 0.15f * Mathf.Sin(_time * 2.5f + i));
                if (body.Family != WarFamily.Storm || body.Ring == null) continue;
                body.Clock += dt;
                if (body.Clock < 4f) continue;
                body.Clock = 0f;
                body.Next = (body.Next + 1) % body.Ring.Length;
                if (body.Top != null && body.Ring[body.Next] != null) LookPetArcs.Between(body.Top, body.Ring[body.Next], 0.4f, 1f);
            }
        }

        /// <summary>The four stones in a row 9 m ahead of the player, 14 m apart: Ember asleep, Storm ready (0.3), Void and Glass in the rite (1). A second call takes them away.</summary>
        public static void DebugRow()
        {
            if (_row != null) { Object.Destroy(_row); _row = null; return; }
            Vector3 at = Vector3.zero, fwd = Vector3.forward;
            if (Game.Player != null) { at = Game.Player.transform.position; fwd = Game.Player.transform.forward; }
            else if (Camera.main != null) { at = Camera.main.transform.position; fwd = Camera.main.transform.forward; }
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Up, fwd);
            _row = new GameObject("Rite stones debug row");
            float[] share = { 0f, 0.3f, 1f, 1f };
            for (int k = 0; k < 4; k++)
            {
                GameObject stone = Build(_row.transform, (WarFamily)k, 100 + k * 37);
                Vector3 n;
                stone.transform.position = BattleFx.Ground(at + fwd * 9f + right * ((k - 1.5f) * 14f), out n);
                stone.transform.rotation = Quaternion.LookRotation(-fwd, Up);
                Wake(stone, share[k]);
            }
        }
    }
}
