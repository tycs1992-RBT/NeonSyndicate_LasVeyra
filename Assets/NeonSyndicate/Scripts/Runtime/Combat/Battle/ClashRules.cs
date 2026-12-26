using System;

namespace NeonSyndicate
{
    /// <summary>What one beat of a clash came to.</summary>
    public enum ClashBeat { Open, Good, Wrong, Missed }

    /// <summary>How a clash began: his fist against a crystal blow, or his Twin Beam against a caster's beam.</summary>
    public enum ClashKind { Fist, Beam }

    /// <summary>The score of one clash. A plain value, so nothing is made while it runs.</summary>
    public struct ClashScore
    {
        /// <summary>The beat that is open now (0 to 2), or 3 when all are judged.</summary>
        public int Beat;
        public int Good, Wrong, Missed;
        /// <summary>The lead he started with: above 0 his, under 0 the enemy's.</summary>
        public float Lead;
        /// <summary>Where the knot stands: minus 1 at him, plus 1 at the enemy.</summary>
        public float Knot;
    }

    /// <summary>
    /// The clash: three beats, a ring of light closes for each, and ONE press as the ring touches the knot wins the beat.
    /// Only the first press of a beat counts, so mashing loses. Engine-free; every number of the clash lives here.
    /// </summary>
    public static class ClashRules
    {
        /// <summary>Beats of one clash, the seconds from one to the next, and the longest a clash lasts.</summary>
        public const int Beats = 3;
        public const float BeatGap = 0.7f, Longest = 2.4f;
        /// <summary>The glint on an enemy's fist comes this long before his crystal blow lands.</summary>
        public const float GlintLead = 0.35f;
        /// <summary>Not more than one clash in this many seconds (bosses and captains may always).</summary>
        public const float Rest = 9f;
        /// <summary>Two beams lock when they point at each other within this angle and this far.</summary>
        public const float BeamAngle = 30f, BeamReach = 16f;
        /// <summary>What the knot moves for a good beat, a wrong press and a beat without a press.</summary>
        public const float KnotGood = 0.34f, KnotWrong = 0.22f, KnotMissed = 0.12f;
        /// <summary>A lost clash slides him this far (metres).</summary>
        public const float LostSlide = 3f;
        /// <summary>How big the ring is when a beat opens and when it touches the knot (metres across the screen).</summary>
        public const float RingFar = 0.275f, RingNear = 0.12f;

        private static bool Story(DifficultyLevel d) { return d == DifficultyLevel.Story; }
        private static bool Middle(DifficultyLevel d) { return d == DifficultyLevel.Balanced; }

        /// <summary>A press counts this long before and after the ring touches the knot.</summary>
        public static float Window(DifficultyLevel d) { return Story(d) ? 0.17f : Middle(d) ? 0.13f : 0.09f; }

        /// <summary>His blow meets an enemy's crystal blow when it strikes this near to the glint (seconds).</summary>
        public static float FistWindow(DifficultyLevel d) { return Story(d) ? 0.30f : Middle(d) ? 0.22f : 0.15f; }

        /// <summary>How often a caster answers a Twin Beam that points at him with his own beam.</summary>
        public static float BeamAnswer(DifficultyLevel d) { return Story(d) ? 0.85f : Middle(d) ? 0.65f : 0.5f; }

        /// <summary>What a lost clash costs him. Little on Story.</summary>
        public static float LostDamage(DifficultyLevel d) { return Story(d) ? 8f : Middle(d) ? 12f : 15f; }

        /// <summary>When beat number i (0 to 2) is due, in seconds from the start of the clash.</summary>
        public static float BeatAt(int i) { return BeatGap * (i + 1); }

        /// <summary>
        /// True when his blow, striking now, meets an enemy blow that lands in this many seconds: from the window before
        /// the glint to the window after it, and never after the blow has landed.
        /// </summary>
        public static bool FistMeets(float untilLands, DifficultyLevel d)
        {
            float sinceGlint = GlintLead - untilLands;
            return untilLands > 0.02f && Math.Abs(sinceGlint) <= FistWindow(d);
        }

        /// <summary>
        /// Seconds until the middle of the time in which his blow would meet an enemy blow that lands in untilLands seconds.
        /// Minus when the middle is past but the window still open; 99 when the window is over.
        /// </summary>
        public static float FistMiddle(float untilLands, DifficultyLevel d)
        {
            float w = FistWindow(d);
            float opens = untilLands - (GlintLead + w), closes = untilLands - Math.Max(GlintLead - w, 0.02f);
            return closes < 0f ? 99f : (opens + closes) * 0.5f;
        }

        /// <summary>Presses in the first moment of a clash do not count: a hand that was still punching is not mashing.</summary>
        public const float Grace = 0.25f;

        /// <summary>True when a new clash may begin: the last one is long enough ago, or the enemy is a boss or captain.</summary>
        public static bool Rested(float sinceLast, bool always) { return always || sinceLast >= Rest; }

