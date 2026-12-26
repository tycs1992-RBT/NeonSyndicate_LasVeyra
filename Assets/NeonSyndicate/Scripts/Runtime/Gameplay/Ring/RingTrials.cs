using System;

namespace NeonSyndicate
{
    /// <summary>How a trial is won.</summary>
    public enum TrialGoal { Fell, Answer, Fusions, Bond }

    /// <summary>One trial of the Proving Ring. The Id is the place in the save and never changes.</summary>
    public sealed class TrialDef
    {
        public int Id;
        public string Name, Task, Keys, Pad;
        public TrialGoal Goal;
        /// <summary>The answer to give (goal Answer) and how often; for Fusions how many different ones.</summary>
        public BattleAnswer Answer;
        public int Need;
        /// <summary>The waves. For goals other than Fell the last wave comes again until the goal is met.</summary>
        public RingFoe[][] Waves;
        /// <summary>The form the ring puts into the main hand (-1: his own choice), and the form a first win gives for good (-1 none).</summary>
        public int Main = -1, Grant = -1;
        /// <summary>Times in seconds for the three medals.</summary>
        public float Bronze, Silver, Gold;
        /// <summary>The family of the crystals it pays (-1: all four), and whether the gold medal also gives a facet stone.</summary>
        public int Crystal = -1;
        public bool Stone;
        /// <summary>How many may stand on the floor at once.</summary>
        public int Floor = 4;
        /// <summary>The Bond bar is full at the start, and a pet is lent when he has none.</summary>
        public bool Bond;
    }

    /// <summary>What a medal pays.</summary>
    public struct TrialPay
    {
        /// <summary>Crystals of each paid family.</summary>
        public int Crystals;
        /// <summary>-1: all four families.</summary>
        public int Family;
        public bool Stone;
    }

    /// <summary>The twelve trials of the Proving Ring and their rules, free of the engine.</summary>
    public static class RingTrials
    {
        public const int Count = 12;
        public const int Claws = 0, Bow = 1, Guard = 2, Parry = 3, Catch = 4, Slip = 5, Clash = 6, Fusion = 7, Bond = 8, Ten = 9, Captain = 10, LongProof = 11;
        public static readonly string[] MedalNames = { "Passed", "Bronze", "Silver", "Gold" };

        private static RingFoe F(CrewKind k, WarFamily f, int rank) { return new RingFoe(k, f, rank); }
        private static RingFoe O(CrewKind k, WarFamily f, int rank, BattleAnswer a) { return new RingFoe(k, f, rank, a, false); }

        private static RingFoe[] Many(int n, WarFamily f, int kindMix)
        {
            RingFoe[] l = new RingFoe[n];
            for (int i = 0; i < n; i++) l[i] = F(RingRules.KindAt(kindMix, i, n), kindMix == 4 && f == WarFamily.Ember && n > 5 ? (WarFamily)(i % 4) : f, 0);
            return l;
        }

