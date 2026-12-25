using System;

namespace NeonSyndicate
{
    /// <summary>The beats of the first duel, in the order they come.</summary>
    public enum DuelStage { Arrive = 0, Chain = 1, Guard = 2, Slip = 3, Swap = 4, Finish = 5, Over = 6 }

    /// <summary>How the first duel ended. Every one of them lets the story go on.</summary>
    public enum DuelEnd { None = 0, Won = 1, Left = 2, Spent = 3, Broken = 4 }

    /// <summary>
    /// The rules of the first duel of a new game, free of the engine: one echo of crystal steps out of the cyan light before
    /// the Third Eye wakes, bows, and lets Malik try his hands on it. Four short lessons (a chain of light hits, a guard or
    /// parry, a slip or catch, a swap of hands), then the echo may fall. Nobody can lose: he is healed when he is low, a
    /// lesson that takes too long is passed over, and walking away ends it kindly.
    /// </summary>
    public static class PrologueDuelRules
    {
        /// <summary>Seconds of crystal light before the echo stands there, and of its bow before it may strike.</summary>
        public const float StepOutSeconds = 0.6f, BowSeconds = 1.2f;
        /// <summary>The echo stands this far behind the light, seen from where he comes.</summary>
        public const float EchoMetres = 5.5f;
        /// <summary>Light hits that make the first lesson.</summary>
        public const int ChainHits = 3;
        /// <summary>Below this share of his health he is healed.</summary>
        public const float HealBelow = 0.35f;
        /// <summary>While a lesson waits the echo never sinks below this share of its health.</summary>
        public const float EchoFloor = 0.3f;
        /// <summary>How much longer the echo shows its signs.</summary>
        public const float SlowTell = 1.6f;
        /// <summary>The echo keeps this share of an ordinary striker's health.</summary>
        public const float EchoHealth = 0.9f;
        /// <summary>Farther than this from the light, or on the bike, counts as walking away.</summary>
        public const float AwayMetres = 24f;
        /// <summary>Walking away for this long ends the duel.</summary>
        public const float AwaySeconds = 4f;
        /// <summary>After this many seconds of fighting the lessons are over and the echo may fall.</summary>
        public const float LessonsUntil = 60f;
        /// <summary>After this many seconds of fighting the echo bows out by itself.</summary>
        public const float SpentAfter = 105f;

        /// <summary>True for the four beats that teach something.</summary>
        public static bool Lesson(DuelStage s) { return s >= DuelStage.Chain && s <= DuelStage.Swap; }

        /// <summary>How often the thing of a lesson has to be done.</summary>
        public static int Need(DuelStage s) { return s == DuelStage.Chain ? ChainHits : Lesson(s) ? 1 : 0; }

        /// <summary>Seconds a lesson waits before it is passed over. A beginner is never held up.</summary>
        public static float Seconds(DuelStage s)
        {
            switch (s)
            {
                case DuelStage.Chain: return 10f;
                case DuelStage.Guard: return 12f;
                case DuelStage.Slip: return 12f;
                case DuelStage.Swap: return 8f;
                default: return 0f;
            }
        }

        /// <summary>The beat after this one. The swap is left out while he has only one form to wear.</summary>
        public static DuelStage Next(DuelStage s, bool canSwap)
        {
            if (s >= DuelStage.Finish) return DuelStage.Over;
            DuelStage n = (DuelStage)((int)s + 1);
            if (n == DuelStage.Swap && !canSwap) n = DuelStage.Finish;
            return n;
        }

        /// <summary>True when a lesson is over: it was done often enough, or it waited long enough.</summary>
        public static bool Done(DuelStage s, int count, float seconds)
        {
            return Lesson(s) && (count >= Need(s) || seconds >= Seconds(s));
        }

        /// <summary>True when it was done by the player and not passed over, so the card of the move may go.</summary>
        public static bool Learned(DuelStage s, int count) { return Lesson(s) && count >= Need(s); }

        /// <summary>
        /// The beat that runs after this frame. Fighting seconds past LessonsUntil pass every lesson that is left, so the
        /// whole duel stays about a minute for a beginner.
        /// </summary>
        public static DuelStage Advance(DuelStage s, int count, float seconds, float fought, bool canSwap)
        {
            if (!Lesson(s)) return s;
            if (fought >= LessonsUntil) return DuelStage.Finish;
            return Done(s, count, seconds) ? Next(s, canSwap) : s;
        }

