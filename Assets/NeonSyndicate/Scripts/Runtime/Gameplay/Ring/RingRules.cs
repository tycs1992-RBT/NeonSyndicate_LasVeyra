using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The kinds of opponents one can ask the Proving Ring for.</summary>
    public enum RingKind { Striker = 0, Caster = 1, Warder = 2, Handler = 3, Mixed = 4 }

    /// <summary>One opponent of a bout: what he is, and (for lessons) the one answer he keeps asking for.</summary>
    public struct RingFoe
    {
        public CrewKind Kind;
        public WarFamily Family;
        /// <summary>0 ordinary, 1 elite, 2 captain.</summary>
        public int Rank;
        /// <summary>The answer he keeps offering (None: he fights freely).</summary>
        public BattleAnswer Offer;
        /// <summary>His signs take longer.</summary>
        public bool Slow;

        public RingFoe(CrewKind kind, WarFamily family, int rank)
        {
            Kind = kind;
            Family = family;
            Rank = rank;
            Offer = BattleAnswer.None;
            Slow = false;
        }

        public RingFoe(CrewKind kind, WarFamily family, int rank, BattleAnswer offer, bool slow)
        {
            Kind = kind;
            Family = family;
            Rank = rank;
            Offer = offer;
            Slow = slow;
        }
    }

    /// <summary>What the player chose at the panel of the Proving Ring. It is remembered while the game runs and never saved.</summary>
    public sealed class RingSetup
    {
        /// <summary>RingKind number.</summary>
        public int Kind = (int)RingKind.Mixed;
        /// <summary>0 to 3 a family, 4 mixed.</summary>
        public int Family = RingRules.MixedFamily;
        public int Number = 3;
        /// <summary>0 ordinary, 1 elite, 2 captain.</summary>
        public int Rank;
        /// <summary>Signs take longer.</summary>
        public bool SlowSigns;
        /// <summary>The forms in the main and the off hand (ArmKind numbers).</summary>
        public int Main, Off = 1;
        /// <summary>The four quick powers.</summary>
        public int[] Quick = { 0, 3, 14, 15 };
        /// <summary>-1 his own pet, else a place in the list of pets the ring lends.</summary>
        public int Pet = -1;
        /// <summary>The crystal heart of a lent pet (family number).</summary>
        public int Heart;
        public bool BondFull = true;
        /// <summary>True once the player's own things were copied into it.</summary>
        public bool Seeded;

        /// <summary>Every number back into its range.</summary>
        public void Fix(int pets)
        {
            Kind = RingRules.Limit(Kind, 0, 4);
            Family = RingRules.Limit(Family, 0, 4);
            Number = RingRules.Limit(Number, 1, RingRules.MaxFoes);
            Rank = RingRules.Limit(Rank, 0, 2);
            Main = RingRules.Limit(Main, 0, 11);
            Off = RingRules.Limit(Off, 0, 11);
            if (Off == Main) Off = (Main + 1) % 12;
            if (Quick == null || Quick.Length != 4) Quick = new[] { 0, 3, 14, 15 };
            for (int i = 0; i < 4; i++) Quick[i] = RingRules.Limit(Quick[i], 0, RingRules.Powers - 1);
            Pet = RingRules.Limit(Pet, -1, Math.Max(-1, pets - 1));
            Heart = RingRules.Limit(Heart, 0, 3);
        }
    }

    /// <summary>What happened in a bout so far. The trials read it to know when they are won.</summary>
    public sealed class RingTally
    {
        public int Fallen;
        /// <summary>Answers given, by BattleAnswer number.</summary>
        public readonly int[] Answers = new int[6];
        /// <summary>One bit for each different Fusion (family of the mark times 4 plus the family that set it off).</summary>
        public int FusionBits;
        public int SetOffs, LinkStrikes, BondForms, Swaps;
        public float DamageTaken, Seconds;
        public int Caught;

        public int AnswersGiven
        {
            get
            {
                int n = 0;
                for (int i = 1; i < Answers.Length; i++) n += Answers[i];
                return n;
            }
        }

        public int Fusions
        {
            get
            {
                int n = 0;
                for (int i = 0; i < 16; i++) if ((FusionBits & (1 << i)) != 0) n++;
                return n;
            }
        }

        public void Answer(BattleAnswer a)
        {
            int i = (int)a;
            if (i > 0 && i < Answers.Length) Answers[i]++;
        }

        /// <summary>A mark was set off. Another family than the mark's makes a Fusion.</summary>
        public void SetOff(int markFamily, int byFamily)
        {
            SetOffs++;
            if (markFamily == byFamily || markFamily < 0 || markFamily > 3 || byFamily < 0 || byFamily > 3) return;
            FusionBits |= 1 << (markFamily * 4 + byFamily);
        }
    }

    /// <summary>
    /// The rules of the Proving Ring, free of the engine: who steps out in a bout, how many stand on the floor at once, when a
    /// bout ends because he walked away, how times read, what is lent, and the guided first bout.
    /// </summary>
    public static class RingRules
    {
        public const int MaxFoes = 10, MixedFamily = 4, Powers = 17, Forms = 12;
        /// <summary>At most this many opponents stand on the floor in a free bout; the others step out as these fall.</summary>
        public const int FloorMost = 4;
        /// <summary>Seconds between two opponents stepping out, seconds of the crystal light, and of the bow.</summary>
        public const float StepGap = 0.7f, StepOutSeconds = 0.6f, BowSeconds = 0.5f;
        /// <summary>Off the floor for this long, or this far from its middle, and the bout ends kindly.</summary>
        public const float AwaySeconds = 3f, AwayMetres = 20f;
        /// <summary>An opponent of a lesson keeps offering his attack until it was answered once or this time passed.</summary>
        public const float OfferSeconds = 12f;
        /// <summary>How much longer slow signs take.</summary>
        public const float SlowTell = 1.6f;
        /// <summary>In the first bout he is healed below this share of his health.</summary>
        public const float HealBelow = 0.35f;
        /// <summary>Mastery earned in the ring counts at this rate (and only for forms he owns).</summary>
        public const float MasteryShare = 0.5f;
        /// <summary>Crystals of each family for the first bout.</summary>
        public const int FirstCrystals = 3;

        public static readonly string[] KindNames = { "Strikers", "Casters", "Warders", "Handlers", "Mixed" };
        public static readonly string[] FamilyNames = { "Ember", "Storm", "Void", "Glass", "Mixed" };
        public static readonly string[] RankNames = { "Ordinary", "Elite", "Captain" };

        public static int Limit(int v, int least, int most) { return Math.Max(least, Math.Min(most, v)); }

        /// <summary>Half the mastery of the ring: the points a form keeps of what it earned in a bout.</summary>
        public static int MasteryKept(int before, int now)
        {
            return now <= before ? now : before + (int)((now - before) * MasteryShare);
        }

        /// <summary>The opponents of a free bout, in the order they step out.</summary>
        public static RingFoe[] Compose(RingSetup s, int seed)
        {
            int n = Limit(s != null ? s.Number : 3, 1, MaxFoes);
            RingFoe[] foes = new RingFoe[n];
            Random r = new Random(seed);
            for (int i = 0; i < n; i++)
            {
                CrewKind kind = KindAt(s != null ? s.Kind : 4, i, n);
                WarFamily family = s != null && s.Family >= 0 && s.Family < 4 ? (WarFamily)s.Family : (WarFamily)((i + r.Next(0, 4)) % 4);
                int rank = s != null ? Limit(s.Rank, 0, 2) : 0;
                // More than two captains at once is no fight any more: the others are elites.
                if (rank == 2 && i >= 2) rank = 1;
                foes[i] = new RingFoe(kind, family, rank, BattleAnswer.None, s != null && s.SlowSigns);
            }
            // Mixed families on a small number: never twice the same in a row.
            if (s == null || s.Family >= 4)
                for (int i = 1; i < n; i++)
                    if (foes[i].Family == foes[i - 1].Family) foes[i].Family = (WarFamily)(((int)foes[i].Family + 1) % 4);
            return foes;
        }

        /// <summary>The kind of opponent i of n. A mixed bout begins with strikers and brings a caster, a warder and a handler in turn.</summary>
        public static CrewKind KindAt(int kind, int i, int n)
        {
            if (kind >= 0 && kind < 4) return (CrewKind)kind;
            switch (i % 5)
            {
                case 1: return CrewKind.Caster;
                case 2: return n >= 3 ? CrewKind.Warder : CrewKind.Striker;
                case 4: return CrewKind.Handler;
                default: return CrewKind.Striker;
            }
        }

        /// <summary>True when the bout has to end because he left: too long off the floor, or too far away.</summary>
        public static bool Left(float secondsOff, float metresFromMiddle)
        {
            return secondsOff >= AwaySeconds || metresFromMiddle >= AwayMetres;
        }

        /// <summary>True while he stands on the floor (a little over the rim still counts).</summary>
        public static bool OnFloor(float metresFromMiddle, float radius) { return metresFromMiddle <= radius + 1.5f; }

        /// <summary>A time as 0:42.3.</summary>
        public static string Clock(float seconds)
        {
            if (seconds <= 0f) return "none yet";
            int tenths = (int)Math.Round(seconds * 10f);
            int m = tenths / 600, s = tenths / 10 % 60, t = tenths % 10;
            return m + ":" + (s < 10 ? "0" : "") + s + "." + t;
        }

        /// <summary>True when this time beats the best so far (0 means there is none yet).</summary>
        public static bool Better(float seconds, float best) { return seconds > 0f && (best <= 0f || seconds < best); }

        /// <summary>The small line at the top during a bout.</summary>
        public static string TopLine(int fallen, int total, float seconds, int answers)
        {
            return fallen + " of " + total + "    " + Clock(Math.Max(0.05f, seconds)) + "    answers " + answers;
        }

        /// <summary>A stable key for the best time of a free bout with these opponents.</summary>
        public static string Key(RingSetup s)
        {
            return s == null ? "" : s.Kind + "." + s.Family + "." + s.Number + "." + s.Rank + (s.SlowSigns ? ".s" : "");
        }

        /// <summary>Plain words for the chosen opponents.</summary>
        public static string Describe(RingSetup s)
        {
            if (s == null) return "";
            string kind = s.Number == 1 ? KindNames[Limit(s.Kind, 0, 4)].TrimEnd('s') : KindNames[Limit(s.Kind, 0, 4)];
            if (s.Kind == (int)RingKind.Mixed) kind = s.Number == 1 ? "Striker" : "Mixed";
            return s.Number + " x " + RankNames[Limit(s.Rank, 0, 2)] + " " + FamilyNames[Limit(s.Family, 0, 4)] + " " + kind;
        }

        // ================================================================== the first bout

        /// <summary>One step of the guided first bout.</summary>
        public sealed class Lesson
        {
            public string Title, Hint, Keys, Pad;
            public RingFoe[] Foes;
            /// <summary>The answer that ends the waiting (None: the step only wants the opponents beaten).</summary>
            public BattleAnswer Wants;
            /// <summary>The Bond bar is filled before this step.</summary>
            public bool FillBond;
            /// <summary>A swap of hands also counts as done.</summary>
            public bool WantsSwap;
        }

        /// <summary>The first bout: four short steps, about 70 to 90 seconds.</summary>
        public static readonly Lesson[] FirstBout =
        {
            new Lesson
            {
                Title = "PARRY", Hint = "Raise your guard just as the blow lands.", Keys = "Right mouse", Pad = "LT", Wants = BattleAnswer.Parry,
                Foes = new[] { new RingFoe(CrewKind.Striker, WarFamily.Ember, 0, BattleAnswer.Parry, true) }
            },
            new Lesson
            {
                Title = "CATCH", Hint = "Raise your guard as the bolt arrives. Then your heavy hit is free.", Keys = "Right mouse, then hold left mouse", Pad = "LT, then hold RT", Wants = BattleAnswer.Catch,
                Foes = new[] { new RingFoe(CrewKind.Caster, WarFamily.Storm, 0, BattleAnswer.Catch, true) }
            },
            new Lesson
            {
                Title = "SWAP HANDS", Hint = "Hit one until three crystals stand over him. Then swap hands and hit again: the mark goes off.", Keys = "R", Pad = "X", Wants = BattleAnswer.None, WantsSwap = true,
                Foes = new[]
                {
                    new RingFoe(CrewKind.Striker, WarFamily.Glass, 0), new RingFoe(CrewKind.Warder, WarFamily.Ember, 0), new RingFoe(CrewKind.Caster, WarFamily.Storm, 0)
                }
            },
            new Lesson
            {
                Title = "CLASH", Hint = "When he draws his great blow, hold your heavy attack into it and then press attack fast. Your Bond bar is full: hold the pet button for the Bond Form.",
                Keys = "Hold left mouse. Pet: hold C", Pad = "Hold RT. Pet: hold Y", Wants = BattleAnswer.Clash, FillBond = true,
                Foes = new[] { new RingFoe(CrewKind.Striker, WarFamily.Void, 2, BattleAnswer.Clash, true) }
            }
        };

        /// <summary>True when the wish of a lesson is met: the answer was given once, or (for the swap lesson) the hands were swapped.</summary>
        public static bool LessonMet(Lesson l, RingTally before, RingTally now)
        {
            if (l == null || now == null) return true;
            if (l.WantsSwap) return now.Swaps > (before != null ? before.Swaps : 0) || now.SetOffs > (before != null ? before.SetOffs : 0);
            if (l.Wants == BattleAnswer.None) return true;
            int i = (int)l.Wants;
            return now.Answers[i] > (before != null ? before.Answers[i] : 0);
        }

        /// <summary>The lines the keeper may say. Short, warm and plain.</summary>
        public const string KeeperName = "Ser Brannoch";
        public const string KeeperTitle = "Keeper of the Proving Ring";
        public const string KeeperFirst = "So you are the one with the two gauntlets. Step on the floor. Nothing here can harm you, and the crystal forgets every mistake.";
        public const string KeeperCall = "Malik. The Proving Ring beside your gate is awake. Come and try your hands on the echoes.";
        public const string KeeperAgain = "The floor is yours. Choose who steps out.";

        /// <summary>The keeper's word after a bout.</summary>
        public static string KeeperSays(bool won, bool left, float seconds, bool best)
        {
            if (left) return "Go where you must. The floor waits.";
            if (!won) return "The ring caught you. Breathe. Again?";
            return best ? "A new best. The glass in my arm sang with it." : "Clean work. Again, or someone harder?";
        }
    }
}
