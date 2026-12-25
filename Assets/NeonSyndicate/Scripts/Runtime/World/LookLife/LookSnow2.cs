using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The snow land between its places: groups of one big part of ice or old stone, middle parts, drifts along the wind
    /// and stones over the whole Rimewood (LookSnow2Rules). Everything is drawn by LookField, which also gives the parts
    /// their collision (LookSolidRules knows them), so there is no script per frame, no light and no material of its own.
    /// </summary>
    public static class LookSnow2
    {
        private static readonly List<Snow2Group> Groups = new List<Snow2Group>();
        private static readonly List<Vector3> Spots = new List<Vector3>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static bool _built;

        /// <summary>Groups that stand and copies drawn at the last build.</summary>
        public static int Count { get { return Groups.Count; } }
        public static int Copies { get; private set; }

        /// <summary>Called by GameExtras.ResetStatics (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            Groups.Clear();
            Spots.Clear();
            Missing.Clear();
            _built = false;
            Copies = 0;
        }

        /// <summary>Places every group once, during the boot.</summary>
        public static void Build(CityLayout layout)
        {
            if (_built || layout == null) return;
            if (!LookKit.On) { Log.Info("Snow land: the look is off, nothing placed"); return; }
            int have = 0;
            foreach (string part in LookSnow2Rules.Big) if (LookKit.Get(part) != null) have++;
            if (have == 0) { Log.Warn("Snow land: no snow2 part file found, the land stays as it is"); return; }
            _built = true;

            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            List<WildsLayout.Reserved> places = new List<WildsLayout.Reserved>();
            Reserve(layout, wilds, places);
            WildsLayout.Grid grid = WildsLayout.Obstacles(layout, null);
            List<Snow2Group> plan = LookSnow2Rules.Plan(grid.Blocked, places, layout.PineSpots, Game.Seed);

            List<Snow2Piece> pieces = new List<Snow2Piece>(LookSnow2Rules.MaxPieces);
            int skipped = 0;
            foreach (Snow2Group g in plan)
            {
                Vector3 mid = new Vector3(g.X, 0f, g.Z);
                mid.y = LookRoadPlan.GroundAt(layout, wilds, mid);
                // A hall, a lodge, a pillar of ice or anything else another system stood here after the plans: leave the spot alone.
                RaycastHit hit;
                if (Physics.Raycast(mid + Vector3.up * 80f, Vector3.down, out hit, 79f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > mid.y + 1.2f) { skipped++; continue; }
                try
                {
                    pieces.Clear();
                    LookSnow2Rules.Pieces(g, pieces);
                    foreach (Snow2Piece p in pieces)
                    {
                        if (Copies >= LookSnow2Rules.MaxCopies) break;
                        Place(layout, wilds, mid, p);
                    }
                    Groups.Add(g);
                    Spots.Add(mid);
                }
                catch (Exception e) { Log.Exception("Snow land: group " + g.Index, e); }
            }
            Log.Info("Snow land: " + Groups.Count + " groups (" + skipped + " spots were taken), " + Copies + " copies");
        }

        /// <summary>The places a group keeps 30 m from; small things get a radius that leaves them just outside the group.</summary>
        private static void Reserve(CityLayout layout, WildsPlan wilds, List<WildsLayout.Reserved> places)
        {
            float small = LookSnow2Rules.Room + 3f - LookSnow2Rules.PlaceClear;
            foreach (SpecialSite s in layout.Sites) places.Add(new WildsLayout.Reserved(s.Position, s.Radius));
            foreach (PropSpot s in layout.Props) places.Add(new WildsLayout.Reserved(s.Pos, small));
            foreach (Vector3 s in layout.SnowRockSpots) places.Add(new WildsLayout.Reserved(s, small));
            foreach (Vector3 s in layout.IceCrystalSpots) places.Add(new WildsLayout.Reserved(s, small + 3f));
            if (wilds != null) foreach (WildSite s in wilds.Sites) places.Add(new WildsLayout.Reserved(s.Center, s.Radius));
            try
            {
                LookLandmarks.Reserve(places);
                WorldObjects.Reserve(places);
                if (Game.Territories != null) foreach (Vector3 at in Game.Territories.PlacedOrigins()) places.Add(new WildsLayout.Reserved(at, 75f));
                foreach (LootChestSite s in LootWorldLayout.Chests(layout, Game.Seed)) places.Add(new WildsLayout.Reserved(s.Pos, small));
                foreach (Interactable it in Interactable.All) if (it != null) places.Add(new WildsLayout.Reserved(it.transform.position, 0f));
                if (Game.Creatures != null) foreach (BossArena a in Game.Creatures.Arenas) if (a != null) places.Add(new WildsLayout.Reserved(a.Center, a.Radius - LookSnow2Rules.PlaceClear + LookSnow2Rules.Room));
            }
            catch (Exception e) { Log.Exception("Snow land: reading the places", e); }
        }

        private static void Place(CityLayout layout, WildsPlan wilds, Vector3 mid, Snow2Piece p)
        {
            if (Missing.Contains(p.Part)) return;
            Vector3 at = new Vector3(mid.x + p.X, 0f, mid.z + p.Z);
            // Nothing small is laid into a pine that stands there already.
            if (p.Role != 0 && LookSnow2Rules.NearPine(at.x, at.z, layout.PineSpots, LookSnow2Rules.PineStep)) return;
            // Wide parts sit at the height of the middle of the group, small ones follow the ground under them.
            at.y = (p.Role == 0 ? mid.y : LookRoadPlan.GroundAt(layout, wilds, at)) - p.Sink;
            Matrix4x4 m = Matrix4x4.TRS(at, Quaternion.Euler(0f, p.Yaw, 0f), new Vector3(p.Sx, p.Sy, p.Sz));
            if (!LookField.Add(p.Part, p.Style, m))
            {
                if (Missing.Add(p.Part)) Log.Warn("Snow land: part " + p.Part + " is missing, groups stand without it");
                return;
            }
            Copies++;
        }

        /// <summary>Debug: puts the player 25 m before group n, looking at it. Returns what stands there.</summary>
        public static string DebugGo(int n)
        {
            if (Groups.Count == 0 || Game.Player == null) return "Snow land: no groups stand (or no player)";
            n = ((n % Groups.Count) + Groups.Count) % Groups.Count;
            Snow2Group g = Groups[n];
            float yaw = g.Yaw + 180f;
            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 stand = Spots[n] - back * 25f;
            stand.y = Spots[n].y + 3f;
            Game.Player.Teleport(stand, yaw);
            return "Snow land group " + n + " of " + Groups.Count + ": " + LookSnow2Rules.Big[g.Big] + " at " + Mathf.RoundToInt(g.X) + ", " + Mathf.RoundToInt(g.Z);
        }
    }
}
