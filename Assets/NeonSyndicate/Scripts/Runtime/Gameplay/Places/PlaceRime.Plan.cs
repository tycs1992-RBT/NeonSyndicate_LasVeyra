using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of Rimehollow in its own frame: middle, size, turn about the upright axis, tilt about its own x axis (degrees).</summary>
    public struct RimeSolid
    {
        public Vector3 At, Size;
        public float Yaw, Pitch;
    }

    /// <summary>
    /// Plain maths over the solid boxes of Rimehollow: where the floor is, where stone is, whether a man fits, where the
    /// five bowls, the two ice doors and the wind of the gallery are. The game makes its colliders from the same table,
    /// and the test walks the way of the plan over it. No engine calls.
    /// </summary>
    public static partial class PlaceRimePlan
    {
        /// <summary>The man the place is built for (the player's own measures).</summary>
        public const float BodyRadius = 0.32f, BodyHeight = 1.78f, StepHeight = 0.4f;

        /// <summary>How many cold bowls stand in the line, and how many ice doors bar it.</summary>
        public const int Bowls = 5, IceDoors = 2;

        /// <summary>The bowl the Void wind blows over: fire lives there only while the wind is stilled.</summary>
        public const int WindBowl = 2;

        /// <summary>How many solid boxes never move.</summary>
        public static int SolidCount { get { return SolidData.Length / SolidStride; } }

        /// <summary>Solid box i.</summary>
        public static RimeSolid Solid(int i)
        {
            int k = i * SolidStride;
            return new RimeSolid
            {
                At = new Vector3(SolidData[k], SolidData[k + 1], SolidData[k + 2]),
                Size = new Vector3(SolidData[k + 3], SolidData[k + 4], SolidData[k + 5]),
                Yaw = SolidData[k + 6],
                Pitch = SolidData[k + 7]
            };
        }

        /// <summary>The foot of bowl i of the line.</summary>
        public static Vector3 Bowl(int i) { return new Vector3(BowlData[i * 3], BowlData[i * 3 + 1], BowlData[i * 3 + 2]); }

        /// <summary>Where the fire of bowl i burns (what a strike has to reach).</summary>
        public static Vector3 BowlFire(int i) { return Bowl(i) + new Vector3(0f, 1.1f, 0f); }

        /// <summary>The solid box of ice door i of the gallery while it stands.</summary>
        public static RimeSolid IceBox(int i)
        {
            int k = i * 6;
            return new RimeSolid { At = new Vector3(IceData[k], IceData[k + 1], IceData[k + 2]), Size = new Vector3(IceData[k + 3], IceData[k + 4], IceData[k + 5]) };
        }

        /// <summary>The solid box of door i of the place while it is shut.</summary>
        public static RimeSolid DoorBox(int i)
        {
            int k = i * 6;
            return new RimeSolid { At = new Vector3(DoorData[k], DoorData[k + 1], DoorData[k + 2]), Size = new Vector3(DoorData[k + 3], DoorData[k + 4], DoorData[k + 5]) };
        }

        /// <summary>How many ice doors stand between the great fire and bowl i (0, 1 or 2).</summary>
        public static int DoorsBefore(int bowl)
        {
            int n = 0;
            float z = BowlData[bowl * 3 + 2];
            for (int i = 0; i < IceDoors; i++) if (IceData[i * 6 + 2] < z) n++;
            return n;
        }

        /// <summary>A direction or offset of the frame as a box sees it (turn first undone, then the tilt).</summary>
        private static Vector3 ToBox(RimeSolid s, Vector3 v)
        {
            if (s.Yaw == 0f && s.Pitch == 0f) return v;
            float y = -s.Yaw * Mathf.Deg2Rad, p = -s.Pitch * Mathf.Deg2Rad;
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            return new Vector3(x, v.y * cp - z * sp, v.y * sp + z * cp);
        }

        private static bool In(RimeSolid s, Vector3 point, float grow)
        {
            Vector3 q = ToBox(s, point - s.At);
            return Mathf.Abs(q.x) < s.Size.x * 0.5f + grow && Mathf.Abs(q.y) < s.Size.y * 0.5f + grow && Mathf.Abs(q.z) < s.Size.z * 0.5f + grow;
        }

        /// <summary>True when the point lies in a solid box that never moves, each box made bigger (or smaller) by grow.</summary>
        public static bool Inside(Vector3 point, float grow) { return Inside(point, grow, null); }

        /// <summary>The same, with boxes that can go (doors that are shut, ice that stands) counted too.</summary>
        public static bool Inside(Vector3 point, float grow, RimeSolid[] more)
        {
            int n = SolidCount;
            for (int i = 0; i < n; i++) if (In(Solid(i), point, grow)) return true;
            if (more != null) for (int i = 0; i < more.Length; i++) if (In(more[i], point, grow)) return true;
            return false;
        }

        /// <summary>The highest floor under a point: looks straight down from (x, from, z). False when nothing is below within reach.</summary>
        public static bool Ground(float x, float z, float from, float reach, out float height)
        {
            bool hit = false;
            float best = reach;
            int n = SolidCount;
            Vector3 eye = new Vector3(x, from, z);
            for (int i = 0; i < n; i++) Down(Solid(i), eye, ref best, ref hit);
            height = from - best;
            return hit;
        }

        private static void Down(RimeSolid s, Vector3 eye, ref float best, ref bool hit)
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

        /// <summary>The same, with boxes that can go counted too.</summary>
        public static bool Blocked(Vector3 feet, RimeSolid[] more)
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

        /// <summary>The floor of the gallery at a depth: three terraces and the two flights between them.</summary>
        public static float GalleryFloor(float z)
        {
            int k = 0;
            for (int i = 0; i < IceDoors; i++)
            {
                float foot = IceData[i * 6 + 2] + 0.6f;   // the flight begins where the wall of the ice door ends, 0.6 m behind the middle of the ice
                if (z < foot) break;
                float top = i == 0 ? TerraceA : TerraceB;
                if (z < foot + 3.2f) return top - StepRise * Mathf.Min(7f, Mathf.Floor((z - foot) / 0.4f + 1e-4f));
                k = i + 1;
            }
            return k == 0 ? TerraceA : k == 1 ? TerraceB : TerraceC;
        }

        /// <summary>True when a point of the frame lies in the gallery where the fire is carried.</summary>
        public static bool InGallery(Vector3 local)
        {
            return Mathf.Abs(local.x) < GalleryHalf + 0.3f && local.z > FallFront - 1f && local.z < GalleryTo + 0.5f && local.y > TerraceC - 1f && local.y < GalleryRoof + 1f;
        }

        /// <summary>True when he is inside the rock of the place: in the gallery, on the stair or in a room.</summary>
        public static bool Under(Vector3 local)
        {
            if (InGallery(local)) return true;
            return local.z > FallFront + 0.5f && local.y < TerraceC + 6f && local.y > -1f && Mathf.Abs(local.x) < 19.5f;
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
