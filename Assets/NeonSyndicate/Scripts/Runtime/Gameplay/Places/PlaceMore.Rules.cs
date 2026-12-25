using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain numbers of the second dressing of the hidden places: which places have a part, how large the Artifact
    /// stands and how slowly it turns, the keeper's disc and the two pointed windows of light behind him, and the check
    /// that no new solid thing stands in the way. Engine free, so the EditMode tests can read it.
    /// </summary>
    public static class PlaceMoreRules
    {
        /// <summary>The places that have a second dressing part.</summary>
        public static readonly string[] Places = { "rime", "well" };

        /// <summary>The most surfaces one part may have (one draw call each).</summary>
        public const int MostSurfaces = 8;

        /// <summary>The most triangles one part may have.</summary>
        public const int MostTriangles = 60000;

        /// <summary>The least room between a new solid thing and the way he walks, in metres.</summary>
        public const float LeastRoom = 1.2f;

        /// <summary>Degrees a second the Artifact turns over its plinth (it was 40).</summary>
        public const float PrizeTurn = 14f;

        /// <summary>How high its beam stands, and how wide at the foot and at the top.</summary>
        public const float BeamHeight = 6f, BeamFoot = 0.55f, BeamTop = 0.22f;

        /// <summary>The keeper's disc: radius, height, and how far its lit rim reaches over the floor.</summary>
        public const float DiscRadius = 2.4f, DiscHeight = 0.1f, DiscGlow = 0.9f;

        /// <summary>The two windows of light behind him: how far beside the door, width, foot, where the point begins, the point.</summary>
        public const float PaneAside = 3.9f, PaneWidth = 3f, PaneFoot = 0.5f, PaneSpring = 4.6f, PaneTop = 6.6f;

        /// <summary>True when the place has a second dressing part.</summary>
        public static bool Known(string place)
        {
            for (int i = 0; i < Places.Length; i++) if (Places[i] == place) return true;
            return false;
        }

        /// <summary>The kit part of a place.</summary>
        public static string PartName(string place) { return "place_" + place + "_more"; }

        /// <summary>The Artifact on its plinth stands three times as large as it did.</summary>
        public static float PrizeSize(float before) { return before * 3f; }

        /// <summary>How high the larger Artifact floats over the shrine spot while it rises (t from 0 to 1).</summary>
        public static float PrizeLift(float t) { return 0.45f + 1.15f * Mathf.Clamp01(t); }

        /// <summary>The drawn lines of a floor burn at a third of what they did.</summary>
        public static float FloorLine(float before) { return before / 3f; }

        /// <summary>The angle (radians) beside the door at which a window of light stands on a round wall of this radius.</summary>
        public static float PaneAngle(float radius) { return Mathf.Asin(Mathf.Clamp(PaneAside / Mathf.Max(radius, PaneAside + 0.1f), -1f, 1f)); }

        /// <summary>The outline of a pointed window as pairs of across and up: foot left, up, over the point, down to foot right.</summary>
        public static float[] Lancet(float width, float foot, float spring, float top, int steps)
        {
            if (steps < 2) steps = 2;
            int count = 2 * steps + 3;
            float[] p = new float[count * 2];
            float half = width * 0.5f;
            int k = 0;
            p[k++] = -half; p[k++] = foot;
            p[k++] = -half; p[k++] = spring;
            for (int i = 1; i < steps; i++)
            {
                float f = (float)i / steps;
                p[k++] = -half * Mathf.Pow(1f - f, 0.6f); p[k++] = spring + (top - spring) * Mathf.Sin(f * Mathf.PI * 0.5f);
            }
            p[k++] = 0f; p[k++] = top;
            for (int i = steps - 1; i >= 1; i--)
            {
                float f = (float)i / steps;
                p[k++] = half * Mathf.Pow(1f - f, 0.6f); p[k++] = spring + (top - spring) * Mathf.Sin(f * Mathf.PI * 0.5f);
            }
            p[k++] = half; p[k++] = spring;
            p[k++] = half; p[k++] = foot;
            return p;
        }

        /// <summary>The solid boxes of a place (seven numbers each: centre, size, turn), or an empty table.</summary>
        public static float[] Solids(string place)
        {
            return place == "rime" ? PlaceMoreData.RimeSolids : place == "well" ? PlaceMoreData.WellSolids : new float[0];
        }

        /// <summary>The way he walks through a place as pairs of x and z, or an empty table.</summary>
        public static float[] Path(string place)
        {
            return place == "rime" ? PlaceMoreData.RimePath : place == "well" ? PlaceMoreData.WellPath : new float[0];
        }

        /// <summary>The least room, seen from above, between any solid box and the way he walks (99 when there is nothing to measure).</summary>
        public static float Room(float[] solids, float[] path)
        {
            float least = 99f;
            if (solids == null || path == null) return least;
            for (int s = 0; s + 6 < solids.Length; s += 7)
            {
                for (int i = 0; i + 3 < path.Length; i += 2)
                {
                    for (int n = 0; n <= 40; n++)
                    {
                        float f = n / 40f;
                        float x = path[i] + (path[i + 2] - path[i]) * f, z = path[i + 1] + (path[i + 3] - path[i + 1]) * f;
                        float dx = Mathf.Max(Mathf.Abs(x - solids[s]) - solids[s + 3] * 0.5f, 0f), dz = Mathf.Max(Mathf.Abs(z - solids[s + 2]) - solids[s + 5] * 0.5f, 0f);
                        least = Mathf.Min(least, Mathf.Sqrt(dx * dx + dz * dz));
                    }
                }
            }
            return least;
        }
    }
}
