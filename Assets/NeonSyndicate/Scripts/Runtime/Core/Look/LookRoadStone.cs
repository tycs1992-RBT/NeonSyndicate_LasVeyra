using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The stone roads of the crystal kingdom: worn setts with wheel tracks of long slabs, a gutter, and a middle line and
    /// crossings inlaid in brass and cut crystal instead of paint (shader NeonSyndicate/Look Road). The city builder asks
    /// here for the material of a road, a junction or a crossing and for the quad that carries the pattern's coordinates.
    /// No collider, road graph, lane or light is touched. When the look is off, or the shader or the scan is missing,
    /// On is false and the builder keeps the old road.
    /// </summary>
    public static class LookRoadStone
    {
        private const string ShaderFile = "LookRoad", ShaderName = "NeonSyndicate/Look Road", Scan = "StoneTrim", Sand = "SandGravel";
        /// <summary>Set to false before the city is built to keep the old road surface (for a before and after).</summary>
        public static bool Enabled = true;
        /// <summary>False keeps the old road inside the Heart of the city (its retained sources), true lays stone there too.</summary>
        public static bool InHeart = true;

        private static Shader _shader;
        private static bool _tried;
        private static readonly Dictionary<int, Material> Made = new Dictionary<int, Material>();

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            foreach (KeyValuePair<int, Material> one in Made) if (one.Value != null) Object.Destroy(one.Value);
            Made.Clear();
            _shader = null;
            _tried = false;
            Enabled = true;
            InHeart = true;
        }

        /// <summary>True when roads are built as stone (the look is on and the road shader and its scan are there).</summary>
        public static bool On
        {
            get
            {
                if (!Enabled || !LookMats.On) return false;
                if (!_tried)
                {
                    _tried = true;
                    _shader = LookMats.LoadShader(ShaderFile, ShaderName);
                    if (_shader != null && LookMats.Map(Scan, "C") == null) _shader = null;
                    if (_shader == null) Log.Warn("Stone roads are off: the road shader or its stone scan is missing. The old road stays.");
                }
                return _shader != null;
            }
        }

        /// <summary>The stone of a stretch of road of this kind in the crystal colour of the land around at.</summary>
        public static Material Surface(RoadEdge e, Vector3 at)
        {
            WarFamily family = LandmarkRules.FamilyAt(at.x, at.z);
            int kind = LookRoadStoneRules.KindIndex(e.Kind);
            Material m = Get(0, kind, family);
            if (m != null && m.GetFloat("_HalfWidth") < 0f)
            {
                m.SetFloat("_HalfWidth", e.Width * 0.5f);
                m.SetFloat("_Lanes", e.LanesPerDir);
                m.SetFloat("_LaneWidth", e.LaneWidth);
                m.SetFloat("_Median", e.Median);
            }
            return m;
        }

        /// <summary>The stone of a junction (a ring and a star of slabs).</summary>
        public static Material Junction(Vector3 at) { return Get(1, 0, LandmarkRules.FamilyAt(at.x, at.z)); }

        /// <summary>The stone of a crossing band.</summary>
        public static Material Crossing(Vector3 at) { return Get(2, 0, LandmarkRules.FamilyAt(at.x, at.z)); }

        private static Material Get(int mode, int kind, WarFamily family)
        {
            if (!On) return null;
            int key = mode * 100 + kind * 10 + (int)family;
            Material m;
            if (Made.TryGetValue(key, out m) && m != null) return m;
            LookWorld.Ensure();
            m = new Material(_shader);
            m.name = "Look road " + (mode == 0 ? ((RoadKind)Mathf.Min(kind, 4)).ToString() : mode == 1 ? "junction" : "crossing") + " " + family;
            m.SetTexture("_BaseMap", LookMats.Map(Scan, "C"));
            m.SetTexture("_BumpMap", LookMats.Map(Scan, "N"));
            m.SetTexture("_MaskMap", LookMats.Map(Scan, "M"));
            Texture2D sand = LookMats.Map(Sand, "C");
            m.SetTexture("_EarthMap", sand != null ? sand : Texture2D.whiteTexture);
            // Pale worn stone, the masonry of the canal bridge: the scan (half greyed in the shader) times this tint.
            m.SetColor("_BaseColor", new Color(0.74f / 0.622f, 0.69f / 0.566f, 0.60f / 0.486f, 1f));
            m.SetColor("_Earth", sand != null ? new Color(0.62f / 0.572f, 0.52f / 0.434f, 0.38f / 0.299f, 1f) : new Color(0.62f, 0.52f, 0.38f, 1f));
            m.SetColor("_Family", LookRoadStoneRules.Crystal(family));
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Kind", kind);
            m.SetFloat("_HalfWidth", -1f);
            m.SetFloat("_CrossWidth", LookRoadStoneRules.CrossingDepth);
            bool rural = mode == 0 && kind == 4;
            m.SetFloat("_Moss", rural ? 0.7f : 0.3f);
            m.SetFloat("_Grime", rural ? 0.2f : 0.3f);
            m.SetFloat("_Puddle", rural ? 0.6f : 0.8f);
            m.enableInstancing = true;
            LookMats.Whole(m);
            Made[key] = m;
            return m;
        }

        /// <summary>
        /// One piece of road between p0 and p1 (points on the middle line), from across metres o0 to o1. The uv carries
        /// metres across and metres along, which is all the shader needs.
        /// </summary>
        public static void Strip(MeshBuilder mb, Vector3 p0, Vector3 p1, Vector3 right, float o0, float o1, float y)
        {
            Vector3 dir = (p1 - p0).normalized;
            float s0 = Vector3.Dot(p0, dir), s1 = Vector3.Dot(p1, dir);
            Quad(mb, p0 + right * o0, p1 + right * o0, p1 + right * o1, p0 + right * o1, y,
                new Vector2(o0, s0), new Vector2(o0, s1), new Vector2(o1, s1), new Vector2(o1, s0));
        }

        /// <summary>The square of a junction; its uv carries metres from the middle and, riding on top, the half sizes.</summary>
        public static void Square(MeshBuilder mb, Vector3 mid, float halfX, float halfZ, float y)
        {
            float u0 = LookRoadStoneRules.Pack(-halfX, halfX), u1 = LookRoadStoneRules.Pack(halfX, halfX);
            float v0 = LookRoadStoneRules.Pack(-halfZ, halfZ), v1 = LookRoadStoneRules.Pack(halfZ, halfZ);
            Quad(mb, mid + new Vector3(-halfX, 0f, -halfZ), mid + new Vector3(-halfX, 0f, halfZ), mid + new Vector3(halfX, 0f, halfZ), mid + new Vector3(halfX, 0f, -halfZ), y,
                new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
        }

        /// <summary>A crossing band from c0 to c1 (points on the middle line), half the road wide each way.</summary>
        public static void Band(MeshBuilder mb, Vector3 c0, Vector3 c1, Vector3 right, float halfWidth, float y)
        {
            float depth = Vector3.Distance(c0, c1);
            Quad(mb, c0 - right * halfWidth, c1 - right * halfWidth, c1 + right * halfWidth, c0 + right * halfWidth, y,
                new Vector2(-halfWidth, 0f), new Vector2(-halfWidth, depth), new Vector2(halfWidth, depth), new Vector2(halfWidth, 0f));
        }

        private static void Quad(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float y, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            a.y = b.y = c.y = d.y = y;
            // The game draws one side only: the face must look up whichever way the road runs.
            if (Vector3.Cross(b - a, d - a).y > 0f) mb.Quad(0, a, b, c, d, Vector3.up, ua, ub, uc, ud);
            else mb.Quad(0, a, d, c, b, Vector3.up, ua, ud, uc, ub);
        }

        /// <summary>
        /// Puts the player on a road at once: 0 a street, 1 a junction, 2 a bridge, 3 a country road (the nearest of each to
        /// where he stands). Returns the place, or zero when the city has none.
        /// </summary>
        public static Vector3 DebugGo(int n)
        {
            CityLayout layout = Game.Layout;
            if (layout == null || Game.Player == null) return Vector3.zero;
            Vector3 from = Game.Player.transform.position, best = Vector3.zero;
            float bestD = float.MaxValue, yaw = 0f;
            if (n == 1)
            {
                foreach (RoadNode node in layout.Nodes)
                {
                    float d = MathUtil.FlatSqrDistance(node.Pos, from);
                    if (node.Edges.Count < 3 || d >= bestD || d < 9f) continue;
                    bestD = d; best = node.Pos + new Vector3(0f, 0f, -node.HalfZ - 6f);
                }
            }
            else
            {
                foreach (RoadEdge e in layout.Edges)
                {
                    bool fits = n == 2 ? e.HasBridge : n == 3 ? e.Kind == RoadKind.Rural : e.Kind == RoadKind.Street && !e.HasBridge;
                    if (!fits) continue;
                    Vector3 a = layout.Nodes[e.A].Pos, b = layout.Nodes[e.B].Pos, mid = Vector3.Lerp(a, b, n == 2 ? 0.2f : 0.5f);
                    float d = MathUtil.FlatSqrDistance(mid, from);
                    if (d >= bestD || d < 9f) continue;
                    Vector3 dir = MathUtil.Flat(b - a).normalized;
                    bestD = d; best = mid + MathUtil.RightOf(dir) * (e.LaneWidth * 0.5f); yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                }
            }
            if (bestD == float.MaxValue) return Vector3.zero;
            best.y = 0.2f;
            Game.Player.Teleport(best, yaw);
            return best;
        }
    }
}
