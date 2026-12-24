using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// When a gauntlet leaves a mark and when a mark may go off, free of the engine. A mark is filled by hits of one family;
    /// after it went off the enemy is spent for a while, and there is a short pause between two of the player's own, so a
    /// Fusion comes about every third exchange and never on every hit.
    /// </summary>
    public static class MarkRules
    {
        /// <summary>Points a mark needs, how long the points stay without another hit, how long an enemy is spent afterwards, and the pause between two of his own.</summary>
        public const float Need = 3f, Keep = 3.5f, Spent = 5f, Gap = 2.5f;
        /// <summary>After a swap the first hit within these seconds sets a mark off.</summary>
        public const float SwapWindow = 3f;
        /// <summary>One off hand special sets off at most this many enemies.</summary>
        public const int SpecialMost = 2;

        /// <summary>What one hit adds.</summary>
        public static float Points(GauntletHit hit)
        {
            switch (hit)
            {
                case GauntletHit.Charged:
                case GauntletHit.Riposte: return 3f;
                case GauntletHit.Heavy:
                case GauntletHit.Launcher:
                case GauntletHit.Far:
                case GauntletHit.Special: return 2f;
                default: return 1f;
            }
        }

        /// <summary>Crystal energy a landed swing gives back.</summary>
        public static float Energy(GauntletHit hit) { return hit == GauntletHit.Swap ? 1f : 0.8f + 1.1f * Points(hit); }

        /// <summary>Mastery points of one landed hit.</summary>
        public static int Practice(GauntletHit hit) { return Points(hit) >= 2f ? 2 : 1; }

        /// <summary>The points after one more hit: they start again when the family changed or the last hit is too long ago.</summary>
        public static float Add(float now, bool sameFamily, float sinceLast, GauntletHit hit)
        {
            return (sameFamily && sinceLast <= Keep ? Mathf.Max(0f, now) : 0f) + Points(hit);
        }

        /// <summary>The damage a set off brings to the enemy itself on top of the hit that did it.</summary>
        public static float SetOffDamage(float hit, bool boss, bool overtone)
        {
            float d = Mathf.Clamp(hit, 24f, 90f) * (boss ? 0.8f : 1.2f);
            return overtone ? d * 1.25f : d;
        }
    }
}
