using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The signs of a fight in the open air, read from behind a flying beast by day and by night: lit volumes with
    /// edges of light and teeth of solid crystal, never a mark on the ground. A lane an attacker will fly, a cone that
    /// closes, a cage round a point, the storm that parts into an arch or shuts into a wall, and the spiral ribbon of
    /// a flying wave. Looks only.
    /// </summary>
    public static class SkyFightFx
    {
        /// <summary>Forgets everything. Call it from Game.ResetStatics.</summary>
        public static void ResetStatics()
        {
            BigKit.Clear(BondFxShapes.OwnerSky);
        }

        /// <summary>One frame: moves the pieces.</summary>
        public static void Step(float dt)
        {
            BigKit.Step(dt);
        }

        private static int Begin()
        {
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerSky;
            return old;
        }

        private static void Hoop(float delay, Vector3 at, Vector3 facing, float from, float to, float move, float hold, float outT, Color c, float flicker)
        {
            BigKit.Add(BondFxShapes.Hoop(), BattleFx.LineMat, delay, BigKit.Stay, at, at, move, hold, outT, BigKit.Fade, new Vector3(to, to, to), BigKit.Along(facing), c);
            BigKit.From(new Vector3(from, from, from));
            if (flicker > 0f) BigKit.Flicker(flicker);
        }

        /// <summary>The path an attacker will fly: rails of light with crystal teeth that fill from his side, the last quarter brighter.</summary>
        public static void Lane(Vector3 from, Vector3 to, float width, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = Begin();
            seconds = Mathf.Max(0.2f, seconds);
            width = Mathf.Max(1f, width);
            Vector3 way = to - from;
            float len = Mathf.Max(1f, way.magnitude), fill = seconds * 0.75f, tooth = Mathf.Clamp(width * 0.3f, 0.6f, 1.6f);
            way = way.sqrMagnitude < 1e-4f ? Vector3.forward : way.normalized;
            Vector3 side = BondFxShapes.Aside(way), up = Vector3.Cross(way, side);
            Material lit = BigMats.Lit(f);
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 2.6f), 4, BattleFx.Calm ? 7 : 12);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int v = -1; v <= 1; v += 2)
                {
                    Vector3 rail = from + side * (s * width * 0.5f) + up * (v * width * 0.22f);
                    // The rail is there at once, dim; a bright head runs along it; in the last quarter all of it burns.
                    BondFxShapes.Light(BondFxShapes.Beam(), 0f, rail, way, len, 0.22f, seconds, 0.15f, BigKit.Thin, BigKit.Light(f, 0.55f, false));
                    BondFxShapes.Fly(BondFxShapes.Streak(), 0f, rail, rail + way * len, fill, 3.5f, 0.5f, 0.1f, BigKit.Thin, BigKit.Light(f, 1f, true));
                    BondFxShapes.Light(BondFxShapes.Beam(), fill, rail, way, len, 0.42f, seconds - fill, 0.15f, BigKit.Thin, BigKit.Light(f, 1f, true));
                    BigKit.Flicker(0.45f);
                }
                if (lit == null) continue;
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n, delay = u * fill;
                    // A tooth: its tail on the rail, its tip inside the lane.
                    Vector3 tip = from + way * (len * u) + side * (s * (width * 0.5f - tooth));
                    BigKit.Add(BigShapes.Lance(), lit, delay, BigKit.Stay, tip, tip, 0.08f, seconds - delay, 0.4f, BigKit.Scatter, new Vector3(0.42f, tooth, 0.42f), BigKit.Along(side * s + way * 0.35f), Color.white);
                    BigKit.From(new Vector3(0.1f, tooth * 0.2f, 0.1f));
                    BigKit.Via(way * 7f + side * (s * 2f));
                }
            }
            // Three gates across it, so it stands in the air as a tunnel and not as two lines.
            for (int g = 1; g <= 3; g++)
            {
                float u = g / 4f;
                Hoop(u * fill, from + way * (len * u), way, width * 0.9f, width * 0.56f, 0.12f, seconds - u * fill, 0.15f, BigKit.Light(f, 0.8f, g == 3), 0f);
            }
            BondFxShapes.Flash(0f, from, width * 0.9f, 0.25f, BigKit.Light(f, 0.9f, true));
            BigKit.Owner = old;
        }

        /// <summary>A stoop from above or a breath: ribs of light from the tip and a rim of crystal that closes in the given seconds.</summary>
        public static void Cone(Vector3 tip, Vector3 dir, float degrees, float reach, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = Begin();
            seconds = Mathf.Max(0.2f, seconds);
            dir = dir.sqrMagnitude < 1e-6f ? Vector3.down : dir.normalized;
            reach = Mathf.Max(1f, reach);
            float half = Mathf.Clamp(degrees, 6f, 150f) * 0.5f * Mathf.Deg2Rad, radius = reach * Mathf.Tan(half), fill = seconds * 0.75f;
            Vector3 side = BondFxShapes.Aside(dir), up = Vector3.Cross(dir, side), foot = tip + dir * reach;
            int ribs = BattleFx.Calm ? 6 : 8;
            for (int i = 0; i < ribs; i++)
            {
                float a = i * Mathf.PI * 2f / ribs;
                Vector3 rim = foot + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius, ray = rim - tip;
                float far = ray.magnitude;
                BondFxShapes.Light(BondFxShapes.Beam(), 0f, tip, ray, far, 0.20f, seconds, 0.15f, BigKit.Thin, BigKit.Light(f, 0.6f, false));
                BondFxShapes.Fly(BondFxShapes.Streak(), 0f, tip, rim, fill, Mathf.Min(4f, far * 0.3f), 0.5f, 0.1f, BigKit.Thin, BigKit.Light(f, 1f, true));
                if (i % 2 == 0)
                {
                    BondFxShapes.Light(BondFxShapes.Beam(), fill, tip, ray, far, 0.40f, seconds - fill, 0.15f, BigKit.Thin, BigKit.Light(f, 1f, true));
                    BigKit.Flicker(0.45f);
                }
            }
            // The rim closes: a crown of crystal teeth that looks back at the tip, and hoops of light inside the cone.
            Material lit = BigMats.Lit(f);
            if (lit != null)
            {
                BigKit.Add(BigShapes.Crown(), lit, 0f, BigKit.Stay, foot, foot, seconds, 0.05f, 0.4f, BigKit.Scatter, new Vector3(radius * 0.35f, radius * 0.35f, radius * 0.35f), BigKit.Along(-dir), Color.white);
                BigKit.From(new Vector3(radius, radius * 0.4f, radius));
                BigKit.Via(dir * 4f);
                BigKit.Spin(Vector3.up, 90f);
            }
            Hoop(0f, foot, dir, radius * 1.05f, radius * 0.35f, seconds, 0.05f, 0.15f, BigKit.Light(f, 1f, true), 0f);
            Hoop(0f, tip + dir * (reach * 0.66f), dir, radius * 0.66f, radius * 0.66f, 0.1f, seconds, 0.15f, BigKit.Light(f, 0.6f, false), 0f);
            Hoop(0f, tip + dir * (reach * 0.33f), dir, radius * 0.33f, radius * 0.33f, 0.1f, seconds, 0.15f, BigKit.Light(f, 0.6f, false), 0f);
            BondFxShapes.Flash(0f, tip, 2.5f, 0.3f, BigKit.Light(f, 1f, true));
            BondFxShapes.Flash(seconds, foot, radius * 1.2f, 0.2f, BigKit.Light(f, 0.9f, true));
            BigKit.Owner = old;
        }

        /// <summary>A cage of light that closes around a point in the given seconds.</summary>
        public static void Sphere(Vector3 at, float radius, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = Begin();
            seconds = Mathf.Max(0.2f, seconds);
            radius = Mathf.Max(0.5f, radius);
            Vector3[] axes = { Vector3.up, Vector3.right, Vector3.forward, new Vector3(1f, 1f, 0f), new Vector3(0f, 1f, 1f), new Vector3(1f, 0f, -1f) };
            for (int i = 0; i < axes.Length; i++)
            {
                Hoop(i * 0.02f, at, axes[i], radius * 1.8f, radius, seconds - i * 0.02f, 0.06f, 0.15f, BigKit.Light(f, i < 3 ? 0.95f : 0.6f, i == 0), 0f);
                BigKit.Spin(axes[(i + 1) % axes.Length], 50f);
            }
            // In the last quarter the cage burns.
            Hoop(seconds * 0.75f, at, Vector3.up, radius * 1.15f, radius, seconds * 0.25f, 0.06f, 0.15f, BigKit.Light(f, 1f, true), 0.5f);
            Material lit = BigMats.Lit(f);
            int teeth = BattleFx.Calm ? 6 : 10;
            for (int i = 0; i < teeth && lit != null; i++)
            {
                // Teeth of crystal on the cage that come in with it, their tips at the point.
                float y = 1f - 2f * (i + 0.5f) / teeth, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * 2.39996f;
                Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                float tall = Mathf.Clamp(radius * 0.35f, 0.5f, 2.5f);
                BigKit.Add(BigShapes.Lance(), lit, 0f, BigKit.Fly, at + d * (radius * 1.8f - tall), at + d * (radius - tall), seconds, 0.06f, 0.4f, BigKit.Scatter, new Vector3(tall * 0.35f, tall, tall * 0.35f), BigKit.Along(d), Color.white);
                BigKit.Via(d * 5f);
            }
            BondFxShapes.Flash(seconds, at, radius * 2.2f, 0.2f, BigKit.Light(f, 0.9f, true));
            BigKit.At(seconds, BigKit.CueShards, f, at, Vector3.up * 5f, 0.10f, 8);
            BigKit.Owner = old;
        }

        /// <summary>
        /// The storm of splinters round a hidden place meets the pair. Open: the splinters part into a bright arch 20 m
        /// wide ahead. Closed: they shut into a white hot wall. at = the place ahead at flying height, dir = the way he flies.
        /// </summary>
        public static void StormGate(Vector3 at, Vector3 dir, WarFamily f, bool open, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = Begin();
            seconds = Mathf.Max(0.3f, seconds);
            dir.y = 0f;
            dir = dir.sqrMagnitude < 1e-6f ? Vector3.forward : dir.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir), foot = at - Vector3.up * 4f;
            Quaternion face = Quaternion.LookRotation(dir, Vector3.up);
            Material lit = BigMats.Lit(f), white = BigMats.Lit(WarFamily.Glass);
            float gather = seconds * 0.7f, stand = 1.6f;
            if (open)
            {
                int n = BattleFx.Calm ? 12 : 20;
                for (int i = 0; i < n && lit != null; i++)
                {
                    // Each splinter leaves the cloud and takes its place in the arch, its point outward.
                    float a = Mathf.PI * (i + 0.5f) / n, tall = 2.2f + 1.6f * BigKit.Rnd(i * 7 + 3), delay = 0.25f * seconds * BigKit.Rnd(i * 5 + 1);
                    Vector3 r = side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), goal = foot + r * 10f;
                    Vector3 start = foot + side * (14f * (BigKit.Rnd(i * 3) - 0.5f)) + Vector3.up * (9f * BigKit.Rnd(i * 11 + 2)) - dir * (5f * BigKit.Rnd(i * 13 + 5));
                    BigKit.Add(BondFxShapes.Grown(f), lit, delay, BigKit.Arc, start, goal, gather, stand, 0.6f, BigKit.Scatter, new Vector3(tall * 0.7f, tall, tall * 0.7f), BigKit.Along(r), Color.white);
                    BigKit.Via((start + goal) * 0.5f + r * 4f);
                    BigKit.From(new Vector3(0.6f, 0.9f, 0.6f));
                    BigKit.Tumble(Vector3.right, 2f);
                    BondFxShapes.Fly(BondFxShapes.Streak(), delay, start, goal, gather, 2.5f, 0.35f, 0.1f, BigKit.Thin, BigKit.Light(f, 0.7f, false));
                }
                // The arch itself turns bright as they arrive.
                for (int k = 0; k < 3; k++)
                {
                    float size = k == 0 ? 10f : k == 1 ? 10.7f : 9.3f;
                    BigKit.Add(BondFxShapes.Arch(), BattleFx.LineMat, gather * 0.6f, BigKit.Stay, foot, foot, 0.25f, stand, 0.5f, BigKit.Fade, new Vector3(size, size, size), face, BigKit.Light(f, k == 0 ? 1f : 0.6f, k == 0));
                    BigKit.From(new Vector3(size * 0.6f, size * 0.6f, size * 0.6f));
                }
                BondFxShapes.Flash(gather, foot + Vector3.up * 10f, 8f, 0.4f, BigKit.Light(f, 0.8f, true));
                BigKit.At(gather, BigKit.CueGlint, f, at, Vector3.zero, 30f, 6);
            }
            else
            {
                const int Cols = 5, Rows = 3;
                for (int i = 0; i < Cols * Rows && white != null; i++)
                {
                    // The splinters shut into a wall of panes, white hot; every other one keeps the colour of the storm.
                    int cx = i % Cols, cy = i / Cols;
                    float delay = 0.25f * seconds * BigKit.Rnd(i * 5 + 1);
                    Vector3 goal = foot + side * ((cx - (Cols - 1) * 0.5f) * 4.1f) + Vector3.up * (cy * 3.4f + ((cx & 1) == 0 ? 0f : 0.8f));
                    Vector3 start = goal + side * (9f * (BigKit.Rnd(i * 3) - 0.5f)) + Vector3.up * (6f * (BigKit.Rnd(i * 11 + 2) - 0.3f)) - dir * (4f + 8f * BigKit.Rnd(i * 13 + 5));
                    Material m = (i % 3 == 1 && lit != null) ? lit : white;
                    BigKit.Add(BigShapes.Pane(), m, delay, BigKit.Arc, start, goal, gather, stand, 0.6f, BigKit.Scatter, new Vector3(4.4f, 4.0f, 3f), face, Color.white);
                    BigKit.Via((start + goal) * 0.5f + Vector3.up * 2f);
                    BigKit.From(new Vector3(1.2f, 1.2f, 1.2f));
                    BigKit.Tumble(Vector3.up, 1f);
                }
                Color hot = new Color(1f, 1f, 1f, 1f);
                for (int c = 0; c <= Cols; c++)
                {
                    Vector3 bar = foot + side * ((c - Cols * 0.5f) * 4.1f);
                    BondFxShapes.Light(BondFxShapes.Beam(), gather, bar, Vector3.up, 11.5f, 0.9f, stand, 0.4f, BigKit.Thin, c % 2 == 0 ? hot : BigKit.Light(f, 1f, true));
                    BigKit.Flicker(0.35f);
                }
                BondFxShapes.Light(BondFxShapes.Beam(), gather, foot - side * 10.5f + Vector3.up * 5.5f, side, 21f, 1.6f, stand, 0.4f, BigKit.Thin, hot);
                BondFxShapes.Flash(gather, foot + Vector3.up * 5.5f, 16f, 0.35f, hot);
                BigKit.At(gather, BigKit.CueGlint, WarFamily.Glass, at, Vector3.zero, 30f, 7);
            }
            BigKit.Owner = old;
        }

        /// <summary>The flying wave leaves the tear of a breach as one spiral ribbon of light that winds toward a place.</summary>
        public static void Ribbon(Vector3 tear, Vector3 to, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = Begin();
            seconds = Mathf.Max(0.3f, seconds);
            Vector3 way = to - tear;
            float len = Mathf.Max(1f, way.magnitude);
            way = way.sqrMagnitude < 1e-4f ? Vector3.up : way.normalized;
            Vector3 side = BondFxShapes.Aside(way), up = Vector3.Cross(way, side);
            int n = BattleFx.Calm ? 28 : 46;
            float turns = 3.2f, run = seconds * 0.8f, stay = seconds * 0.3f;
            Vector3 last = tear;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, a = u * turns * Mathf.PI * 2f, r = (0.5f + 3.0f * Mathf.Sin(u * Mathf.PI)) * Mathf.Min(1f, len / 20f + 0.4f);
                Vector3 p = tear + way * (len * u) + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r, seg = p - last;
                float far = seg.magnitude, delay = u * run;
                Vector3 mid = (p + last) * 0.5f;
                // The ribbon: a broad band of colour and a hot thread in it, piece after piece, the head first.
                BondFxShapes.Light(BondFxShapes.Streak(), delay, mid, seg, far * 1.9f, 1.3f, stay, 0.3f, BigKit.Thin, BigKit.Light(f, 0.85f, false));
                BondFxShapes.Light(BondFxShapes.Streak(), delay, mid, seg, far * 1.7f, 0.40f, stay, 0.25f, BigKit.Thin, BigKit.Light(f, 1f, true));
                if (i % 5 == 0) BigKit.At(delay, BigKit.CueMotes, f, p, seg.normalized * 3f, 0.09f, 4);
                last = p;
            }
            // The tear spits it out: a flash and a hoop that opens; a crystal head leads the ribbon.
            BondFxShapes.Flash(0f, tear, 5f, 0.35f, BigKit.Light(f, 1f, true));
            Hoop(0f, tear, way, 0.5f, 3.5f, 0.3f, 0.05f, 0.3f, BigKit.Light(f, 1f, true), 0f);
            BondFxShapes.Thrown(BigShapes.Lance(), f, 0f, tear, to, run, new Vector3(0.8f, 3.0f, 0.8f), way * 4f);
            BigKit.Owner = old;
        }

        /// <summary>Shows one sign 14 m ahead of the camera: 0 lane, 1 cone from above, 2 cage, 3 storm opens, 4 storm shuts, 5 ribbon.</summary>
        public static void DebugShow(int which, int family)
        {
            PlayerCamera cam = Game.Cam;
            Camera main = Camera.main;
            Transform t = cam != null ? cam.transform : main != null ? main.transform : null;
            Vector3 eye = BondFxShapes.Eye(), fwd = t != null ? t.forward : Vector3.forward, right = t != null ? t.right : Vector3.right;
            fwd.y = 0f; right.y = 0f;
            fwd = fwd.sqrMagnitude < 1e-4f ? Vector3.forward : fwd.normalized;
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            Vector3 mid = eye + fwd * 14f + Vector3.up * 1.5f;
            WarFamily f = (WarFamily)(family & 3);
            switch (which)
            {
                case 0: Lane(mid + fwd * 16f - right * 3f, eye + fwd * 4f + right * 2f, 4f, f, 0.9f); break;
                case 1: Cone(mid + Vector3.up * 16f - right * 5f, (Vector3.down * 16f + right * 5f).normalized, 30f, 17f, f, 1.1f); break;
                case 2: Sphere(mid, 4f, f, 1.3f); break;
                case 3: StormGate(eye + fwd * 30f + Vector3.up * 3f, fwd, f, true, 1.5f); break;
                case 4: StormGate(eye + fwd * 30f + Vector3.up * 3f, fwd, f, false, 1.5f); break;
                default: Ribbon(mid + fwd * 14f - Vector3.up * 3f - right * 8f, eye + fwd * 6f + Vector3.up * 3f, f, 2.0f); break;
            }
        }
    }
}
