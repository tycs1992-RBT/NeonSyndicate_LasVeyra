using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;

namespace NeonSyndicate
{
    /// <summary>
    /// Unleash: a Master pet grows into its ancient sire of crystal light, fills the field with one of twenty attacks
    /// (five sires in four hearts) and bursts at the end. Looks only: nothing here deals damage. Every piece is pooled
    /// in BigKit and ends by itself.
    /// </summary>
    public static partial class PetUnleashFx
    {
        private static readonly float[] Reach = { 18f, 16f, 14f, 24f, 12f };
        private static readonly Material[] _skin = new Material[4], _edge = new Material[4];
        private static Material _dark;
        private static readonly Vector3[] _spots = new Vector3[48];
        private static readonly float[] _times = new float[48];
        private static int _debugNext;
        private static Transform _debugBody;

        /// <summary>Destroys the pieces and the sire skins and forgets everything.</summary>
        public static void ResetStatics()
        {
            K.ResetStatics();
            BigMats.ResetStatics();
            for (int i = 0; i < _skin.Length; i++)
            {
                if (_skin[i] != null) Object.Destroy(_skin[i]);
                _skin[i] = null;
                if (_edge[i] != null) Object.Destroy(_edge[i]);
                _edge[i] = null;
            }
            if (_dark != null) Object.Destroy(_dark);
            _dark = null;
            if (_debugBody != null) Object.Destroy(_debugBody.gameObject);
            _debugBody = null;
            _debugNext = 0;
        }

        /// <summary>One frame of every big piece. Call it once per frame.</summary>
        public static void Step(float dt)
        {
            K.Step(dt);
        }

        private static Material Stone(WarFamily f) { return BigMats.Stone(f); }

        private static Material Lit(WarFamily f) { return BigMats.Lit(f); }

        private static Material Light { get { return BattleFx.LineMat; } }

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>The solid piece of a family: blade, prong, block, pane.</summary>
        private static Mesh Kind(WarFamily f)
        {
            return f == WarFamily.Ember ? S.Blade() : f == WarFamily.Storm ? S.Prong() : f == WarFamily.Void ? S.Block() : S.Pane();
        }

        // ------------------------------------------------------------------ shared big shapes

        /// <summary>A column of light that shoots up fast, stands and thins away.</summary>
        internal static void Column(WarFamily f, Vector3 at, float r, float h, float delay, float hold, float strength, bool hot)
        {
            K.Add(S.Column(), BigMats.Fire(hot), delay, K.Stay, at, at, 0.12f, hold, 0.35f, K.Thin, new Vector3(r, h, r), Quaternion.identity, K.Light(f, hot ? strength : Mathf.Min(1f, strength * 1.8f), hot));
            K.From(new Vector3(r * 0.25f, h * 0.45f, r * 0.25f));
        }

        /// <summary>Glowing cracks that run out over the floor to a radius, stay and fade.</summary>
        internal static void Cracks(WarFamily f, Vector3 at, float radius, float delay, float grow, float hold, float strength)
        {
            Quaternion turn = Quaternion.Euler(0f, K.Rnd((int)(at.x * 7f + at.z * 3f)) * 360f, 0f);
            K.Add(S.Crack(), Light, delay, K.Stay, at, at, grow, hold, 0.7f, K.Fade, new Vector3(radius, 1f, radius), turn, K.Light(f, strength, false));
            K.From(new Vector3(radius * 0.08f, 1f, radius * 0.08f));
            K.Add(S.Crack(), Light, delay, K.Stay, at, at, grow * 0.7f, hold * 0.6f, 0.5f, K.Fade, new Vector3(radius * 0.5f, 1f, radius * 0.5f), turn * Quaternion.Euler(0f, 26f, 0f), K.Light(f, strength * 0.9f, true));
            K.From(new Vector3(radius * 0.05f, 1f, radius * 0.05f));
        }

