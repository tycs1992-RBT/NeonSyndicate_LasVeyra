using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The chord of the Reliquary and the plain rules of hearing: which tone each Artifact adds, why no two of them
    /// clash, how loud a place is at a distance, and which matter and size each kind of world object has.
    /// </summary>
    public static partial class PlaceSynth
    {
        /// <summary>The chord of the Reliquary goes round in this many seconds.</summary>
        public const float ChordLength = 16f;

        /// <summary>
        /// The tone of each Artifact, in half tones above the low G (98 Hz). All twelve are steps of one five note scale
        /// (G, A, B, D, E), the deep ones for Void, then Ember, Storm and Glass on top, so any set of them is a chord.
        /// Kiln Heart B, Choir Lens high G, Tide Knot the low G, Stormcage Key A, Rime Mirror high A, Veil Compass G.
        /// </summary>
        private static readonly int[] RelicHalfTones = { 16, 36, 0, 26, 38, 12, 19, 7, 45, 21, 28, 31 };

        /// <summary>The family of each Artifact (0 Ember, 1 Storm, 2 Void, 3 Glass), as its model has it.</summary>
        private static readonly int[] RelicFamilies = { 0, 3, 2, 1, 3, 2, 0, 2, 3, 0, 1, 1 };

        /// <summary>The tone of an Artifact in half tones above 98 Hz.</summary>
        public static int RelicHalfTone(int id) { return RelicHalfTones[((id % Relics) + Relics) % Relics]; }

        /// <summary>The tone of an Artifact in Hz.</summary>
        public static float RelicHz(int id) { return (float)(98.0 * Math.Pow(2.0, RelicHalfTone(id) / 12.0)); }

        /// <summary>The family in whose voice an Artifact sounds.</summary>
        public static int RelicFamily(int id) { return RelicFamilies[((id % Relics) + Relics) % Relics]; }

        /// <summary>
        /// The rule of the chord. Two tones are a harsh pair when they are less than two half tones apart, or when,
        /// octaves set aside, they are a half tone, a tritone or a major seventh apart (1, 6 or 11 half tones), or when
        /// both lie under 200 Hz and less than five half tones apart (thirds growl that low).
        /// </summary>
        public static bool Harsh(int halfTonesA, int halfTonesB)
        {
            int gap = Math.Abs(halfTonesA - halfTonesB), fold = gap % 12;
            if (gap < 2) return true;
            if (fold == 1 || fold == 6 || fold == 11) return true;
            int low = Math.Max(halfTonesA, halfTonesB);
            return low <= 12 && gap < 5;
        }

        /// <summary>How much of its full voice a tone of this pitch gets in the chord: deep tones need more, the ear finds high ones by itself.</summary>
        private static double ChordWeight(double hz) { return Math.Min(1.0, Math.Pow(98.0 / hz, 0.62)); }

        /// <summary>The chord of a set of Artifacts (a bit for each). More of them make it fuller and a little louder, never loud.</summary>
        private static float[] MakeRelicChord(int mask)
        {
            float[] b = Buf(ChordLength);
            int count = 0;
            for (int i = 0; i < Relics; i++) if ((mask >> i & 1) != 0) count++;
            if (count == 0) return b;
            for (int i = 0; i < Relics; i++)
            {
                if ((mask >> i & 1) == 0) continue;
                double hz = RelicHz(i), amp = 0.3 * ChordWeight(hz);
                // Each tone breathes at its own pace, so the chord never stands still and never repeats inside the loop.
                Func<double, double> breathe = Lfo(1 + i % 5, 0.45, i * 0.618);
                switch (RelicFamily(i))
                {
                    case 0:
                        Sing(b, hz, amp, 4, 1.5, breathe);
                        break;
                    case 1:
                        Sing(b, hz, amp, 6, 1.3, Both(breathe, Lfo(5.0 * ChordLength, 0.15, 0.0)));
                        break;
                    case 2:
                        Sing(b, hz, amp * 1.1, 2, 1.8, breathe);
                        break;
                    default:
                        Sing(b, hz, amp, 1, 1.0, Both(breathe, Lfo(7 + i, 0.3, 0.3)));
                        Sing(b, hz * 2.0, amp * 0.18, 1, 1.0, Lfo(3 + i % 4, 0.9, i * 0.37));
                        break;
                }
            }
            Air(b, 600f, 150f, 7000 + mask, 0.5f, 0.012, Lfo(2.0, 0.5, 0.1));
            if (count == Relics)
            {
                // All twelve: the ground under it and the light above it. The tower sings again.
                Sing(b, 49.0, 0.14, 2, 1.5, Lfo(2.0, 0.3, 0.0));
                Sing(b, 1568.0, 0.014, 1, 1.0, Lfo(6.0, 0.9, 0.2));
                Sing(b, 2349.3, 0.008, 1, 1.0, Lfo(9.0, 0.9, 0.6));
            }
            Hall(b, 0.3f, 2.0f, true);
            FinishLoop(b, ChordDb(count));
            return b;
        }

        /// <summary>How loud the chord is made for this many Artifacts (mean power): minus 31 for one, minus 25.5 for all twelve.</summary>
        public static float ChordDb(int count) { return -31.5f + 0.5f * Math.Max(0, Math.Min(Relics, count)); }

        /// <summary>The tone one Artifact adds, struck once: when it is set on its plinth, and when it is put on.</summary>
        private static float[] MakeRelicTone(int id)
        {
            int family = RelicFamily(id), seed = 8000 + id * 71;
            float hz = RelicHz(id), at = family == 2 ? 0.14f : 0.01f;
            float[] b = Buf(Seconds(PlaceClip.RelicTone, id));
            if (family == 2) Breath(b, 0f, 0.13f, 0.5f, seed);
            Tone(b, at, 2.4f, hz, hz, 0.40f, 0.008f, 0.8f, Wave.Sine);
            Tone(b, at, 1.8f, hz * 2f, hz * 2f, 0.16f, 0.006f, 0.5f, Wave.Sine);
            Tone(b, at, 1.2f, hz * 3f, hz * 3f, 0.07f, 0.004f, 0.3f, Wave.Sine);
            if (hz < 200f) Tone(b, at, 1.6f, hz * 4f, hz * 4f, 0.05f, 0.004f, 0.35f, Wave.Sine);
            switch (family)
            {
                case 0:
                    Tone(b, at, 1.6f, hz, hz, 0.10f, 0.02f, 0.45f, Wave.Triangle);
                    Crackle(b, at, 0.25f, 4, 0.25f, seed + 1);
                    break;
                case 1:
                    Snap(b, at, 0.5f, seed + 1);
                    Tone(b, at, 0.9f, hz * 2f, hz * 2f, 0.06f, 0.001f, 0.2f, Wave.Saw, 55f, 0.012f);
                    break;
                case 2:
                    Tone(b, at, 1.8f, hz * 0.5f, hz * 0.5f, 0.2f, 0.01f, 0.6f, Wave.Sine);
                    Stone(b, at, Math.Max(165f, hz), 0.3f, seed + 1);
                    break;
                default:
                    Rim(b, at, hz * 2f, 0.14f, 0.22f);
                    Splinter(b, at + 0.03f, Math.Min(9000f, hz * 8f), 0.08f);
                    break;
            }
            Hall(b, 0.35f, 1.8f);
            if (family == 2) LowPass(b, 2200f);
            Finish(b, -23f, 0.002f, 0.3f);
            return b;
        }

        // ------------------------------------------------------------------ how far a place is heard

        /// <summary>The pull of an untaken place is heard to this distance, a place at rest to that; the room tone starts and is full at these.</summary>
        public const float PullReach = 560f, RestReach = 260f, RoomStarts = 80f, RoomFull = 38f, HallReach = 26f, HallFull = 9f;

        /// <summary>
        /// How loud the pull is at a distance, 0 to 1 (times the wind). Full within 60 m, half at 150, still a seventh at
        /// 500 m (the mark the design sets), nothing from 560 on. Inside the place it steps back for the room tone.
        /// </summary>
        public static float PullGain(float metres)
        {
            if (metres >= PullReach) return 0f;
            float far = 1f / (1f + (float)Math.Pow(Math.Max(0f, metres - 60f) / 95f, 1.15));
            float edge = Clamp01((PullReach - metres) / 60f);
            float near = 0.45f + 0.55f * Clamp01((metres - RoomFull) / (RoomStarts - RoomFull));
            return far * edge * near;
        }

        /// <summary>How loud the room tone is at a distance from the middle of a place, 0 to 1.</summary>
        public static float RoomGain(float metres)
        {
            float k = Clamp01((RoomStarts - metres) / (RoomStarts - RoomFull));
            return k * k * (3f - 2f * k);
        }

        /// <summary>How loud a place at rest is at a distance, 0 to 0.6: it is quieter, and it does not call any more.</summary>
        public static float RestGain(float metres)
        {
            if (metres >= RestReach) return 0f;
            return 0.6f / (1f + (float)Math.Pow(Math.Max(0f, metres - 30f) / 70f, 1.3)) * Clamp01((RestReach - metres) / 40f);
        }

        /// <summary>How loud the chord of the Reliquary is at a distance from the middle of the hall, 0 to 1.</summary>
        public static float HallGain(float metres)
        {
            float k = Clamp01((HallReach - metres) / (HallReach - HallFull));
            return k * k;
        }

        /// <summary>The wind that carries a far sound: between 0.55 and 1, never the same for long.</summary>
        public static float Gust(float seconds)
        {
            double a = Math.Sin(seconds * 0.37) * Math.Sin(seconds * 0.083 + 1.0) + 0.4 * Math.Sin(seconds * 1.1 + 2.0);
            return (float)(0.775 + 0.16 * a);
        }

        // ------------------------------------------------------------------ the world objects, by number of their kind

        /// <summary>The matter of each kind of object (0 stone, 1 iron, 2 ice, 3 fire, 4 chest lid), in the order of ObjKind.</summary>
        private static readonly int[] KindMatter = { 2, 3, 2, 3, 3, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 2, 2, 2, 2, 2, 1, 0, 0, 0, 4 };

        /// <summary>The size of each kind as a pitch: big things sound lower, small ones higher.</summary>
        private static readonly float[] KindPitch =
        {
            0.90f, 1.00f, 1.00f, 0.92f, 1.15f, 0.85f, 0.92f, 1.10f, 1.20f, 0.80f,
            0.90f, 1.00f, 0.85f, 1.00f, 1.25f, 1.10f, 1.25f, 1.15f, 0.95f, 1.05f,
            1.00f, 1.00f, 1.00f, 1.00f, 1.00f
        };

        /// <summary>How many kinds of world object the tables know.</summary>
        public const int Kinds = 25;

        /// <summary>The matter of a kind of object (the number of its ObjKind).</summary>
        public static int Matter(int kind) { return KindMatter[((kind % Kinds) + Kinds) % Kinds]; }

        /// <summary>The pitch its sounds are played at.</summary>
        public static float KindSize(int kind) { return KindPitch[((kind % Kinds) + Kinds) % Kinds]; }

        /// <summary>The pitch of the nth lock of a wheel answered right in a row: each a step of the scale higher, up to an octave.</summary>
        public static float WheelPitch(int inARow)
        {
            int n = Math.Max(0, Math.Min(5, inARow));
            return Step(n) / Step(0);
        }

        /// <summary>A pitch near 1 for the nth time a sound is played, so forty urns in a row never sound like one machine: 0.93 to 1.07.</summary>
        public static float Vary(int plays, int salt) { return 0.93f + 0.14f * Jit(plays * 7 + 11, salt); }
    }
}
