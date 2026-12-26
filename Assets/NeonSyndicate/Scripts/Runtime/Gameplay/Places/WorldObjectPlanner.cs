using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One thing of the open world as the planner placed it.</summary>
    public struct ObjPlace
    {
        public ObjSpot Spot;
        /// <summary>Only there while he walks in the Veil.</summary>
        public bool Veil;
        /// <summary>Stands on open ground: its exact height is taken from the ground when he is near.</summary>
        public bool Wild;
    }

    /// <summary>All things of the open world of one city with the rock they bring, and a few words about how they were found.</summary>
    public sealed class WorldObjectPlan
    {
        public readonly List<ObjPlace> All = new List<ObjPlace>(560);
        public readonly List<ObjRock> Rocks = new List<ObjRock>(300);
        /// <summary>The ground they stand on, as circles: the open scatter makes room there, and later planners keep off.</summary>
        public readonly List<WildsLayout.Reserved> Feet = new List<WildsLayout.Reserved>(900);
        /// <summary>The four rite stones of the Veyari, one for each crystal. They have no number: nothing about them is saved.</summary>
        public readonly List<RiteStoneSpot> Stones = new List<RiteStoneSpot>(4);
        /// <summary>One line for each kind that found less ground than it wants.</summary>
        public readonly List<string> Notes = new List<string>();
    }

    /// <summary>What the planner is given: the world as it stands when the wilds are planned.</summary>
    public struct WorldObjectAsk
    {
        public CityLayout City;
        public WildsPlan Wilds;
        /// <summary>Forts, courts, territories and chests, as the wilds keep them.</summary>
        public IList<WildsLayout.Reserved> Reserved;
        /// <summary>Quest givers and everything else he can use, each with the room it wants. May be null.</summary>
        public IList<WildsLayout.Reserved> Named;
        public PlacePlan Places;
        /// <summary>The stair down into the Underheart, or an empty rectangle.</summary>
        public RectF Stair;
    }

    /// <summary>
    /// Places the things of the open world. Every id is a slot of its own, "number so and so of this kind in this land", with
    /// its own seeded order of tries, so the same city always gives the same things and a slot that finds no ground takes
    /// nothing from the others. Nothing that exists is moved: only small open scatter makes room (Carve). Pure and tested
    /// offline on the real map (WorldObjectTests). The parts: Lands (which land wants how many), Ground (what is taken),
    /// Sets (rooms, cages, locks, beams, single things), Towers (everything high up).
    /// </summary>
    public static partial class WorldObjectPlanner
    {
        /// <summary>The first object id of each kind, and one past the last. An id says for ever what it is: saves are read with them, so a row is never changed.</summary>
        private static readonly int[] First =
        {
            1, 25, 57, 77, 95, 111, 129, 145, 159, 173, 177, 205, 219, 233, 257, 279, 299, 313, 327, 341, 357, 373, 457, 471, 543, 640
        };

        /// <summary>The chest behind the cracked wall over the Underheart that holds the Deepcoil Scale.</summary>
        public const int Deepcoil = 639;

        /// <summary>No two things of one kind stand nearer to each other than this; none stands nearer to a chest or a quest point than that.</summary>
        public const float KindGap = 80f, NamedGap = 30f;

        /// <summary>Home, its plots and the Proving Ring stay free this far round the court.</summary>
        public const float HomeClear = 95f;

        /// <summary>The first id of a kind, and how many ids it has.</summary>
        public static int FirstOf(ObjKind k) { return First[(int)k]; }
        public static int RoomFor(ObjKind k) { return First[(int)k + 1] - First[(int)k]; }

        /// <summary>The kind an id of the open world belongs to.</summary>
        public static ObjKind KindOf(int id)
        {
            int k = 0;
            while (k + 1 < WorldObjectTable.Kinds && id >= First[k + 1]) k++;
            return (ObjKind)k;
        }

        /// <summary>One try: what would stand where, on which ground.</summary>
        private sealed class Draft
        {
            public readonly List<ObjPlace> Things = new List<ObjPlace>(8);
            public readonly List<ObjRock> Rocks = new List<ObjRock>(8);
            /// <summary>x and z of a circle, its radius in y. Rough: how much the land may rise and fall under it.</summary>
            public readonly List<Vector3> Feet = new List<Vector3>(16);
            public readonly List<float> Rough = new List<float>(16);
            /// <summary>Bed: it stands on the bed of the canal. Bad: whoever built it saw that it cannot stand here.</summary>
            public bool Bed, Bad;

            public void Clear() { Things.Clear(); Rocks.Clear(); Feet.Clear(); Rough.Clear(); Bed = Bad = false; }

            public void Thing(ObjKind k, int n, WarFamily f, Vector3 at, float yaw, int link = -1, bool wild = false, bool veil = false)
            {
                WarFamily own;
                if (WorldObjectTable.FamilyOf(k, out own)) f = own;
                Things.Add(new ObjPlace { Spot = new ObjSpot { Kind = k, Family = f, At = at, Yaw = PlacePlanner.Turn(yaw), Id = FirstOf(k) + n, Link = link }, Wild = wild, Veil = veil });
            }

            public void Rock(ObjRockKind kind, Vector3 at, float yaw, float high, int seed) { Rocks.Add(new ObjRock { Kind = kind, At = at, Yaw = PlacePlanner.Turn(yaw), High = high, Seed = seed }); }
            public void Foot(Vector3 p, float r, float rough = 0.5f) { Feet.Add(new Vector3(p.x, r, p.z)); Rough.Add(rough); }
            public void Foot(Vector3 at, float yaw, float x, float z, float r, float rough = 0.5f) { Foot(PlacePlanner.ToWorld(at, yaw, new Vector3(x, 0f, z)), r, rough); }
        }

        private sealed class Work
        {
            public WorldObjectAsk Ask;
            public Ground Ground;
            public List<AvenueStreet> Streets;
            public readonly WorldObjectPlan Plan = new WorldObjectPlan();
            public readonly Draft Draft = new Draft();
            /// <summary>Where the things of each kind stand.</summary>
            public readonly List<Vector3>[] Of = new List<Vector3>[WorldObjectTable.Kinds];
        }

        /// <summary>The whole plan. Everything but the city may be missing.</summary>
        public static WorldObjectPlan Plan(WorldObjectAsk ask)
        {
            Work w = new Work { Ask = ask };
            if (ask.City == null) return w.Plan;
            for (int i = 0; i < w.Of.Length; i++) w.Of[i] = new List<Vector3>(24);
            w.Ground = new Ground(ask);
            w.Streets = AvenueRules.Streets(ask.City);
            // The large ones choose first.
            Climbs(w);
            Deep(w);
            Rooms(w);
            Arches(w);
            Beams(w);
            Holds(w);
            Singles(w);
            Nodes(w);
            Stones(w);
            for (int i = 0; i < WorldObjectTable.Kinds; i++)
                if (w.Of[i].Count < Wants[i]) w.Plan.Notes.Add(WorldObjectTable.Name((ObjKind)i) + ": " + w.Of[i].Count + " of " + Wants[i] + " found ground");
            return w.Plan;
        }

        // ------------------------------------------------------------------ one try

        private static bool Apart(Work w, ObjKind k, Vector3 p)
        {
            List<Vector3> of = w.Of[(int)k];
            for (int i = 0; i < of.Count; i++) if (MathUtil.FlatSqrDistance(of[i], p) < KindGap * KindGap) return false;
            return true;
        }

        /// <summary>True when the ground under a draft is free and flat enough and none of its things stands too near to another of its kind.</summary>
        private static bool Fits(Work w, Draft d)
        {
            for (int i = 0; i < d.Things.Count; i++) if (!Apart(w, d.Things[i].Spot.Kind, d.Things[i].Spot.At)) return false;
            for (int i = 0; i < d.Feet.Count; i++) if (!w.Ground.Free(d.Feet[i], d.Feet[i].y, d.Bed)) return false;
            for (int i = 0; i < d.Feet.Count; i++) if (!d.Bed && !w.Ground.Flat(d.Feet[i], d.Feet[i].y, d.Rough[i])) return false;
            return true;
        }

        private static void Take(Work w, Draft d)
        {
            for (int i = 0; i < d.Things.Count; i++)
            {
                w.Plan.All.Add(d.Things[i]);
                w.Of[(int)d.Things[i].Spot.Kind].Add(d.Things[i].Spot.At);
            }
            w.Plan.Rocks.AddRange(d.Rocks);
            for (int i = 0; i < d.Feet.Count; i++)
            {
                Vector3 p = new Vector3(d.Feet[i].x, 0f, d.Feet[i].z);
                w.Ground.Keep(p, d.Feet[i].y + 3f);
                w.Plan.Feet.Add(new WildsLayout.Reserved(p, d.Feet[i].y));
            }
        }

        // ------------------------------------------------------------------ the scatter makes room

        /// <summary>
        /// The plan of the wilds for their builder with the small open scatter under the things taken away. The given plan is
        /// not touched and every piece keeps its number, so nothing of the planners that read it later moves.
        /// </summary>
        public static WildsPlan Carve(WildsPlan plan, WorldObjectPlan things, out int carved)
        {
            carved = 0;
            if (plan == null || things == null || things.Feet.Count + things.Stones.Count == 0) return plan;
            List<WildsLayout.Reserved> feet = new List<WildsLayout.Reserved>(things.Feet);
            for (int i = 0; i < things.Stones.Count; i++) feet.Add(new WildsLayout.Reserved(things.Stones[i].At, StoneFoot));
            const float cell = 32f;
            const int side = 100;
            List<int>[] near = new List<int>[side * side];
            for (int i = 0; i < feet.Count; i++)
            {
                WildsLayout.Reserved f = feet[i];
                int x0 = Side(f.Point.x - f.Radius - 4f, cell, side), x1 = Side(f.Point.x + f.Radius + 4f, cell, side), z0 = Side(f.Point.z - f.Radius - 4f, cell, side), z1 = Side(f.Point.z + f.Radius + 4f, cell, side);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++) (near[x + z * side] ?? (near[x + z * side] = new List<int>(6))).Add(i);
            }
            WildsPlan made = new WildsPlan();
            made.Sites.AddRange(plan.Sites);
            made.Swells.AddRange(plan.Swells);
            made.Pieces.AddRange(plan.Pieces);
            for (int i = 0; i < made.Pieces.Count; i++)
            {
                WildPiece p = made.Pieces[i];
                if (p.Site >= 0 || p.Kind == PlacePlanner.Nothing || p.Kind == WildPieceKind.Swell || p.Kind == WildPieceKind.GroundPatch || Big(p)) continue;
                List<int> list = near[Side(p.Position.x, cell, side) + Side(p.Position.z, cell, side) * side];
                if (list == null) continue;
                float half = Mathf.Max(p.Size.x, p.Size.z) * 0.5f + 0.4f;
                for (int k = 0; k < list.Count; k++)
                {
                    WildsLayout.Reserved f = feet[list[k]];
                    if (MathUtil.FlatDistance(f.Point, p.Position) >= f.Radius + half) continue;
                    p.Kind = PlacePlanner.Nothing;
                    p.Solid = false;
                    made.Pieces[i] = p;
                    carved++;
                    break;
                }
            }
            return made;
        }

        /// <summary>A landform: things look for ground beside it. Everything smaller makes room for them.</summary>
        private static bool Big(WildPiece p) { return Mathf.Max(p.Size.x, p.Size.z) > 4f || p.Size.y > 7f; }

        private static int Side(float v, float cell, int side) { return Mathf.Clamp(Mathf.FloorToInt((v + CityLayout.MapHalf) / cell), 0, side - 1); }

        // ------------------------------------------------------------------ in words

        /// <summary>How many of each kind stand in each land, one line for each kind.</summary>
        public static string Describe(WorldObjectPlan plan)
        {
            int[,] n = new int[WorldObjectTable.Kinds, Lands.Length];
            for (int i = 0; i < plan.All.Count; i++) n[(int)plan.All[i].Spot.Kind, LandOf(plan.All[i].Spot.At)]++;
            StringBuilder o = new StringBuilder();
            o.Append(plan.All.Count).Append(" things, ").Append(plan.Rocks.Count).Append(" rocks, ").Append(plan.Feet.Count).AppendLine(" circles of ground");
            for (int k = 0; k < WorldObjectTable.Kinds; k++)
            {
                int all = 0;
                for (int l = 0; l < Lands.Length; l++) all += n[k, l];
                o.Append(WorldObjectTable.Name((ObjKind)k)).Append(' ').Append(all).Append(':');
                for (int l = 0; l < Lands.Length; l++) if (n[k, l] > 0) o.Append(' ').Append(Lands[l]).Append(' ').Append(n[k, l]);
                o.AppendLine();
            }
            for (int i = 0; i < plan.Notes.Count; i++) o.AppendLine(plan.Notes[i]);
            return o.ToString();
        }
    }
}
