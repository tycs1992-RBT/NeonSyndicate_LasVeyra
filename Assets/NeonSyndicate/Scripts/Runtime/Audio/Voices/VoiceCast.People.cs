using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The fixed voices of the people of the story, the quests and the keeps.</summary>
    public static partial class VoiceCast
    {
        private static VoiceProfile V(float pitch, float throat, float speed, float range, float rough, float breath, float bright)
        {
            return new VoiceProfile { Pitch = pitch, Throat = throat, Speed = speed, Range = range, Rough = rough, Breath = breath, Bright = bright, Gain = 1f };
        }

        // Other names for the same person, and recordings whose speaker the quests reveal.
        private static readonly Dictionary<string, string> Same = new Dictionary<string, string>
        {
            { "malik veyr", "malik" }, { "you", "malik" }, { "malik's voice", "malik" }, { "your reflection", "malik" },
            { "mara", "mara solane" }, { "ion", "ion solane" }, { "jax", "jax calder" }, { "dante", "dante rook" }, { "nico", "nico ash" },
            { "june", "june pyre" }, { "iris", "iris moon" }, { "valez", "officer valez" }, { "sable", "sable knox" }, { "nessa", "nessa vale" },
            { "tamsin", "tamsin reyes" }, { "corin", "corin pell" },
            { "recorded voice", "aurel brandt" }, { "ship's log", "aurel brandt" }, { "frozen log", "casper reed" }, { "the grove, in a man's voice", "casper reed" }
        };

        //                                  pitch throat speed range rough breath bright
        private static readonly Dictionary<string, VoiceProfile> Known = new Dictionary<string, VoiceProfile>
        {
            { "malik",                V( 98f, 0.94f, 0.93f, 0.85f, 0.16f, 0.22f, 0.34f) }, // calm deep baritone
            { "luma",                 V(262f, 1.29f, 0.96f, 1.05f, 0.02f, 0.36f, 0.36f) }, // a child, light
            { "nessa vale",           V(192f, 1.13f, 1.00f, 1.00f, 0.06f, 0.26f, 0.45f) },
            { "dante rook",           V( 86f, 0.90f, 0.90f, 0.80f, 0.44f, 0.24f, 0.30f) }, // the smith: gravel
            { "jax calder",           V(121f, 0.99f, 1.10f, 1.10f, 0.20f, 0.18f, 0.52f) }, // quick and dry
            { "ion solane",           V(176f, 1.12f, 1.08f, 1.10f, 0.04f, 0.28f, 0.46f) }, // a boy with a breaking voice
            { "iris moon",            V(172f, 1.12f, 0.90f, 0.80f, 0.05f, 0.42f, 0.32f) }, // cool, low, airy
            { "mara solane",          V(184f, 1.13f, 0.97f, 0.90f, 0.08f, 0.24f, 0.42f) },
            { "june pyre",            V(178f, 1.10f, 0.96f, 1.00f, 0.14f, 0.20f, 0.50f) },
            { "nico ash",             V(134f, 1.02f, 1.14f, 1.15f, 0.08f, 0.20f, 0.56f) },
            { "sable knox",           V(168f, 1.10f, 0.92f, 0.90f, 0.16f, 0.34f, 0.40f) },
            { "tamsin reyes",         V(200f, 1.14f, 1.05f, 0.95f, 0.18f, 0.18f, 0.52f) },
            { "corin pell",           V(110f, 0.98f, 1.03f, 0.80f, 0.14f, 0.18f, 0.44f) },
            { "officer valez",        V(172f, 1.10f, 0.98f, 0.80f, 0.16f, 0.18f, 0.48f) }, // a woman (see her look), dry
            { "the collector",        V(104f, 0.95f, 0.90f, 0.95f, 0.28f, 0.34f, 0.36f) },
            { "bike courier",         V(142f, 1.03f, 1.12f, 1.05f, 0.05f, 0.20f, 0.52f) },
            { "odile marsh",          V(186f, 1.13f, 0.91f, 0.90f, 0.08f, 0.36f, 0.34f) },
            { "ilse varro",           V(174f, 1.11f, 0.90f, 0.80f, 0.06f, 0.42f, 0.30f) },
            { "bram achterberg",      V( 84f, 0.89f, 0.90f, 0.85f, 0.30f, 0.26f, 0.28f) },
            { "ansel whit",           V(138f, 1.03f, 1.02f, 0.80f, 0.05f, 0.24f, 0.50f) },
            { "oren vasque",          V(100f, 0.94f, 0.93f, 0.85f, 0.36f, 0.22f, 0.36f) },
            { "ines farrow",          V(176f, 1.10f, 0.94f, 0.90f, 0.22f, 0.24f, 0.44f) },
            { "roscoe tull",          V( 92f, 0.91f, 0.94f, 1.00f, 0.40f, 0.20f, 0.40f) },
            { "captain rhosyn hale",  V(180f, 1.11f, 0.99f, 0.90f, 0.16f, 0.18f, 0.52f) },
            { "warden tamsin vey",    V(196f, 1.13f, 1.03f, 0.90f, 0.08f, 0.22f, 0.50f) },
            { "sister oona",          V(182f, 1.12f, 0.86f, 0.95f, 0.18f, 0.42f, 0.32f) },
            { "abel finch",           V(108f, 0.96f, 0.86f, 0.80f, 0.34f, 0.42f, 0.30f) },
            { "aurel brandt",         V(124f, 0.99f, 1.02f, 1.15f, 0.10f, 0.24f, 0.46f) }, // as if about to laugh
            { "casper reed",          V(112f, 0.96f, 0.92f, 1.00f, 0.38f, 0.28f, 0.38f) },
            { "pilar quint",          V(190f, 1.12f, 1.06f, 1.10f, 0.20f, 0.18f, 0.54f) },
            { "vesper lane",          V(180f, 1.13f, 0.88f, 1.05f, 0.04f, 0.46f, 0.34f) }, // a singer
            { "milo lane",            V(148f, 1.05f, 1.06f, 1.00f, 0.05f, 0.28f, 0.46f) },
            { "philippa dunn",        V(202f, 1.14f, 1.06f, 1.05f, 0.10f, 0.20f, 0.54f) },
            { "bernadette okoro",     V(170f, 1.09f, 0.95f, 0.90f, 0.22f, 0.22f, 0.44f) },
            { "delphine roux",        V(196f, 1.13f, 0.98f, 1.05f, 0.05f, 0.34f, 0.44f) },
            { "petra holm",           V(182f, 1.10f, 1.02f, 0.90f, 0.20f, 0.18f, 0.50f) },
            { "pell varga",           V(208f, 1.15f, 1.12f, 1.10f, 0.04f, 0.26f, 0.52f) },
            { "linnet ashby",         V(210f, 1.16f, 0.92f, 0.95f, 0.03f, 0.40f, 0.38f) },
            { "hattie dunn",          V(174f, 1.12f, 0.92f, 1.10f, 0.40f, 0.30f, 0.44f) },
            { "madame orrery",        V(168f, 1.10f, 0.86f, 1.05f, 0.26f, 0.40f, 0.38f) },
            { "hauler bettina",       V(166f, 1.08f, 1.00f, 1.00f, 0.26f, 0.18f, 0.48f) },
            { "gil sutter",           V(128f, 1.00f, 1.08f, 1.20f, 0.18f, 0.24f, 0.50f) },
            { "kaz umber",            V(106f, 0.96f, 1.02f, 0.95f, 0.18f, 0.20f, 0.44f) },
            { "marcel dray",          V(118f, 0.98f, 0.96f, 1.05f, 0.10f, 0.28f, 0.44f) },
            { "teo marsh",            V(136f, 1.02f, 0.96f, 0.95f, 0.06f, 0.36f, 0.40f) },
            { "hollis quade",         V(126f, 1.00f, 1.02f, 1.10f, 0.12f, 0.24f, 0.46f) },
            { "ezra pell",            V(122f, 0.99f, 0.92f, 0.90f, 0.20f, 0.36f, 0.36f) },
            { "brother oslo",         V( 96f, 0.93f, 0.94f, 0.85f, 0.18f, 0.26f, 0.34f) },
            { "deacon ferro",         V( 94f, 0.92f, 0.88f, 1.00f, 0.26f, 0.26f, 0.38f) },
            { "doorman fitch",        V( 90f, 0.91f, 0.96f, 0.80f, 0.22f, 0.20f, 0.36f) },
            { "old man coyle",        V(120f, 0.99f, 0.86f, 1.00f, 0.48f, 0.34f, 0.40f) },
            { "kite",                 V(152f, 1.06f, 1.14f, 1.10f, 0.05f, 0.24f, 0.54f) },
            { "conductor maren",      V(188f, 1.12f, 0.92f, 0.85f, 0.05f, 0.34f, 0.40f) },
            { "police scanner",       V(114f, 0.98f, 1.10f, 0.60f, 0.12f, 0.16f, 0.50f) },
            { "warden horn",          V(114f, 0.98f, 1.10f, 0.60f, 0.12f, 0.16f, 0.50f) },
            { "crystal wardens",      V( 96f, 0.93f, 1.00f, 0.60f, 0.18f, 0.18f, 0.42f) },
            // Those who are no longer, or never were, people.
            { "third eye",            V( 92f, 0.92f, 0.84f, 0.40f, 0.10f, 0.46f, 0.32f) },
            { "shard warden",         V( 76f, 0.86f, 0.86f, 0.70f, 0.34f, 0.30f, 0.30f) },
            { "mirror wraith queen",  V(164f, 1.10f, 0.86f, 0.95f, 0.10f, 0.52f, 0.36f) },
            { "canal choir",          V(150f, 1.06f, 0.88f, 1.10f, 0.05f, 0.50f, 0.34f) },
            { "the false king",       V( 88f, 0.90f, 0.90f, 1.05f, 0.24f, 0.24f, 0.40f) },
            { "the road",             V( 82f, 0.88f, 0.80f, 0.60f, 0.14f, 0.56f, 0.26f) },
            // The captains of the eight keeps.
            { "ash marshal",          V( 88f, 0.90f, 0.92f, 0.90f, 0.46f, 0.22f, 0.36f) },
            { "dead air deacon",      V( 98f, 0.93f, 0.88f, 0.70f, 0.20f, 0.40f, 0.34f) },
            { "tower steward",        V(116f, 0.97f, 0.94f, 0.80f, 0.10f, 0.24f, 0.44f) },
            { "cold magistrate",      V(102f, 0.94f, 0.88f, 0.70f, 0.12f, 0.34f, 0.36f) },
            { "dustcrown baron",      V( 90f, 0.90f, 0.94f, 1.05f, 0.42f, 0.22f, 0.40f) },
            { "eave warlord",         V( 84f, 0.89f, 0.96f, 0.95f, 0.38f, 0.20f, 0.38f) },
            { "thousandfold hostess", V(176f, 1.12f, 0.88f, 1.10f, 0.06f, 0.46f, 0.40f) },
            { "drowned cantor",       V( 94f, 0.92f, 0.84f, 1.00f, 0.22f, 0.50f, 0.28f) }
        };
    }
}
