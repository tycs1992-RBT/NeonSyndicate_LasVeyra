using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain numbers of the seven skiff hulls (no engine calls). They mirror the table TYPES in
    /// tools/look/blender/kit_hulls.py: where the two lantern crystals sit in their brass claws at the stem, where the one
    /// long ember crystal lies in its cradle at the stern, and the limits every hull keeps to (the old box, the fins, the
    /// triangle budgets). All places are in the model's own metres: x to the right, y up, z ahead.
    /// </summary>
    public static class LookHullRules
    {
        /// <summary>The most triangles of a body with both doors: near, in the middle distance and far away.</summary>
        public const int NearTriangles = 9000, MiddleTriangles = 1600, FarTriangles = 350;
        /// <summary>How far the hull may leave the old box on each side, and how far a thin tip of stem or stern may.</summary>
        public const float BoxSlack = 0.06f, TipSlack = 0.25f;
        /// <summary>How far a stern fin may stand over the old rear deck.</summary>
        public const float FinRise = 0.35f;
        /// <summary>The share of the screen height at which the middle body, the far body and nothing is drawn.</summary>
        public const float MiddleBelow = 0.20f, FarBelow = 0.055f, GoneBelow = 0.006f;
        /// <summary>The lantern crystal: a slim upright shard. The ember crystal: a long lying one.</summary>
        public const float LanternRadius = 0.036f, LanternHeight = 0.28f, EmberRadius = 0.05f;

        /// <summary>True for the seven body styles that are skiffs.</summary>
        public static bool Has(BodyStyle s)
        {
            return s == BodyStyle.Sedan || s == BodyStyle.Hatch || s == BodyStyle.Coupe || s == BodyStyle.Wedge || s == BodyStyle.SUV || s == BodyStyle.Pickup || s == BodyStyle.Van;
        }

        /// <summary>The middle of the right lantern crystal (the left one is mirrored).</summary>
        public static Vector3 Lantern(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return new Vector3(0.21f, 1.17f, 2.42f);
                case BodyStyle.Hatch: return new Vector3(0.20f, 0.70f, 1.97f);
                case BodyStyle.Coupe: return new Vector3(0.56f, 0.80f, 2.40f);
                case BodyStyle.Wedge: return new Vector3(0.15f, 0.47f, 2.42f);
                case BodyStyle.SUV: return new Vector3(0.24f, 1.34f, 2.47f);
                case BodyStyle.Pickup: return new Vector3(0.26f, 1.24f, 2.75f);
                case BodyStyle.Van: return new Vector3(0.26f, 1.22f, 2.77f);
                default: return Vector3.zero;
            }
        }

        /// <summary>The right end of the ember crystal (it runs to the mirrored point on the left).</summary>
        public static Vector3 Ember(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return new Vector3(0.24f, 0.90f, -2.46f);
                case BodyStyle.Hatch: return new Vector3(0.20f, 0.84f, -2.03f);
                case BodyStyle.Coupe: return new Vector3(0.26f, 0.70f, -2.52f);
                case BodyStyle.Wedge: return new Vector3(0.30f, 0.70f, -2.40f);
                case BodyStyle.SUV: return new Vector3(0.26f, 1.06f, -2.48f);
                case BodyStyle.Pickup: return new Vector3(0.30f, 0.98f, -2.76f);
                case BodyStyle.Van: return new Vector3(0.30f, 0.90f, -2.78f);
                default: return Vector3.zero;
            }
        }

        /// <summary>The box the model was made in: width, height, length (the same numbers as the motor bodies before).</summary>
        public static Vector3 Box(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return new Vector3(1.86f, 1.45f, 4.7f);
                case BodyStyle.Hatch: return new Vector3(1.75f, 1.48f, 3.9f);
                case BodyStyle.Coupe: return new Vector3(1.94f, 1.33f, 4.85f);
                case BodyStyle.Wedge: return new Vector3(2.0f, 1.13f, 4.62f);
                case BodyStyle.SUV: return new Vector3(1.98f, 1.82f, 4.75f);
                case BodyStyle.Pickup: return new Vector3(1.98f, 1.83f, 5.3f);
                case BodyStyle.Van: return new Vector3(2.02f, 2.20f, 5.3f);
                default: return Vector3.zero;
            }
        }

        /// <summary>The clearance the model was made with.</summary>
        public static float Clearance(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Coupe: return 0.16f;
                case BodyStyle.Wedge: return 0.14f;
                case BodyStyle.SUV:
                case BodyStyle.Pickup: return 0.30f;
                default: return 0.20f;
            }
        }

        /// <summary>How high the rear deck of the motor body stood (the wagon and the carrier have a roof to the stern instead).</summary>
        public static float OldDeck(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return 0.74f;
                case BodyStyle.Hatch: return 0.88f;
                case BodyStyle.Coupe: return 0.62f;
                case BodyStyle.Wedge: return 0.72f;
                case BodyStyle.Pickup: return 1.00f;
                default: return Box(s).y;
            }
        }

        /// <summary>Where the cabin ends behind (its glass and roof may stand higher than a fin).</summary>
        public static float CabinBack(BodyStyle s)
        {
            switch (s)
            {
                case BodyStyle.Sedan: return -1.62f;
                case BodyStyle.Hatch: return -1.84f;
                case BodyStyle.Coupe: return -1.72f;
                case BodyStyle.Wedge: return -1.35f;
                case BodyStyle.SUV: return -2.26f;
                case BodyStyle.Pickup: return -0.64f;
                default: return -2.60f;
            }
        }

        /// <summary>The most triangles a level of the body may have with its two doors.</summary>
        public static int Budget(int level) { return level <= 0 ? NearTriangles : level == 1 ? MiddleTriangles : FarTriangles; }

        /// <summary>The name of the hull part of a style.</summary>
        public static string Part(BodyStyle s) { return "car_" + s.ToString().ToLowerInvariant(); }
    }
}
