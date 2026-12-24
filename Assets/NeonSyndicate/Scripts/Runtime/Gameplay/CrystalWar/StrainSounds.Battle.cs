namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the eight Strains of the battle: a ring of fire that stands up, ground that erupts, lightning that
    /// leaps, a bolt that splits and lands, a stone that whistles down and slams, a great dark bell, breaking glass and a
    /// warm chord for the pet. Pure float maths, tested offline.
    /// </summary>
    public static partial class StrainSounds
    {
        private static float[] MakeBattle(Clip c)
        {
            float[] b;
            switch (c)
            {
                case Clip.RingRise:
                    b = AudioSynth.Buf(1.5f);
                    AudioSynth.Noise(b, 0f, 0.09f, 0.9f, 0f, 0.03f, 0f, 900f, 281, 0f);
                    AudioSynth.Noise(b, 0.02f, 1.2f, 0.55f, 0.03f, 0.36f, 3200f, 300f, 283, 0.35f);
                    AudioSynth.Tone(b, 0f, 0.8f, 112f, 66f, 0.6f, 0.003f, 0.24f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 6; i++) AudioSynth.Tone(b, 0.03f + i * 0.035f, 0.6f, 784f + i * 147f, 784f + i * 147f, 0.13f, 0.002f, 0.2f, AudioSynth.Wave.Triangle);
                    break;
                case Clip.KilnBurst:
                    b = AudioSynth.Buf(1.8f);
                    AudioSynth.Noise(b, 0f, 0.16f, 1f, 0f, 0.06f, 0f, 600f, 293, 0f);
                    AudioSynth.Tone(b, 0f, 1.1f, 96f, 30f, 1f, 0.002f, 0.36f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.05f, 1.3f, 0.5f, 0.02f, 0.4f, 1800f, 120f, 307, 0.5f);
                    AudioSynth.Tone(b, 0.04f, 0.6f, 1175f, 1150f, 0.14f, 0.001f, 0.2f, AudioSynth.Wave.Sine);
                    AudioSynth.Drive(b, 1.3f);
                    break;
                case Clip.Current:
                    b = AudioSynth.Buf(1.1f);
                    // Three cracks, one for each enemy the lightning goes through.
                    for (int i = 0; i < 3; i++)
                    {
                        AudioSynth.Noise(b, i * 0.08f, 0.05f, 0.9f - 0.2f * i, 0f, 0.02f, 0f, 2200f, 311 + i, 0f);
                        AudioSynth.Tone(b, i * 0.08f, 0.22f, 1900f + i * 300f, 500f, 0.35f, 0.001f, 0.06f, AudioSynth.Wave.Saw);
                    }
                    AudioSynth.Tone(b, 0f, 0.5f, 160f, 60f, 0.45f, 0.002f, 0.14f, AudioSynth.Wave.Sine);
                    AudioSynth.LowPass(b, 9000f);
                    AudioSynth.Echo(b, 0.09f, 0.25f, 2);
                    break;
                case Clip.SplitThrow:
                    b = AudioSynth.Buf(0.9f);
                    AudioSynth.Noise(b, 0f, 0.04f, 0.7f, 0f, 0.015f, 0f, 3000f, 317, 0f);
                    AudioSynth.Tone(b, 0f, 0.4f, 1760f, 2640f, 0.3f, 0.001f, 0.12f, AudioSynth.Wave.Triangle);
                    for (int i = 0; i < 3; i++)
                    {
                        AudioSynth.Noise(b, 0.03f + i * 0.05f, 0.3f, 0.35f, 0.02f, 0.1f, 3500f, 900f, 331 + i, 0.2f);
                        AudioSynth.Tone(b, 0.03f + i * 0.05f, 0.3f, 900f + i * 200f, 1800f + i * 200f, 0.16f, 0.003f, 0.09f, AudioSynth.Wave.Saw);
                    }
                    AudioSynth.LowPass(b, 8000f);
                    break;
                case Clip.SplitHit:
                    b = AudioSynth.Buf(0.7f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.9f, 0f, 0.02f, 0f, 1600f, 337, 0f);
                    AudioSynth.Tone(b, 0f, 0.25f, 1400f, 300f, 0.35f, 0.001f, 0.07f, AudioSynth.Wave.Saw);
                    AudioSynth.Tone(b, 0f, 0.3f, 180f, 80f, 0.5f, 0.002f, 0.09f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.01f, 0.5f, 2093f, 2080f, 0.16f, 0.001f, 0.16f, AudioSynth.Wave.Sine);
                    break;
                case Clip.StoneFall:
                    b = AudioSynth.Buf(2.4f);
                    // It whistles down for StoneFall seconds, then slams.
                    float hit = StrainBattleRules.StoneFall;
                    AudioSynth.Tone(b, 0f, hit, 880f, 190f, 0.22f, 0.12f, 0.6f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0f, hit, 0.25f, 0.3f, 0.2f, 2600f, 500f, 341, 0.3f);
                    AudioSynth.Noise(b, hit, 0.14f, 1f, 0f, 0.05f, 0f, 500f, 347, 0f);
                    AudioSynth.Tone(b, hit, 1.3f, 88f, 26f, 1f, 0.002f, 0.44f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, hit + 0.05f, 1.1f, 0.4f, 0.02f, 0.36f, 1000f, 80f, 349, 0.5f);
                    AudioSynth.Tone(b, hit + 0.01f, 0.9f, 622f, 610f, 0.15f, 0.002f, 0.3f, AudioSynth.Wave.Triangle);
                    AudioSynth.Echo(b, 0.17f, 0.28f, 3);
                    break;
                case Clip.Toll:
                    b = AudioSynth.Buf(3.4f);
                    // The voices of a great bell: hum, prime, a minor third, fifth, octave and two high ones that go first.
                    float[] voice = { 73f, 146.8f, 174.6f, 220f, 293.7f, 440f, 587f };
                    float[] loud = { 0.5f, 0.55f, 0.4f, 0.26f, 0.4f, 0.2f, 0.12f };
                    AudioSynth.Noise(b, 0f, 0.05f, 0.7f, 0f, 0.02f, 0f, 1300f, 353, 0f);
                    for (int i = 0; i < voice.Length; i++) AudioSynth.Tone(b, 0f, 3.2f, voice[i], voice[i], loud[i], 0.002f, 1.2f / (1f + 0.35f * i), AudioSynth.Wave.Sine, 3f + i * 0.4f, 0.6f);
                    AudioSynth.Echo(b, 0.23f, 0.26f, 3);
                    break;
                case Clip.GlassBurst:
                    b = AudioSynth.Buf(1.4f);
                    AudioSynth.Noise(b, 0f, 0.1f, 0.9f, 0f, 0.03f, 0f, 3200f, 359, 0f);
                    AudioSynth.Tone(b, 0f, 0.4f, 220f, 120f, 0.4f, 0.002f, 0.12f, AudioSynth.Wave.Sine);
                    for (int i = 0; i < 9; i++) AudioSynth.Tone(b, 0.02f + i * 0.045f, 0.4f, 1800f + (i * 5 % 9) * 290f, 1780f + (i * 5 % 9) * 290f, 0.14f, 0.001f, 0.1f, AudioSynth.Wave.Sine);
                    AudioSynth.Echo(b, 0.09f, 0.3f, 2);
                    break;
                case Clip.Kin:
                    b = AudioSynth.Buf(1.9f);
                    float[] chord = { 523f, 659f, 880f, 1319f };
                    for (int i = 0; i < chord.Length; i++) AudioSynth.Tone(b, i * 0.07f, 1.6f, chord[i], chord[i], 0.26f - 0.04f * i, 0.03f, 0.5f, AudioSynth.Wave.Sine, 4f, 2f);
                    AudioSynth.Tone(b, 0f, 1.2f, 131f, 131f, 0.3f, 0.05f, 0.4f, AudioSynth.Wave.Triangle);
                    AudioSynth.Echo(b, 0.15f, 0.3f, 3);
                    break;
                default:
                    b = AudioSynth.Buf(0.1f);
                    break;
            }
            return b;
        }
    }
}
