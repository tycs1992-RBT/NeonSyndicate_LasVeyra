using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mirror: while linked, the beast repeats each move of his hands from where it stands, in the crystal of its
    /// heart. Ten shapes, one for each hand move: claw, burst, shock along the ground, ring, pillar, lunge, five lances,
    /// a wave, a held beam and a giant paw. Looks only.
    /// </summary>
    public static partial class BondMirrorFx
    {
        private static float _debugLeft = -1f;
        private static int _debugPet, _debugFamily;
        private static Vector3 _debugFrom, _debugDir;

        /// <summary>Destroys the beams and forgets everything. Call it from Game.ResetStatics.</summary>
        public static void ResetStatics()
        {
            ResetBeams();
            _debugLeft = -1f;
            BigKit.Clear(BondFxShapes.OwnerMirror);
        }

        /// <summary>One frame: moves the pieces and the held beams.</summary>
        public static void Step(float dt)
        {
            BigKit.Step(dt);
            if (_debugLeft >= 0f)
            {
                _debugLeft -= dt;
                // The debug beam turns slowly, as the real one follows its target.
                Vector3 dir = Quaternion.AngleAxis(Mathf.Sin(_debugLeft * 1.5f) * 25f, Vector3.up) * _debugDir;
                Hand(_debugPet, HandMove.Beam, (WarFamily)_debugFamily, _debugFrom, dir, 14f, 0.12f);
                if (_debugLeft < 0f) _debugLeft = -1f;
            }
            StepBeams(dt);
        }

        /// <summary>
        /// The beast repeats a hand move from where it stands. from = its heart stone (or its claws), dir = toward its
        /// target, reach in metres, seconds = how long the move holds (the beam: call every frame with a short time).
        /// </summary>
        public static void Hand(int pet, HandMove move, WarFamily f, Vector3 from, Vector3 dir, float reach, float seconds)
        {
            if (BattleFx.Root == null) return;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            dir.Normalize();
            reach = Mathf.Max(0.5f, reach);
            if (move == HandMove.Beam) { HoldBeam(pet, f, from, dir, reach, seconds); return; }
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerMirror;
            Vector3 side = BondFxShapes.Aside(dir);
            switch (move)
            {
                case HandMove.Fists: Claw(pet, f, from, dir, side, reach); break;
                case HandMove.Palm: Burst(f, from, dir, side, reach); break;
                case HandMove.Charged: Shock(f, from, dir, side, reach); break;
                case HandMove.Pound: Stamp(f, from, reach); break;
                case HandMove.UpperSlam: Pillar(f, from + dir * reach, seconds); break;
                case HandMove.Dash: Lunge(f, from, dir, reach); break;
                case HandMove.Volley: Lances(f, from, dir, side, reach); break;
                case HandMove.Clap: Wave(f, from, dir, side, reach); break;
                case HandMove.GiantHand: Paw(f, from, dir, side, reach, seconds); break;
                default: break;
            }
            BigKit.Owner = old;
        }

        /// <summary>Shows one mirrored move 4 m ahead of the camera, coming out of a place where a beast would stand.</summary>
        public static void DebugShow(int pet, int move, int family)
        {
            PlayerCamera cam = Game.Cam;
            Camera main = Camera.main;
            Transform t = cam != null ? cam.transform : main != null ? main.transform : null;
            Vector3 eye = BondFxShapes.Eye(), fwd = t != null ? t.forward : Vector3.forward, right = t != null ? t.right : Vector3.right;
            fwd.y = 0f; right.y = 0f;
            fwd = fwd.sqrMagnitude < 1e-4f ? Vector3.forward : fwd.normalized;
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            Vector3 from = BigKit.G(eye + fwd * 8f - right * 3.5f) + Vector3.up * 1.1f;
            HandMove m = (HandMove)Mathf.Clamp(move, 0, HandMoveRules.Moves - 1);
            WarFamily f = (WarFamily)(family & 3);
            if (m == HandMove.Beam)
            {
                _debugPet = pet; _debugFamily = family & 3; _debugFrom = from; _debugDir = right; _debugLeft = 2.5f;
                return;
            }
            float[] reach = { 3f, 6f, 7f, 3.5f, 3f, 4f, 12f, 7f, 14f, 6f };
            Hand(pet, m, f, from, right, reach[(int)m], m == HandMove.GiantHand ? 0.8f : 0.3f);
        }

        // ------------------------------------------------------------------ the nine moves that are called once

        /// <summary>Crystal Fists: three talons of light rake down through the place, a beak (the ray and the wyvern) stabs once.</summary>
        private static void Claw(int pet, WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach)
        {
            Vector3 at = from + dir * reach;
            bool beak = pet == 2 || pet == 4;
            float flip = Random.value < 0.5f ? 1f : -1f;
            Vector3 rake = beak ? dir : (dir * 0.45f - Vector3.up * 0.75f + side * (0.5f * flip)).normalized, across = Vector3.Cross(rake, dir).normalized;
            if (beak) across = side;
            int n = beak ? 1 : 3;
            for (int i = 0; i < n; i++)
            {
                Vector3 off = across * ((i - (n - 1) * 0.5f) * 0.26f), a = at - rake * 0.75f + off, b = at + rake * 0.55f + off;
                float delay = i * 0.02f, wide = beak ? 0.42f : 0.24f;
                BondFxShapes.Fly(BondFxShapes.Streak(), delay, a, b, 0.09f, beak ? 1.6f : 1.15f, wide, 0.16f, BigKit.Thin, BigKit.Light(f, 1f, false));
                BondFxShapes.Fly(BondFxShapes.Streak(), delay, a, b, 0.09f, beak ? 1.2f : 0.85f, wide * 0.35f, 0.14f, BigKit.Thin, BigKit.Light(f, 1f, true));
                BondFxShapes.Thrown(BigShapes.Lance(), f, delay, a, b, 0.09f, new Vector3(0.15f, beak ? 0.9f : 0.6f, 0.15f) * (beak ? 1.5f : 1f), rake * 2.5f + Vector3.up * 2f);
            }
            // A thin thread of light from the beast to the strike, so one sees whose claw it is.
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, from, dir, reach, 0.10f, 0.02f, 0.12f, BigKit.Thin, BigKit.Light(f, 0.55f, false));
            BattleFx.Motes(f, at, rake, 5f, 0.7f, 0.06f, 0.45f, 6);
        }

        /// <summary>Palm Blast: a burst out of the heart stone, a cone of 50 degrees.</summary>
        private static void Burst(WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach)
        {
            Vector3 up = Vector3.Cross(dir, side);
            BondFxShapes.Flash(0f, from, 1.5f, 0.2f, BigKit.Light(f, 1f, true));
            BattleFx.Ring(f, from + dir * 0.3f, dir, 0.2f, 1.2f, 0.12f, 0.25f, true);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, r = i == 0 ? 0f : (i % 2 == 0 ? 0.42f : 0.24f);
                Vector3 ray = (dir + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r).normalized;
                float far = reach * (i == 0 ? 1f : 0.8f + 0.2f * BigKit.Rnd(i));
                BondFxShapes.Fly(BondFxShapes.Streak(), i * 0.008f, from + ray * 0.4f, from + ray * far, 0.17f, reach * 0.42f, i == 0 ? 0.6f : 0.34f, 0.18f, BigKit.Thin, BigKit.Light(f, 1f, i % 3 == 0));
                if (i % 2 == 0) BondFxShapes.Thrown(BigShapes.Lance(), f, 0.01f, from + ray * 0.4f, from + ray * far, 0.18f, new Vector3(0.20f, 0.85f, 0.20f), ray * 3f + Vector3.up * 2f);
            }
            BattleFx.Motes(f, from, dir, 9f, 0.45f, 0.07f, 0.5f, 10);
            BattleFx.Glint(from, f, 5f, 6f, 0.2f);
        }

        /// <summary>Charged Fist: a shock runs along the ground, a row of grown crystal that stands up and sinks again.</summary>
        private static void Shock(WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            flat = flat.sqrMagnitude < 1e-4f ? Vector3.forward : flat.normalized;
            Vector3 g0 = BigKit.G(from);
            Material lit = BigMats.Lit(f);
            int n = Mathf.Clamp(Mathf.RoundToInt(reach / 0.8f), 4, 11);
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, g0 + Vector3.up * 0.08f, flat, reach, 1.2f, 0.10f, 0.3f, BigKit.Thin, BigKit.Light(f, 0.7f, false));
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, g0 + Vector3.up * 0.4f, g0 + flat * reach + Vector3.up * 0.4f, n * 0.028f, 2.2f, 0.7f, 0.15f, BigKit.Thin, BigKit.Light(f, 1f, true));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 1f) / n, tall = 0.7f + 0.9f * u, lean = (i & 1) == 0 ? 0.32f : -0.32f;
                Vector3 g = BigKit.G(g0 + flat * (reach * u) + side * lean);
                if (lit != null)
                {
                    BigKit.Add(BondFxShapes.Grown(f), lit, i * 0.028f, BigKit.Rise, g - Vector3.up * tall, g, 0.10f, 0.28f, 0.3f, BigKit.Sink, new Vector3(tall * 0.8f, tall, tall * 0.8f), BigKit.Along(Vector3.up + flat * 0.45f + side * lean), Color.white);
                }
                if (i % 2 == 1) BigKit.At(i * 0.028f, BigKit.CueShards, f, g + Vector3.up * 0.3f, Vector3.up * 4f, 0.07f, 3);
            }
            BigKit.At(n * 0.028f, BigKit.CueGlint, f, g0 + flat * reach, Vector3.zero, 6f, 4);
        }

        /// <summary>Ground Pound: it stamps, a ring of crystal teeth stands up around it.</summary>
        private static void Stamp(WarFamily f, Vector3 from, float radius)
        {
            Vector3 g = BigKit.G(from) + Vector3.up * 0.04f;
            Material lit = BigMats.Lit(f);
            if (lit != null)
            {
                BigKit.Add(BigShapes.Crown(), lit, 0f, BigKit.Stay, g, g, 0.14f, 0.22f, 0.3f, BigKit.Sink, new Vector3(radius, radius * 0.5f, radius), Quaternion.identity, Color.white);
                BigKit.From(new Vector3(radius * 0.25f, radius * 0.1f, radius * 0.25f));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.047f + 0.4f, tall = 0.8f + 0.5f * BigKit.Rnd(i * 3);
                    Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), p = BigKit.G(from + r * (radius * 0.55f));
                    BigKit.Add(BondFxShapes.Grown(f), lit, 0.03f, BigKit.Rise, p - Vector3.up * tall, p, 0.10f, 0.25f, 0.3f, BigKit.Sink, new Vector3(tall * 0.8f, tall, tall * 0.8f), BigKit.Along(Vector3.up + r * 0.5f), Color.white);
                }
            }
            BigKit.Add(BondFxShapes.Hoop(), BattleFx.LineMat, 0f, BigKit.Stay, g + Vector3.up * 0.1f, g, 0.16f, 0.05f, 0.25f, BigKit.Fade, new Vector3(radius, radius, radius), Quaternion.identity, BigKit.Light(f, 1f, true));
            BigKit.From(new Vector3(0.3f, 0.3f, 0.3f));
            BondFxShapes.Flash(0f, g + Vector3.up * 0.4f, 2.2f, 0.2f, BigKit.Light(f, 0.9f, true));
            BattleFx.Shards(f, g + Vector3.up * 0.3f, Vector3.up, 5f, 0.9f, 0.08f, 0.7f, 8);
            BattleFx.Glint(g + Vector3.up, f, 6f, 7f, 0.25f);
        }

        /// <summary>Uppercut and Slam: a pillar of crystal and light one metre wide throws its target up.</summary>
        private static void Pillar(WarFamily f, Vector3 at, float seconds)
        {
            Vector3 g = BigKit.G(at);
            float hold = Mathf.Clamp(seconds, 0.15f, 0.6f);
            Material lit = BigMats.Lit(f);
            if (lit != null)
                BigKit.Add(BigShapes.Spike(), lit, 0f, BigKit.Rise, g - Vector3.up * 3f, g, 0.10f, hold, 0.3f, BigKit.Sink, new Vector3(1.5f, 3.2f, 1.5f), Quaternion.identity, Color.white);
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, g, Vector3.up, 5f, 1.1f, hold * 0.6f, 0.25f, BigKit.Thin, BigKit.Light(f, 0.8f, false));
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, g, g + Vector3.up * 5f, 0.14f, 2.4f, 0.5f, 0.12f, BigKit.Thin, BigKit.Light(f, 1f, true));
            BattleFx.Ring(f, g + Vector3.up * 0.06f, Vector3.up, 0.3f, 1.6f, 0.14f, 0.3f, true);
            BattleFx.Shards(f, g + Vector3.up * 0.4f, Vector3.up, 7f, 0.5f, 0.08f, 0.8f, 7);
            BattleFx.Glint(g + Vector3.up * 1.5f, f, 5f, 6f, 0.25f);
        }

        /// <summary>Dash Punch: it lunges along the line as a body of light and springs back.</summary>
        private static void Lunge(WarFamily f, Vector3 from, Vector3 dir, float reach)
        {
            Vector3 to = from + dir * reach;
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, from, to, 0.12f, 3.0f, 1.0f, 0.14f, BigKit.Thin, BigKit.Light(f, 1f, false));
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, from, to, 0.12f, 2.2f, 0.36f, 0.14f, BigKit.Thin, BigKit.Light(f, 1f, true));
            BondFxShapes.Thrown(BigShapes.Lance(), f, 0f, from, to, 0.12f, new Vector3(0.5f, 1.7f, 0.5f), dir * 2f + Vector3.up * 2.5f);
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, BigKit.G(from) + Vector3.up * 0.08f, dir, reach, 1.0f, 0.10f, 0.25f, BigKit.Thin, BigKit.Light(f, 0.5f, false));
            BondFxShapes.Flash(0.12f, to, 1.6f, 0.18f, BigKit.Light(f, 0.9f, true));
            BigKit.At(0.12f, BigKit.CueShards, f, to, dir * 5f, 0.08f, 6);
            // The way back: a thinner streak, so it reads as a spring and not a second blow.
            BondFxShapes.Fly(BondFxShapes.Streak(), 0.2f, to, from, 0.16f, 2.0f, 0.4f, 0.12f, BigKit.Thin, BigKit.Light(f, 0.6f, false));
        }

        /// <summary>Shard Volley: five lances leave the crest or the wing tips in a fan of 40 degrees.</summary>
        private static void Lances(WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach)
        {
            float fly = Mathf.Clamp(reach / 38f, 0.15f, 0.45f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 ray = Quaternion.AngleAxis(i * 10f, Vector3.up) * dir;
                Vector3 a = from + side * (i * 0.3f) + Vector3.up * (0.35f - 0.08f * Mathf.Abs(i)), b = from + ray * reach;
                float delay = (i + 2) * 0.025f;
                BondFxShapes.Flash(delay, a, 0.6f, 0.12f, BigKit.Light(f, 0.9f, true));
                BondFxShapes.Thrown(BigShapes.Lance(), f, delay, a, b, fly, new Vector3(0.22f, 1.1f, 0.22f), ray * 3f + Vector3.up * 1.5f);
                BondFxShapes.Fly(BondFxShapes.Streak(), delay, a - ray * 0.6f, b - ray * 0.6f, fly, 2.2f, 0.26f, 0.12f, BigKit.Thin, BigKit.Light(f, 0.9f, false));
                BigKit.At(delay + fly, BigKit.CueMotes, f, b, -ray * 3f, 0.06f, 4);
            }
        }

        /// <summary>Crystal Clap: a wave of crystal blades 120 degrees wide runs from the beast toward him.</summary>
        private static void Wave(WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            flat = flat.sqrMagnitude < 1e-4f ? Vector3.forward : flat.normalized;
            Vector3 g = BigKit.G(from);
            float fly = Mathf.Clamp(reach / 26f, 0.18f, 0.5f);
            Material lit = BigMats.Lit(f);
            if (lit != null)
            {
                BigKit.Add(BigShapes.Crescent(), lit, 0f, BigKit.Fly, g + flat * 0.6f, g + flat * (reach * 0.75f), fly, 0.03f, 0.25f, BigKit.Sink, new Vector3(reach * 1.5f, 1.5f, reach * 0.55f), BondFxShapes.Face(flat), Color.white);
                BigKit.From(new Vector3(1.4f, 0.7f, 0.6f));
            }
            for (int i = -3; i <= 3; i++)
            {
                Vector3 ray = Quaternion.AngleAxis(i * 18f, Vector3.up) * flat;
                Vector3 a = g + Vector3.up * 0.5f + ray * 0.6f;
                BondFxShapes.Fly(BondFxShapes.Streak(), 0f, a, a + ray * (reach - 0.6f), fly, 1.8f, i % 2 == 0 ? 0.5f : 0.3f, 0.16f, BigKit.Thin, BigKit.Light(f, 1f, i % 2 != 0));
            }
            BondFxShapes.Flash(0f, from, 1.4f, 0.16f, BigKit.Light(f, 1f, true));
            BattleFx.Motes(f, from, flat, 8f, 0.7f, 0.07f, 0.5f, 8);
        }

        /// <summary>Giant Hand: a giant paw of crystal and light comes down on the enemy and pins it for the throw.</summary>
        private static void Paw(WarFamily f, Vector3 from, Vector3 dir, Vector3 side, float reach, float seconds)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            flat = flat.sqrMagnitude < 1e-4f ? Vector3.forward : flat.normalized;
            side = BondFxShapes.Aside(flat);
            Vector3 g = BigKit.G(from + dir * reach), drop = Vector3.up * 5f, pad = g + Vector3.up * 1.5f - flat * 0.2f;
            float hold = Mathf.Clamp(seconds, 0.25f, 2f), fall = 0.13f;
            Material lit = BigMats.Lit(f), stone = BigMats.Stone(f);
            if (stone == null) stone = lit;
            if (lit != null && stone != null)
            {
                BigKit.Add(BigShapes.Ball(), stone, 0f, BigKit.Fall, pad + drop, pad, fall, hold, 0.4f, BigKit.Scatter, new Vector3(0.95f, 0.42f, 1.0f), BondFxShapes.Face(flat), Color.white);
                BigKit.Via(Vector3.up * 2f);
                for (int i = 0; i < 4; i++)
                {
                    float s = (i - 1.5f) * 0.52f, ahead = 0.85f - 0.18f * Mathf.Abs(i - 1.5f);
                    Vector3 toe = pad + side * s + flat * ahead - Vector3.up * 0.12f, tip = new Vector3(toe.x, g.y, toe.z) + flat * 0.45f;
                    BigKit.Add(BigShapes.Ball(), stone, 0f, BigKit.Fall, toe + drop, toe, fall, hold, 0.4f, BigKit.Scatter, new Vector3(0.34f, 0.30f, 0.40f), BondFxShapes.Face(flat), Color.white);
                    BigKit.Via(side * s * 3f + Vector3.up * 2.5f);
                    // The claw: its tip in the ground before the toe, its tail in the toe.
                    BigKit.Add(BigShapes.Lance(), lit, 0f, BigKit.Fall, tip + drop, tip, fall, hold, 0.4f, BigKit.Scatter, new Vector3(0.30f, (toe - tip).magnitude * 1.05f, 0.30f), BigKit.Along(toe - tip), Color.white);
                    BigKit.Via(side * s * 3f + flat * 2f + Vector3.up * 3f);
                }
            }
            // Light: a streak from the beast to it, a column over it while it falls, a ring and a flash as it lands.
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, from, (pad - from).normalized, (pad - from).magnitude, 0.16f, 0.05f, 0.2f, BigKit.Thin, BigKit.Light(f, 0.6f, false));
            BondFxShapes.Light(BondFxShapes.Beam(), 0f, g, Vector3.up, 6f, 2.0f, 0.08f, 0.25f, BigKit.Thin, BigKit.Light(f, 0.45f, false));
            BondFxShapes.Flash(fall, pad, 3.0f, 0.2f, BigKit.Light(f, 0.8f, true));
            BigKit.At(fall, BigKit.CueRing, f, g + Vector3.up * 0.06f, Vector3.up, 2.2f, 1);
            BigKit.At(fall, BigKit.CueShards, f, g + Vector3.up * 0.3f, Vector3.up * 5f, 0.09f, 9);
            BigKit.At(fall, BigKit.CueGlint, f, pad, Vector3.zero, 7f, 5);
            BigKit.Add(BondFxShapes.Hoop(), BattleFx.LineMat, fall, BigKit.Stay, g + Vector3.up * 0.1f, g + Vector3.up * 0.1f, 0.1f, hold, 0.2f, BigKit.Fade, new Vector3(1.3f, 1.3f, 1.3f), Quaternion.identity, BigKit.Light(f, 0.9f, false));
            BigKit.Flicker(0.4f);
        }
    }
}
