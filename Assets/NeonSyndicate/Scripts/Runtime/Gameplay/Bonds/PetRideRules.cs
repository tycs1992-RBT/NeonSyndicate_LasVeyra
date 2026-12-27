using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One point of the saddle: the bone it hangs on and its place on the resting body (metres, x to the side, y up, z ahead).</summary>
    public struct SaddlePoint
    {
        public string Bone;
        public Vector3 At;

        public SaddlePoint(string bone, float x, float y, float z)
        {
            Bone = bone;
            At = new Vector3(x, y, z);
        }
    }

    /// <summary>
    /// The numbers of riding a pet, free of the engine: who carries him, where he sits, how fast each one runs and flies, how it
    /// turns and leaps, and what its body does to whoever stands in its way. A Senior and a Master carry him. Glint, Skein and the
    /// Violet Wyvern fly; Hob and the Neon Jackal stay on the ground and leap. The points of the saddle are the ones of
    /// tools/look/blender/stages (anchors.json).
    /// </summary>
    public static class PetRideRules
    {
        /// <summary>The places of the saddle, in the order of the table: seat, left and right hold, left and right foot.</summary>
        public const int Seat = 0, HoldL = 1, HoldR = 2, FootL = 3, FootR = 4, Points = 5;

        /// <summary>How near he has to stand to its flank to get on, and how long the leap into the saddle takes.</summary>
        public const float MountReach = 2.2f, HopSeconds = 0.42f;

        /// <summary>A master runs and flies this much faster than a senior.</summary>
        public const float MasterPace = 1.15f;

        /// <summary>What is left of a hit that lands on him in the saddle.</summary>
        public static float Shelter(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 0.6f : 0.75f; }

        // Glint, Hob, Skein, Neon Jackal, Violet Wyvern (the order of PetBattleRules.Index).
        private static readonly float[] Trots = { 8f, 7f, 9.5f, 10f, 8f };
        private static readonly float[] Gallops = { 17f, 15f, 21f, 27f, 16f };
        private static readonly float[] Cruises = { 21f, 0f, 24f, 0f, 22f };
        private static readonly float[] Races = { 39f, 0f, 47f, 0f, 43f };
        private static readonly float[] Leaps = { 0f, 3.2f, 0f, 5f, 0f };
        private static readonly float[] Rams = { 1f, 1.7f, 0.9f, 1.2f, 1.1f };

        private static readonly SaddlePoint[][][] Saddles =
        {
            new[] { S("Chest", 1.443f, 0.910f, "Neck1", 0.22f, 1.975f, 1.350f, "Chest", 0.595f, 0.762f, 1.040f), S("Chest", 2.598f, 1.606f, "Neck1", 0.22f, 3.154f, 2.046f, "Chest", 0.601f, 1.917f, 1.736f) },
            new[] { S("Chest", 2.039f, 1.276f, "Chest", 0.223f, 2.212f, 1.745f, "Chest", 0.540f, 1.349f, 1.376f), S("Chest", 3.232f, 2.241f, "Chest", 0.223f, 3.405f, 2.711f, "Chest", 0.540f, 2.542f, 2.341f) },
            new[] { S("Chest", 1.233f, 0.626f, "Chest", 0.20f, 1.493f, 1.126f, "Chest", 0.210f, 0.483f, 1.076f), S("Chest", 2.085f, 1.031f, "Chest", 0.20f, 2.345f, 1.531f, "Chest", 0.435f, 1.335f, 1.481f) },
            new[] { S("Spine", 1.379f, 0.271f, "Chest", 0.233f, 1.634f, 0.590f, "Spine", 0.239f, 0.647f, 0.372f), S("Spine", 2.233f, 0.429f, "Chest", 0.34f, 2.629f, 0.894f, "Spine", 0.590f, 1.483f, 0.590f) },
            new[] { S("Chest", 1.500f, 0.776f, "Chest", 0.20f, 1.874f, 1.276f, "Chest", 0.352f, 0.805f, 1.036f), S("Chest", 2.715f, 1.307f, "Chest", 0.20f, 3.101f, 1.807f, "Chest", 0.509f, 2.020f, 1.567f) }
        };

        private static SaddlePoint[] S(string seat, float sy, float sz, string hold, float hx, float hy, float hz, string foot, float fx, float fy, float fz)
        {
            return new[]
            {
                new SaddlePoint(seat, 0f, sy, sz), new SaddlePoint(hold, -hx, hy, hz), new SaddlePoint(hold, hx, hy, hz),
                new SaddlePoint(foot, -fx, fy, fz), new SaddlePoint(foot, fx, fy, fz)
            };
        }

        private static int Who(string archetype) { return Mathf.Clamp(PetBattleRules.Index(archetype), 0, Trots.Length - 1); }
        private static float Pace(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? MasterPace : 1f; }

        /// <summary>The five points of the saddle of this pet in this stage (a senior's for every smaller one).</summary>
        public static SaddlePoint[] Saddle(string archetype, int stage)
        {
            return Saddles[Who(archetype)][PetStageRules.Limit(stage) >= PetStageRules.Master ? 1 : 0];
        }

        /// <summary>True when it has wings that carry two.</summary>
        public static bool Flies(string archetype) { return Cruises[Who(archetype)] > 0f; }

        /// <summary>Metres in a second on the ground.</summary>
        public static float Run(string archetype, int stage, bool fast) { int i = Who(archetype); return (fast ? Gallops[i] : Trots[i]) * Pace(stage); }

        /// <summary>Metres in a second in the air (0 for one that cannot fly).</summary>
        public static float Fly(string archetype, int stage, bool fast) { int i = Who(archetype); return (fast ? Races[i] : Cruises[i]) * Pace(stage); }

        /// <summary>Metres in a second straight up or down in the air.</summary>
        public static float Climb(string archetype, int stage, bool fast) { return Flies(archetype) ? (fast ? 19f : 13f) * Pace(stage) : 0f; }

        /// <summary>How fast it gains and loses speed: a heavy animal needs a moment.</summary>
        public static float Gain(bool faster, bool air) { return faster ? (air ? 24f : 17f) : (air ? 20f : 26f); }

        /// <summary>Degrees in a second it can turn: quick on the spot, wide at a gallop.</summary>
        public static float Turn(int stage, float speed, float top)
        {
            float slow = PetStageRules.Limit(stage) >= PetStageRules.Master ? 210f : 280f;
            return Mathf.Lerp(slow, slow * 0.45f, top > 0.1f ? Mathf.Clamp01(speed / top) : 0f);
        }

        /// <summary>What is left of the speed while it still has to turn this many degrees (it turns on the spot first).</summary>
        public static float Through(float degrees) { return Mathf.Clamp01(1.15f - Mathf.Abs(degrees) / 105f); }

        /// <summary>The height of its leap in metres. One with wings takes off instead (0).</summary>
        public static float LeapHeight(string archetype, int stage) { return Leaps[Who(archetype)] * (PetStageRules.Limit(stage) >= PetStageRules.Master ? 1.4f : 1f); }

        /// <summary>The upward speed that reaches this height.</summary>
        public static float LeapSpeed(float height, float gravity) { return Mathf.Sqrt(Mathf.Max(0f, 2f * gravity * height)); }

        /// <summary>How high its feet hang over the ground while it carries him (Skein never walks).</summary>
        public static float Hang(string archetype) { return archetype == BondIds.StormSkimmer ? 0.55f : 0f; }

        /// <summary>The radius and the height of the body that must fit through a place, with him on its back.</summary>
        public static float Radius(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 1.05f : 0.72f; }
        public static float Height(string archetype, int stage) { return Saddle(archetype, stage)[Seat].At.y + Hang(archetype) + 0.95f; }

        /// <summary>From this share of its gallop on it rams whoever stands in its way.</summary>
        public const float RamFrom = 0.55f;

        /// <summary>What a ram is worth, in blows of the pet.</summary>
        public static float Ram(string archetype, float speed, float gallop) { return Rams[Who(archetype)] * Mathf.Lerp(0.6f, 1.4f, gallop > 0.1f ? Mathf.Clamp01(speed / gallop) : 0f); }

        /// <summary>The dive out of the air onto the ground: speed, and the reach and worth of the ring where it lands.</summary>
        public const float DiveSpeed = 46f;
        public static float DiveReach(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 8f : 5.5f; }
        public static float DiveWorth(float fall) { return Mathf.Lerp(1.4f, 3.2f, Mathf.Clamp01(fall / 30f)); }

        /// <summary>Its bite and its breath from the saddle: seconds between two of them.</summary>
        public const float BitePause = 0.46f, BreathPause = 2.4f;
        public static float BiteReach(string archetype, int stage) { return PetStageRules.Size(archetype, stage).Front + 1.3f; }
        public static float BreathReach(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 13f : 9.5f; }

        /// <summary>The nose of a flying body in degrees: up when it climbs, down when it dives.</summary>
        public static float Nose(float up, float along) { return Mathf.Clamp(-Mathf.Atan2(up, Mathf.Max(4f, along)) * Mathf.Rad2Deg, -38f, 52f); }

        /// <summary>How far it leans into a turn in degrees (positive leans right).</summary>
        public static float Bank(float yawRate, float speed, bool air) { return Mathf.Clamp(yawRate * Mathf.Clamp01(speed / 18f) * (air ? 0.30f : 0.08f), air ? -42f : -11f, air ? 42f : 11f); }

        /// <summary>He can turn in the saddle this far to either side to throw his powers.</summary>
        public const float TwistMost = 80f;

        /// <summary>
        /// The camera looks at him, not at the middle of the pet: how far behind him it stands, how far over his seat its eye point lies,
        /// how far aside, and by how many degrees it looks down more than on foot. High enough that he is seen over the back, the crest
        /// and the tail of every pet (worked out with the bodies themselves: the upper half of him is free on all ten).
        /// </summary>
        public static float CameraBack(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 6.0f : 4.8f; }
        public static float CameraOver(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 1.85f : 1.35f; }
        public static float CameraSide(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 0.6f : 0.4f; }
        public static float CameraTilt(int stage) { return PetStageRules.Limit(stage) >= PetStageRules.Master ? 8f : 6f; }
    }
}