        /// <summary>A wave of teeth that runs over the floor from one radius to another.</summary>
        internal static void Wave(WarFamily f, Vector3 at, float from, float to, float delay, float seconds, bool hot)
        {
            float high = Mathf.Min(to, 12f);
            K.Add(S.Teeth(), Light, delay, K.Stay, at, at, seconds, 0f, 0.2f, K.Fade, new Vector3(to, high, to), Quaternion.identity, K.Light(f, 0.8f, hot));
            K.From(new Vector3(from, high, from));
            K.Add(S.Crest(), BigMats.Fire(false), delay, K.Stay, at, at, seconds, 0f, 0.25f, K.Fade, new Vector3(to, Mathf.Min(to, 9f), to), Quaternion.identity, K.Light(f, 0.95f, hot));
            K.From(new Vector3(from, Mathf.Min(to, 9f), from));
        }

        /// <summary>
        /// The strongest moment of an attack: the family light flashes over the ground (hot cracks and a wave of teeth
        /// to the radius), a column rises to the given height and pieces are thrown up and fall.
        /// </summary>
        internal static void Peak(WarFamily f, Vector3 at, float radius, float height, float delay)
        {
            Column(f, at, Mathf.Max(1.5f, radius * 0.16f), height, delay, 0.4f, 0.5f, false);
            Column(f, at, Mathf.Max(0.5f, radius * 0.05f), height, delay, 0.4f, 0.5f, true);
            Cracks(f, at, radius, delay, 0.25f, 1.2f, 0.85f);
            Wave(f, at, radius * 0.15f, radius, delay, 0.4f, true);
            K.At(delay, K.CueShards, f, at + Vector3.up * 0.5f, Vector3.up * 13f, 0.4f, 14);
            K.At(delay, K.CueMotes, f, at + Vector3.up, Vector3.up * 7f, 0.2f, 18);
        }

        /// <summary>A ring of crystal teeth that shoot out of the ground, leaning outward, stand and leave.</summary>
        internal static void ToothRing(Mesh mesh, Material mat, WarFamily f, Vector3 c, float radius, int count, float height, float lean, float delay, float stagger, float hold, int exit, int seed)
        {
            if (BattleFx.Calm) count = (count + 1) / 2;
            for (int k = 0; k < count; k++)
            {
                float a = (k + K.Rnd(seed + k) * 0.4f) * Mathf.PI * 2f / count;
                Vector3 d = Dir(a), p = K.G(c + d * (radius * (0.94f + 0.12f * K.Rnd(seed + k * 3))));
                Vector3 up = (Vector3.up + d * lean + Dir(a + 1.57f) * ((K.Rnd(seed + k * 5) - 0.5f) * 0.3f)).normalized;
                float h = height * (0.75f + 0.5f * K.Rnd(seed + k * 7)), t = delay + stagger * K.Rnd(seed + k * 11);
                Quaternion rot = K.Along(up) * Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                K.Add(mesh, mat, t, K.Rise, p - up * (h * 1.05f), p - up * (h * 0.06f), 0.14f, hold, exit == K.Hide ? 0.02f : 0.45f, exit, Vector3.one * h, rot, Color.white);
                if (k % 3 == 0) K.At(t + 0.05f, K.CueShards, f, p + Vector3.up * 0.2f, up * 7f, h * 0.10f, 3);
                if (exit == K.Hide) K.At(t + 0.16f + hold, K.CueShards, f, p + up * (h * 0.5f), (up + d) * 5f, h * 0.12f, 3);
            }
        }

        // ------------------------------------------------------------------ the sire

