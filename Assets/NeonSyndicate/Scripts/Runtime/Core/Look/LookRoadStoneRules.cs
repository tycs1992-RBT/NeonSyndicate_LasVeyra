using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What lies under a point of a road, from the kerb to the middle.</summary>
    public enum RoadStoneZone { Setts, Track, LaneCourse, Middle, Standing, Gutter }

    /// <summary>
    /// The plain rules of the stone roads (no engine calls): where the wheel tracks, lane courses, the middle band and the
    /// gutter lie across a road, how a junction's size travels in its mesh, and which crystal colour a land inlays. The
    /// shader (Resources/Look/Shaders/LookRoadPattern.hlsl) uses the same numbers; change both together.
    /// </summary>
    public static class LookRoadStoneRules
    {
        /// <summary>Half the width of a wheel track of long slabs.</summary>
        public const float TrackHalf = 0.62f;
        /// <summary>Width of the gutter courses along the kerb (the lit kerb channel lies inside it).</summary>
        public const float Gutter = 0.95f;
        /// <summary>Half the width of the pale stretcher course between two lanes.</summary>
        public const float CourseHalf = 0.085f;
        /// <summary>Depth of a crossing band, along the road.</summary>
        public const float CrossingDepth = 3.4f;
        /// <summary>A junction's half size rides in its uv as whole steps of this many per metre, times PackStep.</summary>
        public const float PackPerMetre = 8f, PackStep = 64f;

        /// <summary>The number the shader knows a kind of road by.</summary>
        public static int KindIndex(RoadKind kind)
        {
            switch (kind)
            {
                case RoadKind.Street: return 0;
                case RoadKind.Avenue: return 1;
                case RoadKind.Boulevard: return 2;
                case RoadKind.Highway: return 3;
                default: return 4;
            }
        }

        /// <summary>Metres from the middle of the road to the middle of a lane (lane 0 is the inner one): where traffic runs.</summary>
        public static float LaneCentre(float median, float laneWidth, int lane)
        {
            return median * 0.5f + (lane + 0.5f) * laneWidth;
        }

        /// <summary>Half the width of the pale middle band.</summary>
        public static float MiddleHalf(float median) { return Mathf.Max(median * 0.5f, 0.20f); }

        /// <summary>Metres between two cut crystal lozenges of the middle line (0: this road has none).</summary>
        public static float LozengeEvery(RoadKind kind, float median)
        {
            if (median > 1.5f) return 0f;
            return kind == RoadKind.Rural ? 18f : 9f;
        }

        /// <summary>What lies across metres from the middle of a road (the sign of across does not matter).</summary>
        public static RoadStoneZone Zone(RoadKind kind, float halfWidth, int lanes, float median, float laneWidth, float across)
        {
            float ax = Mathf.Abs(across);
            bool rural = kind == RoadKind.Rural;
            if (!rural && halfWidth - ax < Gutter) return RoadStoneZone.Gutter;
            if (ax < MiddleHalf(median)) return RoadStoneZone.Middle;
            if (lanes > 1 || kind == RoadKind.Street)
            {
                float k = Mathf.Clamp(Mathf.Round((ax - median * 0.5f) / laneWidth), 1f, kind == RoadKind.Street ? lanes : lanes - 1);
                if (Mathf.Abs(ax - (median * 0.5f + k * laneWidth)) < CourseHalf) return RoadStoneZone.LaneCourse;
            }
            if (!rural)
            {
                int lane = Mathf.Clamp(Mathf.FloorToInt((ax - median * 0.5f) / laneWidth), 0, lanes - 1);
                if (Mathf.Abs(ax - LaneCentre(median, laneWidth, lane)) < TrackHalf) return RoadStoneZone.Track;
            }
            if (kind == RoadKind.Street && ax > laneWidth + 0.09f) return RoadStoneZone.Standing;
            return RoadStoneZone.Setts;
        }

        /// <summary>How light a zone is beside the plain setts (1): the far look of a road is a light band, darker tracks, a dark edge.</summary>
        public static float Tone(RoadStoneZone zone)
        {
            switch (zone)
            {
                case RoadStoneZone.Track: return 0.56f;
                case RoadStoneZone.Gutter: return 0.60f;
                case RoadStoneZone.LaneCourse: return 1.20f;
                case RoadStoneZone.Middle: return 1.22f;
                case RoadStoneZone.Standing: return 0.94f;
                default: return 0.94f;
            }
        }

        /// <summary>One uv number of a junction corner: metres from the middle, with the half size riding on top.</summary>
        public static float Pack(float local, float half)
        {
            return local + PackStep * Mathf.Round(half * PackPerMetre);
        }

        /// <summary>The half size a packed uv number carries.</summary>
        public static float PackedHalf(float packed) { return Mathf.Round(packed / PackStep) / PackPerMetre; }

        /// <summary>The metres from the middle a packed uv number carries.</summary>
        public static float PackedLocal(float packed) { return packed - PackStep * Mathf.Round(packed / PackStep); }

        /// <summary>The deep colour of a family's crystal as the road inlays it (never plain white).</summary>
        public static Color Crystal(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return new Color(1.0f, 0.33f, 0.06f);
                case WarFamily.Storm: return new Color(0.12f, 0.86f, 0.78f);
                case WarFamily.Void: return new Color(0.50f, 0.20f, 1.0f);
                default: return new Color(0.30f, 0.66f, 1.0f);
            }
        }

        /// <summary>True when every fourth lamp post, counted by its place, hangs a chain or a banner.</summary>
        public static bool LampHangs(float x, float z)
        {
            int k = Mathf.FloorToInt(x * 0.37f) * 7 + Mathf.FloorToInt(z * 0.37f) * 13;
            return ((k % 4) + 4) % 4 == 0;
        }
    }
}
