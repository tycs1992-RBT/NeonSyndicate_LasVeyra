using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Why the music on foot keeps quiet right now.</summary>
    public enum FootQuiet { None, NotPlaying, MusicOff, Vehicle, Underground, OtherMusic, StreetMusic }

    /// <summary>
    /// The rules of the music on foot, free of the engine: which piece belongs to a place, when it has to keep quiet, how
    /// loud each of the three layers is, how fast they come and go, how long the world has the word between two pieces, and
    /// how a chord moves to the next with the smallest steps. Tested by LookMusicTests.
    /// </summary>
    public static class LookMusicRules
    {
        /// <summary>Loudest the calm layer may get, as a share of the music volume setting.</summary>
        public const float CalmLevel = 0.62f;
        /// <summary>The same for the alert layer.</summary>
        public const float AlertLevel = 0.6f;
        /// <summary>The same for the fight layer. Gun shots and blows stay well above it.</summary>
        public const float FightLevel = 0.8f;
        /// <summary>Share that stays while somebody speaks.</summary>
        public const float SpeechShare = 0.32f;
        /// <summary>Share that stays while a scene has the camera.</summary>
        public const float SceneShare = 0.6f;
        /// <summary>Share that stays inside a building that is not a home.</summary>
        public const float InsideShare = 0.62f;
        /// <summary>Seconds of only the world between two pieces.</summary>
        public const float BreathMin = 40f, BreathMax = 90f;
        /// <summary>Seconds a new place has to last before the music follows.</summary>
        public const float PlaceSettles = 7f;
        /// <summary>Seconds the old piece takes to leave when the place has changed.</summary>
        public const float LeaveSeconds = 6f;
        /// <summary>Seconds without an enemy after which a fight counts as over.</summary>
        public const float FightLinger = 2.5f;

        /// <summary>Remainder that is never negative.</summary>
        public static int Mod12(int v) { return ((v % 12) + 12) % 12; }

        /// <summary>The frequency of a note number (69 is 440 Hz).</summary>
        public static float Hz(float note) { return 440f * Mathf.Pow(2f, (note - 69f) / 12f); }

        /// <summary>Which piece belongs to where he is. The Veil comes first, then home, then the land, then the hour.</summary>
        public static FootMood MoodFor(bool veil, bool home, bool frost, bool wild, bool strip, float night)
        {
            if (veil) return FootMood.Veil;
            if (home) return FootMood.Home;
            if (frost) return FootMood.Frostline;
            if (wild) return FootMood.Wilds;
            if (night > 0.5f) return strip ? FootMood.StripNight : FootMood.CityNight;
            return FootMood.CityDay;
        }

        /// <summary>Whether the music has to leave the word to something else, and to what.</summary>
        public static FootQuiet Quiet(bool playing, float musicVolume, bool vehicle, bool underground, bool otherMusic, bool streetMusic)
        {
            if (!playing) return FootQuiet.NotPlaying;
            if (musicVolume <= 0.001f) return FootQuiet.MusicOff;
            if (otherMusic) return FootQuiet.OtherMusic;
            if (vehicle) return FootQuiet.Vehicle;
            if (underground) return FootQuiet.Underground;
            return streetMusic ? FootQuiet.StreetMusic : FootQuiet.None;
        }

        /// <summary>Plain words for the debug line.</summary>
        public static string Words(FootQuiet q)
        {
            switch (q)
            {
                case FootQuiet.NotPlaying: return "the game is not running (title, loading, down or arrested)";
                case FootQuiet.MusicOff: return "the music volume is zero";
                case FootQuiet.Vehicle: return "in a vehicle, the radio has the word";
                case FootQuiet.Underground: return "underground, the Underheart has its own music";
                case FootQuiet.OtherMusic: return "another music plays (story, ending)";
                case FootQuiet.StreetMusic: return "a street musician or club is close";
                default: return "free to play";
            }
        }

        /// <summary>Volume of a layer, 0 to 1, for how alert (0 to 1) and how fought (0 to 1) the moment is.</summary>
        public static float Level(FootLayer layer, float alert, float fight)
        {
            alert = Mathf.Clamp01(alert);
            fight = Mathf.Clamp01(fight);
            switch (layer)
            {
                case FootLayer.Calm: return CalmLevel * Mathf.Lerp(1f, 0.3f, fight) * Mathf.Lerp(1f, 0.82f, alert * (1f - fight));
                case FootLayer.Alert: return AlertLevel * Mathf.Max(alert, fight * 0.65f);
                default: return FightLevel * fight;
            }
        }

        /// <summary>One step of the alert or fight value towards its goal: in quickly, out slowly.</summary>
        public static float Step(FootLayer layer, float now, float goal, float dt)
        {
            float seconds = layer == FootLayer.Fight ? (goal > now ? 0.6f : 5f) : (goal > now ? 1.6f : 7f);
            return Mathf.MoveTowards(now, goal, Mathf.Max(0f, dt) / seconds);
        }

        /// <summary>The next length of quiet between two pieces.</summary>
        public static float Breath(int count)
        {
            return Mathf.Lerp(BreathMin, BreathMax, MathUtil.Hash01(count, 7177));
        }

        /// <summary>One step of the fade under speech: down in a quarter of a second, back in a second and a half.</summary>
        public static float Duck(float now, float goal, float dt)
        {
            return Mathf.MoveTowards(now, goal, Mathf.Max(0f, dt) * (goal < now ? 2.8f : 0.45f));
        }

        /// <summary>True when the last one who fought him has just gone down, so the closing chord may sound.</summary>
        public static bool Closes(int foesBefore, int foesNow, bool lastOneFell, float fight)
        {
            return foesBefore > 0 && foesNow == 0 && lastOneFell && fight > 0.35f;
        }

        // ------------------------------------------------------------------ harmony

        /// <summary>
        /// Lays the four tones of a chord so that the voices move as little as possible from the previous chord and stay
        /// between low and high (note numbers). previous may be null for the first chord.
        /// </summary>
        public static int[] Voice(ScoreChord chord, int key, int[] previous, int low, int high)
        {
            int[] best = null;
            float bestCost = float.MaxValue;
            int[] tones = Distinct(chord.Tones);
            int[] v = new int[Voices4];
            // Every inversion in every octave that fits; the lowest tone starts the stack, the others close up above it.
            for (int first = 0; first < tones.Length; first++)
                for (int oct = -2; oct <= 5; oct++)
                {
                    int at = key % 12 + chord.Root + tones[first] + oct * 12;
                    if (at < low || at > high) continue;
                    v[0] = at;
                    float cost = 0f;
                    for (int k = 1; k < Voices4; k++)
                    {
                        v[k] = v[k - 1] + 1 + Mod12(key % 12 + chord.Root + tones[(first + k) % tones.Length] - v[k - 1] - 1);
                        // Two neighbours a half step apart sound muddy, lowest of all at the bottom.
                        if (v[k] - v[k - 1] == 1) cost += k == 1 ? 5f : 3f;
                    }
                    if (v[Voices4 - 1] > high + 5) continue;
                    for (int k = 0; k < Voices4; k++)
                        cost += previous != null ? Mathf.Abs(v[k] - previous[Mathf.Min(k, previous.Length - 1)]) : Mathf.Abs(v[k] - (low + high) * 0.5f);
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    best = (int[])v.Clone();
                }
            return best ?? new[] { low, low + 7, low + 12, low + 16 };
        }

        private const int Voices4 = 4;

        // The tones of a chord inside one octave, from low to high, every name once.
        private static int[] Distinct(int[] tones)
        {
            System.Collections.Generic.List<int> l = new System.Collections.Generic.List<int>(4);
            foreach (int t in tones) if (!l.Contains(Mod12(t))) l.Add(Mod12(t));
            l.Sort();
            return l.ToArray();
        }

        /// <summary>The voices of all sixteen bars, each led from the one before.</summary>
        public static int[][] Voices(FootScore s, int low, int high)
        {
            int[][] all = new int[FootScore.Bars][];
            int[] last = null;
            for (int b = 0; b < FootScore.Bars; b++)
            {
                last = Voice(s.Chords[b], s.Key, last, low, high);
                all[b] = last;
            }
            return all;
        }

        /// <summary>The bass note of a chord in the octave of low strings (28 to 45).</summary>
        public static int Bass(ScoreChord chord, int key)
        {
            int b = key % 12 + chord.Bass;
            while (b < 31) b += 12;
            while (b > 43) b -= 12;
            return b;
        }
    }
}
