using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shapes of the link signs: the flash of the hand, the ring round the target, the glowing seeds, and the pet's part (the
    /// fire that lights the seeds, the bolt, the slab that holds him down, the shards that ride along). Every family speaks in its
    /// own shapes: ember in rough plates, storm in forks, void in slabs that fold inwards, glass in long thin blades.
    /// </summary>
    public static partial class LinkSign
    {
        private struct Part
        {
            public bool On;
            public int Kind;
            public WarFamily F;
            public Vector3 A, B;
            public CharacterBase Who;
            public float Begins, Life, Size;
        }

        private const int KFire = 0, KBolt = 1, KPress = 2, KRide = 3, KCall = 4;
        private static readonly Part[] _parts = new Part[24];
        private static int _partNext;

        private static void ResetParts()
        {
            for (int i = 0; i < _parts.Length; i++) _parts[i] = new Part();
            _partNext = 0;
        }

        private static void Add(int kind, WarFamily f, Vector3 a, Vector3 b, CharacterBase who, float wait, float life, float size)
        {
            if (!Ready()) return;
            _parts[_partNext] = new Part { On = true, Kind = kind, F = f, A = a, B = b, Who = who, Begins = Time.time + wait, Life = life, Size = size };
            _partNext = (_partNext + 1) % _parts.Length;
            Wake();
        }

        // ------------------------------------------------------------------ the pet's part

        /// <summary>The pet joins: three short lines run together at it, so the eye finds it.</summary>
        internal static void PetJoins(Vector3 at, WarFamily f) { Add(KCall, f, at, at, null, 0f, 0.35f, 0.9f); }

        /// <summary>Its fire flies from its mouth to a seed and lights it.</summary>
        internal static void Fire(Vector3 from, Vector3 to, WarFamily f, float wait) { Add(KFire, f, from, to, null, wait, 0.42f, 1f); }

        /// <summary>A bolt from its mouth up and down on to the spot where he lands.</summary>
        internal static void Bolt(Vector3 from, Vector3 to, WarFamily f)
        {
            Add(KBolt, f, from, to, null, 0f, 0.3f, 1f);
            BattleFx.Impact(to, Vector3.up, f, 1.5f);
            if (Crystal != null) Crystal.Grow(f, true, to, Quaternion.AngleAxis(Rnd(to.x) * 360f, Vector3.up), 1f, 0.07f, 0.5f, 0.2f);
        }

        /// <summary>A heavy slab comes down on him and holds him there.</summary>
        internal static void Press(Vector3 at, WarFamily f, float size)
        {
            Add(KPress, f, at, at, null, 0f, 0.9f, size);
            BattleFx.Inward(f, at + Vector3.up * 0.5f, size, BattleFx.Calm ? 6 : 12, 0.2f);
            BattleFx.Impact(at, Vector3.up, f, 1.3f);
        }

        /// <summary>Its shards fly after the thrown one and circle him as he goes.</summary>
        internal static void Ride(Vector3 from, CharacterBase who, WarFamily f) { Add(KRide, f, from, from, who, 0f, HandMoveRules.FlightSeconds + 0.1f, 1f); }

        /// <summary>The shards that rode along break where he hit.</summary>
        internal static void Splinter(Vector3 at, Vector3 way, WarFamily f)
        {
            BattleFx.Shards(f, at, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.up, 9f, 55f, 0.26f, 0.55f, BattleFx.Calm ? 5 : 11);
            BattleFx.Impact(at, -way, f, 0.9f);
        }

        /// <summary>The burst at the end of a linked blow.</summary>
        internal static void Burst(Vector3 at, Vector3 way, WarFamily f, float size)
        {
            BattleFx.Impact(at, -way, f, size);
            BattleFx.Shards(f, at, way, 10f, 40f, 0.24f, 0.5f, BattleFx.Calm ? 5 : 10);
        }

        // ------------------------------------------------------------------ hand, ring, seed

        /// <summary>The flash of the hand that does the next move: a star of the family's blades with a dark edge.</summary>
        private static void DrawHand(WarFamily f, Vector3 at, float power, float age)
        {
            if (power <= 0.01f) return;
            Color light = HandFistRules.Light(f), body = HandFistRules.Body(f), edge = HandFistRules.Edge(f);
            int n = BattleFx.Calm ? 5 : 8;
            bool hard = f == WarFamily.Glass || f == WarFamily.Void;
            float grow = 0.35f + 0.65f * power, wide = f == WarFamily.Glass ? 0.05f : f == WarFamily.Storm ? 0.045f : 0.085f;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f * Rnd(i * 3.7f)) / n * 6.2832f + (age > LinkRules.FlashSeconds * 0.5f ? 0.35f : 0f);
                Vector3 way = _right * Mathf.Cos(a) + _up * Mathf.Sin(a);
                float len = (i % 2 == 0 ? 0.46f : 0.29f) * grow;
                Vector3 root = at + way * 0.07f, tip = at + way * (0.07f + len);
                if (f == WarFamily.Void) { Vector3 t = root; root = tip; tip = t; }
                Spike(true, root, tip + (tip - root).normalized * 0.05f, wide * 2.1f, Fade(edge, power), Fade(edge, power * 0.85f), hard);
                if (f == WarFamily.Storm)
                {
                    Vector3 knee = Vector3.Lerp(root, tip, 0.5f) + Vector3.Cross(way, (at - _cam).normalized) * (i % 2 == 0 ? 0.07f : -0.07f);
                    Line(false, root, knee, wide, wide * 0.8f, Fade(light, power), Fade(light, power), true);
                    Line(false, knee, tip, wide * 0.8f, 0.01f, Fade(light, power), Fade(body, power), true);
                }
                else Spike(false, root, tip, wide, Fade(light, power), Fade(body, power), hard);
            }
        }

        /// <summary>The thin ring he wears: worn round the body, open at places, and shorter as the time runs out.</summary>
        private static void DrawRing(WarFamily f, Vector3 at, float radius, float left, float power, float age, float thick)
        {
            if (power <= 0.01f || left <= 0f) return;
            Color light = HandFistRules.Light(f), body = HandFistRules.Body(f), edge = HandFistRules.Edge(f);
            const int n = 36;
            float turn = age * (f == WarFamily.Void ? -1.1f : 1.4f), far = (at - _cam).magnitude, w = Mathf.Clamp(far * 0.0085f, 0.045f, 0.12f) * thick;
            Vector3 tilt = Quaternion.AngleAxis(16f, _right) * Vector3.up, x = Vector3.Cross(tilt, _right).normalized, z = Vector3.Cross(x, tilt);
            // The time that is left is read from the front: the ring opens at the side of the camera last.
            for (int i = 0; i < n; i++)
            {
                float mid = Mathf.Abs((i + 0.5f) / n * 2f - 1f);
                if (mid > left) continue;
                if (Gap(f, i + (int)(turn * 3f))) continue;
                float a0 = i / (float)n * 6.2832f - 3.1416f, a1 = (i + 1.03f) / n * 6.2832f - 3.1416f;
                float wob = f == WarFamily.Storm ? (Rnd(i + Mathf.Floor(age * 16f)) - 0.5f) * 0.12f : 0f;
                Vector3 p0 = at + (x * -Mathf.Cos(a0) + z * Mathf.Sin(a0)) * radius + tilt * wob, p1 = at + (x * -Mathf.Cos(a1) + z * Mathf.Sin(a1)) * radius - tilt * wob;
                Line(true, p0, p1, w * 2.4f, w * 2.4f, Fade(edge, power * 0.9f), Fade(edge, power * 0.9f), true);
                Line(false, p0, p1, w, w, Fade(light, power), Fade(light, power), true);
                if (i % 9 != 4) continue;
                // Four small teeth of the family point at him.
                Vector3 mitte = (p0 + p1) * 0.5f, inward = (at - mitte).normalized;
                Spike(true, mitte - inward * 0.2f, mitte + inward * 0.22f, 0.2f, Fade(edge, power), Fade(edge, power), true);
                Spike(false, mitte - inward * 0.15f, mitte + inward * 0.17f, 0.11f, Fade(light, power), Fade(body, power), f != WarFamily.Ember);
            }
        }

        private static bool Gap(WarFamily f, int i) { i = ((i % 9) + 9) % 9; return f == WarFamily.Void ? i >= 7 : i == 8; }

        /// <summary>A seed: light in the cracks round a small crystal; when the pound reaches it, it shoots up.</summary>
        private static void DrawSeed(ref SeedLight s)
        {
            float age = Time.time - s.Begins;
            if (age < 0f && s.Bursts < 0f) return;
            Color light = HandFistRules.Light(s.F), body = HandFistRules.Body(s.F), edge = HandFistRules.Edge(s.F);
            bool hard = s.F == WarFamily.Glass || s.F == WarFamily.Void;
            if (s.Bursts >= 0f && Time.time >= s.Bursts)
            {
                float b = (Time.time - s.Bursts) / 0.34f;
                if (b >= 1f) { s.On = false; return; }
                if (s.Until >= 0f)
                {
                    // The moment it goes off: once.
                    s.Until = -1f;
                    if (Crystal != null) Crystal.Grow(s.F, true, s.At, Quaternion.FromToRotation(Vector3.up, s.Up) * Quaternion.AngleAxis(s.Turn * 57f, Vector3.up), 1.5f, 0.08f, 0.55f, 0.22f);
                    BattleFx.Shards(s.F, s.At + s.Up * 0.5f, s.Up, 7f, 38f, 0.2f, 0.55f, BattleFx.Calm ? 3 : 6);
                }
                float up = 1f - (1f - b) * (1f - b), a = 1f - b * b;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 lean = (s.Up + new Vector3(Mathf.Cos(s.Turn + i * 2.1f), 0f, Mathf.Sin(s.Turn + i * 2.1f)) * 0.42f).normalized;
                    float h = (i == 0 ? 2.3f : 1.5f) * up;
                    Spike(true, s.At, s.At + lean * (h + 0.12f), 0.5f, Fade(edge, a), Fade(edge, a * 0.8f), hard);
                    Spike(false, s.At, s.At + lean * h, 0.26f, Fade(light, a), Fade(body, a), hard);
                }
                return;
            }
            if (Time.time >= s.Until && s.Bursts < 0f) { s.On = false; return; }
            float rise = Mathf.Clamp01(age / 0.12f), left = Mathf.Clamp01((s.Until - Time.time) / 0.4f), beat = 0.72f + 0.28f * Mathf.Sin(age * 11f + s.Turn), pw = Mathf.Min(rise, Mathf.Max(left, s.Bursts >= 0f ? 1f : 0f)) * beat;
            Vector3 flat = s.At + s.Up * 0.03f;
            for (int i = 0; i < 4; i++)
            {
                float a = s.Turn + i * 1.5708f + (Rnd(s.Turn + i) - 0.5f) * 0.7f, len = 0.5f + 0.32f * Rnd(s.Turn * 2f + i);
                Vector3 way = Vector3.ProjectOnPlane(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), s.Up).normalized, side = Vector3.Cross(s.Up, way) * 0.075f, tip = flat + way * (len * rise);
                Quad(true, flat - side * 2f, flat + side * 2f, tip + way * 0.08f, tip, Fade(edge, pw), Fade(edge, pw), Fade(edge, 0f), Fade(edge, 0f), Face);
                Quad(false, flat - side, flat + side, tip, tip, Fade(light, pw), Fade(light, pw), Fade(body, pw * 0.6f), Fade(body, pw * 0.6f), Face);
            }
            Spike(true, flat, flat + s.Up * (0.86f * rise), 0.22f, Fade(edge, pw * 0.8f), Fade(edge, pw * 0.6f), hard);
            Spike(false, flat, flat + s.Up * (0.78f * rise), 0.1f, Fade(light, pw), Fade(body, pw * 0.8f), hard);
        }

        // ------------------------------------------------------------------ drawing the pet's part

        private static bool DrawParts()
        {
            bool lives = false;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (!_parts[i].On) continue;
                lives = true;
                float t = (Time.time - _parts[i].Begins) / _parts[i].Life;
                if (t < 0f) continue;
                if (t >= 1f) { _parts[i].On = false; continue; }
                DrawPart(ref _parts[i], t, i);
            }
            return lives;
        }

        private static void DrawPart(ref Part p, float t, int seed)
        {
            Color light = HandFistRules.Light(p.F), body = HandFistRules.Body(p.F), edge = HandFistRules.Edge(p.F);
            float a = 1f - t * t;
            switch (p.Kind)
            {
                case KFire:
                {
                    // A tongue of fire in an arc: it leaves the mouth, arrives, and burns on the seed.
                    const int n = 9;
                    float head = Mathf.Clamp01(t / 0.45f), tail = Mathf.Clamp01((t - 0.25f) / 0.5f), high = (p.B - p.A).magnitude * 0.16f;
                    for (int i = 0; i < n; i++)
                    {
                        float u0 = Mathf.Lerp(tail, head, i / (float)n), u1 = Mathf.Lerp(tail, head, (i + 1) / (float)n);
                        Vector3 q0 = Vector3.Lerp(p.A, p.B, u0) + Vector3.up * (4f * u0 * (1f - u0) * high), q1 = Vector3.Lerp(p.A, p.B, u1) + Vector3.up * (4f * u1 * (1f - u1) * high);
                        float w0 = 0.07f + 0.2f * (i / (float)n), w1 = 0.07f + 0.2f * ((i + 1) / (float)n);
                        Line(true, q0, q1, w0 * 2f, w1 * 2f, Fade(edge, a), Fade(edge, a), false);
                        Line(false, q0, q1, w0, w1, Fade(body, a), Fade(light, a), false);
                    }
                    if (head < 1f) break;
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = seed + i * 1.6f, h = (0.7f + 0.8f * Rnd(seed * 3f + i)) * a;
                        Vector3 foot = p.B + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.22f;
                        Spike(true, foot, foot + Vector3.up * (h + 0.15f), 0.42f, Fade(edge, a), Fade(edge, 0f), false);
                        Spike(false, foot, foot + Vector3.up * h, 0.26f, Fade(light, a), Fade(body, a * 0.7f), false);
                    }
                    break;
                }
                case KBolt:
                {
                    // Up from the mouth, then straight down on to the spot, twice as wide.
                    Vector3 top = Vector3.Lerp(p.A, p.B, 0.7f) + Vector3.up * 5.5f;
                    float beat = Mathf.Floor(t * 7f), on = a * (Rnd(beat * 5.1f) > 0.2f ? 1f : 0.35f);
                    Jag(p.A, top, 0.09f, light, edge, on, seed + beat);
                    Jag(top, p.B, 0.2f, light, edge, on, seed + beat + 9f);
                    break;
                }
                case KPress:
                {
                    // Two dark slabs fold down over him and stay for a moment.
                    float down = Mathf.Clamp01(t / 0.13f), s = p.Size * 0.5f;
                    down *= down;
                    a = 1f - Mathf.Clamp01((t - 0.7f) / 0.3f);
                    for (int i = 0; i < 3; i++)
                    {
                        float turn = i * 2.0944f + 0.4f;
                        Vector3 o = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), side = new Vector3(-o.z, 0f, o.x);
                        Vector3 foot = p.A + o * s, lip = p.A + o * Mathf.Lerp(s * 1.5f, s * 0.1f, down) + Vector3.up * Mathf.Lerp(2.6f, 0.55f, down);
                        Quad(true, foot - side * (s * 0.8f), foot + side * (s * 0.8f), lip + side * (s * 0.42f), lip - side * (s * 0.42f), Fade(edge, a), Fade(edge, a), Fade(edge, a), Fade(edge, a), Face);
                        Line(false, foot - side * (s * 0.8f), lip - side * (s * 0.42f), 0.07f, 0.05f, Fade(body, a), Fade(light, a), true);
                        Line(false, foot + side * (s * 0.8f), lip + side * (s * 0.42f), 0.07f, 0.05f, Fade(body, a), Fade(light, a), true);
                        Line(false, lip - side * (s * 0.42f), lip + side * (s * 0.42f), 0.06f, 0.06f, Fade(light, a), Fade(light, a), true);
                    }
                    break;
                }
                case KRide:
                {
                    // Five blades catch him up and circle him.
                    Vector3 at = p.Who != null ? p.Who.ChestPosition : p.B;
                    p.B = at;
                    float reach = Mathf.Clamp01(t / 0.16f);
                    reach = reach * reach * (3f - 2f * reach);
                    a = 1f - Mathf.Clamp01((t - 0.85f) / 0.15f);
                    int n = BattleFx.Calm ? 3 : 6;
                    for (int i = 0; i < n; i++)
                    {
                        float turn = i * 6.2832f / n + t * 9f;
                        Vector3 o = new Vector3(Mathf.Cos(turn), 0.35f * Mathf.Sin(turn * 2f + i), Mathf.Sin(turn)), way = new Vector3(-o.z, 0.25f, o.x);
                        Vector3 mid = Vector3.Lerp(p.A, at + o * 0.95f, reach);
                        Spike(true, mid - way * 0.42f, mid + way * 0.5f, 0.24f, Fade(edge, a), Fade(edge, a), true);
                        Spike(false, mid - way * 0.36f, mid + way * 0.42f, 0.13f, Fade(light, a), Fade(body, a), true);
                    }
                    break;
                }
                default:
                {
                    float near = Mathf.Lerp(1.5f, 0.55f, Mathf.Clamp01(t * 1.6f)) * p.Size;
                    for (int i = 0; i < 6; i++)
                    {
                        float turn = i * 1.0472f + 0.3f;
                        Vector3 way = _right * Mathf.Cos(turn) + _up * Mathf.Sin(turn);
                        Spike(true, p.A + way * (near + 0.5f), p.A + way * (near - 0.05f), 0.15f, Fade(edge, a), Fade(edge, a), true);
                        Spike(false, p.A + way * (near + 0.44f), p.A + way * near, 0.075f, Fade(body, a), Fade(light, a), true);
                    }
                    break;
                }
            }
        }

        /// <summary>A forked line of lightning with a dark edge.</summary>
        private static void Jag(Vector3 from, Vector3 to, float width, Color light, Color edge, float a, float seed)
        {
            const int n = 7;
            Vector3 last = from, side = Vector3.Cross(to - from, from - _cam).normalized;
            float len = (to - from).magnitude;
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)n);
                if (i < n) p += side * ((Rnd(seed * 7.3f + i) - 0.5f) * len * 0.16f);
                Line(true, last, p, width * 2.2f, width * 2.2f, Fade(edge, a * 0.9f), Fade(edge, a * 0.9f), true);
                Line(false, last, p, width, width, Fade(light, a), Fade(light, a), true);
                if (i == 3 || i == 5) Line(false, p, p + (to - from) * 0.13f + side * (len * (i == 3 ? 0.12f : -0.12f)), width * 0.6f, 0.01f, Fade(light, a), Fade(light, a), true);
                last = p;
            }
        }
    }
}