        /// <summary>The table. Never reorder it and never change an Id: the save remembers wins and times by Id.</summary>
        public static readonly TrialDef[] All =
        {
            new TrialDef
            {
                Id = Claws, Name = "Trial of Claws", Task = "Beat five Glass echoes with the Ember claws. Win and the claws are yours.", Keys = "Left mouse: light. Hold: heavy", Pad = "RB: light. RT: heavy",
                Goal = TrialGoal.Fell, Main = 4, Grant = 4, Crystal = 0, Bronze = 150f, Silver = 80f, Gold = 50f,
                Waves = new[] { new[] { F(CrewKind.Striker, WarFamily.Glass, 0), F(CrewKind.Striker, WarFamily.Glass, 0), F(CrewKind.Caster, WarFamily.Glass, 0), F(CrewKind.Striker, WarFamily.Glass, 0), F(CrewKind.Warder, WarFamily.Glass, 0) } }
            },
            new TrialDef
            {
                Id = Bow, Name = "Trial of the Bow", Task = "Beat five Storm echoes with the Glass bow. Win and the bow is yours.", Keys = "Hold right mouse, then X: arrows", Pad = "Hold LT, then RT: arrows",
                Goal = TrialGoal.Fell, Main = 7, Grant = 7, Crystal = 3, Bronze = 150f, Silver = 85f, Gold = 55f,
                Waves = new[] { new[] { F(CrewKind.Caster, WarFamily.Storm, 0), F(CrewKind.Striker, WarFamily.Storm, 0), F(CrewKind.Caster, WarFamily.Storm, 0), F(CrewKind.Striker, WarFamily.Storm, 0), F(CrewKind.Caster, WarFamily.Storm, 0) } }
            },
            new TrialDef
            {
                Id = Guard, Name = "Trial of the Guard", Task = "Guard six attacks. Hold your guard before the blow lands.", Keys = "Hold right mouse", Pad = "Hold LT",
                Goal = TrialGoal.Answer, Answer = BattleAnswer.Guard, Need = 6, Crystal = 3, Floor = 2, Bronze = 90f, Silver = 50f, Gold = 30f,
                Waves = new[] { new[] { O(CrewKind.Striker, WarFamily.Storm, 0, BattleAnswer.Guard), O(CrewKind.Striker, WarFamily.Storm, 0, BattleAnswer.Guard) } }
            },
            new TrialDef
            {
                Id = Parry, Name = "Trial of the Parry", Task = "Parry five blows. Raise your guard just as the blow lands.", Keys = "Right mouse, at the last moment", Pad = "LT, at the last moment",
                Goal = TrialGoal.Answer, Answer = BattleAnswer.Parry, Need = 5, Crystal = 0, Floor = 2, Bronze = 100f, Silver = 55f, Gold = 32f,
                Waves = new[] { new[] { O(CrewKind.Striker, WarFamily.Ember, 0, BattleAnswer.Parry), O(CrewKind.Striker, WarFamily.Ember, 0, BattleAnswer.Parry) } }
            },
            new TrialDef
            {
                Id = Catch, Name = "Trial of the Catch", Task = "Catch five bolts. Raise your guard just as a bolt arrives.", Keys = "Right mouse, as the bolt arrives", Pad = "LT, as the bolt arrives",
                Goal = TrialGoal.Answer, Answer = BattleAnswer.Catch, Need = 5, Crystal = 1, Floor = 2, Stone = true, Bronze = 100f, Silver = 55f, Gold = 32f,
                Waves = new[] { new[] { O(CrewKind.Caster, WarFamily.Storm, 0, BattleAnswer.Catch), O(CrewKind.Caster, WarFamily.Ember, 0, BattleAnswer.Catch) } }
            },
            new TrialDef
            {
                Id = Slip, Name = "Trial of the Slip", Task = "Slip five attacks. Dodge just as the attack lands.", Keys = "Space or Alt, at the last moment", Pad = "B, at the last moment",
                Goal = TrialGoal.Answer, Answer = BattleAnswer.Slip, Need = 5, Crystal = 2, Floor = 2, Bronze = 110f, Silver = 60f, Gold = 36f,
                Waves = new[] { new[] { O(CrewKind.Striker, WarFamily.Ember, 0, BattleAnswer.Slip), O(CrewKind.Striker, WarFamily.Storm, 0, BattleAnswer.Slip) } }
            },
            new TrialDef
            {
                Id = Clash, Name = "Trial of the Clash", Task = "Meet a captain's great blow twice. Hold your heavy attack into it, then press attack once as each ring closes.", Keys = "Hold left mouse, then press it on each beat", Pad = "Hold RT, then press RB on each beat",
                Goal = TrialGoal.Answer, Answer = BattleAnswer.Clash, Need = 2, Crystal = 2, Floor = 1, Stone = true, Bronze = 120f, Silver = 70f, Gold = 40f,
                Waves = new[] { new[] { O(CrewKind.Striker, WarFamily.Void, 2, BattleAnswer.Clash) } }
            },
            new TrialDef
            {
                Id = Fusion, Name = "Trial of Fusion", Task = "Make three different Fusions. Mark an echo with one family, then set it off with another.", Keys = "R: clap. 1 to 4: powers", Pad = "X: clap. D-pad: powers",
                Goal = TrialGoal.Fusions, Need = 3, Crystal = -1, Floor = 3, Stone = true, Bronze = 150f, Silver = 90f, Gold = 55f,
                Waves = new[] { new[] { F(CrewKind.Striker, WarFamily.Glass, 1), F(CrewKind.Striker, WarFamily.Ember, 1), F(CrewKind.Caster, WarFamily.Void, 1) } }
            },
            new TrialDef
            {
                Id = Bond, Name = "Trial of the Bond", Task = "Send your pet with a Link Strike, then take the Bond Form.", Keys = "C: Link Strike. Hold C: Bond Form", Pad = "Y: Link Strike. Hold Y: Bond Form",
                Goal = TrialGoal.Bond, Need = 2, Crystal = -1, Floor = 3, Bond = true, Bronze = 120f, Silver = 60f, Gold = 30f,
                Waves = new[] { new[] { F(CrewKind.Striker, WarFamily.Storm, 0), F(CrewKind.Striker, WarFamily.Void, 0), F(CrewKind.Caster, WarFamily.Glass, 0) } }
            },
            new TrialDef
            {
                Id = Ten, Name = "Ten at Once", Task = "Ten echoes step out together. Beat them all.", Keys = "Everything you have", Pad = "Everything you have",
                Goal = TrialGoal.Fell, Crystal = -1, Floor = 10, Bronze = 240f, Silver = 150f, Gold = 100f,
                Waves = new[] { Many(10, WarFamily.Ember, 4) }
            },
            new TrialDef
            {
                Id = Captain, Name = "The Captain", Task = "Beat a Void captain and his two guards.", Keys = "Break his ward with Storm. Clash his great blow", Pad = "Break his ward with Storm. Clash his great blow",
                Goal = TrialGoal.Fell, Crystal = 2, Floor = 3, Stone = true, Bronze = 240f, Silver = 140f, Gold = 90f,
                Waves = new[] { new[] { F(CrewKind.Striker, WarFamily.Void, 2), F(CrewKind.Caster, WarFamily.Void, 0), F(CrewKind.Warder, WarFamily.Void, 0) } }
            },
            new TrialDef
            {
                Id = LongProof, Name = "The Long Proof", Task = "Five waves, each harder than the last. Your health comes back between them.", Keys = "Everything you have", Pad = "Everything you have",
                Goal = TrialGoal.Fell, Crystal = -1, Floor = 5, Stone = true, Bronze = 480f, Silver = 300f, Gold = 210f,
                Waves = new[]
                {
                    new[] { F(CrewKind.Striker, WarFamily.Ember, 0), F(CrewKind.Striker, WarFamily.Glass, 0), F(CrewKind.Caster, WarFamily.Storm, 0) },
                    new[] { F(CrewKind.Striker, WarFamily.Storm, 0), F(CrewKind.Caster, WarFamily.Void, 0), F(CrewKind.Warder, WarFamily.Glass, 0), F(CrewKind.Striker, WarFamily.Ember, 0) },
                    new[] { F(CrewKind.Striker, WarFamily.Void, 1), F(CrewKind.Caster, WarFamily.Ember, 0), F(CrewKind.Handler, WarFamily.Storm, 0) },
                    new[] { F(CrewKind.Striker, WarFamily.Glass, 0), F(CrewKind.Striker, WarFamily.Ember, 0), F(CrewKind.Caster, WarFamily.Storm, 1), F(CrewKind.Warder, WarFamily.Void, 0), F(CrewKind.Caster, WarFamily.Glass, 0) },
                    new[] { F(CrewKind.Striker, WarFamily.Ember, 2), F(CrewKind.Caster, WarFamily.Storm, 1), F(CrewKind.Striker, WarFamily.Void, 1) }
                }
            }
        };

