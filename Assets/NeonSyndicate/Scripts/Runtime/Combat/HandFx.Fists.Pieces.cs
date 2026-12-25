using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pieces the fist moves are made of, and how each is drawn in its family: chips that fly and fall, streaks, things
    /// that are pulled inward, hard lines, lightning, the wave that runs over the ground, the crack, the dark disc of the
    /// Void, stones that hang, panes of glass, the flare of a hand and tongues of fire.
    /// </summary>
    public static partial class HandFx
    {
        // ------------------------------------------------------------------ making pieces

        private static void FsChip(WarFamily f, Vector3 at, Vector3 v, float size, float life, float delay, bool dark, float grav, float drag, float floor)
        {
            int i = NewFistPiece(KChip, f, life, delay);
            if (i < 0) return;
            Vector3 u = FistDir(), w = Vector3.Cross(u, FistDir()).normalized;
            // Glass splinters are long and thin, coal is a lump, Void a slab.
            float slim = f == WarFamily.Glass ? 0.22f : f == WarFamily.Storm ? 0.3f : f == WarFamily.Void ? 0.8f : 0.6f;
            _fist[i].P = at; _fist[i].V = v; _fist[i].U = u * size; _fist[i].W = w * (size * slim); _fist[i].Home = FistDir() * (f == WarFamily.Void ? 2f : 9f);
            _fist[i].Grav = grav; _fist[i].Drag = drag; _fist[i].Floor = floor; _fist[i].Dark = dark;
            _fist[i].C0 = dark ? HandFistRules.Body(f) : HandFistRules.Edge(f); _fist[i].C1 = dark ? HandFistRules.Body(f) : HandFistRules.Light(f);
        }

        private static void FsStreak(WarFamily f, Vector3 at, Vector3 v, float length, float width, float life, float delay, float grav, float drag, Color c, bool dark)
        {
            int i = NewFistPiece(KStreak, f, life, delay);
            if (i < 0) return;
            _fist[i].P = at; _fist[i].V = v; _fist[i].A = length; _fist[i].B = width; _fist[i].Grav = grav; _fist[i].Drag = drag; _fist[i].C0 = c; _fist[i].Dark = dark;
        }

        private static void FsInward(WarFamily f, Vector3 centre, Vector3 from, float radius, float length, float width, float life, float delay)
        {
            int i = NewFistPiece(KIn, f, life, delay);
            if (i < 0) return;
            _fist[i].Home = centre; _fist[i].U = from.normalized; _fist[i].A = radius; _fist[i].B = length; _fist[i].C = width;
        }

        private static void FsLine(WarFamily f, Vector3 a, Vector3 b, float width, float under, float life, float delay, Color c)
        {
            int i = NewFistPiece(KLine, f, life, delay);
            if (i < 0) return;
            _fist[i].P = a; _fist[i].U = b - a; _fist[i].A = width; _fist[i].B = under; _fist[i].C0 = c;
        }

        private static void FsBolt(WarFamily f, Vector3 a, Vector3 b, float width, float wild, float life, float delay, int segs)
        {
            int i = NewFistPiece(KBolt, f, life, delay);
            if (i < 0) return;
            _fist[i].P = a; _fist[i].Home = b; _fist[i].A = width; _fist[i].B = wild; _fist[i].C = Mathf.Clamp(segs, 2, 8);
        }

        private static void FsWave(WarFamily f, Vector3 at, Vector3 u, Vector3 w, Vector3 v, float from, float to, float thick, float life, float delay)
        {
            int i = NewFistPiece(KWave, f, life, delay);
            if (i < 0) return;
            _fist[i].P = at; _fist[i].U = u; _fist[i].W = w; _fist[i].V = v; _fist[i].A = from; _fist[i].B = to; _fist[i].C = thick;
        }

        private static void FsCrack(WarFamily f, Vector3 from, Vector3 run, Vector3 normal, float width, float life, float delay)
        {
            int i = NewFistPiece(KCrack, f, life, delay);
            if (i < 0) return;
            _fist[i].P = from; _fist[i].U = run; _fist[i].W = normal; _fist[i].C = width;
        }

        private static void FsDisc(WarFamily f, Vector3 at, Vector3 normal, float radius, float life, float delay)
        {
            int i = NewFistPiece(KDisc, f, life, delay);
            if (i < 0) return;
            Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            _fist[i].P = at; _fist[i].U = u; _fist[i].W = Vector3.Cross(normal, u); _fist[i].B = radius;
        }

        private static void FsFloat(WarFamily f, Vector3 ground, float high, float half, float life, float delay)
        {
            int i = NewFistPiece(KFloat, f, life, delay);
            if (i < 0) return;
            Vector3 u = FistDir();
            _fist[i].Home = ground; _fist[i].A = high; _fist[i].B = half; _fist[i].U = u; _fist[i].W = Vector3.Cross(u, FistDir()).normalized;
        }

        private static void FsPane(WarFamily f, Vector3 at, Vector3 halfWide, Vector3 halfHigh, float life, float delay)
        {
            int i = NewFistPiece(KPane, f, life, delay);
            if (i < 0) return;
            _fist[i].P = at; _fist[i].U = halfWide; _fist[i].W = halfHigh;
        }

        /// <summary>The flare of a hand: a small burst of fine rays, never wider than an arm is long.</summary>
        private static void FsFlare(WarFamily f, Vector3 at, float size, float life, float delay, Color c)
        {
            size = Mathf.Min(0.75f, size * 0.62f);
            int i = NewFistPiece(KFlare, f, life, delay);
            if (i < 0) return;
            _fist[i].P = at; _fist[i].A = size; _fist[i].C0 = c;
        }

        private static void FsFlame(Vector3 foot, Vector3 rise, float half, float life, float delay)
        {
            int i = NewFistPiece(KFlame, WarFamily.Ember, life, delay);
            if (i < 0) return;
            _fist[i].P = foot; _fist[i].U = rise; _fist[i].A = half; _fist[i].B = FistRnd() * 6.28f;
        }

        /// <summary>The fire of the Void: a tongue of night with a thin violet heart.</summary>
        private static void FsNight(Vector3 foot, Vector3 rise, float half, float life, float delay)
        {
            int i = NewFistPiece(KFlame, WarFamily.Void, life, delay);
            if (i < 0) return;
            _fist[i].P = foot; _fist[i].U = rise; _fist[i].A = half; _fist[i].B = FistRnd() * 6.28f;
        }

        /// <summary>What flies when a crystal breaks out of the ground, in the family's own way.</summary>
        private static void FsErupt(WarFamily f, Vector3 at, Vector3 lean, float height, bool fire)
        {
            bool calm = BattleFx.Calm;
            float floor = at.y + 0.02f;
            switch (f)
            {
                case WarFamily.Ember:
                    for (int k = HandFistRules.Count(4, calm); k > 0; k--) FsChip(f, at + Vector3.up * 0.2f, (lean * 2f + FistDir()).normalized * FistRnd(4f, 8f), FistRnd(0.07f, 0.15f), 0.9f, 0f, true, 16f, 0.4f, floor);
                    for (int k = HandFistRules.Count(3, calm); k > 0; k--) FsStreak(f, at + Vector3.up * 0.3f, (Vector3.up * 2f + FistDir()).normalized * FistRnd(3f, 7f), 0.22f, 0.035f, 0.8f, 0f, 11f, 0.6f, HandFistRules.Edge(f), false);
                    if (fire) FsFlame(at, lean * (height * 1.15f), height * 0.2f, 0.5f, 0f);
                    break;
                case WarFamily.Storm:
                    for (int k = HandFistRules.Count(2, calm); k > 0; k--)
                    {
                        Vector3 tip = at + lean * height;
                        FsBolt(f, tip, tip + (FistDir() + Vector3.up * 0.4f) * FistRnd(0.7f, 1.3f), 0.03f, 0.12f, 0.16f, 0.02f * k, 4);
                    }
                    break;
                case WarFamily.Void:
                    for (int k = HandFistRules.Count(2, calm); k > 0; k--) FsInward(f, at + Vector3.up * (height * 0.5f), FistDir() + Vector3.up * 0.3f, FistRnd(0.9f, 1.5f), 0.5f, 0.05f, 0.2f, 0f);
                    break;
                default:
                    for (int k = HandFistRules.Count(3, calm); k > 0; k--)
                    {
                        Vector3 d = (lean + FistDir() * 0.8f).normalized;
                        FsStreak(f, at + lean * (height * 0.6f), d * FistRnd(9f, 15f), 0.45f, 0.022f, 0.28f, 0f, 0f, 1.5f, HandFistRules.Edge(f), false);
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ drawing pieces

        private static void DrawFistPiece(ref FistPiece p, float dt)
        {
            float t = p.Age / p.Life, fall = HandFistRules.Fall(t);
            Color light = HandFistRules.Light(p.F), edge = HandFistRules.Edge(p.F), body = HandFistRules.Body(p.F);
            switch (p.Kind)
            {
                case KChip:
                {
                    p.V.y -= p.Grav * dt;
                    p.V *= Mathf.Max(0f, 1f - p.Drag * dt);
                    p.P += p.V * dt;
                    if (p.P.y < p.Floor) { p.P.y = p.Floor; p.V = Vector3.zero; p.Home = Vector3.zero; }
                    if (p.Home.sqrMagnitude > 0.001f)
                    {
                        float su = p.U.magnitude, sw = p.W.magnitude;
                        p.U = (p.U + Vector3.Cross(p.Home, p.U) * dt).normalized * su;
                        p.W = (p.W + Vector3.Cross(p.Home, p.W) * dt).normalized * sw;
                    }
                    float a = 1f - t * t;
                    Vector3 tip = p.P + p.U, l = p.P - p.U * 0.6f + p.W, r = p.P - p.U * 0.6f - p.W;
                    if (p.Dark)
                    {
                        // A dark lump with one hot edge: it reads against the sky and against the night.
                        FistTri(true, tip, l, r, FsFade(body, a), FsFade(body, a), FsFade(body, a));
                        FistLine(false, tip, l, 0.012f + p.U.magnitude * 0.12f, 0.006f, FsFade(edge, a * (1f - t)), FsFade(light, a * (1f - t) * 0.7f));
                    }
                    else FistTri(false, tip, l, r, FsFade(p.C0, a), FsFade(p.C1, a * 0.55f), FsFade(p.C1, a * 0.8f));
                    break;
                }
                case KStreak:
                {
                    p.V.y -= p.Grav * dt;
                    p.V *= Mathf.Max(0f, 1f - p.Drag * dt);
                    p.P += p.V * dt;
                    float speed = p.V.magnitude;
                    if (speed < 0.05f) break;
                    Vector3 dir = p.V / speed;
                    float len = p.A * Mathf.Min(1f, 0.3f + speed * 0.1f);
                    FistLine(p.Dark, p.P - dir * len, p.P, 0f, p.B, FsFade(p.C0, 0f), FsFade(p.C0, 1f - t));
                    break;
                }
                case KIn:
                {
                    // Pulled in: slow at the rim, fast at the heart.
                    float r = Mathf.Lerp(p.A, 0.03f, t * t), back = r + p.B * (1f - 0.6f * t);
                    Vector3 head = p.Home + p.U * r, tail = p.Home + p.U * back;
                    bool blackFirst = p.F == WarFamily.Void || p.F == WarFamily.Ember;
                    if (blackFirst) FistLine(true, tail, head, 0f, p.C, FsFade(body, 0.2f), FsFade(body, 0.95f));
                    FistLine(false, tail, head, 0f, p.C * (blackFirst ? 0.3f : 0.7f), FsFade(light, 0f), FsFade(blackFirst ? light : edge, 0.5f + 0.5f * t));
                    break;
                }
                case KLine:
                {
                    float grown = Mathf.Clamp01(t / 0.15f);
                    Vector3 b = p.P + p.U * grown;
                    if (p.B > 0f) FistLine(true, p.P, b, p.B, p.B * 0.4f, FsFade(body, 0.9f * (1f - t)), FsFade(body, 0.7f * (1f - t)));
                    FistLine(false, p.P, b, p.A, p.A * 0.25f, FsFade(p.C0, fall), FsFade(p.C0, fall * 0.8f));
                    break;
                }
                case KBolt:
                {
                    int seed = p.Seed + (int)(p.Age / Reseed) * 131;
                    float a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                    FistJag(p.P, p.Home, p.A * 2.6f, p.B, seed, (int)p.C, FsFade(light, a * (p.A > 0.04f ? 0.4f : 0.55f)), FsFade(light, a * 0.35f));
                    FistJag(p.P, p.Home, p.A, p.B, seed, (int)p.C, FsFade(edge, a), FsFade(edge, a * 0.9f));
                    break;
                }
                case KWave: DrawFistWave(ref p, t, dt); break;
                case KCrack: DrawFistCrack(ref p, t); break;
                case KDisc:
                {
                    // It opens fast, holds, and closes to nothing: a hole, never a glow.
                    float r = p.B * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), 0.55f);
                    const int Sides = 14;
                    Vector3 prev = p.P + p.U * r;
                    for (int k = 1; k <= Sides; k++)
                    {
                        float a = k * 6.2832f / Sides;
                        Vector3 next = p.P + (p.U * Mathf.Cos(a) + p.W * Mathf.Sin(a)) * r;
                        FistTri(true, p.P, prev, next, FsFade(body, 0.96f), FsFade(body, 0.9f), FsFade(body, 0.9f));
                        // Its rim is three open arcs that turn: a closed ring would be an enemy's sign.
                        if ((k + p.Seed) % 5 < 3) FistFlat(false, prev, next, Vector3.Cross(p.U, p.W), 0.05f, 0.05f, FsFade(light, 0.9f), FsFade(edge, 0.9f));
                        prev = next;
                    }
                    break;
                }
                case KFloat:
                {
                    // It rises in a fifth of a second, hangs, and drops in the last sixth.
                    float up = t < 0.2f ? 1f - (1f - t / 0.2f) * (1f - t / 0.2f) : t > 0.84f ? 1f - (t - 0.84f) / 0.16f * ((t - 0.84f) / 0.16f) : 1f;
                    Vector3 at = p.Home + Vector3.up * (p.A * up + 0.05f * Mathf.Sin(p.Age * 5f + p.Seed));
                    Vector3 u = p.U * p.B, w = p.W * (p.B * 0.7f), n = Vector3.Cross(p.U, p.W) * (p.B * 0.5f);
                    FistQuad(true, at - u - w, at + u - w, at + u + w, at - u + w, body, body, body, body);
                    FistQuad(true, at - u - w, at - u + w, at + n, at + n, body, body, body, body);
                    FistLine(false, at + u - w, at + u + w, 0.02f, 0.02f, FsFade(light, 0.85f), FsFade(edge, 0.85f));
                    FistLine(false, at - u + w, at + u + w, 0.014f, 0.014f, FsFade(light, 0.5f), FsFade(light, 0.7f));
                    break;
                }
                case KPane:
                {
                    float grown = Mathf.Clamp01(t / 0.12f), a = t > 0.8f ? 1f - (t - 0.8f) / 0.2f : 1f;
                    Vector3 u = p.U * grown, w = p.W * grown;
                    Vector3 c0 = p.P - u - w, c1 = p.P + u - w, c2 = p.P + u + w * 1.25f, c3 = p.P - u + w;
                    Color clear = FsFade(light, 0.22f * a), deep = FsFade(body, 0.35f * a), rim = FsFade(edge, a);
                    FistQuad(true, c0, c1, c2, c3, deep, FsFade(deep, 0.1f), deep, FsFade(deep, 0.15f));
                    FistQuad(false, c0, c1, c2, c3, clear, FsFade(clear, 0.05f), FsFade(clear, 0.4f * a), FsFade(clear, 0.08f));
                    FistLine(false, c0, c1, 0.02f, 0.02f, rim, rim); FistLine(false, c1, c2, 0.02f, 0.02f, rim, rim);
                    FistLine(false, c2, c3, 0.02f, 0.02f, rim, rim); FistLine(false, c3, c0, 0.02f, 0.02f, rim, rim);
                    // One glint that runs across it: glass, not a sign.
                    FistLine(false, Vector3.Lerp(c0, c1, 0.25f + 0.5f * t), Vector3.Lerp(c3, c2, 0.4f + 0.5f * t), 0.03f, 0.008f, FsFade(edge, 0.7f * a), FsFade(edge, 0f));
                    break;
                }
                case KFlare:
                {
                    // Fine rays of unequal length: the hand flares, it never glows as a ball and never stands there as a cross.
                    float s = p.A * (0.65f + 0.35f * (1f - t)), a = 1f - t;
                    _hard = false;
                    for (int k = 0; k < 9; k++)
                    {
                        float an = (k + 0.8f * BattleSounds.Jit(p.Seed, k)) * 0.6981f, high = BattleSounds.Jit(p.Seed, k + 11), len = s * (0.25f + 0.75f * high * high);
                        Vector3 d = _fistCamRight * Mathf.Cos(an) + _fistCamUp * Mathf.Sin(an);
                        FistBlade(false, p.P + d * (len * 0.1f), d * len, 0.012f + len * 0.09f, FsFade(p.C0, a), FsFade(p.C0, a * 0.5f));
                    }
                    break;
                }
                default:
                {
                    // A fire: smoke behind it, three tongues that sway in their own time, a hot heart at the foot.
                    float grown = Mathf.Clamp01(t / 0.18f), a = t > 0.55f ? 1f - (t - 0.55f) / 0.45f : 1f;
                    Vector3 side = Vector3.Cross(p.U, _fistCam - p.P).normalized * p.A;
                    // It stands on the floor with its own soft foot. Sunk into it, the floor cut it off along a straight line.
                    Vector3 foot = p.P - p.U.normalized * 0.05f;
                    if (p.F == WarFamily.Void)
                    {
                        float bend = Mathf.Sin(p.Age * 9f + p.B);
                        FistBlade(true, foot, p.U * grown + side * (0.5f * bend), p.A * 3f, FsFade(body, a), FsFade(body, 0.95f * a));
                        FistBlade(true, foot, p.U * (grown * 0.7f) - side * (0.6f * bend), p.A * 3.4f, FsFade(body, a), FsFade(body, 0.8f * a));
                        FistBlade(false, foot, p.U * (grown * 0.92f) + side * (0.5f * bend), p.A * 0.9f, FsFade(edge, a), FsFade(light, a));
                        break;
                    }
                    FistBlade(true, foot, p.U * (grown * 1.2f), p.A * 3.4f, FsFade(body, 0.6f * a), FsFade(body, 0.25f * a));
                    for (int k = -1; k <= 1; k++)
                    {
                        float sway = Mathf.Sin(p.Age * (10f + 3f * k) + p.B + k * 2f), high = k == 0 ? 1.1f : 0.68f + 0.14f * sway;
                        FistBlade(false, foot + side * (0.6f * k), p.U * (grown * high) + side * (0.45f * k + 0.5f * sway), p.A * (k == 0 ? 2.5f : 1.9f), FsFade(light, a), FsFade(light, 0.9f * a));
                    }
                    for (int k = -1; k <= 1; k += 2) FistBlade(false, foot + side * (1.1f * k), p.U * (grown * 0.34f) + side * (0.3f * k), p.A * 1.7f, FsFade(light, a), FsFade(light, 0.9f * a));
                    FistBlade(false, foot, p.U * (grown * 0.5f), p.A * 1.6f, FsFade(edge, a), FsFade(light, a));
                    break;
                }
            }
        }

        /// <summary>
        /// The wave that runs outward, always open: Ember arcs of teeth of slag, Storm runs of zigzag, Void three black crescents
        /// that turn, Glass single straight blades.
        /// </summary>
        private static void DrawFistWave(ref FistPiece p, float t, float dt)
        {
            p.P += p.V * dt;
            float r = HandFistRules.Wave(p.A, p.B, t), a = 1f - t * t, thick = p.C * (1f - 0.5f * t);
            Vector3 n = Vector3.Cross(p.W, p.U);
            Color light = HandFistRules.Light(p.F), edge = HandFistRules.Edge(p.F), body = HandFistRules.Body(p.F);
            int sides = p.F == WarFamily.Glass ? 8 : p.F == WarFamily.Storm ? 26 : p.F == WarFamily.Void ? 16 : 20;
            int seed = p.F == WarFamily.Storm ? p.Seed + (int)(p.Age / Reseed) * 71 : p.Seed;
            Vector3 prev = Vector3.zero, prevDir = Vector3.zero;
            for (int k = 0; k <= sides; k++)
            {
                int j = k % sides;
                float ang = j * 6.2832f / sides + (p.Seed % 100) * 0.01f + (p.F == WarFamily.Void ? p.Age * 2.5f : 0f);
                Vector3 dir = p.U * Mathf.Cos(ang) + p.W * Mathf.Sin(ang);
                float jit = p.F == WarFamily.Storm ? 1f + 0.16f * (BattleSounds.Jit(seed, j) - 0.5f) * ((j & 1) == 0 ? 2f : -2f) : p.F == WarFamily.Ember ? 1f + 0.08f * (BattleSounds.Jit(seed, j) - 0.5f) : p.F == WarFamily.Void ? 0.86f + 0.13f * (k / 5 % 3) : 1f;
                Vector3 at = p.P + dir * (r * jit);
                if (k > 0 && !HandFistRules.Gap(p.F, k))
                {
                    switch (p.F)
                    {
                        case WarFamily.Ember:
                        {
                            // Slag: a dark band, a glowing seam on its inner side and a tooth that stands on every piece.
                            FistQuad(true, prev - prevDir * thick, prev + prevDir * (thick * 0.3f), at + dir * (thick * 0.3f), at - dir * thick, FsFade(body, 0.4f * a), FsFade(body, 0.9f * a), FsFade(body, 0.9f * a), FsFade(body, 0.4f * a), Strip);
                            FistFlat(false, prev - prevDir * (thick * 0.3f), at - dir * (thick * 0.3f), n, thick * 0.28f, thick * 0.28f, FsFade(light, a), FsFade(edge, a));
                            float high = thick * (0.9f + 1.4f * BattleSounds.Jit(p.Seed, j + 40)) * (1f - t);
                            Vector3 midp = (prev + at) * 0.5f;
                            FistBlade(false, midp - n * (high * 0.15f), n * (high * 1.7f) + dir * (high * 0.7f), (at - prev).magnitude * 1.3f, FsFade(light, a), FsFade(light, 0.85f * a));
                            break;
                        }
                        case WarFamily.Storm:
                            FistFlat(false, prev, at, n, thick * 0.5f, thick * 0.5f, FsFade(light, 0.6f * a), FsFade(light, 0.6f * a));
                            FistFlat(false, prev, at, n, thick * 0.16f, thick * 0.16f, FsFade(edge, a), FsFade(edge, a));
                            if ((j & 3) == 0) FistLine(false, at, at + n * (thick * 3f * BattleSounds.Jit(seed, j + 9)) + dir * (thick * 1.5f), thick * 0.14f, 0f, FsFade(edge, a), FsFade(light, 0f));
                            break;
                        case WarFamily.Void:
                            FistQuad(true, prev - prevDir * (thick * 1.8f), prev, at, at - dir * (thick * 1.8f), FsFade(body, 0f), FsFade(body, 0.95f * a), FsFade(body, 0.95f * a), FsFade(body, 0f));
                            FistFlat(false, prev, at, n, thick * 0.2f, thick * 0.2f, FsFade(light, a), FsFade(edge, a));
                            break;
                        default:
                            FistQuad(false, prev - prevDir * (thick * 1.2f), prev, at, at - dir * (thick * 1.2f), FsFade(light, 0f), FsFade(light, 0.45f * a), FsFade(light, 0.45f * a), FsFade(light, 0f));
                            Vector3 b0 = Vector3.Lerp(prev, at, HandFistRules.BladeGap), b1 = Vector3.Lerp(at, prev, HandFistRules.BladeGap);
                            FistFlat(true, b0, b1, n, thick * 0.9f, thick * 0.3f, FsFade(body, 0.85f * a), FsFade(body, 0.85f * a));
                            FistFlat(false, b0, b1, n, thick * 0.16f, thick * 0.05f, FsFade(edge, a), FsFade(edge, a));
                            // A blade stands on every corner and points outward.
                            FistTri(false, at - prevDir * (thick * 0.3f), at + prevDir * (thick * 0.3f), at + dir * (thick * 2.2f) + n * (thick * 2.6f * (1f - t)), FsFade(light, 0.5f * a), FsFade(light, 0.5f * a), FsFade(edge, a));
                            break;
                    }
                }
                prev = at;
                prevDir = dir;
            }
        }

        /// <summary>The crack that runs along the ground: Ember a glowing seam, Storm ground lightning, Void a black cut, Glass a straight split with kinks.</summary>
        private static void DrawFistCrack(ref FistPiece p, float t)
        {
            float head = Mathf.Clamp01(t / 0.3f), a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f, length = p.U.magnitude;
            if (length < 0.01f) return;
            Vector3 dir = p.U / length, side = Vector3.Cross(p.W, dir).normalized;
            Color light = HandFistRules.Light(p.F), edge = HandFistRules.Edge(p.F), body = HandFistRules.Body(p.F);
            int segs = p.F == WarFamily.Glass ? 8 : 12;
            int seed = p.F == WarFamily.Storm ? p.Seed + (int)(p.Age / Reseed) * 53 : p.Seed;
            float wild = p.F == WarFamily.Ember ? 0.32f : p.F == WarFamily.Storm ? 0.45f : p.F == WarFamily.Void ? 0.16f : 0.26f;
            Vector3 prev = p.P;
            float before = p.C;
            for (int k = 1; k <= segs; k++)
            {
                float u = k / (float)segs;
                if (u > head + 0.001f) break;
                Vector3 at = p.P + dir * (length * u) + side * ((BattleSounds.Jit(seed, k) - 0.5f) * 2f * wild * (k == segs ? 0f : 1f));
                // It breaks open broad and ends in a hair, no two pieces are equally wide, and every second one sends a twig to the side.
                float w = p.C * (1f - 0.93f * u) * (0.55f + 0.9f * BattleSounds.Jit(p.Seed, k + 50));
                if (p.F != WarFamily.Storm)
                {
                    FistFlat(true, prev, at, p.W, before * 2.1f, w * 2.1f, FsFade(body, 0.9f * a), FsFade(body, 0.9f * a));
                    if ((k & 1) == 1 && k < segs)
                    {
                        Vector3 twig = at + (dir * 0.8f + side * (3f * (BattleSounds.Jit(p.Seed, k + 70) - 0.5f))).normalized * (length * 0.17f * (1f - 0.5f * u));
                        FistFlat(true, at, twig, p.W, w * 1.7f, 0.01f, FsFade(body, 0.85f * a), FsFade(body, 0.6f * a));
                        if (p.F != WarFamily.Void) FistFlat(false, at, twig, p.W, w * 0.7f, 0.004f, FsFade(light, 0.9f * a), FsFade(light, 0.5f * a));
                    }
                }
                if (p.F == WarFamily.Void) { FistFlat(false, prev + side * w, at + side * w, p.W, w * 0.25f, w * 0.25f, FsFade(light, a), FsFade(edge, a)); }
                else
                {
                    FistFlat(false, prev, at, p.W, before * (p.F == WarFamily.Storm ? 1.6f : 1f), w, FsFade(light, a * (p.F == WarFamily.Storm ? 0.55f : 1f)), FsFade(light, a * 0.8f));
                    FistFlat(false, prev, at, p.W, before * 0.35f, w * 0.35f, FsFade(edge, a), FsFade(edge, a));
                }
                if (p.F == WarFamily.Storm && (k & 1) == 0) FistLine(false, at, at + p.W * (0.5f + 0.8f * BattleSounds.Jit(seed, k + 20)) + side * (BattleSounds.Jit(seed, k + 30) - 0.5f), w * 0.5f, 0f, FsFade(edge, a), FsFade(light, 0f));
                prev = at;
                before = w;
            }
        }
    }
}
