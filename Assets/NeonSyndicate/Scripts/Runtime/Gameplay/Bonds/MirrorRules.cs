using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The shape of what a pet does when it repeats one of his hand moves.</summary>
    public enum MirrorShape { Claw, Cone, Ground, Ring, Pillar, Lunge, Fan, Wave, Ray, Paw }

    /// <summary>
    /// While the Link holds, the pet repeats each of his ten hand moves from where it stands, in the crystal of its heart: how strong,
    /// how far, how late and in which shape. Engine-free and tested by MirrorRulesTests.
    /// </summary>
    public static class MirrorRules
    {
        /// <summary>The share of his own damage the pet's answer is worth, by its stage.</summary>
        public static float Share(int stage)
        {
            switch (PetStageRules.Limit(stage))
            {
                case PetStageRules.Master: return 0.75f;
                case PetStageRules.Senior: return 0.6f;
                default: return 0.45f;
            }
        }

        /// <summary>A grown pet reaches further.</summary>
        public static float Long(int stage)
        {
            switch (PetStageRules.Limit(stage))
            {
                case PetStageRules.Master: return 1.8f;
                case PetStageRules.Senior: return 1.4f;
                default: return 1f;
            }
        }

        /// <summary>Which of the ten moves a blow counts as that he strikes with the crystal weapon of his style.</summary>
        public static HandMove Styled(bool light, bool plunge, bool launcher)
        {
            return plunge ? HandMove.Pound : launcher ? HandMove.UpperSlam : light ? HandMove.Fists : HandMove.Charged;
        }

        public static MirrorShape Shape(HandMove m)
        {
            switch (m)
            {
                case HandMove.Fists: return MirrorShape.Claw;
                case HandMove.Palm: return MirrorShape.Cone;
                case HandMove.Charged: return MirrorShape.Ground;
                case HandMove.Pound: return MirrorShape.Ring;
                case HandMove.UpperSlam: return MirrorShape.Pillar;
                case HandMove.Dash: return MirrorShape.Lunge;
                case HandMove.Volley: return MirrorShape.Fan;
                case HandMove.Clap: return MirrorShape.Wave;
                case HandMove.Beam: return MirrorShape.Ray;
                default: return MirrorShape.Paw;
            }
        }

        /// <summary>How far a Junior reaches with it. Charge (0 to 1) only counts for the shock along the ground.</summary>
        public static float Reach(HandMove m, float charge)
        {
            switch (m)
            {
                case HandMove.Fists: return 3.2f;
                case HandMove.Palm: return 6f;
                case HandMove.Charged: return Mathf.Lerp(4f, 9f, Mathf.Clamp01(charge));
                case HandMove.Pound: return 3.5f;
                case HandMove.UpperSlam: return 3.4f;
                case HandMove.Dash: return 4f;
                case HandMove.Volley: return 12f;
                case HandMove.Clap: return 7f;
                case HandMove.Beam: return 14f;
                default: return 8f;
            }
        }

        /// <summary>How long after his the pet's own comes.</summary>
        public static float After(HandMove m)
        {
            switch (m)
            {
                case HandMove.Fists:
                case HandMove.UpperSlam: return 0.15f;
                case HandMove.Charged:
                case HandMove.Volley: return 0.25f;
                case HandMove.Clap:
                case HandMove.Beam: return 0.3f;
                case HandMove.GiantHand: return 0.1f;
                default: return 0.2f;
            }
        }

        /// <summary>What his move is worth in blows (a beam: in a second). The pet's answer takes its share of it.</summary>
        public static float Blows(HandMove m, float charge)
        {
            switch (m)
            {
                case HandMove.Fists: return 1f;
                case HandMove.Palm: return HandMoveRules.PalmBlows;
                case HandMove.Charged: return Mathf.Lerp(1.8f, 3.2f, Mathf.Clamp01(charge));
                case HandMove.Pound: return 2.4f;
                case HandMove.UpperSlam: return 2.2f;
                case HandMove.Dash: return 1.8f;
                case HandMove.Volley: return 1.1f;
                case HandMove.Clap: return 2f;
                case HandMove.Beam: return HandMoveRules.BeamBlows;
                default: return 2.4f;
            }
        }

        /// <summary>The push on an enemy's balance.</summary>
        public static float Push(HandMove m)
        {
            switch (m)
            {
                case HandMove.Fists: return 9f;
                case HandMove.Beam: return 3f;
                case HandMove.Volley: return 8f;
                case HandMove.Palm: return 14f;
                default: return 24f;
            }
        }

        /// <summary>
        /// Is a body at this place (from the pet: X to its right, Z ahead, flat metres) inside the shape? Girth is its own half width.
        /// </summary>
        public static bool Hits(MirrorShape s, float x, float z, float reach, float girth)
        {
            float far = Mathf.Sqrt(x * x + z * z);
            switch (s)
            {
                case MirrorShape.Ring: return far <= reach + girth;
                case MirrorShape.Claw: return far <= reach + girth && Within(x, z, far, girth, 55f);
                case MirrorShape.Cone: return far <= reach + girth && Within(x, z, far, girth, 27f);
                case MirrorShape.Fan: return far <= reach + girth && Within(x, z, far, girth, 22f);
                case MirrorShape.Wave: return far <= reach + girth && Within(x, z, far, girth, 60f);
                case MirrorShape.Ground:
                case MirrorShape.Lunge: return z >= -girth && z <= reach + girth && Mathf.Abs(x) <= 0.7f + girth;
                case MirrorShape.Ray: return z >= -girth && z <= reach + girth && Mathf.Abs(x) <= 0.3f + girth;
                default: return false;
            }
        }

        private static bool Within(float x, float z, float far, float girth, float half)
        {
            if (far <= girth + 0.4f) return true;
            float a = Mathf.Abs(Mathf.Atan2(x, z)) * Mathf.Rad2Deg;
            return a <= half + Mathf.Atan2(girth, far) * Mathf.Rad2Deg;
        }
    }
}