        /// <summary>
        /// The skin of the sire: dark crystal in which nearly all light runs in broad bright veins. The big lit crystal of the family
        /// alone filled a body of fifteen metres with one even glow, flat like cut paper. Lay SireEdge over it as a second material.
        /// </summary>
        public static Material SireSkin(WarFamily f)
        {
            int i = (int)f & 3;
            if (_skin[i] != null) return _skin[i];
            // The ice of the small crystals has a paint without veins, which turned the first prism plain white: it borrows this one.
            Material from = BigMats.Lit(f == WarFamily.Glass ? WarFamily.Storm : f);
            if (from == null) from = BattleFx.Stone(f);
            if (from == null) return null;
            Material m = new Material(from) { name = "Sire skin " + f };
            switch (f)
            {
                case WarFamily.Ember: Skin(m, new Color(0.42f, 0.09f, 0.02f), new Color(0.05f, 0.008f, 0f), new Color(0.207f, 0.050f, 0.005f), new Color(0.97f, 0.405f, 0.068f), new Color(0.5f, 0.10f, 0.01f)); break;
                case WarFamily.Storm: Skin(m, new Color(0.02f, 0.30f, 0.36f), new Color(0f, 0.035f, 0.06f), new Color(0.014f, 0.153f, 0.140f), new Color(0.27f, 0.756f, 0.702f), new Color(0.02f, 0.40f, 0.45f)); break;
                case WarFamily.Void: Skin(m, new Color(0.18f, 0.04f, 0.40f), new Color(0.018f, 0f, 0.05f), new Color(0.095f, 0.020f, 0.207f), new Color(0.594f, 0.216f, 0.918f), new Color(0.28f, 0.06f, 0.62f)); break;
                default: Skin(m, new Color(0.10f, 0.27f, 0.58f), new Color(0.008f, 0.03f, 0.12f), new Color(0.068f, 0.113f, 0.158f), new Color(0.54f, 0.675f, 0.81f), new Color(0.10f, 0.22f, 0.42f)); break;
            }
            _skin[i] = m;
            return m;
        }

        private static void Skin(Material m, Color body, Color deep, Color heart, Color veins, Color glow)
        {
            Paint(m, "_BaseColor", body);
            Paint(m, "_DeepColor", deep);
            Paint(m, "_HeartColor", heart);
            Paint(m, "_HotColor", veins);
            Paint(m, "_EmissionColor", glow);
            if (m.HasProperty("_Heart")) m.SetVector("_Heart", new Vector4(0f, 0.5f, 9f, 1f));
            Number(m, "_Scale", 5f);
            Number(m, "_Deep", 1.4f);
            Number(m, "_NightGlow", 0.3f);
            Number(m, "_NightDark", 0.5f);
            Number(m, "_EyeOwn", 1f);
        }

        private static void Paint(Material m, string id, Color c) { if (m.HasProperty(id)) m.SetColor(id, new Color(c.r, c.g, c.b, 1f)); }

        private static void Number(Material m, string id, float x) { if (m.HasProperty(id)) m.SetFloat(id, x); }

        /// <summary>The bright edge over the body of the sire, in the light of the family (the paint of the ghost a Slip leaves behind). Null without its shader.</summary>
        public static Material SireEdge(WarFamily f)
        {
            int i = (int)f & 3;
            if (_edge[i] == null) _edge[i] = Edge("Sire edge " + f, BattleFx.Tint(f) * 0.72f, 0f, 3.6f);
            return _edge[i];
        }

        /// <summary>A ball of darkness with a violet rim, for the fall of the wyvern's sire.</summary>
        private static Material Dark
        {
            get
            {
                if (_dark == null) _dark = Edge("Dark ball", BattleFx.Tint(WarFamily.Void), 1f, 2.2f);
                return _dark;
            }
        }

        internal static Material Edge(string name, Color light, float inside, float sharp)
        {
            Shader s = null;
            try { s = Resources.Load<Shader>("Look/Shaders/LookGhost"); } catch (System.Exception) { s = null; }
            if (s == null || !s.isSupported) return null;
            Material m = new Material(s) { name = name };
            m.SetColor("_Tint", new Color(light.r * 1.25f, light.g * 1.25f, light.b * 1.25f, 1f));
            m.SetFloat("_Fade", 1f);
            m.SetFloat("_Inside", inside);
            m.SetFloat("_Rim", sharp);
            return m;
        }

