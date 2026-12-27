using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;

namespace NeonSyndicate
{
    /// <summary>The last two great attacks: the zigzag hunt with its ghost wolves and great jaws, the dome of night with one cut.</summary>
    public static partial class GreatFx
    {
        /// <summary>
        /// THE LONG HUNT. 0.6 s: he leaves as light (a streak forward, a ring). The legs are drawn one by one by Leg. 3.0 s: the
        /// great jaws shut on the place of the last leg (or 12 m ahead when no leg was drawn), 0.3 s later they meet.
        /// </summary>
        private static void Hunt(WarFamily f, Vector3 at, Vector3 dir, float reach, float k, float big)
        {
            float t0 = 0.6f * k;
            Vector3 up = Vector3.up, chest = at + up * 1.3f;
            K.At(Mathf.Max(0f, t0 - 0.3f), K.CueInward, f, chest, up, 3f, 12);
            K.Add(S.Column(), BigMats.Fire(true), t0, K.Stay, chest, chest, 0.06f, 0.08f, 0.3f, K.Thin, new Vector3(1.1f, 7f, 1.1f), K.Along(dir), K.Light(f, 1f, true));
            K.At(t0, K.CueRing, f, chest, dir, 3f, 1);
            K.At(t0, K.CueShards, f, chest, -dir * 8f + up * 3f, 0.22f, 8);
            PetUnleashFx.Cracks(f, at, 4f, t0, 0.15f, 1f, 0.7f);
            _huntAt = at;
            _huntDir = dir;
            _huntFrom = K.Now;
            _huntHeart = f;
            _huntBig = big;
            K.Call(3.0f * k, HuntJaws);
        }

        private static float _huntBig = 1f;

