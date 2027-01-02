using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>Acts 2 and 3: the line of a wave, the song and the death of an anchor, the threads and plates of the Wardens.</summary>
    public static partial class HeartFx
    {
        /// <summary>
        /// A line of light that runs on the ground from a horde mouth to its anchor in the given seconds, then stays a moment:
        /// a bright head, a thin hard line behind it, sparks where it passes and cracks at both ends.
        /// </summary>
        public static void WaveLine(Vector3 from, Vector3 to, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                seconds = Mathf.Max(0.2f, seconds);
                Vector3 a = K.G(from) + Vector3.up * 0.12f, b = K.G(to) + Vector3.up * 0.12f, way = b - a;
                float len = way.magnitude;
                if (len < 0.5f) return;
                Vector3 dir = way / len;
                Color violet = A(R.HeartViolet, 0.85f), hot = A(Color.Lerp(R.HeartViolet, Color.white, 0.6f), 1f);
                // The mouth splits: cracks and a short column where the line is born.
                PetUnleashFx.Cracks(WarFamily.Void, a, 4.5f, 0f, 0.2f, seconds + R.WaveLineStay, 0.85f);
                K.At(0f, K.CueRing, WarFamily.Void, a, Vector3.up, 3.5f, 1);
                K.At(0f, K.CueShards, WarFamily.Void, a + Vector3.up * 0.3f, (Vector3.up + dir).normalized * 8f, 0.2f, 6);
                // The line is laid in pieces one after the other, so it truly runs and each piece breathes on its own.
                int parts = Mathf.Clamp(Mathf.CeilToInt(len / 6f), 3, 12);
                float step = len / parts, w = R.WaveLineWidth / 2.4f;
                Quaternion rot = K.Along(dir);
                for (int i = 0; i < parts; i++)
                {
                    float t = seconds * i / parts, stay = seconds - t + R.WaveLineStay;
                    Vector3 p = K.G(a + dir * (step * i)) + Vector3.up * 0.12f, q = K.G(a + dir * (step * (i + 1))) + Vector3.up * 0.12f;
                    Vector3 leg = q - p;
                    Quaternion r = leg.sqrMagnitude > 0.01f ? K.Along(leg) : rot;
                    K.Add(S.Column(), Line, t, K.Stay, p, p, seconds / parts, stay, 0.5f, K.Thin, new Vector3(w, leg.magnitude * 1.08f, w), r, violet);
                    K.From(new Vector3(w * 2.2f, 0.2f, w * 2.2f));
                    K.Flicker(0.25f);
                    K.Add(S.Column(), Line, t, K.Stay, p + Vector3.up * 0.02f, p + Vector3.up * 0.02f, seconds / parts, stay * 0.8f, 0.4f, K.Thin, new Vector3(w * 0.3f, leg.magnitude * 1.05f, w * 0.3f), r, hot);
                    K.From(new Vector3(w, 0.2f, w));
                    if (i % 2 == 1) K.At(t, K.CueShards, WarFamily.Void, p + Vector3.up * 0.2f, Vector3.up * 6f, 0.12f, 3);
                    if (i % 3 == 1)
                    {
                        K.Add(S.Crack(), Line, t, K.Stay, p, p, 0.15f, stay * 0.7f, 0.5f, K.Fade, new Vector3(2.2f, 1f, 2.2f), Quaternion.Euler(0f, i * 53f, 0f), A(R.HeartViolet, 0.6f));
                        K.From(new Vector3(0.3f, 1f, 0.3f));
                    }
                }
                // The head: a hot ball that flies along the line with a short tongue behind it.
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Fly, a + Vector3.up * 0.3f, b + Vector3.up * 0.3f, seconds, 0.05f, 0.2f, K.Swell, Vector3.one * 1.1f, Quaternion.identity, hot);
                K.Flicker(0.3f);
                K.Add(S.Flame(), BigMats.Fire(true), 0f, K.Fly, a, b, seconds, 0.02f, 0.15f, K.Thin, new Vector3(1.2f, 4.5f, 1.2f), K.Along(-dir + Vector3.up * 0.12f), violet);
                // It arrives: the anchor's ground is marked.
                K.At(seconds, K.CueRing, WarFamily.Void, b, Vector3.up, 5f, 2);
                K.At(seconds, K.CueGlint, WarFamily.Void, b + Vector3.up * 1.5f, Vector3.zero, 16f, 5);
                PetUnleashFx.Cracks(WarFamily.Void, b, 3.5f, seconds, 0.15f, R.WaveLineStay, 0.8f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: wave line failed: " + e.Message); }
        }

        /// <summary>
        /// The song of an anchor, 1.2 s: a flat disc of pale gold light is thrown out to the radius behind a bright rim, the
        /// floor turns under it, a column stands on the anchor, grass and dust fly outward with the wave.
        /// Ask HeartFxRules.RingRadius(1, radius, age / HeartFxRules.SongRun) for where the rim stands.
        /// </summary>
        public static void AnchorSong(Vector3 at, float radius)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                radius = Mathf.Max(3f, radius);
                Vector3 g = K.G(at), lift = g + Vector3.up * 0.10f;
                Color gold = A(R.PaleGold, 0.6f), hot = A(Color.Lerp(R.PaleGold, Color.white, 0.6f), 1f);
                float t0 = 0.3f, run = R.SongRun;
                // 0.0 to 0.3 s: the rings spin up, light is drawn into the anchor.
                K.At(0f, K.CueInward, WarFamily.Glass, g + Vector3.up * 5f, Vector3.up, 6f, 14);
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Stay, g + Vector3.up * 6f, g + Vector3.up * 6f, t0, 0.05f, 0.3f, K.Swell, Vector3.one * 2.4f, Quaternion.identity, hot);
                K.From(Vector3.one * 0.3f);
                // 0.3 s: the disc, its rim and the turning floor.
                K.Add(HeartShapes.Disc(), Line, t0, K.Stay, lift, lift, run, 0.12f, 0.45f, K.Fade, new Vector3(radius, 1f, radius), Quaternion.identity, gold);
                K.From(new Vector3(1f, 1f, 1f));
                K.Add(HeartShapes.Disc(), Line, t0 + 0.05f, K.Stay, lift + Vector3.up * 0.9f, lift + Vector3.up * 0.9f, run, 0.05f, 0.35f, K.Fade, new Vector3(radius * 0.97f, 1f, radius * 0.97f), Quaternion.Euler(0f, 40f, 0f), A(R.PaleGold, 0.28f));
                K.From(new Vector3(1f, 1f, 1f));
                K.Add(S.Teeth(), Line, t0, K.Stay, lift, lift, run, 0.1f, 0.3f, K.Fade, new Vector3(radius, 1f, radius), Quaternion.identity, hot);
                K.From(new Vector3(1f, 1f, 1f));
                K.Add(S.Crest(), BigMats.Fire(true), t0, K.Stay, lift, lift, run, 0.05f, 0.3f, K.Fade, new Vector3(radius, R.SongRim, radius), Quaternion.identity, A(R.PaleGold, 0.85f));
                K.From(new Vector3(1f, R.SongRim * 0.4f, 1f));
                K.Add(G.Swirl(), Line, t0, K.Stay, lift, lift, run, 0.1f, 0.4f, K.Fade, new Vector3(radius * 0.9f, 1f, radius * 0.9f), Quaternion.identity, A(R.PaleGold, 0.55f));
                K.From(new Vector3(1f, 1f, 1f));
                K.Spin(Vector3.up, 160f);
                // The anchor itself: a column of gold and cracks of light in the ground.
                Ray(t0, g, Vector3.up, 26f, 2.6f, 0.1f, 0.55f, 0.45f, A(R.PaleGold, 0.8f), hot, 0.15f);
                PetUnleashFx.Cracks(WarFamily.Glass, g, radius * 0.45f, t0, 0.3f, 0.7f, 0.8f);
                K.At(t0, K.CueGlint, WarFamily.Ember, g + Vector3.up * 4f, Vector3.zero, Mathf.Min(40f, radius * 1.4f), 9);
                // Grass and dust fly with the wave: bursts on three rings, each when the rim passes.
                int spokes = BattleFx.Calm ? 5 : 9;
                for (int ring = 0; ring < 3; ring++)
                {
                    float share = 0.3f + 0.3f * ring, r = radius * share, u = 1f - Mathf.Sqrt(1f - share), t = t0 + run * u;
                    for (int i = 0; i < spokes; i++)
                    {
                        float a = (i + 0.33f * ring) * Mathf.PI * 2f / spokes;
                        Vector3 d = Ring(a), p = g + d * r + Vector3.up * 0.3f;
                        if ((i + ring) % 2 == 0) K.At(t, K.CueMotes, WarFamily.Glass, p, (d + Vector3.up * 0.8f).normalized * 7f, 0.16f, 5);
                        else K.At(t, K.CueShards, WarFamily.Glass, p, (d + Vector3.up * 1.2f).normalized * 8f, 0.10f, 3);
                    }
                }
                K.Call(t0, _songFeel);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: anchor song failed: " + e.Message); }
        }

        private static readonly System.Action _songFeel = SongFeel;

        private static void SongFeel()
        {
            BattleFx.ScreenVignette(R.PaleGold, 0.22f, 0.7f);
            Shake(0.35f);
        }

        /// <summary>An anchor is lost: its last light is torn out of it and goes dark, it cracks, dust falls.</summary>
        public static void AnchorDies(Vector3 at)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                Vector3 g = K.G(at), mid = g + Vector3.up * 4.5f;
                // One last thin cry of gold that is strangled.
                K.Add(S.Column(), BigMats.Fire(true), 0f, K.Stay, g, g, 0.1f, 0.25f, 0.9f, K.Thin, new Vector3(0.5f, 22f, 0.5f), Quaternion.identity, A(R.PaleGold, 0.9f));
                K.Flicker(0.7f);
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Stay, mid, mid, 0.08f, 0.1f, 0.5f, K.Shrink, Vector3.one * 2.2f, Quaternion.identity, A(R.PaleGold, 0.9f));
                K.Flicker(0.5f);
                // The dark closes on it.
                K.Add(S.Teeth(), BattleFx.DarkMat, 0.1f, K.Stay, g + Vector3.up * 0.08f, g + Vector3.up * 0.08f, 0.7f, 0.2f, 0.6f, K.Fade, new Vector3(1.2f, 1f, 1.2f), Quaternion.identity, new Color(0.03f, 0.01f, 0.06f, 0.85f));
                K.From(new Vector3(9f, 1f, 9f));
                K.At(0.1f, K.CueRing, WarFamily.Void, g + Vector3.up * 0.1f, Vector3.up, 8f, 2);
                K.At(0.15f, K.CueInward, WarFamily.Void, mid, Vector3.up, 7f, 12);
                // It breaks in the middle: stone splinters, dust, dying cracks.
                K.At(0.8f, K.CueShards, WarFamily.Glass, mid, Vector3.up * 6f, 0.3f, BattleFx.Calm ? 6 : 12);
                K.At(0.8f, K.CueShards, WarFamily.Void, mid, new Vector3(5f, 2f, 3f), 0.22f, 6);
                K.At(0.8f, K.CueGlint, WarFamily.Void, mid, Vector3.zero, 18f, 5);
                Material earth = Earth;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f + 0.4f;
                    Vector3 d = Ring(a);
                    K.Add(S.Block(), earth, 0.8f, K.Rise, mid, mid + d * 0.4f, 0.05f, 0f, 1.3f, K.Scatter, Vector3.one * (0.5f + 0.5f * Dice()), Quaternion.Euler(i * 50f, i * 80f, 10f), Color.white);
                    K.Via(d * (3f + 3f * Dice()) + Vector3.up * (2f + 3f * Dice()));
                    K.Spin(new Vector3(0.6f, 0.2f, 0.7f), 200f);
                }
                DustRing(g, 1.5f, 8f, 2.2f, 0.85f, 0.6f, A(R.HeartViolet, 0.3f), 0.7f);
                PetUnleashFx.Cracks(WarFamily.Void, g, 6f, 0.8f, 0.3f, 2.5f, 0.5f);
                K.Call(0.8f, _dieFeel);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: anchor death failed: " + e.Message); }
        }

        private static readonly System.Action _dieFeel = DieFeel;

        private static void DieFeel()
        {
            BattleFx.ScreenDim(0.5f, 1.2f);
            Shake(0.5f);
        }

        /// <summary>
        /// The line of light between a Warden and his beast, with a bright knot in the middle. Power (0..1) is how strong it
        /// holds, Healing shows beads that run along it, Cut(at) parts it, Mend() joins it again, End() frees it.
        /// </summary>
        public static HeartThread Thread(Transform a, Transform b, WarFamily f)
        {
            HeartThread x = null;
            try
            {
                x = Take(_threads, "Heart thread");
                if (x != null) x.Begin(a, b, f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: thread failed: " + e.Message); }
            return x;
        }

        /// <summary>A plate comes off: a bang of light, the plate's pieces of bronze fly away from the body, rivets and sparks.</summary>
        public static void PlateBursts(Vector3 at, Vector3 away)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                away = away.sqrMagnitude < 1e-6f ? Vector3.up : away.normalized;
                Vector3 side = Vector3.Cross(away, Mathf.Abs(away.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(side, away);
                Color hot = A(Color.Lerp(R.HeartGold, Color.white, 0.5f), 1f);
                // The bang: a white heart, a ring that faces the hit, a star of short rays.
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Stay, at, at, 0.04f, 0.03f, 0.2f, K.Swell, Vector3.one * 1.8f, Quaternion.identity, hot);
                K.From(Vector3.one * 0.4f);
                K.At(0f, K.CueRing, WarFamily.Glass, at, away, 2.4f, 1);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f + 0.3f;
                    Vector3 d = (away * 0.5f + side * Mathf.Cos(a) + up * Mathf.Sin(a)).normalized;
                    K.Add(S.Column(), Line, 0f, K.Stay, at, at, 0.05f, 0.03f, 0.18f, K.Thin, new Vector3(0.10f, 2.2f + Dice(), 0.10f), K.Along(d), A(R.HeartGold, 0.9f));
                    K.From(new Vector3(0.10f, 0.3f, 0.10f));
                }
                // The plate: one big slab and smaller ones, thrown away from the body, turning.
                Material bronze = Bronze;
                int slabs = BattleFx.Calm ? 3 : 6;
                for (int i = 0; i < slabs; i++)
                {
                    float a = i * 1.05f, big = i == 0 ? 0.75f : 0.22f + 0.25f * Dice();
                    Vector3 d = (away * (1.1f + 0.6f * Dice()) + side * (Mathf.Cos(a) * 0.7f) + up * (Mathf.Sin(a) * 0.7f)).normalized;
                    K.Add(i % 2 == 0 ? S.Pane() : S.Block(), bronze, 0f, K.Rise, at, at + d * 0.25f, 0.04f, 0f, 1.4f, K.Scatter, new Vector3(big, big * 0.8f, big * 0.28f), K.Along(d) * Quaternion.Euler(0f, i * 60f, 0f), Color.white);
                    K.Via(d * (5f + 4f * Dice()) + Vector3.up * 3.5f);
                    K.Spin(new Vector3(0.7f, 0.3f, 0.6f), 320f + 200f * Dice());
                }
                K.At(0f, K.CueShards, WarFamily.Ember, at, away * 9f, 0.10f, BattleFx.Calm ? 4 : 9);
                K.At(0.02f, K.CueShards, WarFamily.Glass, at, (away + Vector3.up).normalized * 6f, 0.07f, 5);
                K.At(0f, K.CueGlint, WarFamily.Ember, at + away * 0.5f, Vector3.zero, 12f, 6);
                // The body under it glows for a moment.
                K.Add(HeartShapes.Glow(), Soft, 0.05f, K.Stay, at - away * 0.1f, at - away * 0.1f, 0.1f, 0.5f, 0.6f, K.Fade, Vector3.one * 0.9f, Quaternion.identity, A(R.WhiteGold, 0.6f));
                K.Flicker(0.3f);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: plate burst failed: " + e.Message); }
        }
    }
}
