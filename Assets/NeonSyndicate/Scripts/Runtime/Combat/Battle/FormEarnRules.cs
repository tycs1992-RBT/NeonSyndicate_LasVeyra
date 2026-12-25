using System;

namespace NeonSyndicate
{
    /// <summary>
    /// Where each of the twelve forms of the gauntlets is earned, free of the engine: which named boss gives which form, the
    /// exact words the GAUNTLETS page shows for a form he does not have yet, what the Forge asks for the three forms it
    /// makes, and a few plain words about what each form does with a light hit, a heavy hit and its far move. The kind of
    /// source itself stays in GauntletRules.Source; this table must agree with it (tested offline).
    /// </summary>
    public static class FormEarnRules
    {
        /// <summary>The longest text of each kind, so every one fits its box on the page at 1080p.</summary>
        public const int ShortMax = 22, WhereMax = 72, WordsMax = 36;
        /// <summary>Family crystals for a form of the Forge, and the most ordinary materials beside them.</summary>
        public const int ForgeCrystals = 30, ForgeMaterialsMax = 3;
        /// <summary>The first keep, whose captain most players meet first (he is named on the page).</summary>
        public const string FirstKeep = "keep_ember_court";

        /// <summary>The named boss whose first defeat gives a form ("" for every other form). Both stand in the first half of the game.</summary>
        private static readonly string[] Boss =
        {
            "", "", "", "",
            "", "", "golem_foreman", "",
            "", "", "", "mirage_djinn"
        };

        private static readonly string[] Shorts =
        {
            "Your story", "Your story", "Your story", "Your story",
            "Proving Ring trial", "A keep captain", "Shard Golem Foreman", "Proving Ring trial",
            "The Forge", "The Forge", "The Forge", "Mirage Djinn"
        };

        private static readonly string[] Wheres =
        {
            "Your story wakes it.", "Your story wakes it.", "Your story wakes it.", "Your story wakes it.",
            "Win the trial of claws in the Proving Ring in front of Veyra Lofts.",
            "Beat a keep captain. The first one: the Ash Marshal at Cinderhall.",
            "Beat the Shard Golem Foreman on the quarry floor.",
            "Win the trial of the bow in the Proving Ring in front of Veyra Lofts.",
            "Make it at any Forge: 30 Ember Crystals and two common finds.",
            "Make it at any Forge: 30 Storm Crystals and two common finds.",
            "Make it at any Forge: 30 Void Crystals and two common finds.",
            "Beat the Mirage Djinn on the Mirage Flats. It comes at night."
        };

        private static readonly string[] Lights =
        {
            "Long cuts that burn", "Quick shocks", "Slow, heavy blows", "Short bashes that turn blows",
            "A storm of fast rakes", "Wide lashes all round", "Great sweeps", "Close cuts with the bow's arms",
            "Slow crushing swings", "Long thrusts", "Hooks that pull", "Dancing double cuts"
        };

        private static readonly string[] Heavies =
        {
            "A burning overhead cut", "A blast at short range", "A slam that throws them", "A shove with the whole pane",
            "A leap that pins one enemy", "A crack that stuns", "A reaping cut through all", "A point blank shot",
            "A blow that splits the ground", "A lunge through a line", "A slam into the ground", "A spinning cut that turns bolts"
        };

        private static readonly string[] Fars =
        {
            "A wave of fire", "Bolts, held for a big one", "A lunge into walls", "A pane that comes back",
            "A burning pounce", "A lash that pulls you in", "A cut that drags them in", "Arrows of ice, held to pierce",
            "A line of eruptions", "A spear that calls lightning", "A chain: pulls them, or you", "Two fans in a circle"
        };

        private static readonly CoreCost[] Prices =
        {
            new CoreCost(0, "ember_crystal", ForgeCrystals, "shard_chunk", 6, "jackal_fang", 4),
            new CoreCost(0, "storm_crystal", ForgeCrystals, "shard_chunk", 6, "glass_chitin", 5),
            new CoreCost(0, "void_crystal", ForgeCrystals, "hollow_essence", 5, "mite_dust", 6)
        };

        private static int At(ArmKind k) { return Math.Max(0, Math.Min(GauntletRules.Forms - 1, (int)k)); }

        /// <summary>The id of the named boss that gives this form (BossCatalog), or "" when no boss does.</summary>
        public static string BossOf(ArmKind k) { return Boss[At(k)]; }

        /// <summary>A few words for the small card of a form he does not have.</summary>
        public static string Short(ArmKind k) { return Shorts[At(k)]; }

        /// <summary>The exact place where a form is earned, one line.</summary>
        public static string Where(ArmKind k) { return Wheres[At(k)]; }

        /// <summary>What the light hits, the heavy hit and the far move of a form do, each in a few plain words.</summary>
        public static string Light(ArmKind k) { return Lights[At(k)]; }
        public static string Heavy(ArmKind k) { return Heavies[At(k)]; }
        public static string Far(ArmKind k) { return Fars[At(k)]; }

        /// <summary>What the Forge asks for a form, or null for a form it does not make.</summary>
        public static CoreCost Price(ArmKind k)
        {
            if (GauntletRules.Source(k) != FormSource.Forge) return null;
            int family = At(k) % 4;
            return family < Prices.Length ? Prices[family] : null;
        }

        /// <summary>
        /// The form a beaten boss gives, or -1. A keep captain (every one of them) gives the form whose source is Captain; a
        /// named boss gives the form the table names. keepCaptain says the id is a keep's (BossKind.Keep in the catalog).
        /// </summary>
        public static int FormOf(string bossId, bool keepCaptain)
        {
            if (string.IsNullOrEmpty(bossId)) return -1;
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                if (keepCaptain ? GauntletRules.Source((ArmKind)i) == FormSource.Captain : Boss[i] == bossId) return i;
            }
            return -1;
        }

        /// <summary>
        /// Family crystals an hour of fighting one crew leaves, with the drop table of FamilyCrystals: about ninety ordinary
        /// fighters (one in two leaves a crystal), eight elites and one captain.
        /// </summary>
        public static int HourOfOneCrew()
        {
            return (int)(90 * FamilyCrystals.OrdinaryChance * FamilyCrystals.Drop(FamilyCrystals.Ordinary))
                   + 8 * FamilyCrystals.Drop(FamilyCrystals.Elite) + FamilyCrystals.Drop(FamilyCrystals.Captain);
        }
    }
}
