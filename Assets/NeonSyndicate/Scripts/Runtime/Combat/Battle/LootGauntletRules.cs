using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a trait of a loot gauntlet is called, what it does in words, and which forms can carry it.</summary>
    public sealed class ShellTrait
    {
        public string Name, Line, Word;
        /// <summary>One bit for each form that can carry it.</summary>
        public int Forms;
    }

    /// <summary>One of the twelve named gauntlets: its name, the rule only it has, and how it looks.</summary>
    public sealed class NamedShell
    {
        public string Name, Rule, Look;
    }

    /// <summary>
    /// The rules of loot gauntlets, free of the engine. A loot gauntlet is the shell of one of the twelve forms: it has a
    /// rarity, a level and one to three traits, and it is worked out from its seed, so the same seed always gives the same
    /// one. Mastery, moves and the special stay with the form.
    /// </summary>
    public static class LootGauntletRules
    {
        /// <summary>Most shells in the bag, highest level, and how much one level is worth.</summary>
        public const int MostInBag = 60, TopLevel = 60;
        public const float PerLevel = 0.012f;
        /// <summary>One drop in five is for a form he has not learned yet.</summary>
        public const float SealedShare = 0.2f;

        private static readonly float[] RarityWorth = { 0f, 0.04f, 0.08f, 0.13f, 0.19f, 0.26f };
        private static readonly int[] TraitCount = { 1, 1, 2, 2, 3, 3 };
        private static readonly int[] BreakCrystals = { 3, 6, 12, 25, 50, 100 };
        private const int All = 0xfff;

        // Numbers of the traits; saves keep them, so the order never changes.
        public const int Reaper = 0, WideArc = 1, Splinter = 2, TwinMark = 3, LongChain = 4, Overtone = 5, QuickHands = 6, Drinker = 7,
            Riposte = 8, Slipstream = 9, Bulwark = 10, TitanGrip = 11, PackBond = 12, TagEcho = 13, MoltenForm = 14, Harvest = 15,
            FarReach = 16, HairTrigger = 17, Skyhook = 18, Juggernaut = 19, Wheelbreaker = 20, Leech = 21, Aftershock = 22, TideCaller = 23;

        /// <summary>The twenty four traits.</summary>
        public static readonly ShellTrait[] Traits =
        {
            T("Reaper", "Reaping", "Every kill makes the next blow 6 percent stronger, up to 60. Three seconds without one and it is gone.", All),
            T("Wide Arc", "Sweeping", "Light and heavy hits reach a quarter farther.", Bits(ArmKind.Ember, ArmKind.StormWhip, ArmKind.VoidScythe, ArmKind.EmberMaul, ArmKind.GlassFans)),
            T("Splinter", "Splintering", "What it kills throws three sharp pieces at the others.", All),
            T("Twin Mark", "Twin", "A heavy hit fills all three mark crystals at once.", All),
            T("Long Chain", "Chaining", "Fusions jump six enemies farther.", All),
            T("Overtone", "Ringing", "An Overtone (a mark set off by its own family) adds almost half to the hit, not a quarter.", All),
            T("Quick Hands", "Quick", "You can clap sooner, and the fresh pair stays fresh for five seconds.", All),
            T("Drinker", "Thirsty", "A Catch pays for two heavy hits instead of one.", All),
            T("Riposte", "Answering", "A Parry throws this style's far move at once, for free.", All),
            T("Slipstream", "Slipping", "Time stays slow a little longer after a Slip.", All),
            T("Bulwark", "Stubborn", "Guarding costs a third less stamina.", Bits(ArmKind.Glass, ArmKind.Void, ArmKind.EmberMaul, ArmKind.VoidHook)),
            T("Titan Grip", "Titan", "In a Clash the good moment is a third wider.", All),
            T("Pack Bond", "Bonded", "Kills fill the Bond half again as fast.", All),
            T("Tag Echo", "Echoing", "The pet is ready for its next tag move three seconds sooner.", All),
            T("Molten Form", "Molten", "The Bond Form lasts four seconds longer, and every kill in it adds a little.", All),
            T("Harvest", "Gathering", "Fallen enemies drop almost a third more crystals.", All),
            T("Far Reach", "Far", "Far moves cost much less energy.", All),
            T("Hair Trigger", "Eager", "Charged hits are ready a third sooner.", All),
            T("Skyhook", "Rising", "Every hit in the air lifts you again and hits a fifth harder.", Bits(ArmKind.EmberClaws, ArmKind.StormSpear, ArmKind.GlassFans, ArmKind.GlassBow)),
            T("Juggernaut", "Charging", "The dash hit goes through everything in its way.", All),
            T("Wheelbreaker", "Defiant", "Your crystal is never weak against another family.", All),
            T("Leech", "Hungry", "Every kill heals a little.", All),
            T("Aftershock", "Trembling", "The special of the second pair strikes a second time at half strength.", All),
            T("Tide Caller", "Crowded", "Two percent stronger for each enemy close by, up to 40.", All)
        };

        /// <summary>The twelve named gauntlets, one for each form.</summary>
        public static readonly NamedShell[] Named =
        {
            N("Dawnsplitter", "Every fourth light hit throws a wave of fire for free.", "A white hot edge that leaves a slow trail of embers."),
            N("Thunderhead", "A full charge splits into three bolts.", "A barrel of dark cloud glass with sparks crawling inside."),
            N("Null Anvil", "A heavy hit leaves a well that drags the crowd in for two seconds.", "A black block over the knuckles, one violet seam, grit floating up."),
            N("Pale Aegis", "A guard just in time throws a ring of panes back.", "A milk white pane with frost growing over it."),
            N("Cinder Kin", "Two kills close together send the next pounce by itself.", "Five long talons of coal, lit from the roots."),
            N("Skein's Tongue", "The lash forks and strikes two more.", "Braided teal wire with bright knots."),
            N("Harrow", "The crescent comes back.", "A thin violet moon whose edge eats the light."),
            N("Long Winter", "A full draw leaves a wall of ice along its path.", "Tall clear limbs and a string of light."),
            N("Kiln Heart", "The slam leaves a pool of melted stone for four seconds.", "A cracked boulder with a furnace inside."),
            N("Rod of Nine", "The planted spear calls lightning on every marked enemy.", "A split lightning rod with three prongs."),
            N("Undertow", "The chain pulls three at once.", "An anchor on a chain of dark links."),
            N("Mirage Wings", "The fans leave two mirror fans that copy your next move.", "Peacock panes with rainbow edges.")
        };

        /// <summary>For each family the traits a Mythic one always has one of.</summary>
        private static readonly int[][] FamilyTraits =
        {
            new[] { Reaper, Splinter, MoltenForm, Aftershock },
            new[] { LongChain, QuickHands, HairTrigger, Juggernaut },
            new[] { TwinMark, TitanGrip, Leech, TideCaller },
            new[] { Overtone, Drinker, Riposte, Slipstream }
        };

        private static ShellTrait T(string name, string word, string line, int forms) { return new ShellTrait { Name = name, Word = word, Line = line, Forms = forms }; }

        private static NamedShell N(string name, string rule, string look) { return new NamedShell { Name = name, Rule = rule, Look = look }; }

        private static int Bits(params ArmKind[] forms)
        {
            int b = 0;
            for (int i = 0; i < forms.Length; i++) b |= 1 << (int)forms[i];
            return b;
        }

        private static int At(int v, int count) { return Mathf.Clamp(v, 0, count - 1); }

        /// <summary>True when this form can carry this trait.</summary>
        public static bool Fits(int trait, ArmKind form) { return trait >= 0 && trait < Traits.Length && (Traits[trait].Forms >> (int)form & 1) == 1; }

        /// <summary>How many traits a shell of this rarity has (a named one carries its own rule and two more).</summary>
        public static int TraitsOf(Rarity r) { return TraitCount[At((int)r, TraitCount.Length)]; }

        /// <summary>How much stronger the form hits with this shell on: 1 is a bare arm.</summary>
        public static float Worth(LootGauntletSave s)
        {
            if (s == null) return 1f;
            return 1f + RarityWorth[At(s.Rarity, RarityWorth.Length)] + PerLevel * (Mathf.Clamp(s.Level, 1, TopLevel) - 1);
        }

        /// <summary>The level of a drop: the player's level, the breach's tier and the city tier, like the guns.</summary>
        public static int LevelFor(int playerLevel, int breachTier, int cityTier)
        {
            return Mathf.Clamp(GearScoreRules.LootItemLevel(playerLevel, breachTier, cityTier), 1, TopLevel);
        }

        /// <summary>
        /// Works out the shell of a seed. The form is given; the traits come from the seed. A named one is Legendary and has
        /// two traits beside its own rule. The uid is given by whoever puts it into the bag.
        /// </summary>
        public static LootGauntletSave Make(int seed, ArmKind form, Rarity rarity, int level, bool named)
        {
            GRand r = new GRand(seed);
            LootGauntletSave s = new LootGauntletSave
            {
                Seed = seed,
                Form = Mathf.Clamp((int)form, 0, GauntletRules.Forms - 1),
                Rarity = named ? (int)Rarity.Legendary : Mathf.Clamp((int)rarity, 0, (int)Rarity.Mythic),
                Level = Mathf.Clamp(level, 1, TopLevel),
                Named = named ? Mathf.Clamp((int)form, 0, GauntletRules.Forms - 1) : -1
            };
            int want = named ? 2 : TraitsOf((Rarity)s.Rarity);
            if (s.Rarity == (int)Rarity.Mythic)
            {
                int[] own = FamilyTraits[(int)GauntletRules.Family((ArmKind)s.Form)];
                s.Traits.Add(own[r.Range(0, own.Length)]);
            }
            for (int guard = 0; s.Traits.Count < want && guard < 200; guard++)
            {
                int t = r.Range(0, Traits.Length);
                if (Fits(t, (ArmKind)s.Form) && !s.Traits.Contains(t)) s.Traits.Add(t);
            }
            return s;
        }

        /// <summary>
        /// Which form a drop is for: four times in five one he knows, else one he does not (it stays sealed until he learns
        /// it). With all forms known it is always a known one.
        /// </summary>
        public static ArmKind FormFor(GRand r, int knownBits)
        {
            List<int> known = new List<int>(), other = new List<int>();
            for (int i = 0; i < GauntletRules.Forms; i++) (((knownBits >> i) & 1) == 1 ? known : other).Add(i);
            bool closed = other.Count > 0 && (known.Count == 0 || r.Chance(SealedShare));
            List<int> from = closed ? other : known;
            return (ArmKind)from[r.Range(0, from.Count)];
        }

        /// <summary>What it is called: its own name, or its first trait before the name of the form.</summary>
        public static string NameOf(LootGauntletSave s)
        {
            if (s == null) return "";
            if (s.Named >= 0) return Named[At(s.Named, Named.Length)].Name;
            string form = Capital(GauntletRules.Names[At(s.Form, GauntletRules.Forms)]);
            return s.Traits.Count > 0 && s.Traits[0] >= 0 && s.Traits[0] < Traits.Length ? Traits[s.Traits[0]].Word + " " + form : form;
        }

        /// <summary>The family crystals it breaks down into.</summary>
        public static int CrystalsFor(LootGauntletSave s) { return s == null ? 0 : BreakCrystals[At(s.Rarity, BreakCrystals.Length)]; }

        /// <summary>From Epic up breaking one down gives a Shard Chunk too.</summary>
        public static int ChunksFor(LootGauntletSave s) { return s != null && s.Rarity >= (int)Rarity.Epic ? 1 : 0; }

        /// <summary>Family crystals to raise it by one level at the Forge.</summary>
        public static int RaiseCost(LootGauntletSave s) { return s == null ? 0 : 4 * Mathf.Clamp(s.Level, 1, TopLevel); }

        /// <summary>A shell read from a save with every number in its range, or null when it is not one.</summary>
        public static LootGauntletSave Fixed(LootGauntletSave s)
        {
            if (s == null || s.Uid <= 0 || s.Form < 0 || s.Form >= GauntletRules.Forms) return null;
            LootGauntletSave f = new LootGauntletSave
            {
                Uid = s.Uid, Seed = s.Seed, Form = s.Form, Rarity = Mathf.Clamp(s.Rarity, 0, (int)Rarity.Mythic),
                Level = Mathf.Clamp(s.Level, 1, TopLevel), Named = s.Named == s.Form ? s.Named : -1, Favorite = s.Favorite, Seen = s.Seen
            };
            for (int i = 0; s.Traits != null && i < s.Traits.Count && f.Traits.Count < 3; i++)
                if (Fits(s.Traits[i], (ArmKind)s.Form) && !f.Traits.Contains(s.Traits[i])) f.Traits.Add(s.Traits[i]);
            return f;
        }

        private static string Capital(string s) { return string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1); }
    }
}
