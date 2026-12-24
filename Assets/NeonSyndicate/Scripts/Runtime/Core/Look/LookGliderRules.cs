using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the numbers of the crystal gliders, the riders' mounts that replace the hover bike bodies (made by
    /// tools/look/blender/kit_gliders.py). Engine free, so the EditMode tests can check them without the game running.
    /// The seat, the grips, the foot rests, the size and the collision still come from BikeModels.
    /// </summary>
    public static class LookGliderRules
    {
        /// <summary>Triangles a glider may have near, in the middle distance and far away.</summary>
        public const int NearTriangles = 7000, MiddleTriangles = 1200, FarTriangles = 300;

        /// <summary>Share of the screen height below which the middle body, the far body and nothing is drawn.</summary>
        public const float MiddleBelow = 0.11f, FarBelow = 0.035f, GoneBelow = 0.004f;

        /// <summary>The horn grips: thickness at the neck and before the hand, the leather grip, and where the hand sits.</summary>
        public const float HornRoot = 0.034f, HornTip = 0.020f, GripRadius = 0.022f, GripLength = 0.11f, GripRise = 0.06f;

        /// <summary>The two skate crystals that hover where the thruster pods were, as shares of the pod radius and length.</summary>
        public const float SkateRadius = 0.42f, SkateHalf = 0.55f;

        /// <summary>The prow crystal (the lamp) and the tail ember (the brake light).</summary>
        public const float ProwRadius = 0.034f, ProwHeight = 0.17f, TailRadius = 0.030f, TailHalf = 0.07f;

        /// <summary>The four gliders: racer (needle), hauler (bull), courier (bird), warden (lantern bearer).</summary>
        public static readonly string[] Parts = { "glider_racer", "glider_hauler", "glider_courier", "glider_warden" };

        /// <summary>The glider of a bike: the wardens' first, then the hauler and the courier by name, the racer otherwise.</summary>
        public static string Part(bool hauler, bool courier, bool warden)
        {
            return warden ? Parts[3] : hauler ? Parts[1] : courier ? Parts[2] : Parts[0];
        }

        /// <summary>The hover bike body that was drawn before, used when a glider file is missing.</summary>
        public static string Old(bool hauler, bool courier)
        {
            return hauler ? "bike_cruiser" : courier ? "bike_courier" : "bike_sport";
        }

        /// <summary>True for a glider part (made on the game's own numbers, so it needs no stretching).</summary>
        public static bool IsGlider(string part)
        {
            return part != null && part.StartsWith("glider_", System.StringComparison.Ordinal);
        }

        /// <summary>The most triangles a level may have (0 near, 1 middle, 2 far).</summary>
        public static int Budget(int level)
        {
            return level <= 0 ? NearTriangles : level == 1 ? MiddleTriangles : FarTriangles;
        }

        /// <summary>
        /// A point of a horn grip in the frame of the handle pivot (x right, y up, z forward), t from 0 at the neck ahead
        /// of the hands to 1 where the leather grip begins. The grip then runs straight out to half the bar width, so the
        /// hand anchor of BikeModels lies inside it.
        /// </summary>
        public static Vector3 Horn(float t, int side, float half, float sweep)
        {
            Vector3 a = new Vector3(side * 0.07f, -0.22f, 0.14f), b = new Vector3(side * half * 0.55f, -0.02f, 0.14f);
            Vector3 c = new Vector3(side * half * 0.85f, 0.07f, 0.05f - sweep * 0.5f), d = new Vector3(side * (half - GripLength), GripRise, -sweep);
            float u = Mathf.Clamp01(t) * 3f;
            int i = Mathf.Min((int)u, 2);
            u -= i;
            Vector3 p0 = i == 0 ? a : i == 1 ? a : b, p1 = i == 0 ? a : i == 1 ? b : c, p2 = i == 0 ? b : i == 1 ? c : d, p3 = i == 0 ? c : d;
            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u) + (3f * p1 - p0 - 3f * p2 + p3) * (u * u * u));
        }

        /// <summary>How thick the horn is at t: it thins from the neck to the hand.</summary>
        public static float HornRadius(float t)
        {
            return Mathf.Lerp(HornRoot, HornTip, Mathf.Clamp01(t));
        }
    }
}
