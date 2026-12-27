using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;

namespace NeonSyndicate
{
    /// <summary>
    /// The looks of the rival, Ilven Sarrow, the Pale Heir: the white cocoon with red seams in which he and his beast become
    /// one, his great attack (a pale wolf that bites down along a lane) and his colours on a body. White crystal with a red
    /// core, never a colour of the four hearts. Looks only; pooled in BigKit (owner 4); everything ends by itself.
    /// </summary>
    public static class RivalFx
    {
        private const int Mine = 4, Bodies = 8;
        private static readonly int HeartId = Shader.PropertyToID("_LookHeart"), StainId = Shader.PropertyToID("_LookStain"), GlowId = Shader.PropertyToID("_Glow");
        private static readonly Color Bone = new Color(0.86f, 0.83f, 0.76f, 1f), Seam = new Color(1f, 0.07f, 0.04f, 1f);
        private static readonly Renderer[] _bodies = new Renderer[Bodies];
        private static readonly bool[] _beast = new bool[Bodies];
        private static Material _white;
        private static MaterialPropertyBlock _block;
        private static float _clock;
        private static int _debugNext;

        /// <summary>Destroys the white crystal, lets every painted body go and takes every piece away.</summary>
        public static void ResetStatics()
        {
            K.Clear(Mine);
            if (_white != null) Object.Destroy(_white);
            _white = null;
            _block = null;
            _clock = 0f;
            _debugNext = 0;
            for (int i = 0; i < Bodies; i++) _bodies[i] = null;
        }

        /// <summary>One frame: the pieces move and the red seams of the painted bodies breathe. Call it once per frame.</summary>
        public static void Step(float dt)
        {
            K.Step(dt);
            _clock += Mathf.Max(0f, dt);
            float breath = 0.5f + 0.5f * Mathf.Sin(_clock * 2.4f);
            for (int i = 0; i < Bodies; i++)
            {
                Renderer r = _bodies[i];
                if (r == null) { _bodies[i] = null; continue; }
                Paint(r, _beast[i], breath);
            }
        }

        private static Color Red(float a) { return new Color(Seam.r, Seam.g, Seam.b, a); }

        private static Color Pale(float a) { return new Color(1f, 0.97f, 0.94f, a); }

        private static Material Light { get { return BattleFx.LineMat; } }

        /// <summary>Bone white crystal with a dark grey depth and a red heart, made once from the big glass.</summary>
        private static Material White
        {
            get
            {
                if (_white != null) return _white;
                Material from = BigMats.Stone(WarFamily.Glass);
                if (from == null) return null;
                _white = new Material(from) { name = "Rival white crystal" };
                Set(_white, "_BaseColor", new Color(0.90f, 0.88f, 0.82f, 1f));
                Set(_white, "_DeepColor", new Color(0.16f, 0.16f, 0.18f, 1f));
                Set(_white, "_HeartColor", new Color(1.5f, 0.10f, 0.06f, 1f));
                Set(_white, "_HotColor", new Color(2.2f, 0.16f, 0.08f, 1f));
                Set(_white, "_EmissionColor", new Color(0.30f, 0.27f, 0.25f, 1f));
                return _white;
            }
        }

        private static void Set(Material m, string id, Color c) { if (m.HasProperty(id)) m.SetColor(id, c); }

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        private static Vector3 Flat(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude < 1e-6f ? Vector3.forward : dir.normalized;
        }

        private static Quaternion Turn(Vector3 up, Vector3 face)
        {
            up = up.sqrMagnitude < 1e-8f ? Vector3.up : up.normalized;
            Vector3 z = face - up * Vector3.Dot(face, up);
            if (z.sqrMagnitude < 1e-6f) z = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right);
            return Quaternion.LookRotation(z.normalized, up);
        }

