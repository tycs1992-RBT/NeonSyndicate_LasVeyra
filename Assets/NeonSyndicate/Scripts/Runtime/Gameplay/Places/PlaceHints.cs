namespace NeonSyndicate
{
    /// <summary>
    /// One short line for whoever stands in a hidden place and gets no further: where the way goes, and which crystal the next
    /// thing wants. A player who gets on never sees one. Free of the engine, so the tests can read every line.
    /// </summary>
    public static class PlaceHints
    {
        /// <summary>Seconds without progress before the first line, and between two lines after it.</summary>
        public const float First = 45f, Again = 75f;
        /// <summary>How often he is told something about one step before the place keeps quiet.</summary>
        public const int Most = 4;
        /// <summary>The longest line the message strip shows whole.</summary>
        public const int Longest = 96;

        private const string Round = "The way to the round hall is open. The breach begins when you stand in its middle.";
        private const string Back = "The fight begins again when you leave the hall and come back in.";
        private const string Prize = "The Artifact rises at the end of the hall. Take it.";

        // One row per place, in the order of PlaceId.
        private static readonly string[][] Ways =
        {
            new[] { "The gate is slagged shut. Climb the cracked north face up to the chimney.", "The way in is the chimney at the top. Drop in, the chains catch you." },
            new[] { "Floating stones climb from the north quay. Jump from one to the next.", "The last gap is too wide to jump. Jump, then glide down onto the porch." },
            new[] { "The pit has no floor. Void pulls the five slabs together into a path.", "One slab hides behind a cracked wall. Void breaks the wall as well." },
            new[] { "A dead lift stands at the foot of the tower. Storm wakes it.", "Ledges lead up from the first cage. Void or Storm reels you to an anchor ring." },
            new[] { "The gate opens from inside. Climb the ice ledges to the top of the butte.", "From the top, glide through the hole in the frozen fall." },
            new[] { "The tower stands only in the Veil. Hold the Third Eye to step over.", "Glass wakes the mirror stairs. Some floors stand only outside the Veil." }
        };
        private static readonly string[][] Wheels =
        {
            new[] { "Ember melts a glass gate.", "The wheel lock shows Void and drinks the fire. Storm beats Void." },
            new[] { "Six bells. Strike each with the crystal that beats the one it shows.", "A bell that rings true turns to the middle. All six must look there." },
            new[] { "Wake the four stones within twenty seconds, in this order: Ember, Glass, Storm, Void.", "Strike each stone with the crystal the stone before it wears. Void wakes the Ember stone." },
            new[] { "Three dead engines hang in the tower. Strike each with the crystal that beats the one it shows.", "A wrong strike sends a shock through the grid. Look at the colour first." },
            new[] { "Carry the fire: light the five bowls with Ember, each within twelve seconds of the last.", "Ember melts the ice doors. Storm stills the wind." },
            new[] { "Four sockets. Strike each with the crystal that beats the one it shows.", "Two of the four sockets show only in the Veil." }
        };
        private static readonly string[] Wardens =
        {
            "The warden sleeps in a seal. Light the cold braziers in his hall with Ember to break it.",
            "The warden sleeps in a seal. Turn the prism in his hall with Glass until its light breaks it.",
            "The warden sleeps in a seal. Pull the slabs in his hall with Void to break it.",
            "The warden sleeps in a seal. Wake the two coils in his hall with Storm to break it.",
            "The warden sleeps in a seal. Light the cold brazier in his hall with Ember to break it.",
            "The warden waits in the last hall. It changes its crystal as it weakens, so watch the colour."
        };

        /// <summary>
        /// The line for a place and the step he is at (PlaceRules.Beat), or an empty text when there is nothing left to say.
        /// </summary>
        /// <param name="id">The place.</param>
        /// <param name="beat">The step: 1 the way in, 2 the wheel, 3 the breach room, 4 the warden, 5 the Artifact.</param>
        /// <param name="said">How many lines he has seen for this step.</param>
        /// <param name="mustLeave">A fight ended without a winner and waits for him to come back in.</param>
        public static string Line(PlaceId id, int beat, int said, bool mustLeave)
        {
            int i = (int)id;
            if (i < 0 || i >= Ways.Length || said < 0 || said >= Most) return "";
            switch (beat)
            {
                case 1: return Ways[i][said % Ways[i].Length];
                case 2: return Wheels[i][said % Wheels[i].Length];
                case 3: return mustLeave ? Back : Round;
                case 4: return mustLeave ? Back : Wardens[i];
                case 5: return Prize;
                default: return "";
            }
        }

        /// <summary>True when it is time for the next line.</summary>
        public static bool Due(float still, int said) { return said < Most && still >= (said == 0 ? First : Again); }

        /// <summary>How many of the lowest bits of a number are set: lit stones, bells and engines.</summary>
        public static int Ones(int bits)
        {
            int n = 0;
            for (int b = bits; b != 0; b &= b - 1) n++;
            return n;
        }
    }
}