        /// <summary>True when two beams point at each other: each within the angle of the line between the two, and near enough.</summary>
        public static bool BeamsMeet(float hisAngle, float theirAngle, float metres)
        {
            return hisAngle <= BeamAngle && theirAngle <= BeamAngle && metres <= BeamReach && metres > 1.5f;
        }

        /// <summary>The lead at the start: the family that beats the other has a small one, and a charged fist too.</summary>
        public static float Lead(WarFamily mine, WarFamily theirs, float charge)
        {
            int e = GauntletRules.Edge(mine, theirs);
            float edge = e > 0 ? 0.2f : e < 0 ? -0.2f : 0f;
            return edge + 0.2f * Math.Max(0f, Math.Min(1f, charge));
        }

        /// <summary>The same under its old name (the push of the old clash started with it).</summary>
        public static float Start(WarFamily mine, WarFamily theirs, float charge) { return Lead(mine, theirs, charge); }

        /// <summary>A fresh score with this lead.</summary>
        public static ClashScore Begin(float lead)
        {
            ClashScore s = new ClashScore();
            s.Lead = Math.Max(-0.4f, Math.Min(0.4f, lead));
            s.Knot = s.Lead;
            return s;
        }

        /// <summary>Seconds until the ring of the open beat touches the knot (minus when it is past). 99 when no beat is open.</summary>
        public static float BeatIn(ClashScore s, float seconds) { return s.Beat >= Beats ? 99f : BeatAt(s.Beat) - seconds; }

        /// <summary>How big the ring is now: it closes from RingFar to RingNear as the beat comes, and holds there.</summary>
        public static float Ring(float beatIn)
        {
            float u = Math.Max(0f, Math.Min(1f, beatIn / BeatGap));
            return RingNear + (RingFar - RingNear) * u;
        }

        /// <summary>
        /// A press at this second. Only the first press of a beat counts: inside the window it wins the beat, outside it
        /// loses the beat. Any later press of the same beat changes nothing (Open comes back).
        /// </summary>
        public static ClashBeat Press(ref ClashScore s, float seconds, float window)
        {
            if (s.Beat >= Beats) return ClashBeat.Open;
            bool good = Math.Abs(BeatAt(s.Beat) - seconds) <= window;
            Judge(ref s, good ? ClashBeat.Good : ClashBeat.Wrong);
            return good ? ClashBeat.Good : ClashBeat.Wrong;
        }

        /// <summary>
        /// Time goes by. A beat nobody pressed is lost a little when its window is past (Missed comes back, once). A beat that
        /// was pressed stays closed until its own window is past, so a second press cannot reach the next beat early.
        /// </summary>
        public static ClashBeat Step(ref ClashScore s, ref bool pressed, float seconds, float window)
        {
            if (s.Beat >= Beats) return ClashBeat.Open;
            if (pressed)
            {
                // The beat was judged by its press: it ends with its window, then the next one opens.
                if (seconds <= BeatAt(s.Beat) + window) return ClashBeat.Open;
                pressed = false;
                s.Beat++;
                return ClashBeat.Open;
            }
            if (seconds <= BeatAt(s.Beat) + window) return ClashBeat.Open;
            Judge(ref s, ClashBeat.Missed);
            s.Beat++;
            return ClashBeat.Missed;
        }

        private static void Judge(ref ClashScore s, ClashBeat b)
        {
            if (b == ClashBeat.Good) { s.Good++; s.Knot += KnotGood; }
            else if (b == ClashBeat.Wrong) { s.Wrong++; s.Knot -= KnotWrong; }
            else { s.Missed++; s.Knot -= KnotMissed; }
            s.Knot = Math.Max(-1f, Math.Min(1f, s.Knot));
        }

        /// <summary>How many beats are judged (a pressed beat counts at once).</summary>
        public static int Judged(ClashScore s) { return s.Good + s.Wrong + s.Missed; }

        /// <summary>
        /// Two good beats of three win. A lead forgives one beat: one good beat is enough then, as long as he never pressed
        /// wrongly (so a lead never saves a masher).
        /// </summary>
        public static bool Won(ClashScore s) { return s.Good >= 2 || s.Good == 1 && s.Lead > 0.01f && s.Wrong == 0; }

        /// <summary>Three of three: the greater burst.</summary>
        public static bool Great(ClashScore s) { return s.Good >= Beats; }

        /// <summary>True when it is over: all beats judged and the last window past, nothing left to win, or the time is up.</summary>
        public static bool Over(ClashScore s, float seconds)
        {
            if (seconds >= Longest) return true;
            int judged = Judged(s);
            if (judged >= Beats) return true;
            // Two beats gone and not one good: the third cannot win it any more.
            return judged >= 2 && s.Good == 0;
        }
    }
}
