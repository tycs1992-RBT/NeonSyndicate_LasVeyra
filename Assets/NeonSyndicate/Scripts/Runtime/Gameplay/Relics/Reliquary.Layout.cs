using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of the Reliquary, in the hall's own space: turned Yaw degrees (its x then points away from the middle) and tipped Tilt degrees up.</summary>
    public struct ReliquarySolid
    {
        public Vector3 At, Size;
        public float Yaw, Tilt;
    }

    /// <summary>
    /// The plan of the Reliquary: a round hall of radius 9 with the door at -z, twelve plinths 30 degrees apart on the wall
    /// ring, and the boxes that make it solid. Plain numbers (the same as tools/look/blender/kit_relics.py), no engine calls.
    /// </summary>
    public static class ReliquaryLayout
    {
        public const int Count = 12;
        public const float Radius = 9f, Wall = 0.8f, WallHeight = 6f;
        public const float PlinthRing = 7.75f, StandRing = 6.5f, ShaftRing = 8.7f, PlinthTop = 1.1f;
        /// <summary>The height the middle of a shown Artifact floats at, and how much higher the worn one stands (a hand).</summary>
        public const float ArtifactHeight = 1.5f, WornLift = 0.09f, ShownSize = 0.45f;
        public const float DoorZ = -9.3f, DoorScale = 0.85f, DoorHalf = 1.5f, GapHalf = 15f;
        public const float EyeRadius = 1.7f, HingeRadius = 1.55f, HingeHeight = 11.02f, LampHeight = 2.75f;

        /// <summary>The angle of plinth i in degrees, from +x towards +z. The door looks along 270.</summary>
        public static float PlinthAngle(int i) { return 285f + 30f * i; }

        public static Vector3 Polar(float radius, float degrees, float height)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(radius * Mathf.Cos(a), height, radius * Mathf.Sin(a));
        }

        /// <summary>The foot of plinth i.</summary>
        public static Vector3 PlinthAt(int i) { return Polar(PlinthRing, PlinthAngle(i), 0f); }

        /// <summary>Where one stands to look at plinth i.</summary>
        public static Vector3 Stand(int i) { return Polar(StandRing, PlinthAngle(i), 0f); }

        /// <summary>The plinth whose standing spot is nearest to a point of the hall, or -1 when none is within reach.</summary>
        public static int Nearest(Vector3 local, float within)
        {
            int best = -1;
            float bestD = within * within;
            for (int i = 0; i < Count; i++)
            {
                Vector3 d = Stand(i) - local;
                d.y = 0f;
                if (d.sqrMagnitude <= bestD) { bestD = d.sqrMagnitude; best = i; }
            }
            return best;
        }

        /// <summary>Every solid of the hall: floor, wall with the door way left open, door piers and head, plinths, shafts, lamp and roof.</summary>
        public static List<ReliquarySolid> Solids()
        {
            List<ReliquarySolid> list = new List<ReliquarySolid>();
            float outer = Radius + Wall + 0.12f;
            // The floor: three long slabs across the middle make a twelve sided plate, and a step lies in the door.
            for (int i = 0; i < 3; i++) list.Add(Box(new Vector3(0f, -0.3f, 0f), new Vector3(2f * outer, 0.6f, 2f * outer * Mathf.Tan(15f * Mathf.Deg2Rad) + 0.02f), 60f * i, 0f));
            for (int i = 0; i < 3; i++) list.Add(Box(new Vector3(0f, -0.3f, 0f), new Vector3(2f * outer, 0.6f, 2f * outer * Mathf.Tan(15f * Mathf.Deg2Rad) + 0.02f), 30f + 60f * i, 0f));
            list.Add(Box(new Vector3(0f, -0.3f, -10.3f), new Vector3(3.3f, 0.6f, 2.2f), 0f, 0f));
            // The wall: 22 pieces of 15 degrees; the 30 degrees round the door stay open.
            float mid = Radius + Wall * 0.5f;
            for (int k = 0; k < 22; k++)
            {
                float a = 270f + GapHalf + 7.5f + 15f * k;
                list.Add(Box(Polar(mid, a, WallHeight * 0.5f), new Vector3(Wall, WallHeight, 2f * (Radius + Wall) * Mathf.Tan(7.5f * Mathf.Deg2Rad) + 0.04f), a, 0f));
            }
            // The door: two piers and the head over a way of 3 m.
            float pier = 3.1f * DoorScale - DoorHalf;
            for (int s = -1; s <= 1; s += 2) list.Add(Box(new Vector3(s * (DoorHalf + pier * 0.5f), WallHeight * 0.5f, DoorZ), new Vector3(pier, WallHeight, 1.8f), 0f, 0f));
            list.Add(Box(new Vector3(0f, 5.5f, DoorZ), new Vector3(2f * DoorHalf, 1f, 1.8f), 0f, 0f));
            for (int i = 0; i < Count; i++) list.Add(Box(Polar(PlinthRing, PlinthAngle(i), PlinthTop * 0.5f), new Vector3(0.82f, PlinthTop, 0.82f), PlinthAngle(i), 0f));
            for (int j = 1; j < 12; j++) list.Add(Box(Polar(ShaftRing, 270f + 30f * j, WallHeight * 0.5f), new Vector3(0.6f, WallHeight, 0.6f), 270f + 30f * j, 0f));
            list.Add(Box(new Vector3(0f, 1.2f, 0f), new Vector3(1.1f, 2.4f, 1.1f), 0f, 0f));
            // The roof: three rings of pitched slabs that follow the vault, and a lid over the eye.
            float[] steps = { 0f, 35f, 65f, 90f };
            for (int t = 0; t < 3; t++)
            {
                Vector2 p0 = Vault(steps[t]), p1 = Vault(steps[t + 1]), d = (p1 - p0).normalized, n = new Vector2(d.y, -d.x), c = (p0 + p1) * 0.5f - n * 0.25f;
                float tilt = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, wide = 2f * Mathf.Max(p0.x, p1.x) * Mathf.Tan(15f * Mathf.Deg2Rad) + 0.3f;
                for (int j = 0; j < 12; j++) list.Add(Box(Polar(c.x, 30f * j, c.y), new Vector3((p1 - p0).magnitude + 0.3f, 0.5f, wide), 30f * j, tilt));
            }
            list.Add(Box(new Vector3(0f, 10.95f, 0f), new Vector3(4.2f, 0.3f, 4.2f), 0f, 0f));
            return list;
        }

        /// <summary>The outside of the vault: distance from the middle and height at an angle of 0 (the wall head) to 90 (the eye).</summary>
        private static Vector2 Vault(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(1.9f + (Radius + Wall + 0.12f - 1.9f) * Mathf.Cos(a), 6.05f + 4.75f * Mathf.Sin(a));
        }

        private static ReliquarySolid Box(Vector3 at, Vector3 size, float yaw, float tilt) { return new ReliquarySolid { At = at, Size = size, Yaw = yaw, Tilt = tilt }; }

        /// <summary>True when a point of the hall's space lies inside the solid.</summary>
        public static bool Inside(ReliquarySolid s, Vector3 p)
        {
            Vector3 d = p - s.At;
            float y = s.Yaw * Mathf.Deg2Rad, t = s.Tilt * Mathf.Deg2Rad;
            float x = d.x * Mathf.Cos(y) + d.z * Mathf.Sin(y), z = -d.x * Mathf.Sin(y) + d.z * Mathf.Cos(y);
            float u = x * Mathf.Cos(t) + d.y * Mathf.Sin(t), v = -x * Mathf.Sin(t) + d.y * Mathf.Cos(t);
            return Mathf.Abs(u) <= s.Size.x * 0.5f && Mathf.Abs(v) <= s.Size.y * 0.5f && Mathf.Abs(z) <= s.Size.z * 0.5f;
        }

        /// <summary>True when a point lies in any solid of the list.</summary>
        public static bool Blocked(List<ReliquarySolid> solids, Vector3 p)
        {
            for (int i = 0; i < solids.Count; i++) if (Inside(solids[i], p)) return true;
            return false;
        }
    }
}
