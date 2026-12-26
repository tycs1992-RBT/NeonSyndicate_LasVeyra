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

        private const int KFire = 0, KBolt = 1, KPress = 2, KRide = 3, KCall = 4, KReach = 5, KFlash = 6;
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

        /// <summary>The pet joins: a thread of light runs from his hand to it, lines run together at it, and it leaves a trail in the same colour.</summary>
        internal static void PetJoins(PlayerController p, CompanionController pet, WarFamily f)
        {
            if (pet == null || !Ready()) return;
            Add(KCall, f, pet.ChestPosition, pet.ChestPosition, null, 0.1f, 0.35f, 0.9f);
            PetThread(p, pet, f, pet.ChestPosition);
        }

        /// <summary>One short flash of blades, so wide, at this place.</summary>
        internal static void Flash(Vector3 at, WarFamily f, float wide, float seconds) { Add(KFlash, f, at, at, null, 0f, seconds, wide); }

        /// <summary>Its fire flies from its mouth to a seed and lights it.</summary>
        internal static void Fire(Vector3 from, Vector3 to, WarFamily f, float wait) { Add(KFire, f, from, to, null, wait, 0.42f, 1f); }

        /// <summary>A bolt from its mouth up and down on to the spot where he lands.</summary>
        internal static void Bolt(Vector3 from, Vector3 to, WarFamily f)
        {
            Add(KBolt, f, from, to, null, 0f, 0.3f, 1f);
            BattleFx.Impact(to, Vector3.up, f, 1.5f);
            if (Crystal != null) Crystal.Grow(f, true, to, Quaternion.AngleAxis(Rnd(to.x) * 360f, Vector3.up), 1f, 0.07f, 0.5f, 0.2f);
        }

        /// <summary>A heavy slab comes down on him and holds him there; a ribbon from the pet shows whose slab it is.</summary>
        internal static void Press(Vector3 pet, Vector3 at, WarFamily f, float size)
        {
            Add(KReach, f, pet, at + Vector3.up * 0.7f, null, 0f, 0.7f, 1f);
            Add(KPress, f, at, at, null, 0f, 0.9f, size);
            BattleFx.Inward(f, at + Vector3.up * 0.5f, size, Calm ? 6 : 12, 0.2f);
            BattleFx.Impact(at, Vector3.up, f, 1.3f);
        }

        /// <summary>Its shards fly after the thrown one and circle him as he goes.</summary>
        internal static void Ride(Vector3 from, CharacterBase who, WarFamily f) { Add(KRide, f, from, from, who, 0f, HandMoveRules.FlightSeconds + 0.1f, 1f); }

        /// <summary>The shards that rode along break where he hit.</summary>
        internal static void Splinter(Vector3 at, Vector3 way, WarFamily f)
        {
            BattleFx.Shards(f, at, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.up, 9f, 55f, 0.26f, 0.55f, Calm ? 5 : 11);
            BattleFx.Impact(at, -way, f, 0.9f);
        }

        /// <summary>The burst at the end of a linked blow.</summary>
        internal static void Burst(Vector3 at, Vector3 way, WarFamily f, float size)
        {
            BattleFx.Impact(at, -way, f, size);
            BattleFx.Shards(f, at, way, 10f, 40f, 0.24f, 0.5f, Calm ? 5 : 10);
        }

        // ------------------------------------------------------------------ hand, ring, seed

        /// <summary>A crystal thorn of light: a dark one behind it, the full colour of the family, and a hot core along its lower half.</summary>
        private static void Thorn(WarFamily f, Vector3 root, Vector3 tip, float width, float a)
        {
            bool hard = f == WarFamily.Glass || f == WarFamily.Void;
            Color dark = Fade(HandFistRules.Body(f), a), full = Fade(HandFistRules.Light(f), a), hot = HandFistRules.Edge(f);
            Vector3 way = (tip - root).normalized;
            Spike(true, root - way * (width * 0.35f), tip + way * (width * 0.7f), width * 1.9f, dark, dark, hard);
            Spike(false, root, tip, width, full, full, hard);
            Spike(false, root, Vector3.Lerp(root, tip, 0.72f), width * 0.36f, Fade(hot, a), Fade(hot, a * 0.7f), true);
        }

        /// <summary>
        /// The flash of the hand that does the next move: a star of the family's blades. It is drawn a little nearer to the camera
        /// than the hand is, so his own body never hides it.
        /// </summary>
        private static void DrawHand(WarFamily f, Vector3 at, float power, float age)
        {
            if (power <= 0.01f) return;
            at += (_cam - at).normalized * 0.45f;
            int n = Calm ? 5 : 8;
            float grow = 0.35f + 0.65f * power, wide = f == WarFamily.Glass ? 0.06f : 0.1f, a = Mathf.Clamp01(power * 1.6f);
            for (int i = 0; i < n; i++)
            {
                float turn = (i + 0.5f * Rnd(i * 3.7f)) / n * 6.2832f + (age > LinkRules.FlashSeconds * 0.5f ? 0.35f : 0f);
                Vector3 way = _right * Mathf.Cos(turn) + _up * Mathf.Sin(turn);
                Vector3 root = at + way * 0.09f, tip = at + way * (0.09f + (i % 2 == 0 ? 0.43f : 0.27f) * grow);
                if (f == WarFamily.Storm) Jag(root, tip + way * 0.08f, 0.045f, HandFistRules.Light(f), HandFistRules.Body(f), a, i + Mathf.Floor(age * 20f), 3);
                else if (f == WarFamily.Void) Thorn(f, tip, root, wide, a);
                else Thorn(f, root, tip, wide, a);
            }
        }

        /// <summary>The thin ring he wears: worn round the body, open at places, and shorter as the time runs out. The side towards the player goes last.</summary>
        private static void DrawRing(WarFamily f, Vector3 at, float radius, float left, float power, float age, float thick)
        {
            if (power <= 0.01f || left <= 0f) return;
            Color light = HandFistRules.Edge(f), full = HandFistRules.Light(f), dark = HandFistRules.Body(f);
            const int n = 36;
            float turn = age * (f == WarFamily.Void ? -1.1f : 1.4f), far = (at - _cam).magnitude, w = Mathf.Clamp(far * 0.0095f, 0.05f, 0.14f) * thick;
            // Somebody far away wears a slightly larger one, or it is lost beside the player himself.
            radius *= 1f + 0.5f * Mathf.Clamp01((far - 6f) / 9f);
            // It leans so that he sees into it: the far side up when he looks down on it, the near side up when it hangs above him.
            float lean = Mathf.Clamp((at.y - _cam.y + 0.1f) / 0.35f, -1f, 1f) * 0.36f;
            Vector3 tilt = (Vector3.up + Vector3.Cross(_right, Vector3.up) * lean).normalized, x = Vector3.Cross(tilt, _right).normalized, z = Vector3.Cross(x, tilt);
            for (int i = 0; i < n; i++)
            {
                if (Mathf.Abs((i + 0.5f) / n * 2f - 1f) > left || Gap(f, i + (int)(turn * 3f))) continue;
                float a0 = i / (float)n * 6.2832f - 3.1416f, a1 = (i + 1.03f) / n * 6.2832f - 3.1416f;
                float wob = f == WarFamily.Storm ? (Rnd(i + Mathf.Floor(age * 16f)) - 0.5f) * 0.12f : 0f;
                Vector3 p0 = at + (x * Mathf.Cos(a0) + z * Mathf.Sin(a0)) * radius + tilt * wob, p1 = at + (x * Mathf.Cos(a1) + z * Mathf.Sin(a1)) * radius - tilt * wob;
                Line(true, p0, p1, w * 2.5f, w * 2.5f, Fade(dark, power), Fade(dark, power), true);
                Line(false, p0, p1, w * 1.25f, w * 1.25f, Fade(full, power), Fade(full, power), true);
                Line(false, p0, p1, w * 0.45f, w * 0.45f, Fade(light, power), Fade(light, power), true);
                // Four teeth of the family point at him.
                if (i % 9 != 4) continue;
                Vector3 there = (p0 + p1) * 0.5f, inward = (at - there).normalized;
                Thorn(f, there - inward * 0.2f, there + inward * 0.2f, 0.13f, power);
            }
        }

        private static bool Gap(WarFamily f, int i) { i = ((i % 9) + 9) % 9; return f == WarFamily.Void ? i >= 7 : i == 8; }

        /// <summary>A seed: light in the cracks round a small crystal; when the pound reaches it, it shoots up.</summary>
        private static void DrawSeed(ref SeedLight s)
        {
            float age = _now - s.Begins;
            if (age < 0f && s.Bursts < 0f) return;
            if (s.Bursts >= 0f && _now >= s.Bursts)
            {
                float b = (_now - s.Bursts) / BurstSeconds;
                if (b >= 1f) { s.On = false; return; }
                if (s.Until >= 0f)
                {
                    // The moment it goes off: once.
                    s.Until = -1f;
                    if (!_offline) SeedOff(ref s);
                }
                float up = 1f - (1f - b) * (1f - b), a = Mathf.Clamp01((1f - b) * 2.2f);
                for (int i = 0; i < 4; i++)
                {
                    float turn = s.Turn + i * 2.0944f;
                    Vector3 lean = i == 0 ? s.Up : (s.Up + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.62f).normalized;
                    float h = (i == 0 ? 2.5f : 1.55f + 0.3f * Rnd(s.Turn + i)) * up;
                    // It burns out from its foot: the thorn leaves the ground as it goes.
                    Thorn(s.F, s.At + lean * (h * b * 0.45f), s.At + lean * h, 0.3f * (1f - 0.5f * b), a);
                }
                return;
            }
            if (_now >= s.Until && s.Bursts < 0f) { s.On = false; return; }
            float rise = Mathf.Clamp01(age / 0.12f), left = s.Bursts >= 0f ? 1f : Mathf.Clamp01((s.Until - _now) / 0.3f), beat = 0.5f + 0.5f * Mathf.Sin(age * 12f + s.Turn), pw = Mathf.Min(rise, left);
            Color light = HandFistRules.Edge(s.F), full = Color.Lerp(HandFistRules.Light(s.F), light, 0.45f * beat), dark = HandFistRules.Body(s.F);
            Vector3 flat = s.At + s.Up * 0.03f;
            for (int i = 0; i < 5; i++)
            {
                float a = s.Turn + i * 1.2566f + (Rnd(s.Turn + i) - 0.5f) * 0.7f, len = 0.62f + 0.4f * Rnd(s.Turn * 2f + i);
                Vector3 way = Vector3.ProjectOnPlane(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), s.Up).normalized, side = Vector3.Cross(s.Up, way) * (0.1f + 0.03f * beat), tip = flat + way * (len * rise);
                Quad(true, flat - side * 2f, flat + side * 2f, tip + way * 0.1f, tip + way * 0.1f, Fade(dark, pw), Fade(dark, pw), Fade(dark, pw), Fade(dark, pw), Face);
                Quad(false, flat - side, flat + side, tip, tip, Fade(full, pw), Fade(full, pw), Fade(full, pw), Fade(full, pw), Face);
            }
            Thorn(s.F, flat, flat + s.Up * ((0.8f + 0.12f * beat) * rise), 0.15f, pw);
        }

        private const float BurstSeconds = 0.42f;

        /// <summary>The solid part of a seed that goes off: crystals of the family out of the ground, and splinters.</summary>
        private static void SeedOff(ref SeedLight s)
        {
            if (Crystal != null) Crystal.Grow(s.F, true, s.At, Quaternion.FromToRotation(Vector3.up, s.Up) * Quaternion.AngleAxis(s.Turn * 57f, Vector3.up), 1.6f, 0.08f, 0.55f, 0.22f);
            BattleFx.Shards(s.F, s.At + s.Up * 0.5f, s.Up, 7f, 38f, 0.2f, 0.55f, Calm ? 3 : 6);
        }

        // ------------------------------------------------------------------ drawing the pet's part

        private static bool DrawParts()
        {
            bool lives = false;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (!_parts[i].On) continue;
                lives = true;
                float t = (_now - _parts[i].Begins) / _parts[i].Life;
                if (t < 0f) continue;
                if (t >= 1f) { _parts[i].On = false; continue; }
                DrawPart(ref _parts[i], t, i);
            }
            return lives;
        }

        private static void DrawPart(ref Part p, float t, int seed)
        {
            Color hot = HandFistRules.Edge(p.F), full = HandFistRules.Light(p.F), dark = HandFistRules.Body(p.F);
            float a = 1f - t * t;
            switch (p.Kind)
            {
                case KFire:
                {
                    // A tongue of fire in an arc: it leaves the mouth, arrives, and burns on the seed.
                    const int n = 9;
                    float head = Mathf.Clamp01(t / 0.45f), tail = Mathf.Clamp01((t - 0.25f) / 0.5f), high = (p.B - p.A).magnitude * 0.16f;
                    for (int i = 0; i <= n; i++)
                    {
                        float u = Mathf.Lerp(tail, head, i / (float)n);
                        _path[i] = Vector3.Lerp(p.A, p.B, u) + Vector3.up * (4f * u * (1f - u) * high);
                    }
                    Ribbon(true, n, 0.1f, 0.5f, Fade(dark, a), Fade(dark, a));
                    Ribbon(false, n, 0.05f, 0.28f, Fade(full, a), Fade(full, a));
                    Ribbon(false, n, 0.01f, 0.1f, Fade(hot, a), Fade(hot, a));
                    if (head < 1f) break;
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = seed + i * 1.6f, h = (0.8f + 0.9f * Rnd(seed * 3f + i)) * a;
                        Vector3 foot = p.B + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.22f;
                        Thorn(p.F, foot, foot + Vector3.up * h + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (0.2f * h), 0.26f, a);
                    }
                    break;
                }
                case KBolt:
                {
                    // Up from the mouth, then straight down on to the spot, twice as wide.
                    Vector3 top = Vector3.Lerp(p.A, p.B, 0.7f) + Vector3.up * 5.5f;
                    float beat = Mathf.Floor(t * 7f), on = a * (Rnd(beat * 5.1f) > 0.2f ? 1f : 0.35f);
                    Jag(p.A, top, 0.1f, full, dark, on, seed + beat, 7);
                    Jag(top, p.B, 0.22f, full, dark, on, seed + beat + 9f, 7);
                    break;
                }
                case KPress:
                {
                    // Four black slabs fold in over him from all sides and stay for a moment.
                    float down = Mathf.Clamp01(t / 0.13f), r = p.Size * 0.55f;
                    down *= down;
                    a = 1f - Mathf.Clamp01((t - 0.72f) / 0.28f);
                    for (int i = 0; i < 4; i++)
                    {
                        float turn = i * 1.5708f + 0.5f, half = r * 0.72f, thin = r * 0.3f;
                        Vector3 o = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), side = new Vector3(-o.z, 0f, o.x);
                        Vector3 foot = p.A + o * r, lip = p.A + o * Mathf.Lerp(r * 1.7f, r * 0.12f, down) + Vector3.up * Mathf.Lerp(3f, 1.25f, down);
                        Color ink = Fade(dark, a);
                        Quad(true, foot - side * half, foot + side * half, lip + side * thin, lip - side * thin, ink, ink, ink, ink, Face);
                        Line(false, foot - side * half, lip - side * thin, 0.1f, 0.07f, Fade(full, a), Fade(full, a), true);
                        Line(false, foot + side * half, lip + side * thin, 0.1f, 0.07f, Fade(full, a), Fade(full, a), true);
                        Line(false, lip - side * thin, lip + side * thin, 0.09f, 0.09f, Fade(hot, a), Fade(hot, a), true);
                        // A crack of light down the middle of every slab.
                        Line(false, Vector3.Lerp(foot, lip, 0.12f) + o * 0.02f, Vector3.Lerp(foot, lip, 0.8f) + side * (thin * 0.4f) + o * 0.02f, 0.02f, 0.07f, Fade(full, a), Fade(hot, a), true);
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
                    int n = Calm ? 3 : 6;
                    for (int i = 0; i < n; i++)
                    {
                        float turn = i * 6.2832f / n + t * 9f;
                        Vector3 o = new Vector3(Mathf.Cos(turn), 0.35f * Mathf.Sin(turn * 2f + i), Mathf.Sin(turn)), way = new Vector3(-o.z, 0.25f, o.x);
                        Vector3 mid = Vector3.Lerp(p.A, at + o * 1.05f, reach);
                        Thorn(p.F, mid - way * 0.55f, mid + way * 0.7f, 0.2f, a);
                    }
                    break;
                }
                case KFlash:
                {
                    // All of it in the first moment: a star of blades, every other one shorter.
                    int n = Calm ? 6 : 11;
                    float grow = Mathf.Clamp01(0.8f + t);
                    for (int i = 0; i < n; i++)
                    {
                        float turn = (i + 0.4f * Rnd(i * 3.1f + seed)) / n * 6.2832f, far = p.Size * 0.5f * ((i & 1) == 0 ? 1f : 0.66f) * grow;
                        Vector3 way = _right * Mathf.Cos(turn) + _up * Mathf.Sin(turn);
                        Thorn(p.F, p.A + way * (0.05f * p.Size), p.A + way * far, 0.17f * p.Size, a);
                    }
                    break;
                }
                case KReach:
                    DrawRibbon(p.F, p.A, p.B, Mathf.Clamp01((t - 0.55f) / 0.45f), Mathf.Clamp01(t / 0.18f), 1f, t * p.Life);
                    break;
                default:
                {
                    float near = Mathf.Lerp(1.5f, 0.55f, Mathf.Clamp01(t * 1.6f)) * p.Size;
                    for (int i = 0; i < 6; i++)
                    {
                        float turn = i * 1.0472f + 0.3f;
                        Vector3 way = _right * Mathf.Cos(turn) + _up * Mathf.Sin(turn);
                        Thorn(p.F, p.A + way * (near + 0.5f), p.A + way * near, 0.1f, a);
                    }
                    break;
                }
            }
        }

        private static readonly Vector3[] _path = new Vector3[24];

        /// <summary>A band along the path that turns its flat side to the camera, without a seam between its pieces, and closes to a point in front.</summary>
        private static void Ribbon(bool dark, int n, float from, float to, Color ca, Color cb)
        {
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                Vector3 along = _path[Mathf.Min(n, i + 1)] - _path[Mathf.Max(0, i - 1)], side = Vector3.Cross(along, _path[i] - _cam);
                side = side.sqrMagnitude < 1e-8f ? last : side.normalized * 0.72f;
                if (i > 0)
                {
                    float k0 = (i - 1) / (float)n, k1 = i / (float)n, w0 = Mathf.Lerp(from, to, k0) * Mathf.Sqrt(Mathf.Clamp01((1f - k0) * 3f)), w1 = Mathf.Lerp(from, to, k1) * Mathf.Sqrt(Mathf.Clamp01((1f - k1) * 3f));
                    Quad(dark, _path[i - 1] - last * w0, _path[i - 1] + last * w0, _path[i] + side * w1, _path[i] - side * w1, Color.Lerp(ca, cb, k0), Color.Lerp(ca, cb, k0), Color.Lerp(ca, cb, k1), Color.Lerp(ca, cb, k1), Strip);
                }
                last = side;
            }
        }

        /// <summary>A forked line of lightning: a dark edge, the full colour, and a thin hot thread inside.</summary>
        private static void Jag(Vector3 from, Vector3 to, float width, Color full, Color dark, float a, float seed, int n)
        {
            Vector3 last = from, side = Vector3.Cross(to - from, from - _cam).normalized;
            Color hot = HandFistRules.Edge(WarFamily.Storm);
            float len = (to - from).magnitude;
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)n);
                if (i < n) p += side * ((Rnd(seed * 7.3f + i) - 0.5f) * len * (n < 5 ? 0.3f : 0.16f));
                Line(true, last, p, width * 2.3f, width * 2.3f, Fade(dark, a), Fade(dark, a), true);
                Line(false, last, p, width, width, Fade(full, a), Fade(full, a), true);
                Line(false, last, p, width * 0.38f, width * 0.38f, Fade(hot, a), Fade(hot, a), true);
                if (n > 5 && (i == 3 || i == 5)) Line(false, p, p + (to - from) * 0.13f + side * (len * (i == 3 ? 0.12f : -0.12f)), width * 0.6f, 0.01f, Fade(full, a), Fade(full, a), true);
                last = p;
            }
        }
    }
}
