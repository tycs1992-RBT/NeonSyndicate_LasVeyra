using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The look of loot gauntlets on the arm: a thin ring at the wrist in the colour of the rarity, and the twelve named ones
    /// with a shape and light of their own, and the light of the rule each of them has. Stand in: nothing to see yet.
    /// </summary>
    public static class LookArmNamed
    {
        public static void ResetStatics() { }

        /// <summary>Dresses the arm that wears this form: named -1 for an ordinary shell (ring only), rarity -1 for a bare arm (takes everything off).</summary>
        public static void Dress(LookArms arms, ArmKind form, int named, int rarity) { }

        /// <summary>The light of a named one's own rule: where it happens, which way, how big, how long it stays.</summary>
        public static void Rule(int named, Vector3 at, Vector3 way, float size, float seconds) { }

        /// <summary>Stands a named one alone in the world, for a picture (12: all twelve in a row).</summary>
        public static GameObject Show(Vector3 at, int named) { return null; }
    }
}