        /// <summary>The trial with this id, or null.</summary>
        public static TrialDef Get(int id) { return id >= 0 && id < All.Length ? All[id] : null; }

        /// <summary>The trial with this name or number ("claws", "3", "Ten at Once"), or null.</summary>
        public static TrialDef Find(string what)
        {
            if (string.IsNullOrEmpty(what)) return null;
            int id;
            if (int.TryParse(what, out id)) return Get(id);
            string w = what.ToLowerInvariant();
            for (int i = 0; i < All.Length; i++) if (All[i].Name.ToLowerInvariant().Contains(w)) return All[i];
            return null;
        }

        /// <summary>How far the goal is: what he has and what he needs.</summary>
        public static void Progress(TrialDef d, RingTally t, int totalFoes, out int have, out int need)
        {
            have = 0;
            need = 1;
            if (d == null || t == null) return;
            switch (d.Goal)
            {
                case TrialGoal.Answer: have = t.Answers[(int)d.Answer]; need = d.Need; break;
                case TrialGoal.Fusions: have = t.Fusions; need = d.Need; break;
                case TrialGoal.Bond: have = (t.LinkStrikes > 0 ? 1 : 0) + (t.BondForms > 0 ? 1 : 0); need = 2; break;
                default: have = t.Fallen; need = Math.Max(1, totalFoes); break;
            }
            if (have > need) have = need;
        }

