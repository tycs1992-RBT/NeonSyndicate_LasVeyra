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
        /// <summary>In the first bout an echo rises this many metres from him: near enough to see its hands.</summary>
        public const float LessonReach = 6f;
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
            /// <summary>The answer that ends the waiting (None: the step wants something else, see the flags).</summary>
            public BattleAnswer Wants;
            /// <summary>The Bond bar is filled before this step.</summary>
            public bool FillBond;
            /// <summary>The step wants a mark set off with the other hand (swap, then hit).</summary>
            public bool WantsSwap;
            /// <summary>The step wants the pet's tag move, and that move breaks the echo.</summary>
            public bool WantsPartner;
            /// <summary>What the keeper says as the step begins, and his short praise when it is done.</summary>
            public string Says = "", Praise = "";
            /// <summary>What to do once the step is done (the hint, and its buttons), or empty.</summary>
            public string Then = "", ThenKeys = "", ThenPad = "";
            /// <summary>The hint once the hands were swapped but the mark has not gone off yet (swap step only).</summary>
            public string Half = "";
            /// <summary>After this many seconds of fighting without the answer the step is passed over kindly (12 to 15).</summary>
            public float PassSeconds = 12f;
            /// <summary>While the step waits, its echoes cannot go below this share of their health.</summary>
            public float Floor = LessonFloor;
            /// <summary>The seconds of the first minute this step is planned for (table E of the design).</summary>
            public float From, To;
        }

        /// <summary>While a lesson waits, its echo keeps at least this share of its health: no lesson is skipped by a fast hand.</summary>
        public const float LessonFloor = 0.3f;
        /// <summary>The captain keeps more until the Clash was tried, so the Clash decides the fight.</summary>
        public const float CaptainFloor = 0.45f;
        /// <summary>
        /// The captain's share of a real captain's health in the first bout, and the share the bout code gives him when he
        /// steps out (RingSystem.Bout.cs, Spawn). With 0.3 a good player broke him in 5 seconds; he must last 20 to 30.
        /// </summary>
        public const float CaptainShare = 0.75f, CaptainShareWas = 0.3f;
        /// <summary>Seconds between the last echo of a step and the first of the next (the keeper speaks in it).</summary>
        public const float LessonGap = 1.8f;
        /// <summary>The pet's tag move breaks the echo of the PARTNER step this long after it began (the leap has landed).</summary>
        public const float PartnerBreak = 0.9f;
        /// <summary>Seconds the praise of a finished step stays on the prompt.</summary>
        public const float PraiseSeconds = 2.2f;
        /// <summary>The end card opens the panel by itself after this long, unless he moved the choice.</summary>
        public const float CardSeconds = 5f;

        /// <summary>The first bout: five short steps in this order, 70 to 95 seconds for a good player.</summary>
        public static readonly Lesson[] FirstBout =
        {
            new Lesson
            {
                Title = "PARRY", Hint = "Raise your guard just as the blow lands.", Keys = "Right mouse", Pad = "LT", Wants = BattleAnswer.Parry,
                Says = "Watch the ring over his head. When it closes, raise your guard.", Praise = "Good. Now hit him.",
                Then = "Now hit him.", ThenKeys = "Left mouse", ThenPad = "RT", PassSeconds = 12f, From = 13f, To = 25f,
                Foes = new[] { new RingFoe(CrewKind.Striker, WarFamily.Ember, 0, BattleAnswer.Parry, true) }
            },
            new Lesson
            {
                Title = "CATCH", Hint = "Raise your guard as the bolt arrives.", Keys = "Right mouse", Pad = "LT", Wants = BattleAnswer.Catch,
                Says = "Now a bolt. Do not run from it. Take it out of the air.", Praise = "You drank it. Hold your heavy hit.",
                Then = "Your hand is loaded. Hold your heavy hit.", ThenKeys = "Hold left mouse", ThenPad = "Hold RT", PassSeconds = 13f, From = 25f, To = 38f,
                Foes = new[] { new RingFoe(CrewKind.Caster, WarFamily.Storm, 0, BattleAnswer.Catch, true) }
            },
            new Lesson
            {
                Title = "CLAP", Hint = "Hit one until three crystals stand over him. Then clap your hands.", Keys = "R", Pad = "X", Wants = BattleAnswer.None, WantsSwap = true,
                Says = "Three of them. Mark with one pair. Clap, and break it with the other.", Praise = "That is a Fusion. Two crystals, one blow.",
                Half = "Now hit him: the mark goes off.", Then = "Break the others the same way.", ThenKeys = "R", ThenPad = "X", PassSeconds = 15f, From = 38f, To = 52f,
                Foes = new[]
                {
                    new RingFoe(CrewKind.Striker, WarFamily.Glass, 0), new RingFoe(CrewKind.Warder, WarFamily.Ember, 0), new RingFoe(CrewKind.Caster, WarFamily.Storm, 0)
                }
            },
            new Lesson
            {
                Title = "PARTNER", Hint = "Call your partner. It strikes with you.", Keys = "C", Pad = "Y", Wants = BattleAnswer.None, WantsPartner = true,
                Says = "One more. This one is not for your hands alone.", Praise = "And you do not fight alone.",
                PassSeconds = 12f, From = 52f, To = 60f,
                Foes = new[] { new RingFoe(CrewKind.Striker, WarFamily.Glass, 0) }
            },
            new Lesson
            {
                Title = "CLASH", Hint = "Hold your heavy hit into his great blow. Then press once each time the ring touches the knot.",
                Keys = "Hold left mouse", Pad = "Hold RT", Wants = BattleAnswer.Clash, FillBond = true,
                Says = "Now the captain. Meet his great blow with your own.", Praise = "You broke his blow. Finish it together.",
                Then = "Your Bond bar is full. Hold the partner button: the Bond Form.", ThenKeys = "Hold C", ThenPad = "Hold Y",
                PassSeconds = 15f, Floor = CaptainFloor, From = 60f, To = 85f,
                Foes = new[] { new RingFoe(CrewKind.Striker, WarFamily.Void, 2, BattleAnswer.Clash, true) }
            }
        };

        /// <summary>
        /// True when the wish of a lesson is met: the answer was given once, the mark went off (swap step), or the pet did
        /// its tag move (partner step). Beating the echo is never enough.
        /// </summary>
        public static bool LessonMet(Lesson l, RingTally before, RingTally now)
        {
            if (l == null || now == null) return true;
            if (l.WantsSwap) return now.SetOffs > (before != null ? before.SetOffs : 0);
            if (l.WantsPartner) return now.LinkStrikes > (before != null ? before.LinkStrikes : 0);
            if (l.Wants == BattleAnswer.None) return true;
            int i = (int)l.Wants;
            return now.Answers[i] > (before != null ? before.Answers[i] : 0);
        }

        /// <summary>True when the hands were swapped in the swap step but the mark has not gone off yet.</summary>
        public static bool LessonHalf(Lesson l, RingTally before, RingTally now)
        {
            if (l == null || now == null || !l.WantsSwap) return false;
            return now.Swaps > (before != null ? before.Swaps : 0) && !LessonMet(l, before, now);
        }

        /// <summary>True when a lesson that was not done is passed over: he fought its echoes long enough without the answer.</summary>
        public static bool PassedOver(Lesson l, bool met, float foughtSeconds)
        {
            return l != null && !met && foughtSeconds >= l.PassSeconds;
        }

        /// <summary>The share of health an echo of this lesson keeps: its floor while the lesson waits, nothing once it was done or passed over.</summary>
        public static float HealthFloor(Lesson l, bool met, float foughtSeconds)
        {
            if (l == null || met || PassedOver(l, false, foughtSeconds)) return 0f;
            return l.Floor;
        }

        /// <summary>True when an echo of this lesson may fall now.</summary>
        public static bool MayFall(Lesson l, bool met, float foughtSeconds) { return HealthFloor(l, met, foughtSeconds) <= 0f; }

        /// <summary>The health an echo has after the floor of its lesson was applied.</summary>
        public static float HeldHealth(float health, float most, Lesson l, bool met, float foughtSeconds)
        {
            float floor = most * HealthFloor(l, met, foughtSeconds);
            return health < floor ? floor : health;
        }

        // ------------------------------------------------------------------ the time table of the first minute

        /// <summary>The rows of the first minute, in order.</summary>
        public enum MinuteStep { Arrive = 0, Keeper = 1, Gate = 2, Parry = 3, Catch = 4, Swap = 5, Partner = 6, Clash = 7, Card = 8 }

        /// <summary>The second each row is planned to begin at (a good player; a slow one is passed on kindly, never hurried).</summary>
        public static readonly float[] MinuteFrom = { 0f, 4f, 10f, 13f, 25f, 38f, 52f, 60f, 85f };

        public static readonly string[] MinuteNames = { "Arrival", "The keeper speaks", "The gate opens", "Parry", "Catch", "Swap hands", "Partner", "Clash", "The card" };

        /// <summary>The row the plan is in at this second.</summary>
        public static MinuteStep StepAt(float seconds)
        {
            int row = 0;
            for (int i = 1; i < MinuteFrom.Length; i++) if (seconds >= MinuteFrom[i]) row = i;
            return (MinuteStep)row;
        }

        /// <summary>The latest second the bout can still be in a lesson when every one is passed over and each echo then takes this long to beat.</summary>
        public static float LongestMinute(float beatSeconds)
        {
            float t = GateSecond(false);
            for (int i = 0; i < FirstBout.Length; i++) t += StepOutSeconds + BowSeconds + FirstBout[i].PassSeconds + beatSeconds * FirstBout[i].Foes.Length + LessonGap;
            return t;
        }

        /// <summary>Seconds of the arrival (the camera goes once around him). With calmer effects there is no circle and it is short.</summary>
        public static float ArriveSeconds(bool calm) { return calm ? 1.5f : MinuteFrom[1]; }

        /// <summary>The second the first gate opens: after the arrival and the keeper's two lines.</summary>
        public static float GateSecond(bool calm) { return ArriveSeconds(calm) + (MinuteFrom[2] - MinuteFrom[1]); }

        /// <summary>The second the keeper's line i (0 or 1) of the arrival is said.</summary>
        public static float ArriveLineAt(int i, bool calm) { return ArriveSeconds(calm) + (i <= 0 ? 0f : 3f); }

        /// <summary>
        /// The turn of the camera around him during the arrival, in degrees from where it began: slow out, slow in, and
        /// exactly once around when the arrival ends.
        /// </summary>
        public static float ArriveAngle(float seconds, float arriveSeconds)
        {
            float t = arriveSeconds <= 0f ? 1f : Math.Max(0f, Math.Min(1f, seconds / arriveSeconds));
            return 360f * (t * t * (3f - 2f * t));
        }

        /// <summary>The marks of the end card: 0 not reached, 1 done, 2 passed over.</summary>
        public static int Ticks(int[] marks)
        {
            int n = 0;
            for (int i = 0; marks != null && i < marks.Length; i++) if (marks[i] == 1) n++;
            return n;
        }

        /// <summary>The line under the ticks of the end card.</summary>
        public static string TickLine(int ticks, int of)
        {
            if (ticks >= of) return "Every lesson done.";
            if (ticks <= 0) return "The lessons wait for you in the trials.";
            return ticks + " of " + of + " done. The others wait in the trials.";
        }

        /// <summary>
        /// How much of their light the landmark crystal and the glass gate keep, by the night (0 day, 1 night): all of it by
        /// day, half at night, because the eye and the bloom make pale crystal burn out to white in the dark.
        /// </summary>
        public static float PaleLight(float night)
        {
            float n = Math.Max(0f, Math.Min(1f, night));
            return 1f - 0.5f * n;
        }

        /// <summary>
        /// The light held inside the amber landmark by the night (0 day, 1 night). By day the amber itself is seen and only its
        /// cracks burn: full of light it looked like yellow wax. At night it glows from its foot.
        /// </summary>
        public static float MarkHeart(float night)
        {
            float n = Math.Max(0f, Math.Min(1f, night));
            return 0.15f + 0.85f * n;
        }

        /// <summary>The same for the light in its cracks.</summary>
        public static float MarkHot(float night)
        {
            float n = Math.Max(0f, Math.Min(1f, night));
            return 0.45f + 0.15f * n;
        }

        /// <summary>The lines the keeper may say. Short, warm and plain.</summary>
        public const string KeeperName = "Ser Brannoch";
        public const string KeeperTitle = "Keeper of the Proving Ring";
        public const string KeeperFirst = "So you are the one with the two gauntlets. Step on the floor.";
        /// <summary>His two lines of the arrival, the kind word when a lesson is passed over, and the words of the end card.</summary>
        public const string KeeperHands = "Hands up. The ring cannot hurt you. It can only teach you.";
        public const string KeeperWatch = "Watch the ring over his head. When it closes, raise your guard.";
        public const string KeeperPass = "No matter. That one comes with time. On we go.";
        public const string KeeperBond = "There. Two hearts, one blow.";
        public const string CardTitle = "PROVEN";
        public const string CardTrials = "Twelve trials wait.";
        public static readonly string[] TickNames = { "Parry", "Catch", "Clap", "Partner", "Clash" };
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
