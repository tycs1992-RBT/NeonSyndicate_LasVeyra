using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Look Revamp: the resonance shrines, the echo a fallen player leaves behind and the stone that calls a ride.</summary>
    public static partial class LookProps
    {
        private static readonly Color ShrineLight = new Color(0.66f, 0.43f, 1f);

        /// <summary>
        /// A resonance shrine: a carved stone with a lit heart and a real crystal floating over it, inside a slow brass ring.
        /// The turning nodes and the solid stay the game's own.
        /// </summary>
        public static bool Resonance(Transform root, Transform crystal, Transform ring)
        {
            if (root == null || crystal == null || ring == null || !Has("prop_shrine", "prop_crystal", "prop_relic_ring")) return false;
            Strip(root, crystal, ring);
            Bare(crystal);
            Bare(ring);
            Hang(root, "prop_shrine", Vector3.zero, ShrineLight);
            Hang(crystal, new LookPiece("prop_crystal", Vector3.zero, 0f, 1.15f), ShrineLight);
            Hang(ring, new LookPiece("prop_relic_ring", Vector3.zero, 0f, 1.5f), ShrineLight);
            return true;
        }

        /// <summary>The echo: a violet crystal with a soft shimmer. The node keeps its own size and turn.</summary>
        public static bool Echo(Transform crystal)
        {
            if (crystal == null || !Has("prop_crystal")) return false;
            Bare(crystal);
            Hang(crystal, new LookPiece("prop_crystal", Vector3.zero, 0f, 1.3f), new Color(0.75f, 0.45f, 1f), true);
            return true;
        }

        /// <summary>The post beside a garage ring: a low carved stone whose signs shine in the colour of the ring.</summary>
        public static bool RideStone(Transform stand, Color light)
        {
            if (stand == null || !Has("prop_spellstone")) return false;
            Strip(stand);
            Hang(stand, new LookPiece("prop_spellstone", Vector3.zero, 0f, 1.2f), light);
            return true;
        }
    }
}
