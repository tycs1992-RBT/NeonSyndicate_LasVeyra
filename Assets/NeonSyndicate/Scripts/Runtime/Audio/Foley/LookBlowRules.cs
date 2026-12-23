using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The families of blow sounds. Every family has several versions.</summary>
    public enum BlowSet
    {
        AirFist, AirBlade, AirLong, AirClub, AirHeavy,
        MissLight, MissHeavy,
        Flesh, Armor, Stone, Crystal, Shield, Smoke, Edge,
        WeightLight, WeightMid, WeightHeavy,
        Ring, Block, Parry, Break, Finish
    }

    /// <summary>What a guard did with a blow.</summary>
    public enum BlowGuard { Block, Parry, Break }

    /// <summary>
    /// The rules of blows and their recipes, free of the engine. A blow has three layers: the air around the weapon, what it
    /// meets, and the weight behind it. Charged hits ring like crystal, a miss trails off, block, parry and guard break are
    /// three different clangs and a finisher has its own long sound. Tested by LookBlowTests.
    /// </summary>
    public static class LookBlowRules
    {
        /// <summary>Versions of every family; two in a row are never the same.</summary>
        public const int Variations = 3;
        /// <summary>Small change of pitch from blow to blow, to both sides.</summary>
        public const float PitchSpread = 0.055f;

        /// <summary>The air layer of a swing.</summary>
        public static BlowSet AirOf(MeleeClass c, MeleeAnim anim)
        {
            if (MeleeComboRules.BodyHit(anim)) return BlowSet.AirFist;
            switch (c)
            {
                case MeleeClass.Blade: return BlowSet.AirBlade;
                case MeleeClass.Katana: return BlowSet.AirLong;
                case MeleeClass.Blunt: return BlowSet.AirClub;
                case MeleeClass.Maul: return BlowSet.AirHeavy;
                default: return BlowSet.AirFist;
            }
        }

        /// <summary>What the blow meets: a shield first, then armour, then what the body is made of.</summary>
        public static BlowSet BodyOf(ImpactSurface body, bool armored, bool blocked)
        {
            if (blocked) return BlowSet.Shield;
            if (armored) return BlowSet.Armor;
            switch (body)
            {
                case ImpactSurface.Metal: return BlowSet.Armor;
                case ImpactSurface.Crystal:
                case ImpactSurface.Glass: return BlowSet.Crystal;
                case ImpactSurface.Shadow: return BlowSet.Smoke;
                case ImpactSurface.Concrete: return BlowSet.Stone;
                default: return BlowSet.Flesh;
            }
        }

        /// <summary>The weight behind it, by weapon and by how hard he swings.</summary>
        public static BlowSet WeightOf(MeleeClass c, bool heavy)
        {
            switch (c)
            {
                case MeleeClass.Maul: return BlowSet.WeightHeavy;
                case MeleeClass.Blunt:
                case MeleeClass.Gauntlet: return heavy ? BlowSet.WeightHeavy : BlowSet.WeightMid;
                default: return heavy ? BlowSet.WeightMid : BlowSet.WeightLight;
            }
        }

        /// <summary>True when an edge cuts: a blade in the hand, not a kick, on something soft.</summary>
        public static bool Cuts(MeleeClass c, MeleeAnim anim, BlowSet body)
        {
            return (c == MeleeClass.Blade || c == MeleeClass.Katana) && !MeleeComboRules.BodyHit(anim) && (body == BlowSet.Flesh || body == BlowSet.Smoke);
        }

        /// <summary>How loud the air is.</summary>
        public static float Air(bool heavy) { return heavy ? 0.6f : 0.42f; }

        /// <summary>How loud the contact is.</summary>
        public static float Contact(bool heavy) { return heavy ? 0.9f : 0.78f; }

        /// <summary>How loud the weight is: barely there under a jab, most of the sound under a heavy blow.</summary>
        public static float Weight(bool heavy, bool killed) { return (heavy ? 0.72f : 0.42f) + (killed ? 0.1f : 0f); }

        /// <summary>How loud the crystal rings for a charge from 0 to 1; a quick tap does not ring.</summary>
        public static float Ring(float charge) { return 0.75f * Mathf.InverseLerp(0.2f, 1f, charge); }

        /// <summary>How loud a blow is that lands on him: a bite is small, a hammer is not.</summary>
        public static float Struck(float damage, bool heavy)
        {
            return heavy ? 0.95f : Mathf.Lerp(0.35f, 0.8f, Mathf.InverseLerp(2f, 20f, damage));
        }

        /// <summary>How far a blow is heard in metres.</summary>
        public static float Reach(bool heavy) { return heavy ? 44f : 34f; }

        // ------------------------------------------------------------------ how they are made

        /// <summary>The finished sound of one version of a family.</summary>
        public static float[] Make(BlowSet set, int variation)
        {
            int seed = 9500 + (int)set * 40 + variation;
            float r = MathUtil.Hash01(seed, 1), r2 = MathUtil.Hash01(seed, 2), tune = 0.95f + 0.1f * r;
            float[] b;
            switch (set)
            {
                // ---- air: a band of noise that opens and closes as the weapon passes
                case BlowSet.AirFist:
                    b = AudioSynth.Buf(0.22f);
                    LookFoley.Sweep(b, 0f, 0.15f + 0.03f * r, 380f * tune, 1150f * tune, 520f, 1.1f, 1f, seed);
                    LookFoley.Sweep(b, 0.02f, 0.1f, 1500f, 2400f, 1500f, 1.6f, 0.25f, seed + 1);
                    return LookFoley.Finish(b, 0.7f);
                case BlowSet.AirBlade:
                    b = AudioSynth.Buf(0.22f);
                    LookFoley.Sweep(b, 0f, 0.14f + 0.02f * r, 1300f, 4300f * tune, 2100f, 0.7f, 1f, seed);
                    LookFoley.Sweep(b, 0.01f, 0.13f, 500f, 1300f, 600f, 1.2f, 0.4f, seed + 1);
                    return LookFoley.Finish(b, 0.7f);
                case BlowSet.AirLong:
                    b = AudioSynth.Buf(0.34f);
                    LookFoley.Sweep(b, 0f, 0.24f + 0.04f * r, 800f, 3300f * tune, 1200f, 0.5f, 1f, seed);
                    LookFoley.Sweep(b, 0.02f, 0.24f, 260f, 760f, 300f, 0.9f, 0.6f, seed + 1);
                    LookFoley.Modes(b, 0.05f, new[] { 3420f, 5130f }, new[] { 0.03f, 0.02f }, new[] { 0.06f, 0.045f }, 1f, seed);
                    return LookFoley.Finish(b, 0.74f);
                case BlowSet.AirClub:
                    b = AudioSynth.Buf(0.34f);
                    LookFoley.Sweep(b, 0f, 0.25f + 0.04f * r, 210f, 720f * tune, 260f, 0.7f, 1f, seed);
                    LookFoley.Sweep(b, 0.03f, 0.18f, 700f, 1600f, 800f, 1.3f, 0.32f, seed + 1);
                    return LookFoley.Finish(b, 0.76f);
                case BlowSet.AirHeavy:
                    b = AudioSynth.Buf(0.52f);
                    LookFoley.Sweep(b, 0f, 0.4f + 0.05f * r, 95f, 430f * tune, 120f, 0.55f, 1f, seed);
                    LookFoley.Sweep(b, 0.06f, 0.3f, 420f, 1100f, 500f, 1.2f, 0.36f, seed + 1);
                    return LookFoley.Finish(b, 0.8f);

                // ---- a miss: the same air, longer and thinner, and cloth that catches up
                case BlowSet.MissLight:
                case BlowSet.MissHeavy:
                    bool big = set == BlowSet.MissHeavy;
                    b = AudioSynth.Buf(big ? 0.62f : 0.42f);
                    LookFoley.Sweep(b, 0f, big ? 0.5f : 0.32f, big ? 700f : 1500f, big ? 420f : 900f, big ? 130f : 320f, 0.8f, 1f, seed);
                    LookFoley.Sweep(b, big ? 0.2f : 0.12f, 0.16f + 0.04f * r, 1100f, 1900f, 900f, 1.6f, 0.34f, seed + 1);
                    return LookFoley.Finish(b, 0.5f);

                // ---- contact
                case BlowSet.Flesh:
                    b = AudioSynth.Buf(0.26f);
                    AudioSynth.Noise(b, 0f, 0.07f, 1f, 0.0008f, 0.011f + 0.004f * r, 1700f, 120f, seed);
                    AudioSynth.Noise(b, 0.004f + 0.004f * r2, 0.06f, 0.6f, 0.0006f, 0.008f, 4200f, 900f, seed + 1);
                    LookFoley.Thud(b, 0f, 0.03f, 185f * tune, 88f, 0.9f);
                    LookFoley.Sweep(b, 0.012f, 0.07f, 1300f, 620f, 380f, 1f, 0.4f, seed + 2);
                    return LookFoley.Finish(b, 0.88f);
                case BlowSet.Armor:
                    b = AudioSynth.Buf(0.5f);
                    AudioSynth.Noise(b, 0f, 0.04f, 0.9f, 0.0005f, 0.006f, 6500f, 700f, seed);
                    LookFoley.Modes(b, 0f, new[] { 412f, 688f, 1126f, 1871f, 2660f, 3710f }, new[] { 0.36f, 0.4f, 0.34f, 0.24f, 0.16f, 0.09f }, new[] { 0.085f, 0.07f, 0.055f, 0.04f, 0.03f, 0.02f }, 1f, seed);
                    LookFoley.Modes(b, 0.032f + 0.018f * r2, new[] { 530f, 910f, 1540f }, new[] { 0.2f, 0.18f, 0.12f }, new[] { 0.05f, 0.036f, 0.024f }, 0.8f, seed + 1);
                    LookFoley.Thud(b, 0f, 0.028f, 210f, 105f, 0.5f);
                    return LookFoley.Finish(b, 0.88f);
                case BlowSet.Stone:
                    b = AudioSynth.Buf(0.46f);
                    AudioSynth.Noise(b, 0f, 0.09f, 1f, 0.0006f, 0.016f, 2600f, 160f, seed);
                    LookFoley.Modes(b, 0f, new[] { 238f, 395f, 742f }, new[] { 0.42f, 0.3f, 0.16f }, new[] { 0.036f, 0.026f, 0.016f }, 1f, seed);
                    LookFoley.Grains(b, 0.03f, 0.26f, 12, 4400f, 700f, 0.42f, seed + 1);
                    return LookFoley.Finish(b, 0.88f);
                case BlowSet.Crystal:
                    b = AudioSynth.Buf(0.75f);
                    AudioSynth.Noise(b, 0f, 0.03f, 1f, 0.0004f, 0.005f, 9000f, 1800f, seed);
                    LookFoley.Modes(b, 0f, new[] { 1382f, 2093f, 3167f, 4428f, 6120f }, new[] { 0.3f, 0.3f, 0.22f, 0.15f, 0.08f }, new[] { 0.17f, 0.13f, 0.09f, 0.06f, 0.035f }, 1f, seed);
                    LookFoley.Grains(b, 0.015f, 0.2f, 10, 9500f, 2800f, 0.4f, seed + 1);
                    LookFoley.Thud(b, 0f, 0.024f, 240f, 130f, 0.4f);
                    return LookFoley.Finish(b, 0.86f);
                case BlowSet.Shield:
                    b = AudioSynth.Buf(0.6f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.7f, 0.0006f, 0.009f, 3800f, 300f, seed);
                    AudioSynth.Tone(b, 0f, 0.34f, 560f * tune, 330f, 0.4f, 0.002f, 0.09f, AudioSynth.Wave.Triangle, 38f, 0.012f);
                    LookFoley.Modes(b, 0f, new[] { 612f, 918f, 1377f, 2065f }, new[] { 0.26f, 0.22f, 0.16f, 0.09f }, new[] { 0.12f, 0.1f, 0.07f, 0.045f }, 1f, seed);
                    LookFoley.Thud(b, 0f, 0.03f, 150f, 80f, 0.5f);
                    return LookFoley.Finish(b, 0.86f);
                case BlowSet.Smoke:
                    b = AudioSynth.Buf(0.42f);
                    LookFoley.Sweep(b, 0f, 0.24f + 0.05f * r, 900f, 380f, 170f, 0.9f, 1f, seed);
                    LookFoley.Thud(b, 0f, 0.05f, 120f, 58f, 0.7f);
                    AudioSynth.Noise(b, 0f, 0.05f, 0.4f, 0.001f, 0.01f, 1500f, 200f, seed + 1);
                    return LookFoley.Finish(b, 0.64f);
                case BlowSet.Edge:
                    b = AudioSynth.Buf(0.24f);
                    LookFoley.Sweep(b, 0f, 0.075f + 0.02f * r, 5600f, 3900f, 2300f, 0.8f, 1f, seed);
                    LookFoley.Modes(b, 0f, new[] { 3890f, 5720f }, new[] { 0.09f, 0.06f }, new[] { 0.045f, 0.03f }, 1f, seed);
                    return LookFoley.Finish(b, 0.62f);

                // ---- weight
                case BlowSet.WeightLight:
                    b = AudioSynth.Buf(0.22f);
                    LookFoley.Thud(b, 0f, 0.03f + 0.012f * r2, 98f + 20f * r, 56f + 12f * r2, 1f);
                    return LookFoley.Finish(b, 0.85f);
                case BlowSet.WeightMid:
                    b = AudioSynth.Buf(0.34f);
                    LookFoley.Thud(b, 0f, 0.05f + 0.018f * r2, 83f + 20f * r, 42f + 13f * r2, 1f);
                    AudioSynth.Noise(b, 0f, 0.08f, 0.35f, 0.001f, 0.018f, 420f, 40f, seed);
                    return LookFoley.Finish(b, 0.9f);
                case BlowSet.WeightHeavy:
                    b = AudioSynth.Buf(0.62f);
                    LookFoley.Thud(b, 0f, 0.088f + 0.026f * r2, 72f + 17f * r, 32f + 9f * r2, 1f);
                    LookFoley.Thud(b, 0.004f, 0.03f, 170f, 90f, 0.4f);
                    AudioSynth.Noise(b, 0f, 0.2f, 0.4f, 0.001f, 0.04f, 380f, 30f, seed, 0.5f);
                    AudioSynth.Drive(b, 1.5f);
                    return LookFoley.Finish(b, 0.94f);

                // ---- crystal, guard, finisher
                case BlowSet.Ring:
                    b = AudioSynth.Buf(1.5f);
                    LookFoley.Modes(b, 0f, new[] { 880f, 1320f, 1762f, 2643f, 3524f, 5280f }, new[] { 0.3f, 0.26f, 0.24f, 0.16f, 0.1f, 0.05f }, new[] { 0.34f, 0.28f, 0.22f, 0.15f, 0.1f, 0.06f }, 1f, seed);
                    LookFoley.Grains(b, 0.02f, 0.4f, 9, 9500f, 3200f, 0.12f, seed + 1);
                    AudioSynth.Echo(b, 0.11f + 0.02f * r, 0.26f, 2);
                    return LookFoley.Finish(b, 0.7f);
                case BlowSet.Block:
                    b = AudioSynth.Buf(0.95f);
                    AudioSynth.Noise(b, 0f, 0.03f, 1f, 0.0004f, 0.005f, 8500f, 900f, seed);
                    LookFoley.Modes(b, 0f, new[] { 1178f, 1791f, 2514f, 3392f, 4627f }, new[] { 0.32f, 0.34f, 0.28f, 0.2f, 0.12f }, new[] { 0.19f, 0.15f, 0.11f, 0.075f, 0.05f }, 1f, seed);
                    LookFoley.Thud(b, 0f, 0.034f, 190f, 92f, 0.6f);
                    return LookFoley.Finish(b, 0.9f);
                case BlowSet.Parry:
                    b = AudioSynth.Buf(1.7f);
                    AudioSynth.Noise(b, 0f, 0.025f, 1f, 0.0003f, 0.004f, 0f, 2200f, seed);
                    LookFoley.Modes(b, 0f, new[] { 1561f, 2338f, 3295f, 4481f, 6108f, 7730f }, new[] { 0.3f, 0.34f, 0.3f, 0.22f, 0.14f, 0.07f }, new[] { 0.36f, 0.3f, 0.21f, 0.14f, 0.09f, 0.05f }, 1f, seed);
                    LookFoley.Sweep(b, 0.004f, 0.19f, 2800f, 6200f, 4600f, 0.6f, 0.45f, seed + 1);
                    LookFoley.Thud(b, 0f, 0.03f, 230f, 120f, 0.35f);
                    AudioSynth.Echo(b, 0.137f + 0.015f * r, 0.2f, 2);
                    return LookFoley.Finish(b, 0.92f);
                case BlowSet.Break:
                    b = AudioSynth.Buf(1.1f);
                    AudioSynth.Noise(b, 0f, 0.09f, 1f, 0.0005f, 0.016f, 5200f, 300f, seed);
                    LookFoley.Modes(b, 0f, new[] { 548f, 861f, 1294f, 1987f, 2890f }, new[] { 0.34f, 0.34f, 0.26f, 0.18f, 0.1f }, new[] { 0.2f, 0.15f, 0.11f, 0.07f, 0.045f }, 1f, seed);
                    LookFoley.Modes(b, 0.075f + 0.02f * r, new[] { 497f, 772f, 1180f }, new[] { 0.26f, 0.22f, 0.14f }, new[] { 0.12f, 0.09f, 0.06f }, 0.8f, seed + 1);
                    LookFoley.Thud(b, 0f, 0.09f, 104f, 40f, 0.9f);
                    LookFoley.Grains(b, 0.05f, 0.3f, 9, 6000f, 1200f, 0.26f, seed + 2);
                    return LookFoley.Finish(b, 0.93f);
                default:
                    // The finisher: a low burst that opens into a long ring, with the air rushing back afterwards.
                    b = AudioSynth.Buf(2.6f);
                    LookFoley.Thud(b, 0f, 0.2f, 86f * tune, 29f, 1f);
                    LookFoley.Thud(b, 0.003f, 0.04f, 210f, 96f, 0.6f);
                    AudioSynth.Noise(b, 0f, 0.5f, 0.75f, 0.0008f, 0.075f, 2300f, 60f, seed, 0.4f);
                    LookFoley.Grains(b, 0.03f, 0.55f, 18, 6500f, 1000f, 0.3f, seed + 1);
                    LookFoley.Modes(b, 0.012f, new[] { 587f, 880f, 1174f, 1761f, 2637f, 3522f }, new[] { 0.13f, 0.17f, 0.15f, 0.12f, 0.08f, 0.05f }, new[] { 0.5f, 0.42f, 0.34f, 0.24f, 0.16f, 0.1f }, 1f, seed);
                    LookFoley.Sweep(b, 0.16f, 0.95f, 260f, 900f, 180f, 1f, 0.24f, seed + 2);
                    AudioSynth.Echo(b, 0.19f, 0.2f, 2);
                    AudioSynth.Drive(b, 1.3f);
                    return LookFoley.Finish(b, 0.96f);
            }
        }
    }
}
