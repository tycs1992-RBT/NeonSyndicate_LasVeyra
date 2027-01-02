using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Link: a held line of crystal light between his palm and the heart stone of his beast. It begins with a knot
    /// of light that runs to the heart, it cuts whoever it sweeps through, the two trade places along it, and it ends
    /// by breaking from the middle outward. Looks only: nothing here deals damage.
    /// </summary>
    public static partial class BondLineFx
    {
        private static float _debugLeft = -1f, _debugAge;
        private static int _debugFamily, _debugStage;
        private static bool _debugRival;
        private static Vector3 _debugA, _debugB;

        /// <summary>Destroys the lines and forgets everything. Call it from Game.ResetStatics.</summary>
        public static void ResetStatics()
        {
            ResetHeld();
            _debugLeft = -1f;
            _debugAge = 0f;
            _debugStage = 0;
            BigKit.Clear(BondFxShapes.OwnerLine);
        }

        /// <summary>One frame: moves the pieces, takes away a line that was not drawn, and plays the debug show.</summary>
        public static void Step(float dt)
        {
            BigKit.Step(dt);
            int frame = Time.frameCount;
            for (int s = 0; s < _held.Length; s++)
            {
                Held h = _held[s];
                if (h != null && h.Shown && h.LastFrame < frame - 1) Hide(h);
            }
            if (_debugLeft >= 0f) StepDebug(dt);
        }

        /// <summary>The Link starts: a knot of light runs from the palm to the heart stone in the given seconds, both ends flash.</summary>
        public static void Begin(Vector3 palm, Vector3 heart, WarFamily hand, WarFamily heartOf, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerLine;
            seconds = Mathf.Max(0.08f, seconds);
            Vector3 way = heart - palm;
            float len = way.magnitude;
            way = len > 0.01f ? way / len : Vector3.forward;
            // His palm flashes and throws a ring; the knot leaves it with a streak of light behind.
            BondFxShapes.Flash(0f, palm, 1.3f, 0.22f, BigKit.Light(hand, 1f, true));
            BattleFx.Ring(hand, palm, way, 0.1f, 0.8f, 0.10f, 0.25f, true);
            BattleFx.Shards(hand, palm, way, 4f, 0.7f, 0.06f, 0.6f, 5);
            Material lit = BigMats.Lit(hand);
            if (lit != null)
            {
                BigKit.Add(BigShapes.Block(), lit, 0f, BigKit.Fly, palm, heart, seconds, 0f, 0.12f, BigKit.Shrink, new Vector3(0.34f, 0.62f, 0.34f), BigKit.Along(way), Color.white);
                BigKit.Spin(Vector3.up, 900f);
            }
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, palm, heart, seconds, 1.9f, 0.55f, 0.1f, BigKit.Thin, BigKit.Light(hand, 1f, false));
            BondFxShapes.Fly(BondFxShapes.Streak(), 0f, palm, heart, seconds, 1.1f, 0.22f, 0.1f, BigKit.Thin, BigKit.Light(hand, 1f, true));
            // The heart stone answers as the knot arrives.
            BondFxShapes.Flash(seconds, heart, 2.0f, 0.3f, BigKit.Light(heartOf, 1f, true));
            for (int i = 0; i < 6; i++)
            {
                Vector3 ray = (BondFxShapes.Aside(way) * Mathf.Cos(i * 1.047f) + Vector3.Cross(way, BondFxShapes.Aside(way)) * Mathf.Sin(i * 1.047f)).normalized;
                BondFxShapes.Light(BondFxShapes.Streak(), seconds, heart + ray * 0.55f, ray, 1.1f, 0.16f, 0.04f, 0.22f, BigKit.Thin, BigKit.Light(heartOf, 1f, i % 2 == 0));
            }
            BigKit.At(seconds, BigKit.CueRing, heartOf, heart, -way, 1.5f, 1);
            BigKit.At(seconds, BigKit.CueShards, heartOf, heart, -way * 4f, 0.07f, 7);
            BigKit.At(seconds, BigKit.CueGlint, heartOf, heart, Vector3.zero, 9f, 4);
            BigKit.Owner = old;
        }

        /// <summary>
        /// The line went through an enemy: a slash of light across the body along the line, sparks, one big splinter, and
        /// for a full speed cut a short bright fan the way the line moved. Up to twelve at one moment.
        /// </summary>
        public static void Cut(Vector3 at, Vector3 lineDir, WarFamily f, float speed01)
        {
            if (BattleFx.Root == null) return;
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerLine;
            float speed = Mathf.Clamp01(speed01), calm = BattleFx.Calm ? 0.7f : 1f;
            Vector3 way = lineDir.sqrMagnitude > 1e-6f ? lineDir.normalized : Vector3.right;
            // The way the line moved: taken from the held line itself; without one, away from the camera across the line.
            Vector3 moved = MovedAt(at);
            moved -= way * Vector3.Dot(moved, way);
            if (moved.sqrMagnitude < 1e-5f)
            {
                moved = Vector3.Cross(way, Vector3.up);
                if (Vector3.Dot(moved, at - BondFxShapes.Eye()) < 0f) moved = -moved;
            }
            if (moved.sqrMagnitude < 1e-6f) moved = Vector3.forward;
            moved.Normalize();
            float size = (1.5f + 1.1f * speed) * calm;
            // The slash: a dim wide blade of colour, a white hot edge in it, tilted a little so it is no level bar.
            Vector3 slash = (way + Vector3.up * (0.22f * (Random.value < 0.5f ? 1f : -1f))).normalized;
            BondFxShapes.Light(BondFxShapes.Streak(), 0f, at, slash, size, 0.34f + 0.2f * speed, 0.05f, 0.20f, BigKit.Thin, BigKit.Light(f, 0.95f, false));
            BondFxShapes.Light(BondFxShapes.Streak(), 0f, at, slash, size * 1.15f, 0.10f, 0.07f, 0.16f, BigKit.Thin, BigKit.Light(f, 1f, true));
            BattleFx.Motes(f, at, (moved + Vector3.up * 0.5f).normalized, 4f + 5f * speed, 0.7f, 0.06f, 0.5f, 5 + Mathf.RoundToInt(5f * speed));
            // One big splinter torn out across him.
            Material lit = BigMats.Lit(f);
            if (lit != null)
            {
                Vector3 to = at + moved * (0.5f + 0.7f * speed) + Vector3.up * 0.3f;
                BigKit.Add(BigShapes.Lance(), lit, 0f, BigKit.Fly, at, to, 0.12f, 0f, 0.6f, BigKit.Scatter, new Vector3(0.20f, 0.50f + 0.25f * speed, 0.20f), BigKit.Along(-moved + Vector3.up * 0.4f), Color.white);
                BigKit.Via(moved * (2.5f + 3f * speed) + Vector3.up * 3.2f);
                BigKit.Spin(Vector3.right, 520f);
            }
            if (f == WarFamily.Storm) BigKit.At(0.03f, BigKit.CueArc, f, at, BigKit.G(at + moved * 0.8f), 0.14f, 0);
            if (speed > 0.75f)
            {
                // A full speed cut: a short fan of five blades of light the way it moved, and shards with it.
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 ray = (moved + way * (i * 0.34f) + Vector3.up * (0.10f + 0.05f * Mathf.Abs(i))).normalized;
                    float reach = 1.5f - 0.2f * Mathf.Abs(i);
                    BondFxShapes.Fly(BondFxShapes.Streak(), 0.02f, at + ray * 0.3f, at + ray * reach, 0.11f, 1.0f, 0.20f, 0.14f, BigKit.Thin, BigKit.Light(f, 1f, i == 0));
                }
                BattleFx.Shards(f, at, moved, 6f, 0.5f, 0.08f, 0.7f, 4);
                BondFxShapes.Flash(0f, at, 1.1f, 0.14f, BigKit.Light(f, 0.8f, true));
                BattleFx.Glint(at, f, 5f, 5f, 0.18f);
            }
            BigKit.Owner = old;
        }

        /// <summary>Two bodies turn to light and cross along the line: two streaks that pass each other, a burst of shards at both ends.</summary>
        public static void Trade(Vector3 a, Vector3 b, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerLine;
            seconds = Mathf.Max(0.08f, seconds);
            Vector3 way = b - a;
            float len = way.magnitude;
            way = len > 0.01f ? way / len : Vector3.forward;
            Vector3 side = BondFxShapes.Aside(way);
            Material lit = BigMats.Lit(f);
            for (int e = 0; e < 2; e++)
            {
                Vector3 from = e == 0 ? a : b, to = e == 0 ? b : a, dir = e == 0 ? way : -way, off = side * (e == 0 ? 0.22f : -0.22f);
                // The body that stood here becomes a standing blade of light that is drawn into the line.
                BondFxShapes.Light(BondFxShapes.Streak(), 0f, from, Vector3.up, 2.3f, 0.7f, 0.02f, seconds * 0.7f, BigKit.Thin, BigKit.Light(f, 1f, true));
                BattleFx.Shards(f, from, Vector3.up, 4.5f, 0.9f, 0.08f, 0.7f, 7);
                BattleFx.Ring(f, BigKit.G(from) + Vector3.up * 0.06f, Vector3.up, 0.3f, 1.6f, 0.14f, 0.3f, true);
                // The streak that crosses: wide colour, a hot core, a crystal in its head. The two pass each other side by side.
                BondFxShapes.Fly(BondFxShapes.Streak(), 0f, from + off, to + off, seconds, 3.4f, 0.80f, 0.12f, BigKit.Thin, BigKit.Light(f, 1f, false));
                BondFxShapes.Fly(BondFxShapes.Streak(), 0f, from + off, to + off, seconds, 2.4f, 0.30f, 0.12f, BigKit.Thin, BigKit.Light(f, 1f, true));
                if (lit != null)
                {
                    BigKit.Add(BigShapes.Lance(), lit, 0f, BigKit.Fly, from + off, to + off, seconds, 0f, 0.4f, BigKit.Scatter, new Vector3(0.36f, 1.2f, 0.36f), BigKit.Along(-dir), Color.white);
                    BigKit.Via(dir * 3f + Vector3.up * 2.5f);
                }
                for (int k = 1; k <= 3; k++)
                    BigKit.At(seconds * k / 4f, BigKit.CueMotes, f, Vector3.Lerp(from, to, k / 4f) + off, -dir * 2f, 0.06f, 4);
                // Arrival: the light stands up again as a body and bursts into shards.
                BondFxShapes.Light(BondFxShapes.Streak(), seconds, to, Vector3.up, 2.5f, 0.9f, 0.03f, 0.22f, BigKit.Thin, BigKit.Light(f, 1f, true));
                BondFxShapes.Flash(seconds, to + Vector3.up * 0.2f, 2.2f, 0.25f, BigKit.Light(f, 0.9f, true));
                BigKit.At(seconds, BigKit.CueShards, f, to, (dir + Vector3.up) * 4f, 0.09f, 9);
                BigKit.At(seconds, BigKit.CueRing, f, BigKit.G(to) + Vector3.up * 0.06f, Vector3.up, 2.2f, 1);
            }
            // Where the two pass each other the line flashes.
            BondFxShapes.Flash(seconds * 0.5f, (a + b) * 0.5f, 1.8f, 0.16f, BigKit.Light(f, 0.9f, true));
            BigKit.At(seconds, BigKit.CueGlint, f, (a + b) * 0.5f, Vector3.zero, 10f, 5);
            BigKit.Owner = old;
        }

        /// <summary>The line breaks from the middle outward into shards that fall.</summary>
        public static void End(Vector3 palm, Vector3 heart, WarFamily f, float seconds)
        {
            if (BattleFx.Root == null) return;
            int old = BigKit.Owner;
            BigKit.Owner = BondFxShapes.OwnerLine;
            seconds = Mathf.Max(0.1f, seconds);
            Vector3 way = heart - palm;
            float len = way.magnitude;
            way = len > 0.01f ? way / len : Vector3.forward;
            Vector3 side = BondFxShapes.Aside(way), mid = (palm + heart) * 0.5f;
            Material lit = BigMats.Lit(f);
            int n = Mathf.Clamp(Mathf.RoundToInt(len * 1.8f), 6, BattleFx.Calm ? 10 : 18);
            BondFxShapes.Flash(0f, mid, 1.6f, 0.2f, BigKit.Light(f, 1f, true));
            BattleFx.Ring(f, mid, way, 0.1f, 1.0f, 0.10f, 0.25f, true);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, away = Mathf.Abs(u - 0.5f) * 2f, delay = away * seconds * 0.75f, piece = len / n;
                Vector3 at = palm + (heart - palm) * u, dir = u < 0.5f ? -way : way;
                // Each piece of the line is a streak of light for a moment longer, then a shard that tumbles down.
                BondFxShapes.Light(BondFxShapes.Streak(), 0f, at, way, piece * 1.25f, 0.20f, delay, 0.08f, BigKit.Thin, BigKit.Light(f, 0.9f, i % 2 == 0));
                if (lit != null)
                {
                    BigKit.Add(BigShapes.Lance(), lit, delay, BigKit.Stay, at, at, 0.03f, 0f, 0.75f, BigKit.Scatter, new Vector3(0.13f, Mathf.Min(0.7f, piece * 0.9f), 0.13f), BigKit.Along(dir), Color.white);
                    BigKit.Via(dir * (0.6f + 1.6f * BigKit.Rnd(i * 7 + 1)) + side * (2.4f * (BigKit.Rnd(i * 3 + 2) - 0.5f)) + Vector3.up * (0.5f + 1.5f * BigKit.Rnd(i * 5 + 4)));
                    BigKit.Spin(Vector3.right, 400f + 400f * BigKit.Rnd(i * 11));
                }
                if (i % 3 == 0) BigKit.At(delay, BigKit.CueMotes, f, at, Vector3.down * 1.2f, 0.06f, 3);
            }
            BigKit.Owner = old;
        }

        /// <summary>Shows a line of 9 m across the picture ahead of the camera for 6 seconds with two cuts, one trade and the end.</summary>
        public static void DebugShow(int family, bool rival)
        {
            Vector3 eye = BondFxShapes.Eye();
            PlayerCamera cam = Game.Cam;
            Camera main = Camera.main;
            Transform t = cam != null ? cam.transform : main != null ? main.transform : null;
            Vector3 fwd = t != null ? t.forward : Vector3.forward, right = t != null ? t.right : Vector3.right;
            fwd.y = 0f; right.y = 0f;
            fwd = fwd.sqrMagnitude < 1e-4f ? Vector3.forward : fwd.normalized;
            right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
            Vector3 mid = BigKit.G(eye + fwd * 9f);
            _debugA = mid - right * 4.5f + Vector3.up * 1.2f;
            _debugB = mid + right * 4.5f + Vector3.up * 1.6f;
            _debugFamily = family & 3;
            _debugRival = rival;
            _debugLeft = 6f;
            _debugAge = 0f;
            _debugStage = 0;
        }

        private static void StepDebug(float dt)
        {
            WarFamily f = (WarFamily)_debugFamily, other = (WarFamily)((_debugFamily + 1) & 3);
            float age = _debugAge;
            _debugAge += dt;
            _debugLeft -= dt;
            Vector3 way = (_debugB - _debugA).normalized;
            if (_debugStage == 0) { Begin(_debugA, _debugB, f, other, 0.3f); _debugStage = 1; }
            if (_debugStage == 1 && age > 1.5f) { Cut(Vector3.Lerp(_debugA, _debugB, 0.35f), way, other, 0.3f); _debugStage = 2; }
            if (_debugStage == 2 && age > 2.5f) { Cut(Vector3.Lerp(_debugA, _debugB, 0.65f), way, other, 1f); _debugStage = 3; }
            if (_debugStage == 3 && age > 3.5f)
            {
                Trade(_debugA, _debugB, other, 0.25f);
                Vector3 swap = _debugA; _debugA = _debugB; _debugB = swap;
                _debugStage = 4;
            }
            if (_debugStage == 4 && age > 5.6f) { End(_debugA, _debugB, other, 0.4f); _debugStage = 5; }
            if (_debugStage < 5) Draw(_debugA, _debugB, f, other, Mathf.Clamp01(age / 0.3f), Mathf.Clamp01((age - 4.4f) / 1.1f), _debugRival);
            if (_debugLeft < 0f) _debugLeft = -1f;
        }
    }
}
