using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>A place to stand and the way to look, to see one landmark whole.</summary>
    public struct LandmarkView
    {
        /// <summary>False when the landmark was not built (the numbers then point at its wished place).</summary>
        public bool Ok;
        public Vector3 Stand, Look;
        public float Yaw;
    }

    /// <summary>
    /// The seven giant crystal landmarks, one in every land, seen from far away: Dawnneedle, Emberbloom, Hollow Tusk,
    /// Stormcomb, Prism Gate, Skyroot and Rime Crown. Each is one Blender part (Resources/Look/Kit/landmark_*) in two levels
    /// of detail, drawn with the crystal material in the colour of its family, on a rock foot with one collider. At night a
    /// soft glow lies round the foot and a thin beam stands over it; by day the dark crystal and its bright edges carry it.
    /// No real light. A landmark further away than half the view distance is drawn smaller and nearer on the same line of
    /// sight, so the haze floor and the far plane do not swallow it.
    /// </summary>
    [DefaultExecutionOrder(9000)]
    public sealed class LookLandmarks : MonoBehaviour
    {
        private sealed class One
        {
            public LandmarkSpec Spec;
            public Vector3 At;
            public Transform Visual;
            public MeshFilter Filter;
            public MeshRenderer Model, Glow;
            public LookPart Part;
            public Material Crystal, GlowMat;
            public Color Heart, GlowColor;
            public int Level;
            public float Pull = 1f;
            public bool Shadow;
        }

        private static LookLandmarks _self;
        private static readonly Vector3[] _at = new Vector3[LandmarkRules.Count];
        private static readonly One[] _ones = new One[LandmarkRules.Count];
        private static bool _ready;
        private static readonly int HeartId = Shader.PropertyToID("_HeartColor");

        private CityLayout _layout;
        private List<Vector3> _reserved;
        private bool _waiting;
        private float _night = -1f;

        /// <summary>Set false to draw far landmarks at their true distance (they then fade in the haze and end at the far plane).</summary>
        public static bool PullFar = true;

        /// <summary>True once the landmarks stand, or once it is certain that none will (other planners may wait for this).</summary>
        public static bool Ready { get { return _ready; } }

        public static void ResetStatics()
        {
            _self = null;
            _ready = false;
            PullFar = true;
            for (int i = 0; i < LandmarkRules.Count; i++) { _at[i] = Vector3.zero; _ones[i] = null; }
        }

        /// <summary>The foot of the landmark of a land (0 to 6), or zero when it was not built.</summary>
        public static Vector3 At(int land) { return land >= 0 && land < LandmarkRules.Count ? _at[land] : Vector3.zero; }

        /// <summary>The crystal family of the land a point lies in.</summary>
        public static WarFamily Family(Vector3 p) { return LandmarkRules.FamilyAt(p.x, p.z); }

        /// <summary>Adds every built landmark to a list of places that other planners keep off.</summary>
        public static void Reserve(IList<WildsLayout.Reserved> keep)
        {
            if (keep == null) return;
            for (int i = 0; i < LandmarkRules.Count; i++)
                if (_ones[i] != null) keep.Add(new WildsLayout.Reserved(_at[i], _ones[i].Spec.Room + 6f));
        }

        /// <summary>
        /// Builds the seven landmarks once (safe to call again). reserved: places they must keep off, such as the hidden
        /// places. While the wilds are still being planned the building waits, at most a minute.
        /// </summary>
        public static void Build(CityLayout layout, IList<Vector3> reserved)
        {
            if (_self != null) return;
            if (layout == null || !LookKit.On)
            {
                Log.Info("Landmarks: none built (" + (layout == null ? "no city layout" : "the look is off") + ")");
                _ready = true;
                return;
            }
            GameObject go = new GameObject("Landmarks");
            _self = go.AddComponent<LookLandmarks>();
            _self._layout = layout;
            _self._reserved = reserved != null ? new List<Vector3>(reserved) : new List<Vector3>();
            _self._waiting = true;
            _self.TryPlace();
        }

        private void TryPlace()
        {
            if (!_waiting) return;
            if (Game.Wilds != null && !Game.Wilds.LandmarksReady && Time.timeSinceLevelLoad < 60f) return;
            _waiting = false;
            try { Place(); }
            catch (Exception e) { Log.Exception("Landmarks: building", e); }
            _ready = true;
        }

        private void Place()
        {
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved>();
            try
            {
                Vector3 p;
                if (Game.Strongholds != null)
                    foreach (string id in new[] { "hearthspire", "galehook", "sunscar" })
                        if (Game.Strongholds.TryGetVisualAnchor(id, out p)) keep.Add(new WildsLayout.Reserved(p, 110f));
                if (Game.Territories != null) foreach (Vector3 at in Game.Territories.PlacedOrigins()) keep.Add(new WildsLayout.Reserved(at, 75f));
                foreach (LootChestSite s in LootWorldLayout.Chests(_layout, Game.Seed)) keep.Add(new WildsLayout.Reserved(s.Pos, 5f));
            }
            catch (Exception e) { Log.Exception("Landmarks: reserved places", e); }
            // Doors, quest givers and everything else a player can use.
            foreach (Interactable it in Interactable.All) if (it != null) keep.Add(new WildsLayout.Reserved(it.transform.position, 8f));
            WildsLayout.Grid taken = LookRoadPlan.Taken(_layout, wilds, keep), places = LandmarkRules.Places(_layout, wilds, keep);
            int built = 0;
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec spec = LandmarkRules.Get(i);
                float room = spec.Room;
                Vector3 at;
                if (!LandmarkRules.Snap(spec.Target, q => LandmarkRules.Free(_layout, taken, places, _reserved, q, room), out at))
                {
                    Log.Warn("Landmark " + spec.Name + ": no free ground within " + LandmarkRules.Reach + " m of " + spec.Target.x + ", " + spec.Target.z + ", not built");
                    continue;
                }
                try
                {
                    if (!Raise(i, spec, at, wilds)) continue;
                    built++;
                }
                catch (Exception e) { Log.Exception("Landmark " + spec.Name, e); }
            }
            Log.Info("Landmarks built: " + built + " of " + LandmarkRules.Count);
        }

        /// <summary>Stands one landmark on its ground: model, materials, collider, glow and beam.</summary>
        private bool Raise(int land, LandmarkSpec spec, Vector3 at, WildsPlan wilds)
        {
            LookPart part = LookKit.Get(spec.Part);
            if (part == null || part.Levels == null || part.Levels.Length == 0) return false;
            Material crystal = Crystal(land, spec);
            if (crystal == null) return false;
            float yaw = LandmarkRules.Yaw(spec, at);
            Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
            // The foot goes 3 m under its own zero, so it stands on the lowest ground under it and the rest is buried.
            float low = LookRoadPlan.GroundAt(_layout, wilds, at), high = low;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                float h = LookRoadPlan.GroundAt(_layout, wilds, at + turn * new Vector3(Mathf.Cos(a) * spec.FootX, 0f, Mathf.Sin(a) * spec.FootZ));
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
            at.y = low;

            GameObject root = new GameObject("Landmark " + spec.Name);
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(at, turn);
            root.layer = Layers.World;
            if (spec.Flat || spec.FootX != spec.FootZ)
            {
                BoxCollider box = root.AddComponent<BoxCollider>();
                box.size = new Vector3(spec.FootX * 1.7f, 14f, spec.FootZ * 1.5f);
                box.center = new Vector3(0f, 4f, 0f);
            }
            else
            {
                CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = spec.FootX * 0.72f;
                capsule.height = Mathf.Max(capsule.radius * 2f, spec.Height * 0.35f);
                capsule.center = new Vector3(0f, capsule.height * 0.5f - 3f, 0f);
                capsule.direction = 1;
            }

            One one = new One { Spec = spec, At = at, Part = part, Crystal = crystal, Level = part.Levels.Length > 1 ? 1 : 0 };
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            one.Visual = visual.transform;
            GameObject model = new GameObject("Model");
            model.transform.SetParent(visual.transform, false);
            model.transform.localScale = Vector3.one * spec.Height;
            one.Filter = model.AddComponent<MeshFilter>();
            one.Filter.sharedMesh = part.Levels[one.Level];
            one.Model = model.AddComponent<MeshRenderer>();
            string[] slots = part.Slots[one.Level];
            Material[] mats = new Material[slots.Length];
            string style = RockStyle(land);
            for (int s = 0; s < slots.Length; s++) mats[s] = slots[s] == "crystal" ? crystal : LookKit.Surface(spec.Part, slots[s], style);
            one.Model.sharedMaterials = mats;
            one.Model.shadowCastingMode = ShadowCastingMode.Off;
            one.Model.receiveShadows = true;

            Color tint = BattleFx.Tint(spec.Family);
            one.GlowColor = new Color(tint.r, tint.g, tint.b, 1f);
            one.GlowMat = Mats.Additive("Landmark glow " + spec.Name, one.GlowColor, Tex.SoftDot());
            if (one.GlowMat != null)
            {
                // The material's own start colour carries the pipeline's gain; the night share scales it later.
                one.GlowColor = one.GlowMat.color;
                GameObject glow = new GameObject("Glow");
                glow.transform.SetParent(visual.transform, false);
                glow.AddComponent<MeshFilter>().sharedMesh = GlowMesh(land, spec, high - low + 0.15f);
                one.Glow = glow.AddComponent<MeshRenderer>();
                one.Glow.sharedMaterial = one.GlowMat;
                one.Glow.shadowCastingMode = ShadowCastingMode.Off;
                one.Glow.receiveShadows = false;
                one.Glow.enabled = false;
            }
            one.Heart = crystal.GetColor(HeartId);
            _ones[land] = one;
            _at[land] = at;
            _night = -1f;
            return true;
        }

        // ------------------------------------------------------------------ colour

        private static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        private static string RockStyle(int land)
        {
            switch (land)
            {
                case 1: case 5: return "ember";
                case 2: return "void";
                case 3: return "storm";
                case 6: return "ice";
                default: return "glass";
            }
        }

        /// <summary>
        /// The crystal of one landmark: a dark, strong body colour that reads against a bright sky, light held in the heart,
        /// and a night glow whose strongest channel stays under white (0.24 of the inner light times one plus the night gain).
        /// </summary>
        private static Material Crystal(int land, LandmarkSpec spec)
        {
            Color body, deep, glow, heart, hot, arc = C(0.8f, 2.0f, 2.4f);
            Vector4 shape;
            float cloudy, night;
            switch (land)
            {
                case 0: body = C(0.13f, 0.34f, 0.62f); deep = C(0.015f, 0.06f, 0.16f); glow = C(0.20f, 0.50f, 0.95f); cloudy = 0.10f; heart = C(0.18f, 0.42f, 0.80f); hot = C(0.35f, 0.60f, 0.90f); shape = new Vector4(0.46f, 0.13f, 0.35f, 0.3f); night = 2.2f; break;
                case 1: body = C(0.44f, 0.04f, 0.02f); deep = C(0.07f, 0.005f, 0.006f); glow = C(0.95f, 0.30f, 0.04f); cloudy = 0.05f; heart = C(1.3f, 0.34f, 0.03f); hot = C(1.6f, 0.80f, 0.14f); shape = new Vector4(0.20f, 0.24f, 0.9f, 1f); night = 1.8f; break;
                case 2: body = C(0.07f, 0.03f, 0.14f); deep = C(0.008f, 0.004f, 0.016f); glow = C(0.20f, 0.06f, 0.40f); cloudy = 0f; heart = C(0.36f, 0.06f, 0.95f); hot = C(0.8f, 0.3f, 1.6f); shape = new Vector4(0.5f, 0.34f, 1.3f, 0.6f); night = 0.35f; break;
                case 3: body = C(0.04f, 0.40f, 0.40f); deep = C(0.01f, 0.12f, 0.14f); glow = C(0.10f, 0.75f, 0.80f); cloudy = 0.35f; heart = C(0.03f, 0.36f, 0.38f); hot = C(0.05f, 0.30f, 0.34f); shape = new Vector4(0.35f, 0.40f, 0f, 0.4f); night = 2.0f; break;
                case 4: body = C(0.24f, 0.26f, 0.66f); deep = C(0.03f, 0.03f, 0.18f); glow = C(0.35f, 0.40f, 0.95f); cloudy = 0.08f; heart = C(0.16f, 0.20f, 0.55f); hot = C(0.30f, 0.40f, 0.80f); shape = new Vector4(0.5f, 0.55f, 0.3f, 0.2f); night = 2.0f; break;
                case 5: body = C(0.52f, 0.22f, 0.03f); deep = C(0.10f, 0.03f, 0.004f); glow = C(0.95f, 0.50f, 0.06f); cloudy = 0.08f; heart = C(1.1f, 0.50f, 0.05f); hot = C(1.4f, 0.90f, 0.20f); shape = new Vector4(0.74f, 0.34f, 0.5f, 0.6f); night = 1.8f; break;
                default: body = C(0.16f, 0.40f, 0.56f); deep = C(0.03f, 0.10f, 0.18f); glow = C(0.70f, 0.85f, 0.95f); cloudy = 0.5f; heart = C(0.12f, 0.20f, 0.26f); hot = C(0.10f, 0.14f, 0.18f); shape = new Vector4(0.5f, 0.40f, 0.3f, 0f); night = 1.6f; break;
            }
            Material m = LookMats.Crystal("Look landmark " + spec.Name, body, deep, glow, cloudy);
            if (m == null) return null;
            m.SetColor(HeartId, heart);
            m.SetColor("_HotColor", hot);
            m.SetVector("_Heart", shape);
            m.SetColor("_ArcColor", arc);
            m.SetFloat("_NightGlow", night);
            // Growth bands as wide as a house, so the giant does not look like a small crystal seen close.
            m.SetFloat("_Scale", spec.Height * 0.07f);
            m.SetFloat("_Kit", 1f);
            return m;
        }

        // ------------------------------------------------------------------ glow and beam

        /// <summary>
        /// One mesh for the night: a soft pool of light round the foot, a thin beam over the top (none over the Hollow
        /// Tusk, which stays dark) and, for the Prism Gate, a line of all colours through the ring.
        /// </summary>
        private static Mesh GlowMesh(int land, LandmarkSpec spec, float lift)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            Color tint = Color.white;
            float pool = land == 2 ? 0.22f : 0.34f, r = spec.Room * 2.3f;
            Quad(v, uv, c, t, new Vector3(-r, lift, -r), new Vector3(r, lift, -r), new Vector3(r, lift, r), new Vector3(-r, lift, r), new Vector2(0f, 0f), new Vector2(1f, 1f), Fade(tint, pool), Fade(tint, pool));
            float beam = land == 0 ? 0.75f : land == 2 ? 0f : 0.42f;
            if (beam > 0f)
            {
                float y0 = spec.Height * 0.92f, y1 = spec.Height + 380f, w = 2.4f;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 side = k == 0 ? Vector3.right * w : Vector3.forward * w;
                    // The middle row of the soft dot: bright in the middle of the beam, nothing at its sides.
                    Quad(v, uv, c, t, new Vector3(0f, y0, 0f) - side, new Vector3(0f, y0, 0f) + side, new Vector3(0f, y1, 0f) + side, new Vector3(0f, y1, 0f) - side, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Fade(tint, beam), Fade(tint, 0f));
                }
            }
            if (land == 4)
            {
                const int parts = 6;
                float reach = 75f, w = 3f;
                for (int k = 0; k < parts; k++)
                {
                    float z0 = Mathf.Lerp(-reach, reach, k / (float)parts), z1 = Mathf.Lerp(-reach, reach, (k + 1) / (float)parts);
                    Color a = Rainbow(k / (float)parts), b = Rainbow((k + 1) / (float)parts);
                    a.a = 0.5f * Mathf.Sin(Mathf.PI * k / parts);
                    b.a = 0.5f * Mathf.Sin(Mathf.PI * (k + 1) / parts);
                    Quad(v, uv, c, t, new Vector3(-w, lift + 0.05f, z0), new Vector3(w, lift + 0.05f, z0), new Vector3(w, lift + 0.05f, z1), new Vector3(-w, lift + 0.05f, z1), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), a, b);
                }
            }
            Mesh mesh = new Mesh { name = "Landmark glow " + spec.Name };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Color Fade(Color c, float a) { c.a = a; return c; }

        private static Color Rainbow(float k)
        {
            Color c = Color.HSVToRGB(Mathf.Lerp(0f, 0.78f, k), 0.75f, 1f);
            return c;
        }

        /// <summary>A quad seen from both sides; the first two corners take the first colour, the last two the second.</summary>
        private static void Quad(List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector2 uv0, Vector2 uv1, Color first, Color second)
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            bool flat = Mathf.Approximately(uv0.y, uv1.y);
            uv.Add(new Vector2(uv0.x, uv0.y)); uv.Add(new Vector2(uv1.x, uv0.y)); uv.Add(new Vector2(uv1.x, flat ? uv0.y : uv1.y)); uv.Add(new Vector2(uv0.x, flat ? uv0.y : uv1.y));
            c.Add(first); c.Add(first); c.Add(second); c.Add(second);
            t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n); t.Add(n + 3); t.Add(n + 2);
            t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
        }

        // ------------------------------------------------------------------ every frame (a few numbers, no garbage)

        private void LateUpdate()
        {
            if (_waiting) { TryPlace(); return; }
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float view = Settings.ViewDistance;
            float night = Game.Atmo != null ? Mathf.Clamp01(Game.Atmo.NightFactor) : 0f;
            bool relight = Mathf.Abs(night - _night) > 0.02f;
            if (relight) _night = night;
            // The lights come on at dusk; by day nothing is added to the picture.
            float lit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, night));
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                One one = _ones[i];
                if (one == null || one.Visual == null) continue;
                float dx = one.At.x - eye.x, dz = one.At.z - eye.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                int level = Mathf.Min(LandmarkRules.Level(d, one.Level), one.Part.Levels.Length - 1);
                if (level != one.Level)
                {
                    one.Level = level;
                    one.Filter.sharedMesh = one.Part.Levels[level];
                }
                bool shadow = level == 0 && d < 260f;
                if (shadow != one.Shadow)
                {
                    one.Shadow = shadow;
                    one.Model.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                float pull = PullFar ? LandmarkRules.Pull(d, view) : 1f;
                if (pull < 1f)
                {
                    one.Visual.position = eye + (one.At - eye) * pull;
                    one.Visual.localScale = new Vector3(pull, pull, pull);
                    one.Pull = pull;
                }
                else if (one.Pull < 1f)
                {
                    one.Visual.localPosition = Vector3.zero;
                    one.Visual.localScale = Vector3.one;
                    one.Pull = 1f;
                }
                if (!relight) continue;
                one.Crystal.SetColor(HeartId, Dim(one.Heart, Mathf.Lerp(0.45f, 1f, night)));
                if (one.Glow == null) continue;
                one.Glow.enabled = lit > 0.01f;
                one.GlowMat.color = Dim(one.GlowColor, lit);
            }
        }

        private static Color Dim(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// A good place to stand and the way to look to see the landmark of a land whole, on the side of the map's middle.
        /// Jump there with: LandmarkView v = LookLandmarks.DebugGo(0); then move the player to v.Stand and turn him to v.Yaw.
        /// </summary>
        public static LandmarkView DebugGo(int land)
        {
            LandmarkSpec spec = LandmarkRules.Get(land);
            land = Mathf.Clamp(land, 0, LandmarkRules.Count - 1);
            LandmarkView view = new LandmarkView { Ok = _ones[land] != null };
            Vector3 at = view.Ok ? _at[land] : spec.Target;
            CityLayout layout = Game.Layout;
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            Vector3 stand = LandmarkRules.ViewSpot(spec, at, 0f);
            float[] turns = { 0f, 0.5f, -0.5f, 1f, -1f, 1.6f, -1.6f, 2.4f, -2.4f, Mathf.PI };
            for (int k = 0; k < turns.Length; k++)
            {
                Vector3 p = LandmarkRules.ViewSpot(spec, at, turns[k]);
                if (layout != null && (layout.IsInsideBuilding(p, 3f) || Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > WildsLayout.Outer)) continue;
                stand = p;
                break;
            }
            stand.y = (layout != null ? LookRoadPlan.GroundAt(layout, wilds, stand) : 0f) + 1.7f;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(stand.x, stand.y + 120f, stand.z), Vector3.down, out hit, 300f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) stand.y = hit.point.y + 1.7f;
            Vector3 aim = new Vector3(at.x, at.y + spec.Height * 0.45f, at.z) - stand;
            view.Stand = stand;
            view.Look = aim.normalized;
            view.Yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            return view;
        }
    }
}
