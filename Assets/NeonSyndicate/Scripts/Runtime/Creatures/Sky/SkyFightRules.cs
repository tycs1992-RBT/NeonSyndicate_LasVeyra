using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The attacks a flyer has in the air. Every one shows a sign first and has its own answer.</summary>
    public enum SkyMove { None, TalonPass, VoidSpit, TailWhip, Stoop, WingGale, BeakChain, GaleLane, FeatherStorm, FireSweep, EmberMines, ClawFall, DarkPull, NightDive, Count }

    /// <summary>
    /// The pure numbers of the fights in the air: who notices a flying pair, how many come at once, how fast they are, how long a sign
    /// stands before the blow, what a bite, a breath and a dive reach, and how much the pet helps him to come level with his prey.
    /// </summary>
    public static class SkyFightRules
    {
        /// <summary>A flying pair is noticed this near after this long, never in the first seconds of a flight.</summary>
        public const float Notice = 60f, NoticeSeconds = 1.5f, FirstSeconds = 20f;
        /// <summary>They give up this far from where they woke, after this long without a hit, after this long of his race.</summary>
        public const float LeaveAt = 160f, LeaveAfter = 25f, RaceAway = 6f, SecondAfter = 8f, LandedWait = 8f;
        /// <summary>A challenger of the land comes at the earliest this long after the last one.</summary>
        public const float ChallengeAfter = 26f, ChallengeRest = 100f;
        /// <summary>He locks on to a flyer this near and this close to the middle of the screen.</summary>
        public const float LockReach = 80f, LockAngle = 35f;
        /// <summary>The air roll: how long, how far, how long it rests.</summary>
        public const float RollSeconds = 0.4f, RollWay = 7f, RollRest = 0.7f;
        /// <summary>A hit flyer tumbles this long and this deep.</summary>
        public const float TumbleSeconds = 2f, TumbleDeep = 9f;
        /// <summary>After a tumble it stays steady this long, so that a fight is more than one long fall. A bite as it comes always works again after MetRest.</summary>
        public const float SteadyWild = 6f, SteadyGuard = 9f, MetRest = 3.5f;
        /// <summary>One that gives up is out of sight after this long, and nobody hunts him for a while after a hunt.</summary>
        public const float GoSeconds = 4.5f, HuntRest = 25f;

        /// <summary>How many fight him at once (0 story, 1 balanced, 2 veteran).</summary>
        public static int AtOnce(int difficulty) { return Mathf.Clamp(difficulty, 0, 2) + 1; }

        /// <summary>What a hit takes from him before armour.</summary>
        public static float Damage(int difficulty) { return difficulty <= 0 ? 18f : difficulty == 1 ? 20f : 22f; }

        /// <summary>A flyer has to last against a grown pet.</summary>
        public static float Health(float species, int stage) { return species * (stage >= 3 ? 3.5f : stage == 2 ? 1.6f : 1f); }

        /// <summary>The health of a guardian of the sky. Without a flying pet he fights it on foot and it is weaker.</summary>
        public static float GuardianHealth(int stage, bool winged, int difficulty)
        {
            float h = !winged ? 3500f : stage >= 3 ? 5200f : 3000f;
            return difficulty <= 0 ? h * 0.8f : h;
        }

        public static bool Guardian(SkyMove m) { return m >= SkyMove.GaleLane && m < SkyMove.Count; }

        /// <summary>Seconds the sign stands before the blow lands. A guardian in its second half is a little faster.</summary>
        public static float Sign(SkyMove m, bool late)
        {
            float s;
            switch (m)
            {
                case SkyMove.TalonPass: s = 0.9f; break;
                case SkyMove.VoidSpit: s = 0.7f; break;
                case SkyMove.TailWhip: s = 0.6f; break;
                case SkyMove.Stoop: s = 1.1f; break;
                case SkyMove.WingGale: s = 0.8f; break;
                case SkyMove.BeakChain: s = 0.6f; break;
                case SkyMove.GaleLane: s = 1f; break;
                case SkyMove.FeatherStorm: s = 0.9f; break;
                case SkyMove.FireSweep: s = 1.1f; break;
                case SkyMove.EmberMines: s = 0.7f; break;
                case SkyMove.ClawFall: s = 1.3f; break;
                case SkyMove.DarkPull: s = 1f; break;
                case SkyMove.NightDive: s = 1.6f; break;
                default: s = 1f; break;
            }
            return late ? s - 0.15f : s;
        }

        /// <summary>Seconds it hangs open after an attack: that is his moment.</summary>
        public static float Open(SkyMove m, bool missed)
        {
            switch (m)
            {
                case SkyMove.Stoop: return missed ? 2.4f : 1.4f;
                case SkyMove.ClawFall:
                case SkyMove.NightDive: return missed ? 3f : 1.6f;
                case SkyMove.TalonPass:
                case SkyMove.GaleLane: return missed ? 1.8f : 1.1f;
                case SkyMove.TailWhip: return 0.8f;
                default: return 1.3f;
            }
        }

        /// <summary>Seconds between the end of one attack and the sign of the next.</summary>
        public static float Rest(int difficulty, bool guardian) { return (difficulty <= 0 ? 2.6f : difficulty == 1 ? 1.9f : 1.4f) * (guardian ? 0.75f : 1f); }

        /// <summary>Which way one goes that gives up (1 right, -1 left of his way): the side it is on, never the way he flies himself.</summary>
        public static float GoSide(Vector3 ahead, Vector3 off)
        {
            float side = ahead.z * off.x - ahead.x * off.z;
            return side < 0f ? -1f : 1f;
        }

        /// <summary>How fast it flies against the pace of the pair: a race always outruns it.</summary>
        public static float Pace(float cruise, bool strikes) { return Mathf.Max(12f, cruise * (strikes ? 1.35f : 1.05f)); }

        /// <summary>The next attack from where the two are. Two times the same only when nothing else fits.</summary>
        public static SkyMove Pick(int kind, float far, float behind, bool late, float dice, SkyMove last)
        {
            SkyMove a, b, c;
            switch (kind)
            {
                case 1: a = SkyMove.Stoop; b = SkyMove.WingGale; c = SkyMove.BeakChain; break;
                case 2: a = SkyMove.GaleLane; b = SkyMove.FeatherStorm; c = late ? SkyMove.Stoop : SkyMove.GaleLane; break;
                case 3: a = SkyMove.FireSweep; b = SkyMove.EmberMines; c = late ? SkyMove.ClawFall : SkyMove.FireSweep; break;
                case 4: a = SkyMove.TalonPass; b = SkyMove.DarkPull; c = late ? SkyMove.NightDive : SkyMove.TalonPass; break;
                default:
                    if (behind > 120f && far < 9f && last != SkyMove.TailWhip) return SkyMove.TailWhip;
                    a = SkyMove.TalonPass; b = SkyMove.VoidSpit; c = SkyMove.TalonPass; break;
            }
            SkyMove m = dice < 0.42f ? a : dice < 0.72f ? b : c;
            if (m == last) m = m == a ? b : a;
            return m;
        }

        /// <summary>How fast the pet climbs or sinks by itself towards the height of what he has locked: a third of the difference a second.</summary>
        public static float Level(float difference) { return Mathf.Abs(difference) < 0.6f ? 0f : Mathf.Clamp(difference * 0.75f, -11f, 11f); }

        /// <summary>True when a point (seen from the mouth, z forward, y up) is in the wide jaws of a flying pet: 70 degrees wide, 40 up and down.</summary>
        public static bool Bites(Vector3 at, float reach, float girth)
        {
            float far = at.magnitude - girth;
            if (far > reach) return false;
            if (far < 1.8f) return true;
            float flat = Mathf.Sqrt(at.x * at.x + at.z * at.z);
            return Mathf.Abs(Mathf.Atan2(at.x, at.z)) * Mathf.Rad2Deg <= 48f && Mathf.Abs(Mathf.Atan2(at.y, Mathf.Max(0.1f, flat))) * Mathf.Rad2Deg <= 48f;
        }

        /// <summary>True when a point is in a cone of this many degrees (the whole opening) and this reach along a direction.</summary>
        public static bool InCone(Vector3 to, Vector3 dir, float degrees, float reach, float girth)
        {
            float far = to.magnitude;
            if (far - girth > reach) return false;
            if (far < 1.5f + girth) return true;
            float cos = Vector3.Dot(to / far, dir.normalized);
            float slack = Mathf.Atan2(girth, far) * Mathf.Rad2Deg;
            return Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg <= degrees * 0.5f + slack;
        }

        /// <summary>How far a point is from the way between two places.</summary>
        public static float FromLane(Vector3 a, Vector3 b, Vector3 at)
        {
            Vector3 way = b - a;
            float len = way.sqrMagnitude;
            float t = len < 1e-4f ? 0f : Mathf.Clamp01(Vector3.Dot(at - a, way) / len);
            return (at - (a + way * t)).magnitude;
        }

        /// <summary>Where he will be when the blow lands, with a little less than his whole speed, so that a straight flight is hit and a turn is not.</summary>
        public static Vector3 Lead(Vector3 at, Vector3 speed, float seconds) { return at + Vector3.ClampMagnitude(speed, 30f) * (seconds * 0.92f); }

        /// <summary>Does the storm of a hidden place let the pair through? A master passes any, a senior only the crystal its heart wears.</summary>
        public static bool StormOpens(int stage, int heart, int storm) { return stage >= 3 || (stage == 2 && heart == storm); }

        /// <summary>The place in a flying wave of a breach: three rows of a third each, one behind the other, spread to both sides.</summary>
        public static Vector3 WaveSpot(int i, int count)
        {
            int row = Mathf.Max(1, Mathf.CeilToInt(count / 3f)), r = i / row, k = i % row;
            return new Vector3((k - (row - 1) * 0.5f) * 2.2f, (k % 2) * 0.7f, -9f * r);
        }
    }
}
