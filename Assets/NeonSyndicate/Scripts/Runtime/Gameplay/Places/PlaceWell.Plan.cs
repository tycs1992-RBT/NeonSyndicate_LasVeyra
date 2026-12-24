using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of the Veilwell in its own frame: middle, size, turn about the upright axis, tilt about its own x axis (degrees), and the world it belongs to.</summary>
    public struct WellSolid
    {
        public Vector3 At, Size;
        public float Yaw, Pitch;
        /// <summary>0 always, 1 only in the Veil, 2 only outside, 11 to 13 a mirror stair once it has grown (Veil only).</summary>
        public int World;
    }

    /// <summary>How the Veilwell stands at one moment: which world he is in, which mirror stairs have grown (one bit each), where the top of the hub of the wheel is.</summary>
    public struct WellState
    {
        public bool Inner;
        public int Grown;
        public float Hub;
    }

    /// <summary>
    /// Plain maths over the solid boxes of the Veilwell: where the floor is, where stone is, whether a man fits, in the
    /// Veil and outside it. The game makes its colliders from the same table, and the test walks the way of the plan
    /// over it. No engine calls.
    /// </summary>
    public static partial class PlaceWellPlan
    {
        /// <summary>The man the place is built for (the player's own measures).</summary>
        public const float BodyRadius = 0.32f, BodyHeight = 1.78f, StepHeight = 0.4f;
        /// <summary>All three mirror stairs as bits.</summary>
        public const int AllStairs = 7;
        /// <summary>How far under his feet a floor may lie after a shift before the place sets him down at its foot.</summary>
        public const float DropAllowed = 1.6f;

        /// <summary>How many solid boxes never move.</summary>
        public static int SolidCount { get { return SolidData.Length / SolidStride; } }

        /// <summary>Solid box i.</summary>
        public static WellSolid Solid(int i)
        {
            int k = i * SolidStride;
            return new WellSolid
            {
                At = new Vector3(SolidData[k], SolidData[k + 1], SolidData[k + 2]),
                Size = new Vector3(SolidData[k + 3], SolidData[k + 4], SolidData[k + 5]),
                Yaw = SolidData[k + 6],
                Pitch = SolidData[k + 7],
                World = Mathf.RoundToInt(SolidData[k + 8])
            };
        }

        /// <summary>The place as it stands before anything was done: outside, no stair, the hub in the wheel.</summary>
        public static WellState Start() { return new WellState { Inner = false, Grown = 0, Hub = LiftHead.y }; }

        /// <summary>True when a box of this world code is solid in a state.</summary>
        public static bool Real(int world, WellState s)
        {
            if (world == 0) return true;
            if (world == 1) return s.Inner;
            if (world == 2) return !s.Inner;
            return s.Inner && world >= 11 && world < 11 + Stairs && (s.Grown & (1 << (world - 11))) != 0;
        }

        /// <summary>How many boxes make the hub of the wheel (a round stone out of six turned boxes).</summary>
        public const int HubBoxes = 6;

        /// <summary>Box k of the hub when its top is at a height. The hub is real outside only.</summary>
        public static WellSolid HubBox(int k, float top)
        {
            float wide = 2f * ShaftRadius * Mathf.Tan(15f * Mathf.Deg2Rad) + 0.02f;
            return new WellSolid { At = new Vector3(LiftHead.x, top - 0.3f, LiftHead.z), Size = new Vector3(wide, 0.6f, 2f * ShaftRadius), Yaw = 90f - 30f * k, World = 2 };
        }

        /// <summary>A point on a circle round the middle of the tower: degrees (0 along +x, 90 along +z), radius, height.</summary>
        public static Vector3 Round(float degrees, float radius, float y)
        {
            float t = degrees * Mathf.Deg2Rad;
            return new Vector3(TowerCentre.x + radius * Mathf.Cos(t), y, TowerCentre.z + radius * Mathf.Sin(t));
        }

        /// <summary>The mirror at the foot of stair i: strike it with Glass and the stair grows.</summary>
        public static Vector3 Mirror(int i) { return new Vector3(MirrorData[i * 3], MirrorData[i * 3 + 1], MirrorData[i * 3 + 2]); }

        /// <summary>The foot of socket i of the wheel (0 Ember, 1 Storm, 2 Glass, 3 Void).</summary>
        public static Vector3 Socket(int i) { return new Vector3(SocketData[i * 4], SocketData[i * 4 + 1], SocketData[i * 4 + 2]); }

        /// <summary>Degrees of socket i round the hub.</summary>
        public static float SocketDegrees(int i) { return SocketData[i * 4 + 3]; }

        /// <summary>How far a point is from the upright axis of the tower.</summary>
        public static float FromAxis(Vector3 local)
        {
            float x = local.x - TowerCentre.x, z = local.z - TowerCentre.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>True when he is inside the ring of standing stones (any height).</summary>
        public static bool InRing(Vector3 local) { return FromAxis(local) < RingRadius + 3f; }

        /// <summary>True when he is inside the round of the tower (any height up to its crown).</summary>
        public static bool InTower(Vector3 local) { return FromAxis(local) < TowerInner + 0.2f && local.y > -1f && local.y < TowerHeight; }

        /// <summary>True when he is in the halls behind the ring: breach hall, guardian's hall or shrine.</summary>
        public static bool InHalls(Vector3 local) { return local.z > 46.6f && local.z < 118.5f && Mathf.Abs(local.x) < (local.z > 109f ? 5.3f : 15.5f) && local.y < 14f; }

        /// <summary>True when he stands on the hub whose top is at a height.</summary>
        public static bool OnHub(Vector3 local, float top) { return FromAxis(local) < ShaftRadius - 0.15f && local.y > top - 0.35f && local.y < top + 1.2f; }

        private static Vector3 ToBox(WellSolid s, Vector3 v)
        {
            if (s.Yaw == 0f && s.Pitch == 0f) return v;
            float y = -s.Yaw * Mathf.Deg2Rad, p = -s.Pitch * Mathf.Deg2Rad;
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            return new Vector3(x, v.y * cp - z * sp, v.y * sp + z * cp);
        }

        private static bool In(WellSolid s, Vector3 point, float grow)
        {
            Vector3 q = ToBox(s, point - s.At);
            return Mathf.Abs(q.x) < s.Size.x * 0.5f + grow && Mathf.Abs(q.y) < s.Size.y * 0.5f + grow && Mathf.Abs(q.z) < s.Size.z * 0.5f + grow;
        }

        /// <summary>True when the point lies in a box that is solid in this state, each box made bigger (or smaller) by grow.</summary>
        public static bool Inside(Vector3 point, float grow, WellState state)
        {
            int n = SolidCount;
            for (int i = 0; i < n; i++)
            {
                if (!Real(Mathf.RoundToInt(SolidData[i * SolidStride + 8]), state)) continue;
                // A quick look first: most boxes are far from the point.
                int k = i * SolidStride;
                float far = SolidData[k + 3] + SolidData[k + 5] + 1f;
                if (Mathf.Abs(point.x - SolidData[k]) > far || Mathf.Abs(point.z - SolidData[k + 2]) > far) continue;
                if (In(Solid(i), point, grow)) return true;
            }
            if (!state.Inner) for (int k = 0; k < HubBoxes; k++) if (In(HubBox(k, state.Hub), point, grow)) return true;
            return false;
        }

        /// <summary>The highest floor under a point in this state: looks straight down from (x, from, z). False when nothing is below within reach.</summary>
        public static bool Ground(float x, float z, float from, float reach, WellState state, out float height)
        {
            bool hit = false;
            float best = reach;
            int n = SolidCount;
            Vector3 eye = new Vector3(x, from, z);
            for (int i = 0; i < n; i++)
            {
                int k = i * SolidStride;
                if (!Real(Mathf.RoundToInt(SolidData[k + 8]), state)) continue;
                float far = SolidData[k + 3] + SolidData[k + 5] + 1f;
                if (Mathf.Abs(x - SolidData[k]) > far || Mathf.Abs(z - SolidData[k + 2]) > far) continue;
                Down(Solid(i), eye, ref best, ref hit);
            }
            if (!state.Inner) for (int k = 0; k < HubBoxes; k++) Down(HubBox(k, state.Hub), eye, ref best, ref hit);
            height = from - best;
            return hit;
        }

        private static void Down(WellSolid s, Vector3 eye, ref float best, ref bool hit)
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

        /// <summary>True when a man standing with his feet at this point would stand in stone in this state (his feet may touch the floor).</summary>
        public static bool Blocked(Vector3 feet, WellState state)
        {
            for (int k = 0; k < 3; k++)
            {
                float y = feet.y + (k == 0 ? StepHeight + 0.12f : k == 1 ? 1.05f : BodyHeight - 0.05f);
                if (Inside(new Vector3(feet.x, y, feet.z), 0f, state)) return true;
                for (int a = 0; a < 8; a++)
                {
                    float t = a * Mathf.PI * 0.25f;
                    if (Inside(new Vector3(feet.x + Mathf.Cos(t) * BodyRadius, y, feet.z + Mathf.Sin(t) * BodyRadius), 0f, state)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// After a shift: true when he cannot stay where he is in the new world, because the floor under him is gone
        /// (nothing within DropAllowed below his feet) or because stone stands where he stands. Then the place sets
        /// him down gently at its foot; it never lets him fall.
        /// </summary>
        public static bool MustSetDown(Vector3 feet, WellState now)
        {
            if (!InRing(feet) || feet.y < -0.5f) return false;
            if (Blocked(feet, now)) return true;
            float height;
            return !Ground(feet.x, feet.z, feet.y + StepHeight + 0.05f, DropAllowed + StepHeight + 0.05f, now, out height);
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
