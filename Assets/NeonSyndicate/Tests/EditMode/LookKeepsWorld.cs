using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The default world (seed 61724, revision 10, Gothic Civic H5) as the keep search sees it, without Unity: the real city
    /// layout, the real wilds plan and the real candidate order, with the forts, courts and gang territories where the
    /// owner's own play sessions logged them. Only the two physics checks (flat ground, nothing solid) are missing; the
    /// first three keeps prove the rest, because this search finds the exact plots the game logged for them.
    /// </summary>
    internal static class LookKeepsWorld
    {
        public const int Seed = 61724;
        /// <summary>Where the game placed the first three keeps (logged in play on 23 December 2026).</summary>
        public static readonly Vector3[] Logged = { new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f) };
        public static readonly Vector3 Hearthspire = new Vector3(1120f, 0f, -740f), Galehook = new Vector3(-1148f, 0f, -774f), Sunscar = new Vector3(1190f, 0f, 450f);
        public static readonly Vector3[] Courts =
        {
            new Vector3(1175.2f, 0f, -684.8f), new Vector3(1206.3f, 0f, -826.3f), new Vector3(1120f, 0f, -818f), new Vector3(-1148f, 0f, -618f), new Vector3(1190f, 0f, 606f)
        };
        public static readonly Vector3[] Territories =
        {
            new Vector3(1456f, 0f, 584f), new Vector3(1160f, 0f, 1280f), new Vector3(1240f, 0f, 980f), new Vector3(-1380f, 0f, 420f), new Vector3(-1400f, 0f, -100f),
            new Vector3(520f, 0f, -1400f), new Vector3(-180f, 0f, -1400f), new Vector3(180f, 0f, -1260f), new Vector3(460f, 0f, -1210f), new Vector3(1360f, 0f, 1200f),
            new Vector3(-1400f, 0f, 180f), new Vector3(-1180f, 0f, -450f), new Vector3(-1240f, 0f, -150f)
        };

        /// <summary>The shipped keep catalog; when the tests run on a staged copy of the project's edits, that copy.</summary>
        public static string CatalogFile
        {
            get
            {
                const string shipped = "Assets/NeonSyndicate/Resources/CrystalWar/keeps_catalog.json";
                string home = Path.GetDirectoryName(typeof(LookKeepsWorld).Assembly.Location) ?? "";
                string staged = Path.Combine(home, "patched", shipped);
                return File.Exists(staged) ? staged : shipped;
            }
        }

        private static CityLayout _city;
        private static WildsPlan _wilds;
        private static List<LootChestSite> _chests;

        public static CityLayout City
        {
            get
            {
                if (_city != null) return _city;
                CityLayout world = new CityLayout(Seed);
                world.Generate();
                world.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(world, InhabitedCityBindings04CTests.ReadCatalog()));
                _city = world;
                return _city;
            }
        }

        public static List<LootChestSite> Chests { get { return _chests ?? (_chests = LootWorldLayout.Chests(City, Seed)); } }

        public static WildsPlan Wilds
        {
            get
            {
                if (_wilds != null) return _wilds;
                List<WildsLayout.Reserved> kept = new List<WildsLayout.Reserved>();
                foreach (Vector3 p in new[] { Hearthspire, Galehook, Sunscar }) kept.Add(new WildsLayout.Reserved(p, 120f));
                foreach (Vector3 p in Courts) kept.Add(new WildsLayout.Reserved(p, 90f));
                foreach (Vector3 p in Territories) kept.Add(new WildsLayout.Reserved(p, 85f));
                foreach (LootChestSite s in Chests) kept.Add(new WildsLayout.Reserved(s.Pos, 7f));
                _wilds = WildsLayout.Plan(City, kept);
                return _wilds;
            }
        }

        /// <summary>The same known obstacles as KeepPlacement.Obstacles.</summary>
        public static List<KeepDisc> Discs(IList<Vector3> keeps)
        {
            float far = KeepPlacement.KeepSpacing - KeepPlacementRules.KeepHalf;
            List<KeepDisc> all = new List<KeepDisc>();
            foreach (Vector3 p in new[] { Hearthspire, Galehook, Sunscar }) all.Add(new KeepDisc(p, far, "fort"));
            foreach (Vector3 p in Territories) all.Add(new KeepDisc(p, 85f, "territory"));
            foreach (Vector3 k in keeps) all.Add(new KeepDisc(k, far, "keep"));
            foreach (WildSite s in Wilds.Sites) all.Add(new KeepDisc(s.Center, s.Radius + 12f, s.Name));
            foreach (WildPiece w in Wilds.Pieces)
            {
                if (w.Kind == WildPieceKind.Swell) all.Add(new KeepDisc(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.5f + 4f, "swell"));
                else if (w.Site < 0 && w.Kind != WildPieceKind.GroundPatch && !LiveWildRulesL1.Clearable(w)) all.Add(new KeepDisc(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.6f + 2f, "wild " + w.Kind));
            }
            return all;
        }

        /// <summary>Where every keep of the catalog goes, placed one after another as the game does it.</summary>
        public static List<Vector3> Places(KeepCatalog catalog)
        {
            List<Vector3> keeps = new List<Vector3>();
            foreach (KeepDefinition k in catalog.keeps)
            {
                List<Vector3> free = FreePlots(k, keeps, 1);
                if (free.Count == 0) throw new System.InvalidOperationException("no free plot for " + k.title);
                keeps.Add(free[0]);
            }
            return keeps;
        }

        /// <summary>Every plot of the search that is free, in the order the game tries them. The first is where the keep goes.</summary>
        public static List<Vector3> FreePlots(KeepDefinition def, IList<Vector3> keeps, int most)
        {
            List<Vector3> free = new List<Vector3>();
            List<KeepDisc> discs = Discs(keeps);
            List<Vector3> spaced = new List<Vector3>(keeps) { Hearthspire, Galehook, Sunscar };
            foreach (Vector3 p in KeepPlacementRules.Candidates(def.anchors, KeepPlacement.TurfCentre(def)))
            {
                if (!StrongholdPlacement.RegionAllowed(p) || KeepPlacementRules.Blocked(p, discs, KeepPlacementRules.KeepHalf) >= 0) continue;
                if (LayoutRefusal(p, spaced) != null) continue;
                free.Add(p);
                if (free.Count >= most) break;
            }
            return free;
        }

        /// <summary>The checks of StrongholdPlacement.Probe that need no physics: null when the plot is free, else what is in the way.</summary>
        public static string LayoutRefusal(Vector3 p, IList<Vector3> spaced)
        {
            const float half = StrongholdPlacement.PlotHalf;
            CityLayout L = City;
            foreach (Vector3 r in spaced) if (Near(p, r, 220f)) return "a fort or keep";
            foreach (Lot lot in L.DesertLots)
                if (lot != null && lot.Area.Valid && p.x > lot.Area.X0 - half - 8f && p.x < lot.Area.X1 + half + 8f && p.z > lot.Area.Z0 - half - 8f && p.z < lot.Area.Z1 + half + 8f) return "a desert lot";
            foreach (SpecialSite s in L.Sites) if (s != null && Near(p, s.Position, s.Radius + 42f)) return "a quest site";
            foreach (Poi poi in L.Pois) if (poi != null && Near(p, poi.Position, 52f)) return "a named place";
            foreach (RoadEdge e in L.Edges)
            {
                float clear = half * 1.415f + e.Width * 0.5f + 5f;
                if (StrongholdPlacement.SegmentDistanceSq(p, L.Nodes[e.A].Pos, L.Nodes[e.B].Pos) < clear * clear) return "a road";
            }
            foreach (WalkNode n in L.WalkNodes) if (n != null && Near(p, n.Pos, 35f)) return "a walkway";
            if (Any(L.PickupSpots, p, 32f) || Any(L.ParkingSpots, p, 38f) || Any(L.CrystalShardSpots, p, 32f) || Any(L.SpellStoneSpots, p, 32f) || Any(L.CreatureSpots, p, 42f) || Any(L.DataChipSpots, p, 32f)) return "a pickup or spawn spot";
            foreach (StuntJumpDef jump in L.StuntJumps) if (Near(p, jump.Position, 60f)) return "a stunt jump";
            foreach (LootChestSite c in Chests) if (Near(p, c.Pos, 37.5f)) return "a chest";
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) if (L.IsInsideBuilding(p + new Vector3(x * 12f, 0f, z * 12f), 2f)) return "a building";
            return null;
        }

        private static bool Any(IList<Vector3> points, Vector3 p, float r)
        {
            foreach (Vector3 q in points) if (Near(p, q, r)) return true;
            return false;
        }

        public static bool Near(Vector3 a, Vector3 b, float r)
        {
            return MathUtil.FlatSqrDistance(a, b) < r * r;
        }
    }
}
