using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What kind of enemy stands in a great attack.</summary>
    public enum GreatPrey { Plain, Crew, Elite, Captain, Boss }

    /// <summary>
    /// The pure numbers of the five great attacks of the one being: what one costs, how long it lasts, what it takes from whom,
    /// when and where each of its blows lands, which way it is best thrown and the way of the hunt. The pets stand in the order of
    /// PetBattleRules.Index: Prism Lord, Kiln Colossus, Tempest Herald, Stormfang, Dusk Reaver.
    /// </summary>
    public static class GreatRules
    {
        /// <summary>It needs this much of the Bond bar and spends all of it. After it the pet, the Link and being one rest this long.</summary>
        public const float Needs = 0.2f, Rest = 12f;
        /// <summary>He may hang this high over the ground: the sire needs a place to stand.</summary>
        public const float Highest = 4.5f;
        /// <summary>The walls of the kiln burn from here until here.</summary>
        public const float WallsFrom = 1.9f, WallsUntil = 5.4f, WallIn = 2.6f, WallOut = 5.2f;
        public const int HuntMost = 9;
        public const float HuntFrom = 0.6f, HuntUntil = 3f, HuntWay = 45f, HuntLeg = 16f, HuntJaws = 0.35f;
        private const float SweepFrom = 0.8f, SweepUntil = 3f, SweepWide = 70f, KilnAt = 1.4f, KilnRuns = 0.55f, KilnLong = 30f, KilnWide = 5.5f;

        private static readonly string[] Names = { "THOUSAND FACETS", "KILN FALL", "EYE OF THE GALE", "THE LONG HUNT", "NIGHTFALL" };
        private static readonly float[] Reaches = { 32f, 30f, 20f, 45f, 18f }, Lengths = { 3.6f, 3.8f, 4.2f, 3.8f, 4.4f };

        private static int At(int pet) { return Mathf.Clamp(pet, 0, Names.Length - 1); }

        public static string Name(int pet) { return Names[At(pet)]; }
        public static float Reach(int pet) { return Reaches[At(pet)]; }
        public static float Length(int pet) { return Lengths[At(pet)]; }

        /// <summary>What it is worth with this much of the bar: half with an empty one, all with a full one.</summary>
        public static float Worth(float bar) { return 0.5f + 0.5f * Mathf.Clamp01(bar); }

        /// <summary>The share of its whole health and armour somebody loses at worth 1. Two bosses share what one would lose.</summary>
        public static float Share(GreatPrey who, int bosses)
        {
            switch (who)
            {
                case GreatPrey.Plain: return 1.5f;
                case GreatPrey.Crew: return 1.1f;
                case GreatPrey.Elite: return 0.7f;
                case GreatPrey.Captain: return 0.5f;
                default: return 0.10f / Mathf.Max(1, bosses);
            }
        }

        /// <summary>How many blows it has, and the part of the share each of them takes. The hunt strikes with its legs instead.</summary>
        public static int Blows(int pet) { return pet == 0 || pet == 2 ? 2 : pet == 3 ? 0 : 1; }
        public static float Part(int pet, int blow) { return pet == 0 ? (blow == 0 ? 0.65f : 0.35f) : pet == 2 ? (blow == 0 ? 0.25f : 0.75f) : 1f; }

        /// <summary>Where the white ray points at this second, in degrees from his view (negative left).</summary>
        public static float Sweep(float t) { return Mathf.Lerp(-SweepWide, SweepWide, (t - SweepFrom) / (SweepUntil - SweepFrom)); }

        /// <summary>A flat direction turned by degrees, positive to the right.</summary>
        public static Vector3 Turned(Vector3 d, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(d.x * c + d.z * s, 0f, d.z * c - d.x * s);
        }

        /// <summary>The angle from one flat direction to another, positive to the right.</summary>
        public static float Angle(Vector3 from, Vector3 to)
        {
            return Mathf.Atan2(from.z * to.x - from.x * to.z, from.x * to.x + from.z * to.z) * Mathf.Rad2Deg;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>
        /// True when a blow reaches somebody between two moments of the attack. at = where he stands, dir = the way it is thrown
        /// (flat, length 1), body = the radius of the one struck, seed = 0 to 1, his place in the row of the lightning bolts.
        /// </summary>
        public static bool Strikes(int pet, int blow, float from, float to, Vector3 at, Vector3 dir, Vector3 foe, float body, float seed)
        {
            Vector3 off = Flat(foe - at);
            float far = off.magnitude;
            switch (pet)
            {
                case 0:
                {
                    if (far > Reaches[0] + body) return false;
                    float slack = Mathf.Atan2(1.5f + body, Mathf.Max(1f, far)) * Mathf.Rad2Deg, a = Angle(dir, off);
                    if (blow == 1) return to >= SweepUntil && from <= SweepUntil + 0.6f && Mathf.Abs(a) <= SweepWide + Mathf.Min(12f, slack);
                    if (to < SweepFrom || from > SweepUntil + 0.05f) return false;
                    return far < 2.5f || (a >= Sweep(from) - slack && a <= Sweep(to) + slack);
                }
                case 1:
                {
                    if (to < KilnAt || from > Lengths[1]) return false;
                    if ((off - dir * 2.6f).magnitude <= 5f + body) return true;
                    float along = off.x * dir.x + off.z * dir.z, wide = Mathf.Abs(off.x * dir.z - off.z * dir.x);
                    return along > -1f && along <= 2.6f + KilnLong * Mathf.Clamp01((to - KilnAt) / KilnRuns) + body && along <= KilnLong + 2f && wide <= KilnWide + body;
                }
                case 2:
                    if (blow == 0) return to >= 0.8f && from <= 3.1f && far <= Reaches[2] + body;
                    return to >= 3.2f + 0.7f * Mathf.Clamp01(seed) && from <= Lengths[2] && far <= Reaches[2] + 2f + body;
                case 4:
                    return to >= 3.2f && from <= 3.7f && far <= Reaches[4] + body;
                default:
                    return false;
            }
        }

        /// <summary>True for somebody who touches one of the two burning walls of the kiln.</summary>
        public static bool InWall(Vector3 at, Vector3 dir, Vector3 foe, float body)
        {
            Vector3 off = Flat(foe - at);
            float along = off.x * dir.x + off.z * dir.z, wide = Mathf.Abs(off.x * dir.z - off.z * dir.x);
            return along > 0f && along < KilnLong + 2f && wide > WallIn - body && wide < WallOut + body;
        }

        /// <summary>
        /// Which way he throws it: the one of 24 directions with the most in it, a boss before a crowd, and rather the way he looks
        /// than behind him. The whirl and the night go all round: there it is his view.
        /// </summary>
        public static Vector3 Aim(int pet, List<Vector3> foes, List<float> weight, Vector3 at, Vector3 look)
        {
            look = Flat(look);
            look = look.sqrMagnitude < 1e-6f ? Vector3.forward : look.normalized;
            if (pet == 2 || pet == 4 || foes == null || foes.Count == 0) return look;
            float best = float.MinValue;
            Vector3 way = look;
            for (int i = 0; i < 24; i++)
            {
                float turn = ((i & 1) == 0 ? 1f : -1f) * 15f * ((i + 1) / 2);
                Vector3 d = Turned(look, turn);
                float sum = -Mathf.Abs(turn) * 0.006f;
                for (int k = 0; k < foes.Count; k++)
                {
                    Vector3 off = Flat(foes[k] - at);
                    float far = off.magnitude, a = Mathf.Abs(Angle(d, off));
                    bool in1 = pet == 1 ? Strikes(1, 0, KilnAt, KilnAt + 1f, at, d, foes[k], 0.4f, 0f) : far <= Reaches[pet] && a <= (pet == 0 ? SweepWide - 4f : 55f);
                    // The middle of the picture is worth a little more than its edge.
                    if (in1) sum += (weight != null && k < weight.Count ? weight[k] : 1f) * (1f - a * 0.001f);
                }
                if (sum <= best + 1e-4f) continue;
                best = sum;
                way = d;
            }
            return way;
        }

        /// <summary>What somebody counts for the aim.</summary>
        public static float Weight(GreatPrey who) { return who == GreatPrey.Boss ? 5f : who == GreatPrey.Captain ? 3f : who == GreatPrey.Elite ? 2f : who == GreatPrey.Crew ? 1.5f : 0.8f; }

        /// <summary>
        /// The way of the hunt: from one to the next nearest, nine at most and 45 m in all. When there are few it runs through them
        /// again and again; with nobody there it is a zigzag ahead. path[0] is the start, who[i] stands at the end of leg i (-1
        /// nobody). Returns the number of legs.
        /// </summary>
        public static int Hunt(Vector3 start, Vector3 look, List<Vector3> foes, Vector3[] path, int[] who)
        {
            look = Flat(look);
            look = look.sqrMagnitude < 1e-6f ? Vector3.forward : look.normalized;
            Vector3 side = Turned(look, 90f), now = start;
            path[0] = start;
            int legs = 0, count = foes != null ? foes.Count : 0;
            float way = 0f;
            bool[] used = new bool[count];
            while (legs < HuntMost)
            {
                int best = -1;
                float least = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    if (used[i]) continue;
                    Vector3 off = Flat(foes[i] - now);
                    float d = off.magnitude;
                    if (d > HuntLeg + (legs == 0 ? 10f : 0f)) continue;
                    float score = d + (legs == 0 ? 0.08f * Mathf.Abs(Angle(look, off)) : 0f);
                    if (score >= least) continue;
                    least = score;
                    best = i;
                }
                if (best < 0) break;
                float step = Flat(foes[best] - now).magnitude;
                if (legs > 0 && way + step > HuntWay) break;
                used[best] = true;
                way += step;
                now = foes[best];
                who[legs] = best;
                path[++legs] = now;
            }
            if (legs == 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    who[i] = -1;
                    path[i + 1] = start + look * (4f * (i + 1)) + side * ((i & 1) == 0 ? 3f : -3f);
                }
                return 5;
            }
            int first = legs;
            for (int k = 0; legs < 6 && first < 4; k++)
            {
                // Past the last one, turn, and back through the next.
                Vector3 before = Flat(now - path[legs - 1]);
                before = before.sqrMagnitude < 0.01f ? look : before.normalized;
                who[legs] = -1;
                path[legs + 1] = now + Turned(before, (k & 1) == 0 ? 28f : -28f) * 6f;
                legs++;
                int next = who[k % first];
                who[legs] = next;
                now = foes[next];
                path[++legs] = now;
            }
            return legs;
        }

        /// <summary>How often somebody stands on the way of the hunt: his share is split over the legs that go through him.</summary>
        public static int Visits(int[] who, int legs, int foe)
        {
            int n = 0;
            for (int i = 0; i < legs; i++) if (who[i] == foe) n++;
            return Mathf.Max(1, n);
        }

        /// <summary>
        /// The picture of an attack: the camera swings round him by this angle from behind, this far off and this high, and looks
        /// at a point ahead of him at this height, so that the sire, he and those before him are all seen.
        /// </summary>
        public static void Shot(int pet, float way, out float angle, out float far, out float high, out float ahead, out float look)
        {
            switch (pet)
            {
                case 1: angle = 62f; far = 16f; high = 2.4f; ahead = 5f; look = 4.4f; break;
                case 2: angle = 36f; far = 18f; high = 3.2f; ahead = 2f; look = 5.6f; break;
                case 3: angle = 64f; far = Mathf.Clamp(way * 0.55f, 15f, 24f); high = 3.6f; ahead = 0f; look = 3.4f; break;
                case 4: angle = 48f; far = 16f; high = 2.4f; ahead = 3f; look = 4.8f; break;
                default: angle = 64f; far = 16.5f; high = 2.4f; ahead = 5f; look = 4.8f; break;
            }
        }

        /// <summary>
        /// Where the living sire stands: this far behind him, this far to the side that the camera is not on, how large it is against
        /// the sire of an Unleash and how high it hangs. So the camera sees the whole beast over him and nobody is hidden by it.
        /// </summary>
        public static void Stand(int pet, out float behind, out float aside, out float most, out float hover)
        {
            switch (pet)
            {
                case 1: behind = 6f; aside = 6f; most = 0.74f; hover = 0f; break;
                case 2: behind = 3f; aside = 4f; most = 0.66f; hover = 4.5f; break;
                case 3: behind = 4f; aside = 5f; most = 0.86f; hover = 0f; break;
                case 4: behind = 5f; aside = 5.5f; most = 0.66f; hover = 1f; break;
                default: behind = 5f; aside = 5.5f; most = 0.68f; hover = 0.6f; break;
            }
        }
    }
}
