using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The line a vault rib draws from the wall to the crown; every region has its own.</summary>
    public enum UhRibShape { Round = 0, Pointed = 1, Lancet = 2, Beam = 3, Facet = 4, Root = 5, Parabola = 6 }

    /// <summary>The parts of the Underheart stone kit (files under_*.bytes).</summary>
    public enum UhStonePart { Base = 0, Shaft = 1, Cap = 2, Rib = 3, Boss = 4, Plinth = 5, Cornice = 6, Jamb = 7, Lintel = 8, Key = 9, Niche = 10, Vein = 11, Border = 12, Line = 13, Lamp = 14, Chain = 15, Conduit = 16, Count = 17 }

    /// <summary>One part at one place. The part's own x runs along the wall, y up and z out of the wall into the room.</summary>
    public struct UhStonePlace
    {
        public UhStonePart Part;
        public Vector3 Pos;
        /// <summary>Turn about the upright axis in degrees, then the tilt that lifts the part's z axis (ribs only).</summary>
        public float Yaw, Pitch;
        public Vector3 Scale;
        /// <summary>The wall it stands at (0 low z, 1 high z, 2 low x, 3 high x), or -1 for the floor and the room.</summary>
        public int Wall;
        /// <summary>Where it stands along its wall.</summary>
        public float U;
    }

    /// <summary>A doorway in a wall: from U0 to U1 along the wall, from Y0 up to Top (venue heights).</summary>
    public struct UhStoneOpening { public int Wall; public float U0, U1, Y0, Top; }

    /// <summary>A patch of floor that stays bare (a trench, a pool, a heat zone).</summary>
    public struct UhStoneRect { public float X0, Z0, X1, Z1; }

    /// <summary>How one region is built: its rib line, sizes and what stands between the ribs.</summary>
    public sealed class UhStoneStyle
    {
        public string Region = "";
        public int Index;
        /// <summary>0 = cut Gothic stone, 1 = raw basalt and root.</summary>
        public int Family;
        public UhRibShape Shape;
        public float Thick, Bay, Wide, RiseShare, Reach;
        /// <summary>Out of 100 bays: how many get a niche, how many a crystal vein.</summary>
        public int NicheShare, VeinShare;
        public bool Conduit, Line;
    }

    /// <summary>
    /// The pure plan of the Underheart's stone dressing: it walks the walls of a cell and answers with places for pillars,
    /// vault ribs, plinth and cornice, door frames, niches, crystal veins, floor bands and hanging lamps. No engine calls,
    /// so the same plan runs in tests and in the offline pictures. Nothing it places has collision; under 2.6 m every
    /// part stays within 0.30 m of its wall (0.12 m at a door), and no rib comes lower than 2.6 m over the floor.
    /// </summary>
    public static class UnderheartStonePlan
    {
        /// <summary>No rib, boss or lamp hangs lower than this over the floor.</summary>
        public const float Clear = 2.6f;
        /// <summary>Where a vehicle drives, ribs keep this headroom (or stay within 0.9 m of the ceiling).</summary>
        public const float VehicleClear = 4.2f;
        public const float JambWide = 0.36f;
        /// <summary>How much bigger than its file a hanging lamp is built.</summary>
        public const float LampSize = 1.5f;

        private static readonly UhStoneStyle[] Styles =
        {
            new UhStoneStyle { Region = "service_level", Index = 0, Family = 0, Shape = UhRibShape.Round, Thick = 0.42f, Bay = 6.0f, Wide = 0.8f, RiseShare = 0.55f, Reach = 8f, NicheShare = 30, VeinShare = 15, Conduit = true, Line = true },
            new UhStoneStyle { Region = "lantern_refuge", Index = 1, Family = 0, Shape = UhRibShape.Beam, Thick = 0.32f, Bay = 5.2f, Wide = 0.55f, RiseShare = 0.3f, Reach = 7f, NicheShare = 45, VeinShare = 0, Line = true },
            new UhStoneStyle { Region = "ember_canals", Index = 2, Family = 1, Shape = UhRibShape.Facet, Thick = 0.55f, Bay = 6.2f, Wide = 0.9f, RiseShare = 0.6f, Reach = 9f, NicheShare = 15, VeinShare = 45 },
            new UhStoneStyle { Region = "pyre_gardens", Index = 3, Family = 1, Shape = UhRibShape.Root, Thick = 0.45f, Bay = 5.6f, Wide = 0.7f, RiseShare = 0.7f, Reach = 8f, NicheShare = 20, VeinShare = 40 },
            new UhStoneStyle { Region = "crucible_workshops", Index = 4, Family = 0, Shape = UhRibShape.Pointed, Thick = 0.36f, Bay = 5.4f, Wide = 0.6f, RiseShare = 0.5f, Reach = 8f, NicheShare = 50, VeinShare = 5, Line = true },
            new UhStoneStyle { Region = "ash_reliquary", Index = 5, Family = 0, Shape = UhRibShape.Lancet, Thick = 0.34f, Bay = 5.0f, Wide = 0.55f, RiseShare = 1.1f, Reach = 7f, NicheShare = 55, VeinShare = 25, Line = true },
            new UhStoneStyle { Region = "foundry_crown", Index = 6, Family = 1, Shape = UhRibShape.Parabola, Thick = 0.85f, Bay = 6.5f, Wide = 1.1f, RiseShare = 0.8f, Reach = 10f, NicheShare = 25, VeinShare = 35 }
        };

        public static int StyleCount { get { return Styles.Length; } }
        public static UhStoneStyle Style(int index) { return Styles[Mathf.Clamp(index, 0, Styles.Length - 1)]; }

        /// <summary>The style of a region, or of a theme when the cell belongs to no region (null: leave the cell as it is).</summary>
        public static UhStoneStyle StyleOf(string region, UhTheme theme)
        {
            for (int i = 0; i < Styles.Length; i++) if (Styles[i].Region == region) return Styles[i];
            switch (theme)
            {
                case UhTheme.Service: case UhTheme.Transit: return Styles[0];
                case UhTheme.Basalt: return Styles[2];
                case UhTheme.Garden: return Styles[3];
                case UhTheme.Workshop: return Styles[4];
                case UhTheme.Archive: return Styles[5];
                case UhTheme.Foundry: return Styles[6];
                default: return null;
            }
        }

        /// <summary>The kit file of a part in a family.</summary>
        public static string PartName(UhStonePart part, int family)
        {
            switch (part)
            {
                case UhStonePart.Base: return family == 0 ? "under_g_base" : "under_b_base";
                case UhStonePart.Shaft: return family == 0 ? "under_g_shaft" : "under_b_shaft";
                case UhStonePart.Cap: return family == 0 ? "under_g_cap" : "under_b_cap";
                case UhStonePart.Rib: return family == 0 ? "under_g_rib" : "under_b_rib";
                case UhStonePart.Boss: return "under_boss";
                case UhStonePart.Plinth: return "under_plinth";
                case UhStonePart.Cornice: return "under_cornice";
                case UhStonePart.Jamb: return "under_jamb";
                case UhStonePart.Lintel: return "under_lintel";
                case UhStonePart.Key: return "under_key";
                case UhStonePart.Niche: return "under_niche";
                case UhStonePart.Vein: return "under_vein";
                case UhStonePart.Border: return "under_border";
                case UhStonePart.Line: return "under_line";
                case UhStonePart.Lamp: return "under_lamp";
                case UhStonePart.Chain: return "under_chain";
                default: return "under_conduit";
            }
        }

        /// <summary>The old block letter boards in this world's words. A text it does not know stays as it is.</summary>
        public static string Words(string text)
        {
            switch (text)
            {
                case "SERVICE LEVEL B1": return "SERVICE LEVEL  THE FIRST DEEP";
                case "LANTERN REFUGE  DOWN THE SERVICE TUNNEL": return "LANTERN REFUGE  FOLLOW THE TEAL VEIN";
                case "UNDERHEART TRANSIT": return "UNDERHEART WAYGATE";
                case "VEHICLE ACCESS  EMBER CANALS": return "RIDERS' WAY  EMBER CANALS";
                case "CONTRACT BOARD": return "CONTRACT STONE";
                case "LANTERN REFUGE  SAFE GROUND": return "LANTERN REFUGE  SANCTUARY";
                case "VEHICLE BAY": return "RIDERS' STABLE";
                case "SURFACE ACCESS": return "WAY TO THE SKY";
                default: return text ?? "";
            }
        }

        // ------------------------------------------------------------------ walls

        public static Vector3 Normal(int wall) { return wall == 0 ? new Vector3(0f, 0f, 1f) : wall == 1 ? new Vector3(0f, 0f, -1f) : wall == 2 ? new Vector3(1f, 0f, 0f) : new Vector3(-1f, 0f, 0f); }
        public static float YawOf(int wall) { return wall == 0 ? 0f : wall == 1 ? 180f : wall == 2 ? 90f : -90f; }
        public static float Lo(UhCell c, int wall) { return wall < 2 ? c.X0 : c.Z0; }
        public static float Hi(UhCell c, int wall) { return wall < 2 ? c.X1 : c.Z1; }

        /// <summary>A point u along a wall, depth out of it, at height y.</summary>
        public static Vector3 At(UhCell c, int wall, float u, float depth, float y)
        {
            switch (wall)
            {
                case 0: return new Vector3(u, y, c.Z0 + depth);
                case 1: return new Vector3(u, y, c.Z1 - depth);
                case 2: return new Vector3(c.X0 + depth, y, u);
                default: return new Vector3(c.X1 - depth, y, u);
            }
        }

        /// <summary>The doorways of a cell, each on the wall it cuts.</summary>
        public static List<UhStoneOpening> Openings(UhCell c, IList<UhPortal> portals)
        {
            List<UhStoneOpening> r = new List<UhStoneOpening>();
            for (int i = 0; portals != null && i < portals.Count; i++)
            {
                UhPortal p = portals[i];
                if (p.A != c.Index && p.B != c.Index) continue;
                int wall;
                float u;
                if (p.FaceAlongX) { wall = Mathf.Abs(p.Z - c.Z0) <= Mathf.Abs(p.Z - c.Z1) ? 0 : 1; u = p.X; if (Mathf.Min(Mathf.Abs(p.Z - c.Z0), Mathf.Abs(p.Z - c.Z1)) > 1.2f) continue; }
                else { wall = Mathf.Abs(p.X - c.X0) <= Mathf.Abs(p.X - c.X1) ? 2 : 3; u = p.Z; if (Mathf.Min(Mathf.Abs(p.X - c.X0), Mathf.Abs(p.X - c.X1)) > 1.2f) continue; }
                UhStoneOpening o = new UhStoneOpening { Wall = wall, U0 = Mathf.Max(Lo(c, wall), u - p.Width * 0.5f), U1 = Mathf.Min(Hi(c, wall), u + p.Width * 0.5f), Y0 = p.Y, Top = p.Y + p.Height };
                if (o.U1 - o.U0 >= 0.3f) r.Add(o);
            }
            return r;
        }

        private static bool Near(IList<UhStoneOpening> open, int wall, float u, float margin)
        {
            for (int i = 0; i < open.Count; i++)
                if (open[i].Wall == wall && u > open[i].U0 - margin && u < open[i].U1 + margin) return true;
            return false;
        }

        /// <summary>The stretches of a wall that no doorway reaching above a height cuts.</summary>
        private static List<Vector2> Solid(UhCell c, int wall, IList<UhStoneOpening> open, float above, float a, float b)
        {
            List<Vector2> r = new List<Vector2> { new Vector2(a, b) };
            for (int i = 0; i < open.Count; i++)
            {
                UhStoneOpening o = open[i];
                if (o.Wall != wall || o.Top <= above) continue;
                float lo = o.U0 - JambWide - 0.02f, hi = o.U1 + JambWide + 0.02f;
                for (int k = r.Count - 1; k >= 0; k--)
                {
                    Vector2 s = r[k];
                    if (hi <= s.x || lo >= s.y) continue;
                    r.RemoveAt(k);
                    if (lo - s.x > 0.3f) r.Add(new Vector2(s.x, lo));
                    if (s.y - hi > 0.3f) r.Add(new Vector2(hi, s.y));
                }
            }
            return r;
        }

        private static int Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (int)(h % 100u);
            }
        }

        private static void Put(List<UhStonePlace> r, UhStonePart part, Vector3 pos, float yaw, float pitch, Vector3 scale, int wall, float u)
        {
            r.Add(new UhStonePlace { Part = part, Pos = pos, Yaw = yaw, Pitch = pitch, Scale = scale, Wall = wall, U = u });
        }

        // ------------------------------------------------------------------ the plan

        /// <summary>The lowest height over the floor that a rib of this cell may reach.</summary>
        public static float LowLimit(UhCell c) { return c.Vehicle ? Mathf.Max(VehicleClear, c.Height - 0.9f) : Clear; }

        /// <summary>Every place of one cell. Empty for cuts and open shafts; stairs and ramps get their door frames only.</summary>
        public static List<UhStonePlace> Plan(UhCell c, IList<UhStoneOpening> open, UhStoneStyle s, IList<UhStoneRect> keep)
        {
            List<UhStonePlace> r = new List<UhStonePlace>();
            if (c == null || s == null || c.Kind == UhCellKind.Cut || c.OpenTop) return r;
            if (open == null) open = new List<UhStoneOpening>();
            for (int i = 0; i < open.Count; i++) Frame(r, c, open[i]);
            if (c.Sloped || c.Kind == UhCellKind.Stair || c.Kind == UhCellKind.Ledge || c.Width < 1.6f) return r;

            float floor = c.FloorLo, h = c.Height, low = LowLimit(c);
            float t = Mathf.Min(s.Thick, (h - low) * 0.6f);
            bool ribs = t >= 0.16f;
            bool alongX = c.SizeX >= c.SizeZ;
            float span = c.Width, reach = Mathf.Min(span * 0.5f, s.Reach);
            float crown = h - t * 0.5f - 0.02f;
            float rise = ribs ? Mathf.Max(0f, Mathf.Min(s.RiseShare * reach, crown - (low + t * 0.5f))) : 0f;
            float spring = ribs ? crown - rise : h;
            float pillarTop = ribs ? spring - t * 0.3f : h;
            float band = Mathf.Max(1.9f, pillarTop - 0.27f);
            bool meets = reach >= span * 0.5f - 0.01f;

            for (int wall = 0; wall < 4; wall++)
            {
                bool longWall = (wall < 2) == alongX;
                float lo = Lo(c, wall), hi = Hi(c, wall), length = hi - lo, yaw = YawOf(wall);
                int n = Mathf.Max(1, Mathf.CeilToInt(length / s.Bay));
                float step = length / n;
                for (int i = 0; i < n; i++)
                {
                    float u = lo + (i + 0.5f) * step;
                    bool door = Near(open, wall, u, JambWide + 0.12f + s.Wide * 0.5f);
                    if (!door && length >= 2.4f) Pillar(r, c, wall, u, pillarTop, s);
                    if (!longWall || !ribs) continue;
                    bool high = false;
                    for (int k = 0; k < open.Count; k++)
                        if (open[k].Wall == wall && u > open[k].U0 - 0.5f && u < open[k].U1 + 0.5f && open[k].Top > floor + spring - t - 0.3f) high = true;
                    if (high) continue;
                    if (door) Put(r, UhStonePart.Cap, At(c, wall, u, 0f, floor + pillarTop - 0.5f), yaw, 0f, new Vector3(s.Wide, 1f, 1f), wall, u);
                    HalfRib(r, c, wall, u, floor + spring, reach, rise, t, s, c.Index * 31 + i * 7 + wall);
                    if (meets && (wall == 0 || wall == 2) && !c.Vehicle && h - 1.7f * t >= Clear)
                        Put(r, UhStonePart.Boss, At(c, wall, u, span * 0.5f, floor + h - t * 0.3f), yaw, 0f, Vector3.one * (t * 1.5f), -1, u);
                }
                // A blind arch on the wall from pillar head to pillar head.
                float thin = Mathf.Min(t * 0.8f, 0.3f), wallRise = ribs ? Mathf.Min(h - 0.05f - thin * 0.5f - spring, step * 0.42f) : 0f;
                for (int i = 0; ribs && wallRise >= 0.15f && i + 1 < n; i++)
                {
                    float a = lo + (i + 0.5f) * step, b = a + step;
                    bool cut = false;
                    for (int k = 0; k < open.Count; k++)
                        if (open[k].Wall == wall && open[k].U1 > a - 0.3f && open[k].U0 < b + 0.3f && open[k].Top > floor + spring - thin) cut = true;
                    if (cut) continue;
                    WallArch(r, c, wall, a, b, floor + spring, wallRise, thin, s);
                }
                // The bays between the pillars: a niche, a crystal vein, or bare wall.
                int bays = n > 1 ? n - 1 : (length >= 4.5f ? 2 : 0);
                for (int i = 0; i < bays; i++)
                {
                    float u = n > 1 ? lo + (i + 1) * step : lo + length * (i == 0 ? 0.22f : 0.78f);
                    int pick = Hash(c.Index, wall, i);
                    if (pick < s.NicheShare && h >= 3f && !Near(open, wall, u, JambWide + 1.0f))
                    {
                        float k = Mathf.Clamp(h / 4.2f, 0.85f, 1.5f);
                        Put(r, UhStonePart.Niche, At(c, wall, u, 0f, floor + 0.42f), yaw, 0f, Vector3.one * k, wall, u);
                    }
                    else if (pick < s.NicheShare + s.VeinShare && !Near(open, wall, u, JambWide + 0.6f))
                    {
                        float k = Mathf.Clamp(h / 3.6f, 0.7f, 2.2f);
                        Put(r, UhStonePart.Vein, At(c, wall, u, 0f, floor), yaw, 0f, new Vector3((pick & 1) == 0 ? k : -k, k, k), wall, u);
                    }
                }
                List<Vector2> foot = Solid(c, wall, open, float.MinValue, lo, hi);
                for (int k = 0; k < foot.Count; k++) Modules(r, UhStonePart.Plinth, c, wall, foot[k].x, foot[k].y, floor, yaw);
                List<Vector2> top = Solid(c, wall, open, floor + band - 0.05f, lo, hi);
                for (int k = 0; k < top.Count; k++) Modules(r, UhStonePart.Cornice, c, wall, top[k].x, top[k].y, floor + band, yaw);
                if (s.Conduit && h >= 2.7f && wall == (alongX ? 0 : 2))
                {
                    List<Vector2> run = Solid(c, wall, open, floor + 1.9f, lo, hi);
                    for (int k = 0; k < run.Count; k++) Modules(r, UhStonePart.Conduit, c, wall, run[k].x, run[k].y, floor + 2.15f, yaw);
                }
                // The floor border runs along every wall; the side walls give way at the corners.
                if (c.Width >= 2.4f)
                {
                    float a = wall < 2 ? lo : lo + 0.62f, b = wall < 2 ? hi : hi - 0.62f;
                    int count = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2f));
                    float m = (b - a) / count;
                    for (int k = 0; k < count && b - a > 0.5f; k++)
                    {
                        float u = a + (k + 0.5f) * m;
                        Vector3 at = At(c, wall, u, 0f, floor);
                        Vector3 mid = At(c, wall, u, 0.35f, floor);
                        if (!Bare(keep, mid.x, mid.z, Mathf.Max(m * 0.5f, 0.4f))) Put(r, UhStonePart.Border, at, yaw, 0f, new Vector3(m * 0.5f, 1f, 1f), -1, u);
                    }
                }
            }
            if (s.Line && !c.Vehicle && span >= 4f)
            {
                float lo = (alongX ? c.X0 : c.Z0) + 1.5f, hi = (alongX ? c.X1 : c.Z1) - 1.5f;
                int count = Mathf.Max(1, Mathf.RoundToInt((hi - lo) / 2f));
                float m = (hi - lo) / count;
                for (int k = 0; k < count && hi - lo > 1f; k++)
                {
                    float u = lo + (k + 0.5f) * m;
                    Vector3 at = alongX ? new Vector3(u, floor, c.CenterZ) : new Vector3(c.CenterX, floor, u);
                    if (!Bare(keep, at.x, at.z, m * 0.5f + 0.2f)) Put(r, UhStonePart.Line, at, alongX ? 0f : 90f, 0f, new Vector3(m * 0.5f, 1f, 1f), -1, u);
                }
            }
            return r;
        }

        private static bool Bare(IList<UhStoneRect> keep, float x, float z, float pad)
        {
            for (int i = 0; keep != null && i < keep.Count; i++)
                if (x > keep[i].X0 - pad && x < keep[i].X1 + pad && z > keep[i].Z0 - pad && z < keep[i].Z1 + pad) return true;
            return false;
        }

        private static void Modules(List<UhStonePlace> r, UhStonePart part, UhCell c, int wall, float a, float b, float y, float yaw)
        {
            float length = b - a;
            if (length < 0.3f) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            float m = length / count;
            for (int i = 0; i < count; i++)
            {
                float u = a + (i + 0.5f) * m;
                Put(r, part, At(c, wall, u, 0f, y), yaw, 0f, new Vector3(m * 0.5f, 1f, 1f), wall, u);
            }
        }

        /// <summary>A pilaster from the floor up to a height: a foot, at most eight drums and a head.</summary>
        private static void Pillar(List<UhStonePlace> r, UhCell c, int wall, float u, float top, UhStoneStyle s)
        {
            if (top < 1.5f) return;
            float floor = c.FloorLo, yaw = YawOf(wall), shaft = top - 1.1f;
            Vector3 wide = new Vector3(s.Wide, 1f, 1f);
            Put(r, UhStonePart.Base, At(c, wall, u, 0f, floor), yaw, 0f, wide, wall, u);
            // Tall pillars get taller drums, so a 30 m pier costs no more than a 10 m one.
            int drums = Mathf.Clamp(Mathf.RoundToInt(shaft / 1.2f), 1, 8);
            float each = shaft / drums;
            for (int i = 0; i < drums; i++) Put(r, UhStonePart.Shaft, At(c, wall, u, 0f, floor + 0.6f + i * each), yaw, 0f, new Vector3(s.Wide, each, 1f), wall, u);
            Put(r, UhStonePart.Cap, At(c, wall, u, 0f, floor + top - 0.5f), yaw, 0f, wide, wall, u);
        }

        /// <summary>The line of half a rib: x out of the wall (0 to reach), y up from the springing (0 to rise), z sideways.</summary>
        public static List<Vector3> Curve(UhRibShape shape, float reach, float rise, int seed)
        {
            List<Vector3> p = new List<Vector3>();
            float arc = Mathf.Sqrt(reach * reach + rise * rise) * 1.12f;
            int n = Mathf.Clamp(Mathf.CeilToInt(arc / 0.75f), 3, 16);
            if (shape == UhRibShape.Beam)
            {
                float brace = Mathf.Min(1.2f, rise), foot = Mathf.Min(Mathf.Max(brace, 0.5f), reach * 0.5f);
                p.Add(new Vector3(0f, rise - brace, 0f));
                p.Add(new Vector3(foot, rise, 0f));
                int flat = Mathf.Max(1, Mathf.CeilToInt((reach - foot) / 1.6f));
                for (int i = 1; i <= flat; i++) p.Add(new Vector3(foot + (reach - foot) * i / flat, rise, 0f));
                return p;
            }
            if (shape == UhRibShape.Facet) n = 3;
            float phase = (seed % 17) * 0.37f;
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n, x, y, z = 0f;
                switch (shape)
                {
                    case UhRibShape.Pointed: { float m = 62f * Mathf.Deg2Rad, a = k * m; x = (1f - Mathf.Cos(a)) / (1f - Mathf.Cos(m)); y = Mathf.Sin(a) / Mathf.Sin(m); break; }
                    case UhRibShape.Lancet: { float m = 44f * Mathf.Deg2Rad, a = k * m; x = (1f - Mathf.Cos(a)) / (1f - Mathf.Cos(m)); y = Mathf.Sin(a) / Mathf.Sin(m); break; }
                    case UhRibShape.Parabola: x = k; y = 1f - (1f - k) * (1f - k); break;
                    case UhRibShape.Root: { float a = k * Mathf.PI * 0.5f; x = 1f - Mathf.Cos(a); y = Mathf.Sin(a); z = 0.2f * Mathf.Sin(k * 7f + phase) * Mathf.Sin(k * Mathf.PI); break; }
                    default: { float a = k * Mathf.PI * 0.5f; x = 1f - Mathf.Cos(a); y = Mathf.Sin(a); break; }
                }
                p.Add(new Vector3(x * reach, y * rise, z));
            }
            return p;
        }

        private static void HalfRib(List<UhStonePlace> r, UhCell c, int wall, float u, float springY, float reach, float rise, float t, UhStoneStyle s, int seed)
        {
            const float start = 0.18f;
            List<Vector3> p = Curve(s.Shape, Mathf.Max(0.3f, reach - start), rise, seed);
            float yaw = YawOf(wall);
            for (int i = 0; i + 1 < p.Count; i++)
            {
                Vector3 a = p[i], b = p[i + 1], mid = (a + b) * 0.5f;
                float length = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y));
                if (length < 0.02f) continue;
                float pitch = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                Put(r, UhStonePart.Rib, At(c, wall, u + mid.z, start + mid.x, springY + mid.y), yaw, pitch, new Vector3(t, t, length + 0.05f), -1, u);
            }
        }

        /// <summary>A flat arch laid against a wall between two pillar heads (two halves that meet in the middle).</summary>
        private static void WallArch(List<UhStonePlace> r, UhCell c, int wall, float a, float b, float springY, float rise, float thin, UhStoneStyle s)
        {
            UhRibShape shape = s.Shape == UhRibShape.Beam || s.Shape == UhRibShape.Root ? UhRibShape.Round : s.Shape;
            float half = (b - a) * 0.5f, yaw = wall < 2 ? 90f : 0f;
            List<Vector3> p = Curve(shape, half, rise, 0);
            int skip = p.Count > 7 ? 2 : 1;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i + 1 < p.Count; i += skip)
                {
                    Vector3 p0 = p[i], p1 = p[Mathf.Min(i + skip, p.Count - 1)], mid = (p0 + p1) * 0.5f;
                    float length = Mathf.Sqrt((p1.x - p0.x) * (p1.x - p0.x) + (p1.y - p0.y) * (p1.y - p0.y));
                    if (length < 0.02f) continue;
                    float pitch = Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg, u = side == 0 ? a + mid.x : b - mid.x;
                    Put(r, UhStonePart.Rib, At(c, wall, u, thin * 0.5f - 0.03f, springY + mid.y), yaw, side == 0 ? pitch : -pitch, new Vector3(thin, thin, length + 0.04f), -1, u);
                }
        }

        /// <summary>The carved frame of a doorway: a jamb on each side, a lintel across and a keystone with a crystal.</summary>
        private static void Frame(List<UhStonePlace> r, UhCell c, UhStoneOpening o)
        {
            float height = o.Top - o.Y0, lo = Lo(c, o.Wall), hi = Hi(c, o.Wall), yaw = YawOf(o.Wall);
            if (height < 1.2f) return;
            int stones = Mathf.Max(1, Mathf.RoundToInt(height));
            float each = height / stones;
            for (int side = 0; side < 2; side++)
            {
                float u = side == 0 ? o.U0 - JambWide * 0.5f : o.U1 + JambWide * 0.5f;
                if (u - JambWide * 0.5f < lo - 0.01f || u + JambWide * 0.5f > hi + 0.01f) continue;
                for (int i = 0; i < stones; i++) Put(r, UhStonePart.Jamb, At(c, o.Wall, u, 0f, o.Y0 + i * each), yaw, 0f, new Vector3(1f, each, 1f), o.Wall, u);
            }
            float room = c.MinFloor + c.Height - o.Top;
            if (room < 0.2f) return;
            float tall = Mathf.Min(0.5f, room - 0.02f), a = Mathf.Max(lo, o.U0 - JambWide), b = Mathf.Min(hi, o.U1 + JambWide);
            int count = Mathf.Max(1, Mathf.RoundToInt(b - a));
            float m = (b - a) / count;
            for (int i = 0; i < count; i++) Put(r, UhStonePart.Lintel, At(c, o.Wall, a + (i + 0.5f) * m, 0f, o.Top), yaw, 0f, new Vector3(m, tall / 0.5f, 1f), o.Wall, a + (i + 0.5f) * m);
            if (room >= 0.85f) Put(r, UhStonePart.Key, At(c, o.Wall, (o.U0 + o.U1) * 0.5f, 0f, o.Top), yaw, 0f, Vector3.one, o.Wall, (o.U0 + o.U1) * 0.5f);
        }

        /// <summary>A hanging crystal lamp where a light burns today (venue frame), with its chain up to the ceiling.</summary>
        public static List<UhStonePlace> Lamp(UhCell c, Vector3 light)
        {
            List<UhStonePlace> r = new List<UhStonePlace>();
            if (c == null || c.OpenTop || c.Sloped || c.Kind == UhCellKind.Cut || !c.ContainsXZ(light.x, light.z, -0.5f)) return r;
            float floor = c.FloorLo, top = floor + c.Height, y = light.y;
            if (y > top - 0.9f) y = top - 0.9f;
            if (y < floor + Clear + LampSize * 0.45f || (c.Vehicle && y < floor + VehicleClear + LampSize * 0.45f)) return r;
            Put(r, UhStonePart.Lamp, new Vector3(light.x, y, light.z), 0f, 0f, Vector3.one * LampSize, -1, 0f);
            float chain = top - (y + 0.42f * LampSize);
            if (chain > 0.05f) Put(r, UhStonePart.Chain, new Vector3(light.x, y + 0.42f * LampSize, light.z), 0f, 0f, new Vector3(1f, chain, 1f), -1, 0f);
            return r;
        }
    }
}
