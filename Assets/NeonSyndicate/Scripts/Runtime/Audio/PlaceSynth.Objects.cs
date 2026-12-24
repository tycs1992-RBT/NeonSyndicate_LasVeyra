using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the things a gauntlet opens, wakes, breaks or grows (six deeds, each in the voice of the four
    /// families), the five kinds of matter those things are made of, the moments of a guardian, and two moments of a
    /// breach that had no sound.
    /// </summary>
    public static partial class PlaceSynth
    {
        /// <summary>An opening takes this long; the answer of the crystal falls on its end.</summary>
        public const float OpenAt = 0.6f;

        /// <summary>The three notes a stele speaks in each family (steps of the scale).</summary>
        private static readonly int[] ReadMotif = { 0, 2, 3, 1, 3, 5, 3, 2, 0, 5, 3, 6 };

        private static float[] MakeObject(PlaceClip c, int family)
        {
            int seed = 4000 + family * 211 + (int)c * 17;
            float[] b = Buf(Seconds(c, family));
            float level = -24f, fadeOut = 0.02f;
            switch (c)
            {
                case PlaceClip.ObjOpen:
                    Open(b, family, seed);
                    level = -22.5f;
                    fadeOut = 0.08f;
                    break;
                case PlaceClip.ObjRefuse:
                    // The knock is the same for all four: he learns it once. After it, very quietly, the family it wants.
                    Noise(b, 0f, 0.05f, 1.0f, 0.001f, 0.012f, 900f, 70f, 4001, 0.5f);
                    Tone(b, 0f, 0.12f, 150f, 85f, 0.6f, 0.002f, 0.035f, Wave.Sine);
                    Tone(b, 0f, 0.06f, 310f, 240f, 0.12f, 0.001f, 0.015f, Wave.Sine);
                    Sign(b, family, 0.14f, 0.40f, seed);
                    level = -26f;
                    break;
                case PlaceClip.ObjDig:
                case PlaceClip.ObjDig2:
                    Pick(b, seed);
                    Voice(b, family, 0.012f, Step(c == PlaceClip.ObjDig ? 5 : 6), 0.30f, 0.22f, seed + 3);
                    break;
                case PlaceClip.ObjDigLast:
                    // The third blow frees it: three notes up, and the pieces roll off.
                    Pick(b, seed);
                    Voice(b, family, 0.012f, Step(5), 0.28f, 0.3f, seed + 3);
                    Voice(b, family, 0.085f, Step(7), 0.28f, 0.35f, seed + 4);
                    Voice(b, family, 0.16f, Step(8), 0.30f, 0.45f, seed + 5);
                    Tone(b, 0f, 0.2f, 130f, 60f, 0.3f, 0.002f, 0.05f, Wave.Sine);
                    for (int i = 0; i < 5; i++) Piece(b, family, 0.2f + 0.35f * (i + Jit(seed, i)) / 5f, 0.16f - 0.02f * i, seed + 10 + i);
                    level = -22.5f;
                    fadeOut = 0.05f;
                    break;
                case PlaceClip.ObjBreak:
                case PlaceClip.ObjBreak2:
                case PlaceClip.ObjBreak3:
                    {
                        // An urn bursts: the crack, the sherds, and one small note of what was inside.
                        int v = c - PlaceClip.ObjBreak;
                        float p = v == 0 ? 1f : v == 1 ? 0.93f : 1.08f;
                        Noise(b, 0f, 0.05f, 1.0f, 0.0008f, 0.014f, 3200f * p, 350f, seed, 0.2f);
                        Tone(b, 0f, 0.14f, 260f * p, 110f * p, 0.4f, 0.002f, 0.04f, Wave.Sine);
                        for (int i = 0; i < 5 + v; i++)
                        {
                            float at = 0.03f + 0.3f * (i + Jit(seed, i)) / (5 + v), hz = (320f + 560f * Jit(seed + 1, i)) * p;
                            Tone(b, at, 0.06f, hz, hz * 0.6f, 0.26f - 0.03f * i, 0.002f, 0.02f, Wave.Sine);
                            Noise(b, at, 0.03f, 0.35f - 0.04f * i, 0.001f, 0.009f, 0f, 800f, seed + 20 + i);
                        }
                        Piece(b, family, 0.06f, 0.20f, seed + 30);
                        Piece(b, family, 0.19f, 0.12f, seed + 31);
                        Voice(b, family, 0.10f, Step(8 + v), 0.13f, 0.3f, seed + 32);
                        level = -23.5f;
                    }
                    break;
                case PlaceClip.ObjRead:
                    // The stone wakes with a low hum and says three notes.
                    Tone(b, 0f, 1.45f, 98f, 98f, 0.12f, 0.5f, 0.6f, Wave.Sine);
                    Tone(b, 0f, 1.45f, 146.83f, 146.83f, 0.08f, 0.6f, 0.6f, Wave.Sine);
                    for (int i = 0; i < 3; i++) Voice(b, family, 0.15f + 0.34f * i, Step(ReadMotif[family * 3 + i]), 0.28f, 0.7f, seed + i);
                    if (family != 2) Noise(b, 0.1f, 1.2f, 0.03f, 0.5f, 0.5f, 0f, 5000f, seed + 5);
                    Hall(b, 0.3f, 1.5f);
                    level = -26f;
                    fadeOut = 0.2f;
                    break;
                default:
                    // A brazier calls, light runs, and the lamp answers a fifth higher from further off.
                    Voice(b, family, 0f, Step(0), 0.30f, 0.4f, seed);
                    Noise(b, 0.04f, 0.24f, 0.25f, 0.1f, 0.08f, family == 2 ? 1200f : 2600f, 600f, seed + 1);
                    Voice(b, family, 0.28f, Step(3), 0.20f, 0.5f, seed + 2);
                    Voice(b, family, 0.50f, Step(3), 0.07f, 0.4f, seed + 3);
                    break;
            }
            if (family == 2) LowPass(b, 1800f);
            Finish(b, level, 0.0006f, fadeOut);
            return b;
        }

        /// <summary>
        /// The 0.6 seconds of an opening, as each family moves: Ember runs up it and melts, Storm snaps in four jumps,
        /// Void draws in and is silent before the stone falls, Glass grows fast and slows. The answer falls on 0.6.
        /// </summary>
        private static void Open(float[] b, int family, int s)
        {
            float end = OpenAt;
            switch (family & 3)
            {
                case 0:
                    Noise(b, 0f, 0.62f, 1.2f, 0.5f, 0.08f, 1700f, 200f, s, 0.5f);
                    Tone(b, 0f, 0.6f, 62f, 140f, 0.18f, 0.5f, 0.06f, Wave.Saw);
                    Crackle(b, 0.05f, 0.5f, 8, 0.5f, s + 1);
                    Noise(b, end, 0.25f, 1.2f, 0.01f, 0.07f, 900f, 80f, s + 2, 0.7f);
                    Tone(b, end, 0.36f, 587.33f, 587.33f, 0.20f, 0.004f, 0.11f, Wave.Triangle);
                    Tone(b, end + 0.03f, 0.33f, 783.99f, 783.99f, 0.14f, 0.004f, 0.10f, Wave.Triangle);
                    Tone(b, end, 0.3f, 130f, 60f, 0.3f, 0.01f, 0.08f, Wave.Sine);
                    Crackle(b, end + 0.05f, 0.3f, 4, 0.3f, s + 3);
                    break;
                case 1:
                    {
                        float[] zip = { 1174.66f, 1318.5f, 1568f, 1760f };
                        for (int i = 0; i < 4; i++)
                        {
                            float at = 0.15f * i;
                            Snap(b, at, 0.7f + 0.06f * i, s + i);
                            Tone(b, at, 0.05f, zip[i], zip[i], 0.2f, 0.0006f, 0.015f, Wave.Saw);
                            Tear(b, at + 0.004f, 0.06f, 0.3f, 150f, 220f, 1600f, 0.001f, 0.02f, s + 10 + i);
                        }
                        Snap(b, end, 1.0f, s + 20);
                        Snap(b, end + 0.028f, 0.6f, s + 21);
                        Tone(b, end, 0.3f, 1174.66f, 1174.66f, 0.22f, 0.001f, 0.08f, Wave.Saw, 70f, 0.05f);
                        Tone(b, end, 0.3f, 1568f, 1568f, 0.15f, 0.001f, 0.07f, Wave.Saw);
                        Tone(b, end, 0.36f, 196f, 196f, 0.22f, 0.005f, 0.1f, Wave.Sine);
                        Noise(b, end, 0.36f, 0.12f, 0.003f, 0.09f, 0f, 5000f, s + 22);
                    }
                    break;
                case 2:
                    Breath(b, 0f, 0.5f, 0.9f, s);
                    Tone(b, 0f, 0.5f, 110f, 58f, 0.22f, 0.46f, 0.004f, Wave.Sine);
                    Tone(b, 0f, 0.5f, 330f, 174f, 0.14f, 0.46f, 0.004f, Wave.Sine);
                    Stone(b, end, 330f, 0.9f, s + 1);
                    Stone(b, end + 0.12f, 262f, 0.4f, s + 2);
                    Stone(b, end + 0.23f, 220f, 0.2f, s + 3);
                    Tone(b, end, 0.38f, 150f, 36f, 0.5f, 0.002f, 0.12f, Wave.Sine);
                    Noise(b, end, 0.3f, 0.6f, 0.003f, 0.1f, 450f, 50f, s + 4, 0.8f);
                    break;
                default:
                    Tick(b, 0f, 0.5f, s);
                    for (int i = 0; i < 6; i++)
                    {
                        // It grows fast at first and then slows: the same curve as the look.
                        float at = end * (1f - (float)Math.Pow(1.0 - i / 6.0, 1.0 / 3.0));
                        Rim(b, at, 1046.5f * (float)Math.Pow(1.189, i), 0.12f + 0.04f * i, 0.05f);
                    }
                    Rim(b, end, 1568f, 0.36f, 0.10f);
                    Rim(b, end + 0.008f, 2349.3f, 0.30f, 0.09f);
                    Rim(b, end + 0.02f, 3136f, 0.20f, 0.08f);
                    for (int i = 0; i < 6; i++) Splinter(b, end + 0.04f + 0.3f * (i + Jit(s + 5, i)) / 6f, 4200f + 3000f * Jit(s + 6, i), 0.16f - 0.02f * i);
                    break;
            }
        }

        /// <summary>The pick of a gauntlet into crystal.</summary>
        private static void Pick(float[] b, int seed)
        {
            Tick(b, 0f, 0.6f, seed);
            Tone(b, 0f, 0.04f, 2200f, 900f, 0.25f, 0.0005f, 0.01f, Wave.Sine);
            Noise(b, 0f, 0.08f, 0.6f, 0.002f, 0.02f, 3000f, 600f, seed + 1);
            Tone(b, 0f, 0.1f, 180f, 90f, 0.3f, 0.002f, 0.03f, Wave.Sine);
        }

        /// <summary>One small piece of a family comes off.</summary>
        private static void Piece(float[] b, int family, float at, float loud, int seed)
        {
            switch (family & 3)
            {
                case 0: Crackle(b, at, 0.08f, 3, loud * 2.2f, seed); break;
                case 1: Snap(b, at, loud * 2.4f, seed); Tone(b, at, 0.025f, 1500f + 900f * Jit(seed, 0), 600f, loud, 0.0005f, 0.008f, Wave.Saw); break;
                case 2: Stone(b, at, 240f + 90f * Jit(seed, 0), loud * 2f, seed); break;
                default: Splinter(b, at, 4200f + 2600f * Jit(seed, 0), loud * 1.2f); Splinter(b, at + 0.03f, 5600f, loud * 0.7f); break;
            }
        }

        // ------------------------------------------------------------------ what the things are made of

        /// <summary>The matter of a thing, without any family: 0 stone that drags, 1 iron that winds, 2 ice that cracks, 3 fire that catches, 4 the lid of a chest.</summary>
        private static float[] MakeMatter(int kind)
        {
            int seed = 5000 + kind * 53;
            float[] b = Buf(Seconds(PlaceClip.Matter, kind));
            switch (kind)
            {
                case 0:
                    Noise(b, 0f, 0.7f, 1.0f, 0.1f, 0.3f, 520f, 60f, seed, 0.9f);
                    Tone(b, 0f, 0.7f, 58f, 46f, 0.3f, 0.1f, 0.3f, Wave.Triangle);
                    for (int i = 0; i < 10; i++) Noise(b, 0.03f + 0.5f * (i + Jit(seed + 1, i)) / 10f, 0.05f, 1.2f, 0.004f, 0.014f, 1300f, 150f, seed + 2 + i, 0.4f);
                    Tone(b, OpenAt - 0.02f, 0.24f, 85f, 44f, 0.5f, 0.002f, 0.07f, Wave.Sine);
                    Noise(b, OpenAt - 0.02f, 0.1f, 1.0f, 0.002f, 0.025f, 500f, 50f, seed + 20, 0.6f);
                    break;
                case 1:
                    for (int i = 0; i < 7; i++)
                    {
                        // A ratchet that is wound faster and faster, then the catch drops in.
                        float at = 0.5f * (float)Math.Sqrt(i / 7f);
                        Tick(b, at, 0.35f, seed + i);
                        Tone(b, at, 0.02f, 1400f, 900f, 0.14f, 0.0005f, 0.006f, Wave.Sine);
                    }
                    {
                        float[] hz = { 420f, 620f, 1130f, 1790f }, live = { 0.15f, 0.12f, 0.10f, 0.08f };
                        for (int i = 0; i < hz.Length; i++) Tone(b, OpenAt - 0.02f, 0.25f, hz[i], hz[i], 0.3f - 0.05f * i, 0.001f, live[i], Wave.Sine);
                    }
                    Noise(b, OpenAt - 0.02f, 0.06f, 0.8f, 0.001f, 0.015f, 2500f, 300f, seed + 10);
                    Tone(b, OpenAt - 0.02f, 0.2f, 120f, 70f, 0.4f, 0.002f, 0.05f, Wave.Sine);
                    break;
                case 2:
                    for (int i = 0; i < 5; i++) Tick(b, 0.3f * (i + Jit(seed, i)) / 5f, 0.5f - 0.05f * i, seed + 1 + i);
                    Noise(b, 0.05f, 0.5f, 0.2f, 0.1f, 0.2f, 6000f, 2500f, seed + 8);
                    Tone(b, 0.3f, 0.32f, 1800f, 2600f, 0.07f, 0.1f, 0.1f, Wave.Sine);
                    Tone(b, 0f, 0.1f, 300f, 140f, 0.2f, 0.002f, 0.03f, Wave.Sine);
                    break;
                case 3:
                    Noise(b, 0f, 0.4f, 0.04f, 0.3f, 0.05f, 3000f, 1000f, seed);
                    Noise(b, 0.33f, 0.45f, 1.8f, 0.22f, 0.1f, 800f, 60f, seed + 1, 0.8f);
                    Tone(b, 0.33f, 0.42f, 50f, 95f, 0.3f, 0.22f, 0.1f, Wave.Sine);
                    Crackle(b, 0.5f, 0.3f, 5, 0.3f, seed + 2);
                    break;
                default:
                    Tick(b, 0f, 0.5f, seed);
                    Tone(b, 0f, 0.025f, 1800f, 1500f, 0.2f, 0.0005f, 0.007f, Wave.Sine);
                    {
                        float[] creak = new float[b.Length];
                        Tone(creak, 0.05f, 0.42f, 310f, 420f, 0.14f, 0.1f, 0.2f, Wave.Saw, 23f, 0.04f);
                        LowPass(creak, 1600f);
                        for (int i = 0; i < b.Length; i++) b[i] += creak[i];
                    }
                    Tone(b, 0.5f, 0.2f, 140f, 80f, 0.4f, 0.002f, 0.05f, Wave.Sine);
                    Noise(b, 0.5f, 0.08f, 1.0f, 0.002f, 0.02f, 800f, 80f, seed + 1, 0.5f);
                    Rim(b, 0.55f, 1568f, 0.09f, 0.07f);
                    Rim(b, 0.59f, 1975.5f, 0.08f, 0.07f);
                    Rim(b, 0.63f, 2349.3f, 0.07f, 0.06f);
                    break;
            }
            Finish(b, -25f, 0.0006f, 0.03f);
            return b;
        }

        // ------------------------------------------------------------------ the guardians, and two moments of a breach

        private static float[] MakeGuardian(PlaceClip c, int family)
        {
            int seed = 6000 + family * 131 + (int)c * 19;
            float[] b = Buf(Seconds(c, family));
            float level = -23f, fadeIn = 0.0006f, fadeOut = 0.03f;
            switch (c)
            {
                case PlaceClip.Casket:
                    // Three cracks run through the seal, then it bursts.
                    Noise(b, 0f, 0.02f, 0.4f, 0.0005f, 0.005f, 0f, 1800f, seed);
                    Noise(b, 0.05f, 0.02f, 0.5f, 0.0005f, 0.005f, 0f, 1800f, seed + 1);
                    Noise(b, 0.09f, 0.02f, 0.7f, 0.0005f, 0.005f, 0f, 1800f, seed + 2);
                    if (family == 2) Breath(b, 0f, 0.12f, 0.8f, seed + 3);
                    Noise(b, 0.13f, 0.3f, 1.0f, 0.002f, 0.07f, 2600f, 100f, seed + 4, 0.3f);
                    Tone(b, 0.13f, 0.7f, 95f, 34f, 0.9f, 0.003f, 0.2f, Wave.Sine);
                    Burst(b, family, 0.13f, 0.9f, seed + 5);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.18f + 0.6f * (i + Jit(seed + 6, i)) / 8f, hz = 380f + 500f * Jit(seed + 7, i);
                        Tone(b, at, 0.06f, hz, hz * 0.6f, 0.2f - 0.02f * i, 0.002f, 0.02f, Wave.Sine);
                    }
                    level = -21.5f;
                    fadeOut = 0.08f;
                    break;
                case PlaceClip.WindUp:
                    WindUp(b, family, seed);
                    level = -22f;
                    fadeIn = 0.004f;
                    fadeOut = 0.004f;
                    break;
                case PlaceClip.Stagger:
                    // A bell with a crack in it: he is open.
                    Noise(b, 0f, 0.06f, 0.7f, 0.001f, 0.015f, 1500f, 150f, seed);
                    Tone(b, 0f, 0.5f, 329.63f, 261.63f, 0.4f, 0.002f, 0.12f, Wave.Triangle);
                    Tone(b, 0f, 0.4f, 493.88f, 415.3f, 0.2f, 0.002f, 0.09f, Wave.Sine);
                    Tone(b, 0f, 0.3f, 110f, 70f, 0.3f, 0.003f, 0.08f, Wave.Sine);
                    Piece(b, family, 0.03f, 0.16f, seed + 1);
                    Piece(b, family, 0.12f, 0.10f, seed + 2);
                    break;
                case PlaceClip.FallDim:
                    {
                        // His crystal goes out from the hands inward: three steps down, each fainter.
                        float[] hz = { 392f, 293.66f, 196f };
                        for (int i = 0; i < 3; i++)
                        {
                            Tone(b, 0.28f * i, 0.32f, hz[i], hz[i] * 0.84f, 0.30f - 0.05f * i, 0.004f, 0.09f, Wave.Triangle);
                            Piece(b, family, 0.28f * i, 0.07f, seed + i);
                        }
                        float[] hum = new float[b.Length];
                        Tone(hum, 0f, 0.92f, 220f, 65f, 0.22f, 0.02f, 0.5f, Wave.Saw);
                        LowPass(hum, 900f);
                        for (int i = 0; i < b.Length; i++) b[i] += hum[i];
                        level = -24f;
                    }
                    break;
                case PlaceClip.FallKneel:
                    {
                        // A groan, the knee on the stone, his plates settling.
                        float[] groan = new float[b.Length];
                        Tone(groan, 0f, 0.36f, 130f, 98f, 0.25f, 0.1f, 0.2f, Wave.Saw, 7f, 0.02f);
                        LowPass(groan, 700f);
                        for (int i = 0; i < b.Length; i++) b[i] += groan[i];
                        Noise(b, 0.32f, 0.12f, 1.2f, 0.002f, 0.03f, 1100f, 60f, seed, 0.5f);
                        Tone(b, 0.32f, 0.4f, 75f, 38f, 0.6f, 0.002f, 0.1f, Wave.Sine);
                        for (int i = 0; i < 5; i++)
                        {
                            float at = 0.34f + 0.2f * (i + Jit(seed + 1, i)) / 5f, hz = 1200f + 1200f * Jit(seed + 2, i);
                            Tone(b, at, 0.03f, hz, hz, 0.16f, 0.0005f, 0.008f, Wave.Sine);
                        }
                        Noise(b, 0.36f, 0.45f, 0.3f, 0.02f, 0.15f, 1800f, 400f, seed + 3);
                    }
                    break;
                case PlaceClip.FallLight:
                    // He breaks into the shards of his family, and a light goes up out of him: a note that climbs a fifth
                    // in a second and a half and is met where the Artifact waits.
                    Noise(b, 0f, 0.06f, 1.0f, 0.001f, 0.016f, 3400f, 300f, seed, 0.2f);
                    Tone(b, 0f, 0.45f, 125f, 40f, 0.4f, 0.016f, 0.14f, Wave.Sine);
                    Burst(b, family, 0.01f, 0.7f, seed + 1);
                    Tone(b, 0.15f, 1.4f, 392f, 587.33f, 0.22f, 0.5f, 0f, Wave.Sine, 5f, 0.006f);
                    Tone(b, 0.15f, 1.4f, 784f, 1174.66f, 0.08f, 0.6f, 0f, Wave.Sine, 5f, 0.006f);
                    if (family != 2) Noise(b, 0.15f, 1.4f, 0.04f, 0.6f, 0.5f, 0f, 4500f, seed + 2);
                    Voice(b, family, 1.5f, 587.33f, 0.3f, 0.9f, seed + 3);
                    Tone(b, 1.5f, 0.7f, 1174.66f, 1174.66f, 0.10f, 0.001f, 0.16f, Wave.Sine);
                    Hall(b, 0.3f, 1.6f);
                    level = -22f;
                    fadeOut = 0.3f;
                    break;
                case PlaceClip.WaveDown:
                    // A wave of the breach is beaten: two notes that land.
                    Voice(b, family, 0f, Step(3), 0.25f, 0.3f, seed);
                    Voice(b, family, 0.14f, Step(5), 0.28f, 0.55f, seed + 1);
                    Tone(b, 0f, 0.2f, 120f, 60f, 0.3f, 0.003f, 0.06f, Wave.Sine);
                    level = -24f;
                    fadeOut = 0.06f;
                    break;
                default:
                    {
                        // He left the place and the foes dissolve, kindly: air that settles and two notes that come down to rest.
                        float[] air = new float[b.Length];
                        Noise(air, 0f, 1.2f, 1.0f, 0.05f, 0.4f, 0f, 300f, seed, 0.3f);
                        Sweep(air, 0f, 1.2f, 1800f, 300f);
                        for (int i = 0; i < b.Length; i++) b[i] += air[i];
                        Voice(b, family, 0.10f, Step(2), 0.15f, 0.8f, seed + 1);
                        Voice(b, family, 0.38f, Step(0), 0.15f, 0.9f, seed + 2);
                        level = -26f;
                        fadeOut = 0.2f;
                    }
                    break;
            }
            if (family == 2) LowPass(b, c == PlaceClip.FallLight ? 2600f : 1800f);
            Finish(b, level, fadeIn, fadeOut);
            return b;
        }

        /// <summary>
        /// The great attack gathers. It only ever grows, trembles faster and faster, and is cut off at its loudest: the
        /// end of the clip is the strike. Ember roars up, Storm tears faster, Void sinks as it draws in, Glass climbs its rims.
        /// </summary>
        private static void WindUp(float[] b, int family, int s)
        {
            float d = WindUpSeconds;
            switch (family & 3)
            {
                case 0:
                    Noise(b, 0f, d, 1.3f, d - 0.02f, 0f, 1500f, 110f, s, 0.7f);
                    Tone(b, 0f, d, 55f, 165f, 0.35f, d - 0.02f, 0f, Wave.Saw);
                    Tone(b, 0f, d, 110f, 330f, 0.18f, d - 0.02f, 0f, Wave.Triangle);
                    for (int i = 0; i < 12; i++)
                    {
                        float at = (d - 0.05f) * (float)Math.Sqrt((i + Jit(s, i)) / 12f);
                        Noise(b, at, 0.016f, 0.12f + 0.03f * i, 0.0006f, 0.005f, 0f, 1500f + 900f * Jit(s + 1, i), s + 20 + i);
                    }
                    break;
                case 1:
                    Tear(b, 0f, d, 0.5f, 24f, 230f, 1500f, d - 0.02f, 0f, s);
                    Tone(b, 0f, d, 420f, 2600f, 0.14f, d - 0.02f, 0f, Wave.Saw, 45f, 0.06f);
                    Tone(b, 0f, d, 98f, 196f, 0.30f, d - 0.02f, 0f, Wave.Triangle);
                    Noise(b, 0f, d, 0.12f, d - 0.02f, 0f, 0f, 5000f, s + 1);
                    break;
                case 2:
                    Noise(b, 0f, d, 1.6f, d - 0.02f, 0f, 800f, 70f, s, 0.8f);
                    Tone(b, 0f, d, 110f, 46f, 0.6f, d - 0.02f, 0f, Wave.Sine);
                    Tone(b, 0f, d, 330f, 196f, 0.35f, d - 0.02f, 0f, Wave.Sine);
                    Tone(b, 0f, d, 220f, 123f, 0.2f, d - 0.02f, 0f, Wave.Triangle);
                    break;
                default:
                    Tone(b, 0f, d, 1046.5f, 3136f, 0.2f, d - 0.02f, 0f, Wave.Sine);
                    Tone(b, 0f, d, 196f, 392f, 0.22f, d - 0.02f, 0f, Wave.Triangle);
                    for (int i = 0; i < 8; i++) Rim(b, (d - 0.06f) * (float)Math.Sqrt(i / 8f), 1046.5f * (float)Math.Pow(1.148, i), 0.06f + 0.035f * i, 0.04f);
                    Noise(b, 0f, d, 0.06f, d - 0.02f, 0f, 0f, 6000f, s);
                    break;
            }
            // The tremble: six a second at the start, twenty six at the end.
            double phase = 0.0;
            for (int i = 0; i < b.Length; i++)
            {
                double k = i / (double)b.Length;
                phase += (6.0 + 20.0 * k) / Rate;
                b[i] *= (float)((1.0 - 0.4 * (0.5 + 0.5 * Math.Cos(2.0 * Math.PI * phase)) * (1.0 - k * k)) * (0.3 + 0.7 * k * k));
            }
        }
    }
}
