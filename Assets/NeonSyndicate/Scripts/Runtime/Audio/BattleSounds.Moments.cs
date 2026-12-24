using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sounds of the answers and of the crystal death, new in sprint F1: the hush of a Slip, the drink of a Catch and
    /// the hum of the loaded arm, the ring of a Parry, the grind and the break of a Clash, and crystal creeping over a body.
    /// Each exists in the voice of every family. Plain sample maths.
    /// </summary>
    public static partial class BattleSounds
    {
        /// <summary>True for the clips that are a family sound in its first variation, and says which.</summary>
        public static bool IsFamilyClip(Clip c, out FamilySound what)
        {
            switch (c)
            {
                case Clip.Swing: what = FamilySound.Swing; return true;
                case Clip.Hit: what = FamilySound.Light; return true;
                case Clip.HitBig: what = FamilySound.Heavy; return true;
                case Clip.Charge: what = FamilySound.Charge; return true;
                case Clip.Special: what = FamilySound.Special; return true;
                case Clip.Break: what = FamilySound.Shatter; return true;
                default: what = FamilySound.Swing; return false;
            }
        }

        /// <summary>The low note a family hums in when it is held or drunk.</summary>
        private static float Hum(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 220f;
                case WarFamily.Storm: return 330f;
                case WarFamily.Void: return 110f;
                default: return 440f;
            }
        }

        /// <summary>The recipes of the clips of sprint F1.</summary>
        private static float[] MakeMore(Clip c, WarFamily f)
        {
            FamilySound what;
            if (IsFamilyClip(c, out what)) return MakeFamily(what, f, 0);
            float[] b;
            float level, g = Hum(f);
            int s = 9000 + (int)c * 50 + ((int)f & 3) * 10;
            switch (c)
            {
                case Clip.Turn:
                    // Crystal creeps over the body in 0.35 s, faster and faster, and then one glint.
                    b = AudioSynth.Buf(0.52f);
                    Swell(b, f, 0f, 0.35f, 0.35f);
                    for (int i = 0; i < 12; i++)
                    {
                        float at = 0.34f * Mathf.Sqrt((i + 0.5f * Jit(s, i)) / 12f), loud = 0.14f + 0.02f * i;
                        switch (f)
                        {
                            case WarFamily.Ember: AudioSynth.Noise(b, at, 0.014f, loud, 0.0006f, 0.005f, 0f, 1500f + 800f * Jit(s + 1, i), s + 10 + i, 0f); break;
                            case WarFamily.Storm: Snap(b, at, loud, s + 10 + i); break;
                            case WarFamily.Void: Stone(b, b, at, 150f + 90f * Jit(s + 1, i), loud * 1.6f, s + 10 + i); break;
                            default: Splinter(b, at, 3000f + 3600f * Jit(s + 1, i), loud); break;
                        }
                    }
                    AudioSynth.Tone(b, 0.35f, 0.16f, Note(f, 1), Note(f, 1), 0.34f, 0.001f, 0.035f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.35f, 0.12f, Note(f, 1) * 1.506f, Note(f, 1) * 1.506f, 0.16f, 0.001f, 0.025f, AudioSynth.Wave.Sine);
                    level = -22f;
                    break;
                case Clip.Loaded:
                    // The arm that drank a blow: a low hum that comes up, holds and lets go.
                    b = AudioSynth.Buf(1.2f);
                    Drone(b, f, 0f, 1.2f, 0.35f);
                    AudioSynth.Tone(b, 0f, 1.2f, g * 0.5f, g * 0.5f, 0.40f, 0.25f, 0f, AudioSynth.Wave.Sine, 4f, 0.01f);
                    AudioSynth.Tone(b, 0f, 1.2f, g * 0.752f, g * 0.75f, 0.16f, 0.30f, 0f, AudioSynth.Wave.Triangle);
                    AudioSynth.Tone(b, 0f, 1.2f, g * 1.5f, g * 1.504f, 0.14f, 0.30f, 0f, AudioSynth.Wave.Sine, 3f, 0.006f);
                    AudioSynth.Tone(b, 0f, 1.2f, g * 2f, g * 2f, 0.10f, 0.35f, 0f, AudioSynth.Wave.Sine);
                    Fade(b, 0.20f, 0.35f);
                    level = -26f;
                    break;
                case Clip.Hush:
                    // A Slip: the fight goes quiet and there is one breath.
                    b = AudioSynth.Buf(0.75f);
                    AudioSynth.Noise(b, 0f, 0.72f, 0.40f, 0.22f, 0.16f, 1400f, 180f, s, 0.5f);
                    AudioSynth.Noise(b, 0f, 0.60f, 0.10f, 0.30f, 0.12f, 0f, 4500f, s + 1, 0f);
                    AudioSynth.Tone(b, 0.05f, 0.60f, g * 0.5f, g * 0.496f, 0.07f, 0.20f, 0.15f, AudioSynth.Wave.Sine);
                    Fade(b, 0.02f, 0.10f);
                    level = -30f;
                    break;
                case Clip.Drink:
                    // A Catch: three turns of the spiral into the palm, each shorter and higher, then the swallow and the note of what was drunk.
                    b = AudioSynth.Buf(0.95f);
                    for (int i = 0; i < 3; i++)
                    {
                        float at = i == 0 ? 0f : i == 1 ? 0.13f : 0.23f, d = 0.12f - 0.025f * i;
                        AudioSynth.Tone(b, at, d, g * (1f + 0.5f * i), g * (2f + 0.5f * i), 0.30f, d * 0.8f, 0.01f, AudioSynth.Wave.Sine);
                        AudioSynth.Noise(b, at, d, 0.30f, d * 0.85f, 0.008f, 1500f + 900f * i, 300f, s + i, 0.3f);
                    }
                    AudioSynth.Tone(b, 0.31f, 0.12f, g * 1.2f, g * 0.5f, 0.60f, 0.002f, 0.035f, AudioSynth.Wave.Sine);
                    AudioSynth.Noise(b, 0.31f, 0.03f, 0.30f, 0.001f, 0.008f, 900f, 100f, s + 5, 0.5f);
                    Ring(b, 0.34f, Note(f, 0), 0.14f);
                    level = -22f;
                    break;
                case Clip.ParryRing:
                    // A Parry: a hard touch and a bell that is not quite in tune with itself, so it shimmers, with the family's note inside.
                    b = AudioSynth.Buf(0.95f);
                    AudioSynth.Noise(b, 0f, 0.02f, 0.90f, 0.0004f, 0.004f, 0f, 1800f, s, 0f);
                    AudioSynth.Tone(b, 0f, 0.25f, 220f, 180f, 0.25f, 0.001f, 0.03f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.90f, 1568f, 1568f, 0.40f, 0.0008f, 0.17f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.90f, 1574f, 1574f, 0.20f, 0.0008f, 0.17f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.70f, 2349f, 2349f, 0.28f, 0.0008f, 0.13f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.55f, 3167f, 3167f, 0.20f, 0.0008f, 0.10f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0f, 0.35f, 4699f, 4699f, 0.12f, 0.0006f, 0.06f, AudioSynth.Wave.Sine);
                    AudioSynth.Tone(b, 0.02f, 0.70f, Note(f, 1), Note(f, 1), 0.16f, 0.001f, 0.12f, AudioSynth.Wave.Sine);
                    level = -19f;
                    break;
                case Clip.Grind:
                    // A Clash holds: two voices that beat against each other and climb, grit between them, sparks to the sides.
                    b = AudioSynth.Buf(1.2f);
                    float[] grit = AudioSynth.Buf(1.2f);
                    Tear(grit, 0f, 1.2f, 1.0f, 22f, 48f, 300f, 0.05f, 0f, s);
                    AudioSynth.LowPass(grit, 1500f);
                    AudioSynth.LowPass(grit, 2500f);
                    float coarse = f == WarFamily.Glass ? 0.35f : f == WarFamily.Void ? 0.8f : 1f;
                    for (int i = 0; i < b.Length; i++) b[i] += grit[i] * coarse;
                    Drone(b, f, 0f, 1.2f, 0.8f);
                    // The two voices: rough for Ember and Storm, round and deep for Void, clear and high for Glass.
                    AudioSynth.Wave voice = f == WarFamily.Glass || f == WarFamily.Void ? AudioSynth.Wave.Sine : AudioSynth.Wave.Saw;
                    float low = f == WarFamily.Glass ? g * 3f : g * 0.5f;
                    AudioSynth.Tone(b, 0f, 1.2f, low, low * 1.5f, 0.26f, 0.05f, 0f, voice, 7f, 0.03f);
                    AudioSynth.Tone(b, 0f, 1.2f, low * 1.06f, low * 1.6f, 0.22f, 0.05f, 0f, voice);
                    if (f == WarFamily.Glass) AudioSynth.Tone(b, 0f, 1.2f, low * 2.32f, low * 3.5f, 0.10f, 0.05f, 0f, voice);
                    for (int i = 0; i < 8; i++)
                    {
                        float at = 0.05f + 1.1f * (i + Jit(s, i)) / 8f, loud = 0.22f + 0.15f * Jit(s + 1, i);
                        if (f == WarFamily.Glass) Splinter(b, at, 3200f + 3000f * Jit(s + 2, i), loud);
                        else if (f == WarFamily.Void) Stone(b, b, at, 220f + 120f * Jit(s + 2, i), loud, s + 10 + i);
                        else Snap(b, at, loud, s + 10 + i);
                    }
                    Fade(b, 0.02f, 0.06f);
                    level = -22f;
                    break;
                default:
                    // GrindBreak: one side gives way with a crack, and its voice falls away under the winner's blow.
                    b = AudioSynth.Buf(0.85f);
                    AudioSynth.Noise(b, 0f, 0.03f, 1.0f, 0.0004f, 0.006f, 0f, 1200f, s, 0f);
                    Strike(b, f, 0f, 0.9f);
                    AudioSynth.Tone(b, 0f, 0.40f, g * 1.5f, g * 0.3f, 0.30f, 0.002f, 0.10f, AudioSynth.Wave.Saw);
                    Rubble(b, f, 0.04f, 0.6f);
                    if (f == WarFamily.Void)
                        for (int i = 0; i < 3; i++) Stone(b, b, 0.01f + 0.17f * i, 340f - 40f * i, 0.9f - 0.3f * i, s + 20 + i);
                    level = -21f;
                    break;
            }
            if (f == WarFamily.Void)
            {
                AudioSynth.LowPass(b, 1800f);
                AudioSynth.LowPass(b, 2600f);
            }
            Finish(b, level, 0.0004f, 0.008f);
            return b;
        }

        /// <summary>Lets a steady sound come up and go down softly.</summary>
        private static void Fade(float[] b, float inSeconds, float outSeconds)
        {
            int head = Mathf.Min(b.Length / 2, (int)(inSeconds * AudioSynth.Rate)), tail = Mathf.Min(b.Length / 2, (int)(outSeconds * AudioSynth.Rate));
            for (int i = 0; i < head; i++) b[i] *= i / (float)head;
            for (int i = 0; i < tail; i++) b[b.Length - 1 - i] *= i / (float)tail;
        }
    }
}
