using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the rite at a Veyari stone: where the pet stands, when what happens and how the camera goes round. All
    /// places are in the frame of the stone (its front is +z, the hollow for the hand is on the front), all angles in degrees
    /// from its front. The times belong to PetRiteFx, which draws the cocoon. Engine-free and tested by RiteRulesTests.
    /// </summary>
    public static class RiteRules
    {
        /// <summary>His hand leaves the stone, both palms point at the pet, the cocoon is closed, it breaks, it is over.</summary>
        public const float HandOff = 1.15f, Palms = 1.55f, Closed = 3.1f, Break = 6.2f;

        /// <summary>Until this second the camera is close to his hand on the stone, then it cuts to the wide view.</summary>
        public const float Cut = 1.1f;

        /// <summary>The camera goes round once between these two seconds. Behind the stone it goes faster.</summary>
        public const float RoundFrom = 1.1f, RoundTo = 7.7f, RoundStart = -25f;

        /// <summary>Where he stands before the stone, and the height and depth of the hollow.</summary>
        public const float HandStand = 1.02f, HollowHigh = 1.3f, HollowDeep = 0.56f;

        /// <summary>The way the new shape looks: slantwise past the stone, toward the camera that comes round.</summary>
        public const float Heading = -60f;

        /// <summary>The title of the new shape comes up here and stays this long.</summary>
        public const float TitleAt = 6.9f, TitleFor = 3.2f;

        /// <summary>The old shape shrinks into the light between these seconds; the new one grows out of it in this time.</summary>
        public const float ShrinkFrom = 1.7f, ShrinkShare = 0.62f, GrowIn = 0.5f;

        private const float FastAt = 0.587f, FastWide = 0.12f, FastShare = 0.2f;

        /// <summary>The width of the cocoon round a body of this height (the same rule as PetRiteFx).</summary>
        public static float Cocoon(float tall)
        {
            float h = Mathf.Clamp(1.2f * tall + 0.9f, 1.6f, 6.5f);
            return Mathf.Max(0.42f * h, 0.45f * tall + 0.4f) * 1.16f;
        }

        /// <summary>The middle of the pet's place: before the stone, far enough that the cocoon does not close over him.</summary>
        public static float Place(float tall) { return Mathf.Max(3f, HandStand + 0.9f + Cocoon(tall)); }

        /// <summary>
        /// Where he stands when the cocoon has broken: beside the head of the new shape, on the side away from the camera and far
        /// enough out that its muzzle does not cover him.
        /// </summary>
        public static Vector3 Beside(float tall, PetSize size, float halfWidth)
        {
            return new Vector3(0f, 0f, Place(tall)) + Dir(Heading) * (size.Front * 0.6f) + Dir(Heading - 90f) * Mathf.Max(halfWidth + 1f, size.Front * 0.86f - 0.5f);
        }

        /// <summary>
        /// How far the camera keeps from the pet, so that the whole new shape is in the picture. lift is how high it hovers (0 for
        /// one that walks).
        /// </summary>
        public static float CameraAway(PetSize size, float lift)
        {
            return Mathf.Max(4.6f, Mathf.Max(1.55f * size.High + 0.9f * lift + 2.7f, Mathf.Max(size.Front + 3.4f, 0.5f * size.Long + 2.8f)));
        }

        /// <summary>The way round: once.</summary>
        public static float CameraTurn(float t)
        {
            float u = Mathf.Clamp01((t - RoundFrom) / (RoundTo - RoundFrom));
            float share = (1f - FastShare) * u + FastShare * Smooth((u - FastAt + FastWide * 0.5f) / FastWide);
            return RoundStart + 360f * share;
        }

        /// <summary>The height of the wide camera: level with the breast of the new shape, and low before it at the end.</summary>
        public static float CameraHigh(float t, PetSize size, float lift)
        {
            return Mathf.Lerp(0.42f * size.High + 0.7f, 0.12f * size.High + 0.35f + 0.4f * lift, Smooth((t - 6f) / 2.2f));
        }

        /// <summary>The place of the camera at a second of the rite.</summary>
        public static Vector3 Camera(float t, float tall, PetSize size, float lift)
        {
            // Over his right shoulder: the palm on the stone, slowly closer.
            if (t < Cut) return Vector3.Lerp(new Vector3(-1.75f, 1.80f, 2.35f), new Vector3(-1.45f, 1.70f, 2.0f), t / Cut);
            Vector3 at = Dir(CameraTurn(t)) * (CameraAway(size, lift) * Mathf.Lerp(1f, 0.94f, Smooth((t - 7f) / 3f)));
            return new Vector3(at.x, CameraHigh(t, size, lift), Place(tall) + at.z);
        }

        /// <summary>What the camera looks at: his hand on the stone, then the middle of the cocoon, then the breast of the new shape.</summary>
        public static Vector3 CameraLook(float t, float tall, PetSize size, float lift)
        {
            if (t < Cut) return new Vector3(0f, HollowHigh + 0.05f, HollowDeep);
            Vector3 place = new Vector3(0f, 0f, Place(tall));
            Vector3 middle = place + Vector3.up * (0.55f * tall + 0.35f);
            Vector3 breast = place + Vector3.up * (0.46f * size.High + lift) + Dir(Heading) * ((size.Front - size.Back) * 0.2f);
            return Vector3.Lerp(middle, breast, Smooth((t - Break) / 1f));
        }

        /// <summary>The camera looks this far ahead on its way round, in steps of this many seconds, and never rises higher than this.</summary>
        public const float CraneStep = 0.25f, CraneReach = 1.3f, CraneMost = 4.2f;
        public const int CraneCount = 45;

        /// <summary>
        /// How much higher the camera stands at a second of the rite. need holds, step by step along its way, how far it has to
        /// rise to see over what stands there. It starts to rise well before and comes down again after, never in a jump.
        /// </summary>
        public static float Crane(float[] need, float t)
        {
            if (need == null || t < Cut) return 0f;
            float up = 0f;
            for (int i = 0; i < need.Length; i++)
                if (need[i] > 0f) up = Mathf.Max(up, need[i] * Smooth(1f - (Mathf.Abs(i * CraneStep - t) - CraneStep) / CraneReach));
            return Mathf.Min(up, CraneMost);
        }

        /// <summary>The width of the lens: close on the hand at first; it opens for a great body, whose wings and crown need more room than the ground gives.</summary>
        public static float CameraLens(float t, PetSize size)
        {
            return t < Cut ? 40f : 50f + 11f * Smooth((t - Break + 0.4f) / 1.2f) * Mathf.Clamp01((size.High - 2.6f) / 1.6f);
        }

        /// <summary>How much of the old shape has gone into the light, and how much of the new one is still in it (0 whole, 1 gone).</summary>
        public static float InLight(float t)
        {
            if (t < Break) return ShrinkShare * Smooth((t - ShrinkFrom) / (Closed - ShrinkFrom));
            float k = Mathf.Clamp01((t - Break) / GrowIn);
            return ShrinkShare * (1f - k) * (1f - k);
        }

        /// <summary>A direction on the ground from an angle in degrees (0 is the front of the stone, 90 its right side seen from it).</summary>
        public static Vector3 Dir(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }
    }
}
