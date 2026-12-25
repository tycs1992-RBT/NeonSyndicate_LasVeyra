using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pure rules of the foe rim (F5): how strong the thin edge of family colour round an enemy is by night, in a dark
    /// hall and in the Veil, how it widens with distance, and how a body's rendering layer word carries it to the shaders.
    /// The same numbers are written out in LookFoeRim (LookCommon.hlsl); change both together.
    /// </summary>
    public static class LookFoeRules
    {
        /// <summary>The first of the three bits that hold the colour code (0 none, 1 Ember, 2 Storm, 3 Void, 4 Glass, 5 neutral).</summary>
        public const int Shift = 24;
        /// <summary>Set on the enemy the player has locked: one and a half times the rim.</summary>
        public const uint LockBit = 1u << 27;
        /// <summary>The first of the two bits that count how far a blow is wound up (0 to 3: up to twice the rim).</summary>
        public const int WindShift = 28;
        /// <summary>Set on small bodies that come in hundreds: half the rim.</summary>
        public const uint HalfBit = 1u << 30;
        /// <summary>Every bit this look owns. No light layer or decal of the project uses them (light layers are off).</summary>
        public const uint AllBits = (7u << Shift) | LockBit | (3u << WindShift) | HalfBit;
        /// <summary>The code of a foe without a family: a warm neutral.</summary>
        public const int Neutral = 5;

        public const float Night = 0.6f, WetNight = 0.7f, Hall = 0.5f, Veil = 1f;
        /// <summary>Metres at which the rim is at its widest, and the metres between which it fades away.</summary>
        public const float WideAt = 25f, FadeFrom = 60f, FadeTo = 80f;
        /// <summary>The power of the edge term close by and at WideAt.</summary>
        public const float NearPower = 4.2f, WidePower = 1.15f;
        /// <summary>Close to the eye the outline is weaker: a body two metres away must keep its own colours.</summary>
        public const float NearShare = 0.55f, NearFullAt = 10f;
        /// <summary>How much of the picture's opened eye is taken back out of the rim (LookEyeDim).</summary>
        public const float EyeShare = 0.75f;
        public const float LockGain = 1.5f, WindGain = 2f, HalfGain = 0.5f;

        /// <summary>The code of a family index (0 Ember, 1 Storm, 2 Void, 3 Glass); anything else is the neutral.</summary>
        public static int Code(int family) { return family >= 0 && family <= 3 ? family + 1 : Neutral; }

        /// <summary>The clear colour of a code, as the shader lays it on the edge.</summary>
        public static Vector3 Tint(int code)
        {
            switch (code)
            {
                case 1: return new Vector3(1f, 0.27f, 0.05f);
                case 2: return new Vector3(0.20f, 0.93f, 0.86f);
                case 3: return new Vector3(0.62f, 0.30f, 1f);
                case 4: return new Vector3(0.50f, 0.80f, 1f);
                case 5: return new Vector3(1f, 0.55f, 0.25f);
                default: return Vector3.zero;
            }
        }

        /// <summary>The bits a body carries: its code, whether it is locked, how far its blow is wound up (0 to 3), half strength.</summary>
        public static uint Word(int code, bool locked, int wind, bool small)
        {
            if (code <= 0 || code > 7) return 0u;
            uint w = (uint)code << Shift;
            if (locked) w |= LockBit;
            w |= (uint)Mathf.Clamp(wind, 0, 3) << WindShift;
            if (small) w |= HalfBit;
            return w;
        }

        /// <summary>A renderer's mask with this look's bits replaced by the word; every other bit stays as it was.</summary>
        public static uint Apply(uint mask, uint word) { return (mask & ~AllBits) | (word & AllBits); }

        /// <summary>The number the swarm's own shader reads from its material (the word shifted down), always half strength.</summary>
        public static float SwarmFoe(int kind) { return (float)(Word(Code(kind & 3), false, 0, true) >> Shift); }

        /// <summary>How far a blow is wound up as the two bits count it.</summary>
        public static int WindLevel(float progress) { return progress <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(progress * 3f), 1, 3); }

        /// <summary>What the shader multiplies the rim of one body with.</summary>
        public static float Gain(uint word)
        {
            float g = (word & LockBit) != 0u ? LockGain : 1f;
            g *= 1f + (WindGain - 1f) * ((word >> WindShift) & 3u) / 3f;
            return (word & HalfBit) != 0u ? g * HalfGain : g;
        }

        /// <summary>
        /// The strength to steer to. All inputs are 0 to 1: night, wetness, how far the eye is under a roof or underground,
        /// how far the world has shifted into the Veil. By day in the open it is zero and no picture changes.
        /// </summary>
        public static float Strength(float night, float wet, float hall, float veil)
        {
            night = Mathf.Clamp01(night); wet = Mathf.Clamp01(wet); hall = Mathf.Clamp01(hall); veil = Mathf.Clamp01(veil);
            float open = night * Mathf.Lerp(Night, WetNight, wet);
            float here = Mathf.Max(open, Hall * hall);
            return Mathf.Lerp(here, Veil, veil);
        }

        /// <summary>One step toward the goal; nearly all of the way is done in half a second.</summary>
        public static float Ease(float now, float goal, float dt)
        {
            if (dt <= 0f) return now;
            float next = goal + (now - goal) * Mathf.Exp(-dt * 6f);
            return Mathf.Abs(next - goal) < 0.002f ? goal : next;
        }

        /// <summary>The power of the edge term at a distance: lower far away, so the rim covers more of a small body.</summary>
        public static float Power(float metres) { return Mathf.Lerp(NearPower, WidePower, Mathf.Clamp01(metres / WideAt)); }

        /// <summary>The share of its strength the outline has at a distance.</summary>
        public static float Near(float metres) { return Mathf.Lerp(NearShare, 1f, Mathf.Clamp01(metres / NearFullAt)); }

        /// <summary>1 up to FadeFrom, 0 from FadeTo on.</summary>
        public static float Fade(float metres)
        {
            float t = Mathf.Clamp01((metres - FadeFrom) / (FadeTo - FadeFrom));
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>The edge term of the shader for the cosine between the surface and the eye.</summary>
        public static float Edge(float facing, float metres) { return Mathf.Pow(1f - Mathf.Clamp01(facing), Power(metres)); }

        /// <summary>
        /// How many pixels wide the rim is on each side of a round limb (half as wide as halfWidth metres) at a distance, on a
        /// screen of so many lines with that field of view, counting the pixels where the edge term is above the share.
        /// </summary>
        public static float RimPixels(float metres, float halfWidth, float lines, float fovDegrees, float share)
        {
            float perMetre = lines / (2f * Mathf.Max(0.01f, metres) * Mathf.Tan(fovDegrees * 0.5f * Mathf.Deg2Rad));
            // On a cylinder seen from the side the cosine at the share x of the half width is sqrt(1 - x * x).
            float need = 1f - Mathf.Pow(Mathf.Clamp(share, 0.001f, 0.999f), 1f / Power(metres));
            float inner = Mathf.Sqrt(Mathf.Max(0f, 1f - need * need));
            return (1f - inner) * halfWidth * perMetre;
        }
    }
}