        private static void HuntJaws()
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                Vector3 spot = _lastLegAt >= _huntFrom ? _lastLeg : _huntAt + _huntDir * 12f;
                Jaws(_huntHeart, K.G(spot), _huntDir, 3.4f * _huntBig, 0.3f);
            }
            catch (System.Exception e) { Log.Warn("Great attack: the jaws failed: " + e.Message); }
        }

        /// <summary>
        /// Great jaws shut on a place: a skull falls from above and behind, a jaw rises, seven teeth come down and seven come up
        /// in a horseshoe, and they meet after shut seconds. Then everything is thrown off.
        /// </summary>
        internal static void Jaws(WarFamily f, Vector3 at, Vector3 dir, float radius, float shut)
        {
            Material skin = Skin(f), lit = BigMats.Lit(f);
            Vector3 up = Vector3.up, right = Side(dir);
            float meet = radius * 0.75f;
            Quaternion down = Quaternion.LookRotation((dir - up * 0.9f).normalized, up);
            Vector3 skullTo = at - dir * (radius * 0.9f) + up * (meet + radius * 0.9f), skullFrom = skullTo + up * (radius * 3f) - dir * (radius * 1.5f);
            K.Add(G.Head(), skin, 0f, K.Fall, skullFrom, skullTo, shut, 0.22f, 0.6f, K.Scatter, Vector3.one * (radius * 2.6f), down, Color.white);
            K.Via(-dir * 6f + up * 8f);
            K.Spin(right, 120f);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.42f;
                Vector3 ring = dir * (Mathf.Cos(a) * radius) + right * (Mathf.Sin(a) * radius * 0.85f);
                float size = radius * (0.95f - 0.07f * Mathf.Abs(i - 3));
                Vector3 inward = -ring.normalized;
                Vector3 topWay = (-up + inward * 0.22f).normalized, lowWay = (up + inward * 0.22f).normalized;
                Vector3 topTo = at + ring + up * (meet + size * 0.98f), lowTo = at + ring - lowWay * (size * 0.08f);
                K.Add(i % 2 == 0 ? S.Tooth() : Kind(f), i % 2 == 0 ? skin : lit, 0.02f * Mathf.Abs(i - 3), K.Fall, topTo + up * (radius * 3f), topTo, shut, 0.22f, 0.6f, K.Scatter, Vector3.one * size, Turn(topWay, right), Color.white);
                K.Via(ring.normalized * 7f + up * 6f);
                K.Spin(new Vector3(0.7f, 0.2f, 0.5f), 200f);
                K.Add(S.Tooth(), skin, 0.02f * Mathf.Abs(i - 3), K.Rise, lowTo - lowWay * (size * 1.1f), lowTo, shut, 0.22f, 0.6f, K.Scatter, Vector3.one * size, Turn(lowWay, right), Color.white);
                K.Via(ring.normalized * 6f + up * 9f);
                K.Spin(new Vector3(0.3f, 0.6f, 0.5f), 200f);
            }
            PetUnleashFx.Peak(f, at, radius * 1.7f, radius * 2.6f, shut);
            K.At(shut, K.CueGlint, f, at + up * 2f, Vector3.zero, 30f, 9);
            K.At(shut, K.CueRing, f, at + up * meet, up, radius * 1.6f, 1);
        }

        /// <summary>
        /// One leg of the Long Hunt: a streak of light 3 m wide from one enemy to the next, a torn score on the ground under it
        /// and a ghost wolf (a skull with an open jaw, in the lit crystal of the heart) that bites through the place it reaches.
        /// </summary>
        public static void Leg(Vector3 from, Vector3 to, WarFamily f)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                _lastLeg = to;
                _lastLegAt = K.Now;
                Vector3 up = Vector3.up, a = from + up * 1.2f, b = to + up * 1.2f, way = b - a;
                float len = way.magnitude;
                if (len < 0.3f) return;
                way /= len;
                Vector3 flat = Flat(way);
                Quaternion along = K.Along(way);
                K.Add(S.Column(), BigMats.Fire(false), 0f, K.Stay, a, a, 0.06f, 0.10f, 0.4f, K.Thin, new Vector3(1.1f, len * 1.08f, 1.1f), along, K.Light(f, 0.85f, false));
                K.From(new Vector3(1.1f, len * 0.1f, 1.1f));
                K.Add(S.Column(), BigMats.Fire(true), 0f, K.Stay, a, a, 0.06f, 0.14f, 0.3f, K.Thin, new Vector3(0.36f, len * 1.05f, 0.36f), along, K.Light(f, 1f, true));
                K.From(new Vector3(0.36f, len * 0.1f, 0.36f));
                Vector3 g0 = K.G(from);
                K.Add(G.Rift(), Light, 0.03f, K.Stay, g0, g0, 0.08f, 0.5f, 0.9f, K.Fade, new Vector3(1.8f, 1f, len), Quaternion.LookRotation(flat, up), K.Light(f, 0.8f, true));
                K.From(new Vector3(1.8f, 1f, len * 0.1f));
                // The ghost wolf.
                Material lit = BigMats.Lit(f);
                Quaternion face = Quaternion.LookRotation((flat - up * 0.12f).normalized, up);
                Vector3 h0 = b - flat * 3.2f + up * 0.6f, h1 = b + flat * 1.4f + up * 0.3f;
                const float size = 2.3f;
                K.Add(G.Head(), lit, 0.03f, K.Fly, h0, h1, 0.17f, 0.10f, 0.3f, K.Shrink, Vector3.one * size, face, Color.white);
                K.From(Vector3.one * (size * 0.5f));
                Vector3 drop = face * new Vector3(0f, -0.10f, -0.30f) * size;
                K.Add(G.Jaw(), lit, 0.03f, K.Fly, h0 + drop, h1 + drop, 0.17f, 0.10f, 0.3f, K.Shrink, Vector3.one * size, face * Quaternion.Euler(32f, 0f, 0f), Color.white);
                K.From(Vector3.one * (size * 0.5f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 mane = (up * 0.6f - flat + Side(flat) * (0.5f * s)).normalized;
                    K.Add(S.Blade(), lit, 0.05f, K.Fly, h0 - flat * 0.6f, h1 - flat * 0.7f, 0.17f, 0.10f, 0.3f, K.Shrink, Vector3.one * 1.5f, Turn(mane, flat), Color.white);
                }
                K.Add(S.Ball(), Light, 0.16f, K.Stay, b, b, 0.05f, 0f, 0.25f, K.Swell, Vector3.one * 0.55f, Quaternion.identity, K.Light(f, 0.7f, true));
                K.From(Vector3.one * 0.15f);
                K.At(0.16f, K.CueGlint, f, b, Vector3.zero, 9f, 5);
                K.At(0.17f, K.CueShards, f, b, (flat + up * 0.5f) * 9f, 0.2f, 6);
                K.At(0.17f, K.CueRing, f, b, flat, 1.8f, 1);
                K.At(0.02f, K.CueMotes, f, a + way * (len * 0.5f), up * 2f, 0.16f, 6);
            }
            catch (System.Exception e) { Log.Warn("Great attack: a leg failed: " + e.Message); }
        }

        /// <summary>
        /// NIGHTFALL. 0 to 1.0 s: two wings of light rise left and right out of the ground and meet overhead as a dome of reach
        /// radius. 1.0 to 3.2 s: inside, crystal hangs and climbs slowly. 3.2 s: one scythe goes all the way round in 0.35 s,
        /// a ring of teeth follows it, and at 3.5 s the dome bursts.
        /// </summary>
        private static void Nightfall(WarFamily f, Vector3 at, Vector3 dir, float reach, float k, float big)
        {
            float shut = 1.0f * k, cut = 3.2f * k, burst = cut + 0.3f, r = reach;
            Vector3 up = Vector3.up;
            Quaternion face = Quaternion.LookRotation(dir, up);
            // Night: a dark shell outside the wings of light. The land beyond it goes black, those inside stay lit.
            K.Add(S.Ball(), BattleFx.DarkMat, 0.1f, K.Stay, at, at, shut - 0.1f, burst - shut, 0.3f, K.Fade, Vector3.one * (r * 1.3f), Quaternion.identity, new Color(0.02f, 0f, 0.06f, 0.86f));
            K.From(new Vector3(r * 1.3f, 0.5f, r * 1.3f));
            for (int s = 0; s < 2; s++)
            {
                Quaternion turned = face * Quaternion.Euler(0f, 180f * s, 0f);
                K.Add(G.HalfDome(), Light, 0.05f, K.Stay, at, at, shut - 0.05f, burst - shut, 0.4f, K.Swell, Vector3.one * r, turned * Quaternion.AngleAxis(-90f, Vector3.forward), K.Light(f, 0.8f, false));
                K.Tumble(Vector3.forward, 0.25f);
                K.Add(G.HalfDome(), Light, 0.12f, K.Stay, at, at, shut - 0.12f, burst - shut, 0.3f, K.Swell, Vector3.one * (r * 0.985f), turned * Quaternion.Euler(0f, 7.5f, 0f) * Quaternion.AngleAxis(-90f, Vector3.forward), K.Light(f, 0.35f, true));
                K.Tumble(Vector3.forward, 0.25f);
            }
            K.At(shut, K.CueRing, f, at + up * 0.2f, up, r, 2);
            K.At(shut, K.CueGlint, f, at + up * 4f, Vector3.zero, 30f, 6);
            K.At(shut, K.CueShards, f, at + up * r, Vector3.down * 4f, 0.3f, 12);
            K.Add(S.Teeth(), Light, shut, K.Stay, at, at, 0.2f, cut - shut, 0.4f, K.Fade, new Vector3(r, 1f, r), Quaternion.identity, K.Light(f, 0.7f, false));
            K.Add(G.Swirl(), Light, shut, K.Stay, at, at, 0.5f, cut - shut - 0.3f, 0.5f, K.Fade, new Vector3(r * 0.9f, 1f, r * 0.9f), Quaternion.identity, K.Light(f, 0.3f, false));
            K.Spin(up, 14f);
            // Slow time: crystal hangs in the air and climbs.
            Material stone = BigMats.Stone(f), lit = BigMats.Lit(f);
            int count = BattleFx.Calm ? 6 : 12;
            for (int i = 0; i < count; i++)
            {
                float a = i * 6.283f / count + K.Rnd(i + 31) * 0.4f, rad = r * (0.25f + 0.6f * K.Rnd(i + 41)), size = (0.9f + 1.4f * K.Rnd(i + 51)) * big;
                Vector3 foot = K.G(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad), away = (foot - at).normalized;
                K.Add(Kind(f), i % 3 == 0 ? lit : stone, shut + 0.05f * i, K.Fly, foot + up * 0.4f, foot + up * (2.5f + 3f * K.Rnd(i + 61)), cut - shut - 0.05f * i, 0.05f, 0.7f, K.Scatter, Vector3.one * size, Quaternion.Euler(i * 33f, i * 71f, 20f), Color.white);
                K.Via(away * 9f + up * 5f);
                K.Spin(new Vector3(0.3f, 1f, 0.4f), 260f);
                if (i % 3 == 0) K.At(shut + 0.4f * i * 0.3f, K.CueMotes, f, foot + up, up * 1.2f, 0.2f, 8);
            }
            // The one cut: a crescent that goes all round, sharp outside.
            Vector3 mid = at + up * 1.3f;
            K.At(Mathf.Max(0f, cut - 0.25f), K.CueInward, f, mid, up, 4f, 14);
            K.Add(G.Scythe(), Light, cut, K.Stay, mid, mid, 0.32f, 0.04f, 0.25f, K.Fade, new Vector3(r * 0.98f, 1f, r * 0.98f), face, K.Light(f, 1f, true));
            K.From(new Vector3(r * 0.2f, 1f, r * 0.2f));
            K.Spin(up, 1030f);
            K.Add(G.Scythe(), Light, cut, K.Stay, mid + up * 0.1f, mid + up * 0.1f, 0.32f, 0.04f, 0.3f, K.Fade, new Vector3(r, 1f, r), face * Quaternion.Euler(0f, 180f, 0f), K.Light(f, 0.8f, false));
            K.From(new Vector3(r * 0.2f, 1f, r * 0.2f));
            K.Spin(up, 1030f);
            PetUnleashFx.Wave(f, at, 2f, r, cut + 0.04f, 0.32f, true);
            PetUnleashFx.Cracks(f, at, r * 0.8f, cut, 0.3f, 0.9f, 0.8f);
            PetUnleashFx.ToothRing(Kind(f), stone, f, at, r * 0.95f, 18, 3.4f * big, 0.35f, cut + 0.2f, 0.14f, 0.5f, K.Sink, 77);
            K.At(cut, K.CueGlint, f, mid + up * 2f, Vector3.zero, 36f, 9);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f;
                Vector3 on = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.75f) + up * (r * 0.62f);
                K.At(burst + 0.02f * i, K.CueShards, f, on, (on - at).normalized * 6f, 0.34f, 5);
            }
            K.At(burst, K.CueMotes, f, at + up * (r * 0.5f), up * 3f, 0.26f, 24);
        }
    }
}
