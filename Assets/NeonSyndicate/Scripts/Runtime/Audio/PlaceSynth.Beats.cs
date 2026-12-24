using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The beats of a visit to a hidden place, each in the voice of that place: the storm that grounds him and its
    /// warning, the gate, a lock of the wheel answered right or wrong, the hall solved, the breach room shutting, the
    /// guardian waking and gone, the shrine, the Artifact rising (three seconds up, the bloom exactly on the third),
    /// and the place done.
    /// </summary>
    public static partial class PlaceSynth
    {
        /// <summary>The family that sings note number i of a place: its own, and at the Veilwell each of the four in turn.</summary>
        private static int NoteFamily(int place, int i) { return place == 5 ? i & 3 : PlaceFamily(place); }

        /// <summary>One note of a place. Rimehollow is Ember under ice, so each of its notes carries a splinter of ice.</summary>
        private static void Note(float[] b, int place, int i, float at, int step, float loud, float seconds, int seed)
        {
            float hz = Step(step);
            Voice(b, NoteFamily(place, i), at, hz, loud, seconds, seed + i * 13);
            if (place == 4) Splinter(b, at + 0.012f, Math.Min(9000f, hz * 8f), loud * 0.25f);
        }

        /// <summary>The burst of a family, as large as power says (0 to 1): what happens when something of that family arrives.</summary>
        private static void Burst(float[] b, int family, float at, float power, int seed)
        {
            switch (family & 3)
            {
                case 0:
                    Noise(b, at, 0.5f, 1.4f * power, 0.02f, 0.14f, 1300f, 100f, seed, 0.7f);
                    Tone(b, at, 0.45f, 80f, 150f, 0.14f * power, 0.12f, 0.12f, Wave.Saw);
                    Crackle(b, at + 0.04f, 0.9f, 12, 0.5f * power, seed + 1);
                    break;
                case 1:
                    Snap(b, at, 1.0f * power, seed);
                    Snap(b, at + 0.03f, 0.7f * power, seed + 1);
                    Snap(b, at + 0.075f, 0.5f * power, seed + 2);
                    Tear(b, at + 0.004f, 0.30f, 0.5f * power, 95f, 60f, 1300f, 0.001f, 0.09f, seed + 3);
                    Tone(b, at, 0.26f, 3300f, 700f, 0.18f * power, 0.0006f, 0.06f, Wave.Saw, 90f, 0.08f);
                    Noise(b, at + 0.01f, 0.5f, 0.12f * power, 0.003f, 0.12f, 0f, 5000f, seed + 4);
                    break;
                case 2:
                    for (int i = 0; i < 4; i++) Stone(b, at + 0.13f * i + 0.03f * Jit(seed, i), 330f - 30f * i, (0.9f - 0.2f * i) * power, seed + 1 + i);
                    Noise(b, at, 0.45f, 0.8f * power, 0.003f, 0.14f, 450f, 50f, seed + 6, 0.8f);
                    break;
                default:
                    Tick(b, at, 0.5f * power, seed);
                    Rim(b, at, 1568f, 0.42f * power, 0.10f);
                    Rim(b, at + 0.01f, 2349.3f, 0.36f * power, 0.09f);
                    Rim(b, at + 0.025f, 3136f, 0.26f * power, 0.08f);
                    for (int i = 0; i < 12; i++) Splinter(b, at + 0.06f + 0.6f * (i + Jit(seed, i)) / 12f, 3600f + 3800f * Jit(seed + 1, i), (0.22f - 0.014f * i) * power);
                    break;
            }
        }

        private static float[] MakeBeat(PlaceClip c, int place)
        {
            int family = PlaceFamily(place), seed = 2000 + place * 97 + (int)c * 31;
            float[] b = Buf(Seconds(c, place));
            float level = -24f, fadeOut = 0.02f;
            switch (c)
            {
                case PlaceClip.StormTakes:
                    // The storm takes his wings. Soft on purpose: he is set down, not struck.
                    Noise(b, 0f, 0.05f, 0.5f, 0.002f, 0.015f, 3000f, 800f, seed);
                    Tone(b, 0.02f, 0.6f, 523.25f, 174.61f, 0.30f, 0.03f, 0.22f, Wave.Sine);
                    Tone(b, 0.02f, 0.6f, 261.63f, 87.31f, 0.18f, 0.03f, 0.22f, Wave.Triangle);
                    {
                        float[] air = new float[b.Length];
                        Noise(air, 0f, 1.0f, 1.4f, 0.08f, 0.32f, 0f, 200f, seed + 1, 0.3f);
                        Sweep(air, 0f, 1.0f, 3000f, 300f);
                        for (int i = 0; i < b.Length; i++) b[i] += air[i];
                    }
                    Tone(b, 0.62f, 0.35f, 88f, 46f, 0.40f, 0.006f, 0.10f, Wave.Sine);
                    for (int i = 0; i < 7; i++) Splinter(b, 0.05f + 0.7f * (i + Jit(seed + 2, i)) / 7f, 3200f - 220f * i, 0.07f);
                    level = -26f;
                    break;
                case PlaceClip.StormWarn:
                    // The same note twice, each leaning upward: a question. Shards hiss around it.
                    for (int i = 0; i < 2; i++)
                    {
                        Tone(b, 0.19f * i, 0.32f, 440f, 452f, 0.42f - 0.06f * i, 0.012f, 0.09f, Wave.Triangle);
                        Tone(b, 0.19f * i, 0.24f, 880f, 904f, 0.08f, 0.01f, 0.06f, Wave.Sine);
                    }
                    Noise(b, 0f, 0.8f, 0.10f, 0.2f, 0.25f, 0f, 2800f, seed);
                    Noise(b, 0f, 0.9f, 0.15f, 0.3f, 0.3f, 320f, 90f, seed + 1, 0.6f);
                    for (int i = 0; i < 5; i++) Splinter(b, 0.1f + 0.6f * (i + Jit(seed + 2, i)) / 5f, 2600f + 1500f * Jit(seed + 3, i), 0.05f);
                    level = -27f;
                    break;
                case PlaceClip.Gate:
                    // The latch falls, stone drags over stone, it comes to rest, and the place answers with two notes.
                    Noise(b, 0f, 0.09f, 1.0f, 0.001f, 0.02f, 1100f, 60f, seed, 0.5f);
                    Tone(b, 0f, 0.25f, 95f, 50f, 0.6f, 0.002f, 0.07f, Wave.Sine);
                    Noise(b, 0.12f, 1.25f, 1.1f, 0.3f, 0.9f, 480f, 60f, seed + 1, 0.9f);
                    Tone(b, 0.12f, 1.2f, 52f, 44f, 0.30f, 0.3f, 0.6f, Wave.Triangle);
                    for (int i = 0; i < 14; i++)
                        Noise(b, 0.16f + 1.1f * (i + Jit(seed + 2, i)) / 14f, 0.05f, 1.3f, 0.004f, 0.014f, 1300f, 150f, seed + 3 + i, 0.4f);
                    Tone(b, 1.35f, 0.3f, 80f, 42f, 0.5f, 0.002f, 0.08f, Wave.Sine);
                    Noise(b, 1.35f, 0.12f, 0.6f, 0.002f, 0.03f, 700f, 50f, seed + 20, 0.6f);
                    Note(b, place, 0, 1.40f, 0, 0.36f, 0.6f, seed + 30);
                    Note(b, place, 1, 1.47f, 3, 0.28f, 0.55f, seed + 30);
                    level = -22.5f;
                    break;
                case PlaceClip.WheelRight:
                    // A lock takes the blow: a clack, and a fifth that climbs.
                    Tick(b, 0f, 0.5f, seed);
                    Tone(b, 0f, 0.05f, 900f, 500f, 0.2f, 0.0008f, 0.012f, Wave.Sine);
                    Note(b, place, 0, 0.02f, 0, 0.34f, 0.30f, seed + 1);
                    Note(b, place, 0, 0.13f, 3, 0.30f, 0.44f, seed + 2);
                    level = -24f;
                    break;
                case PlaceClip.WheelWrong:
                    // Not this one. A dull knock on stone and a short hum that sinks one step: no buzz, no sting.
                    Noise(b, 0f, 0.07f, 0.8f, 0.002f, 0.02f, 700f, 60f, seed, 0.6f);
                    Tone(b, 0f, 0.2f, 150f, 110f, 0.3f, 0.003f, 0.06f, Wave.Sine);
                    Tone(b, 0.03f, 0.38f, 220f, 196f, 0.30f, 0.02f, 0.12f, Wave.Triangle);
                    LowPass(b, 1500f);
                    level = -27f;
                    break;
                case PlaceClip.WheelSolved:
                    // The notes of the locks run up the scale, become one chord, and the door behind them lets go.
                    for (int i = 0; i < 6; i++) Note(b, place, i, 0.11f * i, i, 0.20f + 0.02f * i, 0.7f, seed);
                    {
                        int[] chord = { 0, 2, 3, 5, 7 };
                        for (int i = 0; i < chord.Length; i++) Note(b, place, i, 0.70f + 0.012f * i, chord[i], 0.18f, 1.6f, seed + 50);
                    }
                    Tone(b, 0.70f, 0.5f, 98f, 49f, 0.35f, 0.004f, 0.16f, Wave.Sine);
                    Noise(b, 0.75f, 1.4f, 0.6f, 0.1f, 0.5f, 400f, 60f, seed + 60, 0.9f);
                    if (family != 2) Noise(b, 0.70f, 1.5f, 0.05f, 0.3f, 0.6f, 0f, 4000f, seed + 61);
                    Hall(b, 0.25f, 1.4f);
                    level = -21.5f;
                    fadeOut = 0.15f;
                    break;
                case PlaceClip.BreachRoom:
                    // Two doors fall shut behind him. Then the torn chord of a breach climbs out of the floor.
                    for (int i = 0; i < 2; i++)
                    {
                        float at = 0.28f * i, loud = 1f - 0.2f * i;
                        Noise(b, at, 0.18f, 1.3f * loud, 0.001f, 0.04f, 1400f, 60f, seed + i, 0.5f);
                        Tone(b, at, 0.4f, 70f - 8f * i, 36f, 0.9f * loud, 0.002f, 0.11f, Wave.Sine);
                    }
                    {
                        float[] chord = new float[b.Length];
                        Tone(chord, 0.5f, 1.85f, 55f, 55f, 0.40f, 1.5f, 0f, Wave.Saw, 0.23f, 0.012f);
                        Tone(chord, 0.5f, 1.85f, 82.4f, 82.4f, 0.26f, 1.5f, 0f, Wave.Saw, 0.31f, 0.010f);
                        Tone(chord, 0.5f, 1.85f, 116.5f, 117.3f, 0.18f, 1.5f, 0f, Wave.Triangle, 0.17f, 0.02f);
                        Tone(chord, 0.5f, 1.85f, 110f, 110f, 0.12f, 1.5f, 0f, Wave.Saw, 0.19f, 0.012f);
                        LowPass(chord, 1100f);
                        for (int i = 0; i < b.Length; i++) b[i] += chord[i];
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float at = 0.6f + 1.6f * (float)Math.Sqrt((i + Jit(seed + 5, i)) / 10f);
                        Noise(b, at, 0.05f, 0.14f + 0.02f * i, 0.002f, 0.012f, 2600f, 500f, seed + 10 + i, 0.2f);
                    }
                    level = -21.5f;
                    fadeOut = 0.12f;
                    break;
                case PlaceClip.Wakes:
                    // A horn out of the stone that takes 0.6 seconds to open (his name stands then), with the family on top.
                    {
                        float[] dark = new float[b.Length], bright = new float[b.Length];
                        float[] hz = { 49f, 98f, 98.6f, 146.83f };
                        for (int i = 0; i < hz.Length; i++)
                        {
                            Tone(dark, 0f, 2.5f, hz[i], hz[i], 0.30f, 0.6f, 1.1f, Wave.Saw, 4.5f, 0.004f);
                            Tone(bright, 0f, 2.5f, hz[i] * 2f, hz[i] * 2f, 0.14f, 0.9f, 0.8f, Wave.Saw, 4.5f, 0.004f);
                        }
                        LowPass(dark, 320f);
                        LowPass(bright, 2000f);
                        for (int i = 0; i < b.Length; i++) b[i] += dark[i] * 1.3f + bright[i] * 1.5f;
                    }
                    Tone(b, 0.6f, 0.7f, 110f, 34f, 0.5f, 0.003f, 0.2f, Wave.Sine);
                    if (place == 5) for (int f = 0; f < 4; f++) Burst(b, f, 0.6f + 0.09f * f, 0.3f, seed + 10 * f);
                    else Burst(b, family, 0.6f, 0.55f, seed);
                    Hall(b, 0.2f, 1.2f);
                    level = -21.5f;
                    fadeOut = 0.2f;
                    break;
                case PlaceClip.Falls:
                    // He is gone and the room breathes out: a chord that leans, then stands straight.
                    {
                        int[] lean = { 0, 1, 3 }, straight = { 0, 2, 3 };
                        for (int i = 0; i < 3; i++)
                        {
                            Tone(b, 0f, 1.0f, Step(lean[i]), Step(lean[i]), 0.2f, 0.25f, 0.4f, Wave.Triangle);
                            Tone(b, 0.75f, 1.2f, Step(straight[i]), Step(straight[i]), 0.2f, 0.25f, 0.45f, Wave.Triangle);
                        }
                    }
                    Noise(b, 0f, 1.6f, 0.5f, 0.4f, 0.5f, 1200f, 200f, seed, 0.4f);
                    Note(b, place, 0, 0.95f, 5, 0.2f, 0.9f, seed + 1);
                    Tone(b, 0f, 1.9f, 98f, 98f, 0.12f, 0.3f, 0.7f, Wave.Sine);
                    level = -25f;
                    fadeOut = 0.2f;
                    break;
                case PlaceClip.Shrine:
                    // A light slab slides away. One high note is held behind it, with a halo.
                    Noise(b, 0f, 0.8f, 0.7f, 0.15f, 0.35f, 700f, 80f, seed, 0.8f);
                    Tone(b, 0f, 0.8f, 62f, 55f, 0.2f, 0.2f, 0.3f, Wave.Triangle);
                    Note(b, place, 0, 0.5f, 8, 0.30f, 1.4f, seed + 1);
                    Tone(b, 0.5f, 1.6f, 783.99f, 783.99f, 0.08f, 0.5f, 0.8f, Wave.Sine, 5f, 0.004f);
                    Tone(b, 0.5f, 1.6f, 1174.66f, 1174.66f, 0.06f, 0.5f, 0.7f, Wave.Sine, 5f, 0.004f);
                    Hall(b, 0.3f, 1.6f);
                    level = -25f;
                    fadeOut = 0.25f;
                    break;
                case PlaceClip.Rise:
                    Rise(b, place, seed);
                    level = -21.5f;
                    fadeOut = 0.4f;
                    break;
                default:
                    // The storm dies: wind that loses its edge, shards that settle, and under them a chord with nothing left to fear.
                    {
                        float[] wind = new float[b.Length];
                        Noise(wind, 0f, 2.8f, 1.2f, 0.05f, 1.0f, 0f, 150f, seed, 0.4f);
                        Sweep(wind, 0f, 2.8f, 2500f, 200f);
                        for (int i = 0; i < b.Length; i++) b[i] += wind[i];
                    }
                    for (int i = 0; i < 10; i++) Splinter(b, 0.1f + 2.2f * (float)Math.Pow((i + Jit(seed + 1, i)) / 10f, 1.6), 3400f - 200f * i, 0.09f - 0.006f * i);
                    {
                        float[] hz = { 98f, 146.83f, 196f, 246.94f, 293.66f };
                        for (int i = 0; i < hz.Length; i++) Tone(b, 1.5f, 3.0f, hz[i], hz[i], 0.20f, 0.8f, 1.2f, i < 2 ? Wave.Triangle : Wave.Sine);
                    }
                    Note(b, place, 0, 2.3f, 5, 0.26f, 1.4f, seed + 2);
                    Note(b, place, 1, 2.75f, 7, 0.24f, 1.5f, seed + 2);
                    Bell(b, 3.15f, 392f, 0.10f, 0.9f);
                    Hall(b, 0.3f, 2.0f);
                    level = -23f;
                    fadeOut = 0.5f;
                    break;
            }
            if (family == 2 && place != 5 && c != PlaceClip.StormTakes && c != PlaceClip.StormWarn) LowPass(b, c == PlaceClip.Rise || c == PlaceClip.Done ? 2600f : 1900f);
            Finish(b, level, 0.003f, fadeOut);
            return b;
        }

        /// <summary>
        /// The Artifact rises. Three seconds: the ground hums up an octave, a chord opens like a door, the notes of the
        /// place climb faster and faster, one held breath, and on the third second everything it is rings at once.
        /// </summary>
        private static void Rise(float[] b, int place, int seed)
        {
            int family = PlaceFamily(place);
            float top = RiseAt;
            Tone(b, 0f, top, 49f, 98f, 0.3f, top - 0.1f, 0f, Wave.Sine);
            Tone(b, 0f, top, 98f, 196f, 0.16f, top - 0.1f, 0f, Wave.Triangle);
            {
                float[] pad = new float[b.Length];
                float[] hz = { 196f, 293.66f, 440f, 493.88f, 587.33f };
                for (int i = 0; i < hz.Length; i++)
                {
                    Tone(pad, 0f, top, hz[i], hz[i], 0.12f, top - 0.2f, 0f, Wave.Saw, 5f, 0.003f);
                    Tone(pad, 0f, top, hz[i] * 1.004f, hz[i] * 1.004f, 0.10f, top - 0.2f, 0f, Wave.Saw, 4.3f, 0.003f);
                }
                Sweep(pad, 0f, top, 250f, family == 2 ? 1800f : 5000f);
                for (int i = 0; i < b.Length; i++) b[i] += pad[i];
            }
            Noise(b, 0f, top, 0.16f, top - 0.1f, 0f, family == 2 ? 1500f : 0f, family == 2 ? 300f : 2200f, seed);
            // The climb: every gap is shorter than the one before.
            float at = 0.15f, gap = 0.38f;
            for (int i = 0; at < top - 0.14f; i++)
            {
                int step = i < 15 ? i : 10 + i % 5;
                Note(b, place, i, at, step, 0.10f + 0.16f * at / top, 0.5f, seed + 3);
                at += gap;
                gap = Math.Max(0.07f, gap * 0.88f);
            }
            Hush(b, top - 0.10f, top - 0.012f, 0.12f);
            // The bloom.
            float[] ring = { 98f, 196f, 293.66f, 392f, 493.88f, 587.33f, 783.99f, 880f, 1174.66f, 1568f };
            for (int i = 0; i < ring.Length; i++) Bell(b, top + 0.004f * i, ring[i], i < 8 ? 0.17f : 0.10f, 0.85f);
            Tone(b, top, 0.8f, 98f, 40f, 0.5f, 0.003f, 0.22f, Wave.Sine);
            // A breath of bright air on the bloom, like light let into a room (Void lets none in).
            if (family != 2 || place == 5) Noise(b, top, 1.4f, 0.16f, 0.004f, 0.35f, 0f, 3200f, seed + 8);
            if (place == 5) for (int f = 0; f < 4; f++) Burst(b, f, top + 0.05f * f, 0.45f, seed + 10 * f);
            else Burst(b, family, top, 0.8f, seed + 5);
            if (place == 4) Burst(b, 3, top + 0.03f, 0.4f, seed + 6);
            for (int i = 0; i < 20; i++)
            {
                // What is left of the light comes down as a shower, each piece lower than the last.
                float when = top + 0.08f + 1.5f * (float)Math.Pow((i + Jit(seed + 7, i)) / 20f, 1.3);
                if (family == 2 && place != 5) Stone(b, when, 392f - 10f * i, 0.16f - 0.006f * i, seed + 40 + i);
                else Splinter(b, when, 6800f - 200f * i, 0.16f - 0.006f * i);
            }
            Tone(b, top, 2.2f, 783.99f, 783.99f, 0.05f, 0.3f, 1.0f, Wave.Sine, 4.5f, 0.004f);
            Tone(b, top, 2.2f, 1174.66f, 1174.66f, 0.035f, 0.3f, 0.9f, Wave.Sine, 4.5f, 0.004f);
            Hall(b, 0.35f, 2.2f);
        }
    }
}
