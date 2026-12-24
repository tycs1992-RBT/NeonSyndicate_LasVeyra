using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One piece of drifting crystal in the sky: where it floats in its ring, how long it is and how it lies.</summary>
    public struct SkyShard
    {
        /// <summary>The ring it belongs to, 0 (far and low) to 2 (near and high).</summary>
        public int Ring;
        /// <summary>Which of the kit shapes it wears (0 to 3 shards, 4 and 5 broken arches).</summary>
        public int Shape;
        /// <summary>Its place round the map middle in degrees, before the ring has turned.</summary>
        public float Angle;
        /// <summary>Its distance from the map middle in metres.</summary>
        public float Radius;
        /// <summary>The height of its middle above the ground in metres.</summary>
        public float Height;
        /// <summary>Its length in metres.</summary>
        public float Length;
        /// <summary>Turn about the upright axis, tilt of the long axis and roll about it, in degrees.</summary>
        public float Yaw, Pitch, Roll;
    }

    /// <summary>
    /// Where the drifting crystal of the sky floats (pure, tested by SkyDriftTests): 24 pieces in three slow rings round
    /// the map middle, never lower than 250 m, never over the playable heart, and lifted out of the way of a flying camera.
    /// The numbers are mirrored in tools/look/blender/kit_sky.py (only for its preview pictures): change both together.
    /// </summary>
    public static class SkyDriftRules
    {
        public const int Count = 24, Rings = 3, PerRing = 8, Shapes = 6, FirstArch = 4;
        /// <summary>No part of a piece hangs lower than this above the ground, metres.</summary>
        public const float Lowest = 250f;
        /// <summary>No part of a piece stands higher than this while the camera is on the ground, metres.</summary>
        public const float Highest = 600f;
        /// <summary>The band of distance from the map middle the pieces keep at full reach, metres.</summary>
        public const float Near = 500f, Far = 900f;
        public const float MinLength = 40f, MaxLength = 120f;
        /// <summary>The playable heart round home: nothing floats over it, at any reach.</summary>
        public const float HeartRadius = 300f;
        /// <summary>The length the kit shapes are modelled at, metres.</summary>
        public const float ShapeLength = 80f;
        /// <summary>A piece never reaches further sideways from its long axis than half of this share of its length (the kit checks it).</summary>
        public const float Girth = 0.70f;

        /// <summary>How far out the rings stand: 0.6 of the full distance when the view ends before 1000 m.</summary>
        public static float Reach(float viewDistance) { return viewDistance < 1000f ? 0.6f : 1f; }

        /// <summary>Degrees a second a ring turns about the map middle; the rings turn against each other.</summary>
        public static float TurnRate(int ring) { return ring == 0 ? 0.2f : ring == 1 ? -0.13f : 0.08f; }

        /// <summary>
        /// How far the whole drift is raised for a camera at this height, so a flyer never reaches a piece: nothing below
        /// 150 m, then metre for metre up to 400 m. Rooms stand 1200 m up and get no lift.
        /// </summary>
        public static float Lift(float cameraHeight)
        {
            if (cameraHeight > 700f) return 0f;
            return Mathf.Clamp(cameraHeight - 150f, 0f, 400f);
        }

        /// <summary>From this much rain on the pieces are not drawn at all (they have risen out of sight by then).</summary>
        public const float RainGone = 0.6f;

        /// <summary>
        /// How far the drift rises into the rain: the haze of rain is paler than the dark ceiling, so a piece left in
        /// place would hang there as a pale ghost. It climbs 1200 m between light rain and RainGone and the air takes it.
        /// </summary>
        public static float RainRise(float rain)
        {
            float t = Mathf.Clamp01((rain - 0.15f) / (RainGone - 0.15f));
            return t * t * (3f - 2f * t) * 1200f;
        }

        /// <summary>A steady number from 0 to 1 for piece i and a purpose.</summary>
        public static float Roll01(int i, int purpose)
        {
            uint h = unchecked((uint)(i * 374761393 + purpose * 668265263 + 1274126177));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        /// <summary>Piece i of Count at the given reach (see Reach).</summary>
        public static SkyShard Get(int i, float reach)
        {
            SkyShard s = new SkyShard();
            s.Ring = i / PerRing;
            int k = i % PerRing;
            // Two broken arches a ring, the rest shards.
            s.Shape = k == 2 ? FirstArch : k == 6 ? FirstArch + 1 : (i * 7 + s.Ring) % FirstArch;
            s.Angle = (k + (Roll01(i, 1) - 0.5f) * 0.55f) * (360f / PerRing) + s.Ring * 17f;
            float a = Roll01(i, 2), b = Roll01(i, 3), c = Roll01(i, 4);
            float radius, height;
            if (s.Ring == 0) { radius = Mathf.Lerp(835f, 900f, a); height = Mathf.Lerp(290f, 370f, b); s.Length = Mathf.Lerp(100f, 120f, c); }
            else if (s.Ring == 1) { radius = Mathf.Lerp(665f, 760f, a); height = Mathf.Lerp(390f, 470f, b); s.Length = Mathf.Lerp(75f, 110f, c); }
            else { radius = Mathf.Lerp(585f, 630f, a); height = Mathf.Lerp(500f, 560f, b); s.Length = Mathf.Lerp(55f, 80f, c); }
            bool arch = s.Shape >= FirstArch;
            s.Yaw = Roll01(i, 5) * 360f;
            s.Pitch = (Roll01(i, 6) - 0.5f) * (arch ? 24f : 76f);
            s.Roll = (Roll01(i, 7) - 0.5f) * (arch ? 20f : 360f);
            s.Radius = radius * reach;
            float half = HalfTall(s);
            s.Height = Mathf.Clamp(height, Lowest + half, Highest - half);
            return s;
        }

        /// <summary>Half the height a piece can take up, however it is rolled.</summary>
        public static float HalfTall(SkyShard s)
        {
            return 0.5f * s.Length * (Mathf.Abs(Mathf.Sin(s.Pitch * Mathf.Deg2Rad)) + Girth);
        }

        /// <summary>The lowest point a piece can reach above the ground, with the camera on the ground.</summary>
        public static float Bottom(SkyShard s) { return s.Height - HalfTall(s); }

        /// <summary>The nearest any part of a piece can come to the map middle, seen from above.</summary>
        public static float Inner(SkyShard s) { return s.Radius - 0.62f * s.Length; }

        /// <summary>The middle of a piece after its ring has turned by turn degrees (the map middle is 0, 0).</summary>
        public static Vector3 Position(SkyShard s, float turn)
        {
            float a = (s.Angle + turn) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * s.Radius, s.Height, Mathf.Cos(a) * s.Radius);
        }

        /// <summary>
        /// The piece's own axes in its ring (x is its long axis): yaw about the upright axis, then pitch, then roll about
        /// the long axis. Plain sines and cosines, so it runs without the engine.
        /// </summary>
        public static void Axes(SkyShard s, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            float cy = Mathf.Cos(s.Yaw * Mathf.Deg2Rad), sy = Mathf.Sin(s.Yaw * Mathf.Deg2Rad);
            float cp = Mathf.Cos(s.Pitch * Mathf.Deg2Rad), sp = Mathf.Sin(s.Pitch * Mathf.Deg2Rad);
            float cr = Mathf.Cos(s.Roll * Mathf.Deg2Rad), sr = Mathf.Sin(s.Roll * Mathf.Deg2Rad);
            x = new Vector3(cy * cp, sp, -sy * cp);
            Vector3 up = new Vector3(-cy * sp, cp, sy * sp);
            Vector3 side = new Vector3(sy, 0f, cy);
            y = up * cr + side * sr;
            z = side * cr - up * sr;
        }
    }
}
