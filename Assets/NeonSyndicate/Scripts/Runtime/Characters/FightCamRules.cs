using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The maths of the fight camera, free of the engine: how far it eases back, how far to the side it may stand so that Malik
    /// and a locked target both stay in the picture, which tilt shows both of them, and whether a piece of scenery lies between
    /// the camera and Malik. Angles are degrees, lengths metres. PlayerCamera.Fight.cs is the only user.
    /// </summary>
    public static class FightCamRules
    {
        // ---- the numbers to tune ----
        /// <summary>Without a lock the tilt goes home after this many seconds without a tilt of his own, this fast, into this band (degrees, down is positive).</summary>
        public const float LevelAfter = 1f, LevelSpeed = 1.8f, LevelLow = 3f, LevelHigh = 24f;

        /// <summary>The tilt the view goes home to in a fight without a lock: his own when it lies in the band, else the band's edge.</summary>
        public static float Level(float pitch) { return Mathf.Clamp(pitch, LevelLow, LevelHigh); }

        /// <summary>Metres the camera eases back in a fight with one enemy, and with many.</summary>
        public const float PullOne = 0.7f, PullMany = 1.6f;
        /// <summary>The tilt it likes with one enemy, and over a crowd (degrees). Low, so the fighters stand tall in the picture.</summary>
        public const float RestOne = 9f, RestMany = 16f;
        /// <summary>Degrees of extra field of view with one enemy, and with many.</summary>
        public const float FovOne = 3f, FovMany = 5f;
        /// <summary>Metres the view point rises in a fight.</summary>
        public const float Rise = 0.28f;
        /// <summary>This many enemies count as many.</summary>
        public const int ManyFoes = 5;
        /// <summary>Enemies within this many metres count.</summary>
        public const float FoeRange = 14f;
        /// <summary>How fast it eases out (per second, about 0.7 s) and home (about 2.5 s, after the fight itself has ended).</summary>
        public const float EaseIn = 1.4f, EaseHome = 0.4f;
        /// <summary>While a breach runs the camera stands this much farther back and sees this many degrees more; it takes 1.5 s to get there.</summary>
        public const float BreachBack = 1.2f, BreachWide = 8f, BreachEase = 0.65f;
        /// <summary>While the ancient sire of a pet stands in the fight: this far back, this much wider, tilted up this much (degrees), and how fast.</summary>
        public const float SireBack = 4.2f, SireWide = 8f, SireTilt = 6f, SireEase = 0.9f;
        /// <summary>
        /// The view turns to the sire once it stands this far off the middle of the picture (degrees), at this pace at most
        /// (degrees per second), and only when the player has left the view alone for so long (seconds).
        /// </summary>
        public const float SireOff = 13f, SirePace = 130f, SireAfter = 0.35f;
        /// <summary>
        /// Degrees per second the view turns by itself to show an enemy his own back hides. In a crowd that enemy changes with every
        /// blow and the view would never rest: there it hardly turns.
        /// </summary>
        public const float SidePace = 75f, SidePaceCrowd = 16f;
        /// <summary>A master beside him asks for this much more room (a senior for less than half of it).</summary>
        public const float GrownBack = 0.9f;
        /// <summary>Share of the half picture a locked target may use, sideways and up or down.</summary>
        public const float KeepSide = 0.7f, KeepTall = 0.8f;
        /// <summary>A near target stands at least this many degrees beside Malik on the screen, so his back never hides it.</summary>
        public const float BesideMalik = 7f;
        /// <summary>Up to this distance a target is kept beside him; from FarFrom on the tilt alone shows it over his head.</summary>
        public const float NearUntil = 5f, FarFrom = 10f;
        /// <summary>The camera never turns further to the side than this, whatever the target does.</summary>
        public const float MostSide = 55f, MostAround = 150f;
        /// <summary>The camera may go this much further back to keep a target that is thrown up in the picture.</summary>
        public const float MostExtra = 3.75f, ExtraStep = 0.75f;
        /// <summary>The player's stick and mouse turn the camera at this share while a target is locked.</summary>
        public const float LockedLook = 0.6f;
        /// <summary>Scenery smaller than this never counts as being in the way.</summary>
        public const float SmallScenery = 0.8f;
        /// <summary>Tilts tried, one after the other, to look over scenery that stands in the way.</summary>
        public static readonly float[] LiftSteps = { 0f, 8f, 16f, 24f, 32f, 40f };

        /// <summary>An enemy this tall or this wide (metres) hides Malik when it stands between him and the camera; smaller ones only cover a bit of him.</summary>
        public const float BodyTall = 2.3f, BodyWide = 0.95f;
        /// <summary>Air left round such a body (metres), so that all of Malik shows beside it and not just his shoulder.</summary>
        public const float BodyAir = 0.55f;
        /// <summary>The view turns this far at most to get him out from behind it, in these steps (degrees).</summary>
        public const float SwingMost = 120f, SwingStep = 5f;
        /// <summary>How firmly it turns, and how long his own hands must have left the view alone (seconds).</summary>
        public const float SwingEase = 5f, SwingAfter = 0.2f;

        /// <summary>0 with one enemy, 1 with many.</summary>
        public static float Crowd(float foes) { return Mathf.Clamp01((foes - 1f) / (ManyFoes - 1f)); }

        /// <summary>Metres the camera stands further back.</summary>
        public static float Pull(float foes) { return Mathf.Lerp(PullOne, PullMany, Crowd(foes)); }

        /// <summary>
        /// The tilt the camera goes to when the player leaves it alone. Only a target that stands higher or lower than he does
        /// tilts it further; one that is just near does not, or every close fight would be seen from above. All heights are
        /// measured from the view point, away is the distance to the target.
        /// </summary>
        public static float Rest(float low, float high, float feet, float head, float away, float foes)
        {
            float over = (low + high) * 0.5f - (feet + head) * 0.5f, level = Mathf.Lerp(RestOne, RestMany, Crowd(foes));
            if (Mathf.Abs(over) < 0.5f) return level;
            return Mathf.Clamp(level + Mathf.Atan2(-(over - Mathf.Sign(over) * 0.5f), Mathf.Max(2f, away)) * Mathf.Rad2Deg * 0.6f, -5f, 38f);
        }

        /// <summary>Degrees of wider view. Reduced effects leave the field of view alone.</summary>
        public static float Fov(float foes, bool reduced) { return reduced ? 0f : Mathf.Lerp(FovOne, FovMany, Crowd(foes)); }

        /// <summary>Half the width of the picture in degrees.</summary>
        public static float HalfWide(float tallFov, float aspect)
        {
            return Mathf.Atan(Mathf.Tan(Mathf.Clamp(tallFov, 1f, 170f) * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.2f, aspect)) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Where a target shows on the screen, in degrees from the middle: the camera stands dist behind Malik and is turned off
        /// degrees away from the line from him to the target, which is away metres from him.
        /// </summary>
        public static float ScreenSide(float away, float dist, float off)
        {
            float r = off * Mathf.Deg2Rad;
            return Mathf.Atan2(away * Mathf.Sin(Mathf.Abs(r)), dist + away * Mathf.Cos(r)) * Mathf.Rad2Deg;
        }

        /// <summary>The furthest the camera may be turned from the line to the target before the target passes keep degrees from the middle.</summary>
        public static float MaxSide(float away, float dist, float keep)
        {
            float best = 0f;
            for (float o = 2f; o <= MostAround; o += 2f)
            {
                if (ScreenSide(away, dist, o) > keep) break;
                best = o;
            }
            return best;
        }

        /// <summary>The least the camera has to be turned from the line so that a near target stands beside Malik and not behind him.</summary>
        public static float MinSide(float away, float dist)
        {
            float need = BesideMalik * (1f - Mathf.InverseLerp(NearUntil, FarFrom, away));
            if (need <= 0.01f) return 0f;
            for (float o = 2f; o < MostSide; o += 2f)
                if (ScreenSide(away, dist, o) >= need) return o;
            return MostSide;
        }

        /// <summary>
        /// The turn away from the line to the target the camera should have. off is the turn it has, shoulder +1 or -1 the side it
        /// likes. Inside least to most the player's own turn stays as it is.
        /// </summary>
        public static float SideYaw(float off, float shoulder, float least, float most)
        {
            most = Mathf.Max(0f, most);
            least = Mathf.Clamp(least, 0f, most);
            if (least <= 0.5f) return Mathf.Clamp(off, -most, most);
            float side = off * shoulder < -48f ? -shoulder : shoulder;
            return side * Mathf.Clamp(off * side, least, most);
        }

        /// <summary>How far above the middle of the picture a point shows: h metres away on the ground, y above the view point, camera dist behind it and tilted down by pitch.</summary>
        private static float ScreenTall(float h, float y, float dist, float pitch)
        {
            return Mathf.Atan2(y - dist * Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Max(0.3f, h)) * Mathf.Rad2Deg + pitch;
        }

        /// <summary>The worst miss in degrees (0 or less: everything is inside) for one tilt and one distance.</summary>
        public static float Miss(float away, float off, float low, float high, float feet, float head, float dist, float pitch, float keep)
        {
            float back = dist * Mathf.Cos(pitch * Mathf.Deg2Rad);
            float far = Mathf.Sqrt(Mathf.Max(0.01f, back * back + away * away + 2f * back * away * Mathf.Cos(off * Mathf.Deg2Rad)));
            float a = Mathf.Abs(ScreenTall(far, low, dist, pitch)), b = Mathf.Abs(ScreenTall(far, high, dist, pitch));
            float c = Mathf.Abs(ScreenTall(back, feet, dist, pitch)), d = Mathf.Abs(ScreenTall(back, head, dist, pitch));
            return Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)) - keep;
        }

        /// <summary>
        /// The tilt nearest to the wished one that shows Malik from feet to head and the target from low to high (all heights are
        /// measured from the view point). When no tilt does at this distance, extra says how much further back the camera must go.
        /// </summary>
        public static float FitPitch(float away, float off, float low, float high, float feet, float head, float dist, float wish, float keep, out float extra)
        {
            float bestPitch = wish, bestMiss = float.MaxValue;
            extra = 0f;
            for (float more = 0f; more <= MostExtra + 0.01f; more += ExtraStep)
            {
                float found = float.NaN, gap = float.MaxValue;
                for (float p = -25f; p <= 70f; p += 1f)
                {
                    float miss = Miss(away, off, low, high, feet, head, dist + more, p, keep);
                    if (miss < bestMiss) { bestMiss = miss; bestPitch = p; extra = more; }
                    if (miss > 0f || Mathf.Abs(p - wish) >= gap) continue;
                    gap = Mathf.Abs(p - wish);
                    found = p;
                }
                if (float.IsNaN(found)) continue;
                extra = more;
                // Between two whole degrees the wished tilt itself is fine.
                return gap < 1f && Miss(away, off, low, high, feet, head, dist + more, wish, keep) <= 0f ? wish : found;
            }
            return bestPitch;
        }

        /// <summary>The way from the view point back to the camera for this turn and tilt (the same as the engine's Euler(pitch, yaw, 0) times back).</summary>
        public static Vector3 Back(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, c = Mathf.Cos(p);
            return new Vector3(-Mathf.Sin(y) * c, Mathf.Sin(p), -Mathf.Cos(y) * c);
        }

        /// <summary>Where the way from a point to another enters a box, as a share of the way (0 to 1). False when it misses or starts inside.</summary>
        public static bool SegmentBox(Vector3 from, Vector3 to, Vector3 min, Vector3 max, out float at)
        {
            at = 0f;
            if (from.x >= min.x && from.x <= max.x && from.y >= min.y && from.y <= max.y && from.z >= min.z && from.z <= max.z) return false;
            float t0 = 0f, t1 = 1f;
            for (int i = 0; i < 3; i++)
            {
                float s = from[i], d = to[i] - s, lo = min[i], hi = max[i];
                if (Mathf.Abs(d) < 1e-6f)
                {
                    if (s < lo || s > hi) return false;
                    continue;
                }
                float a = (lo - s) / d, b = (hi - s) / d;
                if (a > b) { float k = a; a = b; b = k; }
                if (a > t0) t0 = a;
                if (b < t1) t1 = b;
                if (t0 > t1) return false;
            }
            at = t0;
            return true;
        }

        /// <summary>The nearest piece of scenery on the way from the view point to the camera, as a share of the way. 1 when the way is free.</summary>
        public static float Blocked(Vector3 pivot, Vector3 camera, IList<Vector3> mins, IList<Vector3> maxs)
        {
            float best = 1f;
            int n = mins != null && maxs != null ? Mathf.Min(mins.Count, maxs.Count) : 0;
            for (int i = 0; i < n; i++)
            {
                float at;
                if (SegmentBox(pivot, camera, mins[i], maxs[i], out at) && at < best) best = at;
            }
            return best;
        }

        /// <summary>
        /// How far the view turns to the sire in this step (degrees). Off is where the sire stands seen from the middle of the
        /// picture, plus to the right. It starts and stops softly and never goes past the edge of the free part.
        /// </summary>
        public static float SireTurn(float off, float dt)
        {
            float over = Mathf.Abs(off) - SireOff;
            if (over <= 0f || dt <= 0f) return 0f;
            return Mathf.Sign(off) * Mathf.Min(over, Mathf.Min(SirePace, over * 3.2f + 4f) * dt);
        }

        /// <summary>The pace of the turn that shows an enemy hidden behind his own back.</summary>
        public static float SideTurn(bool breach) { return breach ? SidePaceCrowd : SidePace; }

        /// <summary>A body that hides Malik when it stands in the way.</summary>
        public static bool Hides(float height, float radius) { return height >= BodyTall || radius >= BodyWide; }

        /// <summary>The box a great enemy fills in the camera's way. Its radius counts its reach, so only the middle of it is taken.</summary>
        public static void BodyBox(Vector3 foot, float radius, float height, out Vector3 min, out Vector3 max)
        {
            float r = Mathf.Clamp(radius * 0.7f, 0.45f, 2.6f) + BodyAir;
            min = new Vector3(foot.x - r, foot.y - 0.2f, foot.z - r);
            max = new Vector3(foot.x + r, foot.y + Mathf.Max(1f, height) * 0.95f, foot.z + r);
        }

        /// <summary>The box round one joint of a great beast's tail.</summary>
        public static void TailBox(Vector3 joint, float thick, out Vector3 min, out Vector3 max)
        {
            float r = Mathf.Clamp(thick, 0.15f, 0.9f) + 0.15f;
            min = joint - new Vector3(r, r, r);
            max = joint + new Vector3(r, r, r);
        }

        /// <summary>
        /// How far the view has to turn (degrees, on top of yaw) until no great enemy stands between Malik and the camera: the
        /// shorter way round, the side it already turns to (1 or -1) first. 0 when he shows, and also while the enemy stands
        /// on his very spot, for then no turn helps.
        /// </summary>
        public static float Swing(Vector3 pivot, float yaw, float pitch, float dist, float side, IList<Vector3> mins, IList<Vector3> maxs)
        {
            if (mins == null || mins.Count == 0 || Blocked(pivot, pivot + Back(yaw, pitch) * dist, mins, maxs) >= 1f) return 0f;
            side = side < 0f ? -1f : 1f;
            for (float s = SwingStep; s <= SwingMost; s += SwingStep)
            {
                if (Blocked(pivot, pivot + Back(yaw + s * side, pitch) * dist, mins, maxs) >= 1f) return s * side;
                if (Blocked(pivot, pivot + Back(yaw - s * side, pitch) * dist, mins, maxs) >= 1f) return -s * side;
            }
            return 0f;
        }

        /// <summary>The smallest extra tilt that lets the camera look over the scenery in its way. -1 when none of the steps is free.</summary>
        public static float Lift(Vector3 pivot, float yaw, float pitch, float dist, IList<Vector3> mins, IList<Vector3> maxs)
        {
            for (int i = 0; i < LiftSteps.Length; i++)
            {
                float p = Mathf.Min(78f, pitch + LiftSteps[i]);
                if (Blocked(pivot, pivot + Back(yaw, p) * dist, mins, maxs) >= 1f) return p - pitch;
            }
            return -1f;
        }
    }
}
