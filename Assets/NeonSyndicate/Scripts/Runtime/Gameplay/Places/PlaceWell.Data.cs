// Made by tools/look/blender/place_well.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of the Veilwell in its own frame: origin at the sill of the gate stones on the plinth, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceWellPlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis, world (0 always, 1 only in the Veil, 2 only outside, 11 to 13 a grown mirror stair).</summary>
        public const int SolidStride = 9;
        public const float DoorHalf = 1.7f, RingRadius = 20f, TowerInner = 7.5f, TowerOuter = 8.8f, TowerHeight = 60f, ShaftRadius = 3f, WheelFloor = 27f;
        public const float StairDegrees = 4.75f, StairRise = 0.3f, StairInner = 5.9f, StairOuter = 7.5f, SocketRadius = 6.4f, BreachRadius = 13f, GuardianRadius = 15f, ShadowLength = 24.49f;
        public const int StairSteps = 30, Stairs = 3;
        /// <summary>Triangles of the most that is ever drawn near (the Veil with the tower and all three stairs; outside the disc stands for them and it is less), and of the far shape.</summary>
        public const int NearTriangles = 55969, OutsideTriangles = 42905, FarTriangles = 772;
        public static readonly Vector3 BreachCentre = new Vector3(0f, 0f, 60f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, 0f, 92f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, 0.3f, 101f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, 1.15f, 114f);
        public static readonly Vector3 ShortCutEnd = new Vector3(12f, 0f, 114f);
        public static readonly Vector3 GateOutside = new Vector3(0f, 0f, -8f);
        public static readonly Vector3 FootSpot = new Vector3(0f, 0f, 10f);
        public static readonly Vector3 TowerCentre = new Vector3(0f, 0f, 22f);
        public static readonly Vector3 WheelCentre = new Vector3(0f, 27f, 22f);
        public static readonly Vector3 LiftHead = new Vector3(0f, 27f, 22f);
        public static readonly Vector3 LiftFoot = new Vector3(0f, 0.3f, 22f);
        public static readonly Vector3 StillAt = new Vector3(3.4645f, 28f, 23.4351f);
        /// <summary>The five doors (the gate, which is the shadow and has no stone; hall door, breach exit, shrine door, side door): middle (3) and size (3) when shut.</summary>
        public static readonly float[] DoorData =
        {
            0f, 2.3f, 2.3f, 0f, 0f, 0f,
            0f, 2.5f, 45.75f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 75f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 108.5f, 3.4f, 5f, 0.9f,
            5.6f, 2.1f, 114f, 0.9f, 4.2f, 3.4f,
        };
        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>
        public static readonly float[] LightData =
        {
            0f, 2.4f, 22f, 16f, 1.8f, 0f,
            0f, 22.5f, 22f, 20f, 2f, 0f,
            0f, 30.5f, 22f, 14f, 1.6f, 0f,
            0f, 6.5f, 60f, 20f, 2.2f, 0f,
            0f, 8f, 92f, 20f, 2.5f, 1f,
            0f, 4.6f, 114f, 10f, 1.6f, 0f,
        };
        /// <summary>Light laid over the picture: middle (3), half size to the right (3), half size up (3), strength, colour (0 the own light of the well, 1 daylight), zone (0 outside, 1 breach hall, 2 guardian and shrine).</summary>
        public static readonly float[] GlowData =
        {
            0f, 0.12f, 22f, 2.7f, 0f, 0f, 0f, 0f, 2.7f, 0.9f, 0f, 0f,
            0f, 24.3f, 22f, 5.6f, 0f, 0f, 0f, 0f, 5.6f, 0.8f, 0f, 0f,
            0f, 5.3f, 60f, 0.9f, 0f, 0f, 0f, 5.3f, 0f, 0.55f, 1f, 1f,
            0f, 5.3f, 60f, 0f, 0f, 0.9f, 0f, 5.3f, 0f, 0.55f, 1f, 1f,
            0f, 0.07f, 60f, 3.3f, 0f, 0f, 0f, 0f, 3.3f, 0.8f, 0f, 1f,
            0f, 6.5f, 92f, 1.1f, 0f, 0f, 0f, 6.5f, 0f, 0.55f, 1f, 2f,
            0f, 6.5f, 92f, 0f, 0f, 1.1f, 0f, 6.5f, 0f, 0.55f, 1f, 2f,
            0f, 0.07f, 92f, 4f, 0f, 0f, 0f, 0f, 4f, 0.8f, 0f, 2f,
            0f, 0.07f, 114f, 1.5f, 0f, 0f, 0f, 0f, 1.5f, 0.9f, 0f, 2f,
            0f, 3.3f, 114f, 0.3f, 0f, 0f, 0f, 2.2f, 0f, 0.7f, 0f, 2f,
            0f, 3.3f, 114f, 0f, 0f, 0.3f, 0f, 2.2f, 0f, 0.7f, 0f, 2f,
        };
        /// <summary>The three mirror stairs: where each begins (degrees round the middle of the tower) and the height of its foot.</summary>
        public static readonly float[] StairData =
        {
            0f, 0f,
            180f, 9f,
            0f, 18f,
        };
        /// <summary>The mirror at the foot of each stair: one strikes it with Glass and the stair grows.</summary>
        public static readonly float[] MirrorData =
        {
            7.073f, 1.6f, 21.3812f,
            -7.073f, 10.6f, 22.6188f,
            7.073f, 19.6f, 21.3812f,
        };
        /// <summary>The four sockets of the wheel: place of the foot (3), degrees round the hub.</summary>
        public static readonly float[] SocketData =
        {
            2.4492f, 27f, 27.9128f, 67.5f,
            -5.9128f, 27f, 24.4492f, 157.5f,
            -2.4492f, 27f, 16.0872f, 247.5f,
            5.9128f, 27f, 19.5508f, 337.5f,
        };
        /// <summary>The shadow of the tower: four corners (x, z) for each strip.</summary>
        public static readonly float[] ShadowData =
        {
            -8.8f, 22f, -8.25f, 18.9377f, -8.25f, 12.2995f, -8.8f, 15.3618f,
            -8.25f, 18.9377f, -7.7f, 17.7397f, -7.7f, -2.1749f, -8.25f, -0.9769f,
            -7.7f, 17.7397f, -7.15f, 16.8699f, -7.15f, -4.8551f, -7.7f, -3.9853f,
            -7.15f, 16.8699f, -6.6f, 16.1793f, -6.6f, -6.5332f, -7.15f, -5.8426f,
            -6.6f, 16.1793f, -6.05f, 15.6096f, -6.05f, -7.1029f, -6.6f, -6.5332f,
            -6.05f, 15.6096f, -5.5f, 15.1305f, -5.5f, -7.582f, -6.05f, -7.1029f,
            -5.5f, 15.1305f, -4.95f, 14.7242f, -4.95f, -9.3708f, -5.5f, -8.9645f,
            -4.95f, 14.7242f, -4.4f, 14.379f, -4.4f, -9.716f, -4.95f, -9.3708f,
            -4.4f, 14.379f, -3.85f, 14.0869f, -3.85f, -10.0081f, -4.4f, -9.716f,
            -3.85f, 14.0869f, -3.3f, 13.8422f, -3.3f, -10.2528f, -3.85f, -10.0081f,
            -3.3f, 13.8422f, -2.75f, 13.6407f, -2.75f, -10.4543f, -3.3f, -10.2528f,
            -2.75f, 13.6407f, -2.2f, 13.4794f, -2.2f, -9.6281f, -2.75f, -9.4668f,
            -2.2f, 13.4794f, -1.65f, 13.3561f, -1.65f, -9.7514f, -2.2f, -9.6281f,
            -1.65f, 11.3811f, -1.1f, 11.294f, -1.1f, -9.8385f, -1.65f, -9.7514f,
            -1.1f, 11.294f, -0.55f, 11.2422f, -0.55f, -9.8903f, -1.1f, -9.8385f,
            -0.55f, 11.2422f, 0f, 11.225f, 0f, -9.9075f, -0.55f, -9.8903f,
            0f, 11.225f, 0.55f, 11.2422f, 0.55f, -8.5078f, 0f, -8.525f,
            0.55f, 11.2422f, 1.1f, 11.294f, 1.1f, -8.456f, 0.55f, -8.5078f,
            1.1f, 11.294f, 1.65f, 11.3811f, 1.65f, -8.3689f, 1.1f, -8.456f,
            1.65f, 13.3561f, 2.2f, 13.4794f, 2.2f, -8.2456f, 1.65f, -8.3689f,
            2.2f, 13.4794f, 2.75f, 13.6407f, 2.75f, -8.0843f, 2.2f, -8.2456f,
            2.75f, 13.6407f, 3.3f, 13.8422f, 3.3f, -10.0553f, 2.75f, -10.2568f,
            3.3f, 13.8422f, 3.85f, 14.0869f, 3.85f, -9.8106f, 3.3f, -10.0553f,
            3.85f, 14.0869f, 4.4f, 14.379f, 4.4f, -9.5185f, 3.85f, -9.8106f,
            4.4f, 14.379f, 4.95f, 14.7242f, 4.95f, -9.1733f, 4.4f, -9.5185f,
            4.95f, 14.7242f, 5.5f, 15.1305f, 5.5f, -8.767f, 4.95f, -9.1733f,
            5.5f, 15.1305f, 6.05f, 15.6096f, 6.05f, -6.9054f, 5.5f, -7.3845f,
            6.05f, 15.6096f, 6.6f, 16.1793f, 6.6f, -6.3357f, 6.05f, -6.9054f,
            6.6f, 16.1793f, 7.15f, 16.8699f, 7.15f, -5.6451f, 6.6f, -6.3357f,
            7.15f, 16.8699f, 7.7f, 17.7397f, 7.7f, -5.5653f, 7.15f, -6.4351f,
            7.7f, 17.7397f, 8.25f, 18.9377f, 8.25f, -0.9769f, 7.7f, -2.1749f,
            8.25f, 18.9377f, 8.8f, 22f, 8.8f, 15.3618f, 8.25f, 12.2995f,
        };
        /// <summary>The standing stones: foot (3), height, degrees.</summary>
        public static readonly float[] StoneData =
        {
            19.3185f, 0f, 27.1764f, 15.5f, 15f,
            14.1421f, 0f, 36.1421f, 14f, 45f,
            5.1764f, 0f, 41.3185f, 12f, 75f,
            -5.1764f, 0f, 41.3185f, 12f, 105f,
            -14.1421f, 0f, 36.1421f, 14.5f, 135f,
            -19.3185f, 0f, 27.1764f, 16.5f, 165f,
            -19.3185f, 0f, 16.8236f, 13.5f, 195f,
            -14.1421f, 0f, 7.8579f, 15.5f, 225f,
            -5.1764f, 0f, 2.6815f, 12f, 255f,
            5.1764f, 0f, 2.6815f, 12f, 285f,
            14.1421f, 0f, 7.8579f, 16f, 315f,
            19.3185f, 0f, 16.8236f, 14f, 345f,
        };
        /// <summary>Where he wakes: before the gate, at the hall door, inside the guardian door.</summary>
        public static readonly float[] LampData = { 0f, 0f, -6f, 0f, 0f, 41f, 0f, 0f, 78.5f };
        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 4 through a door, 6 the hub as a lift, 7 a shift into the Veil, 8 a shift back, 9 to 11 he walks there and Glass grows stair 1 to 3).</summary>
        public static readonly float[] RouteData =
        {
            0f, -9.3f, -33.5f, 0f,
            0f, 0f, -11.5f, 0f,
            0f, 0f, -1f, 0f,
            0f, 0f, 5f, 4f,
            0f, 0f, 10f, 0f,
            0f, 0f, 10f, 7f,
            0f, 0f, 12.2f, 0f,
            0f, 0f, 16f, 4f,
            6.6633f, 0f, 21.2997f, 9f,
            6.6942f, 0.3f, 22.2776f, 0f,
            6.4199f, 1.2f, 23.9169f, 0f,
            5.7505f, 2.1f, 25.4382f, 0f,
            4.7273f, 3f, 26.7479f, 0f,
            3.4131f, 3.9f, 27.7655f, 0f,
            1.8889f, 4.8f, 28.4282f, 0f,
            0.2484f, 5.7f, 28.6954f, 0f,
            -1.4073f, 6.6f, 28.5505f, 0f,
            -2.9764f, 7.5f, 28.0026f, 0f,
            -4.3624f, 8.4f, 27.0852f, 0f,
            -5.1419f, 9f, 26.2955f, 0f,
            -5.587f, 9f, 25.698f, 0f,
            -6.6633f, 9f, 22.7003f, 10f,
            -6.6942f, 9.3f, 21.7224f, 0f,
            -6.4199f, 10.2f, 20.0831f, 0f,
            -5.7505f, 11.1f, 18.5618f, 0f,
            -4.7273f, 12f, 17.2521f, 0f,
            -3.4131f, 12.9f, 16.2345f, 0f,
            -1.8889f, 13.8f, 15.5718f, 0f,
            -0.2484f, 14.7f, 15.3046f, 0f,
            1.4073f, 15.6f, 15.4495f, 0f,
            2.9764f, 16.5f, 15.9974f, 0f,
            4.3624f, 17.4f, 16.9148f, 0f,
            5.1419f, 18f, 17.7045f, 0f,
            5.587f, 18f, 18.302f, 0f,
            6.6633f, 18f, 21.2997f, 11f,
            6.6942f, 18.3f, 22.2776f, 0f,
            6.4199f, 19.2f, 23.9169f, 0f,
            5.7505f, 20.1f, 25.4382f, 0f,
            4.7273f, 21f, 26.7479f, 0f,
            3.4131f, 21.9f, 27.7655f, 0f,
            1.8889f, 22.8f, 28.4282f, 0f,
            0.2484f, 23.7f, 28.6954f, 0f,
            -1.4073f, 24.6f, 28.5505f, 0f,
            -2.9764f, 25.5f, 28.0026f, 0f,
            -4.3624f, 26.4f, 27.0852f, 0f,
            -5.1419f, 27f, 26.2955f, 0f,
            -5.587f, 27f, 25.698f, 0f,
            -4.4167f, 27f, 24.55f, 0f,
            -4.7118f, 27f, 23.9517f, 0f,
            -4.7118f, 27f, 20.0483f, 0f,
            -1.9517f, 27f, 17.2882f, 0f,
            1.9517f, 27f, 17.2882f, 0f,
            4.7118f, 27f, 20.0483f, 0f,
            4.7118f, 27f, 20.0483f, 8f,
            4.8966f, 27f, 24.0282f, 0f,
            1.9517f, 27f, 26.7118f, 0f,
            -1.9517f, 27f, 26.7118f, 0f,
            -4.7118f, 27f, 23.9517f, 0f,
            -4.7118f, 27f, 20.0483f, 0f,
            -1.9517f, 27f, 17.2882f, 0f,
            0f, 27f, 22f, 0f,
            0f, 0.3f, 22f, 6f,
            0f, 0f, 27f, 0f,
            0f, 0f, 39.5f, 0f,
            0f, 0f, 48.5f, 4f,
            0f, 0f, 60f, 0f,
            0f, 0f, 71.5f, 0f,
            0f, 0f, 78.5f, 4f,
            4.2f, 0f, 92f, 0f,
            4.2f, 0f, 104f, 0f,
            0f, 0f, 105.5f, 0f,
            0f, 0f, 111f, 4f,
            0f, 0f, 112.4f, 0f,
            3.2f, 0f, 114f, 0f,
            7.6f, 0f, 114f, 4f,
            12f, 0f, 114f, 0f,
            23f, 0f, 112f, 0f,
            23f, 0f, -9f, 0f,
            0f, 0f, -11.5f, 0f,
        };
        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Glass, At = new Vector3(-5.5f, 0f, -8.5f), Yaw = 180f, Id = 6001, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Glass, At = new Vector3(14f, 0f, -7f), Yaw = 30f, Id = 6002, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Ember, At = new Vector3(-15f, 0f, -6.5f), Yaw = 200f, Id = 6003, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Storm, At = new Vector3(-21.5f, 0f, 52f), Yaw = 90f, Id = 6004, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Void, At = new Vector3(21.5f, 0f, 70f), Yaw = 270f, Id = 6005, Link = -1 },
                new ObjSpot { Kind = ObjKind.LightCage, Family = WarFamily.Glass, At = new Vector3(-13f, 0f, 30f), Yaw = 120f, Id = 6006, Link = -1 },
                new ObjSpot { Kind = ObjKind.HollowBoulder, Family = WarFamily.Void, At = new Vector3(13.5f, 0f, 31f), Yaw = 40f, Id = 6007, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(9.5f, 0f, 54f), Yaw = 0f, Id = 6008, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(-9.8f, 0f, 66f), Yaw = 0f, Id = 6009, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(11f, 0f, 99f), Yaw = 0f, Id = 6010, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Glass, At = new Vector3(-3.8f, 0f, 116.6f), Yaw = 90f, Id = 6011, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(3.9f, 0f, 116.9f), Yaw = 0f, Id = 6012, Link = -1 },
            };
        }
    }
}
