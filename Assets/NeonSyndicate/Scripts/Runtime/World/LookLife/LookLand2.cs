using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The open land between the places: groups of one big fantasy part, middle parts, stones, dry grass and their own
    /// ground over the Redspire Badlands, the Dune Sea and the Saltbrush Steppe (LookLand2Rules). Everything is drawn by
    /// LookField, so there is no script per frame, no light and no material of its own.
    /// </summary>
    public static class LookLand2
    {
        private static readonly List<Land2Group> Groups = new List<Land2Group>();
        private static readonly List<Vector3> Spots = new List<Vector3>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static Transform _root;

        /// <summary>Groups that stand, copies drawn and boxes made at the last build.</summary>
        public static int Count { get { return Groups.Count; } }
        public static int Copies { get; private set; }
        public static int Boxes { get; private set; }

        /// <summary>Called by GameExtras.ResetStatics (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            Groups.Clear();
            Spots.Clear();
            Missing.Clear();
            _root = null;
            Copies = 0;
            Boxes = 0;
        }

        /// <summary>Places every group once, during the boot (LookSolid then gives the loose rocks their collision).</summary>
        public static void Build(CityLayout layout)
        {
            if (_root != null || layout == null) return;
            if (!LookKit.On) { Log.Info("Open land: the look is off, nothing placed"); return; }
            int have = 0;
            foreach (string part in LookLand2Rules.Big) if (LookKit.Get(part) != null) have++;
            if (have == 0) { Log.Warn("Open land: no land2 part file found, the land stays as it is"); return; }

            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            List<WildsLayout.Reserved> places = new List<WildsLayout.Reserved>(), arenas = new List<WildsLayout.Reserved>();
            Reserve(layout, wilds, places, arenas);
            WildsLayout.Grid grid = WildsLayout.Obstacles(layout, null);
            List<Land2Group> plan = LookLand2Rules.Plan(grid.Blocked, places, arenas, Game.Seed);

            _root = new GameObject("Open land").transform;
            List<Land2Piece> pieces = new List<Land2Piece>(32);
            int skipped = 0;
            foreach (Land2Group g in plan)
            {
                Vector3 mid = new Vector3(g.X, 0f, g.Z);
                mid.y = LookRoadPlan.GroundAt(layout, wilds, mid);
                // A butte, a house or anything else another system stood here after the plans: leave the spot alone.
                RaycastHit hit;
                if (Physics.Raycast(mid + Vector3.up * 80f, Vector3.down, out hit, 79f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > mid.y + 1.2f) { skipped++; continue; }
                try
                {
                    pieces.Clear();
                    LookLand2Rules.Pieces(g, pieces);
                    foreach (Land2Piece p in pieces) Place(layout, wilds, g, mid, p);
                    Groups.Add(g);
                    Spots.Add(mid);
                }
                catch (Exception e) { Log.Exception("Open land: group " + g.Index, e); }
            }
            Log.Info("Open land: " + Groups.Count + " groups (" + skipped + " spots were taken), " + Copies + " copies, " + Boxes + " boxes");
        }

        /// <summary>The lists a group keeps 40 m from (places) and stays out of (arenas).</summary>
        private static void Reserve(CityLayout layout, WildsPlan wilds, List<WildsLayout.Reserved> places, List<WildsLayout.Reserved> arenas)
        {
            foreach (SpecialSite s in layout.Sites) places.Add(new WildsLayout.Reserved(s.Position, s.Radius));
            if (wilds != null) foreach (WildSite s in wilds.Sites) places.Add(new WildsLayout.Reserved(s.Center, s.Radius));
            try
            {
                LookLandmarks.Reserve(places);
                WorldObjects.Reserve(places);
                Vector3 p;
                if (Game.Strongholds != null)
                    foreach (string id in new[] { "hearthspire", "galehook", "sunscar" })
                        if (Game.Strongholds.TryGetVisualAnchor(id, out p)) places.Add(new WildsLayout.Reserved(p, 110f));
                if (Game.Territories != null) foreach (Vector3 at in Game.Territories.PlacedOrigins()) places.Add(new WildsLayout.Reserved(at, 75f));
                foreach (LootChestSite s in LootWorldLayout.Chests(layout, Game.Seed)) places.Add(new WildsLayout.Reserved(s.Pos, -LookLand2Rules.PlaceClear + LookLand2Rules.Room + 3f));
                foreach (Interactable it in Interactable.All) if (it != null) places.Add(new WildsLayout.Reserved(it.transform.position, 0f));
                if (Game.Creatures != null) foreach (BossArena a in Game.Creatures.Arenas) if (a != null) arenas.Add(new WildsLayout.Reserved(a.Center, a.Radius));
            }
            catch (Exception e) { Log.Exception("Open land: reading the places", e); }
        }

        private static void Place(CityLayout layout, WildsPlan wilds, Land2Group g, Vector3 mid, Land2Piece p)
        {
            if (Missing.Contains(p.Part)) return;
            Vector3 at = new Vector3(mid.x + p.X, 0f, mid.z + p.Z);
            // Wide parts sit at the height of the middle of the group, small ones follow the ground under them.
            at.y = (p.Role == 0 ? mid.y : LookRoadPlan.GroundAt(layout, wilds, at)) - p.Sink;
            Quaternion turn = Quaternion.Euler(0f, p.Yaw, 0f);
            Matrix4x4 m = Matrix4x4.TRS(at, turn, new Vector3(p.Sx, p.Sy, p.Sz));
            if (!LookField.Add(p.Part, p.Style, m))
            {
                if (Missing.Add(p.Part)) Log.Warn("Open land: part " + p.Part + " is missing, groups stand without it");
                return;
            }
            Copies++;
            if (p.Role != 0) return;
            foreach (Land2Box b in LookLand2Rules.Solids(g.Big))
            {
                GameObject box = new GameObject("Land2 box");
                box.layer = Layers.World;
                box.transform.SetParent(_root, false);
                box.transform.SetPositionAndRotation(at + turn * (new Vector3(b.X, b.Y, b.Z) * p.Sx), turn);
                BoxCollider c = box.AddComponent<BoxCollider>();
                c.size = new Vector3(b.Sx, b.Sy, b.Sz) * p.Sx;
                Boxes++;
            }
        }

        /// <summary>Debug: puts the player 25 m before group n, looking at it. Returns what stands there.</summary>
        public static string DebugGo(int n)
        {
            if (Groups.Count == 0 || Game.Player == null) return "Open land: no groups stand (or no player)";
            n = ((n % Groups.Count) + Groups.Count) % Groups.Count;
            Land2Group g = Groups[n];
            float yaw = g.Yaw + 180f;
            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 stand = Spots[n] - back * 25f;
            stand.y = Spots[n].y + 3f;
            Game.Player.Teleport(stand, yaw);
            return "Open land group " + n + " of " + Groups.Count + ": " + LookLand2Rules.Big[g.Big] + " on " + g.Ground + " in " + WildsLayout.BiomeName(g.Land);
        }
    }
}
