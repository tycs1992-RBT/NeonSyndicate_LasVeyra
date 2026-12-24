using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of the Stormcage Spire in its own frame: middle, size, turn about the upright axis, tilt about its own x axis (degrees).</summary>
    public struct CageSolid
    {
        public Vector3 At, Size;
        public float Yaw, Pitch;
    }

    /// <summary>One piece of the kit as it stands: part, place, turn, tilt, scale, and the family whose crystal it shows (-1 its own).</summary>
    public struct CagePiece
    {
        public string Part;
        public Vector3 At, Scale;
        public float Yaw, Pitch;
        public int Family;
    }

    /// <summary>
    /// Plain maths over the solid boxes of the Stormcage Spire: where the floor is, where iron is, whether a man fits,
    /// where the lift, the hoist and the sled stand, where an anchor ring pulls him. The game makes its colliders from
    /// the same table, and the test goes the way of the plan over it. No engine calls.
    /// </summary>
    public static partial class PlaceCagePlan
    {
        /// <summary>The man the place is built for (the player's own measures).</summary>
        public const float BodyRadius = 0.32f, BodyHeight = 1.78f, StepHeight = 0.4f;

        /// <summary>The three runners: the lift at the foot, the hoist beside the cages, the sled of the zip rail.</summary>
        public const int Lift = 0, Hoist = 1, Sled = 2, Movers = 3;

        /// <summary>How thick the floor of a runner is, and how high its two side rails stand.</summary>
        public const float MoverThick = 0.3f, MoverRail = 1.1f;

        public static int SolidCount { get { return SolidData.Length / SolidStride; } }
        public static int PieceCount { get { return PieceData.Length / PieceStride; } }
        public static int RouteCount { get { return RouteData.Length / 4; } }

        /// <summary>Solid box i.</summary>
        public static CageSolid Solid(int i)
        {
            int k = i * SolidStride;
            return new CageSolid
            {
                At = new Vector3(SolidData[k], SolidData[k + 1], SolidData[k + 2]),
                Size = new Vector3(SolidData[k + 3], SolidData[k + 4], SolidData[k + 5]),
                Yaw = SolidData[k + 6],
                Pitch = SolidData[k + 7]
            };
        }

        /// <summary>Piece i of the standing kit.</summary>
        public static CagePiece Piece(int i)
        {
            int k = i * PieceStride;
            return new CagePiece
            {
                Part = PieceNames[Mathf.RoundToInt(PieceData[k])],
                At = new Vector3(PieceData[k + 1], PieceData[k + 2], PieceData[k + 3]),
                Yaw = PieceData[k + 4],
                Pitch = PieceData[k + 5],
                Scale = new Vector3(PieceData[k + 6], PieceData[k + 7], PieceData[k + 8]),
                Family = Mathf.RoundToInt(PieceData[k + 9])
            };
        }

        /// <summary>Point k of anchor ring i: 0 where he stands, 1 out under the porch, 2 up past its lip, 3 down on it, 4 the ring itself.</summary>
        public static Vector3 Ring(int i, int k)
        {
            int at = i * 15 + k * 3;
            return new Vector3(RingData[at], RingData[at + 1], RingData[at + 2]);
        }

        /// <summary>How long the pull of ring i is from a start point, in metres.</summary>
        public static float PullLength(int i, Vector3 from)
        {
            return (Ring(i, 1) - from).magnitude + (Ring(i, 2) - Ring(i, 1)).magnitude + (Ring(i, 3) - Ring(i, 2)).magnitude;
        }

        /// <summary>Where the pull of ring i has brought him after so many metres from his start point.</summary>
        public static Vector3 PullAt(int i, Vector3 from, float metres)
        {
            Vector3 a = from;
            for (int k = 1; k <= 3; k++)
            {
                Vector3 b = Ring(i, k);
                float leg = (b - a).magnitude;
                if (metres <= leg || k == 3) return leg < 1e-4f ? b : Vector3.Lerp(a, b, Mathf.Clamp01(metres / leg));
                metres -= leg;
                a = b;
            }
            return a;
        }

        /// <summary>The foot of engine i on the shaft.</summary>
        public static Vector3 EngineFoot(int i) { return new Vector3(EngineData[i * 5], Floors[2], EngineData[i * 5 + 1]); }
        public static float EngineYaw(int i) { return EngineData[i * 5 + 2]; }
        /// <summary>The way engine i looks (away from the shaft).</summary>
        public static Vector3 EngineOut(int i)
        {
            float r = EngineYaw(i) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
        }
        /// <summary>The hub of the flywheel of engine i: strike here.</summary>
        public static Vector3 EngineHub(int i) { return EngineFoot(i) + EngineOut(i) * 1.66f + new Vector3(0f, 1.2f, 0f); }
        public static WarFamily EngineShows(int i) { return (WarFamily)Mathf.RoundToInt(EngineData[i * 5 + 3]); }
        public static WarFamily EngineWants(int i) { return (WarFamily)Mathf.RoundToInt(EngineData[i * 5 + 4]); }

        /// <summary>Where the top of the floor of a runner is at stop k.</summary>
        public static Vector3 Stop(int mover, int k)
        {
            if (mover == Lift) return k == 0 ? LiftFoot : LiftHead;
            if (mover == Sled) return k == 0 ? SledHead : SledFoot;
            return new Vector3(HoistX, HoistStops[Mathf.Clamp(k, 0, HoistStops.Length - 1)], HoistZ);
        }

        public static int Stops(int mover) { return mover == Hoist ? HoistStops.Length : 2; }

        /// <summary>The floor of a runner whose top middle is at a point.</summary>
        public static CageSolid MoverFloor(Vector3 top)
        {
            return new CageSolid { At = new Vector3(top.x, top.y - MoverThick * 0.5f, top.z), Size = new Vector3(LiftHalf * 2f, MoverThick, LiftHalf * 2f) };
        }

        /// <summary>Side rail 0 or 1 of a runner whose top middle is at a point (the hoist is turned a quarter: its rails lie along x).</summary>
        public static CageSolid MoverRailBox(int mover, Vector3 top, int side)
        {
            float off = (side == 0 ? -1f : 1f) * (LiftHalf - 0.1f);
            bool turned = mover == Hoist;
            return new CageSolid
            {
                At = new Vector3(top.x + (turned ? 0f : off), top.y + MoverRail * 0.5f, top.z + (turned ? off : 0f)),
                Size = turned ? new Vector3(LiftHalf * 2f, MoverRail, 0.16f) : new Vector3(0.16f, MoverRail, LiftHalf * 2f)
            };
        }

        /// <summary>True when he stands on a runner whose top middle is at a point.</summary>
        public static bool OnMover(Vector3 local, Vector3 top)
        {
            float half = LiftHalf - 0.15f;
            return Mathf.Abs(local.x - top.x) < half && Mathf.Abs(local.z - top.z) < half && local.y > top.y - 0.4f && local.y < top.y + 1.3f;
        }

        /// <summary>Door i when shut: middle and size.</summary>
        public static CageSolid Door(int i)
        {
            int k = i * 6;
            return new CageSolid { At = new Vector3(DoorData[k], DoorData[k + 1], DoorData[k + 2]), Size = new Vector3(DoorData[k + 3], DoorData[k + 4], DoorData[k + 5]) };
        }

        private static Vector3 ToBox(CageSolid s, Vector3 v)
        {
            if (s.Yaw == 0f && s.Pitch == 0f) return v;
            float y = -s.Yaw * Mathf.Deg2Rad, p = -s.Pitch * Mathf.Deg2Rad;
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            return new Vector3(x, v.y * cp - z * sp, v.y * sp + z * cp);
        }

        private static bool In(CageSolid s, Vector3 point, float grow)
        {
            Vector3 q = ToBox(s, point - s.At);
            return Mathf.Abs(q.x) < s.Size.x * 0.5f + grow && Mathf.Abs(q.y) < s.Size.y * 0.5f + grow && Mathf.Abs(q.z) < s.Size.z * 0.5f + grow;
        }

        /// <summary>True when the point lies in a solid box, each box made bigger (or smaller) by grow; more are the boxes that move.</summary>
        public static bool Inside(Vector3 point, float grow, CageSolid[] more)
        {
            int n = SolidCount;
            for (int i = 0; i < n; i++) if (In(Solid(i), point, grow)) return true;
            if (more != null) for (int i = 0; i < more.Length; i++) if (In(more[i], point, grow)) return true;
            return false;
        }

        /// <summary>The highest floor under a point: looks straight down from (x, from, z). False when nothing is below within reach.</summary>
        public static bool Ground(float x, float z, float from, float reach, CageSolid[] more, out float height)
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

        private static void Down(CageSolid s, Vector3 eye, ref float best, ref bool hit)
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

        /// <summary>True when a man standing with his feet at this point would stand in iron (his feet may touch the floor).</summary>
        public static bool Blocked(Vector3 feet, CageSolid[] more)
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
