using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The small things of the empty lands (F4): crystal sprouts in the land's family, cracked clay, animal trails, fallen
    /// columns and the hands and heads of broken statues, planned by the pure LookWildRules and drawn in batches by
    /// LookField (no object and no script per piece). It waits until the wilds and the landmarks stand, then places a few
    /// squares a frame, keeping off roads, sites, lots, quest places, landmarks and everything a player can use, and off
    /// ground that is not flat. Only what is taller than a knee gets a box to stop a body. A missing kit part is left out
    /// and named once in the log; with the look off nothing is built at all.
    /// </summary>
    public sealed class LookWildDetail : MonoBehaviour
    {
        private const int SquaresAFrame = 90;
        private static LookWildDetail _self;
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static readonly Dictionary<string, int> Tris = new Dictionary<string, int>();
        private static readonly List<Vector3> Sights = new List<Vector3>(2048);
        private static readonly List<byte> SightLands = new List<byte>(2048);

        private CityLayout _layout;
        private List<WildsLayout.Reserved> _keep;
        private Transform _solids;
        private GameObject _square;

        /// <summary>True once every square is placed.</summary>
        public static bool Ready { get; private set; }
        /// <summary>What was built: copies drawn by LookField, sights (one a square), boxes that stop a body, triangles at full detail.</summary>
        public static int Copies { get; private set; }
        public static int SightCount { get { return Sights.Count; } }
        public static int Boxes { get; private set; }
        public static long Triangles { get; private set; }

        /// <summary>Forgets everything (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _self = null;
            Missing.Clear();
            Tris.Clear();
            Sights.Clear();
            SightLands.Clear();
            Ready = false;
            Copies = Boxes = 0;
            Triangles = 0;
        }

        /// <summary>Builds the small things once (safe to call again). reserved: more places to keep off.</summary>
        public static void Build(CityLayout layout, IList<WildsLayout.Reserved> reserved = null)
        {
            if (_self != null) return;
            if (layout == null || !LookKit.On)
            {
                Log.Info("Wild detail: none built (" + (layout == null ? "no city layout" : "the look is off") + ")");
                Ready = true;
                return;
            }
            GameObject go = new GameObject("Wild detail");
            _self = go.AddComponent<LookWildDetail>();
            _self._layout = layout;
            _self._keep = reserved != null ? new List<WildsLayout.Reserved>(reserved) : new List<WildsLayout.Reserved>();
            _self.StartCoroutine(_self.Place());
        }

        /// <summary>Shows or hides everything (the boxes go with it).</summary>
        public static void Show(bool on) { if (_self != null) _self.gameObject.SetActive(on); }

        /// <summary>
        /// A sight of a land to stand before (the nearest to the middle of the map), and where to look. Used by the debug
        /// jumps; when nothing is built yet it answers with a point of that land on the flat.
        /// </summary>
        public static Vector3 Sight(WildBiome land, out Vector3 look)
        {
            float best = float.MaxValue;
            look = land == WildBiome.CrystalBarrens ? new Vector3(1150f, 0f, 60f) : new Vector3(60f, 0f, 1150f);
            for (int i = 0; i < Sights.Count; i++)
            {
                if (SightLands[i] != (byte)land) continue;
                float d = Sights[i].sqrMagnitude;
                if (d < best) { best = d; look = Sights[i]; }
            }
            Vector3 inward = new Vector3(-look.x, 0f, -look.z).normalized;
            return look + inward * 11f + new Vector3(inward.z, 0f, -inward.x) * 3f;
        }

        private IEnumerator Place()
        {
            // The wilds are planned on a worker and the landmarks wait for them: both must stand before the ground is given away.
            float until = Time.realtimeSinceStartup + 90f;
            while (Time.realtimeSinceStartup < until && ((Game.Wilds != null && !Game.Wilds.LandmarksReady) || !LookLandmarks.Ready)) yield return null;
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            WildsLayout.Grid taken = null, places = null;
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            System.Threading.Tasks.Task work = null;
            try
            {
                Reserve();
                CityLayout layout = _layout;
                List<WildsLayout.Reserved> keep = _keep;
                int seed = Game.Seed;
                // Stamping the whole map takes a third of a second, so a worker does it (it only reads the finished plans).
                work = System.Threading.Tasks.Task.Run(() =>
                {
                    foreach (LootChestSite s in LootWorldLayout.Chests(layout, seed)) keep.Add(new WildsLayout.Reserved(s.Pos, 5f));
                    WildsLayout.Grid ground = LookRoadPlan.Taken(layout, wilds, keep), spots = LandmarkRules.Places(layout, wilds, keep);
                    // Roads are stamped once, so a small thing asks the grid instead of walking every road.
                    foreach (RoadEdge e in layout.Edges) ground.StampSegment(layout.Nodes[e.A].Pos, layout.Nodes[e.B].Pos, e.Width * 0.5f + 3f);
                    taken = ground;
                    places = spots;
                });
            }
            catch (Exception e) { Log.Exception("Wild detail: reserved places", e); }
            long held = watch.ElapsedMilliseconds;
            while (work != null && !work.IsCompleted) yield return null;
            if (work != null && work.IsFaulted) Log.Exception("Wild detail: free ground", work.Exception.GetBaseException());
            Log.Info("Wild detail: the free ground was read in " + watch.ElapsedMilliseconds + " ms on a worker, the game itself stood for " + held + " ms");
            if (taken == null || places == null) { Ready = true; yield break; }

            _solids = new GameObject("Solids").transform;
            _solids.SetParent(transform, false);
            WildsLayout.Grid t = taken, q = places;
            Predicate<Vector3> freeSight = p => LandmarkRules.Free(_layout, t, q, null, p, LookWildRules.SightRoom) && Flat(wilds, p, LookWildRules.SightRoom);
            Predicate<Vector3> freeSmall = p => !t.Blocked(p.x, p.z, LookWildRules.SmallRoom) && !q.Blocked(p.x, p.z, LookWildRules.SmallRoom) && Flat(wilds, p, 1f);
            List<WildDetail> plan = new List<WildDetail>(64);
            int cells = LookWildRules.Cells, done = 0;
            for (int cx = 0; cx < cells; cx++)
                for (int cz = 0; cz < cells; cz++)
                {
                    Vector3 mid = LookWildRules.Corner(cx, cz) + new Vector3(LookWildRules.SightCell * 0.5f, 0f, LookWildRules.SightCell * 0.5f);
                    if (Mathf.Max(Mathf.Abs(mid.x), Mathf.Abs(mid.z)) < WildsLayout.Inner - LookWildRules.SightCell) continue;
                    try
                    {
                        plan.Clear();
                        _square = null;
                        Vector3 sight;
                        LookWildRules.Plan(cx, cz, Game.Seed, freeSight, freeSmall, plan, out sight);
                        if (sight.y >= 0f) { Sights.Add(sight); SightLands.Add((byte)WildsLayout.BiomeAt(sight.x, sight.z)); }
                        for (int i = 0; i < plan.Count; i++) Put(plan[i], wilds);
                    }
                    catch (Exception e) { Log.Exception("Wild detail: square " + cx + ", " + cz, e); }
                    if (++done % SquaresAFrame == 0) yield return null;
                }
            Ready = true;
            Log.Info("Wild detail: " + Copies + " small things at " + Sights.Count + " sights, " + Boxes + " boxes, " + Triangles + " triangles at full detail");
        }

        /// <summary>Everything other systems placed that the plans of the layout do not know.</summary>
        private void Reserve()
        {
            LookLandmarks.Reserve(_keep);
            WorldObjects.Reserve(_keep);
            Vector3 p;
            if (Game.Strongholds != null)
                foreach (string id in new[] { "hearthspire", "galehook", "sunscar" })
                    if (Game.Strongholds.TryGetVisualAnchor(id, out p)) _keep.Add(new WildsLayout.Reserved(p, 110f));
            if (Game.Territories != null) foreach (Vector3 at in Game.Territories.PlacedOrigins()) _keep.Add(new WildsLayout.Reserved(at, 75f));
            // Doors, quest givers and everything else a player can use.
            foreach (Interactable it in Interactable.All) if (it != null) _keep.Add(new WildsLayout.Reserved(it.transform.position, 8f));
        }

        /// <summary>True where the ground within a radius is level to a hand's width (the swells of the wilds are left alone).</summary>
        private bool Flat(WildsPlan wilds, Vector3 p, float radius)
        {
            float h = LookRoadPlan.GroundAt(_layout, wilds, p), low = h, high = h;
            for (int i = 0; i < 4; i++)
            {
                Vector3 s = p + new Vector3(i == 0 ? radius : i == 1 ? -radius : 0f, 0f, i == 2 ? radius : i == 3 ? -radius : 0f);
                float g = LookRoadPlan.GroundAt(_layout, wilds, s);
                low = Mathf.Min(low, g);
                high = Mathf.Max(high, g);
            }
            return high - low <= 0.12f;
        }

        private void Put(WildDetail d, WildsPlan wilds)
        {
            string part = LookWildRules.Part(d);
            LookPart kit = LookKit.Get(part);
            if (kit == null)
            {
                if (Missing.Add(part)) Log.Warn("Wild detail: kit part missing, left out: " + part);
                return;
            }
            Vector3 at = d.Position;
            at.y = LookRoadPlan.GroundAt(_layout, wilds, at) - LookWildRules.Sink(d);
            Quaternion turn = Quaternion.Euler(0f, d.Yaw, 0f);
            Vector3 size = LookWildRules.Size(d);
            if (!LookField.Add(part, LookWildRules.Style(d), Matrix4x4.TRS(at, turn, size), transform)) return;
            Copies++;
            int tris;
            if (!Tris.TryGetValue(part, out tris))
            {
                Mesh mesh = kit.Levels.Length > 0 ? kit.Levels[0] : null;
                for (int k = 0; mesh != null && k < mesh.subMeshCount; k++) tris += (int)mesh.GetIndexCount(k) / 3;
                Tris[part] = tris;
            }
            Triangles += tris;
            Bounds[] boxes = LookWildRules.Boxes(d);
            if (d.Kind == WildDetailKind.Sprout && boxes.Length > 0)
            {
                // A sprout is round, so it needs no turn of its own: all of a square share one object.
                if (_square == null)
                {
                    _square = new GameObject("Sprouts");
                    _square.layer = Layers.World;
                    _square.transform.SetParent(_solids, false);
                }
                CapsuleCollider post = _square.AddComponent<CapsuleCollider>();
                post.direction = 1;
                post.radius = boxes[0].extents.x * d.Scale;
                post.height = boxes[0].size.y * d.Scale;
                post.center = at + boxes[0].center * d.Scale;
                Boxes++;
                return;
            }
            for (int i = 0; i < boxes.Length; i++)
            {
                GameObject go = new GameObject(part);
                go.layer = Layers.World;
                go.transform.SetParent(_solids, false);
                go.transform.SetPositionAndRotation(at, turn);
                go.transform.localScale = size;
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = boxes[i].center;
                box.size = boxes[i].size;
                Boxes++;
            }
        }
    }
}
