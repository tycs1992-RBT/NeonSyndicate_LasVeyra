using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid box of the Kiln in its own frame: middle, size, turn about the upright axis, tilt about its own x axis (degrees).</summary>
    public struct KilnSolid
    {
        public Vector3 At, Size;
        public float Yaw, Pitch;
    }

    /// <summary>
    /// Plain maths over the solid boxes of the Cinderthroat Kiln: where the floor is, where rock is, whether a man fits.
    /// The game makes its colliders from the same table, and the test walks the way of the plan over it. No engine calls.
    /// </summary>
    public static partial class PlaceKilnPlan
    {
        /// <summary>The man the place is built for (the player's own measures).</summary>
        public const float BodyRadius = 0.32f, BodyHeight = 1.78f, StepHeight = 0.4f;

        /// <summary>How many solid boxes there are.</summary>
        public static int SolidCount { get { return SolidData.Length / SolidStride; } }

        /// <summary>Solid box i.</summary>
        public static KilnSolid Solid(int i)
        {
            int k = i * SolidStride;
            return new KilnSolid
            {
                At = new Vector3(SolidData[k], SolidData[k + 1], SolidData[k + 2]),
                Size = new Vector3(SolidData[k + 3], SolidData[k + 4], SolidData[k + 5]),
                Yaw = SolidData[k + 6],
                Pitch = SolidData[k + 7]
            };
        }

        /// <summary>A direction or offset of the frame as box i sees it (turn first undone, then the tilt).</summary>
        private static Vector3 ToBox(KilnSolid s, Vector3 v)
        {
            float y = -s.Yaw * Mathf.Deg2Rad, p = -s.Pitch * Mathf.Deg2Rad;
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y), cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            float x = v.x * cy + v.z * sy, z = -v.x * sy + v.z * cy;
            return new Vector3(x, v.y * cp - z * sp, v.y * sp + z * cp);
        }

        /// <summary>True when the point lies in a solid box, each box made bigger (or smaller) by grow on every side.</summary>
        public static bool Inside(Vector3 point, float grow)
        {
            int n = SolidCount;
            for (int i = 0; i < n; i++)
            {
                KilnSolid s = Solid(i);
                Vector3 q = ToBox(s, point - s.At);
                if (Mathf.Abs(q.x) < s.Size.x * 0.5f + grow && Mathf.Abs(q.y) < s.Size.y * 0.5f + grow && Mathf.Abs(q.z) < s.Size.z * 0.5f + grow) return true;
            }
            return false;
        }

        /// <summary>
        /// The highest floor under a point: looks straight down from (x, from, z). False when nothing is below within
        /// reach. Works for the sloping ramps too.
        /// </summary>
        public static bool Ground(float x, float z, float from, float reach, out float height)
        {
            height = 0f;
            bool hit = false;
            float best = reach;
            int n = SolidCount;
            for (int i = 0; i < n; i++)
            {
                KilnSolid s = Solid(i);
                Vector3 o = ToBox(s, new Vector3(x, from, z) - s.At), d = ToBox(s, Vector3.down), h = s.Size * 0.5f;
                float t0 = 0f, t1 = best;
                if (!Slab(o.x, d.x, h.x, ref t0, ref t1) || !Slab(o.y, d.y, h.y, ref t0, ref t1) || !Slab(o.z, d.z, h.z, ref t0, ref t1)) continue;
                if (t0 <= 0f) { best = 0f; hit = true; continue; }
                best = t0;
                hit = true;
            }
            height = from - best;
            return hit;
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

        /// <summary>True when a man standing with his feet at this point would stand in rock (his feet may touch the floor).</summary>
        public static bool Blocked(Vector3 feet)
        {
            for (int k = 0; k < 3; k++)
            {
                float y = feet.y + (k == 0 ? StepHeight + 0.12f : k == 1 ? 1.05f : BodyHeight - 0.05f);
                if (Inside(new Vector3(feet.x, y, feet.z), 0f)) return true;
                for (int a = 0; a < 8; a++)
                {
                    float t = a * Mathf.PI * 0.25f;
                    if (Inside(new Vector3(feet.x + Mathf.Cos(t) * BodyRadius, y, feet.z + Mathf.Sin(t) * BodyRadius), 0f)) return true;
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
    }
}
