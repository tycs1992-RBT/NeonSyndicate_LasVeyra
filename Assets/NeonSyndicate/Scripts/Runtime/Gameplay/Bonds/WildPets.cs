using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The two wild animals that can be tamed, as companions: the Neon Jackal (a fast ground hunter, Storm by nature, its
    /// bite runs on to more enemies, it sniffs out chests) and the young Violet Wyvern (flies at Malik's shoulder, Void by
    /// nature, its dive pulls light enemies together). Profiles, body size, strength, specializations and costs in one
    /// table. They are companions like the three rescued ones: same roster, same assists, same hearts. Engine-free.
    /// </summary>
    public static class WildPets
    {
        /// <summary>The jackal's bite runs on to one more enemy.</summary>
        public const string SpecLongChain = "long_chain";
        /// <summary>The jackal smells further and sooner.</summary>
        public const string SpecKeenNose = "keen_nose";
        /// <summary>The wyvern's dive pulls from further away.</summary>
        public const string SpecDeepPull = "deep_pull";
        /// <summary>The wyvern scouts further and sooner.</summary>
        public const string SpecHighEye = "high_eye";

        /// <summary>How far the wyvern's dive gathers light enemies, and how close they end up (metres).</summary>
        public const float GatherRadius = 6f, GatherKeep = 1.3f;
        /// <summary>Damage left after every hop of the jackal's bite.</summary>
        public const float ChainShare = 0.6f;
        /// <summary>How far the jackal smells a chest and an enemy (metres).</summary>
        public const float SmellChest = 160f, SmellFoe = 55f;

        private static readonly string[] JackalSpecs = { SpecLongChain, SpecKeenNose };
        private static readonly string[] WyvernSpecs = { SpecDeepPull, SpecHighEye };

        /// <summary>The Neon Jackal as a companion.</summary>
        public static readonly CompanionProfile Jackal = new CompanionProfile
        {
            Archetype = BondIds.NeonJackal,
            Title = "Neon Jackal",
            Role = "Hunter. Runs at your side, bites through a pack and sniffs out chests.",
            Locomotion = CompanionLocomotion.Walker,
            Explore = ExploreAssistKind.SniffOut,
            Combat = CombatAssistKind.MarkedBurst,
            WalkSpeed = 2.2f,
            RunSpeed = 6.8f,
            SprintSpeed = 11f,
            FlySpeed = 0f,
            TurnRate = 520f,
            HoverHeight = 0f,
            FollowDistance = 2.1f,
            Side = -1,
            BodyRadius = 0.36f,
            BodyHeight = 0.74f,
            ExploreTitle = "Sniff Out",
            ExploreText = "Smells the nearest closed chest and lights the way to it. With none near it points at an enemy, in a mission at your goal.",
            CombatTitle = "Storm Bite",
            CombatText = "Leaps at the target and bites. The lightning runs on to two more enemies. It leaves Stormlit: set it off with a clap, your second pair or a power.",
            Accent = new Color(0.36f, 0.95f, 0.98f),
            BaseLook = "neon_jackal"
        };

        /// <summary>The young Violet Wyvern as a companion.</summary>
        public static readonly CompanionProfile Wyvern = new CompanionProfile
        {
            Archetype = BondIds.VioletWyvern,
            Title = "Violet Wyvern",
            Role = "Diver. Flies at your shoulder and pulls light enemies together.",
            Locomotion = CompanionLocomotion.Hover,
            Explore = ExploreAssistKind.RelayHop,
            Combat = CombatAssistKind.Disruption,
            WalkSpeed = 2.4f,
            RunSpeed = 6.8f,
            SprintSpeed = 10.5f,
            FlySpeed = 11.5f,
            TurnRate = 460f,
            HoverHeight = 1.45f,
            FollowDistance = 2.6f,
            Side = 1,
            BodyRadius = 0.5f,
            BodyHeight = 0.55f,
            ExploreTitle = "High Eye",
            ExploreText = "Flies up, looks over the roofs and lights the way to your goal. It also bridges relays in front of you.",
            CombatTitle = "Void Dive",
            CombatText = "Dives at the target, staggers it and pulls light enemies around it together. It leaves Unmoored: set it off with a clap, your second pair or a power.",
            Accent = new Color(0.76f, 0.52f, 1f),
            BaseLook = "violet_wyvern"
        };

        /// <summary>The profile of a tamed kind, or null.</summary>
        public static CompanionProfile Get(string archetype)
        {
            return archetype == BondIds.NeonJackal ? Jackal : (archetype == BondIds.VioletWyvern ? Wyvern : null);
        }

        /// <summary>
        /// The body of a tamed kind, or null for another archetype. It keeps the wild animal's own build (the sculpted body
        /// fits its bones), only the size and the colour of its crystals are those of a pet: the jackal stands about hip
        /// high, the wyvern is a young one with wings of about 2.2 metres.
        /// </summary>
        public static CreatureLook Look(string archetype, int seed, int evolution)
        {
            float grow = 1f + 0.05f * Mathf.Clamp(evolution, 0, 2);
            if (archetype == BondIds.NeonJackal)
            {
                CreatureLook k = CreatureLooks.For("neon_jackal", seed).Clone();
                k.Scale = 1.16f * grow;
                // Turquoise, whatever the wild one wore: the colour of its Storm heart.
                k.Crystal = new Vector2Int(0, k.Crystal.y);
                k.Glow = new Vector2Int(0, k.Glow.y);
                return k;
            }
            if (archetype == BondIds.VioletWyvern)
            {
                CreatureLook k = CreatureLooks.For("violet_wyvern", seed).Clone();
                k.Scale = 0.44f * grow;
                return k;
            }
            return null;
        }

        /// <summary>Where to find the wild ones he has not tamed yet and how it is done, for the BONDS page ("" when he has both).</summary>
        public static string TameHint(bool hasJackal, bool hasWyvern)
        {
            if (hasJackal && hasWyvern) return "";
            string who = !hasJackal && !hasWyvern ? JackalPlace + ", and " + WyvernPlace : (hasJackal ? WyvernPlace : JackalPlace);
            return "You can tame " + who + ". Weaken one, or crouch close to a calm one. When it kneels, offer it a crystal.";
        }

        private const string JackalPlace = "a Neon Jackal (sanctuary, C on the map; city parks; Badlands at night)";
        private const string WyvernPlace = "a Violet Wyvern (Badlands at night, the Veil)";

        /// <summary>Health at Bonded without tuning, or the given number for the rescued ones.</summary>
        public static float Health(string archetype, float other)
        {
            return archetype == BondIds.NeonJackal ? 85f : (archetype == BondIds.VioletWyvern ? 65f : other);
        }

        /// <summary>Damage of the bite or the dive at Bonded without tuning, or the given number for the rescued ones.</summary>
        public static float Damage(string archetype, float other)
        {
            return archetype == BondIds.NeonJackal ? 18f : (archetype == BondIds.VioletWyvern ? 13f : other);
        }

        /// <summary>Seconds between two attacks at Bonded, or the given number for the rescued ones.</summary>
        public static float Cooldown(string archetype, float other)
        {
            return archetype == BondIds.NeonJackal ? 12f : (archetype == BondIds.VioletWyvern ? 14f : other);
        }

        /// <summary>The two specializations of a tamed kind, or null.</summary>
        public static string[] Specs(string archetype)
        {
            return archetype == BondIds.NeonJackal ? JackalSpecs : (archetype == BondIds.VioletWyvern ? WyvernSpecs : null);
        }

        /// <summary>True for the two that find their way sooner and further.</summary>
        public static bool Keen(string spec) { return spec == SpecKeenNose || spec == SpecHighEye; }

        /// <summary>The name of a specialization of a tamed kind, or null.</summary>
        public static string SpecTitle(string spec)
        {
            switch (spec)
            {
                case SpecLongChain: return "Long Chain";
                case SpecKeenNose: return "Keen Nose";
                case SpecDeepPull: return "Deep Pull";
                case SpecHighEye: return "High Eye";
                default: return null;
            }
        }

        /// <summary>What a specialization of a tamed kind does ("" for another one).</summary>
        public static string SpecText(string spec)
        {
            switch (spec)
            {
                case SpecLongChain: return "The bite runs on to three more enemies instead of two.";
                case SpecKeenNose: return "Sniff Out reaches 50% further and recharges 2 s sooner.";
                case SpecDeepPull: return "The dive pulls light enemies together from 9 m instead of 6 m.";
                case SpecHighEye: return "High Eye reveals 50% further and recharges 2 s sooner.";
                default: return "";
            }
        }

        /// <summary>How many more enemies the jackal's bite reaches.</summary>
        public static int ChainHops(string spec) { return spec == SpecLongChain ? 3 : 2; }

        /// <summary>How far the wyvern's dive gathers.</summary>
        public static float Gather(string spec) { return spec == SpecDeepPull ? GatherRadius * 1.5f : GatherRadius; }

        /// <summary>How many metres an enemy is moved so that he ends up near the middle, never through it.</summary>
        public static float GatherMetres(float distance, float radius)
        {
            return distance <= GatherKeep || distance > radius ? 0f : Mathf.Min(distance - GatherKeep, 4f);
        }

        /// <summary>The name of the attack with another heart ("Ember Bite"), or null for the rescued ones.</summary>
        public static string Attack(string archetype, WarFamily f)
        {
            if (!BondIds.IsWild(archetype)) return null;
            return PetHeartRules.Title(f) + (archetype == BondIds.NeonJackal ? " Bite" : " Dive");
        }

        /// <summary>What the attack does with another heart, or null for the rescued ones.</summary>
        public static string AttackText(string archetype, WarFamily f)
        {
            if (!BondIds.IsWild(archetype)) return null;
            string first = archetype == BondIds.NeonJackal
                ? "Leaps at the target and bites. The bite runs on to more enemies."
                : "Dives at the target, staggers it and pulls light enemies together.";
            return first + " " + PetHeartRules.Effect(f) + " It leaves " + PetHeartRules.MarkName(f) + ": set it off with a clap, your second pair or a power.";
        }

        /// <summary>How much smaller (or bigger) the pet is than the wild one it was: it changes size while its wild crystals fall off.</summary>
        public static float SizeChange(string archetype, int seed)
        {
            CreatureLook pet = Look(archetype, seed, 0);
            return pet == null ? 1f : pet.Scale / Mathf.Max(0.05f, CreatureLooks.For(archetype, seed).Scale);
        }

        /// <summary>The honest line about the bike, with the way out of it.</summary>
        public static string NoFusion(string name) { return name + " does not join the bike. Bring a rescued companion along for that (Pause, BONDS)."; }

        // Seven kinds with three lines each, in the order of CompanionBarkH8S.
        private static readonly string[] JackalLines =
        {
            "[snaps its jaws, sparks fly]", "[a short, proud bark]", "[shakes the lightning off its fur]",
            "[growls low at the marked one]", "[ears up, eyes on the target]", "[a sharp bark: that one]",
            "[whines and favours one leg]", "[its crystals flicker weakly]", "[presses close to your leg]",
            "[lies down, breathing hard]", "[curls up around its crystals]", "[a tired sigh, then quiet]",
            "[comes running, tail high]", "[skids to a stop beside you]", "[a happy bark as it catches up]",
            "[stretches and shakes itself]", "[its crystals glow steadily again]", "[bounces on its front paws]",
            "[nose down, then a bright bark]", "[points with its whole body]", "[sniffs twice and looks at you]"
        };

        private static readonly string[] WyvernLines =
        {
            "[a thin cry as it pulls up]", "[folds its wings, very pleased]", "[violet light runs along its wings]",
            "[circles over the marked one]", "[a low hiss at the target]", "[its eyes stay on that one]",
            "[one wing beats slower]", "[its crystals dim]", "[flies close behind your shoulder]",
            "[sinks down and folds its wings]", "[hides its head under a wing]", "[a faint hum, then quiet]",
            "[glides in over your head]", "[lands on the air beside you]", "[a clear call as it catches up]",
            "[spreads its wings wide]", "[its crystals burn even and calm]", "[one quick loop around you]",
            "[a high call toward the way ahead]", "[hovers and looks back at you]", "[tilts its wings that way]"
        };

        /// <summary>What a tamed kind does when something happens (subtitles), or null for the rescued ones.</summary>
        public static string[] Barks(string archetype)
        {
            return archetype == BondIds.NeonJackal ? JackalLines : (archetype == BondIds.VioletWyvern ? WyvernLines : null);
        }

        /// <summary>What a tuning level costs (real materials, most of them from its own kind). Empty outside 1 to 3.</summary>
        public static BondCost[] TuningCost(string archetype, int level)
        {
            if (archetype == BondIds.NeonJackal)
            {
                if (level == 1) return new[] { new BondCost("jackal_fang", 2), new BondCost("mite_dust", 4) };
                if (level == 2) return new[] { new BondCost("neon_hide", 2), new BondCost("jackal_fang", 3), new BondCost("shard_chunk", 3) };
                if (level == 3) return new[] { new BondCost("core_volt", 1), new BondCost("neon_hide", 3), new BondCost("rift_shard", 2) };
            }
            else if (archetype == BondIds.VioletWyvern)
            {
                if (level == 1) return new[] { new BondCost("void_thread", 2), new BondCost("mite_dust", 4) };
                if (level == 2) return new[] { new BondCost("wyvern_membrane", 1), new BondCost("void_thread", 3), new BondCost("shard_chunk", 3) };
                if (level == 3) return new[] { new BondCost("wyvern_membrane", 2), new BondCost("rift_shard", 3), new BondCost("void_thread", 4) };
            }
            return new BondCost[0];
        }
    }
}