        /// <summary>
        /// The growing: a column of light r 2 m and 15 m high, cracks that run out 15 m, and a shell of crystal in three
        /// rows that rises round the body and is thrown off when the sire stands (at seconds).
        /// </summary>
        public static void Grow(Transform body, int pet, WarFamily f, float fromHeight, float toHeight, float seconds)
        {
            if (body == null || BattleFx.Root == null) return;
            try
            {
                K.Owner = 2;
                Vector3 at = K.G(body.position);
                float s = Mathf.Max(0.4f, seconds), h = Mathf.Max(2f, toHeight);
                Column(f, at, 2f, 15f, 0f, s - 0.3f, 0.5f, false);
                Column(f, at, 0.6f, 15f, 0f, s - 0.3f, 0.45f, true);
                Cracks(f, at, 15f, 0f, s, 1.5f, 0.75f);
                Wave(f, at, 1f, 15f, 0.05f, s * 0.8f, false);
                K.At(0f, K.CueGlint, f, at + Vector3.up * 3f, Vector3.zero, 20f, 7);
                K.At(0f, K.CueShards, f, at + Vector3.up * 0.3f, Vector3.up * 9f, 0.24f, 12);
                int per = BattleFx.Calm ? 4 : 8;
                for (int row = 0; row < 3; row++)
                    for (int k = 0; k < per; k++)
                    {
                        float a = (k + 0.5f * row) * Mathf.PI * 2f / per, t = s * (0.08f + 0.24f * row) + 0.05f * K.Rnd(row * 9 + k);
                        Vector3 d = Dir(a), p = K.G(at + d * (h * (0.26f + 0.09f * row)));
                        Vector3 up = (Vector3.up + d * 0.28f).normalized;
                        float high = h * (0.28f + 0.2f * row) * (0.85f + 0.3f * K.Rnd(row * 17 + k));
                        K.Add(row == 1 ? S.Tooth() : Kind(f), row == 1 ? Lit(f) : Stone(f), t, K.Rise, p - up * high, p - up * (high * 0.05f), 0.16f, Mathf.Max(0f, s - t - 0.16f), 1.3f, K.Scatter, Vector3.one * high, K.Along(up) * Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f), Color.white);
                        K.Via(d * (6f + 5f * K.Rnd(k + row)) + Vector3.up * (4f + 3f * K.Rnd(k * 3 + row)));
                        K.Spin(Vector3.right, 220f);
                    }
                for (float t = 0.1f; t < s; t += 0.12f)
                    K.At(t, K.CueMotes, f, at + Dir(t * 23f) * 1.8f + Vector3.up * (h * K.Rnd((int)(t * 100f))), Vector3.up * 6f, 0.14f, 5);
                K.At(s, K.CueShards, f, at + Vector3.up * (h * 0.5f), Vector3.up * 8f, h * 0.035f, 16);
                K.At(s, K.CueRing, f, at + Vector3.up * (h * 0.5f), Vector3.up, h * 0.9f, 1);
            }
            catch (System.Exception e) { Log.Warn("Unleash grow failed: " + e.Message); }
        }

        /// <summary>
        /// The roar of the sire (design second 1.5): two waves of teeth run out to reach (20 m), the air ring of the
        /// family opens at its chest, stones jump off the floor. Not in the first list of functions: an extra for the builder.
        /// </summary>
        public static void Roar(Vector3 chest, WarFamily f, float reach)
        {
            if (BattleFx.Root == null) return;
            K.Owner = 2;
            if (!(reach > 0f)) reach = 20f;
            Vector3 at = K.G(chest);
            Wave(f, at, 2f, reach, 0f, 0.7f, false);
            Wave(f, at, 1f, reach * 0.7f, 0.18f, 0.6f, true);
            K.At(0f, K.CueRing, f, chest, Vector3.up, reach * 0.35f, 1);
            K.At(0.12f, K.CueRing, f, chest, Vector3.up, reach * 0.6f, 0);
            for (int k = 0; k < 10; k++)
                K.At(0.06f * k, K.CueShards, f, at + Dir(k * 2.4f) * (reach * 0.08f * (k + 1)), Vector3.up * 6f, 0.2f, 3);
            K.At(0f, K.CueMotes, f, chest, Vector3.up * 5f, 0.16f, 18);
        }

