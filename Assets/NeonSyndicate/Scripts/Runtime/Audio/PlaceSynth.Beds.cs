using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The beds of the six places: a pull that is heard from far (its weight lies between 80 and 400 Hz, where sound
    /// carries), a room tone for inside, and a bed of rest for a place whose Artifact was taken. Every bed is a loop of
    /// 17 to 22 seconds built only from parts that go round (held tones that fit the loop exactly, rings of noise, and
    /// events written over the end into the start), so there is no seam to fade.
    /// </summary>
    public static partial class PlaceSynth
    {
        private static readonly float[] PullLength = { 18f, 17.5f, 17f, 20f, 19f, 20f };
        private static readonly float[] RoomLength = { 20f, 21f, 19f, 20f, 21f, 22f };
        private static readonly float[] RestLength = { 17f, 18f, 17f, 17f, 18f, 18f };

        /// <summary>How loud the beds are made (mean power): the pull, the room, the rest.</summary>
        public const float PullDb = -23f, RoomDb = -24f, RestDb = -30f;

        private static float[] MakeBed(PlaceClip c, int place)
        {
            float[] b;
            switch (place)
            {
                case 0: b = c == PlaceClip.Pull ? KilnPull() : c == PlaceClip.Room ? KilnRoom() : KilnRest(); break;
                case 1: b = c == PlaceClip.Pull ? ChoirPull() : c == PlaceClip.Room ? ChoirRoom() : ChoirRest(); break;
                case 2: b = c == PlaceClip.Pull ? TidePull() : c == PlaceClip.Room ? TideRoom() : TideRest(); break;
                case 3: b = c == PlaceClip.Pull ? CagePull() : c == PlaceClip.Room ? CageRoom() : CageRest(); break;
                case 4: b = c == PlaceClip.Pull ? RimePull() : c == PlaceClip.Room ? RimeRoom() : RimeRest(); break;
                default: b = c == PlaceClip.Pull ? WellPull() : c == PlaceClip.Room ? WellRoom() : WellRest(); break;
            }
            // Void swallows sound: nothing bright is left of the Tidegrave.
            if (place == 2) LowPass(b, 1800f, true);
            FinishLoop(b, c == PlaceClip.Pull ? PullDb : c == PlaceClip.Room ? RoomDb : RestDb);
            return b;
        }

        // ------------------------------------------------------------------ Cinderthroat Kiln: bellows and embers

        private static float[] KilnPull()
        {
            float L = PullLength[0];
            float[] b = Buf(L);
            // One deep breath of the bellows every nine seconds, the second a little shorter than the first.
            Func<double, double> breath = x => 0.08 + Bump(x, 3.2 / L, 2.6 / L, 3.8 / L) + 0.9 * Bump(x, 12.4 / L, 2.9 / L, 3.4 / L);
            Air(b, 420f, 70f, 11, 0.6f, 0.55, breath);
            Sing(b, 49.0, 0.12, 6, 1.1, x => Math.Pow(breath(x), 1.5));
            Sing(b, 98.0, 0.22, 5, 1.2, breath);
            Sing(b, 146.83, 0.14, 3, 1.4, breath);
            Sing(b, 196.0, 0.06, 2, 1.4, breath);
            // The air goes out again with a far hiss.
            Air(b, 1400f, 500f, 12, 0f, 0.06, x => Bump(x, 4.7 / L, 1.2 / L, 2.6 / L) + Bump(x, 13.9 / L, 1.2 / L, 2.4 / L));
            Air(b, 170f, 45f, 13, 0.9f, 0.14, Lfo(2.0, 0.5, 0.2));
            for (int i = 0; i < 10; i++) Crackle(b, L * Jit(14, i), 0.4f, 4, 0.10f, 100 + i * 7, true);
            return b;
        }

        private static float[] KilnRoom()
        {
            float L = RoomLength[0];
            float[] b = Buf(L);
            Func<double, double> breath = x => Bump(x, 4.5 / L, 2.4 / L, 3.6 / L) + 0.9 * Bump(x, 13.6 / L, 2.6 / L, 3.3 / L);
            // The fire itself never stops.
            Air(b, 300f, 70f, 21, 0.85f, 0.40, Lfo(3.0, 0.3, 0.1));
            Air(b, 900f, 200f, 22, 0.4f, 0.10, Lfo(7.0, 0.5, 0.4));
            // The bellows, close: the leather fills, then the air is driven through the coals.
            Air(b, 700f, 90f, 23, 0.6f, 0.50, breath);
            Sing(b, 49.0, 0.14, 8, 1.0, breath);
            Air(b, 3200f, 1200f, 24, 0f, 0.13, x => Bump(x, 6.0 / L, 1.3 / L, 2.6 / L) + 0.9 * Bump(x, 15.0 / L, 1.3 / L, 2.4 / L));
            for (int i = 0; i < 60; i++)
                Crackle(b, L * Jit(25, i), 0.5f, 4 + (int)(3f * Jit(26, i)), 0.20f + 0.25f * Jit(27, i), 300 + i * 9, true);
            for (int i = 0; i < 8; i++)
            {
                // A lump of slag settles.
                float at = L * Jit(28, i);
                Tone(b, at, 0.16f, 170f + 60f * Jit(29, i), 70f, 0.16f, 0.003f, 0.04f, Wave.Sine, 0f, 0f, true);
                Noise(b, at, 0.08f, 0.5f, 0.002f, 0.02f, 900f, 100f, 330 + i, 0.6f, true);
            }
            for (int i = 0; i < 10; i++)
            {
                // Hot iron ticks as it cools: the chains he came down on.
                float at = L * Jit(31, i);
                Tick(b, at, 0.10f, 350 + i, true);
                Tone(b, at, 0.12f, 1700f + 700f * Jit(32, i), 1700f + 700f * Jit(32, i), 0.02f, 0.0008f, 0.03f, Wave.Sine, 0f, 0f, true);
            }
            return b;
        }

        private static float[] KilnRest()
        {
            float L = RestLength[0];
            float[] b = Buf(L);
            // The fire is kept now: a low warm chord that breathes, and a few quiet embers.
            Sing(b, 98.0, 0.22, 4, 1.6, Lfo(2.0, 0.35, 0.0));
            Sing(b, 146.83, 0.15, 3, 1.7, Lfo(3.0, 0.4, 0.3));
            Sing(b, 196.0, 0.08, 2, 1.8, Lfo(2.0, 0.5, 0.6));
            Sing(b, 246.94, 0.09, 2, 1.8, Lfo(5.0, 0.6, 0.1));
            Air(b, 500f, 80f, 41, 0.7f, 0.10, Lfo(3.0, 0.5, 0.5));
            for (int i = 0; i < 16; i++) Crackle(b, L * Jit(42, i), 0.4f, 3, 0.10f, 400 + i * 5, true);
            return b;
        }

        // ------------------------------------------------------------------ The Hanging Choir: bells and glass

        private static readonly float[] ChoirBells = { 196f, 293.66f, 246.94f, 329.63f, 220f, 392f };

        private static float[] ChoirPull()
        {
            float L = PullLength[1];
            float[] b = Buf(L);
            // One bell for each phrase, six in a round; a glass answers each of them from higher up.
            for (int i = 0; i < 6; i++)
            {
                float at = 0.3f + i * (L / 6f) + 0.25f * Jit(51, i), hz = ChoirBells[i];
                Bell(b, at, hz, 0.32f, 2.0f, true);
                Rim(b, at + 1.15f, hz * 8f, 0.045f, 0.45f, true);
                Rim(b, at + 1.50f, hz * 6f, 0.030f, 0.40f, true);
            }
            // The six great bells turn: a slow hum under everything, and the wind that carries it.
            Sing(b, 98.0, 0.07, 3, 1.5, Lfo(3.0, 0.8, 0.0));
            Sing(b, 196.0, 0.04, 2, 1.5, Lfo(2.0, 0.8, 0.4));
            Air(b, 500f, 120f, 52, 0.5f, 0.11, Both(Lfo(2.0, 0.6, 0.1), Lfo(5.0, 0.5, 0.7)));
            return b;
        }

        private static float[] ChoirRoom()
        {
            float L = RoomLength[1];
            float[] b = Buf(L);
            float[] when = { 0.4f, 3.1f, 6.4f, 8.9f, 12.2f, 15.0f, 18.1f };
            int[] which = { 0, 3, 2, 5, 1, 4, 2 };
            for (int i = 0; i < when.Length; i++)
            {
                // Close to them every bell is two: the bell and its neighbour, a hair apart, so the note beats.
                float hz = ChoirBells[which[i]];
                Bell(b, when[i], hz, 0.26f, 2.4f, true);
                Bell(b, when[i] + 0.012f, hz * 1.003f, 0.12f, 2.0f, true);
                Rim(b, when[i] + 0.9f, hz * 8f, 0.06f, 0.5f, true);
                Rim(b, when[i] + 1.2f, hz * 12f, 0.03f, 0.35f, true);
            }
            // Glass that sings by itself, as a wet finger makes a rim sing.
            Sing(b, 1568.0, 0.020, 1, 1.0, Lfo(7.0, 1.0, 0.0));
            Sing(b, 2093.0, 0.014, 1, 1.0, Lfo(5.0, 1.0, 0.3));
            Sing(b, 2637.0, 0.008, 1, 1.0, Lfo(9.0, 1.0, 0.6));
            Sing(b, 3136.0, 0.006, 1, 1.0, Lfo(4.0, 1.0, 0.8));
            Sing(b, 98.0, 0.06, 3, 1.5, Lfo(3.0, 0.7, 0.2));
            // Wind at ninety metres over the canal.
            Air(b, 1500f, 350f, 61, 0.2f, 0.10, Both(Lfo(3.0, 0.7, 0.2), Lfo(8.0, 0.4, 0.5)));
            Air(b, 400f, 90f, 62, 0.6f, 0.08, Lfo(2.0, 0.6, 0.6));
            return b;
        }

        private static float[] ChoirRest()
        {
            float L = RestLength[1];
            float[] b = Buf(L);
            // The bells face the middle now and ring softly, two at a time.
            for (int i = 0; i < 6; i++)
            {
                float at = 0.5f + i * (L / 6f);
                Bell(b, at, ChoirBells[i % 3 * 2], 0.15f, 2.6f, true);
                Bell(b, at + 0.4f, ChoirBells[i % 3 * 2] * 1.4983f, 0.10f, 2.2f, true);
            }
            Sing(b, 784.0, 0.020, 1, 1.0, Lfo(3.0, 0.9, 0.0));
            Sing(b, 1174.66, 0.014, 1, 1.0, Lfo(4.0, 0.9, 0.4));
            Sing(b, 1568.0, 0.008, 1, 1.0, Lfo(5.0, 0.9, 0.7));
            Sing(b, 98.0, 0.12, 3, 1.6, Lfo(2.0, 0.4, 0.2));
            Sing(b, 146.83, 0.06, 2, 1.6, Lfo(3.0, 0.5, 0.5));
            Air(b, 600f, 150f, 71, 0.4f, 0.05, Lfo(2.0, 0.6, 0.3));
            return b;
        }

        // ------------------------------------------------------------------ The Tidegrave: a pull, a release, sand

        private static void TidePullOnce(float[] b, float at, float top, int seed)
        {
            // It draws in for five seconds while the note sinks, is cut off, and lets go as sand.
            Tone(b, at, 5.2f, top, top * 0.75f, 0.55f, 5.0f, 0f, Wave.Sine, 0f, 0f, true);
            Tone(b, at, 5.2f, top * 2f, top * 1.5f, 0.30f, 5.0f, 0f, Wave.Sine, 0f, 0f, true);
            Tone(b, at, 5.2f, top * 3f, top * 2.25f, 0.10f, 5.0f, 0f, Wave.Sine, 0f, 0f, true);
            Noise(b, at, 5.2f, 1.6f, 4.9f, 0.004f, 500f, 70f, seed, 0.8f, true);
            Stone(b, at + 5.45f, 196f, 0.30f, seed + 1, true);
            Tone(b, at + 5.45f, 0.5f, 98f, 46f, 0.40f, 0.003f, 0.14f, Wave.Sine, 0f, 0f, true);
            Noise(b, at + 5.45f, 2.9f, 1.3f, 0.06f, 0.9f, 1200f, 150f, seed + 2, 0.4f, true);
            Tone(b, at + 5.5f, 2.9f, top * 0.75f, top, 0.20f, 0.4f, 1.1f, Wave.Sine, 0f, 0f, true);
            Tone(b, at + 5.5f, 2.9f, top * 1.5f, top * 2f, 0.10f, 0.4f, 1.0f, Wave.Sine, 0f, 0f, true);
        }

        private static float[] TidePull()
        {
            float L = PullLength[2];
            float[] b = Buf(L);
            TidePullOnce(b, 0.2f, 98f, 81);
            TidePullOnce(b, 0.2f + L * 0.5f, 110f, 85);
            Sing(b, 49.0, 0.05, 2, 1.5, Lfo(2.0, 0.4, 0.0));
            Sing(b, 73.42, 0.08, 3, 1.4, Lfo(2.0, 0.5, 0.25));
            Sing(b, 146.83, 0.05, 2, 1.5, Lfo(4.0, 0.7, 0.5));
            // Sand that hangs in the air and hisses.
            Air(b, 1700f, 700f, 89, 0f, 0.035, Lfo(4.0, 0.6, 0.3));
            return b;
        }

        private static float[] TideRoom()
        {
            float L = RoomLength[2];
            float[] b = Buf(L);
            Sing(b, 36.71, 0.12, 3, 1.0, Lfo(2.0, 0.3, 0.0));
            Sing(b, 220.0, 0.03, 2, 1.5, Lfo(4.0, 0.8, 0.35));
            Sing(b, 73.42, 0.20, 4, 1.3, Lfo(2.0, 0.5, 0.3));
            Sing(b, 110.0, 0.10, 3, 1.4, Lfo(3.0, 0.7, 0.6));
            Sing(b, 146.83, 0.05, 2, 1.5, Lfo(5.0, 0.8, 0.1));
            for (int i = 0; i < 3; i++)
            {
                // The room folds in on itself every six seconds.
                float at = 1.0f + i * (L / 3f);
                Breath(b, at, 1.8f, 1.5f, 91 + i, true);
                Tone(b, at, 1.8f, 110f, 62f, 0.30f, 1.7f, 0.004f, Wave.Sine, 0f, 0f, true);
                Stone(b, at + 1.95f, 165f, 0.5f, 94 + i, true);
                Tone(b, at + 1.95f, 0.5f, 80f, 38f, 0.5f, 0.003f, 0.14f, Wave.Sine, 0f, 0f, true);
            }
            for (int i = 0; i < 9; i++)
            {
                // Stones fall upward, three at a time, each a step higher than the last.
                float at = 4.2f + (i / 3) * (L / 3f) + (i % 3) * (0.34f + 0.1f * Jit(97, i));
                Stone(b, at, 196f * (float)Math.Pow(1.26, i % 3), 0.20f - 0.03f * (i % 3), 98 + i, true);
            }
            Air(b, 1800f, 600f, 99, 0f, 0.05, Both(Lfo(7.0, 0.7, 0.1), Lfo(3.0, 0.4, 0.4)));
            return b;
        }

        private static float[] TideRest()
        {
            float L = RestLength[2];
            float[] b = Buf(L);
            // The sand lies still. Open fifths, low, swelling together like water at rest.
            Func<double, double> swell = Lfo(2.0, 0.5, 0.0);
            Sing(b, 73.42, 0.22, 3, 1.5, swell);
            Sing(b, 110.0, 0.16, 3, 1.5, swell);
            Sing(b, 164.81, 0.09, 2, 1.6, Lfo(2.0, 0.6, 0.15));
            Sing(b, 246.94, 0.05, 2, 1.6, Lfo(3.0, 0.7, 0.4));
            Air(b, 1500f, 500f, 101, 0f, 0.035, Lfo(3.0, 0.6, 0.2));
            return b;
        }

        // ------------------------------------------------------------------ Stormcage Spire: a caged storm, coils

        private static void Thunder(float[] b, float at, float loud, bool ring, int seed)
        {
            Noise(b, at, 0.25f, 1.6f * loud, 0.002f, 0.06f, 1800f, 300f, seed, 0f, true);
            Noise(b, at, 4.5f, 3.0f * loud, 0.03f, 1.3f, 260f, 45f, seed + 1, 0.8f, true);
            Tone(b, at, 1.5f, 62f, 38f, 0.55f * loud, 0.01f, 0.5f, Wave.Sine, 0f, 0f, true);
            for (int i = 0; i < 5; i++)
                Noise(b, at + 0.5f + 0.45f * i + 0.2f * Jit(seed, i), 0.9f, (1.5f - 0.22f * i) * loud, 0.04f, 0.25f, 220f, 50f, seed + 3 + i, 0.8f, true);
            if (!ring) return;
            // The iron tower rings after the blow: partials that are not in tune, the low ones last longest.
            float[] ratio = { 1f, 1.48f, 2.09f, 2.83f, 3.65f, 4.9f }, part = { 0.30f, 0.20f, 0.14f, 0.08f, 0.05f, 0.03f }, live = { 3.2f, 2.8f, 2.2f, 1.7f, 1.2f, 0.8f };
            for (int i = 0; i < ratio.Length; i++)
                Tone(b, at + 0.25f, live[i] * 3.2f, 146.83f * ratio[i], 146.83f * ratio[i], part[i] * loud, 0.004f, live[i], Wave.Sine, 0.35f + 0.1f * i, 0.0015f, true);
        }

        private static float[] CagePull()
        {
            float L = PullLength[3];
            float[] b = Buf(L);
            // Lightning takes the tower once in every twenty seconds, also in a clear sky; a far second one answers.
            Thunder(b, 2.0f, 0.6f, true, 111);
            Thunder(b, 12.6f, 0.22f, false, 121);
            // The coils never rest: a low hum that trembles twice a second.
            Sing(b, 98.0, 0.12, 8, 1.0, Lfo(2.0 * L, 0.25, 0.0));
            Sing(b, 196.0, 0.04, 3, 1.2, Lfo(3.0, 0.6, 0.3));
            for (int i = 0; i < 12; i++)
            {
                float at = L * Jit(131, i);
                Tear(b, at, 0.08f + 0.12f * Jit(132, i), 0.22f, 110f, 190f, 1400f, 0.004f, 0.05f, 140 + i, true);
            }
            Air(b, 350f, 90f, 133, 0.6f, 0.10, Both(Lfo(2.0, 0.6, 0.2), Lfo(5.0, 0.4, 0.5)));
            return b;
        }

        private static float[] CageRoom()
        {
            float L = RoomLength[3];
            float[] b = Buf(L);
            Sing(b, 98.0, 0.16, 14, 0.85, Lfo(2.0 * L, 0.3, 0.0));
            Sing(b, 146.83, 0.06, 6, 1.0, Lfo(3.0, 0.5, 0.2));
            for (int i = 0; i < 4; i++)
            {
                // A coil loads for three and a half seconds, chattering faster and faster, and lets go.
                float at = 0.6f + i * (L / 4f), end = at + 3.6f;
                Tear(b, at, 3.6f, 0.16f, 14f, 150f + 20f * i, 1500f, 3.4f, 0f, 151 + i, true);
                Tone(b, at, 3.6f, 196f, 392f, 0.03f, 3.4f, 0f, Wave.Saw, 30f, 0.02f, true);
                Snap(b, end, 0.9f, 155 + i, true);
                Snap(b, end + 0.03f, 0.5f, 159 + i, true);
                Snap(b, end + 0.075f, 0.35f, 163 + i, true);
                Tone(b, end, 0.12f, 2900f, 900f, 0.12f, 0.0006f, 0.03f, Wave.Saw, 0f, 0f, true);
                Tone(b, end, 0.16f, 170f, 70f, 0.30f, 0.001f, 0.04f, Wave.Sine, 0f, 0f, true);
                // The cage answers: iron bars ring in the two notes of Storm.
                Rim(b, end + 0.02f, 1174.66f, 0.05f, 0.25f, true);
                Rim(b, end + 0.05f, 1568f, 0.035f, 0.20f, true);
                Tone(b, end + 0.02f, 1.6f, 293.66f, 293.66f, 0.05f, 0.003f, 0.5f, Wave.Sine, 0f, 0f, true);
            }
            Air(b, 900f, 250f, 167, 0.3f, 0.09, Both(Lfo(3.0, 0.6, 0.1), Lfo(7.0, 0.4, 0.6)));
            return b;
        }

        private static float[] CageRest()
        {
            float L = RestLength[3];
            float[] b = Buf(L);
            // The engines run as they were built to: a clean hum in fifths, and now and then a small spark.
            Sing(b, 98.0, 0.18, 4, 1.5, Lfo(2.0, 0.3, 0.0));
            Sing(b, 146.83, 0.12, 3, 1.6, Lfo(3.0, 0.35, 0.3));
            Sing(b, 196.0, 0.06, 2, 1.7, Lfo(5.0, 0.4, 0.6));
            Sing(b, 587.33, 0.012, 1, 1.0, Lfo(3.0, 0.9, 0.2));
            Sing(b, 880.0, 0.008, 1, 1.0, Lfo(4.0, 0.9, 0.7));
            for (int i = 0; i < 14; i++) Snap(b, L * Jit(171, i), 0.05f, 172 + i, true);
            Air(b, 400f, 100f, 173, 0.5f, 0.04, Lfo(2.0, 0.5, 0.4));
            return b;
        }

        // ------------------------------------------------------------------ Rimehollow: thin cold air, ice that sings

        /// <summary>The song of thick ice: a note that falls from high to low in a quarter of a second, and its echoes across the fall.</summary>
        private static void IceSong(float[] b, float at, float top, float loud, float space)
        {
            for (int e = 0; e < 3; e++)
            {
                float t = at + e * space * (1f + 0.3f * e), a = loud * (e == 0 ? 1f : e == 1 ? 0.42f : 0.2f);
                Tone(b, t, 0.34f, top, top * 0.22f, a, 0.002f, 0.10f, Wave.Sine, 0f, 0f, true);
                Tone(b, t, 0.20f, top * 1.5f, top * 0.4f, a * 0.3f, 0.002f, 0.05f, Wave.Sine, 0f, 0f, true);
            }
        }

        private static float[] RimePull()
        {
            float L = PullLength[4];
            float[] b = Buf(L);
            // Thin wind, and where it finds a crack it whistles.
            Air(b, 2400f, 500f, 181, 0f, 0.07, Both(Lfo(3.0, 0.7, 0.0), Lfo(7.0, 0.5, 0.3)));
            Whistle(b, 1174.66, 25.0, 182, 0.035, Both(Lfo(4.0, 1.0, 0.1), Lfo(4.0, 1.0, 0.1)));
            Whistle(b, 880.0, 20.0, 183, 0.03, Both(Lfo(3.0, 1.0, 0.55), Lfo(3.0, 1.0, 0.55)));
            Air(b, 300f, 80f, 184, 0.6f, 0.13, Lfo(2.0, 0.6, 0.4));
            // The fall groans as it moves: this is what carries over the snow.
            float[] when = { 1.5f, 6.4f, 10.8f, 15.6f }, top = { 110f, 146.83f, 98f, 130.81f };
            for (int i = 0; i < when.Length; i++)
            {
                Tone(b, when[i], 2.0f, top[i], top[i] * 0.84f, 0.34f, 0.5f, 0.8f, Wave.Sine, 6f, 0.03f, true);
                Tone(b, when[i], 2.0f, top[i] * 2f, top[i] * 1.68f, 0.14f, 0.5f, 0.7f, Wave.Triangle, 6f, 0.03f, true);
                Tone(b, when[i], 2.0f, top[i] * 3f, top[i] * 2.52f, 0.05f, 0.5f, 0.6f, Wave.Sine, 6f, 0.03f, true);
            }
            for (int i = 0; i < 7; i++) IceSong(b, L * (i + 0.6f * Jit(185, i)) / 7f, 2100f + 900f * Jit(186, i), 0.13f, 0.19f);
            // One warm thing under all of it: the fire inside the ice.
            Sing(b, 98.0, 0.06, 3, 1.5, Lfo(2.0, 0.5, 0.7));
            return b;
        }

        private static float[] RimeRoom()
        {
            float L = RoomLength[4];
            float[] b = Buf(L);
            // The hearth that is still alive in here.
            Air(b, 350f, 60f, 191, 0.8f, 0.24, Lfo(5.0, 0.25, 0.1));
            Sing(b, 98.0, 0.07, 3, 1.5, Lfo(3.0, 0.4, 0.3));
            for (int i = 0; i < 40; i++) Crackle(b, L * Jit(192, i), 0.5f, 4, 0.20f + 0.15f * Jit(193, i), 500 + i * 9, true);
            // Melt water: each drop is a short note that rises, with its own small echo from the ice.
            for (int i = 0; i < 16; i++)
            {
                float at = L * Jit(194, i), hz = 1300f + 700f * Jit(195, i);
                Tone(b, at, 0.035f, hz, hz * 1.5f, 0.06f, 0.001f, 0.012f, Wave.Sine, 0f, 0f, true);
                Tone(b, at + 0.11f, 0.03f, hz, hz * 1.5f, 0.02f, 0.001f, 0.01f, Wave.Sine, 0f, 0f, true);
            }
            for (int i = 0; i < 5; i++) IceSong(b, L * (i + 0.5f * Jit(196, i)) / 5f, 1900f + 900f * Jit(197, i), 0.12f, 0.24f);
            Sing(b, 2093.0, 0.006, 1, 1.0, Lfo(5.0, 1.0, 0.2));
            Sing(b, 3136.0, 0.004, 1, 1.0, Lfo(7.0, 1.0, 0.6));
            Air(b, 3000f, 900f, 198, 0f, 0.03, Lfo(4.0, 0.6, 0.5));
            Tone(b, 7.5f, 2.2f, 98f, 82f, 0.22f, 0.6f, 0.8f, Wave.Sine, 5f, 0.03f, true);
            Tone(b, 17.0f, 2.2f, 123.47f, 104f, 0.18f, 0.6f, 0.8f, Wave.Sine, 5f, 0.03f, true);
            return b;
        }

        private static float[] RimeRest()
        {
            float L = RestLength[4];
            float[] b = Buf(L);
            Air(b, 400f, 70f, 201, 0.8f, 0.14, Lfo(3.0, 0.3, 0.2));
            for (int i = 0; i < 24; i++) Crackle(b, L * Jit(202, i), 0.5f, 3, 0.16f, 600 + i * 7, true);
            Sing(b, 98.0, 0.16, 4, 1.6, Lfo(2.0, 0.35, 0.0));
            Sing(b, 146.83, 0.10, 3, 1.7, Lfo(3.0, 0.4, 0.3));
            Sing(b, 246.94, 0.06, 2, 1.8, Lfo(2.0, 0.5, 0.6));
            // The ice only chimes now.
            float[] chime = { 1174.66f, 1568f, 1975.5f, 2637f, 1568f, 1174.66f, 1975.5f, 2349.3f };
            for (int i = 0; i < chime.Length; i++) Rim(b, L * (i + 0.7f * Jit(203, i)) / chime.Length, chime[i], 0.035f, 0.5f, true);
            return b;
        }

        // ------------------------------------------------------------------ The Veilwell: all four in one slow chord

        private static void WellVoices(float[] b, float L, double all, Func<double, double> ember, Func<double, double> storm, Func<double, double> hollow, Func<double, double> glass, int seed)
        {
            // Void holds the ground, Ember the warm middle, Storm trembles above it, Glass sings on top.
            Sing(b, 98.0, 0.26 * all, 2, 1.6, hollow);
            Sing(b, 73.42, 0.14 * all, 2, 1.6, hollow);
            Sing(b, 146.83, 0.24 * all, 6, 1.2, ember);
            Sing(b, 246.94, 0.14 * all, 4, 1.4, ember);
            Sing(b, 220.0, 0.12 * all, 10, 0.9, Both(storm, Lfo(6.0 * L, 0.35, 0.0)));
            Sing(b, 440.0, 0.08 * all, 2, 1.2, storm);
            Sing(b, 587.33, 0.10 * all, 1, 1.0, Both(glass, Lfo(9.0, 0.5, 0.2)));
            Sing(b, 783.99, 0.08 * all, 1, 1.0, Both(glass, Lfo(7.0, 0.5, 0.6)));
            Sing(b, 1174.66, 0.035 * all, 1, 1.0, Both(glass, Lfo(11.0, 0.6, 0.4)));
            for (int i = 0; i < 40; i++)
            {
                // The small grains of each family, only while its voice is up.
                float at = L * Jit(seed, i);
                double x = at / L;
                int f = i & 3;
                double up = f == 0 ? ember(x) : f == 1 ? storm(x) : f == 2 ? hollow(x) : glass(x);
                if (up < 0.45) continue;
                float loud = (float)(up * all);
                if (f == 0) Crackle(b, at, 0.4f, 4, 0.30f * loud, seed + 10 + i, true);
                else if (f == 1) { Snap(b, at, 0.25f * loud, seed + 10 + i, true); Tear(b, at + 0.004f, 0.06f, 0.14f * loud, 150f, 200f, 1600f, 0.001f, 0.02f, seed + 60 + i, true); }
                else if (f == 2) Stone(b, at, 147f + 50f * Jit(seed + 1, i), 0.16f * loud, seed + 10 + i, true);
                else Rim(b, at, Step(10 + i % 5), 0.06f * loud, 0.3f, true);
            }
        }

        private static float[] WellPull()
        {
            float L = PullLength[5];
            float[] b = Buf(L);
            // Each voice comes up in its turn and hands on to the next, so the chord is always two of the four.
            WellVoices(b, L, 1.0,
                x => 0.06 + Bump(x, 0.375, 0.22, 0.26), x => 0.05 + Bump(x, 0.625, 0.22, 0.26),
                x => 0.20 + Bump(x, 0.125, 0.22, 0.26), x => 0.05 + Bump(x, 0.875, 0.22, 0.26), 211);
            Sing(b, 49.0, 0.08, 2, 1.5, null);
            Air(b, 400f, 100f, 212, 0.5f, 0.07, Both(Lfo(2.0, 0.6, 0.3), Lfo(5.0, 0.4, 0.1)));
            return b;
        }

        private static float[] WellRoom()
        {
            float L = RoomLength[5];
            float[] b = Buf(L);
            // Inside the ring all four sound together, and the balance wanders.
            WellVoices(b, L, 0.8, Lfo(3.0, 0.6, 0.0), Lfo(4.0, 0.7, 0.3), Lfo(2.0, 0.4, 0.5), Lfo(5.0, 0.7, 0.7), 221);
            Sing(b, 49.0, 0.10, 2, 1.5, Lfo(2.0, 0.3, 0.1));
            Air(b, 700f, 150f, 222, 0.4f, 0.06, Lfo(3.0, 0.6, 0.4));
            // Motes rain upward: small notes that climb the scale.
            for (int i = 0; i < 18; i++)
            {
                float at = L * (i + 0.6f * Jit(223, i)) / 18f;
                Rim(b, at, Step(10 + i % 6), 0.02f, 0.3f, true);
            }
            return b;
        }

        private static float[] WellRest()
        {
            float L = RestLength[5];
            float[] b = Buf(L);
            // One chord, at peace: G, D, G, B, A, D.
            Sing(b, 98.0, 0.20, 3, 1.6, Lfo(2.0, 0.35, 0.0));
            Sing(b, 146.83, 0.13, 3, 1.6, Lfo(2.0, 0.4, 0.2));
            Sing(b, 196.0, 0.08, 2, 1.7, Lfo(3.0, 0.4, 0.4));
            Sing(b, 246.94, 0.07, 2, 1.7, Lfo(3.0, 0.5, 0.6));
            Sing(b, 440.0, 0.025, 1, 1.0, Lfo(4.0, 0.8, 0.1));
            Sing(b, 587.33, 0.02, 1, 1.0, Lfo(5.0, 0.8, 0.5));
            Air(b, 500f, 120f, 231, 0.5f, 0.04, Lfo(2.0, 0.5, 0.3));
            return b;
        }
    }
}
