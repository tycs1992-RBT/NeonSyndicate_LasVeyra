using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One floating stone of the way up: the middle of its top, how it is turned, how far its body goes down.</summary>
    public struct ChoirStone
    {
        public Vector3 Top;
        public float Yaw, Deep;
    }

    /// <summary>One piece of the glass ribbon down to the quay: the middle of its top, its turn, its tilt, its length.</summary>
    public struct ChoirPiece
    {
        public Vector3 At;
        public float Yaw, Tilt, Length;
    }

    /// <summary>
    /// The pure rules of the Hanging Choir (plain maths, no engine calls): the stones of the way up and the ribbon down for
    /// any height the rock hangs at, the wheel of six bells, and the check that the walking way stands on solid boxes.
    /// The numbers come from PlaceChoir.Data.cs; tools/look/blender/place_choir.py mirrors Stones and Ribbon.
    /// </summary>
    public static partial class PlaceChoirPlan
    {
        /// <summary>Lowest and highest rock the stair and the ribbon are made for.</summary>
        public const float LeastRise = 30f, MostRise = 130f;
        /// <summary>The widest gap between two stones he is asked to leap, edge to face.</summary>
        public const float MostGap = 7f;
        public const int Bells = 6, AllRung = 63;

        /// <summary>A point on a circle round the middle of the rock; degrees turn from +x towards +z.</summary>
        public static Vector3 Polar(float radius, float degrees, float y)
        {
            float t = degrees * Mathf.Deg2Rad;
            return new Vector3(radius * Mathf.Cos(t), y, CentreZ + radius * Mathf.Sin(t));
        }

        public static float ClampRise(float rise) { return Mathf.Clamp(rise, LeastRise, MostRise); }

        // ------------------------------------------------------------------ the way up

        public static int StoneCount(float rise)
        {
            return Mathf.Max(4, Mathf.CeilToInt((ClampRise(rise) + StoneTop - 6.5f) / StoneStep) + 1);
        }

        /// <summary>
        /// The stones from the highest (22 m before the porch) down to the one that stands on the quay. Each hangs one step
        /// higher than the one below and turns its climbing face, the one with the rungs, towards it.
        /// </summary>
        public static ChoirStone[] Stones(float rise)
        {
            rise = ClampRise(rise);
            int n = StoneCount(rise);
            float step = 270f / (n - 1), best = float.MaxValue;
            for (int m = 0; m < 6; m++)
            {
                float d = (270f + 360f * m) / (n - 1);
                if (Mathf.Abs(d - 37f) < best) { best = Mathf.Abs(d - 37f); step = d; }
            }
            ChoirStone[] stones = new ChoirStone[n];
            // A low rock has few stones and wide turns: the ring narrows until no leap is wider than 5.6 m. Both ends stay.
            for (float radius = StoneRadius; ; radius -= 0.5f)
            {
                float widest = 0f;
                for (int k = 0; k < n; k++)
                {
                    int j = n - 1 - k;
                    float t = j / (n - 1f), a = (180f + j * step) * Mathf.Deg2Rad;
                    float cx = (radius + StoneShift - StoneRadius) * (1f - t), cz = StoneCentreZ + (StoneRadius - radius) * t;
                    float top = StoneTop - StoneStep * k;
                    stones[k].Top = new Vector3(cx + radius * Mathf.Cos(a), top, cz + radius * Mathf.Sin(a));
                    stones[k].Deep = k == n - 1 ? Mathf.Max(1f, top + rise) : StoneDeep;
                    if (k > 0) widest = Mathf.Max(widest, Gap(stones[k], stones[k - 1]));
                }
                if (widest <= 5.6f || radius <= 6f) break;
            }
            for (int k = 0; k < n; k++)
            {
                Vector3 below = k + 1 < n ? stones[k + 1].Top : stones[k].Top + new Vector3(-1f, 0f, 0f);
                stones[k].Yaw = Mathf.Atan2(stones[k].Top.x - below.x, stones[k].Top.z - below.z) * Mathf.Rad2Deg;
            }
            return stones;
        }

        /// <summary>How far it is from the edge of one stone to the climbing face of the next.</summary>
        public static float Gap(ChoirStone from, ChoirStone to)
        {
            float x = from.Top.x - to.Top.x, z = from.Top.z - to.Top.z;
            return Mathf.Sqrt(x * x + z * z) - StoneSize;
        }

        /// <summary>How high he is, against where he left the ground, after a leap has carried him this far.</summary>
        public static float LeapHeight(float distance, float speed, float up, float gravity)
        {
            float t = distance / Mathf.Max(0.1f, speed);
            return up * t - 0.5f * gravity * t * t;
        }

        /// <summary>How far a leap carries before he has dropped this deep.</summary>
        public static float LeapReach(float drop, float speed, float up, float gravity)
        {
            float t = (up + Mathf.Sqrt(up * up + 2f * gravity * Mathf.Max(0f, drop))) / gravity;
            return speed * t;
        }

        /// <summary>The last gap: from the edge of the highest stone to the lip of the porch, and how far he must come down.</summary>
        public static void LastGap(out float distance, out float drop)
        {
            distance = Lip - (StoneCentreZ + StoneRadius + StoneSize * 0.5f);
            drop = StoneTop;
        }

        // ------------------------------------------------------------------ the way down

        /// <summary>The ribbon from the balcony one whole turn round and out to the far quay, falling evenly all the way.</summary>
        public static ChoirPiece[] Ribbon(float rise)
        {
            rise = ClampRise(rise);
            const int round = 24, straight = 5;
            float turn = 2f * Mathf.PI * RibbonRadius, total = turn + RibbonOut, drop = rise + HallFloor;
            ChoirPiece[] pieces = new ChoirPiece[round + straight];
            for (int i = 0; i < pieces.Length; i++)
            {
                float s0 = i < round ? turn * i / round : turn + RibbonOut * (i - round) / straight;
                float s1 = i < round ? turn * (i + 1) / round : turn + RibbonOut * (i - round + 1) / straight;
                Vector3 a = RibbonAt(s0, drop, total), b = RibbonAt(s1, drop, total);
                float run = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
                pieces[i].At = (a + b) * 0.5f;
                pieces[i].Yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                pieces[i].Tilt = Mathf.Atan2(a.y - b.y, run) * Mathf.Rad2Deg;
                pieces[i].Length = Mathf.Sqrt(run * run + (a.y - b.y) * (a.y - b.y));
            }
            return pieces;
        }

        private static Vector3 RibbonAt(float s, float drop, float total)
        {
            float turn = 2f * Mathf.PI * RibbonRadius, y = HallFloor - drop * s / total;
            if (s > turn) return new Vector3(s - turn, y, RibbonStartZ);
            float t = s / RibbonRadius;
            return new Vector3(RibbonRadius * Mathf.Sin(t), y, RibbonCentreZ - RibbonRadius * Mathf.Cos(t));
        }

        /// <summary>Where the ribbon sets him down on the quay.</summary>
        public static Vector3 ShortCutEnd(float rise) { return new Vector3(RibbonOut + 1f, -ClampRise(rise) + 0.1f, RibbonStartZ); }

        // ------------------------------------------------------------------ the wheel of six bells

        /// <summary>The family that rings a bell: the one that beats the family the bell shows.</summary>
        public static WarFamily Asked(int bell)
        {
            WarFamily shows = BellShows[Mathf.Clamp(bell, 0, Bells - 1)];
            for (int f = 0; f < 4; f++)
                if (GauntletRules.Beats((WarFamily)f) == shows) return (WarFamily)f;
            return shows;
        }

        /// <summary>The bells after a strike. The right family rings a bell for good, any other does nothing, so no order can lock it.</summary>
        public static int Strike(int rung, int bell, WarFamily with)
        {
            if (bell < 0 || bell >= Bells) return rung & AllRung;
            return with == Asked(bell) ? (rung | (1 << bell)) & AllRung : rung & AllRung;
        }

        public static bool Solved(int rung) { return (rung & AllRung) == AllRung; }

        public static int Count(int rung)
        {
            int n = 0;
            for (int i = 0; i < Bells; i++) if ((rung & (1 << i)) != 0) n++;
            return n;
        }

        /// <summary>Where the chime of a bell stands on the walk.</summary>
        public static Vector3 Chime(int bell) { return Polar(ChimeRadius, BellAngle[bell], 1.2f); }

        /// <summary>The bell whose chime a strike at this point reaches, or -1.</summary>
        public static int ChimeNear(Vector3 at, float reach)
        {
            int best = -1;
            float least = Mathf.Max(1.6f, reach) + 0.6f;
            for (int i = 0; i < Bells; i++)
            {
                Vector3 c = Chime(i);
                float x = at.x - c.x, z = at.z - c.z, d = Mathf.Sqrt(x * x + z * z);
                if (d < least && Mathf.Abs(at.y - c.y) < 3.5f) { least = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ solid ground

        /// <summary>Every solid box for a rock that hangs this high: the rock itself, the stones, the ribbon with its two lips.</summary>
        public static float[] Solids(float rise)
        {
            List<float> all = new List<float>(SolidData);
            ChoirStone[] stones = Stones(rise);
            for (int i = 0; i < stones.Length; i++)
                Add(all, stones[i].Top - new Vector3(0f, stones[i].Deep * 0.5f, 0f), new Vector3(StoneSize, stones[i].Deep, StoneSize), stones[i].Yaw, 0f);
            ChoirPiece[] pieces = Ribbon(rise);
            for (int i = 0; i < pieces.Length; i++)
            {
                Vector3 up, right;
                Axes(pieces[i].Yaw, pieces[i].Tilt, out right, out up);
                Add(all, pieces[i].At - up * 0.25f, new Vector3(RibbonWide, 0.5f, pieces[i].Length + 0.5f), pieces[i].Yaw, pieces[i].Tilt);
                for (int side = -1; side <= 1; side += 2)
                    Add(all, pieces[i].At + up * 0.2f + right * (side * (RibbonWide * 0.5f + 0.06f)), new Vector3(0.16f, 0.9f, pieces[i].Length + 0.5f), pieces[i].Yaw, pieces[i].Tilt);
            }
            return all.ToArray();
        }

        private static void Add(List<float> to, Vector3 middle, Vector3 size, float yaw, float tilt)
        {
            to.Add(middle.x); to.Add(middle.y); to.Add(middle.z);
            to.Add(size.x); to.Add(size.y); to.Add(size.z);
            to.Add(yaw); to.Add(tilt);
        }

        /// <summary>The sideways and the upward axis of a box that is tilted about its own x and then turned about the upright.</summary>
        public static void Axes(float yaw, float tilt, out Vector3 right, out Vector3 up)
        {
            float cy = Mathf.Cos(yaw * Mathf.Deg2Rad), sy = Mathf.Sin(yaw * Mathf.Deg2Rad), ct = Mathf.Cos(tilt * Mathf.Deg2Rad), st = Mathf.Sin(tilt * Mathf.Deg2Rad);
            right = new Vector3(cy, 0f, -sy);
            up = new Vector3(st * sy, ct, st * cy);
        }

        /// <summary>
        /// The height of the highest box top straight below a point (the point itself when it sits inside a box, a very low
        /// number over nothing). Boxes are turned and tilted, so the fall line is carried into each box's own space.
        /// </summary>
        public static float Ground(float[] solids, Vector3 from)
        {
            float best = -100000f;
            for (int i = 0; i + SolidStride <= solids.Length; i += SolidStride)
            {
                float yaw = solids[i + 6] * Mathf.Deg2Rad, tilt = solids[i + 7] * Mathf.Deg2Rad;
                float cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw), ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt);
                float wx = from.x - solids[i], wy = from.y - solids[i + 1], wz = from.z - solids[i + 2];
                float x = wx * cy - wz * sy, z1 = wx * sy + wz * cy;
                float y = wy * ct + z1 * st, z = -wy * st + z1 * ct;
                float hx = solids[i + 3] * 0.5f, hy = solids[i + 4] * 0.5f, hz = solids[i + 5] * 0.5f;
                if (Mathf.Abs(x) > hx) continue;
                // The fall line in the box's own space is (0, -ct, st): where does it enter the slab of y and of z?
                float dy = -ct, dz = st, near = 0f, far = 100000f;
                if (!Slab(y, dy, hy, ref near, ref far) || !Slab(z, dz, hz, ref near, ref far)) continue;
                float hit = from.y - near;
                if (hit > best) best = hit;
            }
            return best;
        }

        private static bool Slab(float at, float dir, float half, ref float near, ref float far)
        {
            if (Mathf.Abs(dir) < 1e-5f) return Mathf.Abs(at) <= half;
            float a = (-half - at) / dir, b = (half - at) / dir;
            if (a > b) { float t = a; a = b; b = t; }
            if (a > near) near = a;
            if (b < far) far = b;
            return near <= far && far >= 0f;
        }

        /// <summary>
        /// The walking way from the lip of the porch to the foot of the ribbon on the quay: over the porch, once round the
        /// bell walk, through the court, down the round stair, through hall and shrine, out on the balcony, down the ribbon.
        /// </summary>
        public static List<Vector3> Route(float rise)
        {
            List<Vector3> way = new List<Vector3>();
            for (int i = 0; i + 2 < RouteTop.Length; i += 3) way.Add(new Vector3(RouteTop[i], RouteTop[i + 1], RouteTop[i + 2]));
            for (int i = 0; i < StairSteps; i++) way.Add(Polar(StairRadius, StairFrom - 2f * (i + 0.5f), -StairRise * (i + 1)));
            for (int i = 0; i + 2 < RouteBelow.Length; i += 3) way.Add(new Vector3(RouteBelow[i], RouteBelow[i + 1], RouteBelow[i + 2]));
            ChoirPiece[] pieces = Ribbon(rise);
            for (int i = 0; i < pieces.Length; i++)
            {
                float t = pieces[i].Tilt * Mathf.Deg2Rad, a = pieces[i].Yaw * Mathf.Deg2Rad, half = pieces[i].Length * 0.5f;
                Vector3 along = new Vector3(Mathf.Sin(a) * Mathf.Cos(t), -Mathf.Sin(t), Mathf.Cos(a) * Mathf.Cos(t));
                if (i == 0) way.Add(pieces[i].At - along * half);
                way.Add(pieces[i].At + along * half);
            }
            return way;
        }

        /// <summary>
        /// Walks a way in small steps and looks for ground under every one. Gives back the worst hole (how far the ground
        /// lies below the way) and the highest step up or down between two samples.
        /// </summary>
        public static void Walk(float[] solids, List<Vector3> way, float stride, out float worstHole, out float worstStep, out Vector3 where)
        {
            worstHole = 0f; worstStep = 0f; where = Vector3.zero;
            float last = float.NaN;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                float length = (way[i + 1] - way[i]).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(length / stride));
                for (int k = 0; k <= n; k++)
                {
                    Vector3 p = Vector3.Lerp(way[i], way[i + 1], k / (float)n);
                    float ground = Ground(solids, p + new Vector3(0f, 0.45f, 0f));
                    float hole = Mathf.Abs(p.y - ground);
                    if (hole > worstHole) { worstHole = hole; where = p; }
                    if (!float.IsNaN(last) && Mathf.Abs(ground - last) > worstStep) { worstStep = Mathf.Abs(ground - last); if (worstStep > worstHole) where = p; }
                    last = ground;
                }
            }
        }
    }
}