        /// <summary>Does this answer count for the lesson? Guard or parry for the second, slip or catch for the third.</summary>
        public static bool Counts(DuelStage s, BattleAnswer a)
        {
            if (s == DuelStage.Guard) return a == BattleAnswer.Guard || a == BattleAnswer.Parry;
            if (s == DuelStage.Slip) return a == BattleAnswer.Slip || a == BattleAnswer.Catch;
            return false;
        }

        /// <summary>Does this hit count for the first lesson? Light hits only.</summary>
        public static bool Counts(DuelStage s, GauntletHit h) { return s == DuelStage.Chain && h == GauntletHit.Light; }

        /// <summary>The attack the echo keeps offering during a lesson (None: it fights freely).</summary>
        public static BattleAnswer Offer(DuelStage s)
        {
            return s == DuelStage.Guard ? BattleAnswer.Parry : s == DuelStage.Slip ? BattleAnswer.Slip : BattleAnswer.None;
        }

        /// <summary>The share of its health the echo cannot sink below in this beat.</summary>
        public static float Floor(DuelStage s) { return s <= DuelStage.Swap ? EchoFloor : 0f; }

        /// <summary>
        /// Does a blow that would end the echo really end it? Only once the lessons are over. The story test driver has no
        /// hands for the lessons, so its blow always counts: it still has to strike the echo down.
        /// </summary>
        public static bool Falls(DuelStage s, bool tester) { return tester || s >= DuelStage.Finish; }

        /// <summary>True when he must be healed now.</summary>
        public static bool Heal(float health, float max) { return max > 0f && health < max * HealBelow; }

        /// <summary>True while he is walking away from the duel.</summary>
        public static bool Away(float metres, bool riding) { return riding || metres > AwayMetres; }

        /// <summary>How the duel ends now, or None while it goes on. A fallen echo wins over everything else.</summary>
        public static DuelEnd Ends(bool echoFell, bool echoGone, float awaySeconds, float fought)
        {
            if (echoFell) return DuelEnd.Won;
            if (echoGone) return DuelEnd.Broken;
            if (awaySeconds >= AwaySeconds) return DuelEnd.Left;
            if (fought >= SpentAfter) return DuelEnd.Spent;
            return DuelEnd.None;
        }

        /// <summary>The card of the move book that belongs to a lesson ("" for none).</summary>
        public static string Card(DuelStage s)
        {
            switch (s)
            {
                case DuelStage.Chain: return "first.light";
                case DuelStage.Guard: return "first.guard";
                case DuelStage.Slip: return "first.dodge";
                case DuelStage.Swap: return "battle.swap";
                default: return "";
            }
        }

        /// <summary>
        /// The one short line under the objective, with the buttons of the device in hand (attack, guard, dodge and swap are
        /// the names of those buttons, for example "Left mouse" or the sign of a controller button).
        /// </summary>
        public static string Hint(DuelStage s, string attack, string guard, string dodge, string swap)
        {
            switch (s)
            {
                case DuelStage.Arrive: return "Something stands in the light. Face it on foot.";
                case DuelStage.Chain: return "Strike the echo three times: " + attack + ".";
                case DuelStage.Guard: return "Guard: hold " + guard + " as its blow lands.";
                case DuelStage.Slip: return "Slip: tap " + dodge + " as its great blow falls.";
                case DuelStage.Swap: return "The stone lends you a second pair: the storm. Clap your hands: " + swap + ".";
                case DuelStage.Finish: return "Break the echo.";
                default: return "";
            }
        }

        /// <summary>The words on the screen when the duel is over.</summary>
        public static string Farewell(DuelEnd e)
        {
            switch (e)
            {
                case DuelEnd.Won: return "The echo breaks into light. The stone has seen your hands.";
                case DuelEnd.Left: return "The echo fades back into the light.";
                case DuelEnd.Spent: return "The echo bows and returns to the stone.";
                default: return "";
            }
        }

        /// <summary>Seconds as a short text for the log, without the culture of the machine.</summary>
        public static string Clock(float seconds)
        {
            int tenths = (int)Math.Round(Math.Max(0f, seconds) * 10f);
            return (tenths / 10) + "." + (tenths % 10) + " s";
        }
    }
}
