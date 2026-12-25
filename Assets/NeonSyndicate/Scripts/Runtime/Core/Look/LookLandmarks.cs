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
            public Transform GlowTurn;
            public LookPart Part;
            public Material Crystal, GlowMat;
            public int Level;
            public float Pull = 1f;
            public bool Shadow;
        }

        private static LookLandmarks _self;
        private static readonly Vector3[] _at = new Vector3[LandmarkRules.Count];
        private static readonly One[] _ones = new One[LandmarkRules.Count];
        private static bool _ready;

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
            LookStripField.ResetStatics();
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
            WorldObjects.Reserve(keep);
            WildsLayout.Grid taken = LookRoadPlan.Taken(_layout, wilds, keep), places = LandmarkRules.Places(_layout, wilds, keep);
            int built = 0;
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec spec = LandmarkRules.Get(i);
                Vector3 at = spec.Target;
                bool found = false;
                // A wide foot may find no free round of its full room: then the tightest one that still clears doors and roads.
                for (float r = spec.Room; !found && r >= spec.Room * LandmarkRules.TightRoom; r -= 3f)
                {
                    float room = r;
                    found = LandmarkRules.Snap(spec.Target, q => LandmarkRules.Free(_layout, taken, places, _reserved, q, room), out at);
                    if (found && r < spec.Room) Log.Info("Landmark " + spec.Name + " stands in a room of " + r + " m, it asked for " + spec.Room);
                }
                if (!found)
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
            // The Strip field leads from the road to the Emberbloom, so it is planned once the Emberbloom stands.
            try { LookStripField.Build(_layout, wilds, places, _ones[1] != null ? _at[1] : LandmarkRules.Get(1).Target, LandmarkRules.Get(1).Room); }
            catch (Exception e) { Log.Exception("Strip field", e); }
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

            one.GlowMat = GlowMaterial(land, spec);
            if (one.GlowMat != null)
            {
                GameObject glow = new GameObject("Glow");
                glow.transform.SetParent(visual.transform, false);
                glow.AddComponent<MeshFilter>().sharedMesh = GlowMesh(land, spec, high - low + 0.2f);
                one.GlowTurn = glow.transform;
                one.Glow = glow.AddComponent<MeshRenderer>();
                one.Glow.sharedMaterial = one.GlowMat;
                one.Glow.shadowCastingMode = ShadowCastingMode.Off;
                one.Glow.receiveShadows = false;
                one.Glow.enabled = false;
            }
            _ones[land] = one;
            _at[land] = at;
            _night = -1f;
            return true;
        }

        // ------------------------------------------------------------------ colour

        private static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        /// <summary>The rock style of the foot, by the family of the land.</summary>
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

        /// <summary>The look of one landmark (the proof pictures in tools/look/blender/kit_landmarks.py mirror this table).</summary>
        private struct Look
        {
            public Color Body, Deep, Glow, Rim;
            public float CoreHeight, CoreReach;
        }

        private static Look LookOf(int land)
        {
            switch (land)
            {
                case 0: return new Look { Body = C(0.10f, 0.26f, 0.66f), Deep = C(0.02f, 0.05f, 0.16f), Glow = C(0.25f, 0.55f, 1.0f), Rim = C(0.55f, 0.75f, 1f), CoreHeight = 0.62f, CoreReach = 0.42f };
                case 1: return new Look { Body = C(0.62f, 0.10f, 0.04f), Deep = C(0.10f, 0.01f, 0.01f), Glow = C(1.0f, 0.32f, 0.06f), Rim = C(1f, 0.50f, 0.20f), CoreHeight = 0.30f, CoreReach = 0.40f };
                case 2: return new Look { Body = C(0.30f, 0.10f, 0.52f), Deep = C(0.03f, 0.01f, 0.08f), Glow = C(0.62f, 0.18f, 1.0f), Rim = C(0.80f, 0.45f, 1f), CoreHeight = 0.50f, CoreReach = 0.45f };
                case 3: return new Look { Body = C(0.06f, 0.42f, 0.44f), Deep = C(0.01f, 0.07f, 0.10f), Glow = C(0.12f, 0.85f, 0.90f), Rim = C(0.50f, 1f, 0.95f), CoreHeight = 0.40f, CoreReach = 0.45f };
                case 4: return new Look { Body = C(0.20f, 0.22f, 0.70f), Deep = C(0.04f, 0.04f, 0.18f), Glow = C(0.45f, 0.50f, 1.0f), Rim = C(0.70f, 0.75f, 1f), CoreHeight = 0.50f, CoreReach = 0.50f };
                case 5: return new Look { Body = C(0.70f, 0.36f, 0.05f), Deep = C(0.12f, 0.04f, 0.01f), Glow = C(1.0f, 0.55f, 0.08f), Rim = C(1f, 0.75f, 0.30f), CoreHeight = 0.72f, CoreReach = 0.35f };
                default: return new Look { Body = C(0.34f, 0.62f, 0.78f), Deep = C(0.04f, 0.10f, 0.18f), Glow = C(0.45f, 0.85f, 1.0f), Rim = C(0.80f, 0.95f, 1f), CoreHeight = 0.45f, CoreReach = 0.50f };
            }
        }

        /// <summary>
        /// The crystal of one landmark, drawn by its own shader (Look Landmark): a dark strong body with big facets, growth
        /// lines and inner fractures sized for a hundred metres, and at night light only in the clefts round the core, in the
        /// fractures, along edges and at the tips. No colour channel of that light goes over 1.5.
        /// </summary>
        private static Material Crystal(int land, LandmarkSpec spec)
        {
            if (!LookMats.On) return null;
            // The Stormcomb is one honeycomb with skins across its cells and the Rime Crown is cased in snow: both keep their own shader.
            if (land != 3 && land != 6)
            {
                Material own = Giant(land, spec);
                if (own != null) return own;
            }
            Shader shader = LookMats.LoadShader("LookLandmark", "NeonSyndicate/Look Landmark");
            if (shader == null) return null;
            LookWorld.Ensure();
            Look look = LookOf(land);
            Material m = new Material(shader);
            m.name = "Look landmark " + spec.Name;
            m.SetColor("_BaseColor", look.Body);
            m.SetColor("_DeepColor", look.Deep);
            m.SetColor("_GlowColor", look.Glow);
            m.SetColor("_RimColor", look.Rim);
            m.SetColor("_CrustColor", land == 6 ? C(0.46f, 0.50f, 0.56f) : land == 2 ? C(0.26f, 0.15f, 0.11f) : C(0.21f, 0.19f, 0.17f));
            m.SetColor("_ArcColor", C(0.5f, 1.4f, 1.5f));
            m.SetVector("_Heart", new Vector4(look.CoreHeight, look.CoreReach, 1f, land == 6 ? 0f : 0.6f));
            m.SetFloat("_Crust", spec.Height * 0.10f);
            m.SetFloat("_Smoothness", land == 6 ? 0.50f : 0.62f);
            m.SetFloat("_Kit", 1f);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>
        /// Most giants are the grown crystal of the small ones, only larger: facets sized for their height, and light where the
        /// family keeps it. Ember has veins of fire in its lowest third, Void a violet glow low in the claws and in the stone
        /// that floats between them. Glass is a deep blue here, because the pale glass of the small ones hardly shows against the
        /// sky, and its light follows the cracks: high in the needle, low in the gate.
        /// </summary>
        private static Material Giant(int land, LandmarkSpec spec)
        {
            Material family = LookMats.FamilyCrystal(spec.Family == WarFamily.Ember ? "ember" : spec.Family == WarFamily.Void ? "void" : "glass");
            if (family == null) return null;
            Material m = new Material(family) { name = "Look landmark " + spec.Name };
            m.SetFloat("_Kit", 1f);
            m.SetFloat("_Joined", 1f);
            m.SetFloat("_Scale", spec.Height * 0.35f);
            if (spec.Family == WarFamily.Glass)
            {
                bool needle = land == 0;
                m.SetColor("_BaseColor", needle ? C(0.44f, 0.65f, 0.85f) : C(0.58f, 0.76f, 0.91f));
                if (needle) m.SetColor("_DeepColor", C(0.15f, 0.31f, 0.53f));
                m.SetColor("_HeartColor", needle ? C(0.05f, 0.22f, 0.52f) : C(0.05f, 0.20f, 0.46f));
                m.SetColor("_HotColor", needle ? C(0.14f, 0.42f, 0.75f) : C(0.12f, 0.36f, 0.62f));
                m.SetFloat("_Hue", needle ? 0.75f : 0.6f);
                if (needle) m.SetFloat("_Deep", 0.6f);
                m.SetVector("_Heart", needle ? new Vector4(0.62f, 0.16f, 0.55f, 0.3f) : new Vector4(0.30f, 0.10f, 0.55f, 0.3f));
            }
            else m.SetVector("_Heart", spec.Family == WarFamily.Ember ? new Vector4(0f, 0.11f, 0.6f, 1f) : new Vector4(0.05f, 0.08f, 0.55f, 0.7f));
            m.enableInstancing = true;
            return m;
        }

        // ------------------------------------------------------------------ the light at night

        /// <summary>The material of the pool and the beam: laid over the picture in the landmark's colour, never plain added light.</summary>
        private static Material GlowMaterial(int land, LandmarkSpec spec)
        {
            Shader shader = LookMats.LoadShader("LookLandmarkGlow", "NeonSyndicate/Look Landmark Glow");
            if (shader == null) return null;
            Material m = new Material(shader);
            m.name = "Landmark glow " + spec.Name;
            m.SetColor("_BaseColor", LookOf(land).Glow);
            m.SetFloat("_Strength", land == 2 ? 0.7f : 1f);
            m.SetFloat("_Cover", 0.45f);
            return m;
        }

        /// <summary>
        /// One mesh for the night. A round soft pool lying on the ground, a low haze standing in it (it ends at the ground, so
        /// no line shows where it meets it) and a wide faint beam that starts inside the tip and widens as it fades. The haze and
        /// the beam lie in one upright plane that LateUpdate turns to the eye. Texture coordinates are a soft round spot.
        /// </summary>
        private static Mesh GlowMesh(int land, LandmarkSpec spec, float lift)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            float r = spec.Room * 2.6f, h = spec.Height;
            Spot(v, uv, c, t, new Vector3(-r, lift, -r), new Vector3(2f * r, 0f, 0f), new Vector3(0f, 0f, 2f * r), 0.32f);
            Spot(v, uv, c, t, new Vector3(-r * 1.05f, 0f, 0f), new Vector3(r * 2.1f, 0f, 0f), new Vector3(0f, h * 0.52f, 0f), 0.30f);
            float y0 = h * 0.80f, y1 = h + 320f;
            for (int k = 0; k < BeamAt.Length; k++)
            {
                float y = Mathf.Lerp(y0, y1, BeamAt[k]), w = 7f + 26f * BeamAt[k];
                Color a = new Color(1f, 1f, 1f, BeamLight[k]);
                v.Add(new Vector3(-w, y, 0f)); v.Add(new Vector3(0f, y, 0f)); v.Add(new Vector3(w, y, 0f));
                uv.Add(new Vector2(0f, 0.5f)); uv.Add(new Vector2(0.5f, 0.5f)); uv.Add(new Vector2(1f, 0.5f));
                c.Add(a); c.Add(a); c.Add(a);
                if (k == 0) continue;
                int n = v.Count - 6;
                for (int j = 0; j < 2; j++)
                {
                    t.Add(n + j); t.Add(n + j + 3); t.Add(n + j + 4);
                    t.Add(n + j); t.Add(n + j + 4); t.Add(n + j + 1);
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

        // The beam along its length (0 inside the tip, 1 at its end 320 m over it): where a row lies and how strong it is.
        private static readonly float[] BeamAt = { 0f, 0.07f, 0.16f, 0.40f, 1f };
        private static readonly float[] BeamLight = { 0f, 0.50f, 0.42f, 0.16f, 0f };

        /// <summary>A quad from a corner along two sides whose texture coordinates run 0 to 1: one soft round spot.</summary>
        private static void Spot(List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t, Vector3 corner, Vector3 side, Vector3 up, float strength)
        {
            int n = v.Count;
            Color a = new Color(1f, 1f, 1f, strength);
            v.Add(corner); v.Add(corner + side); v.Add(corner + side + up); v.Add(corner + up);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
            c.Add(a); c.Add(a); c.Add(a); c.Add(a);
            t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n); t.Add(n + 3); t.Add(n + 2);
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
            // The lights come on at dusk (the glow shader fades them in with the night); by day nothing is drawn.
            bool lit = night > 0.19f;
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
                if (one.Glow == null) continue;
                if (relight) one.Glow.enabled = lit;
                // The haze and the beam stand in one plane; it turns round the upright axis to face the eye.
                if (lit && dx * dx + dz * dz > 1f) one.GlowTurn.rotation = Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up);
            }
        }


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
