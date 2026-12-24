using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How a form of the gauntlets is earned.</summary>
    public enum FormSource { Story, Trial, Boss, Captain, Forge }

    /// <summary>
    /// The twelve forms of the crystal gauntlets, free of the engine: names, families, where each is earned, mastery and the
    /// wheel of four families. A form's family is its number modulo four, in the order Ember, Storm, Void, Glass.
    /// </summary>
    public static class GauntletRules
    {
        /// <summary>How many forms there are, and how many levels of mastery each has.</summary>
        public const int Forms = 12, MasteryLevels = 5;
        /// <summary>Damage and balance factors of the wheel: the winning family, an even match and the losing one.</summary>
        public const float WinWard = 2.2f, LoseWard = 0.5f, WinHealth = 1.15f, LoseHealth = 0.85f;

        public static readonly string[] Names =
        {
            "Ember blade", "Storm cannon", "Void fist", "Glass shield",
            "Ember claws", "Storm whip", "Void scythe", "Glass bow",
            "Ember maul", "Storm spear", "Void hook", "Glass fans"
        };

        /// <summary>One short line for the wheel and the page.</summary>
        public static readonly string[] Blurbs =
        {
            "Long burning cuts. Far: a wave of fire.",
            "Quick shocks. Far: bolts, held for a big one that jumps.",
            "Slow and heavy. Far: a lunge that throws them into walls.",
            "Turns blows aside. Far: a thrown pane that comes back.",
            "Very fast, one enemy at a time. Far: a burning pounce.",
            "Wide reach around you. Far: a long lash that drags them closer.",
            "Great sweeps through a crowd. Far: a low crescent through all.",
            "Keeps its distance. Far: arrows of ice, held for a piercing one.",
            "Slow, splits the ground. Far: a leap that ends in a slam.",
            "Long thrusts. Far: a thrown spear that sticks and returns.",
            "Hooks and slams. Far: a chain that pulls them, or you.",
            "Dancing cuts. Far: two fans that fly out in a curve and back."
        };

        private static readonly FormSource[] Sources =
        {
            FormSource.Story, FormSource.Story, FormSource.Story, FormSource.Story,
            FormSource.Trial, FormSource.Captain, FormSource.Boss, FormSource.Trial,
            FormSource.Forge, FormSource.Forge, FormSource.Forge, FormSource.Boss
        };

        /// <summary>Mastery points needed for levels 2 to 5. A landed hit is one point, a heavy or a special two, a set off three.</summary>
        private static readonly int[] Steps = { 60, 180, 420, 900 };

        /// <summary>The family of a form.</summary>
        public static WarFamily Family(ArmKind k) { return (WarFamily)((int)k % 4); }

        /// <summary>Where a form comes from.</summary>
        public static FormSource Source(ArmKind k) { return Sources[Mathf.Clamp((int)k, 0, Forms - 1)]; }

        /// <summary>The exact place where a form is earned, one line for the page (the table is in FormEarnRules).</summary>
        public static string Where(ArmKind k) { return FormEarnRules.Where(k); }

        /// <summary>Mastery level 1 to 5 for these points.</summary>
        public static int Level(int points)
        {
            int level = 1;
            for (int i = 0; i < Steps.Length; i++) if (points >= Steps[i]) level = i + 2;
            return level;
        }

        /// <summary>Points at which this level begins (0 for level 1).</summary>
        public static int PointsFor(int level) { return level <= 1 ? 0 : Steps[Mathf.Clamp(level, 2, MasteryLevels) - 2]; }

        /// <summary>How far the crystal has come to the next level, 0 to 1 (1 at the top level).</summary>
        public static float Progress(int points)
        {
            int level = Level(points);
            if (level >= MasteryLevels) return 1f;
            float from = PointsFor(level), to = PointsFor(level + 1);
            return Mathf.Clamp01((points - from) / Mathf.Max(1f, to - from));
        }

        /// <summary>The family this one beats: Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember.</summary>
        public static WarFamily Beats(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return WarFamily.Glass;
                case WarFamily.Glass: return WarFamily.Storm;
                case WarFamily.Storm: return WarFamily.Void;
                default: return WarFamily.Ember;
            }
        }

        /// <summary>1 when the attacker's family wins, -1 when it loses, 0 for an even match.</summary>
        public static int Edge(WarFamily attacker, WarFamily target)
        {
            return Beats(attacker) == target ? 1 : (Beats(target) == attacker ? -1 : 0);
        }

        /// <summary>Factor on damage to wards and balance.</summary>
        public static float WardFactor(WarFamily attacker, WarFamily target)
        {
            int e = Edge(attacker, target);
            return e > 0 ? WinWard * RelicMods.WardEdge : (e < 0 ? LoseWard : 1f);
        }

        /// <summary>Factor on damage to health.</summary>
        public static float HealthFactor(WarFamily attacker, WarFamily target)
        {
            int e = Edge(attacker, target);
            return e > 0 ? WinHealth : (e < 0 ? LoseHealth : 1f);
        }
    }
}
