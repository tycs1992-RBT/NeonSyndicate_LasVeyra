using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One solid thing of the Proving Ring: a box in the ring's own space (x east, z north, y up from the ground).</summary>
    public struct RingSolid
    {
        /// <summary>The middle of the box.</summary>
        public Vector3 At;
        /// <summary>Its size before it is turned.</summary>
        public Vector3 Size;
        /// <summary>The turn about the upright axis, in degrees.</summary>
        public float Yaw;
    }

    /// <summary>
    /// Where everything of the Proving Ring stands, as plain numbers (no engine calls, tested offline). Angles are in degrees
    /// from east towards north; home lies south. The same numbers stand at the top of tools/look/blender/ring_place.py,
    /// which makes the meshes: change both together.
    /// </summary>
    public static class RingLayout
    {
        /// <summary>The solid floor: how many boxes make the round, how far they reach and how thick they are.</summary>
        public const int FloorBoxes = 6;
        public const float FloorReach = 11.9f, FloorThick = 0.3f;
        public const float Radius = 11f, FoeRadius = 8.5f, Top = 0.07f, RimInner = 11.75f, RimOuter = 12.30f;
        public const float GateRadius = 12f, GateHalf = 1.55f, GateScale = 4f, StoneRadius = 12.05f, StoneOffset = 15.2f;
        public const float StandRadius = 14.3f, StandFrom = 231f, StandTo = 257f, FormHang = 1.84f;
        public const float MarkAngle = 112f, MarkRadius = 15f, MarkTall = 9f, KeeperYaw = 205f, StartYaw = 0f;
        /// <summary>Half the width that stays free on each of the four ways through the ring.</summary>
        public const float WayHalfWidth = 2.4f;
        public const int Gates = 4, Forms = 12, MostFoes = 10;

        /// <summary>The middle of the spot in the home court, in front of Veyra Lofts, before the ground is measured.</summary>
        public static readonly Vector3 HomeCentre = new Vector3(-3f, 0.15f, 37.5f);
        public static readonly Vector3 Keeper = new Vector3(4.3f, 0.10f, -13.3f), Start = new Vector3(0f, Top, -6.5f);

        private static readonly float[] BrazierAt = { 64.5f, 115.5f, 244.5f, 295.5f }, BannerAt = { 25.5f, 154.5f, 205.5f, 334.5f };
        private static readonly int[] GateSeq = { 0, 1, 0, 1, 3, 2, 0, 1, 3, 2 }, RowSeq = { 0, 0, 1, 1, 0, 0, 2, 2, 1, 1 };
        private static readonly float[] RowSide = { 0f, 0.7f, -0.7f };

        /// <summary>A point on the ground at a distance and an angle from the middle.</summary>
        public static Vector3 Polar(float radius, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(radius * Mathf.Cos(a), 0f, radius * Mathf.Sin(a));
        }

        /// <summary>The turn that makes something look from one point to another (0 looks north).</summary>
        public static float YawTo(Vector3 from, Vector3 to)
        {
            return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        }

        /// <summary>Gate 0 stands north east (Ember), 1 north west (Storm), 2 south west (Void), 3 south east (Glass).</summary>
        public static float GateAngle(int gate) { return 45f + 90f * (gate & 3); }

        /// <summary>The family of a gate and of its quarter of the floor, as the number of the family (0 Ember to 3 Glass).</summary>
        public static int GateFamily(int gate) { return gate & 3; }

        /// <summary>How many banners hang behind the rim.</summary>
        public static int Banners { get { return BannerAt.Length; } }

        /// <summary>The banner whose cloth, bar or upper pole a point belongs to, or -1.</summary>
        public static int BannerNear(Vector3 local)
        {
            if (local.y < 1.35f) return -1;
            for (int i = 0; i < BannerAt.Length; i++)
            {
                Vector3 p = Polar(RimOuter + 0.25f, BannerAt[i]);
                if (new Vector2(local.x - p.x, local.z - p.z).sqrMagnitude < 0.75f * 0.75f) return i;
            }
            return -1;
        }

        /// <summary>The gate of a family.</summary>
        public static int GateOfFamily(int family) { return family & 3; }

        /// <summary>The middle of a gate on the ground.</summary>
        public static Vector3 Gate(int gate) { return Polar(GateRadius, GateAngle(gate)); }

        /// <summary>One of the two stone piers of a gate (side -1 or 1).</summary>
        public static Vector3 Pier(int gate, int side)
        {
            float a = GateAngle(gate) * Mathf.Deg2Rad;
            return Gate(gate) + new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (side * GateHalf);
        }

        /// <summary>The gate nearest to a point.</summary>
        public static int NearestGate(Vector3 local)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int g = 0; g < Gates; g++)
            {
                Vector3 d = Gate(g) - local;
                float q = d.x * d.x + d.z * d.z;
                if (q < least) { least = q; best = g; }
            }
            return best;
        }

        /// <summary>The lectern stands a short step in front of the keeper.</summary>
        public static Vector3 Lectern
        {
            get
            {
                float a = KeeperYaw * Mathf.Deg2Rad;
                return new Vector3(Keeper.x + 0.8f * Mathf.Sin(a), 0.10f, Keeper.z + 0.8f * Mathf.Cos(a));
            }
        }

        /// <summary>
        /// Where opponent i of count stands when a bout begins: the two gates ahead of Malik first, then the two behind,
        /// then a second and third row towards the middle. Always inside FoeRadius and never on top of each other
        /// (for up to MostFoes).
        /// </summary>
        public static Vector3 FoeSpot(int i, int count)
        {
            int k = Mathf.Abs(i) % MostFoes, gate = GateSeq[k], row = RowSeq[k];
            float a = GateAngle(gate) * Mathf.Deg2Rad, r = FoeRadius - 0.2f - 1.6f * row, side = RowSide[row] * (gate % 2 == 0 ? 1f : -1f);
            return new Vector3(r * Mathf.Cos(a) - side * Mathf.Sin(a), Top, r * Mathf.Sin(a) + side * Mathf.Cos(a));
        }

        /// <summary>The gate opponent i steps out of.</summary>
        public static int FoeGate(int i) { return GateSeq[Mathf.Abs(i) % MostFoes]; }

        /// <summary>Opponents look at the middle of the floor.</summary>
        public static float FoeYaw(int i, int count) { return YawTo(FoeSpot(i, count), Vector3.zero); }

        /// <summary>The angle at which form i of twelve hangs on the stand.</summary>
        public static float FormAngle(int form) { return StandFrom + (StandTo - StandFrom) * ((form % Forms) + 0.5f) / Forms; }

        /// <summary>Where form i hangs: the elbow end, under the beam of the stand.</summary>
        public static Vector3 FormSpot(int form)
        {
            Vector3 p = Polar(StandRadius - 0.02f, FormAngle(form));
            p.y = FormHang;
            return p;
        }

        /// <summary>The foot of the landmark crystal.</summary>
        public static Vector3 Mark { get { return Polar(MarkRadius, MarkAngle); } }

        private static RingSolid Box(float radius, float degrees, float across, float tall, float along, float bottom)
        {
            Vector3 p = Polar(radius, degrees);
            p.y = bottom + tall * 0.5f;
            return new RingSolid { At = p, Size = new Vector3(across, tall, along), Yaw = -degrees };
        }

        /// <summary>Every solid thing: the rim, the standing stones, the piers, braziers, banner poles, the stand, the lectern and the landmark.</summary>
        public static RingSolid[] Solids()
        {
            RingSolid[] s = new RingSolid[54 + FloorBoxes];
            int n = 0;
            float mid = (RimInner + RimOuter) * 0.5f;
            for (int q = 0; q < 4; q++)
            {
                for (int arc = 0; arc < 2; arc++)
                    for (int i = 0; i < 3; i++)
                    {
                        float a = q * 90f + (arc == 0 ? 16f : 54f) + (i + 0.5f) * (20f / 3f);
                        s[n++] = Box(mid, a, 0.67f, 0.70f, RimOuter * (20f / 3f) * Mathf.Deg2Rad + 0.05f, -0.15f);
                    }
                s[n++] = Box(StoneRadius, q * 90f + StoneOffset, 0.72f, 2.6f, 0.72f, -0.1f);
                s[n++] = Box(StoneRadius, q * 90f + 90f - StoneOffset, 0.72f, 2.6f, 0.72f, -0.1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float a = GateAngle(q) * Mathf.Deg2Rad;
                    Vector3 p = Pier(q, side) + new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (side * 0.2f);
                    p.y = 1.1f;
                    s[n++] = new RingSolid { At = p, Size = new Vector3(1.0f, 2.4f, 1.3f), Yaw = -GateAngle(q) };
                }
                s[n++] = Box(mid, BrazierAt[q], 0.9f, 1.3f, 0.9f, 0f);
                s[n++] = Box(RimOuter + 0.25f, BannerAt[q], 0.4f, 4.4f, 0.4f, 0f);
                s[n++] = Box(StandRadius, StandFrom + (q + 0.5f) * (StandTo - StandFrom) / 4f, 0.85f, 2.3f, (StandRadius + 0.4f) * ((StandTo - StandFrom) / 4f) * Mathf.Deg2Rad, 0f);
            }
            Vector3 l = Lectern;
            s[n++] = new RingSolid { At = new Vector3(l.x, 0.6f, l.z), Size = new Vector3(0.5f, 1.1f, 0.62f), Yaw = KeeperYaw };
            Vector3 m = Mark;
            s[n++] = new RingSolid { At = new Vector3(m.x, 3f, m.z), Size = new Vector3(2.0f, 6f, 2.0f), Yaw = 0f };
            // The floor: flat boxes turned against each other fill the round, with their tops at the height one sees. Feet, blows
            // and warning signs all stand on it (the ground of the court lies 7 cm lower).
            float half = 90f / FloorBoxes * Mathf.Deg2Rad, r = FloorReach;
            for (int i = 0; i < FloorBoxes; i++)
                s[n++] = new RingSolid { At = new Vector3(0f, Top - FloorThick * 0.5f, 0f), Size = new Vector3(2f * r * Mathf.Cos(half), FloorThick, 2f * r * Mathf.Sin(half)), Yaw = i * 180f / FloorBoxes };
            return s;
        }

        /// <summary>True when a point on the ground lies inside the footprint of a solid thing (grown by margin).</summary>
        public static bool Blocked(RingSolid[] solids, Vector3 local, float margin)
        {
            for (int i = 0; i < solids.Length; i++)
            {
                RingSolid b = solids[i];
                // What one walks on blocks nobody.
                if (b.At.y + b.Size.y * 0.5f <= Top + 0.01f) continue;
                float a = b.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a), dx = local.x - b.At.x, dz = local.z - b.At.z;
                // Into the box's own axes: a turn of Yaw about the upright axis carries x to (cos, 0, -sin).
                float x = dx * c - dz * q, z = dx * q + dz * c;
                if (Mathf.Abs(x) <= b.Size.x * 0.5f + margin && Mathf.Abs(z) <= b.Size.z * 0.5f + margin) return true;
            }
            return false;
        }
    }
}
