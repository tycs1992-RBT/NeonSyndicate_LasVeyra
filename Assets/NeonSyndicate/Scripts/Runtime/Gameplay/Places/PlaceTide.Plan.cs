using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of the Tidegrave in its own frame: middle, size, turn about the upright axis, tilt about its own x axis (degrees).</summary>
    public struct TideSolid
    {
        public Vector3 At, Size;
        public float Yaw, Pitch;
    }

    /// <summary>
    /// Plain maths over the solid boxes of the Tidegrave: where the floor is, where stone is, whether a man fits, where
    /// the five pull slabs and the lift stone are. The game makes its colliders from the same table, and the test walks
    /// the way of the plan over it. No engine calls.
    /// </summary>
    public static partial class PlaceTidePlan
    {
        /// <summary>The man the place is built for (the player's own measures).</summary>
        public const float BodyRadius = 0.32f, BodyHeight = 1.78f, StepHeight = 0.4f;

        /// <summary>How many pull slabs cross the pit, and all of them as bits.</summary>
        public const int Slabs = 5, AllSlabs = 31;

        /// <summary>How many solid boxes never move.</summary>
        public static int SolidCount { get { return SolidData.Length / SolidStride; } }

        /// <summary>Solid box i.</summary>
        public static TideSolid Solid(int i)
        {
            int k = i * SolidStride;
            return new TideSolid
            {
                At = new Vector3(SolidData[k], SolidData[k + 1], SolidData[k + 2]),
                Size = new Vector3(SolidData[k + 3], SolidData[k + 4], SolidData[k + 5]),
                Yaw = SolidData[k + 6],
                Pitch = SolidData[k + 7]
            };
        }

        /// <summary>Where the middle of the top of slab i ends up.</summary>
        public static Vector3 SlabDock(int i) { return new Vector3(SlabData[i * 6], SlabData[i * 6 + 1], SlabData[i * 6 + 2]); }

        /// <summary>Where the middle of the top of slab i waits before it is pulled.</summary>
        public static Vector3 SlabPark(int i) { return new Vector3(SlabData[i * 6 + 3], SlabData[i * 6 + 4], SlabData[i * 6 + 5]); }

        /// <summary>The middle of the top of slab i on its way: 0 waiting, 1 in its place. It starts gently and lands gently.</summary>
        public static Vector3 SlabAt(int i, float t)
        {
            t = Mathf.Clamp01(t);
            return Vector3.Lerp(SlabPark(i), SlabDock(i), t * t * (3f - 2f * t));
        }

        /// <summary>The knot of slab i: strike it and the slab comes.</summary>
        public static Vector3 Knot(int i) { return new Vector3(KnotData[i * 3], KnotData[i * 3 + 1], KnotData[i * 3 + 2]); }

        /// <summary>The foot of tide stone i (0 Ember, 1 Glass, 2 Storm, 3 Void).</summary>
        public static Vector3 Stone(int i) { return new Vector3(StoneData[i * 3], StoneData[i * 3 + 1], StoneData[i * 3 + 2]); }

        /// <summary>The solid box of a slab whose top middle is at a point.</summary>
        public static TideSolid SlabBox(Vector3 top)
        {
            return new TideSolid { At = new Vector3(top.x, top.y - SlabThick * 0.5f, top.z), Size = new Vector3(SlabSide, SlabThick, SlabSide) };
        }

        /// <summary>The solid box of the lift stone when its top is at a height.</summary>
        public static TideSolid LiftBox(float top)
        {
            return new TideSolid { At = new Vector3(LiftHead.x, top - 0.3f, LiftHead.z), Size = new Vector3(LiftSide, 0.6f, LiftSide) };
        }

        /// <summary>The solid box of the cracked wall while it stands.</summary>
        public static TideSolid WallBox()
        {
            return new TideSolid { At = new Vector3(WallData[0], WallData[1] + WallData[4] * 0.5f, WallData[2]), Size = new Vector3(WallData[3], WallData[4], WallData[5]) };
        }

        /// <summary>A direction or offset of the frame as a box sees it (turn first undone, then the tilt).</summary>
        private static Vector3 ToBox(TideSolid s, Vector3 v)
        {
            if (s.Yaw == 0f && s.Pitch == 0f) return v;
            float y = -s.Yaw * Mathf.Deg2Rad, p = -s.Pitch * Mathf.Deg2Rad;
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            return new Vector3(x, v.y * cp - z * sp, v.y * sp + z * cp);
        }

        private static bool In(TideSolid s, Vector3 point, float grow)
        {
            Vector3 q = ToBox(s, point - s.At);
            return Mathf.Abs(q.x) < s.Size.x * 0.5f + grow && Mathf.Abs(q.y) < s.Size.y * 0.5f + grow && Mathf.Abs(q.z) < s.Size.z * 0.5f + grow;
        }

        /// <summary>True when the point lies in a solid box that never moves, each box made bigger (or smaller) by grow.</summary>
        public static bool Inside(Vector3 point, float grow) { return Inside(point, grow, null); }

        /// <summary>The same, with the boxes that move (slabs in their places, the lift stone) counted too.</summary>
        public static bool Inside(Vector3 point, float grow, TideSolid[] more)
        {
            int n = SolidCount;
            for (int i = 0; i < n; i++) if (In(Solid(i), point, grow)) return true;
            if (more != null) for (int i = 0; i < more.Length; i++) if (In(more[i], point, grow)) return true;
            return false;
        }

        /// <summary>The highest floor under a point: looks straight down from (x, from, z). False when nothing is below within reach.</summary>
        public static bool Ground(float x, float z, float from, float reach, out float height) { return Ground(x, z, from, reach, null, out height); }

        /// <summary>The same, with the boxes that move counted too.</summary>
        public static bool Ground(float x, float z, float from, float reach, TideSolid[] more, out float height)
        {
            bool hit = false;
            float best = reach;
            int n = SolidCount;
            Vector3 eye = new Vector3(x, from, z);
            for (int i = 0; i < n; i++) Down(Solid(i), eye, ref best, ref hit);
            if (more != null) for (int i = 0; i < more.Length; i++) Down(more[i], eye, ref best, ref hit);
            height = from - best;
            return hit;
        }

        private static void Down(TideSolid s, Vector3 eye, ref float best, ref bool hit)
        {
            Vector3 o = ToBox(s, eye - s.At), d = ToBox(s, Vector3.down), h = s.Size * 0.5f;
            float t0 = 0f, t1 = best;
            if (!Slab(o.x, d.x, h.x, ref t0, ref t1) || !Slab(o.y, d.y, h.y, ref t0, ref t1) || !Slab(o.z, d.z, h.z, ref t0, ref t1)) return;
            best = t0 <= 0f ? 0f : t0;
            hit = true;
        }

        private static bool Slab(float o, float d, float h, ref float t0, ref float t1)
        {
            if (Mathf.Abs(d) < 1e-6f) return Mathf.Abs(o) <= h;
            float a = (-h - o) / d, b = (h - o) / d;
            if (a > b) { float c = a; a = b; b = c; }
            if (a > t0) t0 = a;
            if (b < t1) t1 = b;
            return t0 <= t1;
        }

        /// <summary>True when a man standing with his feet at this point would stand in stone (his feet may touch the floor).</summary>
        public static bool Blocked(Vector3 feet) { return Blocked(feet, null); }

        /// <summary>The same, with the boxes that move counted too.</summary>
        public static bool Blocked(Vector3 feet, TideSolid[] more)
        {
            for (int k = 0; k < 3; k++)
            {
                float y = feet.y + (k == 0 ? StepHeight + 0.12f : k == 1 ? 1.05f : BodyHeight - 0.05f);
                if (Inside(new Vector3(feet.x, y, feet.z), 0f, more)) return true;
                for (int a = 0; a < 8; a++)
                {
                    float t = a * Mathf.PI * 0.25f;
                    if (Inside(new Vector3(feet.x + Mathf.Cos(t) * BodyRadius, y, feet.z + Mathf.Sin(t) * BodyRadius), 0f, more)) return true;
                }
            }
            return false;
        }

        /// <summary>True when a point of the frame lies over the open pit: inside its round wall, but not in the grave nave or the drum of the wheel room that stand in it.</summary>
        public static bool OverPit(Vector3 local)
        {
            float dz = local.z - PitZ, dw = local.z - WheelZ;
            if (local.x * local.x + dz * dz >= (PitRadius - 0.2f) * (PitRadius - 0.2f)) return false;
            if (local.z > NaveFrom - 0.2f && Mathf.Abs(local.x) < 4.7f) return false;
            return local.x * local.x + dw * dw > (WheelRadius + 3.2f) * (WheelRadius + 3.2f);
        }

        /// <summary>How far below the slabs he counts as fallen (the pier of the cracked wall lies 0.7 m below them and is part of the way).</summary>
        public const float FallDepth = 1.6f;

        /// <summary>True when he has fallen off the way: over the pit and below the slabs (in the sand, or on the sunk arc of the ring). Then the place sets him back on the jetty.</summary>
        public static bool Fallen(Vector3 local) { return OverPit(local) && local.y < SlabTop - FallDepth && local.y > PitFloor - 6f; }

        /// <summary>True when he is under the ground of the place: on the slabs near the gate, on the stair or in a room.</summary>
        public static bool Under(Vector3 local) { return local.z > 18f && local.y < -0.3f; }

        /// <summary>True when he stands on the lift stone whose top is at a height.</summary>
        public static bool OnLift(Vector3 local, float top)
        {
            float half = LiftSide * 0.5f - 0.1f;
            return Mathf.Abs(local.x - LiftHead.x) < half && Mathf.Abs(local.z - LiftHead.z) < half && local.y > top - 0.35f && local.y < top + 1.2f;
        }

        /// <summary>A point of the frame in the world of a place that stands at origin, turned by yaw degrees.</summary>
        public static Vector3 ToWorld(Vector3 origin, float yaw, Vector3 local)
        {
            float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector3(origin.x + local.x * c + local.z * s, origin.y + local.y, origin.z - local.x * s + local.z * c);
        }

        /// <summary>A point of the world in the frame of a place that stands at origin, turned by yaw degrees.</summary>
        public static Vector3 ToLocal(Vector3 origin, float yaw, Vector3 world)
        {
            float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            float x = world.x - origin.x, z = world.z - origin.z;
            return new Vector3(x * c - z * s, world.y - origin.y, x * s + z * c);
        }
    }
}
