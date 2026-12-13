using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a keep ended up (or why it could not stand anywhere).</summary>
    public sealed class KeepPlot
    {
        public bool Found;
        public Vector3 Point;
        public float Yaw;
        public string Note = "";
        public int Candidates;
        public int Probes;
        public int Cleared;
    }

    /// <summary>
    /// Finds a keep's plot the way strongholds find theirs, and never moves a road, a site or a collider: deterministic
    /// candidate plots around the keep's catalog anchors, nearest the syndicate's Turf first (KeepPlacementRules); a cheap
    /// check against what is already known (forts, whose wide spacing also covers their courts; territories; other keeps;
    /// named wild places; the rolling rises and wild pieces that cannot be cleared); then, on the plots that pass, the wild scatter inside
    /// the plot (loose rocks, shrubs, dead trees) is cleared through the wilds' own landmark lease and StrongholdPlacement's
    /// probe checks the ground is flat and nothing solid stands there. Bounded: at most MaxProbes probes per keep.
    /// </summary>
    public static class KeepPlacement
    {
        public const int MaxProbes = 16;
        /// <summary>Keeps stand at least this far from forts and from each other (the stronghold probe's spacing is 220 m).</summary>
        public const float KeepSpacing = 260f;

        /// <summary>The centre of the syndicate's Turf district.</summary>
        public static Vector3 TurfCentre(KeepDefinition def)
        {
            FactionDef f = FactionDb.Get(def.faction);
            GangDef g = f != null ? Gangs.Get(f.GangId) : null;
            if (g == null) return Vector3.zero;
            District turf = g.Turf;
            return KeepPlacementRules.Centroid((x, z) => CityLayout.DistrictAt(x, z) == turf, CityLayout.CoreHalf, 25f);
        }

        /// <summary>The keep's own frame faces its gate toward the city, turned to a quarter so the probed square fits.</summary>
        public static float GateYaw(Vector3 p)
        {
            float yaw = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
            return Mathf.Round(yaw / 90f) * 90f;
        }

        /// <summary>Lease key for one keep's cleared wild scatter (each keep owns its own lease).</summary>
        public static string LeaseOwner(KeepDefinition def) { return "crystal war cw1 / " + def.id; }

        /// <summary>Finds the plot (spread over frames). The result fills plot; a keep with no plot is skipped, never forced.</summary>
        public static IEnumerator Find(CityLayout layout, KeepDefinition def, IList<Vector3> keeps, KeepPlot plot)
        {
            Vector3 turf = TurfCentre(def);
            List<Vector3> candidates = KeepPlacementRules.Candidates(def.anchors, turf);
            plot.Candidates = candidates.Count;
            List<KeepDisc> discs = null;
            try { discs = Obstacles(def, keeps); }
            catch (Exception e) { Log.Exception(CrystalWarSystem.LogPrefix + "Keep obstacles", e); }
            if (discs == null) { plot.Note = "The obstacle survey failed; nothing was placed."; yield break; }
            List<Vector3> spaced = new List<Vector3>(keeps);
            foreach (KeepDisc d in discs) if (d.Label != null && d.Label.StartsWith("fort", StringComparison.Ordinal)) spaced.Add(d.Center);
            string owner = LeaseOwner(def);
            string lastRefusal = "every candidate plot was blocked by a road, a fort, a territory or a wild place";
            for (int i = 0; i < candidates.Count; i++)
            {
                Vector3 p = candidates[i];
                if (!StrongholdPlacement.RegionAllowed(p)) continue;
                int blocked = KeepPlacementRules.Blocked(p, discs, KeepPlacementRules.KeepHalf);
                if (blocked >= 0) { lastRefusal = "nearest free plots touch " + discs[blocked].Label; continue; }
                int cleared = 0;
                Vector3 ground = Vector3.zero;
                bool ok = false;
                try
                {
                    Vector3 ext = new Vector3(KeepPlacementRules.KeepHalf + 2f, 0f, KeepPlacementRules.KeepHalf + 2f);
                    if (Game.Wilds != null && Game.Wilds.LandmarksReady)
                        cleared = Game.Wilds.ClearLandmark(owner, p - ext - Vector3.up * 2f, p + ext + Vector3.up * 40f, KeepPlacementRules.ClearRadius);
                    ok = StrongholdPlacement.Probe(layout, p, spaced, out ground);
                }
                catch (Exception e)
                {
                    Log.Exception(CrystalWarSystem.LogPrefix + "Keep probe " + def.id, e);
                    ok = false;
                }
                plot.Probes++;
                if (ok)
                {
                    plot.Found = true;
                    plot.Point = ground;
                    plot.Yaw = GateYaw(p);
                    plot.Cleared = cleared;
                    plot.Note = "Plot " + plot.Probes + " of the probes passed, " + cleared + " wild pieces cleared.";
                    yield break;
                }
                if (Game.Wilds != null) Game.Wilds.RestoreLandmark(owner);
                lastRefusal = "the ground near the anchors is not flat and clear";
                if (plot.Probes >= MaxProbes) break;
                yield return null;
            }
            plot.Note = "No safe plot: " + lastRefusal + " (" + plot.Probes + " probes of " + plot.Candidates + " candidates).";
        }

        /// <summary>Everything a keep must keep clear of near its anchors, known before any physics probe.</summary>
        private static List<KeepDisc> Obstacles(KeepDefinition def, IList<Vector3> keeps)
        {
            List<KeepDisc> all = new List<KeepDisc>();
            if (Game.Strongholds != null)
                foreach (string id in new[] { "hearthspire", "galehook", "sunscar" })
                {
                    Vector3 p;
                    if (Game.Strongholds.TryGetVisualAnchor(id, out p)) all.Add(new KeepDisc(p, KeepSpacing - KeepPlacementRules.KeepHalf, "fort " + id));
                }
            if (Game.Territories != null)
                foreach (Vector3 p in Game.Territories.PlacedOrigins()) all.Add(new KeepDisc(p, 85f, "a gang territory"));
            foreach (Vector3 k in keeps) all.Add(new KeepDisc(k, KeepSpacing - KeepPlacementRules.KeepHalf, "another keep"));
            WildsPlan plan = Game.Wilds != null ? Game.Wilds.Plan : null;
            if (plan != null)
            {
                foreach (WildSite s in plan.Sites) all.Add(new KeepDisc(s.Center, s.Radius + 12f, "the wild place " + s.Name));
                foreach (WildPiece w in plan.Pieces)
                {
                    if (w.Kind == WildPieceKind.Swell) all.Add(new KeepDisc(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.5f + 4f, "a rolling rise"));
                    else if (w.Site < 0 && w.Kind != WildPieceKind.GroundPatch && !LiveWildRulesL1.Clearable(w))
                        all.Add(new KeepDisc(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.6f + 2f, "a wild " + w.Kind));
                }
            }
            // Only what can reach a candidate matters: keep the discs near the anchors (the candidates stay within the spiral).
            float reach = KeepPlacementRules.Rings * KeepPlacementRules.Step + KeepPlacementRules.KeepHalf * 1.5f;
            List<KeepDisc> near = new List<KeepDisc>();
            foreach (KeepDisc d in all)
                foreach (KeepAnchor a in def.anchors)
                {
                    float dx = d.Center.x - a.x, dz = d.Center.z - a.z, r = reach + d.Radius;
                    if (dx * dx + dz * dz < r * r) { near.Add(d); break; }
                }
            foreach (KeepDisc d in all) if (d.Label.StartsWith("fort", StringComparison.Ordinal) && !near.Contains(d)) near.Add(d);
            return near;
        }
    }
}
