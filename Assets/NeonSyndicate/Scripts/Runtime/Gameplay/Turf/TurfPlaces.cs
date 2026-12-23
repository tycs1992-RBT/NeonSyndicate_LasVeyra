using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Finds a street corner for a turf fight: a sidewalk corner or a place beside a badlands road, in a land, in reach of the
    /// player, never at the starting streets, and away from every marker, quiet zone, keep and home that belongs to something else.
    /// </summary>
    public static class TurfPlaces
    {
        private const float FromMarkers = 55f, FromKeeps = 120f, FromCourt = 170f;
        private static readonly List<int> Nodes = new List<int>();
        private static readonly List<Vector3> Spots = new List<Vector3>(), Rampages = new List<Vector3>();
        private static CityLayout _rampageCity;

        /// <summary>Forgets the scratch lists.</summary>
        public static void ResetStatics()
        {
            Nodes.Clear();
            Spots.Clear();
            Rampages.Clear();
            _rampageCity = null;
        }

        /// <summary>
        /// Where a rampage of this gang stands (RampageSpots), also clear of every marker that is on the map by now. When the
        /// plan has no such place, the old point's nearest sidewalk.
        /// </summary>
        public static Vector3 Rampage(CityLayout city, int gang, Vector3 old)
        {
            Vector3 at;
            if (_rampageCity != city) Rampages.Clear();
            _rampageCity = city;
            if (!RampageSpots.Find(city, gang, Rampages, Marked, out at))
            {
                int node = city.NearestWalkNode(old, 160f);
                at = node >= 0 ? city.WalkNodes[node].Pos : old;
                Log.Warn("[TURF] No free place for the rampage of gang " + gang + ", it stays near its old one.");
            }
            Rampages.Add(at);
            Log.Info("[TURF] Rampage of gang " + gang + " at " + Mathf.RoundToInt(at.x) + ", " + Mathf.RoundToInt(at.z) + ".");
            return at;
        }

        private static bool Marked(Vector3 p)
        {
            for (int i = 0; i < Blip.All.Count; i++) if (Blip.All[i] != null && !Blip.All[i].Dead && MathUtil.FlatSqrDistance(Blip.All[i].WorldPosition, p) < 24f * 24f) return true;
            return false;
        }

        /// <summary>Collects free corners between two distances, in random order, at most as many as wanted.</summary>
        public static void Find(System.Random dice, Vector3 from, float min, float max, int wanted, List<Vector3> into)
        {
            into.Clear();
            CityLayout city = Game.Layout;
            if (city == null) return;
            city.WalkNodesNear(from, max, Nodes);
            Spots.Clear();
            for (int i = 0; i < Nodes.Count; i++) Spots.Add(city.WalkNodes[Nodes[i]].Pos);
            if (Mathf.Max(Mathf.Abs(from.x), Mathf.Abs(from.z)) > 820f - max) TurfRoads.Beside(city, from, max, Spots);
            for (int tries = 0; tries < 70 && Spots.Count > 0 && into.Count < wanted; tries++)
            {
                int k = dice.Next(Spots.Count);
                Vector3 p = Spots[k];
                Spots[k] = Spots[Spots.Count - 1];
                Spots.RemoveAt(Spots.Count - 1);
                if (TurfMap.LandAt(p) < 0 || MathUtil.FlatDistance(p, from) < min || !Free(p)) continue;
                Vector3 g = PedManager.Ground(p + Vector3.up * 0.5f);
                if (Mathf.Abs(g.y - p.y) > 2.5f || Blocked(g, 0.9f, 2f, 0.6f)) continue;
                into.Add(g);
            }
        }

        /// <summary>True when nothing else claims this spot.</summary>
        public static bool Free(Vector3 p)
        {
            if (p.x * p.x + p.z * p.z < FromCourt * FromCourt || LocalQuiet.Blocks(p) || StarterSafety.BlockAmbientAggression(p)) return false;
            for (int i = 0; i < Blip.All.Count; i++)
            {
                Blip b = Blip.All[i];
                if (b == null || b.Dead) continue;
                bool owned = b.Kind == BlipKind.Objective || b.Kind == BlipKind.Contact || b.Kind == BlipKind.Activity || b.Kind == BlipKind.VehicleTarget;
                if (owned && b.Letter != "D" && MathUtil.FlatDistance(b.WorldPosition, p) < FromMarkers) return false;
            }
            CrystalWarSystem war = CrystalWarSystem.Instance;
            for (int i = 0; war != null && war.Book != null && i < war.Book.Count; i++)
            {
                KeepView v = war.View(war.Book.IdAt(i));
                if (v != null && MathUtil.FlatDistance(v.Origin, p) < FromKeeps) return false;
            }
            Vector3 home;
            return Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out home) || MathUtil.FlatDistance(home, p) > FromKeeps;
        }

        /// <summary>True when the war has something on in the streets (its daily fight, a Veil surge, the call home before a night): one at a time is enough.</summary>
        public static bool OtherFight()
        {
            for (int i = 0; i < NpcController.All.Count; i++) if (NpcController.All[i] != null && NpcController.All[i].MissionTag == "street_fight") return true;
            for (int i = 0; i < Blip.All.Count; i++)
            {
                string label = Blip.All[i] != null && !Blip.All[i].Dead ? Blip.All[i].Label : null;
                if (label != null && (label.StartsWith("Street fight:", System.StringComparison.Ordinal) || label.StartsWith("Veil surge:", System.StringComparison.Ordinal))) return true;
            }
            return Game.Gps != null && Game.Gps.LeadKey == "home.night";
        }

        /// <summary>A standing spot beside the fight: on the ground, not in a wall (pulled to the middle if needed).</summary>
        public static Vector3 Stand(Vector3 middle, Vector3 want)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = PedManager.Ground(Vector3.Lerp(want, middle, i * 0.25f) + Vector3.up * 0.5f);
                if (Mathf.Abs(p.y - middle.y) < 2f && !Blocked(p, 0.6f, 1.6f, 0.35f)) return p;
            }
            return middle;
        }

        /// <summary>
        /// Where help comes from: a corner 20 to 48 m away on one side of the fight that the camera does not see, or else the
        /// farthest one. Beside a road in the badlands any open ground 42 m away will do.
        /// </summary>
        public static Vector3 Arrive(Vector3 middle, Vector3 side)
        {
            CityLayout city = Game.Layout;
            Vector3 best = Stand(middle, middle + side * 17f);
            if (city == null) return best;
            city.WalkNodesNear(middle, 48f, Nodes);
            Spots.Clear();
            for (int i = 0; i < Nodes.Count; i++) Spots.Add(city.WalkNodes[Nodes[i]].Pos);
            for (int i = 0; i < 12 && Nodes.Count == 0; i++) Spots.Add(middle + new Vector3(Mathf.Sin(i * Mathf.PI / 6f), 0f, Mathf.Cos(i * Mathf.PI / 6f)) * 42f);
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            float score = -1f;
            for (int i = 0; i < Spots.Count; i++)
            {
                Vector3 p = Spots[i];
                Vector3 to = MathUtil.Flat(p - middle);
                float d = to.magnitude;
                if (d < 20f || Mathf.Abs(p.y - middle.y) > 3f || MathUtil.FlatDistance(p, Game.PlayerPosition) < 16f) continue;
                float s = d * 0.5f + Vector3.Dot(to / d, side) * 20f + (Seen(cam, p) ? 0f : 40f);
                if (s <= score) continue;
                Vector3 g = PedManager.Ground(p + Vector3.up * 0.5f);
                if (Mathf.Abs(g.y - p.y) > 2.5f || Blocked(g, 0.6f, 1.6f, 0.35f)) continue;
                score = s;
                best = g;
            }
            return best;
        }

        private static bool Seen(Camera cam, Vector3 p)
        {
            if (cam == null) return true;
            Vector3 v = cam.WorldToViewportPoint(p + Vector3.up);
            if (v.z < 0f || v.x < -0.05f || v.x > 1.05f || v.y < -0.1f || v.y > 1.1f) return false;
            return !Physics.Linecast(cam.transform.position, p + Vector3.up * 1.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        private static bool Blocked(Vector3 g, float low, float high, float radius)
        {
            return Physics.CheckCapsule(g + Vector3.up * low, g + Vector3.up * high, radius, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }
    }
}
