using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The houses of the outer lands in the new look (Fable F4, maker outland): the wayhouse gets steep roofs, a gallery, a
    /// lantern tower and a quartz growth, the manor becomes a real ruin, and every other low flat box wears one of six
    /// crowns. Everything is laid out by LookOutlandRules and joined into a few meshes per place. The old walls, doors and
    /// their collision stay as they are; with the look off nothing is added at all.
    /// </summary>
    public static partial class LookOutland
    {
        private static readonly Dictionary<string, Material> Surfaces = new Dictionary<string, Material>();
        private static readonly Dictionary<int, Mesh> RoofSolids = new Dictionary<int, Mesh>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static readonly List<Vector3> Stands = new List<Vector3>();
        private static readonly List<Vector3> Targets = new List<Vector3>();
        private static Mesh _ramp;

        /// <summary>Called from the hub with the other statics of the look.</summary>
        public static void ResetStatics()
        {
            Surfaces.Clear();
            RoofSolids.Clear();
            Missing.Clear();
            Stands.Clear();
            Targets.Clear();
            _ramp = null;
        }

        /// <summary>True when the kit is there, so the old letter board of the wayhouse can make way for the carved one.</summary>
        public static bool Ready { get { return LookKit.On && LookKit.Get("out_board") != null && LookKit.Get("out_roof") != null; } }

        /// <summary>Builds all of it. Called once from the city builder after the walls and signs stand.</summary>
        public static void Places(CityLayout layout, Transform root)
        {
            Stands.Clear();
            Targets.Clear();
            // The first two debug places are always the wayhouse and the manor, built or not.
            Stands.Add(new Vector3(1250f, 0f, -350f)); Targets.Add(new Vector3(1290f, 0f, -350f));
            Stands.Add(new Vector3(470f, 0f, 1430f)); Targets.Add(new Vector3(470f, 0f, 1470f));
            if (layout == null || root == null || !LookKit.On) return;
            try
            {
                Physics.SyncTransforms();
                SpecialSite inn = layout.Site("StarliteMotel"), manor = layout.Site("CrystalManor");
                List<Building> boxes = new List<Building>();
                List<Lot> boxLots = new List<Lot>();
                foreach (Lot lot in layout.DesertLots)
                {
                    if (lot == null || lot.CustomBuilt) continue;
                    try
                    {
                        if (lot.Poi == PoiType.Motel && lot.Buildings.Count >= 2) { Wayhouse(lot, inn, root); continue; }
                        if (manor != null && lot.Buildings.Count >= 3 && lot.Area.Contains(manor.Position)) { Manor(lot, manor, root); continue; }
                    }
                    catch (Exception error) { Log.Exception("Outland look, a site keeps its old shape", error); continue; }
                    foreach (Building b in lot.Buildings)
                        if (b.Footprint.Valid && LookOutlandRules.Crownable(b.Height, b.Roof == RoofType.Flat)) { boxes.Add(b); boxLots.Add(lot); }
                }
                Crowns(boxes, boxLots, root);
            }
            catch (Exception error) { Log.Exception("Outland look (the old look stays)", error); }
        }

        private static void Wayhouse(Lot lot, SpecialSite site, Transform root)
        {
            Building main = lot.Buildings[0], side = lot.Buildings[1];
            if (Area(side) > Area(main)) { Building swap = main; main = side; side = swap; }
            Vector3 mid = site != null ? site.Position : lot.Area.Center(0f);
            List<OutPiece> pieces = new List<OutPiece>();
            { LookOutlandRules.Wayhouse(Rect(main), Rect(side), mid.x, mid.z, pieces); LookRowRules.Vary(pieces, 0, LookKit.Has("out_roof_step"), LookKit.Has("out_roof_tall")); }
            string style = LookWaysideRules.Style(LandmarkRules.FamilyAt(mid.x, mid.z));
            Emit("Look wayhouse", pieces, mid, root, style, "grey");
            Stands[0] = mid + (lot.Facing.sqrMagnitude > 0.1f ? lot.Facing.normalized : Vector3.left) * 40f;
            Targets[0] = mid;
        }

        private static void Manor(Lot lot, SpecialSite site, Transform root)
        {
            // The three walls as the layout lists them: the long back wall, then the two side walls.
            Building north = lot.Buildings[0], a = lot.Buildings[1], b = lot.Buildings[2];
            Building west = a.Footprint.Center(0f).x <= b.Footprint.Center(0f).x ? a : b, east = west == a ? b : a;
            List<OutPiece> pieces = new List<OutPiece>();
            { LookOutlandRules.Manor(Rect(north), Rect(west), Rect(east), site.Position.x, site.Position.z, pieces, LookManor.Build(site.Position)); LookRowRules.Vary(pieces, 0, LookKit.Has("out_roof_step"), LookKit.Has("out_roof_tall")); }
            Emit("Look manor ruin", pieces, site.Position, root, "glass", "pale");
            Stands[1] = site.Position + new Vector3(0f, 0f, -40f);
            Targets[1] = site.Position;
        }

        private static void Crowns(List<Building> boxes, List<Lot> lots, Transform root)
        {
            if (boxes.Count == 0) return;
            List<float> x = new List<float>(), z = new List<float>();
            List<int> seed = new List<int>();
            foreach (Building b in boxes) { Vector3 c = b.Footprint.Center(0f); x.Add(c.x); z.Add(c.z); seed.Add(b.Seed); }
            OutCrown[] kinds = LookOutlandRules.Crowns(x, z, seed);
            Dictionary<Lot, List<OutPiece>> perLot = new Dictionary<Lot, List<OutPiece>>();
            for (int i = 0; i < boxes.Count; i++)
            {
                List<OutPiece> list;
                if (!perLot.TryGetValue(lots[i], out list)) { list = new List<OutPiece>(); perLot[lots[i]] = list; }
                { int rowFrom = list.Count; LookOutlandRules.Crown(Rect(boxes[i]), kinds[i], boxes[i].Seed, list); LookRowRules.Vary(list, rowFrom, LookKit.Has("out_roof_step"), LookKit.Has("out_roof_tall")); }
                Stands.Add(new Vector3(x[i], 0f, z[i] - 40f));
                Targets.Add(new Vector3(x[i], 0f, z[i]));
            }
            foreach (KeyValuePair<Lot, List<OutPiece>> kv in perLot)
            {
                Vector3 mid = kv.Key.Area.Center(0f);
                Emit("Look crowns " + kv.Key.PoiName, kv.Value, mid, root, LookWaysideRules.Style(LandmarkRules.FamilyAt(mid.x, mid.z)), "grey");
            }
        }

        private static float Area(Building b) { return b.Footprint.Width * b.Footprint.Depth; }

        private static OutRect Rect(Building b) { return new OutRect(b.Footprint.X0, b.Footprint.Z0, b.Footprint.X1, b.Footprint.Z1, Top(b)); }

        /// <summary>
        /// The real top of a building's walls: asked of the collision that stands there (the newer builders do not always
        /// keep the height of the layout), the layout's own number when nothing answers.
        /// </summary>
        private static float Top(Building b)
        {
            float plan = CityLayout.CurbHeight + b.Height;
            RectF f = b.Footprint;
            float ix = Mathf.Min(1.2f, f.Width * 0.3f), iz = Mathf.Min(1.2f, f.Depth * 0.3f);
            float[] xs = { (f.X0 + f.X1) * 0.5f, f.X0 + ix, f.X1 - ix, f.X0 + ix, f.X1 - ix };
            float[] zs = { (f.Z0 + f.Z1) * 0.5f, f.Z0 + iz, f.Z0 + iz, f.Z1 - iz, f.Z1 - iz };
            List<float> hits = new List<float>();
            for (int i = 0; i < xs.Length; i++)
            {
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(xs[i], plan + 60f, zs[i]), Vector3.down, out hit, plan + 59f, ~0, QueryTriggerInteraction.Ignore)) hits.Add(hit.point.y);
            }
            if (hits.Count < 3) return plan;
            hits.Sort();
            float top = hits[hits.Count / 2];
            return top < 1.5f || top > plan + 4f ? plan : top;
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The material of a slot: the kit's own stone, wood and metal, the family crystal, and three of our own.</summary>
        private static Material Surface(string slot, int tone, string family, string stone)
        {
            string style = slot == "crystal" ? (tone == 1 ? "void" : tone == 2 ? "glass" : family) : slot == "stone" ? stone : "";
            string key = slot + "/" + style;
            Material m;
            if (Surfaces.TryGetValue(key, out m) && m != null) return m;
            switch (slot)
            {
                case "lamp_amber": m = LookMats.GearGlow(C(1f, 0.55f, 0.14f), 1.9f); break;
                case "slate": m = LookMats.Make("Look outland slate", new LookRow { Map = "RoofSlate", Tile = 1.3f, Desat = 0.6f, Tint = C(0.50f, 0.53f, 0.60f), Bump = 1.1f, Smooth = 0.9f, SmoothAdd = 0.04f, Grime = 0.6f, Moss = 0.4f, Wet = 1f }); break;
                case "turf": m = LookMats.Make("Look outland turf", new LookRow { Map = "Grass", Tile = 2f, Tint = C(0.62f, 0.78f, 0.40f), Bump = 1f, Smooth = 0.3f, Moss = 0.6f }); break;
                case "ivy": m = LookMats.Make("Look outland ivy", new LookRow { Map = "Grass", Tile = 1.2f, Tint = C(0.30f, 0.52f, 0.22f), Bump = 1.3f, Smooth = 0.5f, Moss = 0.3f }); break;
                default: m = LookKit.Surface("out_roof", slot, slot == "stone" || slot == "crystal" ? style : "grey"); break;
            }
            if (m == null) m = LookKit.Surface("out_roof", "stone", "grey");
            if (m != null && slot != "lamp_amber" && slot != "crystal")
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                m.enableInstancing = true;
            }
            Surfaces[key] = m;
            return m;
        }

        /// <summary>
        /// Joins the pieces of one place into one mesh per material and level of detail, under one LOD group, and gives the
        /// things one can touch their simple solids on the World layer.
        /// </summary>
        private static void Emit(string name, List<OutPiece> pieces, Vector3 middle, Transform root, string family, string stone)
        {
            List<Dictionary<Material, List<CombineInstance>>> levels = new List<Dictionary<Material, List<CombineInstance>>> { new Dictionary<Material, List<CombineInstance>>(), new Dictionary<Material, List<CombineInstance>>() };
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = middle;
            int world = LayerMask.NameToLayer("World");
            if (world < 0) world = 0;
            int placed = 0;
            foreach (OutPiece p in pieces)
            {
                LookPart kit = LookKit.Get(p.Part);
                if (kit == null || kit.Levels == null || kit.Levels.Length == 0 || kit.Levels[0] == null)
                {
                    if (Missing.Add(p.Part)) Log.Warn("Outland part missing, the old shape stays: " + p.Part);
                    continue;
                }
                Vector3 at = new Vector3(p.X, p.Y, p.Z) - middle;
                Quaternion turn = Quaternion.Euler(0f, p.Yaw, 0f);
                Vector3 scale = new Vector3(p.Sx, p.Sy, p.Sz);
                Matrix4x4 matrix = Matrix4x4.TRS(at, turn, scale);
                for (int l = 0; l < 2; l++)
                {
                    int level = Mathf.Min(l, kit.Levels.Length - 1);
                    Mesh mesh = kit.Levels[level];
                    if (mesh == null) continue;
                    string[] slots = kit.Slots[level];
                    for (int s = 0; s < slots.Length && s < mesh.subMeshCount; s++)
                    {
                        if (mesh.GetSubMesh(s).indexCount == 0) continue;
                        Material m = Surface(slots[s], p.Tone, family, stone);
                        if (m == null) continue;
                        List<CombineInstance> list;
                        if (!levels[l].TryGetValue(m, out list)) { list = new List<CombineInstance>(); levels[l][m] = list; }
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = matrix });
                    }
                }
                Solid(go.transform, p, at, turn, scale, world);
                placed++;
            }
            if (placed == 0) { UnityEngine.Object.Destroy(go); return; }
            List<Renderer> near = Draw(go.transform, name, "Near", levels[0], true, world);
            List<Renderer> far = Draw(go.transform, name, "Far", levels[1], false, world);
            LODGroup group = go.AddComponent<LODGroup>();
            // The whole place swaps at once: full shape while it fills a quarter of the view, the thin one until it is a speck.
            group.SetLODs(new[] { new LOD(0.22f, near.ToArray()), new LOD(0.004f, far.ToArray()) });
            group.RecalculateBounds();
        }

        private static List<Renderer> Draw(Transform parent, string name, string level, Dictionary<Material, List<CombineInstance>> sets, bool shadows, int layer)
        {
            List<Renderer> made = new List<Renderer>();
            foreach (KeyValuePair<Material, List<CombineInstance>> kv in sets)
            {
                Mesh mesh = LookJoin.Pieces(name + " " + level, kv.Value);
                if (mesh == null || mesh.vertexCount == 0) continue;
                mesh.RecalculateBounds();
                GameObject go = Shapes.MeshObject(level + " " + kv.Key.name, mesh, new[] { kv.Key }, parent, shadows);
                go.layer = layer;
                Renderer r = go.GetComponent<MeshRenderer>();
                if (r != null) made.Add(r);
            }
            return made;
        }
    }
}