        /// <summary>
        /// The end: a small bright core, then the body is thrown apart into great shards that rain out to 15 m, a wave of
        /// teeth runs out 15 m and the floor cracks. The shards land between 0.8 and 1.6 s (never later than seconds).
        /// </summary>
        public static void End(Vector3 chest, WarFamily f, float height, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = 2;
                float h = Mathf.Max(2f, height), s = Mathf.Max(0.6f, seconds);
                Vector3 at = K.G(chest);
                K.Add(S.Ball(), Light, 0f, K.Stay, chest, chest, 0.1f, 0f, 0.22f, K.Swell, Vector3.one * (h * 0.28f), Quaternion.identity, K.Light(f, 0.7f, true));
                K.From(Vector3.one * (h * 0.08f));
                Column(f, at, 1.2f, h * 1.6f, 0f, 0.15f, 0.5f, false);
                Wave(f, at, 1f, 15f, 0.03f, 0.6f, true);
                Cracks(f, at, 8f, 0f, 0.3f, 1.2f, 0.7f);
                K.At(0f, K.CueGlint, f, chest, Vector3.zero, 22f, 8);
                K.At(0f, K.CueRing, f, chest, Vector3.up, 15f, 1);
                K.At(0f, K.CueShards, f, chest, Vector3.up * 10f, h * 0.05f, 24);
                K.At(0f, K.CueMotes, f, chest, Vector3.up * 5f, 0.18f, 30);
                int n = BattleFx.Calm ? 18 : 36;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.39996f, speed = 4f + 7f * K.Rnd(i * 3 + 1), vy = 3f + 6f * K.Rnd(i * 5 + 2);
                    Vector3 d = Dir(a), pos = chest + d * (h * 0.25f * K.Rnd(i + 9)) + Vector3.up * (h * 0.45f * (K.Rnd(i * 7) * 2f - 1f));
                    float drop = Mathf.Max(0.5f, pos.y - at.y), fall = Mathf.Min(s, (vy + Mathf.Sqrt(vy * vy + 28f * drop)) / 14f);
                    float size = h * (0.10f + 0.20f * K.Rnd(i * 11 + 4));
                    Quaternion rot = Quaternion.Euler(K.Rnd(i) * 360f, K.Rnd(i + 50) * 360f, K.Rnd(i + 90) * 360f);
                    K.Add((i & 1) == 0 ? Kind(f) : S.Tooth(), i % 3 == 0 ? Lit(f) : Stone(f), 0.04f * K.Rnd(i + 3), K.Stay, pos, pos, 0.01f, 0f, fall + 0.25f, K.Scatter, Vector3.one * size, rot, Color.white);
                    K.Via(d * speed + Vector3.up * vy);
                    K.Spin(new Vector3(K.Rnd(i + 20) - 0.5f, K.Rnd(i + 30) - 0.5f, 1f), 260f);
                    if ((i & 1) == 0) K.At(fall, K.CueShards, f, at + d * (speed * fall), Vector3.up * 4f, size * 0.35f, 2);
                }
            }
            catch (System.Exception e) { Log.Warn("Unleash end failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ pictures without a fight

        /// <summary>
        /// One Unleash attack 12 m ahead of the player. pet 0 to 4 and family 0 to 3; -1 for either takes the next of the
        /// twenty with each call. Extras for pictures: pet 5 the growing (then the roar), pet 6 the end, pet 7 the roar.
        /// </summary>
        public static void DebugShow(int pet, int family)
        {
            Vector3 at = Vector3.zero, fwd = Vector3.forward;
            if (Game.Player != null) { at = Game.Player.transform.position; fwd = Game.Player.transform.forward; }
            else if (Camera.main != null) { at = Camera.main.transform.position; fwd = Camera.main.transform.forward; }
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            int step = _debugNext++;
            if (family < 0) family = step % 4;
            WarFamily f = (WarFamily)(family & 3);
            Vector3 spot = K.G(at + fwd * 12f);
            if (pet == 5)
            {
                if (BattleFx.Root == null) return;
                if (_debugBody == null)
                {
                    GameObject go = new GameObject("Unleash debug body");
                    go.transform.SetParent(BattleFx.Root, false);
                    _debugBody = go.transform;
                }
                _debugBody.position = spot;
                Grow(_debugBody, 0, f, 3f, 9f, 1.5f);
                K.Owner = 2;
                K.Call(1.5f, () => Roar(spot + Vector3.up * 5f, f, 20f));
                return;
            }
            if (pet == 6) { End(spot + Vector3.up * 5f, f, 9f, 1.6f); return; }
            if (pet == 7) { Roar(spot + Vector3.up * 5f, f, 20f); return; }
            if (pet < 0) pet = (step / 4) % 5;
            // The howl is a cone from the sire's mouth: it starts at the player's side of the spot.
            Attack(pet, f, pet == 3 ? K.G(at + fwd * 4f) : spot, fwd, 0f, 1.2f);
        }
    }
}
