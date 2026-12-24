using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One crystal island of the sky: which shape and colour it wears, how big it is and where it floats.</summary>
    public struct SkyIsle
    {
        /// <summary>Which of the kit shapes it wears (0 and 1 the large ones, 2 and 3 the middle ones).</summary>
        public int Shape;
        /// <summary>Its family of colour: 0 violet, 1 teal, 2 ember.</summary>
        public int Family;
        /// <summary>Its height from the lowest icicle to the highest tip, metres.</summary>
        public float Size;
        /// <summary>Where it stands round the eye in degrees from north, before it has drifted.</summary>
        public float Bearing;
        /// <summary>Its distance from the eye at full reach, metres (see Reach).</summary>
        public float Far;
        /// <summary>How high it stands in the sky seen from the street, degrees above the horizon.</summary>
        public float Elevation;
        /// <summary>How fast it drifts round the eye, metres a second (the sign is the direction).</summary>
        public float Drift;
        /// <summary>The side it shows, degrees about the upright axis. It never turns.</summary>
        public float Yaw;
    }

    /// <summary>
    /// Where the crystal islands of the sky float (pure, tested by SkyDriftTests). Seven islands in three sizes: two large
    /// ones, three middle ones, and two small ones that ride beside the large ones (they and the ring of stones round a
    /// large island are part of its mesh, so they keep their place). The five that are placed stand 18 to 45 degrees up,
    /// 700 to 1000 m from the eye, drift slowly round it and are lifted out of the way of a flying camera.
    /// The table is mirrored in tools/look/blender/kit_sky.py (only for its preview pictures): change both together.
    /// </summary>
    public static class SkyDriftRules
    {
        /// <summary>Islands with a place of their own (one draw call each).</summary>
        public const int Count = 5;
        /// <summary>Small islands that ride in the mesh of a large one.</summary>
        public const int Riders = 2;
        public const int Shapes = 4, Families = 3;
        /// <summary>The share of the island's own place that follows the eye over the ground: it stays a far sight wherever the player goes.</summary>
        public const float Follow = 0.9f;
        /// <summary>From this much rain on the islands are not drawn at all (they have risen out of sight by then).</summary>
        public const float RainGone = 0.6f;

        private static readonly SkyIsle[] Table =
        {
            new SkyIsle { Shape = 0, Family = 0, Size = 200f, Bearing = 20f, Far = 700f, Elevation = 25f, Drift = 0.45f, Yaw = 30f },
            new SkyIsle { Shape = 1, Family = 1, Size = 165f, Bearing = 205f, Far = 760f, Elevation = 30f, Drift = 0.35f, Yaw = 200f },
            new SkyIsle { Shape = 2, Family = 1, Size = 86f, Bearing = 47f, Far = 720f, Elevation = 36f, Drift = 0.60f, Yaw = 110f },
            new SkyIsle { Shape = 3, Family = 2, Size = 68f, Bearing = 128f, Far = 860f, Elevation = 21f, Drift = -0.50f, Yaw = 300f },
            new SkyIsle { Shape = 2, Family = 0, Size = 58f, Bearing = 287f, Far = 1000f, Elevation = 40f, Drift = 0.75f, Yaw = 250f },
        };

        // The height of the root plane in each kit shape (it is one unit tall, lowest point at 0) and how far the shape
        // reaches sideways, as shares of its size. kit_sky.py prints them and refuses to write a kit that left them.
        private static readonly float[] Under = { 0.339f, 0.418f, 0.317f, 0.473f };
        private static readonly float[] Wide = { 0.62f, 0.70f, 0.36f, 0.43f };

        /// <summary>How far island s hangs under its root plane, metres: its mesh starts this far below Position.</summary>
        public static float RootHeight(SkyIsle s) { return Under[s.Shape] * s.Size; }

        /// <summary>The height of the root plane in the kit shape, 0 to 1 (the core of the night light sits just over it).</summary>
        public static float RootShare(int shape) { return Under[Mathf.Clamp(shape, 0, Shapes - 1)]; }

        /// <summary>Island i of Count.</summary>
        public static SkyIsle Get(int i) { return Table[Mathf.Clamp(i, 0, Count - 1)]; }

        /// <summary>The size of the small island that rides beside large island i (0 or 1), metres.</summary>
        public static float RiderSize(int i) { return i == 0 ? 0.095f * Table[0].Size : 0.10f * Table[1].Size; }

        /// <summary>How far out the islands stand: all the way from a view of 1400 m on, nearer when the view ends sooner.</summary>
        public static float Reach(float viewDistance) { return Mathf.Clamp(viewDistance / 1400f, 0.64f, 1f); }

        /// <summary>The distance from an eye on the ground to the island's root, metres.</summary>
        public static float Distance(SkyIsle s, float viewDistance) { return s.Far * Reach(viewDistance); }

        /// <summary>The height of the island's root plane above the ground, metres, with the camera on the ground.</summary>
        public static float Height(SkyIsle s, float viewDistance) { return Distance(s, viewDistance) * Mathf.Sin(s.Elevation * Mathf.Deg2Rad); }

        /// <summary>Its distance over the ground from the point it floats round, metres.</summary>
        public static float Flat(SkyIsle s, float viewDistance) { return Distance(s, viewDistance) * Mathf.Cos(s.Elevation * Mathf.Deg2Rad); }

        /// <summary>The lowest point of the island above the ground, with the camera on the ground.</summary>
        public static float Bottom(SkyIsle s, float viewDistance) { return Height(s, viewDistance) - Under[s.Shape] * s.Size; }

        /// <summary>The furthest any part of the island is from the eye (it must stay inside the view).</summary>
        public static float Outer(SkyIsle s, float viewDistance) { return Distance(s, viewDistance) + Mathf.Max(Wide[s.Shape], 1f - Under[s.Shape]) * s.Size; }

        /// <summary>Where it stands round the eye after clock seconds of drifting, degrees from north.</summary>
        public static float BearingAt(SkyIsle s, float viewDistance, float clock)
        {
            return s.Bearing + s.Drift * clock / Flat(s, viewDistance) * Mathf.Rad2Deg;
        }

        /// <summary>The island's root after clock seconds, from the point it floats round (x east, y up, z north).</summary>
        public static Vector3 Position(SkyIsle s, float viewDistance, float clock)
        {
            float a = BearingAt(s, viewDistance, clock) * Mathf.Deg2Rad, flat = Flat(s, viewDistance);
            return new Vector3(Mathf.Sin(a) * flat, Height(s, viewDistance), Mathf.Cos(a) * flat);
        }

        /// <summary>The point on the ground the islands float round for a camera at this place.</summary>
        public static Vector3 Centre(float cameraX, float cameraZ) { return new Vector3(cameraX * Follow, 0f, cameraZ * Follow); }

        /// <summary>
        /// How far all islands are raised for a camera at this height, so a flyer never reaches one: nothing below 90 m,
        /// then five metres for every four the camera climbs. Rooms stand 1200 m up and get no lift.
        /// </summary>
        public static float Lift(float cameraHeight)
        {
            if (cameraHeight > 700f) return 0f;
            return Mathf.Clamp((cameraHeight - 90f) * 1.25f, 0f, 520f);
        }

        /// <summary>
        /// How far the islands rise into the rain: the haze of rain is paler than the dark ceiling, so an island left in
        /// place would hang there as a pale ghost. They climb 1200 m between light rain and RainGone and the air takes them.
        /// </summary>
        public static float RainRise(float rain)
        {
            float t = Mathf.Clamp01((rain - 0.15f) / (RainGone - 0.15f));
            return t * t * (3f - 2f * t) * 1200f;
        }

        /// <summary>
        /// How much of its own light an island keeps when the eye is this far open (1 by day, about 3.5 on a dark night):
        /// the same rule as LookEyeDim in the shaders, with a share of 0.7.
        /// </summary>
        public static float EyeDim(float eye) { return Mathf.Pow(Mathf.Max(eye, 1f), -0.7f); }
    }
}
