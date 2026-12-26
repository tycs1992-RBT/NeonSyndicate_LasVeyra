using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>What a fight of the tester is measured against.</summary>
    public enum FightClass { Ordinary = 0, Elite = 1, Captain = 2, Crowd = 3, Crew = 4 }

    /// <summary>What the test player makes of an attack he has seen: the best answer, a plain guard, or nothing at all.</summary>
    public enum FightChoice { Best, Guard, Miss }

    /// <summary>One fight of the round: who stands there and whether the pet comes along.</summary>
    public struct FightRound
    {
        public string Name;
        public FightClass Class;
        public CrewKind Kind;
        public WarFamily Family;
        public int Enemies;
        public bool Pet;
        /// <summary>A captain leads this crew.</summary>
        public bool Led;
    }

    /// <summary>The back and forth of the hands that is counted for every fight.</summary>
    public enum FightTally { ClashWon, ClashLost, Caught, ThrownHits, Links, PetLinks, Blocked, Dodged, Broken, Landed, BrokenOff, Count }

    /// <summary>What was measured in one fight.</summary>
    public sealed class FightResult
    {
        public FightRound Round;
        /// <summary>Every enemy fell.</summary>
        public bool Won;
        /// <summary>"won", or why the fight ended without that.</summary>
        public string How = "not finished";
        /// <summary>Game seconds from the first hit on an enemy to the fall of the last one, and real seconds from the start of the fight to its end.</summary>
        public float Seconds, Real;
        /// <summary>Attacks an enemy announced, and how many of them were followed by an answer or a hit.</summary>
        public int Signs, Exchanges;
        /// <summary>How often each answer was given (by BattleAnswer).</summary>
        public readonly int[] Answers = new int[6];
        /// <summary>Damage the player took, the share of his health that was left, and how often he would have fallen.</summary>
        public float Taken, Health = 1f;
        public int Falls;
        /// <summary>What he did: gauntlet hits, button presses, swaps, off hand specials, quick powers, pet moves, clashes, giant hands.</summary>
        public int Hits, Presses, Swaps, Specials, Powers, Tags, Clashes, Giants;
        /// <summary>How often he began each of the ten hand moves (by HandMove).</summary>
        public readonly int[] Moves = new int[HandMoveRules.Moves];
        /// <summary>What the game counted in this fight, by FightTally: the back and forth of the hands.</summary>
        public readonly int[] Tally = new int[(int)FightTally.Count];
        /// <summary>The time of every frame in milliseconds.</summary>
        public readonly List<float> Frames = new List<float>(4096);
        /// <summary>Errors in the log while it ran.</summary>
        public int Errors;

        /// <summary>Frames per second on average.</summary>
        public float Fps { get { return FightWalkRules.PerSecond(PerfStats.Average(Frames)); } }
        /// <summary>So many percent of the frames were at least this fast (frames per second).</summary>
        public float FpsAt(float percent) { return FightWalkRules.PerSecond(PerfStats.Percentile(Frames, percent)); }
    }

    /// <summary>
    /// Counts exchanges: an enemy shows a sign, and then the player answers it or is hit by it. One sign is one exchange at
    /// most; a sign after which nothing happens is none.
    /// </summary>
    public sealed class ExchangeCount
    {
        /// <summary>A blow may land this much later than its sign said: a bolt has to fly, a beam goes on for a while (seconds).</summary>
        public const float Grace = 1.4f;

        private readonly Dictionary<int, float> _open = new Dictionary<int, float>();

        public int Signs { get; private set; }
        public int Exchanges { get; private set; }

        /// <summary>This enemy (any number that is his) shows a sign; it lands in so many seconds.</summary>
        public void Sign(int who, float now, float lands)
        {
            Signs++;
            _open[who] = now + Math.Max(0f, lands) + Grace;
        }

        /// <summary>
        /// The player answered this enemy or was hurt by him. True when that makes an exchange. With an unknown enemy (minus 1)
        /// it belongs to the sign that runs out first.
        /// </summary>
        public bool Close(int who, float now)
        {
            if (who < 0)
            {
                float first = float.MaxValue;
                foreach (KeyValuePair<int, float> s in _open)
                {
                    if (s.Value < now || s.Value >= first) continue;
                    first = s.Value;
                    who = s.Key;
                }
                if (who < 0) return false;
            }
            float until;
            if (!_open.TryGetValue(who, out until)) return false;
            _open.Remove(who);
            if (now > until) return false;
            Exchanges++;
            return true;
        }
    }

    /// <summary>The fingers of a person: he sees something a moment after it happened, and he presses three or four buttons a second, not thirty.</summary>
    public sealed class FightPace
    {
        /// <summary>Seconds between something he sees and the first press because of it.</summary>
        public const float Reaction = 0.25f;
        /// <summary>Presses in a second.</summary>
        public const float PressesPerSecond = 3.5f;

        private float _next = -99f;

        public int Presses { get; private set; }

        /// <summary>The next press never comes sooner than this after the last one (seconds, by a roll of 0 to 1).</summary>
        public static float Gap(float roll) { return (0.8f + 0.4f * Math.Max(0f, Math.Min(1f, roll))) / PressesPerSecond; }

        public bool May(float now) { return now >= _next; }

        public void Press(float now, float roll)
        {
            Presses++;
            _next = now + Gap(roll);
        }

        /// <summary>A press that may not wait (an answer): it counts, and the next one waits for it.</summary>
        public void PressNow(float now, float roll) { Press(Math.Max(now, _next - Gap(0f)), roll); }
    }

    /// <summary>
    /// The numbers behind the fight tester (FightWalk): the round of fights, what each is measured against, how well the test
    /// player answers, and the text of the report. Engine-free, tested by FightWalkTests.
    /// </summary>
    public static class FightWalkRules
    {
        /// <summary>No fight goes on longer than this (real seconds): then it counts as not finished.</summary>
        public const float LongestFight = 120f;
        /// <summary>How well the test player answers when nobody says otherwise.</summary>
        public const float DefaultSkill = 0.6f;
        /// <summary>So many enemies in the crowd, and the frames per second it has to keep.</summary>
        public const int CrowdSize = 10;
        /// <summary>A mixed crew: every kind once and one more.</summary>
        public const int CrewSize = 5;
        public const float CrowdFps = 60f;

        // ------------------------------------------------------------------ the round

        /// <summary>
        /// Every fight in order: the four kinds in the four families one by one, an elite and a captain of each family, one
        /// fight without the pet and the crowd.
        /// </summary>
        public static List<FightRound> Rounds()
        {
            List<FightRound> l = new List<FightRound>(32);
            for (int k = 0; k < 4; k++)
                for (int f = 0; f < 4; f++)
                    l.Add(new FightRound { Name = Word(((CrewKind)k).ToString()) + "_" + Word(((WarFamily)f).ToString()), Class = FightClass.Ordinary, Kind = (CrewKind)k, Family = (WarFamily)f, Enemies = 1, Pet = true });
            // The four elites are the four kinds. A captain has the attacks of all four kinds in one person.
            for (int f = 0; f < 4; f++)
                l.Add(new FightRound { Name = "elite_" + Word(((WarFamily)f).ToString()), Class = FightClass.Elite, Kind = (CrewKind)f, Family = (WarFamily)f, Enemies = 1, Pet = true });
            for (int f = 0; f < 4; f++)
                l.Add(new FightRound { Name = "captain_" + Word(((WarFamily)f).ToString()), Class = FightClass.Captain, Kind = CrewKind.Striker, Family = (WarFamily)f, Enemies = 1, Pet = true });
            l.Add(new FightRound { Name = "nopet", Class = FightClass.Ordinary, Kind = CrewKind.Striker, Family = WarFamily.Ember, Enemies = 1, Pet = false });
            l.Add(new FightRound { Name = "five", Class = FightClass.Crew, Kind = CrewKind.Striker, Family = WarFamily.Ember, Enemies = CrewSize, Pet = true });
            l.Add(new FightRound { Name = "band", Class = FightClass.Crew, Kind = CrewKind.Striker, Family = WarFamily.Ember, Enemies = CrewSize, Pet = true, Led = true });
            l.Add(new FightRound { Name = "ten", Class = FightClass.Crowd, Kind = CrewKind.Striker, Family = WarFamily.Ember, Enemies = CrowdSize, Pet = true });
            return l;
        }

        private static string Word(string s) { return s.ToLowerInvariant(); }

        /// <summary>Who number i of a crowd is: every kind and every family is there.</summary>
        public static CrewKind CrowdKind(int i) { return (CrewKind)(i & 3); }
        public static WarFamily CrowdFamily(int i) { return (WarFamily)((i + (i >> 2)) & 3); }

        /// <summary>
        /// The fights somebody asked for, in the order of the round: full names ("striker_ember"), or a part of the name that
        /// stands for all fights that have it ("captain", "storm"). Nothing or "all" is the whole round.
        /// </summary>
        public static List<FightRound> Choose(string only)
        {
            List<FightRound> all = Rounds();
            if (string.IsNullOrEmpty(only) || only.Trim().Length == 0 || Word(only.Trim()) == "all") return all;
            bool[] want = new bool[all.Count];
            foreach (string piece in only.Split(',', ';', ' '))
            {
                string part = Word(piece.Trim());
                if (part.Length == 0) continue;
                int exact = all.FindIndex(r => r.Name == part);
                if (exact >= 0) want[exact] = true;
                else for (int i = 0; i < all.Count; i++) if (all[i].Name.Contains(part)) want[i] = true;
            }
            List<FightRound> l = new List<FightRound>();
            for (int i = 0; i < want.Length; i++) if (want[i]) l.Add(all[i]);
            return l;
        }

        /// <summary>
        /// Reads the command line of the built game: "-fightWalk folder [-fightOnly names] [-fightSkill 0.6]". False when the
        /// tester was not asked for. The folder may be missing (null then).
        /// </summary>
        public static bool ReadArgs(string[] args, out string folder, out string only, out float skill)
        {
            folder = null;
            only = "";
            skill = DefaultSkill;
            bool on = false;
            for (int i = 0; args != null && i < args.Length; i++)
            {
                string next = i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : null;
                float v;
                if (args[i] == "-fightWalk") { on = true; folder = next; }
                else if (args[i] == "-fightOnly") only = next ?? "";
                else if (args[i] == "-fightSkill" && float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) skill = Clamp(v);
            }
            return on;
        }

        // ------------------------------------------------------------------ the test player

        /// <summary>
        /// What he makes of an attack: the best answer as often as his skill says (0 to 1). Of the others he blocks half and
        /// does not see the rest coming.
        /// </summary>
        public static FightChoice Choice(float skill, float roll)
        {
            float s = Clamp(skill);
            if (roll < s) return FightChoice.Best;
            return roll < s + (1f - s) * 0.5f ? FightChoice.Guard : FightChoice.Miss;
        }

        /// <summary>Seconds before the blow at which the button for this answer is pressed. The dodge starts when the button is let go, a charge takes a while.</summary>
        public static float Lead(BattleAnswer a) { return a == BattleAnswer.Clash ? 1.15f : a == BattleAnswer.Slip ? 0.19f : 0.11f; }

        /// <summary>How much too early (plus) or too late (minus) he presses, in seconds: nothing for a perfect player, up to 0.06 at the usual skill.</summary>
        public static float Shaky(float skill, float roll) { return (Clamp(roll) * 2f - 1f) * (1f - Clamp(skill)) * 0.15f; }

        /// <summary>How many seconds before (plus) or after (minus) the moment of a beat he presses: nothing for a perfect player, up to 0.18 at the usual skill.</summary>
        public static float BeatOff(float skill, float roll) { return (Clamp(roll) * 2f - 1f) * (1f - Clamp(skill)) * 0.45f; }

        private static float Clamp(float v) { return Math.Max(0f, Math.Min(1f, v)); }

        // ------------------------------------------------------------------ the targets

        /// <summary>The shortest and the longest time a fight should take (seconds). A crowd has no time, it has to run smoothly.</summary>
        public static void Target(FightClass c, out float low, out float high)
        {
            low = c == FightClass.Ordinary ? 4f : c == FightClass.Elite ? 15f : c == FightClass.Crew ? 25f : c == FightClass.Captain ? 45f : 0f;
            high = c == FightClass.Ordinary ? 8f : c == FightClass.Elite ? 25f : c == FightClass.Captain ? 75f : c == FightClass.Crew ? 100f : LongestFight;
        }

        public static string TargetText(FightClass c)
        {
            float low, high;
            Target(c, out low, out high);
            if (c == FightClass.Crowd) return "60 frames per second";
            return N(low, 0) + " to " + N(high, 0) + " s" + (c == FightClass.Ordinary ? ", 1 exchange" : "");
        }

        /// <summary>What is wrong with a fight, or "ok".</summary>
        public static string Verdict(FightResult r)
        {
            if (!r.Won) return r.How;
            float low, high;
            Target(r.Round.Class, out low, out high);
            if (r.Round.Class == FightClass.Crowd)
            {
                if (r.Fps < CrowdFps) return "too few frames";
                return r.FpsAt(95f) < CrowdFps ? "60 on average only" : "ok";
            }
            string s = r.Seconds < low ? "too quick" : r.Seconds > high ? "too long" : "";
            if (r.Round.Class == FightClass.Ordinary && r.Exchanges < 1) s += (s.Length > 0 ? ", " : "") + "no exchange";
            return s.Length > 0 ? s : "ok";
        }

        /// <summary>Frames per second from milliseconds for a frame.</summary>
        public static float PerSecond(float ms) { return ms > 0.0001f ? 1000f / ms : 0f; }

        // ------------------------------------------------------------------ the report

        private static string N(float v, int digits) { return v.ToString("F" + digits, CultureInfo.InvariantCulture); }

        public const string CsvHead = "name,class,kind,family,enemies,pet,how,seconds,real_seconds,signs,exchanges,guard,parry,catch,slip,clash,damage_taken,health_end_percent,falls,"
            + "hits,presses_a_second,swaps,specials,powers,pet_moves,clashes,giant_hands,different_moves,clash_won,clash_lost,caught,thrown_hits,links,pet_links,blocked,dodged,broken,landed,broken_off,frames,fps_avg,fps_p95,fps_p99,ms_avg,ms_p95,ms_p99,errors,verdict";

        public static string CsvRow(FightResult r)
        {
            FightRound f = r.Round;
            bool many = f.Enemies > 1;
            StringBuilder b = new StringBuilder(256);
            Put(b, f.Name);
            Put(b, Word(f.Class.ToString()));
            Put(b, many ? "mixed" : Word(f.Kind.ToString()));
            Put(b, many ? "mixed" : Word(f.Family.ToString()));
            Put(b, f.Enemies.ToString(CultureInfo.InvariantCulture));
            Put(b, f.Pet ? "yes" : "no");
            Put(b, r.How);
            Put(b, N(r.Seconds, 1));
            Put(b, N(r.Real, 1));
            Put(b, N(r.Signs, 0));
            Put(b, N(r.Exchanges, 0));
            for (int i = 1; i < r.Answers.Length; i++) Put(b, N(r.Answers[i], 0));
            Put(b, N(r.Taken, 0));
            Put(b, N(r.Health * 100f, 0));
            Put(b, N(r.Falls, 0));
            Put(b, N(r.Hits, 0));
            Put(b, N(r.Real > 0.1f ? r.Presses / r.Real : 0f, 1));
            Put(b, N(r.Swaps, 0));
            Put(b, N(r.Specials, 0));
            Put(b, N(r.Powers, 0));
            Put(b, N(r.Tags, 0));
            Put(b, N(r.Clashes, 0));
            Put(b, N(r.Giants, 0));
            Put(b, N(Different(r.Moves), 0));
            for (int i = 0; i < r.Tally.Length; i++) Put(b, N(r.Tally[i], 0));
            Put(b, N(r.Frames.Count, 0));
            Put(b, N(r.Fps, 0));
            Put(b, N(r.FpsAt(95f), 0));
            Put(b, N(r.FpsAt(99f), 0));
            Put(b, N(PerfStats.Average(r.Frames), 2));
            Put(b, N(PerfStats.Percentile(r.Frames, 95f), 2));
            Put(b, N(PerfStats.Percentile(r.Frames, 99f), 2));
            Put(b, N(r.Errors, 0));
            Put(b, Verdict(r).Replace(',', ';'));
            return b.ToString();
        }

        private static void Put(StringBuilder b, string s)
        {
            if (b.Length > 0) b.Append(',');
            b.Append(s.Replace(',', ';'));
        }

        /// <summary>How many of the ten hand moves he used.</summary>
        public static int Different(int[] moves)
        {
            int n = 0;
            for (int i = 0; moves != null && i < moves.Length; i++) if (moves[i] > 0) n++;
            return n;
        }

        /// <summary>One fight in one line of plain words.</summary>
        public static string Line(FightResult r)
        {
            StringBuilder b = new StringBuilder(256);
            b.Append(r.Round.Name).Append(": ").Append(r.Won ? N(r.Seconds, 1) + " s" : r.How + " after " + N(r.Real, 0) + " s");
            b.Append(", ").Append(r.Exchanges).Append(" exchanges of ").Append(r.Signs).Append(" signs");
            b.Append(", answers ").Append(AnswersText(r.Answers));
            b.Append(", ").Append(Different(r.Moves)).Append(" kinds of moves");
            if (r.Clashes > 0) b.Append(", clashes ").Append(r.Clashes);
            for (int i = 0; i < r.Tally.Length; i++) if (r.Tally[i] > 0) b.Append(", ").Append(TallyWords[i]).Append(' ').Append(r.Tally[i]);
            b.Append(", took ").Append(N(r.Taken, 0)).Append(", health ").Append(N(r.Health * 100f, 0)).Append(" percent");
            if (r.Falls > 0) b.Append(", FELL ").Append(r.Falls).Append(r.Falls == 1 ? " time" : " times");
            b.Append(", fps ").Append(N(r.Fps, 0)).Append(" / ").Append(N(r.FpsAt(95f), 0)).Append(" / ").Append(N(r.FpsAt(99f), 0));
            if (r.Errors > 0) b.Append(", ERRORS ").Append(r.Errors);
            return b.Append(" -> ").Append(Verdict(r)).ToString();
        }

        private static readonly string[] TallyWords = { "clashes won", "clashes lost", "bolts caught", "thrown back on somebody", "links", "links with the pet", "moves blocked", "moves dodged", "broken open", "of their attacks came to an end", "broken off by him" };

        private static string AnswersText(int[] answers)
        {
            StringBuilder b = new StringBuilder();
            for (int i = 1; i < answers.Length; i++)
                if (answers[i] > 0) b.Append(b.Length > 0 ? " " : "").Append(Word(((BattleAnswer)i).ToString())).Append(' ').Append(answers[i]);
            return b.Length > 0 ? b.ToString() : "none";
        }

        /// <summary>The table against the targets: one line for each class of enemy that was fought, the answers of all fights, and the fight without the pet beside the same one with it.</summary>
        public static string Table(IList<FightResult> all)
        {
            StringBuilder b = new StringBuilder(1024);
            b.Append(Row("enemy", "target", "fights", "in target", "middle", "shortest", "longest", "exchanges", "fell", "fps avg/p95/p99")).Append('\n');
            for (int c = 0; c < 5; c++)
            {
                List<float> times = new List<float>(), frames = new List<float>();
                int fights = 0, good = 0, falls = 0, exchanges = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    FightResult r = all[i];
                    if ((int)r.Round.Class != c) continue;
                    fights++;
                    if (Verdict(r) == "ok") good++;
                    if (r.Won) times.Add(r.Seconds);
                    falls += r.Falls;
                    exchanges += r.Exchanges;
                    frames.AddRange(r.Frames);
                }
                if (fights == 0) continue;
                bool any = times.Count > 0;
                b.Append(Row(Word(((FightClass)c).ToString()), TargetText((FightClass)c), N(fights, 0), good + " of " + fights, any ? N(PerfStats.Percentile(times, 50f), 1) + " s" : "-",
                    any ? N(PerfStats.Min(times), 1) + " s" : "-", any ? N(PerfStats.Max(times), 1) + " s" : "-", N((float)exchanges / fights, 1) + " each", N(falls, 0),
                    N(PerSecond(PerfStats.Average(frames)), 0) + " / " + N(PerSecond(PerfStats.Percentile(frames, 95f)), 0) + " / " + N(PerSecond(PerfStats.Percentile(frames, 99f)), 0))).Append('\n');
            }
            int[] sum = new int[6];
            int errors = 0;
            FightResult alone = null, together = null;
            for (int i = 0; i < all.Count; i++)
            {
                FightResult r = all[i];
                errors += r.Errors;
                for (int a = 1; a < sum.Length; a++) sum[a] += r.Answers[a];
                if (!r.Round.Pet) alone = r;
            }
            b.Append("answers in all fights: ").Append(AnswersText(sum)).Append("; errors in the log: ").Append(errors).Append('\n');
            if (alone == null) return b.ToString();
            for (int i = 0; i < all.Count; i++)
            {
                FightRound f = all[i].Round;
                if (f.Pet && f.Class == alone.Round.Class && f.Enemies == alone.Round.Enemies && f.Kind == alone.Round.Kind && f.Family == alone.Round.Family) together = all[i];
            }
            b.Append("without the pet: ").Append(alone.Won ? N(alone.Seconds, 1) + " s" : alone.How);
            if (together != null) b.Append(", the same enemy with the pet: ").Append(together.Won ? N(together.Seconds, 1) + " s" : together.How);
            return b.Append('\n').ToString();
        }

        private static readonly int[] Wide = { 10, 22, 8, 11, 9, 10, 9, 12, 6, 0 };

        private static string Row(params string[] cells)
        {
            StringBuilder b = new StringBuilder(128);
            for (int i = 0; i < cells.Length; i++) b.Append(i < Wide.Length ? cells[i].PadRight(Wide[i]) : cells[i]);
            return b.ToString().TrimEnd();
        }
    }
}
