using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The palm blast and the shard volley in the four families, drawn from their age alone. Ember roars forward and falls,
    /// Storm forks from five fingertips and jumps, Void runs back to the hand, Glass is a pane that stands and breaks.
    /// </summary>
    public static partial class HandFx
    {
        private static void DrawPalmAct(ref PAct a)
        {
            WarFamily f = a.F;
            float u = Mathf.Clamp01(a.Age / a.T), since = a.Age - a.T;
            Vector3 head = a.A + a.X * (a.Rad * u);
            // The hand flares before anything leaves it.
            if (a.Age < 0.09f) Star(a.A, 0.42f * a.Wide, 5, a.Seed, Al(Core(f), 1f - a.Age / 0.09f));
            switch (f)
            {
                case WarFamily.Ember: PalmEmber(ref a, head, u, since); break;
                case WarFamily.Storm: PalmStorm(ref a, head, u, since); break;
                case WarFamily.Void: PalmVoid(ref a, head, u, since); break;
                default: PalmGlass(ref a, head, u, since); break;
            }
            // A small palm leads the way, so the shape is there even before the echo hand is drawn.
            if (since < 0f && f != WarFamily.Glass) HandPrint(f, head, a.S, Vector3.up, HandPalmRules.PalmSize * a.Wide, 0.15f, 0f, a.Left, 0.95f);
            // The hard frame: the print of the palm where it stopped, then a fast fall.
            if (since >= 0f && since < 0.24f)
            {
                float k = HandPalmRules.Fall(since, 0.24f), size = (a.Struck ? 2.0f : 1.4f) * a.Wide * (1f + since * 1.2f);
                HandPrint(f, a.B, a.S, Vector3.up, size, 0.3f, 0f, a.Left, k);
                if (HandPalmRules.Rim(a.Rarity)) Cut(a.B, size * (0.62f + since * 2.5f), 0.07f, 0.785f + since, Al(Rare(a.Rarity), k));
                int ring = HandPalmRules.RingShards(a.Rarity);
                for (int n = 0; n < ring; n++)
                {
                    float an = n * 6.2832f / ring + since * 5f;
                    Vector3 d = a.S * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an);
                    Sliver(false, a.B + d * (size * 0.75f + since * 3f), d, 0.22f, 0.07f, Al(Rare(a.Rarity), k), Al(Core(f), k));
                }
            }
        }

        /// <summary>A short roaring stream of fire behind the burning palm; coal between the flames; the embers fall down again.</summary>
        private static void PalmEmber(ref PAct a, Vector3 head, float u, float since)
        {
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.4f);
            float tail = since < 0f ? Mathf.Max(0f, u - 0.55f) : Mathf.Lerp(Mathf.Max(0f, 1f - 0.55f), 1f, Mathf.Clamp01(since / 0.25f));
            int n = HandPalmRules.Amount(26, a.Calm);
            Color body = Body(a.F), core = Core(a.F), dk = Dusk(a.F);
            for (int i = 0; i < n; i++)
            {
                float s = HandPalmRules.Loop(PH(a.Seed, i) + _pClock * 3.2f);
                float w = Mathf.Lerp(0.10f, 0.42f, s) * a.Wide;
                Vector3 p = a.A + a.X * (a.Rad * Mathf.Lerp(tail, u, s))
                    + a.S * ((PH(a.Seed, i + 50) - 0.5f) * 2f * w) + Vector3.up * ((PH(a.Seed, i + 90) - 0.5f) * 2f * w + (1f - s) * 0.25f);
                if (i % 4 == 3) { Chunk(p, 0.11f + 0.08f * PH(a.Seed, i + 3), a.Seed + i, Al(dk, k), Al(core, k)); continue; }
                Vector3 d = Norm(a.X + Vector3.up * (0.25f + 0.5f * (1f - s)), a.X);
                float len = (0.55f + 0.7f * PH(a.Seed, i + 20)) * (0.6f + 0.6f * s);
                Sliver(true, p - d * 0.08f, d, len * 1.7f, 0.46f * a.Wide, Al(dk, k * 0.7f), Al(dk, k * 0.35f));
                Sliver(false, p, d, len * 1.5f, 0.32f * a.Wide, Al(i % 2 == 0 ? body : core, k), Al(core, k));
            }
            if (since < 0f) return;
            // Embers and coal chips fall down again.
            int m = HandPalmRules.Amount(12, a.Calm);
            for (int i = 0; i < m; i++)
            {
                Vector3 v = (a.S * (PH(a.Seed, i + 200) - 0.5f) * 2f + Vector3.up * (0.4f + PH(a.Seed, i + 220)) + a.X * (PH(a.Seed, i + 240) - 0.2f)) * 3.4f;
                Vector3 p = a.B + v * since + Vector3.down * (9f * since * since);
                Sliver(false, p, Norm(v + Vector3.down * (18f * since), Vector3.down), 0.26f, 0.07f, Al(body, k), Al(core, k));
            }
        }

        /// <summary>Five bolts from five fingertips that join on the palm; where it lands the charge jumps to two more.</summary>
        private static void PalmStorm(ref PAct a, Vector3 head, float u, float since)
        {
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.22f);
            Color c = Al(Core(a.F), k), body = Al(Body(a.F), k);
            if (k > 0.01f)
            {
                Vector3 from = since < 0f ? a.A + a.X * (a.Rad * Mathf.Max(0f, u - 0.6f)) : Vector3.Lerp(a.A + a.X * (a.Rad * 0.4f), a.B, Mathf.Clamp01(since / 0.15f));
                int bolts = a.Calm ? 3 : 5;
                for (int j = 0; j < bolts; j++)
                {
                    float o = (j - (bolts - 1) * 0.5f);
                    Vector3 tip = from + a.S * (o * 0.22f * a.Wide) + Vector3.up * (0.34f - Mathf.Abs(o) * 0.09f) * a.Wide;
                    Fork(a.F, tip, head, 0.045f * a.Wide, 0.30f, a.Seed + j * 13, 6, j == bolts / 2 ? c : body);
                }
            }
            if (since < 0f || !a.Struck || since > 0.3f) return;
            float kj = HandPalmRules.Fall(since, 0.3f);
            for (int j = 0; j < 2; j++)
            {
                Vector3 to = a.B + a.S * ((j == 0 ? 2.6f : -2.2f)) + a.X * (1.2f - j * 0.7f) + Vector3.down * 0.35f;
                Fork(a.F, a.B, to, 0.05f, 0.45f, a.Seed + 70 + j, 7, Al(Core(a.F), kj));
                Star(to, 0.5f, 4, a.Seed + j, Al(Body(a.F), kj));
            }
        }

        /// <summary>An open hand that pulls: a dark heart with a violet rim, and every line runs BACK to him; stones hang, then drop.</summary>
        private static void PalmVoid(ref PAct a, Vector3 head, float u, float since)
        {
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.4f);
            Color dk = Dusk(a.F), rim = Body(a.F), hot = Core(a.F);
            Vector3 heart = since < 0f ? head : Vector3.Lerp(a.B, a.A, Mathf.Clamp01(since / 0.4f) * 0.25f);
            float r = 0.42f * a.Wide * (since < 0f ? 1f : 1f - Mathf.Clamp01(since / 0.3f));
            if (r > 0.02f)
            {
                Disc(true, heart, r, a.Seed, Al(dk, 0.96f));
                Ring(false, heart, r, 0.06f * a.Wide, 12, -_pClock * 5f, Al(rim, k));
            }
            int n = HandPalmRules.Amount(14, a.Calm);
            for (int i = 0; i < n; i++)
            {
                // s runs from the heart (0) back to his hand (1).
                float s = HandPalmRules.Loop(PH(a.Seed, i) + _pClock * 2.6f);
                float off = (1f - s) * 0.7f * a.Wide;
                Vector3 o = (a.S * (PH(a.Seed, i + 30) - 0.5f) + Vector3.up * (PH(a.Seed, i + 60) - 0.5f)) * (2f * off);
                Vector3 p0 = Vector3.Lerp(heart, a.A, s) + o, p1 = Vector3.Lerp(heart, a.A, Mathf.Min(1f, s + 0.10f)) + o * 0.8f;
                PLine(true, p0, p1, 0.10f, 0.05f, Al(dk, k * 0.95f), Al(dk, k * 0.95f));
                PLine(false, p0, p1, 0.035f, 0.015f, Al(rim, k), Al(hot, k));
            }
            int stones = HandPalmRules.Amount(5, a.Calm);
            for (int i = 0; i < stones; i++)
            {
                float at = (i + 0.6f) / (stones + 0.5f);
                if (at > u) continue;
                Vector3 p = a.A + a.X * (a.Rad * at) + a.S * ((PH(a.Seed, i + 120) - 0.5f) * 1.2f) + Vector3.up * (0.25f * Mathf.Sin(_pClock * 3f + i));
                if (since > 0.1f) p += Vector3.down * (9f * (since - 0.1f) * (since - 0.1f));
                Chunk(p, 0.13f + 0.07f * PH(a.Seed, i + 130), a.Seed + i * 5, Al(dk, 0.96f * Mathf.Clamp01(k * 3f)), Al(rim, k));
            }
            // After the pull the dark lets go: broken arcs fly outward.
            if (since >= 0.28f) Arcs(a.B, (since - 0.28f) * 7f * a.Wide, 0.16f, 5, a.Seed + since * 4f, Al(rim, HandPalmRules.Fall(since - 0.28f, 0.2f)));
        }

        /// <summary>A pane the size of a door flies, cuts, stands for a second and a half where it stopped, and breaks.</summary>
        private static void PalmGlass(ref PAct a, Vector3 head, float u, float since)
        {
            float w = HandPalmRules.PaneWide, h = HandPalmRules.PaneHigh;
            float stand = HandPalmRules.PaneSeconds;
            if (since < stand)
            {
                Vector3 mid = since < 0f ? head : new Vector3(a.B.x, Mathf.Max(a.B.y, a.G0 + h * 0.5f), a.B.z);
                float flash = since < 0f ? 0.9f : 0.75f + 0.25f * HandPalmRules.Fall(since, 0.25f);
                float grow = Mathf.Clamp01(a.Age / 0.06f);
                Pane(a.F, mid, a.S, Vector3.up, w * grow, h * grow, since < 0f ? 0.30f : 0.22f + 0.3f * HandPalmRules.Fall(since, 0.2f), flash);
                if (since < 0f)
                {
                    // Four straight cuts behind its corners: it flies as a blade.
                    for (int c = 0; c < 4; c++)
                    {
                        Vector3 corner = mid + a.S * ((c % 2 == 0 ? -0.5f : 0.5f) * w) + Vector3.up * ((c < 2 ? -0.5f : 0.4f) * h);
                        PEdged(a.F, corner, corner - a.X * Mathf.Min(3f, a.Rad * u), 0.03f, Al(Core(a.F), 0.9f), Al(Body(a.F), 0f));
                    }
                }
                else if (since > stand - 0.25f)
                {
                    // Cracks run over it before it goes.
                    float cr = (since - (stand - 0.25f)) / 0.25f;
                    for (int c = 0; c < 5; c++)
                    {
                        Vector3 p0 = mid + a.S * ((PH(a.Seed, c) - 0.5f) * w * 0.3f) + Vector3.up * ((PH(a.Seed, c + 9) - 0.5f) * h * 0.3f);
                        Vector3 p1 = mid + a.S * ((PH(a.Seed, c + 20) - 0.5f) * w) + Vector3.up * ((PH(a.Seed, c + 29) - 0.5f) * h);
                        PLine(false, p0, Vector3.Lerp(p0, p1, cr), 0.03f, 0.012f, Al(Core(a.F), 1f), Al(Core(a.F), 1f));
                    }
                }
                return;
            }
            // It breaks: splinters fly out of its plane and ring.
            float t = since - stand, k = HandPalmRules.Fall(t, 0.3f);
            Vector3 centre = new Vector3(a.B.x, Mathf.Max(a.B.y, a.G0 + h * 0.5f), a.B.z);
            int n = HandPalmRules.Amount(18, a.Calm);
            for (int i = 0; i < n; i++)
            {
                Vector3 start = centre + a.S * ((PH(a.Seed, i) - 0.5f) * w) + Vector3.up * ((PH(a.Seed, i + 40) - 0.5f) * h);
                Vector3 v = Norm(a.S * (PH(a.Seed, i + 80) - 0.5f) + Vector3.up * (PH(a.Seed, i + 120) - 0.3f) + a.X * (PH(a.Seed, i + 160) - 0.5f) * 0.8f, Vector3.up);
                Vector3 p = start + v * (t * 7f) + Vector3.down * (6f * t * t);
                Sliver(true, p - v * 0.03f, v, 0.50f, 0.11f, Al(Dusk(a.F), k * 0.8f), Al(Dusk(a.F), k * 0.4f));
                Sliver(false, p, v, 0.44f, 0.06f, Al(Body(a.F), k), Al(Core(a.F), k));
            }
        }

        // ------------------------------------------------------------------ the shards of the volley

        private static void DrawShard(ref PShard s)
        {
            float u = HandPalmRules.Flight(s.Age, s.Delay, s.Fly);
            if (u < 0f) return;
            Vector3 d = s.B - s.A;
            float dist = d.magnitude;
            if (dist < 0.01f) return;
            d /= dist;
            float stuck = (s.Age - s.Delay - s.Fly), go = stuck - HandPalmRules.StickSeconds;
            float kGo = go <= 0f ? 1f : HandPalmRules.Fall(go, HandPalmRules.GoSeconds);
            Color body = Body(s.F), core = Core(s.F), dk = Dusk(s.F);
            Vector3 side = Across(s.A, d);
            float uc = Mathf.Clamp01(u), run = dist * uc + 0.15f;
            switch (s.F)
            {
                case WarFamily.Ember:
                {
                    // A coal that flies in a low arc with fire behind it, sticks, glows faster and faster, then bursts.
                    Vector3 p = s.A + d * (dist * uc) + Vector3.up * (Mathf.Sin(uc * 3.1416f) * dist * 0.06f);
                    if (go <= 0f)
                    {
                        float pulse = stuck <= 0f ? 1f : 0.55f + 0.45f * Mathf.Sin(stuck * stuck * 90f);
                        if (stuck <= 0f) { Sliver(true, p, -d, Mathf.Min(run, 2.3f), 0.52f, Al(dk, 0.7f), Al(dk, 0f)); Sliver(false, p, -d, Mathf.Min(run, 2.0f), 0.36f, Al(core, 1f), Al(body, 0.15f)); }
                        Chunk(p, 0.28f, s.Seed, Al(dk, 1f), Al(core, pulse));
                        if (stuck > 0f) Sliver(false, p, Vector3.up, 0.45f + 0.6f * pulse, 0.26f, Al(body, 0.95f), Al(core, 0.95f));
                    }
                    else
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 v = Norm(side * (PH(s.Seed, i) - 0.5f) * 2f + Vector3.up * (0.2f + PH(s.Seed, i + 9)) - d * (PH(s.Seed, i + 19) - 0.3f), Vector3.up);
                            Sliver(false, p + v * (go * HandPalmRules.EmberBurst / HandPalmRules.GoSeconds * 0.7f), v, 0.5f, 0.14f, Al(body, kGo), Al(core, kGo));
                        }
                        if (go < 0.05f) Star(p, HandPalmRules.EmberBurst * 0.6f, 6, s.Seed, Al(core, 1f));
                    }
                    break;
                }
                case WarFamily.Storm:
                {
                    // A fork that seeks: it bends towards its end, sits there as a knot of arcs, and is gone at once.
                    Vector3 bend = side * ((PH(s.Seed, 1) - 0.5f) * dist * 0.35f) + Vector3.up * ((PH(s.Seed, 2) - 0.3f) * dist * 0.15f);
                    Vector3 p = s.A + d * (dist * uc) + bend * Mathf.Sin(uc * 3.1416f);
                    if (stuck <= 0f)
                    {
                        float back = Mathf.Max(0f, uc - 0.35f);
                        Vector3 q = s.A + d * (dist * back) + bend * Mathf.Sin(back * 3.1416f);
                        Fork(s.F, q, p, 0.085f, 0.18f, s.Seed, 4, Al(core, 1f));
                    }
                    else if (go <= 0f)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 v = Norm(side * (PH(s.Seed + (int)(_pClock * 24f), i) - 0.5f) + Vector3.up * (PH(s.Seed + (int)(_pClock * 24f), i + 5) - 0.5f), Vector3.up);
                            Fork(s.F, p - v * 0.62f, p + v * 0.62f, 0.07f, 0.18f, s.Seed + i, 3, Al(i == 0 ? core : body, 1f));
                        }
                    }
                    else Fork(s.F, p, p + Vector3.up * (1.2f * (1f - kGo) + 0.3f), 0.03f, 0.15f, s.Seed, 4, Al(core, kGo));
                    break;
                }
                case WarFamily.Void:
                {
                    // A dark splinter that curves in from the side, hangs and drags, then folds into nothing.
                    Vector3 bend = side * ((PH(s.Seed, 1) < 0.5f ? -1f : 1f) * dist * 0.22f);
                    Vector3 p = s.A + d * (dist * uc) + bend * Mathf.Sin(uc * 3.1416f);
                    float r = 0.3f * (go <= 0f ? 1f : kGo);
                    if (stuck <= 0f)
                    {
                        float back = Mathf.Max(0f, uc - 0.12f);
                        Vector3 was = s.A + d * (dist * back) + bend * Mathf.Sin(back * 3.1416f), way = Norm(p - was, d);
                        float len = Mathf.Min(run, 1.5f);
                        Sliver(true, p, -way, len, 0.56f, Al(dk, 0.98f), Al(dk, 0.85f));
                        Vector3 wing = Across(p, way) * 0.28f, mid = p - way * (len * 0.3f), tail = p - way * len;
                        PLine(false, p, mid + wing, 0.05f, 0.075f, Al(core, 1f), Al(body, 1f)); PLine(false, mid + wing, tail, 0.075f, 0.01f, Al(body, 1f), Al(body, 0.4f));
                        PLine(false, p, mid - wing, 0.05f, 0.075f, Al(core, 1f), Al(body, 1f)); PLine(false, mid - wing, tail, 0.075f, 0.01f, Al(body, 1f), Al(body, 0.4f));
                    }
                    else
                    {
                        Chunk(p, r * 1.15f, s.Seed, Al(dk, 0.98f), Al(body, 1f));
                        Arcs(p, r * 1.5f, 0.07f, 3, -_pClock * 7f + s.Seed, Al(body, go <= 0f ? 1f : kGo));
                    }
                    if (stuck > 0f && go <= 0f)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float l = HandPalmRules.Loop(PH(s.Seed, i) + _pClock * 3f);
                            float an = PH(s.Seed, i + 10) * 6.2832f;
                            Vector3 v = side * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an);
                            PLine(false, p + v * (r + (1f - l) * 0.5f), p + v * (r + (1f - l) * 0.5f + 0.16f), 0.012f, 0.035f, Al(core, 1f), Al(body, 0.6f));
                        }
                    }
                    break;
                }
                default:
                {
                    // A needle: straight, thin, it pins and rings, then snaps into three splinters.
                    Vector3 p = s.A + d * (dist * uc);
                    if (go <= 0f)
                    {
                        if (stuck <= 0f)
                        {
                            float len = Mathf.Min(run, 2.0f);
                            PLine(true, p - d * len, p, 0.24f, 0.05f, Al(dk, 0.9f), Al(dk, 0.9f));
                            PLine(false, p - d * len, p, 0.12f, 0.015f, Al(body, 0.95f), Al(core, 1f));
                        }
                        else
                        {
                            // It stands slanted out of what it pinned.
                            Vector3 out0 = Norm(-d + Vector3.up * (0.5f + 0.6f * PH(s.Seed, 4)) + side * (PH(s.Seed, 5) - 0.5f), Vector3.up);
                            Sliver(true, p, out0, 1.42f, 0.34f, Al(dk, 0.9f), Al(dk, 0.7f));
                            Sliver(false, p, out0, 1.3f, 0.20f, Al(body, 1f), Al(core, 1f));
                        }
                        if (stuck > 0f && stuck < 0.12f) Star(p, 0.3f, 4, s.Seed, Al(core, 1f - stuck / 0.12f));
                    }
                    else
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 v = Norm(-d + side * (i - 1) * 0.9f + Vector3.up * (0.3f + PH(s.Seed, i)), Vector3.up);
                            Sliver(false, p + v * (go * 6f), v, 0.3f, 0.05f, Al(body, kGo), Al(core, kGo));
                        }
                    }
                    break;
                }
            }
            if (HandPalmRules.Rim(s.Rarity) && stuck > 0f && stuck < 0.1f)
                Cut(s.B, 0.18f + stuck * 2.5f, 0.04f, 0.785f + s.Seed, Al(Rare(s.Rarity), 1f - stuck / 0.1f));
        }

        // ------------------------------------------------------------------ the last word of a beam or a giant hand

        private static void DrawBurstAct(ref PAct a)
        {
            float k = HandPalmRules.Fall(a.Age, a.Life), size = a.Rad;
            Color body = Body(a.F), core = Core(a.F), dk = Dusk(a.F);
            int n = HandPalmRules.Amount(a.F == WarFamily.Glass ? 22 : 14, a.Calm);
            if (a.Age < 0.07f) Star(a.A, size * 1.4f, 6, a.Seed, Al(core, 1f));
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Norm(new Vector3(PH(a.Seed, i) - 0.5f, PH(a.Seed, i + 30) - 0.35f, PH(a.Seed, i + 60) - 0.5f) * 2f + a.X * 0.8f, Vector3.up);
                float sp = size * (3f + 5f * PH(a.Seed, i + 90));
                switch (a.F)
                {
                    case WarFamily.Ember:
                    {
                        Vector3 p = a.A + v * (sp * a.Age) + Vector3.down * (8f * a.Age * a.Age);
                        if (i % 3 == 0) Chunk(p, 0.12f * size, a.Seed + i, Al(dk, Mathf.Clamp01(k * 3f)), Al(core, k));
                        else Sliver(false, p, Norm(v + Vector3.up * 0.6f, Vector3.up), 0.5f * size, 0.14f * size, Al(body, k), Al(core, k));
                        break;
                    }
                    case WarFamily.Storm:
                        if (i < 6) Fork(a.F, a.A, a.A + v * (size * 2.2f), 0.04f, 0.35f, a.Seed + i, 5, Al(core, k));
                        break;
                    case WarFamily.Void:
                    {
                        // Inward first, then out.
                        float r = a.Age < 0.12f ? size * 1.6f * (1f - a.Age / 0.12f) : size * 4f * (a.Age - 0.12f) / (a.Life - 0.12f);
                        Vector3 p = a.A + v * r;
                        Chunk(p, 0.11f * size, a.Seed + i, Al(dk, Mathf.Clamp01(k * 4f)), Al(body, k));
                        break;
                    }
                    default:
                    {
                        Vector3 p = a.A + v * (sp * 1.3f * a.Age);
                        PLine(true, p, p + v * (0.5f * size), 0.06f, 0.02f, Al(dk, k * 0.8f), Al(dk, k * 0.8f));
                        PLine(false, p, p + v * (0.5f * size), 0.028f, 0.008f, Al(body, k), Al(core, k));
                        break;
                    }
                }
            }
            if (a.F == WarFamily.Void) { Disc(true, a.A, size * 0.5f * k, a.Seed, Al(dk, 0.97f)); Arcs(a.A, size * (0.5f + a.Age * 5f), 0.16f, 5, a.Seed + a.Age * 4f, Al(body, k)); }
            if (HandPalmRules.Rim(a.Rarity)) Cut(a.A, size * (0.4f + a.Age * 4f), 0.06f, 0.785f + a.Age, Al(Rare(a.Rarity), k));
        }
    }
}