        /// <summary>True when the trial is won.</summary>
        public static bool Won(TrialDef d, RingTally t, int totalFoes)
        {
            int have, need;
            Progress(d, t, totalFoes, out have, out need);
            return d != null && t != null && have >= need;
        }

        /// <summary>True when the goal asks for more opponents after the last one fell.</summary>
        public static bool Endless(TrialDef d) { return d != null && d.Goal != TrialGoal.Fell; }

        /// <summary>All opponents of every wave (for the count of a Fell trial).</summary>
        public static int Foes(TrialDef d)
        {
            int n = 0;
            for (int i = 0; d != null && i < d.Waves.Length; i++) n += d.Waves[i].Length;
            return n;
        }

        /// <summary>The medal for a time: 3 gold, 2 silver, 1 bronze, 0 won without a medal.</summary>
        public static int Medal(TrialDef d, float seconds)
        {
            if (d == null || seconds <= 0f) return 0;
            return seconds <= d.Gold ? 3 : seconds <= d.Silver ? 2 : seconds <= d.Bronze ? 1 : 0;
        }

        /// <summary>What one medal pays (1 bronze, 2 silver, 3 gold). Each is paid once.</summary>
        public static TrialPay Pay(TrialDef d, int medal)
        {
            TrialPay p = new TrialPay { Family = d != null ? d.Crystal : -1 };
            bool all = p.Family < 0;
            p.Crystals = medal == 1 ? (all ? 1 : 2) : medal == 2 ? (all ? 2 : 4) : medal == 3 ? (all ? 3 : 6) : 0;
            p.Stone = medal == 3 && d != null && d.Stone;
            return p;
        }

        /// <summary>The medals that are new with this result: from the one after the old best up to the new one.</summary>
        public static void NewMedals(int oldBest, int now, out int from, out int to)
        {
            from = Math.Max(0, oldBest) + 1;
            to = Math.Min(3, now);
        }

        /// <summary>True when the bit of this trial is set in the save's list of wins.</summary>
        public static bool IsWon(int bits, int id) { return id >= 0 && id < Count && (bits & (1 << id)) != 0; }

        /// <summary>One line with the three times.</summary>
        public static string Times(TrialDef d)
        {
            return d == null ? "" : "Bronze " + RingRules.Clock(d.Bronze) + "   Silver " + RingRules.Clock(d.Silver) + "   Gold " + RingRules.Clock(d.Gold);
        }

        /// <summary>What the trial gives, in a few words.</summary>
        public static string Gives(TrialDef d)
        {
            if (d == null) return "";
            string fam = d.Crystal < 0 ? "crystals of all four families" : RingRules.FamilyNames[d.Crystal] + " crystals";
            string first = d.Grant >= 0 ? "The style for good, " : "";
            return first + (first.Length > 0 ? fam : char.ToUpperInvariant(fam[0]) + fam.Substring(1)) + " for each medal" + (d.Stone ? ", a facet stone for gold" : "") + ".";
        }
    }
}
