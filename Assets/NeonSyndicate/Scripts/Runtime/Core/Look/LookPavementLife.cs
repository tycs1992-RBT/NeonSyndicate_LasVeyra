using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Street life (maker streets2): troughs of crystal, market stalls, banners of the quarter's family, benches round a
    /// crystal lamp, hand carts, wall fountains, candle shrines and stacked crates along the pavements of the busy city
    /// streets. The planner (LookPavementRules) is pure; this class reads the city, asks it and hands every thing to
    /// the shared field, which draws them instanced and gives them their solid boxes. No lights of the engine.
    /// </summary>
    public static class LookPavementLife
    {
        /// <summary>The owner's switch (off before the world is built: the pavements stay as they were).</summary>
        public static bool Enabled = true;
        /// <summary>What the last build placed, for the debug pages.</summary>
        public static int Groups, Things, Refused, Occupied;

        private static readonly List<StreetClear> Extra = new List<StreetClear>();
        private static GameObject _row;
        private static bool _built, _warned;

        /// <summary>Called through the reset hub, so Enter Play Mode without a domain reload starts clean.</summary>
        public static void ResetStatics()
        {
            Extra.Clear();
            _row = null;
            _built = _warned = false;
            Groups = Things = Refused = Occupied = 0;
        }

        /// <summary>Any system may keep a circle of pavement free; call it before the city is dressed.</summary>
        public static void Avoid(Vector3 at, float radius) { Extra.Add(new StreetClear { X = at.x, Z = at.z, R = radius }); }

        private static bool Ready()
        {
            if (!Enabled || !LookKit.On) return false;
            foreach (string part in LookPavementRules.Parts)
            {
                if (LookKit.Has(part)) continue;
                if (!_warned) Log.Warn("Street life part missing, the pavements stay empty: " + part);
                _warned = true;
                return false;
            }
            return true;
        }

        /// <summary>Plans and places the street life of a city, once.</summary>
        public static void Build(CityLayout layout)
        {
            if (_built || layout == null || !Ready()) return;
            _built = true;
            List<StreetRun> runs = new List<StreetRun>();
            List<float> heights = new List<float>();
            foreach (RoadEdge e in layout.Edges)
            {
                if (e == null || e.HasBridge || e.A < 0 || e.B < 0 || e.A >= layout.Nodes.Count || e.B >= layout.Nodes.Count) continue;
                RoadNode a = layout.Nodes[e.A], b = layout.Nodes[e.B];
                Vector3 mid = (a.Pos + b.Pos) * 0.5f;
                if (!LookPavementRules.Busy(e.Kind, CityLayout.DistrictAt(mid))) continue;
                runs.Add(new StreetRun { Ax = a.Pos.x, Az = a.Pos.z, Bx = b.Pos.x, Bz = b.Pos.z, Half = e.Width * 0.5f, EndA = Mathf.Max(a.HalfX, a.HalfZ), EndB = Mathf.Max(b.HalfX, b.HalfZ) });
                heights.Add(mid.y);
            }
            List<StreetClear> clear = new List<StreetClear>(Extra);
            foreach (Poi p in layout.Pois) clear.Add(new StreetClear { X = p.Position.x, Z = p.Position.z, R = 4f });
            foreach (PropSpot s in layout.Props) clear.Add(new StreetClear { X = s.Pos.x, Z = s.Pos.z, R = 1.4f });
            foreach (SpecialSite s in layout.Sites) clear.Add(new StreetClear { X = s.Position.x, Z = s.Position.z, R = s.Radius + 3f });
            foreach (Block block in layout.Blocks)
                foreach (Lot lot in block.Lots)
                    if (lot.Entrance.sqrMagnitude > 0.01f) clear.Add(new StreetClear { X = lot.Entrance.x, Z = lot.Entrance.z, R = 3f });
            StreetPlan plan = LookPavementRules.Plan(runs, clear, Game.Seed);
            int mask = 1 << Layers.World;
            foreach (StreetGroup g in plan.Groups)
            {
                float ground = heights[g.Run];
                int stood = 0;
                for (int i = 0; i < g.Count; i++)
                {
                    StreetThing t = plan.Things[g.First + i];
                    float y = ground;
                    RaycastHit hit;
                    if (Physics.Raycast(new Vector3(t.X, ground + 2.4f, t.Z), Vector3.down, out hit, 5f, mask, QueryTriggerInteraction.Ignore))
                    {
                        // Something tall stands here already (a lamp, a tree, a stair): this thing is left out.
                        if (hit.point.y > ground + 0.5f) { Occupied++; continue; }
                        y = hit.point.y;
                    }
                    Vector3 at = new Vector3(t.X, y, t.Z);
                    string family = LookWaysideRules.Style(LandmarkRules.FamilyAt(t.X, t.Z));
                    if (!LookField.Add(LookPavementRules.Parts[t.Kind], LookPavementRules.Style + family, Matrix4x4.TRS(at, Quaternion.Euler(0f, t.Yaw, 0f), Vector3.one))) continue;
                    if (LookPavementRules.Glows[t.Kind]) LookNight.Note(at, 1.6f, family);
                    stood++;
                }
                if (stood > 0) Groups++;
                Things += stood;
            }
            Refused = plan.Refused;
            Log.Info("Street life: " + Things + " things in " + Groups + " groups on " + runs.Count + " streets (" + Refused + " groups refused, " + Occupied + " places taken).");
        }

        /// <summary>
        /// Debug: stands the eight things in a row nine metres in front of the camera, with the three name plates above
        /// them, and says what it did. Calling it again moves the row.
        /// </summary>
        public static string DebugRow()
        {
            Camera cam = Camera.main;
            if (cam == null || !Ready()) return "Street life: no camera, the look is off or a part is missing.";
            if (_row != null) Object.Destroy(_row);
            _row = new GameObject("Street life debug row");
            Vector3 ahead = cam.transform.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            ahead.Normalize();
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x), foot = cam.transform.position + ahead * 9f;
            RaycastHit hit;
            if (Physics.Raycast(foot + Vector3.up * 4f, Vector3.down, out hit, 40f, 1 << Layers.World, QueryTriggerInteraction.Ignore)) foot = hit.point;
            else foot.y = cam.transform.position.y - 1.7f;
            string family = LookWaysideRules.Style(LandmarkRules.FamilyAt(foot.x, foot.z));
            Quaternion turn = Quaternion.LookRotation(ahead, Vector3.up);
            int n = LookPavementRules.Parts.Length, made = 0;
            for (int i = 0; i < n; i++)
                if (LookField.Add(LookPavementRules.Parts[i], LookPavementRules.Style + family, Matrix4x4.TRS(foot + right * ((i - (n - 1) * 0.5f) * 3.3f), turn, Vector3.one), _row.transform)) made++;
            string[] words = { "Resonance Archive", "Dante Rook's Crystal Forge", "Veyra Lofts" };
            for (int i = 0; i < 3; i++)
                LookPlate.Make(_row.transform, foot + right * ((i - 1) * 6f) + Vector3.up * 4.6f + ahead * 1.2f, turn, 4.2f, 1.1f, words[i], (PlateKind)i, family);
            return "Street life: " + made + " of " + n + " things and three name plates stand nine metres ahead (" + family + ").";
        }
    }
}
