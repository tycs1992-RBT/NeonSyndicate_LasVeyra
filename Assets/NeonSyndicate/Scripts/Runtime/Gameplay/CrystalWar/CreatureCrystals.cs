namespace NeonSyndicate
{
    /// <summary>
    /// Which creatures carry the crystal of a family, and how many they leave: a boss ten, a great beast four, an elite two,
    /// and an ordinary one now and then a single crystal. The family is the light the creature wears; a boss breaks into the
    /// crystals of its card (BossCatalog). Harmless little animals are not in the list. Engine-free, tested offline
    /// (CreatureCrystalTests).
    /// </summary>
    public static class CreatureCrystals
    {
        /// <summary>One species: its family, and how often an ordinary one leaves a crystal (0 to 1).</summary>
        public struct Vein
        {
            public readonly string Species;
            public readonly WarFamily Family;
            public readonly float Often;

            public Vein(string species, WarFamily family, float often)
            {
                Species = species;
                Family = family;
                Often = often;
            }
        }

        /// <summary>
        /// Every species with crystal in it. Often is 0 where the species table pays Ember crystals already, and for
        /// machines: of those only the elite ones carry some. The handlers' beasts have the family of their handler
        /// (CrewRules.Beast).
        /// </summary>
        public static readonly Vein[] All =
        {
            new Vein("ember_scavenger", WarFamily.Ember, 0f),
            new Vein("ash_burrower", WarFamily.Ember, 0f),
            new Vein("furnace_caster", WarFamily.Ember, 0f),
            new Vein("extraction_sentinel", WarFamily.Ember, 0f),
            new Vein("sand_golem", WarFamily.Ember, 0.5f),
            new Vein("sun_griffin", WarFamily.Ember, 0.4f),
            new Vein("quartz_drake", WarFamily.Ember, 1f),
            new Vein("dune_wyrm", WarFamily.Ember, 1f),
            new Vein("neon_jackal", WarFamily.Storm, 0.2f),
            new Vein("shard_golem", WarFamily.Storm, 0.5f),
            new Vein("repair_construct", WarFamily.Storm, 0f),
            new Vein("hollow_shade", WarFamily.Void, 0.25f),
            new Vein("hollow", WarFamily.Void, 0.2f),
            new Vein("crystal_basilisk", WarFamily.Void, 0.5f),
            new Vein("violet_wyvern", WarFamily.Void, 0.5f),
            // Mites come in swarms of six and more.
            new Vein("glass_mite", WarFamily.Glass, 0.04f),
            new Vein("glasswing_ambusher", WarFamily.Glass, 0.25f),
            new Vein("mirror_wraith", WarFamily.Glass, 0.5f),
            new Vein("frost_stalker", WarFamily.Glass, 0.4f),
            new Vein("rime_griffin", WarFamily.Glass, 0.4f),
            new Vein("snow_hollow", WarFamily.Glass, 0.25f)
        };

        /// <summary>The entry of a species. False when there is no crystal in it.</summary>
        public static bool Find(string species, out Vein vein)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Species != species) continue;
                vein = All[i];
                return true;
            }
            vein = new Vein();
            return false;
        }

        /// <summary>
        /// The boss a fallen creature was, or null. A boss of a Shatter Night has the body of an ordinary species and is known
        /// by the name on its bar.
        /// </summary>
        public static BossEntry BossOf(string species, string name)
        {
            BossEntry e = BossCatalog.Find(species);
            if (e != null || string.IsNullOrEmpty(name)) return e;
            e = BossCatalog.Find(name.ToLowerInvariant());
            return e != null && e.Kind == BossKind.Night ? e : null;
        }

        /// <summary>
        /// How many crystals a fallen creature leaves, and of which family. name is what its bar called it, roll is evenly
        /// random (0 to 1) and counts for ordinary ones only.
        /// </summary>
        public static int Drop(CreatureSpecies sp, string name, bool elite, float roll, out WarFamily family)
        {
            family = WarFamily.Ember;
            if (sp == null) return 0;
            BossEntry boss = BossOf(sp.Id, name);
            if (boss != null) return OfBoss(boss, out family);
            Vein v;
            if (!Find(sp.Id, out v)) return 0;
            family = v.Family;
            if (sp.GreatBeast) return FamilyCrystals.Drop(FamilyCrystals.Captain);
            if (elite) return FamilyCrystals.Drop(FamilyCrystals.Elite);
            return roll < v.Often ? 1 : 0;
        }

        /// <summary>What a boss of the catalog breaks into. Zero for null.</summary>
        public static int OfBoss(BossEntry boss, out WarFamily family)
        {
            family = boss != null ? boss.Look : WarFamily.Ember;
            return boss != null ? FamilyCrystals.Drop(FamilyCrystals.Boss) : 0;
        }
    }
}
