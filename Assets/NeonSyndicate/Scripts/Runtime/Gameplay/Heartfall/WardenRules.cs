using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Every attack the Wardens have.</summary>
    public enum WardenMove
    {
        None, GateSlam, BrallCharge, PaneWall, DoorSlam, GateSweep, Stitch, ThreadSweep, SivDive, HuntDive, HuntClaws, HookPull, VaultDrop, MaelMaw, Cut
    }

    /// <summary>The shape a blow fills on the field.</summary>
    public enum WardenShape { RingSelf, RingAim, Lane, Cone, Thread }

    /// <summary>Who of a pair strikes.</summary>
    public enum WardenWho { Man, Beast, Both }

    /// <summary>What the striker does with its body meanwhile.</summary>
    public enum WardenMotion { Stay, Rush, Leap, Pull }

    /// <summary>One attack in numbers: its sign, its shape, what it takes and what answers it.</summary>
    public struct WardenSpec
    {
        public WardenShape Shape;
        public WardenWho Who;
        public WardenMotion Motion;
        /// <summary>Seconds the sign is shown before the blow.</summary>
        public float Sign;
        /// <summary>The share of a fighter's full health it takes.</summary>
        public float Share;
        /// <summary>Metres ahead (lane, cone) or the radius (rings); the half width of a lane in metres or the half angle of a cone in degrees.</summary>
        public float Reach, Wide;
        public BattleAnswer Best;
        public bool Block, Heavy, Low;
    }

    /// <summary>
    /// The numbers, the words and the geometry of the three pairs of Wardens of Heartfall (act 3). Pure: no engine calls, so every
    /// rule here is tested offline (WardenRulesTests).
    /// </summary>
    public static class WardenRules
    {
        public const int Pairs = 3, Plates = 6, OnePlates = 2;
        /// <summary>No sign is ever shorter than this, whatever the Oath and the director ask.</summary>
        public const float LeastSign = 0.45f;
        /// <summary>No blow of a Warden takes more than this share.</summary>
        public const float MostShare = 0.24f;
        /// <summary>The two of a pair never strike closer together than this.</summary>
        public const float Apart = 0.5f;
        public const float Near = 3f, Far = 9f;
        public const float MergeSeconds = 1.8f, FallSeconds = 2.5f, TalkSeconds = 2.6f;
        /// <summary>The Long Thread: healing a second, how near a Link must come, for how long, how far a cut throws them and how long they hang.</summary>
        public const float ThreadHeals = 0.02f, ThreadReach = 0.9f, ThreadHold = 0.25f, ThreadThrow = 4f, ThreadHang = 1.2f, ThreadDash = 0.7f;
        /// <summary>The Low Vault: the one that stands up again has this share of its health.</summary>
        public const float RiseShare = 0.6f;
        /// <summary>A body counts as on the floor at this health (the last point is never taken).</summary>
        public const float FloorHealth = 1.5f;
        /// <summary>At most this share of a Warden's health goes within so many seconds, however great the attack: no fight of theirs is skipped.</summary>
        public const float MostBurst = 0.22f, BurstSeconds = 6f;

        private static readonly string[] Men = { "Kaerd", "Nhalia Threnn", "Orrun Dask" };
        private static readonly string[] Beasts = { "Brall", "Siv", "Mael" };
        private static readonly string[] TwoTitles = { "KAERD AND BRALL", "NHALIA THRENN AND SIV", "ORRUN DASK AND MAEL" };
        private static readonly string[] OneTitles = { "THE SHUT GATE", "THE LONG HUNT OF THRENN", "THE LOW VAULT" };
        private static readonly string[] Ranks = { "Warden of the Shut Gate", "Warden of the Long Thread", "Warden of the Low Vault" };
        private static readonly string[] Teach = { "Perfect guard breaks the Gate.", "Cut their thread: Link, or roll through.", "Down both at once." };
        private static readonly string[] Shorts = { "guard at the last moment", "cut the thread, or roll through it", "down both at once" };
        private static readonly string[] ManFiles = { "warden_kaerd", "warden_threnn", "warden_dask" };
        private static readonly string[] OneFiles = { "warden_gate", "warden_hunt", "warden_vault" };
        private static readonly string[] BeastFiles = { "beast_brall", "beast_siv", "beast_mael" };
        private static readonly float[] ManSizes = { 1.25f, 1.2f, 1.35f }, OneSizes = { 2.15f, 2f, 2.25f }, BeastSizes = { 0.75f, 0.7f, 0.75f };
        private static readonly float[] EnterAngle = { 0f, 180f, 60f }, EnterFar = { 50f, 40f, 40f };

        // Four lines each: stepping in, the answer landed, becoming one, falling.
        private static readonly string[] Lines =
        {
            "The Gate is shut. Turn back.", "A hinge. Only a hinge.", "Brall. To me. We close.", "The Gate stands open.",
            "One thread, two hands. Find the end.", "Siv! The thread!", "Then we hunt as one.", "The thread runs out.",
            "Down here nothing rises twice. But us.", "Up, Mael. Not yet.", "The Vault takes us both.", "Low, and lower still."
        };

        public static int At(int pair) { return Mathf.Clamp(pair, 0, Pairs - 1); }
        public static string Man(int pair) { return Men[At(pair)]; }
        public static string Beast(int pair) { return Beasts[At(pair)]; }
        public static string Title(int pair, bool one) { return one ? OneTitles[At(pair)] : TwoTitles[At(pair)]; }
        public static string Rank(int pair) { return Ranks[At(pair)]; }
        public static string Teaches(int pair) { return Teach[At(pair)]; }
        /// <summary>The same in few words, for the line that stays on the screen.</summary>
        public static string Short(int pair) { return Shorts[At(pair)]; }
        /// <summary>A spoken line: 0 stepping in, 1 the answer landed, 2 becoming one, 3 falling.</summary>
        public static string Line(int pair, int which) { return Lines[At(pair) * 4 + Mathf.Clamp(which, 0, 3)]; }
        public static string SuitFile(int pair, bool one) { return one ? OneFiles[At(pair)] : ManFiles[At(pair)]; }
        public static string BeastFile(int pair) { return BeastFiles[At(pair)]; }
        public static float SuitSize(int pair, bool one) { return one ? OneSizes[At(pair)] : ManSizes[At(pair)]; }
        public static float BeastSize(int pair) { return BeastSizes[At(pair)]; }
        public static WarFamily Family(int pair) { return At(pair) == 0 ? WarFamily.Glass : At(pair) == 1 ? WarFamily.Storm : WarFamily.Void; }
        /// <summary>The pet whose 62 bone frame the worn body follows, and the pet whose grown skeleton the beast has.</summary>
        public static string SuitKind(int pair) { return At(pair) == 1 ? "neon_jackal" : "ash_warden"; }
        public static string BeastKind(int pair) { return At(pair) == 1 ? "violet_wyvern" : "ash_warden"; }
        /// <summary>Siv flies.</summary>
        public static bool BeastFlies(int pair) { return At(pair) == 1; }
        /// <summary>Where a pair steps in: the angle on the field and how far out.</summary>
        public static float EnterAt(int pair, out float far) { far = EnterFar[At(pair)]; return EnterAngle[At(pair)]; }

        /// <summary>How long a sign is shown: the Oath and a pressing director shorten it, never under the least.</summary>
        public static float Sign(float seconds, float quick, float press)
        {
            return Mathf.Max(LeastSign, seconds * Mathf.Clamp(press, 0.9f, 1.2f) / Mathf.Max(1f, quick));
        }

        /// <summary>The wait after an attack before the next sign.</summary>
        public static float Rest(int pair, bool one, float quick, float press, float roll)
        {
            float rest = (one ? 1.5f : 1.9f) + (At(pair) == 1 ? -0.3f : 0f) + 0.8f * Mathf.Clamp01(roll);
            return Mathf.Max(Apart + 0.2f, rest * Mathf.Max(0.5f, press) / Mathf.Max(1f, quick));
        }

        /// <summary>The attack in numbers. First: the slow first Gate Slam that teaches the guard.</summary>
        public static WardenSpec Spec(WardenMove m, bool first)
        {
            WardenSpec s = new WardenSpec { Best = BattleAnswer.Slip, Block = true };
            switch (m)
            {
                case WardenMove.GateSlam: Set(ref s, WardenShape.RingSelf, WardenWho.Man, WardenMotion.Stay, first ? 1.6f : 1.1f, 0.18f, 4.6f, 0f, BattleAnswer.Parry, true, true, false); break;
                case WardenMove.BrallCharge: Set(ref s, WardenShape.Lane, WardenWho.Beast, WardenMotion.Rush, 1.0f, 0.16f, 14f, 1.3f, BattleAnswer.Parry, true, true, false); break;
                case WardenMove.PaneWall: Set(ref s, WardenShape.Lane, WardenWho.Both, WardenMotion.Stay, 0.9f, 0.12f, 12f, 4f, BattleAnswer.Slip, false, false, true); break;
                case WardenMove.DoorSlam: Set(ref s, WardenShape.RingSelf, WardenWho.Man, WardenMotion.Stay, 1.2f, 0.2f, 5.4f, 0f, BattleAnswer.Parry, true, true, false); break;
                case WardenMove.GateSweep: Set(ref s, WardenShape.Cone, WardenWho.Man, WardenMotion.Stay, 0.9f, 0.14f, 6.5f, 60f, BattleAnswer.Parry, true, false, false); break;
                case WardenMove.Stitch: Set(ref s, WardenShape.Lane, WardenWho.Man, WardenMotion.Rush, 0.6f, 0.07f, 16f, 0.9f, BattleAnswer.Slip, true, false, false); break;
                case WardenMove.ThreadSweep: Set(ref s, WardenShape.Thread, WardenWho.Both, WardenMotion.Rush, 0.8f, 0.1f, 14f, ThreadReach, BattleAnswer.Slip, false, false, true); break;
                case WardenMove.SivDive: Set(ref s, WardenShape.RingAim, WardenWho.Beast, WardenMotion.Leap, 1.0f, 0.12f, 4f, 0f, BattleAnswer.Guard, true, true, false); break;
                case WardenMove.HuntDive: Set(ref s, WardenShape.RingAim, WardenWho.Man, WardenMotion.Leap, 1.0f, 0.16f, 4.5f, 0f, BattleAnswer.Slip, true, true, false); break;
                case WardenMove.HuntClaws: Set(ref s, WardenShape.Cone, WardenWho.Man, WardenMotion.Stay, 0.5f, 0.06f, 4.2f, 50f, BattleAnswer.Guard, true, false, false); break;
                case WardenMove.HookPull: Set(ref s, WardenShape.Lane, WardenWho.Man, WardenMotion.Pull, 1.0f, 0.12f, 15f, 0.8f, BattleAnswer.Slip, false, false, false); break;
                case WardenMove.VaultDrop: Set(ref s, WardenShape.RingAim, WardenWho.Man, WardenMotion.Leap, 1.2f, 0.2f, 5f, 0f, BattleAnswer.Slip, false, true, false); break;
                case WardenMove.MaelMaw: Set(ref s, WardenShape.Cone, WardenWho.Beast, WardenMotion.Stay, 1.0f, 0.14f, 8f, 32f, BattleAnswer.Guard, true, false, false); break;
                default: Set(ref s, WardenShape.Cone, WardenWho.Man, WardenMotion.Stay, 0.5f, 0.06f, 3.4f, 45f, BattleAnswer.Guard, true, false, false); break;
            }
            s.Share = Mathf.Min(s.Share, MostShare);
            s.Sign = Mathf.Max(s.Sign, LeastSign);
            return s;
        }

        private static void Set(ref WardenSpec s, WardenShape shape, WardenWho who, WardenMotion motion, float sign, float share, float reach, float wide, BattleAnswer best, bool block, bool heavy, bool low)
        {
            s.Shape = shape;
            s.Who = who;
            s.Motion = motion;
            s.Sign = sign;
            s.Share = share;
            s.Reach = reach;
            s.Wide = wide;
            s.Best = best;
            s.Block = block;
            s.Heavy = heavy;
            s.Low = low;
        }

        /// <summary>
        /// The next attack of a pair: two bodies or one, whether the beast can act, whether the thread holds (pair 1), how far the
        /// nearest fighter is, and what came last (never the same twice). Roll runs from 0 to 1.
        /// </summary>
        public static WardenMove Next(int pair, bool one, bool beast, bool thread, float far, WardenMove last, float roll)
        {
            WardenMove a, b, c;
            switch (At(pair))
            {
                case 0:
                    if (one) { a = WardenMove.DoorSlam; b = WardenMove.GateSweep; c = WardenMove.DoorSlam; }
                    else { a = WardenMove.GateSlam; b = beast ? WardenMove.BrallCharge : WardenMove.Cut; c = beast ? WardenMove.PaneWall : WardenMove.GateSlam; }
                    break;
                case 1:
                    if (one) { a = WardenMove.HuntDive; b = WardenMove.Stitch; c = WardenMove.HuntClaws; }
                    else { a = WardenMove.Stitch; b = beast ? WardenMove.SivDive : WardenMove.Cut; c = beast && thread ? WardenMove.ThreadSweep : WardenMove.Cut; }
                    break;
                default:
                    if (one) { a = WardenMove.VaultDrop; b = WardenMove.HookPull; c = WardenMove.MaelMaw; }
                    else { a = WardenMove.HookPull; b = beast ? WardenMove.MaelMaw : WardenMove.Cut; c = WardenMove.VaultDrop; }
                    break;
            }
            // A ring round himself is no use against somebody far off, and a small cut neither.
            int pick = Mathf.Clamp((int)(Mathf.Clamp01(roll) * 3f), 0, 2);
            for (int n = 0; n < 3; n++)
            {
                WardenMove m = pick == 0 ? a : pick == 1 ? b : c;
                bool close = m == WardenMove.GateSlam || m == WardenMove.DoorSlam || m == WardenMove.Cut || m == WardenMove.HuntClaws || m == WardenMove.GateSweep;
                if (m != last && (!close || far < Far)) return m;
                pick = (pick + 1) % 3;
            }
            return a != last ? a : b;
        }

        /// <summary>Which of the two loses the next plate (0 the man, 1 the beast), by who struck: each carries half of them.</summary>
        public static int PlateOf(int manLeft, int beastLeft, bool beastStruck)
        {
            if (beastStruck && beastLeft > 0) return 1;
            if (!beastStruck && manLeft > 0) return 0;
            return beastLeft > manLeft ? 1 : 0;
        }

        // ------------------------------------------------------------------ geometry on the ground

        private static float FlatDot(Vector3 a, Vector3 b) { return a.x * b.x + a.z * b.z; }

        /// <summary>How far a point on the ground is from the line between a and b.</summary>
        public static float OffLine(Vector3 p, Vector3 a, Vector3 b)
        {
            float ax = b.x - a.x, az = b.z - a.z, px = p.x - a.x, pz = p.z - a.z, len = ax * ax + az * az;
            float t = len < 1e-6f ? 0f : Mathf.Clamp01((px * ax + pz * az) / len);
            float dx = px - ax * t, dz = pz - az * t;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static bool InRing(Vector3 p, Vector3 centre, float radius)
        {
            float dx = p.x - centre.x, dz = p.z - centre.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        public static bool InLane(Vector3 p, Vector3 a, Vector3 b, float half) { return OffLine(p, a, b) <= half; }

        public static bool InCone(Vector3 p, Vector3 from, Vector3 way, float reach, float halfAngle)
        {
            Vector3 to = new Vector3(p.x - from.x, 0f, p.z - from.z), w = new Vector3(way.x, 0f, way.z);
            float far = to.magnitude, len = w.magnitude;
            if (far > reach) return false;
            if (far < 0.05f || len < 1e-4f) return true;
            return FlatDot(to, w) / (far * len) >= Mathf.Cos(Mathf.Clamp(halfAngle, 0f, 180f) * Mathf.Deg2Rad);
        }

        /// <summary>True when a blow of this shape reaches a point. From: the striker; way: where it looks; aim: the centre of a ring on a target.</summary>
        public static bool Reaches(in WardenSpec s, Vector3 p, Vector3 from, Vector3 way, Vector3 aim, float body)
        {
            switch (s.Shape)
            {
                case WardenShape.RingSelf: return InRing(p, from, s.Reach + body);
                case WardenShape.RingAim: return InRing(p, aim, s.Reach + body);
                case WardenShape.Lane: return InLane(p, from, from + Unit(way) * s.Reach, s.Wide + body);
                case WardenShape.Cone: return InCone(p, from, way, s.Reach + body, s.Wide);
                default: return false;
            }
        }

        public static Vector3 Unit(Vector3 d)
        {
            d.y = 0f;
            float m = d.magnitude;
            return m < 1e-4f ? new Vector3(0f, 0f, 1f) : d / m;
        }

        /// <summary>True when somebody went from one point to another across the line between a and b (on the ground).</summary>
        public static bool Crosses(Vector3 was, Vector3 now, Vector3 a, Vector3 b)
        {
            float d1 = Side(a, b, was), d2 = Side(a, b, now), d3 = Side(was, now, a), d4 = Side(was, now, b);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        private static float Side(Vector3 a, Vector3 b, Vector3 p) { return (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x); }

        /// <summary>The least distance between two lines in the air (a to b and c to d), and the point on the second one nearest the first.</summary>
        public static float LinesApart(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 at)
        {
            Vector3 u = b - a, v = d - c, w = a - c;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float den = uu * vv - uv * uv, s, t;
            if (uu < 1e-6f && vv < 1e-6f) { at = c; return (a - c).magnitude; }
            if (uu < 1e-6f) { s = 0f; t = Mathf.Clamp01(vw / vv); }
            else if (vv < 1e-6f) { t = 0f; s = Mathf.Clamp01(-uw / uu); }
            else
            {
                s = den < 1e-6f ? 0f : Mathf.Clamp01((uv * vw - vv * uw) / den);
                t = Mathf.Clamp01((uv * s + vw) / vv);
                s = Mathf.Clamp01((uv * t - uw) / uu);
            }
            at = c + v * t;
            return (a + u * s - at).magnitude;
        }

        /// <summary>How far from its fighter the Warden of a pair walks between two attacks.</summary>
        public static float Ring(int pair) { return pair == 1 ? 4.5f : 3.2f; }

        /// <summary>A point on the circle the two walk round their target: degrees clockwise from north.</summary>
        public static Vector3 Round(Vector3 centre, float degrees, float radius)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector3(centre.x + Mathf.Sin(r) * radius, centre.y, centre.z + Mathf.Cos(r) * radius);
        }

        /// <summary>Where the two of the Long Thread land when it is cut: each thrown away from the cut along the thread.</summary>
        public static void ThrownApart(Vector3 a, Vector3 b, Vector3 cut, out Vector3 toA, out Vector3 toB)
        {
            Vector3 along = Unit(b - a);
            toA = a - along * (ThreadThrow * 0.5f);
            toB = b + along * (ThreadThrow * 0.5f);
            toA.y = a.y;
            toB.y = b.y;
        }

        /// <summary>The height of a leap at a share of its way (0 and 1 on the ground).</summary>
        public static float Arc(float k, float high) { return Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * high; }

        /// <summary>Health of both as one number for the bar.</summary>
        public static float Life(float a, float fullA, float b, float fullB)
        {
            float full = Mathf.Max(1f, fullA + fullB);
            return Mathf.Clamp01((Mathf.Max(0f, a - 1f) + Mathf.Max(0f, b - 1f)) / full);
        }
    }
}
