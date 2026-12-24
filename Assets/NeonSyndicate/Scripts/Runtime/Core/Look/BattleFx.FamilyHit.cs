using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The hit star of the four families: real three sided crystal splinters that stand out of the wound in the direction
    /// of the blow (dark saturated body, lit face, hot edge), a very short bright core, sparks that fly on and fall. A
    /// splinter dies in pieces: its point breaks off, tumbles and falls, its stub sinks back. Light, heavy and charged
    /// differ in size and in the number of splinters (BattleFxHitRules). Everything is drawn into the two meshes of the
    /// family effects: no new draw call, no light of its own.
    /// </summary>
    public static partial class BattleFx
    {
        private static int _hitDbgFamily, _hitDbgView;
        private static float _hitDbgLeft, _hitDbgNext;

        /// <summary>
        /// A blow of a family lands. The splinters stand out of the wound on the side the blow came from (inside the body
        /// nobody would see them); the sparks and the broken points fly on the way the blow went. Ember a fan of embers and slag, Storm thin spikes with forks that jump sideways, Void
        /// a hole that pulls inward and then snaps into slabs, Glass long clear blades. Normal points from what was hit
        /// towards who hit it. Power 0.5 light, 1 heavy, 1.6 charged.
        /// </summary>
        public static void Hit(WarFamily f, Vector3 at, Vector3 normal, float power)
        {
            if (!FamilyReady()) return;
            CamNow();
            bool calm = FCalm;
            power = Mathf.Clamp(power, 0.3f, 1.6f);
            normal = normal.sqrMagnitude < 1e-4f ? -_camFwd : normal.normalized;
            int tier = BattleFxHitRules.Tier(power);
            float big = BattleFxHitRules.Size(tier);
            Vector3 blow = -normal, side, lift;
            HitFrame(blow, out side, out lift);
            if (f == WarFamily.Void)
            {
                // It darkens first: a black hole with a violet rim closes on the point and black needles are pulled in.
                int hole = NewPart();
                if (hole >= 0)
                {
                    _fp[hole].Kind = KHole; _fp[hole].F = f; _fp[hole].P = at + normal * 0.05f; _fp[hole].Su = 0.26f * big; _fp[hole].H = FRnd() * 6.28f;
                    _fp[hole].Life = BattleFxFamilyRules.VoidHush + 0.02f;
                }
                int pulls = BattleFxHitRules.Splinters(f, tier, calm);
                for (int k = 0; k < pulls; k++)
                {
                    int i = NewPart();
                    if (i < 0) break;
                    float a = (k + FRnd(-0.4f, 0.4f)) * 6.2832f / pulls;
                    _fp[i].Kind = KPull; _fp[i].F = f; _fp[i].Home = at; _fp[i].U = (side * Mathf.Cos(a) + lift * Mathf.Sin(a) + normal * FRnd(0f, 0.4f)).normalized;
                    _fp[i].Su = FRnd(0.34f, 0.60f) * big; _fp[i].Sw = FRnd(0.20f, 0.32f) * big; _fp[i].Life = BattleFxFamilyRules.VoidHush; _fp[i].Dark = true;
                    _fp[i].C0 = Tone(new Color(0.012f, 0.008f, 0.02f), 0.92f); _fp[i].C1 = Tone(BattleFxHitRules.Edge(f), 0.7f);
                }
                for (int k = 0; k < LaterCap; k++)
                {
                    if (_later[k].Live) continue;
                    _later[k] = new FLater { Live = true, At = at, N = normal, Power = power, Delay = BattleFxFamilyRules.VoidHush };
                    _laterLive++;
                    _famAwake = true;
                    break;
                }
                return;
            }
            HitCore(f, at + normal * 0.04f, big);
            int n = BattleFxHitRules.Allowed(BattleFxHitRules.Splinters(f, tier, calm), _spikeLive);
            float turn = FRnd() * 6.2832f;
            Vector3 g = FloorUnder(at);
            float floor = g.y < at.y ? g.y + 0.02f : float.NegativeInfinity;
            for (int k = 0; k < n; k++)
            {
                float u = n < 2 ? 0.5f : k / (float)(n - 1), len = BattleFxHitRules.Length(f, k, FRnd()) * big;
                Vector3 d;
                switch (f)
                {
                    case WarFamily.Ember:
                    {
                        // A fan that opens upward and leans the way the blow went.
                        float lean = Mathf.Lerp(-1.15f, 1.15f, u) + FRnd(-0.12f, 0.12f);
                        d = lift * Mathf.Cos(lean) + side * Mathf.Sin(lean) + normal * FRnd(0.15f, 0.7f);
                        len *= 1f - 0.3f * Mathf.Abs(lean);
                        break;
                    }
                    case WarFamily.Storm:
                    {
                        // Spikes that jump out sideways, left and right in turn.
                        float a = FRnd(-0.5f, 0.9f), way = (k & 1) == 0 ? 1f : -1f;
                        d = side * (way * Mathf.Cos(a)) + lift * Mathf.Sin(a) + normal * FRnd(0.1f, 0.5f);
                        break;
                    }
                    default:
                    {
                        // Long blades all around the point, leaning with the blow.
                        float a = turn + (k + FRnd(-0.3f, 0.3f)) * 6.2832f / n;
                        d = side * Mathf.Cos(a) + lift * Mathf.Sin(a) + normal * FRnd(0.2f, 0.65f);
                        break;
                    }
                }
                d.Normalize();
                NewSpike(f, at, d, len, BattleFxHitRules.Stand(f, FRnd()), big, floor);
                if (f != WarFamily.Storm) continue;
                // The fork: a thin jagged line that jumps on from the point of the spike, and one twig.
                Vector3 tip = at + d * len, on = (d + side * FRnd(-0.5f, 0.5f) + lift * FRnd(-0.4f, 0.5f)).normalized;
                NewBolt(f, tip, tip + on * (len * 0.8f), 0.016f * big, 0.05f * big, 0.14f, 0.02f, 4, false);
                if ((k & 1) == 0) NewBolt(f, tip + on * (len * 0.35f), tip + on * (len * 0.35f) + (on + lift * 0.9f).normalized * (len * 0.4f), 0.010f * big, 0.03f, 0.14f, 0.03f, 3, false);
            }
            if (f == WarFamily.Storm && tier > 0 && at.y - g.y > 0.15f && at.y - g.y < 3.5f)
            {
                // A heavy blow of Storm goes to earth.
                int arcs = calm ? 1 : tier;
                for (int k = 0; k < arcs; k++)
                {
                    float a = FRnd() * 6.2832f, r = FRnd(0.35f, 0.9f);
                    Vector3 to = g + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + blow * 0.4f + Vector3.up * 0.02f;
                    NewBolt(f, at, to, 0.020f, 0.11f, 0.2f, 0.03f * k, 6, false);
                }
            }
            HitSparks(f, at, blow, tier, big, calm, floor);
            if (f == WarFamily.Ember)
            {
                // Slag: black lumps with a glowing crack that drop.
                int lumps = calm ? 1 : tier == 0 ? 1 : tier == 1 ? 2 : 4;
                for (int k = 0; k < lumps; k++) HitLump(f, at, blow * FRnd(0.5f, 2f) + lift * FRnd(0.8f, 2.4f) + side * FRnd(-1.2f, 1.2f), FRnd(0.022f, 0.04f) * (0.7f + 0.4f * big), floor, BattleFxHitRules.Edge(f));
            }
            if (!_offline && power >= 0.9f) Glint(at + normal * 0.25f, f, 1.1f * power, 3f, 0.1f);
        }

        /// <summary>The second half of a Void blow: the hole snaps. Black slabs stand out, break and fall, with violet dust.</summary>
        private static void Thump(Vector3 at, Vector3 normal, float power)
        {
            bool calm = FCalm;
            WarFamily f = WarFamily.Void;
            int tier = BattleFxHitRules.Tier(power);
            float big = BattleFxHitRules.Size(tier);
            Vector3 blow = -normal, side, lift;
            HitFrame(blow, out side, out lift);
            Vector3 g = FloorUnder(at);
            float floor = g.y < at.y ? g.y + 0.02f : float.NegativeInfinity;
            HitCore(f, at + normal * 0.04f, big * 0.8f);
            int n = BattleFxHitRules.Allowed(BattleFxHitRules.Splinters(f, tier, calm), _spikeLive);
            float turn = FRnd() * 6.2832f;
            for (int k = 0; k < n; k++)
            {
                float a = turn + (k + FRnd(-0.3f, 0.3f)) * 6.2832f / n;
                Vector3 d = (side * Mathf.Cos(a) + lift * Mathf.Sin(a) + normal * FRnd(0.1f, 0.5f)).normalized;
                NewSpike(f, at, d, BattleFxHitRules.Length(f, k, FRnd()) * big, BattleFxHitRules.Stand(f, FRnd()), big, floor);
            }
            int lumps = calm ? 1 : tier == 0 ? 2 : tier == 1 ? 3 : 5;
            for (int k = 0; k < lumps; k++)
            {
                float a = FRnd() * 6.2832f;
                HitLump(f, at, (side * Mathf.Cos(a) + lift * Mathf.Sin(a)) * FRnd(0.8f, 2f) + blow * FRnd(0.2f, 1.2f) + Vector3.up * FRnd(0.3f, 1.2f), FRnd(0.025f, 0.05f) * (0.7f + 0.4f * big), floor, BattleFxFamilyRules.Deep(f));
            }
            n = BattleFxHitRules.Sparks(tier, calm);
            for (int k = 0; k < n; k++)
            {
                int i = NewPart();
                if (i < 0) break;
                float a = FRnd() * 6.2832f;
                _fp[i].Kind = KDust; _fp[i].F = f; _fp[i].P = at + FDir() * 0.08f;
                _fp[i].V = (side * Mathf.Cos(a) + lift * Mathf.Sin(a)) * (FRnd(0.4f, 1.3f) * big) + blow * FRnd(0.2f, 1f);
                _fp[i].Grav = 1.5f; _fp[i].Drag = 2.5f; _fp[i].Life = FRnd(0.4f, 0.65f); _fp[i].Su = FRnd(0.012f, 0.022f); _fp[i].Floor = floor;
                _fp[i].C0 = Tone(BattleFxFamilyRules.Deep(f), 0.75f); _fp[i].C1 = Tone(BattleFxFamilyRules.Deep(f), 0.3f);
            }
            if (!_offline && power >= 0.9f) Glint(at + normal * 0.25f, f, 0.9f * power, 2.6f, 0.1f);
        }

        /// <summary>Two ways across the blow: one level, one upward (for a blow straight up or down, taken from the camera).</summary>
        private static void HitFrame(Vector3 blow, out Vector3 side, out Vector3 lift)
        {
            side = Vector3.Cross(Vector3.up, blow);
            if (side.sqrMagnitude < 0.01f) side = _camRight;
            side.Normalize();
            lift = Vector3.Cross(blow, side);
            if (lift.sqrMagnitude < 1e-4f) lift = Vector3.up;
            lift.Normalize();
            if (lift.y < 0f) lift = -lift;
        }

        private static void NewSpike(WarFamily f, Vector3 at, Vector3 dir, float len, float stand, float big, float floor)
        {
            int i = NewPart();
            if (i < 0) return;
            _spikeLive++;
            _fp[i].Kind = KSpike; _fp[i].F = f; _fp[i].Home = at; _fp[i].U = dir * len; _fp[i].Sw = len * BattleFxHitRules.Thick(f) * FRnd(0.8f, 1.2f);
            _fp[i].Su = FRnd() * 6.2832f; _fp[i].H = stand; _fp[i].Life = stand + FRnd(0.30f, 0.45f);
            _fp[i].V = dir * (FRnd(0.8f, 2.2f) * Mathf.Sqrt(big)) + Vector3.up * FRnd(0.4f, 1.6f); _fp[i].Om = FDir() * FRnd(5f, 12f);
            _fp[i].Grav = 9.8f; _fp[i].Floor = floor; _fp[i].Dark = false;
        }

        /// <summary>The very short bright core: a thin four pointed glint turned to the camera, with a dark heart behind it.</summary>
        private static void HitCore(WarFamily f, Vector3 at, float big)
        {
            int i = NewPart();
            if (i < 0) return;
            _fp[i].Kind = KCore; _fp[i].F = f; _fp[i].P = at; _fp[i].Su = 0.26f * big; _fp[i].H = FRnd(-0.4f, 0.4f); _fp[i].Life = BattleFxHitRules.CoreSeconds;
        }

        /// <summary>Sparks that fly on the way the blow went and fall to the floor.</summary>
        private static void HitSparks(WarFamily f, Vector3 at, Vector3 blow, int tier, float big, bool calm, float floor)
        {
            int n = BattleFxHitRules.Sparks(tier, calm);
            Color hot = BattleFxHitRules.Edge(f), cool = BattleFxHitRules.Lit(f);
            for (int k = 0; k < n; k++)
            {
                int i = NewPart();
                if (i < 0) break;
                if (f == WarFamily.Glass)
                {
                    // Glass throws slivers of ice that tumble, not sparks.
                    Vector3 u = FDir();
                    _fp[i].Kind = KShard; _fp[i].Su = FRnd(0.02f, 0.05f) * (0.7f + 0.3f * big); _fp[i].Sw = FRnd(0.008f, 0.016f); _fp[i].U = u * _fp[i].Su; _fp[i].W = Vector3.Cross(u, FDir()).normalized * _fp[i].Sw;
                    _fp[i].Om = FDir() * FRnd(6f, 14f); _fp[i].Life = FRnd(0.3f, 0.5f);
                    _fp[i].C0 = Tone(hot, 1f); _fp[i].C1 = Tone(cool, 0.8f);
                }
                else
                {
                    _fp[i].Kind = KStreak; _fp[i].Su = 0.11f; _fp[i].Sw = 0.022f * (0.8f + 0.3f * big); _fp[i].Life = FRnd(0.35f, 0.65f);
                    _fp[i].C0 = Tone(hot, 1f); _fp[i].C1 = Tone(cool, 0.85f);
                }
                _fp[i].F = f; _fp[i].P = at + FDir() * 0.04f;
                _fp[i].V = blow * (FRnd(1.5f, 4.5f) * Mathf.Sqrt(big)) + FDir() * 1.6f + Vector3.up * FRnd(0.8f, 2.6f);
                _fp[i].Grav = 9.8f; _fp[i].Drag = 0.5f; _fp[i].Floor = floor;
            }
        }

        private static void HitLump(WarFamily f, Vector3 at, Vector3 v, float half, float floor, Color crack)
        {
            int i = NewPart();
            if (i < 0) return;
            Vector3 u = FDir();
            _fp[i].Kind = KBlock; _fp[i].F = f; _fp[i].Dark = true; _fp[i].P = at + FDir() * 0.05f; _fp[i].V = v;
            _fp[i].Su = half; _fp[i].Sw = half; _fp[i].U = u * half; _fp[i].W = Vector3.Cross(u, FDir()).normalized * half;
            _fp[i].Om = FDir() * FRnd(2f, 6f); _fp[i].Grav = 9.8f; _fp[i].Drag = 0.4f; _fp[i].Floor = float.IsNegativeInfinity(floor) ? floor : floor + half; _fp[i].Life = FRnd(0.6f, 0.9f);
            _fp[i].C0 = Tone(f == WarFamily.Ember ? new Color(0.035f, 0.012f, 0.008f) : new Color(0.012f, 0.008f, 0.02f), 1f); _fp[i].C1 = Tone(crack, 0.8f);
        }

        // ------------------------------------------------------------------ a splinter over its life

        /// <summary>Lets the point of a splinter break off when its time has come, and moves the loose point.</summary>
        private static void StepSpike(ref FPart p, float dt)
        {
            if (!p.Dark)
            {
                if (p.Age < p.H) return;
                // It breaks: the point becomes a loose piece, the stub stays.
                p.Dark = true;
                p.P = p.Home + p.U * BattleFxHitRules.Stub;
                p.W = p.U * (1f - BattleFxHitRules.Stub);
            }
            p.V.y -= p.Grav * dt;
            p.P += p.V * dt;
            if (p.P.y < p.Floor) { p.P.y = p.Floor; p.V = Vector3.zero; p.Om = Vector3.zero; }
            if (p.Om.sqrMagnitude > 0.0001f)
            {
                float len = p.W.magnitude;
                p.W = (p.W + Vector3.Cross(p.Om, p.W) * dt).normalized * len;
            }
        }

        private static void DrawSpike(ref FPart p)
        {
            if (!p.Dark)
            {
                float o = BattleFxHitRules.Out(p.Age);
                Splinter(p.F, p.Home, p.U * o, p.Sw * (0.55f + 0.45f * Mathf.Min(1f, o)), p.Su, 1f, 1f - 0.5f * p.Age / Mathf.Max(0.01f, p.H));
                return;
            }
            float s = Mathf.Clamp01((p.Age - p.H) / Mathf.Max(0.01f, p.Life - p.H));
            // The stub sinks back into the wound in the first half.
            float stub = 1f - Mathf.Clamp01(s * 2f);
            if (stub > 0.02f) Splinter(p.F, p.Home, p.U * (BattleFxHitRules.Stub * stub), p.Sw * (0.5f + 0.5f * stub), p.Su, 1f, 0.3f * stub);
            // The point flies on, tumbles, shrinks a little and is gone: never a fade of the whole sheet.
            float small = 1f - 0.45f * s, alpha = s < 0.75f ? 1f : (1f - s) / 0.25f;
            Splinter(p.F, p.P, p.W * small, p.Sw * (1f - BattleFxHitRules.Stub * 0.5f) * small, p.Su, alpha, 0.45f * (1f - s));
        }

        /// <summary>
        /// One three sided splinter of crystal from the middle of its root along its axis to its point. Only the faces that
        /// look at the camera are drawn (the game draws one side of a face), each in its own shade between the dark body
        /// and the lit face, and each with a hot line on one edge.
        /// </summary>
        private static void Splinter(WarFamily f, Vector3 root, Vector3 axis, float half, float roll, float alpha, float heat)
        {
            float len = axis.magnitude;
            if (len < 0.004f || alpha <= 0.01f) return;
            Vector3 along = axis / len, x = Vector3.Cross(along, Vector3.up);
            if (x.sqrMagnitude < 0.01f) x = Vector3.Cross(along, Vector3.right);
            x.Normalize();
            Vector3 y = Vector3.Cross(along, x), tip = root + axis, heart = root + axis * 0.3f;
            Vector3 toLight = Vector3.up * 0.8f + _camRight * 0.4f - _camFwd * 0.45f;
            float night = BattleFxHitRules.NightBody(_famEye);
            Color body = BattleFxHitRules.Body(f), lit = BattleFxHitRules.Lit(f), edge = BattleFxHitRules.Edge(f);
            if (f == WarFamily.Void) edge *= VoidGlow;
            Vector2 c0 = BattleFxHitRules.Corner(0, roll);
            Vector3 a = root + (x * c0.x + y * c0.y) * half;
            for (int k = 0; k < 3; k++)
            {
                Vector2 c1 = BattleFxHitRules.Corner(k + 1, roll);
                Vector3 b = root + (x * c1.x + y * c1.y) * half;
                Vector3 n = Vector3.Cross(b - a, tip - a), mid = (a + b + tip) / 3f;
                if (Vector3.Dot(n, mid - heart) < 0f) n = -n;
                if (Vector3.Dot(n, _camPos - mid) > 0f)
                {
                    float shade = BattleFxHitRules.Shade(n, toLight);
                    Color face = Color.Lerp(body, lit, shade) * night, low = face * 0.6f;
                    face.a = alpha; low.a = alpha;
                    FTri(true, a, b, tip, low, low, face);
                    if (heat > 0.02f) FLine(false, a, tip, half * 0.32f, half * 0.06f, Tone(edge, 0.55f * heat * alpha), Tone(edge, heat * alpha));
                }
                a = b;
            }
        }

        /// <summary>The bright core of a hit (four thin rays and a dark heart), or the closing hole of a Void blow.</summary>
        private static void DrawCore(ref FPart p, float t)
        {
            float night = BattleFxHitRules.NightBody(_famEye);
            if (p.Kind == KHole)
            {
                float r = p.Su * (1f - t * t) + 0.01f, w = 0.014f + r * 0.06f;
                Color dark = Tone(BattleFxHitRules.Body(WarFamily.Void) * (0.5f * night), 0.94f), rim = Tone(BattleFxHitRules.Edge(WarFamily.Void), (0.5f + 0.5f * t) * VoidGlow);
                int seed = (int)(p.H * 1000f);
                Vector3 last = HoleCorner(ref p, 0, r, seed);
                for (int k = 1; k <= 6; k++)
                {
                    Vector3 v = HoleCorner(ref p, k % 6, r, seed);
                    FTri(true, p.P, last, v, dark, dark, dark);
                    FLine(false, last, v, w, w, rim, rim);
                    last = v;
                }
                return;
            }
            float grow = 0.55f + 0.45f * Mathf.Sqrt(t), fade = 1f - t * t;
            Color hot = Tone(BattleFxHitRules.Edge(p.F), fade), end = Tone(BattleFxHitRules.Lit(p.F), 0.6f * fade);
            Color heart = Tone(BattleFxHitRules.Body(p.F) * night, 0.6f * fade);
            float hr = p.Su * 0.30f;
            FQuad(true, p.P - _camRight * hr, p.P + _camUp * hr, p.P + _camRight * hr, p.P - _camUp * hr, heart, heart, heart, heart);
            for (int k = 0; k < 4; k++)
            {
                float a = p.H + k * 1.5708f, reach = p.Su * grow * ((k & 1) == 0 ? 1f : 0.55f);
                Vector3 d = _camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a), s = (_camUp * Mathf.Cos(a) - _camRight * Mathf.Sin(a)) * (p.Su * 0.055f);
                FQuad(false, p.P - d * (reach * 0.06f), p.P + d * (reach * 0.22f) + s, p.P + d * reach, p.P + d * (reach * 0.22f) - s, hot, hot, end, hot);
            }
        }

        private static Vector3 HoleCorner(ref FPart p, int k, float r, int seed)
        {
            float a = p.H + k * 1.0472f, far = r * (0.82f + 0.3f * BattleFxFamilyRules.Hash(seed, k));
            return p.P + (_camRight * Mathf.Cos(a) + _camUp * Mathf.Sin(a)) * far;
        }

        // ------------------------------------------------------------------ for pictures

        /// <summary>
        /// Shows the light, the heavy and the charged hit of a family side by side 3 m in front of the camera, at once and
        /// again every 0.8 s for five seconds: family 0 Ember, 1 Storm, 2 Void, 3 Glass (anything else: all four in rows).
        /// View 0: the blow goes across the picture (seen from the side). View 1: the blow goes away from the camera (seen
        /// from behind the one who strikes).
        /// </summary>
        public static void DebugHits(int family, int view)
        {
            if (!FamilyReady()) return;
            _hitDbgFamily = family; _hitDbgView = view; _hitDbgLeft = 5f; _hitDbgNext = 0f;
            _famAwake = true;
        }

        private static void ResetHitDebug() { _hitDbgLeft = 0f; _hitDbgNext = 0f; }

        private static void StepHitDebug(float dt)
        {
            if (_hitDbgLeft <= 0f) return;
            _hitDbgLeft -= dt;
            _hitDbgNext -= dt;
            if (_hitDbgNext > 0f) return;
            _hitDbgNext = 0.8f;
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            if (cam == null) return;
            Vector3 flat = new Vector3(cam.forward.x, 0f, cam.forward.z);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 right = new Vector3(flat.z, 0f, -flat.x), blow = _hitDbgView == 1 ? flat : right;
            bool all = _hitDbgFamily < 0 || _hitDbgFamily > 3;
            for (int i = all ? 0 : _hitDbgFamily; i <= (all ? 3 : _hitDbgFamily); i++)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    Vector3 at = cam.position + flat * (3f + (all ? i * 1.2f : 0f)) + right * ((tier - 1) * 1.3f), gn, ground = Ground(at, out gn);
                    if (ground.y >= at.y) ground = at - Vector3.up * 1.4f;
                    Hit((WarFamily)i, new Vector3(at.x, ground.y + 1.25f, at.z), -blow, tier == 0 ? 0.5f : tier == 1 ? 1f : 1.6f);
                }
            }
        }
    }
}
