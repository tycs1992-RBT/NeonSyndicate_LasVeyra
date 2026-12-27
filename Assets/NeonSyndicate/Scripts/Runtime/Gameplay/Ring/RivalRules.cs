using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the rival and his beast do together, beyond the blows of a crystal captain.</summary>
    public enum RivalMove { None, Leap, Sweep, Trade, Panes, Claws, Rush, Howl, Inheritance, Count }

    /// <summary>
    /// The numbers of the rival, Ilven Sarrow, the Pale Heir, and his beast Vesk. Three fights in the Proving Ring: side by side, with
    /// the held line between them, and as one. Every attack has a sign before it, longer on Story, and one plain answer. Pure.
    /// </summary>
    public static class RivalRules
    {
        public const int Fights = 3;
        public const string Person = "Ilven Sarrow", Beast = "Vesk", Both = "The White Accord";

        /// <summary>He steps out, says his line and lifts his hand before he fights; the two take this long to become one.</summary>
        public const float IntroSeconds = 3f, MergeSeconds = 2.2f;
        /// <summary>A fallen Vesk is back after this long with half its strength.</summary>
        public const float BeastBack = 20f, BeastShare = 0.5f;
        /// <summary>The line hangs at this height, and whoever has his feet higher than Jump is over it.</summary>
        public const float LineHigh = 0.9f, LineHalf = 0.4f, Jump = 0.8f;
        public const float LineShort = 6f, LineLong = 12f, LineHolds = 16f;
        public const float SweepWide = 90f, TradeRound = 2.6f, ClawReach = 4.2f, ClawHalf = 48f, ClawPause = 0.27f;
        public const int Claws = 4;
        public const float RushLong = 15f, RushWide = 2f, RushSeconds = 0.42f, HowlRound = 9f;
        public const float LaneLong = 22f, LaneWide = 6f, LaneEvery = 25f, Reel = 1f, GreatReel = 2.4f;

        private static readonly string[] Titles = { "Side by side", "The held line", "The White Accord" };
        private static readonly string[] Says =
        {
            "He and his beast Vesk fight beside each other. When Vesk falls it is back after a while.",
            "White light joins his hand and Vesk's heart. When the line burns red it sweeps the floor: jump over it, roll, or guard it.",
            "The two become one. Four claws, a white rush, a howl. At half his strength he calls their dead sire: step out of its lane."
        };
        private static readonly string[] Asks =
        {
            "You need a pet that has grown to a senior.",
            "Win the first fight, and hold the Link with your own pet once.",
            "Win the second fight, and become one with a master once."
        };
        private static readonly string[] Words =
        {
            "A street pair. Show me what you stole.",
            "Up, Vesk. We do not kneel here.",
            "Luck is not blood.",
            "Grown, not given. Strange.",
            "You found the line. I was born holding it.",
            "Between us, then.",
            "You read the old hand.",
            "Then the last door. Come when you two are one.",
            "Synkrasis. My house bled for this word.",
            "Vesk, all of it. Now.",
            "It answers you too.",
            "The rite chose. The Ring is yours, and my respect."
        };

        private static int At(int fight) { return Mathf.Clamp(fight, 1, Fights) - 1; }

        public static string Title(int fight) { return Titles[At(fight)]; }
        public static string Tells(int fight) { return Says[At(fight)]; }
        public static string Needs(int fight) { return Asks[At(fight)]; }

        /// <summary>His lines, in the order in which they can be heard.</summary>
        public static string Line(int i) { return Words[Mathf.Clamp(i, 0, Words.Length - 1)]; }
        public static int Lines { get { return Words.Length; } }

        public static float Health(int fight, int difficulty)
        {
            float h = fight <= 1 ? 1600f : fight == 2 ? 2000f : 5200f;
            return difficulty <= 0 ? h * 0.8f : h;
        }

        public static float BeastHealth(int fight, int difficulty)
        {
            float h = fight <= 1 ? 1100f : 1400f;
            return difficulty <= 0 ? h * 0.8f : h;
        }

        /// <summary>Seconds the sign stands before the blow. Story gives a fifth more.</summary>
        public static float Sign(RivalMove m, int difficulty)
        {
            float s;
            switch (m)
            {
                case RivalMove.Trade: s = 0.7f; break;
                case RivalMove.Claws: s = 0.75f; break;
                case RivalMove.Leap:
                case RivalMove.Howl: s = 1f; break;
                case RivalMove.Inheritance: s = 1.8f; break;
                default: s = 0.9f; break;
            }
            return difficulty <= 0 ? s * 1.22f : s;
        }

        /// <summary>What one blow of it takes from him on this difficulty, after the difficulty has had its say (armour comes on top).</summary>
        public static float Reaches(RivalMove m, int difficulty)
        {
            switch (m)
            {
                case RivalMove.Sweep: return Pick(difficulty, 12f, 17f, 22f);
                case RivalMove.Trade: return Pick(difficulty, 9f, 13f, 17f);
                case RivalMove.Panes: return Pick(difficulty, 10f, 14f, 18f);
                case RivalMove.Claws: return Pick(difficulty, 8f, 11f, 14f);
                case RivalMove.Rush: return Pick(difficulty, 14f, 20f, 26f);
                case RivalMove.Howl: return Pick(difficulty, 10f, 14f, 18f);
                case RivalMove.Inheritance: return Pick(difficulty, 30f, 42f, 55f);
                default: return 0f;
            }
        }

        /// <summary>The same blow as it has to be dealt when this share of every blow reaches him.</summary>
        public static float Raw(RivalMove m, int difficulty, float taken) { return Reaches(m, difficulty) / Mathf.Max(0.1f, taken); }

        private static float Pick(int difficulty, float story, float balanced, float veteran) { return difficulty <= 0 ? story : difficulty == 1 ? balanced : veteran; }

        public static BattleAnswer Best(RivalMove m)
        {
            switch (m)
            {
                case RivalMove.Sweep: return BattleAnswer.Guard;
                case RivalMove.Panes: return BattleAnswer.Catch;
                case RivalMove.Claws: return BattleAnswer.Parry;
                case RivalMove.None:
                case RivalMove.Leap: return BattleAnswer.None;
                default: return BattleAnswer.Slip;
            }
        }

        /// <summary>How long Vesk runs its quarter of a circle. On Story the line turns at under 60 degrees a second.</summary>
        public static float SweepSeconds(int difficulty) { return difficulty <= 0 ? 1.7f : difficulty == 1 ? 1.4f : 1.2f; }

        /// <summary>Where Vesk is on its way round him (0 to 1).</summary>
        public static Vector3 Round(Vector3 middle, Vector3 from, float side, float k)
        {
            Vector3 off = from - middle;
            float a = SweepWide * side * Mathf.Clamp01(k) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(middle.x + off.x * c + off.z * s, from.y, middle.z + off.z * c - off.x * s);
        }

        /// <summary>True when the line hurts somebody whose feet are this high over the floor.</summary>
        public static bool LineMeets(float feetOver) { return feetOver < Jump; }

        /// <summary>True when somebody stands in a lane that begins at from and runs along dir (flat, unit length).</summary>
        public static bool InLane(Vector3 from, Vector3 dir, float length, float width, Vector3 at, float body)
        {
            float x = at.x - from.x, z = at.z - from.z, along = x * dir.x + z * dir.z, off = Mathf.Abs(x * dir.z - z * dir.x);
            return along > -body && along < length + body && off < width * 0.5f + body;
        }

        /// <summary>
        /// What the two do next. Without a line between them they first make one; the same thing never comes twice in a row, and the
        /// dead sire comes as soon as it may in the second half of the last fight.
        /// </summary>
        public static RivalMove Next(int fight, bool linked, bool second, bool laneReady, float far, RivalMove last, float roll)
        {
            if (fight <= 1) return RivalMove.Panes;
            if (fight == 2)
            {
                if (!linked) return RivalMove.Leap;
                RivalMove m = roll < 0.45f ? RivalMove.Sweep : roll < 0.72f ? RivalMove.Panes : RivalMove.Trade;
                return m != last ? m : m == RivalMove.Sweep ? RivalMove.Panes : RivalMove.Sweep;
            }
            if (second && laneReady) return RivalMove.Inheritance;
            RivalMove n = far > 6.5f ? (roll < 0.7f ? RivalMove.Rush : RivalMove.Howl) : roll < 0.55f ? RivalMove.Claws : roll < 0.8f ? RivalMove.Howl : RivalMove.Rush;
            return n != last ? n : n == RivalMove.Claws ? RivalMove.Howl : n == RivalMove.Rush ? RivalMove.Claws : RivalMove.Rush;
        }

        /// <summary>Seconds of his ordinary fighting between two of these attacks.</summary>
        public static float Rest(int fight, int difficulty, float roll)
        {
            float s = (fight <= 1 ? 5.4f : fight == 2 ? 3.4f : 2.6f) + 1.6f * Mathf.Clamp01(roll);
            return difficulty <= 0 ? s + 1.1f : difficulty == 1 ? s : s - 0.5f;
        }

        /// <summary>Degrees that the waiting beast keeps away from the line between him and his camera.</summary>
        public const float OffView = 52f;

        /// <summary>
        /// Where the beast waits while the line hangs: on the far side of him (goal), but never between him and the eye that watches him.
        /// It stays on the side on which it stands now.
        /// </summary>
        public static Vector3 Aside(Vector3 him, Vector3 eye, Vector3 goal, Vector3 now)
        {
            Vector3 to = goal - him, back = eye - him, stands = now - him;
            to.y = back.y = stands.y = 0f;
            float far = to.magnitude;
            if (far < 0.3f || back.magnitude < 0.3f || Mathf.Abs(GreatRules.Angle(back, to)) >= OffView) return goal;
            float side = GreatRules.Angle(back, stands) < 0f ? -1f : 1f;
            Vector3 at = him + GreatRules.Turned(back.normalized, OffView * side) * far;
            at.y = goal.y;
            return at;
        }

        // ------------------------------------------------------------------ the story and what he has won

        /// <summary>The bit of a won fight in the block of the ring (the first bits belong to the first bout and the hand moves).</summary>
        public static int Bit(int fight) { return 8 << At(fight); }

        public static bool Won(int ring, int fight) { return (ring & Bit(fight)) != 0; }

        /// <summary>The fight that waits for him in the story (1 to 3), 0 when there is none now.</summary>
        public static int Due(int ring, int bestStage, bool linked, bool one)
        {
            if (!Won(ring, 1)) return bestStage >= 2 ? 1 : 0;
            if (!Won(ring, 2)) return linked ? 2 : 0;
            if (!Won(ring, 3)) return one ? 3 : 0;
            return 0;
        }

        /// <summary>True when he may call this fight now: in Free Roam always, in the story after what it needs. A won one stays open.</summary>
        public static bool Open(int fight, bool freeRoam, int ring, int bestStage, bool linked, bool one)
        {
            return freeRoam || Won(ring, fight) || Due(ring, bestStage, linked, one) == fight;
        }

        /// <summary>Crystals of the first win: of Glass alone after the first fight, of each family after the second.</summary>
        public static int Crystals(int fight) { return fight <= 1 ? 6 : fight == 2 ? 8 : 0; }
        /// <summary>Facet stones of the first win.</summary>
        public static int Stones(int fight) { return fight <= 1 ? 1 : fight == 3 ? 2 : 0; }
    }
}
