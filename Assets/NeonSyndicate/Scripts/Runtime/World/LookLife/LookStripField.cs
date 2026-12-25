using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Strip field: the lit way of inlaid stone from the road to the Emberbloom, its lamps, arches and ruins, and the
    /// growths of Ember and Glass crystal round it. StripFieldPlan decides what stands where; this class finds the road,
    /// asks the world what is taken, and joins the kit parts into three meshes for every 80 m of the way (Ember crystal,
    /// Glass crystal, stone), each with a near and a far level. Only pieces taller than 1.2 m are solid. Big growths and
    /// lamps are told to LookNight, which draws their pool of family light on the ground. A missing part is left out
    /// with one warning; if the kit is off nothing is built and the field stays as it was.
    /// </summary>
    public static class LookStripField
    {
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static GameObject _root;
        private static StripField _plan;
        private static Mesh _stair;
        private static Vector3 _ruin;
        private static readonly Dictionary<Material, Material> Joined = new Dictionary<Material, Material>();

        /// <summary>How many pieces stand, and how many triangles their near level has (for the debug page and the report).</summary>
        public static int Pieces { get; private set; }
        public static int Triangles { get; private set; }

        /// <summary>The plan that was built, or null.</summary>
        public static StripField Plan { get { return _plan; } }

        /// <summary>Clears everything this class keeps between plays.</summary>
        public static void ResetStatics()
        {
            Missing.Clear();
            _root = null;
            _plan = null;
            _stair = null;
            _ruin = Vector3.zero;
            Joined.Clear();
            Pieces = 0;
            Triangles = 0;
        }

        /// <summary>
        /// Builds the field once. bloom: the foot of the Emberbloom. room: the room the landmark keeps. places: everything
        /// a player can use or that already stands (LandmarkRules.Places with doors, quest givers and chests reserved).
        /// </summary>
        public static void Build(CityLayout layout, WildsPlan wilds, WildsLayout.Grid places, Vector3 bloom, float room)
        {
            if (_root != null || layout == null || !LookKit.On) return;
            try
            {
                Vector3 road = Road(layout, bloom, room);
                Func<float, float, float, bool> blocked = (x, z, r) =>
                {
                    Vector3 p = new Vector3(x, 0f, z);
                    return layout.NearAnyRoad(p, 1.5f + r) || layout.IsInsideBuilding(p, 2f + r) || OpenGroundR2.OnPath(layout, p, r + 0.5f) || (places != null && places.Blocked(x, z, r));
                };
                _plan = StripFieldPlan.Build(Game.Seed, road.x, road.z, bloom.x, bloom.z, room, blocked);
                Emit(layout, wilds, bloom);
                Log.Info("Strip field: " + Pieces + " pieces in " + _plan.Blocks + " blocks, " + Triangles + " triangles near, way of " + Mathf.RoundToInt(_plan.Length) + " m");
            }
            catch (Exception error) { Log.Exception("Strip field (the field stays as it was)", error); }
        }

        /// <summary>The nearest spot of a road round the Emberbloom, stepped back onto open ground.</summary>
        private static Vector3 Road(CityLayout layout, Vector3 bloom, float room)
        {
            for (float d = room + 30f; d <= 260f; d += 6f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), p = bloom + dir * d;
                    p.y = 0f;
                    if (!layout.NearAnyRoad(p, 1f) || layout.IsInsideBuilding(p, 2f)) continue;
                    for (int back = 0; back < 20 && layout.NearAnyRoad(p, 3.5f); back++) p -= dir;
                    return p;
                }
            // No road in reach: the way starts on the side of the city.
            Vector3 home = new Vector3(-bloom.x, 0f, -bloom.z);
            return new Vector3(bloom.x, 0f, bloom.z) + (home.sqrMagnitude > 1f ? home.normalized : Vector3.back) * 150f;
        }

        private static Material Surface(StripKind kind, string slot)
        {
            string part = StripFieldPlan.Part(kind);
            if (slot != "crystal") return LookKit.Surface(part, "stone", "grey");
            Material grown = LookKit.Surface(part, "crystal", StripFieldPlan.Growth(kind) && !StripFieldPlan.Ember(kind) ? "glass" : "ember"), own;
            if (grown == null || !grown.HasProperty("_Joined")) return grown;
            // Many crystals share one mesh here, so the shader finds the heart of each by its corners, not by the mesh's origin.
            if (Joined.TryGetValue(grown, out own) && own != null) return own;
            own = new Material(grown) { name = grown.name + " joined" };
            own.SetFloat("_Joined", 2f);
            Joined[grown] = own;
            return own;
        }

        /// <summary>The ground as a player sees it: the built surface where it lies near the planned height, else the plan.</summary>
        private static float Seen(CityLayout layout, WildsPlan wilds, Vector3 p)
        {
            float plan = LookRoadPlan.GroundAt(layout, wilds, p);
            RaycastHit hit;
            bool built = Physics.Raycast(new Vector3(p.x, plan + 2f, p.z), Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            return built && hit.normal.y > 0.85f && Mathf.Abs(hit.point.y - plan) < 0.45f ? hit.point.y : plan;
        }

        /// <summary>
        /// Lays a slab of the way on the ground under its two ends and its two sides, so each slab meets the next without a
        /// step, and lifts it where the ground between its ends stands higher. Gives the height of its middle.
        /// </summary>
        private static float Lay(CityLayout layout, WildsPlan wilds, Vector3 at, float half, ref Quaternion turn)
        {
            Vector3 ahead = turn * Vector3.forward * half, side = turn * Vector3.right * (half * 0.7f);
            float back = Seen(layout, wilds, at - ahead), front = Seen(layout, wilds, at + ahead), left = Seen(layout, wilds, at - side), right = Seen(layout, wilds, at + side);
            Vector3 along = ahead * 2f + Vector3.up * (front - back), across = side * 2f + Vector3.up * (right - left), up = Vector3.Cross(along, across).normalized;
            if (up.y > 0.94f) turn = Quaternion.LookRotation(along.normalized, up);
            return Mathf.Max((back + front) * 0.5f, Mathf.Max((left + right) * 0.5f, Seen(layout, wilds, at))) + 0.012f;
        }

        private static void Emit(CityLayout layout, WildsPlan wilds, Vector3 bloom)
        {
            int world = LayerMask.NameToLayer("World");
            if (world < 0) world = 0;
            _root = new GameObject("Look strip field");
            _root.layer = world;
            float baseY = LookRoadPlan.GroundAt(layout, wilds, bloom);
            _root.transform.position = new Vector3(bloom.x, baseY, bloom.z);
            Physics.SyncTransforms();
            int blocks = Mathf.Max(1, _plan.Blocks);
            Dictionary<Material, List<CombineInstance>>[,] sets = new Dictionary<Material, List<CombineInstance>>[blocks, 2];
            for (int b = 0; b < blocks; b++)
                for (int l = 0; l < 2; l++) sets[b, l] = new Dictionary<Material, List<CombineInstance>>();
            GameObject solids = new GameObject("Solids");
            solids.layer = world;
            solids.transform.SetParent(_root.transform, false);
            Pieces = 0;
            Triangles = 0;
            foreach (StripPiece p in _plan.Pieces)
            {
                string name = StripFieldPlan.Part(p.Kind);
                LookPart kit = LookKit.Get(name);
                if (kit == null || kit.Levels == null || kit.Levels.Length == 0 || kit.Levels[0] == null)
                {
                    if (Missing.Add(name)) Log.Warn("Strip field part missing, left out: " + name);
                    continue;
                }
                Vector3 at = new Vector3(p.X, 0f, p.Z);
                Quaternion turn = Quaternion.AngleAxis(p.Yaw, Vector3.up);
                at.y = p.Kind == StripKind.Way ? Lay(layout, wilds, at, 2.5f * p.Scale, ref turn) : LookRoadPlan.GroundAt(layout, wilds, at);
                Vector3 local = at - _root.transform.position;
                Matrix4x4 matrix = Matrix4x4.TRS(local, turn, Vector3.one * p.Scale);
                int block = Mathf.Clamp(p.Block, 0, blocks - 1);
                for (int l = 0; l < 2; l++)
                {
                    int level = Mathf.Min(l, kit.Levels.Length - 1);
                    Mesh mesh = kit.Levels[level];
                    if (mesh == null) continue;
                    string[] slots = kit.Slots[level];
                    for (int s = 0; s < slots.Length && s < mesh.subMeshCount; s++)
                    {
                        int count = (int)mesh.GetSubMesh(s).indexCount;
                        if (count == 0) continue;
                        Material m = Surface(p.Kind, slots[s]);
                        if (m == null) continue;
                        List<CombineInstance> list;
                        if (!sets[block, l].TryGetValue(m, out list)) { list = new List<CombineInstance>(); sets[block, l][m] = list; }
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = matrix });
                        if (l == 0) Triangles += count / 3;
                    }
                }
                Solid(solids.transform, p, local, turn, world);
                float height = StripFieldPlan.Height(p.Kind) * p.Scale;
                if (p.Kind == StripKind.Lamp || (StripFieldPlan.Growth(p.Kind) && height > 2f))
                    LookNight.Note(at, p.Kind == StripKind.Lamp ? 4f : height, StripFieldPlan.Growth(p.Kind) && !StripFieldPlan.Ember(p.Kind) ? "glass" : "ember");
                if (_ruin == Vector3.zero && p.Kind >= StripKind.RuinArch && p.Kind <= StripKind.RuinStair) _ruin = at;
                Pieces++;
            }
            for (int b = 0; b < blocks; b++)
            {
                if (sets[b, 0].Count == 0) continue;
                GameObject go = new GameObject("Block " + b);
                go.layer = world;
                go.transform.SetParent(_root.transform, false);
                List<Renderer> near = Draw(go.transform, "Strip field " + b, "Near", sets[b, 0], true, world);
                List<Renderer> far = Draw(go.transform, "Strip field " + b, "Far", sets[b, 1], false, world);
                if (near.Count == 0 || far.Count == 0) continue;
                LODGroup group = go.AddComponent<LODGroup>();
                // Full shapes while the block fills a quarter of the view, the thin ones until it is a speck.
                group.SetLODs(new[] { new LOD(0.25f, near.ToArray()), new LOD(0.008f, far.ToArray()) });
                group.RecalculateBounds();
            }
        }

        private static List<Renderer> Draw(Transform parent, string name, string level, Dictionary<Material, List<CombineInstance>> sets, bool shadows, int layer)
        {
            List<Renderer> made = new List<Renderer>();
            foreach (KeyValuePair<Material, List<CombineInstance>> kv in sets)
            {
                Mesh mesh = LookJoin.Pieces(name + " " + level, kv.Value, kv.Key.HasProperty("_Joined"));
                if (mesh == null || mesh.vertexCount == 0) continue;
                mesh.RecalculateBounds();
                GameObject go = Shapes.MeshObject(level + " " + kv.Key.name, mesh, new[] { kv.Key }, parent, shadows);
                go.layer = layer;
                Renderer r = go.GetComponent<MeshRenderer>();
                if (r != null) made.Add(r);
            }
            return made;
        }

        private static void Solid(Transform parent, StripPiece p, Vector3 local, Quaternion turn, int layer)
        {
            StripSolid[] solids = StripFieldPlan.Solids(p.Kind);
            if (solids.Length == 0) return;
            GameObject go = new GameObject("Solid " + StripFieldPlan.Part(p.Kind));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = turn;
            go.transform.localScale = Vector3.one * p.Scale;
            foreach (StripSolid s in solids)
            {
                if (s.Shape == 0)
                {
                    BoxCollider box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(s.X, s.Y, s.Z);
                    box.size = new Vector3(s.Sx, s.Sy, s.Sz);
                }
                else if (s.Shape == 2)
                {
                    CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.center = new Vector3(s.X, s.Y, s.Z);
                    capsule.radius = s.Sx;
                    capsule.height = s.Sy;
                }
                else
                {
                    MeshCollider wedge = go.AddComponent<MeshCollider>();
                    wedge.sharedMesh = Stair(s);
                    wedge.convex = true;
                }
            }
            go.isStatic = true;
        }

        /// <summary>The walkable wedge of the ruined stair: low edge at its own z, rising along z.</summary>
        private static Mesh Stair(StripSolid s)
        {
            if (_stair != null) return _stair;
            float w = s.Sx * 0.5f, z0 = s.Z, z1 = s.Z + s.Sz;
            _stair = new Mesh { name = "Strip stair solid" };
            _stair.vertices = new[] { new Vector3(-w, 0f, z0), new Vector3(w, 0f, z0), new Vector3(-w, 0f, z1), new Vector3(w, 0f, z1), new Vector3(-w, s.Sy, z1), new Vector3(w, s.Sy, z1) };
            _stair.triangles = new[] { 0, 4, 5, 0, 5, 1, 0, 2, 4, 1, 5, 3, 2, 3, 5, 2, 5, 4, 0, 1, 3, 0, 3, 2 };
            _stair.RecalculateBounds();
            return _stair;
        }

        /// <summary>
        /// Puts the player in front of the field at once: 0 the way by the road, 1 before the Emberbloom, 2 a ruin,
        /// 3 60 m above the way. Returns false when the field was not built.
        /// </summary>
        public static bool DebugGo(int i)
        {
            if (_plan == null || _plan.WayX.Count < 2) return false;
            int n = _plan.WayX.Count;
            Vector3 bloom = new Vector3(_plan.BloomX, 0f, _plan.BloomZ), start = new Vector3(_plan.WayX[0], 0f, _plan.WayZ[0]);
            Vector3 along = (bloom - start).normalized, stand, look = bloom;
            float up = 0.1f;
            switch (i)
            {
                case 1: stand = new Vector3(_plan.WayX[n * 3 / 4], 0f, _plan.WayZ[n * 3 / 4]); break;
                case 2: look = _ruin != Vector3.zero ? _ruin : bloom; stand = look - along * 12f + new Vector3(along.z, 0f, -along.x) * 3f; break;
                case 3: stand = new Vector3(_plan.WayX[n / 3], 0f, _plan.WayZ[n / 3]); up = 60f; break;
                default: stand = start + along * 2f; break;
            }
            CityLayout layout = Game.Layout;
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            stand.y = (layout != null ? LookRoadPlan.GroundAt(layout, wilds, stand) : 0f) + up;
            Vector3 aim = new Vector3(look.x - stand.x, 0f, look.z - stand.z);
            float yaw = aim.sqrMagnitude > 0.01f ? Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg : 0f;
            if (Game.Player != null) Game.Player.Teleport(stand, yaw);
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
            return true;
        }
    }
}