        /// <summary>
        /// Sarrow and his beast become one: twelve white plates rise round them as an egg 4.6 m high and spin, red light breathes
        /// in its seams, red arms turn on the floor. Red bolts crack over it from 0.65 of seconds, and at 0.8 it flies apart.
        /// </summary>
        public static void Merge(Vector3 at, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                float sec = Mathf.Max(0.8f, seconds), burst = 0.8f * sec, rise = Mathf.Min(0.45f, 0.2f * sec);
                const float high = 4.6f, turn = 250f;
                Vector3 up = Vector3.up, heart = K.G(at) + up * (high * 0.5f);
                at = K.G(at);
                Material white = White;
                WarFamily g = WarFamily.Glass;
                K.At(0f, K.CueInward, g, heart, up, 5f, 16);
                K.At(0f, K.CueRing, g, at + up * 0.15f, up, 4f, 2);
                for (int i = 0; i < 12; i++)
                {
                    Quaternion rot = Quaternion.Euler(0f, 30f * i, 0f);
                    K.Add(S.Gore(), white, 0.02f * i, K.Rise, at - up * high, at, rise, burst - rise - 0.02f * i, 0.02f, K.Hide, new Vector3(high, high, high), rot, Color.white);
                    K.Spin(up, turn);
                    float a = (30f * i + turn * burst) * Mathf.Deg2Rad;
                    Vector3 away = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    K.Add(S.Gore(), white, burst, K.Stay, at, at, 0.01f, 0.01f, 0.7f, K.Scatter, new Vector3(high, high, high), Quaternion.Euler(0f, 30f * i + turn * (burst - 0.02f * i), 0f), Color.white);
                    K.Via(away * (9f + 3f * K.Rnd(i)) + up * (4f + 5f * K.Rnd(i + 9)));
                    K.Spin(new Vector3(0.6f, 0.3f, 0.6f), 300f);
                }
                // The red in the seams, and the turning on the floor that says it winds itself up.
                K.Add(S.Ball(), Light, rise * 0.5f, K.Stay, heart, heart, rise, burst - rise * 1.5f, 0.1f, K.Swell, new Vector3(high * 0.36f, high * 0.46f, high * 0.36f), Quaternion.identity, Red(0.95f));
                K.From(Vector3.one * 0.3f);
                K.Flicker(0.35f);
                K.Add(G.Swirl(), Light, 0f, K.Stay, at, at, 0.4f, burst - 0.4f, 0.4f, K.Fade, new Vector3(5.5f, 1f, 5.5f), Quaternion.identity, Red(0.9f));
                K.From(new Vector3(1f, 1f, 1f));
                K.Spin(up, 320f);
                K.Add(G.Gale(), Light, rise, K.Stay, at, at, 0.4f, burst - rise - 0.4f, 0.3f, K.Swell, new Vector3(2.9f, high * 1.2f, 2.9f), Quaternion.identity, Pale(0.7f));
                K.From(new Vector3(5f, 1f, 5f));
                K.Spin(up, 420f);
                PetUnleashFx.Cracks(g, at, 5f, 0f, burst, 0.2f, 0.5f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.047f + 0.4f, t = 0.65f * sec + (burst - 0.65f * sec) * i / 6f;
                    Vector3 foot = at + Dir(a) * (high * 0.40f);
                    K.Add(S.Bolt(), Light, t, K.Stay, foot, foot, 0.04f, burst - t, 0.15f, K.Fade, new Vector3(7f, high * 0.95f, 7f), Turn((up - Dir(a) * 0.2f).normalized, Dir(a)), Red(1f));
                    K.Flicker(0.8f);
                    K.At(t, K.CueShards, g, foot + up * (high * 0.5f), (Dir(a) + up * 0.4f) * 6f, 0.16f, 3);
                }
                // It flies apart.
                K.Add(S.Ball(), Light, burst, K.Stay, heart, heart, 0.05f, 0f, 0.12f, K.Swell, Vector3.one * (high * 0.34f), Quaternion.identity, Pale(0.5f));
                K.From(Vector3.one * (high * 0.1f));
                PetUnleashFx.Wave(g, at, 0.8f, 9f, burst, 0.55f, true);
                K.Add(S.Column(), BigMats.Fire(true), burst, K.Stay, at, at, 0.1f, 0.25f, 0.4f, K.Thin, new Vector3(0.9f, 13f, 0.9f), Quaternion.identity, Pale(0.9f));
                K.Add(S.Teeth(), Light, burst, K.Stay, at, at, 0.4f, 0f, 0.25f, K.Fade, new Vector3(10f, 1f, 10f), Quaternion.identity, Red(1f));
                K.From(new Vector3(1.5f, 1f, 1.5f));
                K.Add(S.Crack(), Light, burst, K.Stay, at, at, 0.2f, 1.0f, 0.8f, K.Fade, new Vector3(7f, 1f, 7f), Quaternion.identity, Red(0.9f));
                K.From(new Vector3(0.8f, 1f, 0.8f));
                K.At(burst, K.CueShards, g, heart, up * 11f, 0.3f, 16);
                K.At(burst, K.CueMotes, g, heart, up * 5f, 0.22f, 20);
                K.At(burst, K.CueGlint, g, heart, Vector3.zero, 22f, 8);
            }
            catch (System.Exception e) { Log.Warn("Rival: the merge failed: " + e.Message); }
        }

        /// <summary>
        /// LAST INHERITANCE. A pale wolf's head 5 m long rises 8 m up behind him with its jaw open, while a white lane with red
        /// saw edges fills from him outward in warn seconds (the last quarter brighter). At warn the head comes down along the
        /// lane in 0.22 s and rows of white teeth shut over it from near to far in 0.2 s; red light stays in the cut.
        /// </summary>
        public static void Inheritance(Vector3 at, Vector3 dir, float length, float width, float warn, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                dir = Flat(dir);
                at = K.G(at);
                float w = Mathf.Max(0.5f, warn), len = Mathf.Max(4f, length), wide = Mathf.Max(1.5f, width), after = Mathf.Clamp(seconds - w, 0.6f, 2f);
                Vector3 up = Vector3.up, right = Vector3.Cross(up, dir).normalized;
                Quaternion face = Quaternion.LookRotation(dir, up);
                Material white = White;
                WarFamily g = WarFamily.Glass;
                // The lane: white body, red edges with teeth, filling from him outward.
                K.Add(G.LaneBody(), Light, 0f, K.Stay, at, at, w, 0.1f, 0.25f, K.Fade, new Vector3(wide, 1f, len), face, Pale(0.5f));
                K.From(new Vector3(wide, 1f, 0.6f));
                K.Add(G.LaneEdge(), Light, 0f, K.Stay, at, at, w, 0.1f, 0.25f, K.Fade, new Vector3(wide, 1.6f, len), face, Red(1f));
                K.From(new Vector3(wide, 1.6f, 0.6f));
                K.Add(G.LaneEdge(), Light, 0.75f * w, K.Stay, at + up * 0.03f, at + up * 0.03f, 0.05f, 0.25f * w, 0.2f, K.Fade, new Vector3(wide * 0.97f, 3f, len), face, Red(1f));
                K.Flicker(0.6f);
                // The wolf: head, open jaw, red eyes and maw, a mane, a neck of pale light out of the ground.
                Vector3 root = at - dir * 4f, headAt = root + up * 8f, look = (dir * 0.75f - up * 0.6f).normalized;
                Quaternion headRot = Quaternion.LookRotation(look, up);
                const float size = 5.2f;
                float rise = Mathf.Min(0.45f, 0.3f * w);
                Vector3 hinge = headAt - headRot * Vector3.up * (size * 0.10f) - look * (size * 0.30f);
                K.Add(G.Head(), white, 0f, K.Rise, root + up * 1.5f, headAt, rise, w - rise, 0.02f, K.Hide, Vector3.one * size, headRot, Color.white);
                K.Add(G.Jaw(), white, 0f, K.Rise, root + up * 1.2f, hinge, rise, w - rise, 0.02f, K.Hide, Vector3.one * size, headRot * Quaternion.Euler(36f, 0f, 0f), Color.white);
                K.Add(S.Column(), BigMats.Fire(false), 0f, K.Stay, root, root, rise, w - rise, 0.3f, K.Thin, new Vector3(1.0f, 8.5f, 1.0f), Turn((headAt - root).normalized, dir), Pale(0.55f));
                K.Flicker(0.25f);
                PetUnleashFx.Cracks(g, root, 5f, 0f, 0.3f, w, 0.6f);
                K.At(0f, K.CueShards, g, root + up * 0.5f, up * 12f, 0.3f, 12);
                Vector3 maw = hinge + look * (size * 0.45f) - headRot * Vector3.up * (size * 0.12f);
                K.Add(S.Ball(), Light, rise, K.Stay, maw, maw, 0.15f, w - rise - 0.15f, 0.1f, K.Fade, Vector3.one * (size * 0.17f), Quaternion.identity, Red(1f));
                K.From(Vector3.one * (size * 0.03f));
                K.Flicker(0.4f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 eye = headAt + headRot * new Vector3(0.15f * s, 0.11f, 0.02f) * size;
                    K.Add(S.Ball(), Light, rise, K.Stay, eye, eye, 0.08f, w - rise - 0.08f, 0.05f, K.Fade, Vector3.one * (size * 0.06f), Quaternion.identity, Red(1f));
                    K.From(Vector3.one * (size * 0.2f));
                }
                for (int i = 0; i < 7; i++)
                {
                    float a = (i - 3) * 24f * Mathf.Deg2Rad;
                    Vector3 way = (up * Mathf.Cos(a) + right * Mathf.Sin(a) - dir * 0.6f).normalized, nape = headAt - look * (size * 0.35f);
                    K.Add(S.Blade(), white, 0.1f + 0.03f * i, K.Rise, nape - way * 2f, nape + way * 0.4f, 0.2f, w - 0.3f - 0.03f * i, 0.6f, K.Scatter, Vector3.one * (3.4f - 0.3f * Mathf.Abs(i - 3)), Turn(way, dir), Color.white);
                    K.Via(way * 6f - dir * 5f);
                    K.Spin(new Vector3(0.5f, 0.3f, 0.6f), 200f);
                }
                // The bite: the head comes down along the lane and the teeth shut over it from near to far.
                Vector3 biteAt = at + dir * (len * 0.38f) + up * 2.4f;
                Quaternion biteRot = Quaternion.LookRotation((dir - up * 0.25f).normalized, up);
                K.Add(G.Head(), white, w, K.Fall, headAt, biteAt, 0.22f, 0.2f, 0.6f, K.Scatter, Vector3.one * (size * 1.25f), biteRot, Color.white);
                K.Via(dir * 8f + up * 6f);
                K.Spin(right, 160f);
                K.Add(G.Jaw(), white, w, K.Fall, hinge, biteAt - up * 1.2f - dir * 1.5f, 0.22f, 0.2f, 0.6f, K.Scatter, Vector3.one * (size * 1.25f), biteRot * Quaternion.Euler(8f, 0f, 0f), Color.white);
                K.Via(dir * 6f + up * 3f);
                int rows = BattleFx.Calm ? 5 : 8;
                for (int i = 0; i < rows; i++)
                {
                    float z = len * (i + 0.5f) / rows, t = w + 0.04f + 0.2f * (z / len), tall = 3.0f + 0.9f * K.Rnd(i + 5);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 foot = K.G(at + dir * z + right * (s * wide * 0.36f)), inward = -right * s;
                        Vector3 lowWay = (up + inward * 0.3f).normalized, topWay = (-up + inward * 0.3f).normalized;
                        K.Add(S.Tooth(), white, t, K.Rise, foot - lowWay * tall, foot - lowWay * (tall * 0.06f), 0.10f, Mathf.Min(0.45f, after - 0.3f), 0.6f, K.Scatter, Vector3.one * tall, Turn(lowWay, dir), Color.white);
                        K.Via(-inward * 5f + up * 7f + dir * 3f);
                        K.Spin(new Vector3(0.6f, 0.2f, 0.5f), 220f);
                        if (i % 2 == 0)
                        {
                            Vector3 top = foot + up * (tall * 1.75f) + inward * (wide * 0.1f);
                            K.Add(S.Tooth(), white, t, K.Fall, top + up * 9f, top, 0.10f, Mathf.Min(0.45f, after - 0.3f), 0.6f, K.Scatter, Vector3.one * (tall * 0.85f), Turn(topWay, dir), Color.white);
                            K.Via(-inward * 6f + up * 4f + dir * 4f);
                            K.Spin(new Vector3(0.3f, 0.5f, 0.6f), 220f);
                        }
                    }
                    if (i % 2 == 1) K.At(t, K.CueShards, g, at + dir * z + up * 0.5f, up * 10f, 0.26f, 5);
                }
                K.Add(G.Rift(), Light, w + 0.03f, K.Stay, at, at, 0.2f, after * 0.5f, 0.6f, K.Fade, new Vector3(wide * 0.9f, 1f, len), face, Red(1f));
                K.From(new Vector3(wide * 0.9f, 1f, 1f));
                K.Add(S.Column(), BigMats.Fire(true), w + 0.12f, K.Stay, at + dir * (len * 0.38f), at + dir * (len * 0.38f), 0.1f, 0.2f, 0.4f, K.Thin, new Vector3(1.4f, 12f, 1.4f), Quaternion.identity, Pale(0.9f));
                K.At(w + 0.12f, K.CueGlint, g, biteAt, Vector3.zero, 26f, 9);
                K.At(w + 0.12f, K.CueRing, g, at + dir * (len * 0.38f) + up * 0.2f, up, wide * 1.4f, 1);
                K.At(w + 0.2f, K.CueMotes, g, at + dir * (len * 0.5f) + up, up * 5f, 0.22f, 20);
            }
            catch (System.Exception e) { Log.Warn("Rival: the inheritance failed: " + e.Message); }
        }

        /// <summary>
        /// Paints a body in his colours from now on: a bone white coat (a stain over the hide, the crystal heart red) and red
        /// seams that breathe. Up to eight bodies; a body that is destroyed is let go by itself.
        /// </summary>
        public static void Look(Renderer r, bool beast)
        {
            if (r == null) return;
            int free = -1;
            for (int i = 0; i < Bodies; i++)
            {
                if (_bodies[i] == r) { _beast[i] = beast; free = -2; break; }
                if (free < 0 && _bodies[i] == null) free = i;
            }
            if (free >= 0) { _bodies[free] = r; _beast[free] = beast; }
            Paint(r, beast, 0.5f);
        }

        private static void Paint(Renderer r, bool beast, float breath)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            float red = beast ? 1.8f : 1.4f;
            _block.SetColor(HeartId, new Color(Seam.r * red * (0.7f + 0.6f * breath), Seam.g * red, Seam.b * red, 1f));
            _block.SetColor(StainId, new Color(Bone.r, Bone.g, Bone.b, beast ? 0.92f : 0.85f));
            _block.SetFloat(GlowId, 0.9f + 1.1f * breath);
            r.SetPropertyBlock(_block);
        }

        /// <summary>Shows 0 the merge, 1 the last inheritance, anything else the two one after the other, 10 m ahead of the player.</summary>
        public static void DebugShow(int which)
        {
            Vector3 at = Vector3.zero, fwd = Vector3.forward;
            if (Game.Player != null) { at = Game.Player.transform.position; fwd = Game.Player.transform.forward; }
            else if (Camera.main != null) { at = Camera.main.transform.position; fwd = Camera.main.transform.forward; }
            fwd = Flat(fwd);
            if (which < 0) which = _debugNext++ % 2;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            K.Clear(Mine);
            if (which != 1) Merge(at + fwd * 10f, 2.2f);
            // The lane runs across the picture, so the wolf and the whole lane are seen from the side.
            if (which != 0) Inheritance(at + fwd * 14f - right * 11f, right, 22f, 6f, 1.8f, 3.2f);
        }
    }
}
