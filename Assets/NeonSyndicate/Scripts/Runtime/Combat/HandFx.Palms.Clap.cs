using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal clap: two great palms meet in front of him, then one front line runs through the crowd. Ember rolls a wall
    /// of fire, Storm a thunderclap ring that chains everything, Void implodes first and then throws slabs out, Glass bursts
    /// two panes into splinters. Taller than the enemies, so in a breach it covers the swarm.
    /// </summary>
    public static partial class HandFx
    {
        /// <summary>A point of the fan on the ground: an angle from straight ahead and a distance from his hands.</summary>
        private static Vector3 Fan(ref PAct a, float angle, float d)
        {
            float t = Mathf.Clamp01(d / a.Rad), y = t < 0.5f ? Mathf.Lerp(a.G0, a.G1, t * 2f) : Mathf.Lerp(a.G1, a.G2, t * 2f - 1f);
            Vector3 p = a.A + (a.X * Mathf.Cos(angle) + a.S * Mathf.Sin(angle)) * d;
            return new Vector3(p.x, y, p.z);
        }

        private static void DrawClapAct(ref PAct a)
        {
            WarFamily f = a.F;
            float since = a.Age - a.T, tall = HandPalmRules.ClapTall * (a.Great ? 1f : 0.62f) * a.Wide;
            // Two great palms meet: the hard frame of the clap.
            if (a.Age < 0.16f)
            {
                float meet = Mathf.Clamp01(a.Age / 0.05f), k = HandPalmRules.Fall(a.Age - 0.05f, 0.11f);
                float size = HandPalmRules.ClapPalm * (a.Great ? 1f : 0.7f) * a.Wide;
                Vector3 mid = a.A + a.X * 0.9f + Vector3.up * (size * 0.18f);
                float gap = size * (0.75f * (1f - meet) + 0.21f);
                if (meet >= 1f) Star(mid, size * 0.9f, 7, a.Seed, Al(Core(f), k));
                int ring = HandPalmRules.RingShards(a.Rarity);
                for (int n = 0; n < ring; n++)
                {
                    float an = n * 6.2832f / ring + a.Age * 6f;
                    Vector3 d = a.S * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an);
                    Sliver(false, mid + d * (size * 0.8f + a.Age * 4f), d, 0.24f, 0.08f, Al(Rare(a.Rarity), k), Al(Core(f), k));
                }
            }
            float front = f == WarFamily.Void ? HandPalmRules.VoidFront(a.Age, a.T, a.Rad) : HandPalmRules.Front(a.Age, a.T, a.Rad);
            switch (f)
            {
                case WarFamily.Ember: ClapEmber(ref a, front, since, tall); break;
                case WarFamily.Storm: ClapStorm(ref a, front, since, tall); break;
                case WarFamily.Void: ClapVoid(ref a, front, since, tall); break;
                default: ClapGlass(ref a, front, since, tall); break;
            }
            // From Rare up a thin line in the colour of the rarity runs just behind the front.
            if (HandPalmRules.Rim(a.Rarity) && front > 0.6f && since < 0.2f)
            {
                float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.2f);
                Color rc = Al(Rare(a.Rarity), k);
                Vector3 last = Fan(ref a, -a.Half, front - 0.35f);
                for (int i = 1; i <= 10; i++)
                {
                    Vector3 p = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, i / 10f), front - 0.35f);
                    PFlat(false, last, p, 0.09f, 0.09f, rc, rc);
                    last = p;
                }
            }
        }

        /// <summary>A wall of fire rolls out: tall tongues at the front, lower rows behind, coal at their feet, a burnt line that stays.</summary>
        private static void ClapEmber(ref PAct a, float front, float since, float tall)
        {
            Color body = Body(a.F), core = Core(a.F), dk = Dusk(a.F);
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.38f);
            int n = HandPalmRules.Amount(a.Great ? (a.Wide > 1f ? 44 : 30) : 16, a.Calm);
            // Chest high, so the great hands and the enemies in it are seen over it.
            tall *= 0.6f;
            if (k > 0.01f && front > 0.3f)
            {
                for (int row = 0; row < 3; row++)
                {
                    float d = front - row * 0.95f;
                    if (d < 1.2f) break;
                    // Low while it is still close to him: nothing may fill the camera behind his back.
                    float rowTall = tall * (1f - row * 0.32f) * (since < 0f ? 1f : 0.35f + 0.65f * k) * Mathf.Clamp(d / 5f, 0.35f, 1f);
                    for (int i = row; i < n; i += row + 1)
                    {
                        float an = Mathf.Lerp(-a.Half, a.Half, (i + 0.5f + (PH(a.Seed, i + row * 40) - 0.5f) * 0.6f) / n);
                        Vector3 foot = Fan(ref a, an, d + (PH(a.Seed, i + 70) - 0.5f) * 0.5f);
                        // Every tongue sways in its own time; thrown anew eighteen times a second they flickered like a torn film.
                        float sway = Mathf.Sin(_pClock * (9f + 7f * PH(a.Seed, i + 3)) + i * 2.1f + row);
                        float h = rowTall * (0.62f + 0.42f * PH(a.Seed, i + row * 17) + 0.14f * sway);
                        Vector3 lean = Norm(Vector3.up + (a.X * Mathf.Cos(an) + a.S * Mathf.Sin(an)) * 0.28f + a.S * (0.16f * sway), Vector3.up);
                        float w = Mathf.Min(1.15f, (d * a.Half * 2f / n) * 2.2f);
                        Sliver(true, foot - lean * 0.1f, lean, h * 1.1f, w * 1.3f, Al(dk, k * 0.75f), Al(dk, k * 0.3f));
                        // A deep orange tongue with a hot heart at its foot: all one colour it looked like a paper crown.
                        Sliver(false, foot, lean, h, w, Al(body, k), Al(body, k * 0.8f));
                        if (row < 2) Sliver(false, foot + lean * (h * 0.04f), lean, h * 0.55f, w * 0.45f, Al(core, k), Al(body, k));
                        if (row == 0 && i % 2 == 0) Chunk(foot + Vector3.up * (0.15f + h * 0.35f * PH(a.Seed, i + 61)), 0.16f, a.Seed + i, Al(dk, k), Al(core, k));
                    }
                }
            }
            if (since < 0f) return;
            // What stays: a burnt line with hot cracks, and embers that fall down again.
            float stay = HandPalmRules.Fall(since, 0.9f);
            Vector3 last = Fan(ref a, -a.Half, a.Rad);
            for (int i = 1; i <= 12; i++)
            {
                Vector3 p = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, i / 12f), a.Rad + (PH(a.Seed, i + 300) - 0.5f) * 0.4f);
                PFlat(true, last, p, 0.55f, 0.55f, Al(dk, stay * 0.9f), Al(dk, stay * 0.9f));
                PFlat(false, last, p, 0.10f, 0.05f, Al(body, stay), Al(core, stay));
                last = p;
            }
            int m = HandPalmRules.Amount(a.Great ? 18 : 9, a.Calm);
            for (int i = 0; i < m; i++)
            {
                Vector3 p = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, PH(a.Seed, i + 400)), a.Rad * (0.6f + 0.4f * PH(a.Seed, i + 420)));
                float y = tall * (0.5f + 0.6f * PH(a.Seed, i + 440)) + 1.5f * since - 7f * since * since;
                if (y < 0f) continue;
                Sliver(false, p + Vector3.up * y, Vector3.down, 0.22f, 0.07f, Al(core, k), Al(body, k));
            }
        }

        /// <summary>A thunderclap ring: one jagged line at chest height, forks to the ground all along it, everything in it chained.</summary>
        private static void ClapStorm(ref PAct a, float front, float since, float tall)
        {
            Color body = Body(a.F), core = Core(a.F);
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.25f);
            if (k <= 0.01f || front < 0.3f) return;
            int segs = a.Calm ? 8 : 14, tick = a.Seed + (int)(_pClock * 30f) * 7;
            Vector3 last = Fan(ref a, -a.Half, front) + Vector3.up * 1.1f, lastLow = Fan(ref a, -a.Half, front);
            for (int i = 1; i <= segs; i++)
            {
                float an = Mathf.Lerp(-a.Half, a.Half, i / (float)segs);
                Vector3 low = Fan(ref a, an, front + (PH(tick, i) - 0.5f) * 0.5f);
                Vector3 p = low + Vector3.up * (1.1f + (PH(tick, i + 30) - 0.5f) * 0.9f);
                PEdged(a.F, last, p, 0.07f * a.Wide, Al(core, k), Al(core, k));
                PFlat(false, lastLow, low, 0.06f, 0.06f, Al(body, k), Al(body, k));
                last = p; lastLow = low;
            }
            int forks = HandPalmRules.Amount(a.Great ? 11 : 5, a.Calm);
            for (int i = 0; i < forks; i++)
            {
                float an = Mathf.Lerp(-a.Half, a.Half, PH(tick, i + 60));
                Vector3 foot = Fan(ref a, an, front + (PH(tick, i + 80) - 0.5f) * 0.8f);
                Fork(a.F, foot + Vector3.up * tall * (0.8f + 0.3f * PH(tick, i + 90)), foot, 0.055f * a.Wide, 0.4f, a.Seed + i * 3, 6, Al(i % 3 == 0 ? core : body, k));
            }
            // Chains behind the front: what was hit stays lit for a moment.
            int chains = HandPalmRules.Amount(a.Great ? 6 : 3, a.Calm);
            for (int i = 0; i < chains; i++)
            {
                float d0 = front * (0.35f + 0.5f * PH(a.Seed, i + 110));
                Vector3 p0 = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, PH(a.Seed, i + 120)), d0) + Vector3.up * 0.9f;
                Vector3 p1 = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, PH(a.Seed, i + 130)), Mathf.Min(front, d0 + 1.8f)) + Vector3.up * 1.0f;
                Fork(a.F, p0, p1, 0.035f, 0.3f, a.Seed + i * 9, 5, Al(body, k * 0.9f));
            }
        }

        /// <summary>Implosion first (everything runs to his hands), then night rolls out like black fire with violet light in it; stones hang at the end and drop.</summary>
        private static void ClapVoid(ref PAct a, float front, float since, float tall)
        {
            Color rim = Body(a.F), hot = Core(a.F), dk = Dusk(a.F);
            float u = Mathf.Clamp01(a.Age / a.T);
            Vector3 heart = a.A + a.X * 0.9f;
            if (u < HandPalmRules.ImplodeShare + 0.1f)
            {
                float v = Mathf.Clamp01(u / HandPalmRules.ImplodeShare);
                int n = HandPalmRules.Amount(a.Great ? 26 : 14, a.Calm);
                for (int i = 0; i < n; i++)
                {
                    float an = Mathf.Lerp(-a.Half, a.Half, PH(a.Seed, i));
                    float d = a.Rad * (0.35f + 0.65f * PH(a.Seed, i + 20)) * (1f - v * 0.92f);
                    Vector3 p = Fan(ref a, an, d) + Vector3.up * (0.3f + 1.6f * PH(a.Seed, i + 40));
                    Vector3 q = Vector3.Lerp(p, heart, 0.22f);
                    PLine(true, p, q, 0.05f, 0.14f, Al(dk, 0.95f), Al(dk, 0.95f));
                    PLine(false, p, q, 0.015f, 0.05f, Al(hot, 1f), Al(rim, 1f));
                }
                float r = 0.75f * a.Wide * v * (u > HandPalmRules.ImplodeShare ? 1f - (u - HandPalmRules.ImplodeShare) / 0.1f : 1f);
                Disc(true, heart, r, a.Seed, Al(dk, 0.97f));
                Ring(false, heart, r, 0.07f, 12, _pClock * 6f, Al(rim, 1f));
            }
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.3f);
            if (front > 0.2f && k > 0.01f)
            {
                // Slabs with a bright frame were the panes of Glass in another colour. Night is a wave that leans back to his hands and pulls.
                int tongues = HandPalmRules.Amount(a.Great ? 26 : 14, a.Calm);
                float step = a.Half * 2f / tongues, dark = Mathf.Clamp01(k * 3f);
                for (int i = 0; i < tongues; i++)
                {
                    float an = -a.Half + (i + 0.5f + (PH(a.Seed, i + 60) - 0.5f) * 0.5f) * step;
                    Vector3 outward = a.X * Mathf.Cos(an) + a.S * Mathf.Sin(an), foot = Fan(ref a, an, front * (0.92f + 0.08f * PH(a.Seed, i + 70)));
                    float sway = Mathf.Sin(_pClock * (7f + 5f * PH(a.Seed, i + 5)) + i * 1.9f), h = tall * (0.5f + 0.4f * PH(a.Seed, i + 80) + 0.08f * sway);
                    Vector3 lean = Norm(Vector3.up - outward * 0.45f + a.S * (0.14f * sway), Vector3.up);
                    float w = Mathf.Min(1.5f, front * step * 2.6f);
                    Sliver(true, foot, lean, h, w, Al(dk, dark), Al(dk, 0.95f * dark));
                    Sliver(true, foot + outward * 0.3f, lean, h * 0.7f, w * 1.2f, Al(dk, 0.9f * dark), Al(dk, 0.7f * dark));
                    Sliver(false, foot, lean, h * 0.9f, w * 0.24f, Al(hot, k), Al(rim, k));
                    // What it drags with it runs back to him along the floor.
                    if (i % 2 == 0) PLine(false, foot - outward * 0.3f + Vector3.up * 0.25f, foot - outward * (0.9f + 0.9f * PH(a.Seed, i + 90)) + Vector3.up * 0.4f, 0.09f, 0.01f, Al(rim, k), Al(hot, k * 0.6f));
                }
            }
            if (since < 0f) return;
            // Stones hang where the wave ended, then gravity doubles.
            int stones = HandPalmRules.Amount(a.Great ? 12 : 6, a.Calm);
            for (int i = 0; i < stones; i++)
            {
                Vector3 p = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, (i + 0.5f) / stones), a.Rad * (0.8f + 0.25f * PH(a.Seed, i + 200)));
                float y = 0.5f + 1.7f * PH(a.Seed, i + 220) + 0.1f * Mathf.Sin(_pClock * 4f + i);
                if (since > 0.5f) y -= 22f * (since - 0.5f) * (since - 0.5f);
                if (y < 0.05f) continue;
                Chunk(p + Vector3.up * y, 0.14f + 0.1f * PH(a.Seed, i + 240), a.Seed + i * 7, Al(dk, 0.96f), Al(rim, 0.9f));
            }
        }

        /// <summary>A row of tall clear panes stands along the front and runs outward as one blade; where the wave ends they burst.</summary>
        private static void ClapPanes(ref PAct a, float front, float since, float tall)
        {
            float k = since < 0f ? 1f : HandPalmRules.Fall(since, 0.16f);
            if (front < 0.8f || k <= 0.01f) return;
            Color body = Body(a.F), core = Core(a.F), dk = Dusk(a.F);
            int n = HandPalmRules.Amount(a.Great ? 15 : 8, a.Calm);
            float step = 2f * a.Half / n;
            for (int i = 0; i < n; i++)
            {
                float an = -a.Half + (i + 0.5f) * step, turn = (i % 2 == 0 ? 0.35f : -0.30f);
                Vector3 outward = a.X * Mathf.Cos(an) + a.S * Mathf.Sin(an), along = a.S * Mathf.Cos(an) - a.X * Mathf.Sin(an);
                Vector3 across = Norm(along + outward * turn, along) * Mathf.Min(1.6f, front * step * 0.44f);
                Vector3 foot = Fan(ref a, an, front * (0.94f + 0.06f * PH(a.Seed, i + 300)));
                float h = tall * (0.78f + 0.5f * PH(a.Seed, i + 320));
                Vector3 lean = outward * (-0.12f * h);
                Vector3 b0 = foot - across, b1 = foot + across, t1 = foot + across * 0.55f + Vector3.up * h + lean, t0 = foot - across * 0.9f + Vector3.up * (h * 0.74f) + lean * 0.74f;
                Color low = Al(body, 0.62f * k), high = Al(core, 0.30f * k), rim = Al(core, k), edge = Al(dk, 0.92f * k);
                PQuad(true, b0, b1, t1, t0, Al(dk, 0.42f * k), Al(dk, 0.42f * k), Al(dk, 0.20f * k), Al(dk, 0.20f * k));
                PQuad(false, b0, b1, t1, t0, low, low, high, high);
                PLine(true, t0, t1, 0.15f, 0.15f, edge, edge); PLine(true, b1, t1, 0.13f, 0.13f, edge, edge); PLine(true, b0, t0, 0.13f, 0.13f, edge, edge);
                PLine(false, t0, t1, 0.065f, 0.065f, rim, rim); PLine(false, b1, t1, 0.05f, 0.05f, rim, rim); PLine(false, b0, t0, 0.05f, 0.05f, rim, rim);
                // One glint runs over each pane as it flies.
                float g = HandPalmRules.Loop(PH(a.Seed, i + 340) + a.Age * 3f);
                Vector3 g0 = Vector3.Lerp(b0, t0, g), g1 = Vector3.Lerp(b1, t1, Mathf.Min(1f, g + 0.25f));
                PLine(false, g0, g1, 0.10f, 0.03f, Al(Color.white, 0.85f * k), Al(core, 0.5f * k));
            }
        }

        /// <summary>Two great panes meet and burst: straight needles fly through the whole fan, pin the ground at its end and ring.</summary>
        private static void ClapGlass(ref PAct a, float front, float since, float tall)
        {
            Color body = Body(a.F), core = Core(a.F), dk = Dusk(a.F);
            if (a.Age < 0.11f)
            {
                float size = HandPalmRules.ClapPalm * (a.Great ? 1f : 0.7f) * a.Wide, k = 1f - a.Age / 0.11f;
                Vector3 mid = a.A + a.X * 1.0f + Vector3.up * (size * 0.1f);
                Pane(a.F, mid + a.S * (size * 0.33f), Norm(a.S + a.X * 0.5f, a.S), Vector3.up, size * 0.75f, size * 1.25f, 0.35f * k, k);
                Pane(a.F, mid - a.S * (size * 0.33f), Norm(a.S - a.X * 0.5f, a.S), Vector3.up, size * 0.75f, size * 1.25f, 0.35f * k, k);
            }
            ClapPanes(ref a, front, since, tall);
            int n = HandPalmRules.Amount(a.Great ? 34 : 18, a.Calm);
            float stuck = since, go = since - 0.5f, kGo = go <= 0f ? 1f : HandPalmRules.Fall(go, 0.25f);
            if (kGo <= 0.01f) return;
            for (int i = 0; i < n; i++)
            {
                float an = Mathf.Lerp(-a.Half, a.Half, (i + PH(a.Seed, i)) / n);
                Vector3 outward = a.X * Mathf.Cos(an) + a.S * Mathf.Sin(an);
                float d = Mathf.Min(a.Rad, front * (0.82f + 0.3f * PH(a.Seed, i + 50)));
                float y = 0.25f + (tall - 0.4f) * PH(a.Seed, i + 100);
                Vector3 p = Fan(ref a, an, d);
                if (stuck <= 0f || d < a.Rad - 0.01f)
                {
                    Vector3 tip = p + Vector3.up * y;
                    if (i % 3 == 0)
                    {
                        // Every third piece is a broad splinter of the two panes: it carries the body of the wave.
                        Sliver(true, tip - outward * 1.5f, outward, 1.6f, 0.52f * a.Wide, Al(dk, 0.85f), Al(dk, 0.6f));
                        Sliver(false, tip - outward * 1.4f, outward, 1.4f, 0.34f * a.Wide, Al(body, 0.9f), Al(core, 1f));
                        continue;
                    }
                    PLine(true, tip - outward * 1.5f, tip, 0.15f, 0.05f, Al(dk, 0.85f), Al(dk, 0.85f));
                    PLine(false, tip - outward * 1.4f, tip, 0.06f, 0.012f, Al(body, 0.95f), Al(core, 1f));
                }
                else
                {
                    // Pinned: it stands slanted in the ground and rings.
                    Vector3 slant = Norm(outward * 0.55f - Vector3.up, Vector3.down);
                    float len = 0.9f + 0.9f * PH(a.Seed, i + 150);
                    Sliver(true, p + slant * 0.1f, -slant, len * 1.08f, 0.40f, Al(dk, 0.85f * kGo), Al(dk, 0.5f * kGo));
                    Sliver(false, p, -slant, len, 0.24f, Al(body, kGo), Al(core, kGo));
                }
            }
            if (since < 0f && front > 0.3f)
            {
                Vector3 last = Fan(ref a, -a.Half, front);
                for (int i = 1; i <= 12; i++)
                {
                    Vector3 p = Fan(ref a, Mathf.Lerp(-a.Half, a.Half, i / 12f), front);
                    PFlat(true, last, p, 0.34f, 0.34f, Al(dk, 0.8f), Al(dk, 0.8f));
                    PFlat(false, last, p, 0.12f, 0.12f, Al(core, 1f), Al(core, 1f));
                    last = p;
                }
            }
        }
    }
}
