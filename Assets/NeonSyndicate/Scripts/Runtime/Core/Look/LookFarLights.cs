using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The lights of the city from far away. From sixty metres on every street lamp, lit tower storey, round gable window and
    /// crown crystal is a small star with a size of at least a pixel and a half, so the city glitters at night from a roof, from
    /// the air and from the desert. All of them are one mesh and one draw call; nothing here is a real light. It also hangs a
    /// crystal of its land into the crown of every tower (parts crown_ember, crown_storm, crown_void, crown_glass) and lets it
    /// grow down through the open storeys (parts vein_ and veintip_ of the four families).
    /// </summary>
    public sealed class LookFarLights : MonoBehaviour
    {
        internal struct Star { public Vector3 At; public float Size; public Color Tone; }

        private static readonly string[] Names = { "ember", "storm", "void", "glass" };
        private static readonly int AmountId = Shader.PropertyToID("_Amount");
        private static readonly List<Star> Stars = new List<Star>(4096);
        private static readonly Material[] Skins = new Material[4], VeinSkins = new Material[4], SignSkins = new Material[4];
        private static readonly List<Matrix4x4> Storeys = new List<Matrix4x4>(16);
        private static LookFarLights _instance;
        private static bool _dirty;

        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private Mesh _mesh;
        private Material _mat;
        private float _wait;

        /// <summary>How many stars are known and how many tower crowns carry a crystal (for the reports).</summary>
        public static int Count { get { return Stars.Count; } }
        public static int Crowns { get; private set; }
        /// <summary>How many storeys have a vein of crystal in them.</summary>
        public static int Veins { get; private set; }

        /// <summary>Forgets everything (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Stars.Clear();
            Storeys.Clear();
            for (int i = 0; i < Skins.Length; i++) Skins[i] = VeinSkins[i] = SignSkins[i] = null;
            _instance = null;
            _dirty = false;
            Crowns = Veins = 0;
        }

        /// <summary>Starts the far lights (safe to call again) and takes in the street lamps of the city.</summary>
        public static void Begin(CityLayout layout)
        {
            if (_instance != null || !Application.isPlaying || !LookMats.On) return;
            _instance = new GameObject("Look far lights").AddComponent<LookFarLights>();
            if (layout == null) return;
            foreach (PropSpot p in layout.Props)
                if (p.Kind == PropKind.StreetLamp)
                {
                    Vector3 head = p.Pos + Vector3.up * 7f + MathUtil.DirFromYaw(p.Yaw) * 2.15f;
                    Note(head, LookFarLightRules.LampSize, LookFarLightRules.Warm(head));
                }
        }

        /// <summary>One light of the world: where it burns, how big it is in metres and its full colour.</summary>
        public static void Note(Vector3 at, float size, Color tone)
        {
            if (at.y > 700f || at.y < -30f) return;
            Stars.Add(new Star { At = at, Size = size, Tone = tone });
            _dirty = true;
        }

        /// <summary>Called for every kit part that LookField places: towers and round gables have lights in them.</summary>
        public static void NotePart(string part, Matrix4x4 m, Transform owner)
        {
            if (part.Length < 9 || (part[0] != 's' && part[0] != 'g')) return;
            // The open storeys of a tower come from the street up, its crown last: they wait for the crystal of the crown, and
            // the ones it does not reach get their warm lamp.
            if (part.StartsWith("spire_top", System.StringComparison.Ordinal))
            {
                float lift, size;
                int dark = TowerLookRules.CrownCrystal(part, out lift, out size) ? Mathf.Min(Crown(m, owner, lift, size), Storeys.Count) : Storeys.Count;
                for (int i = 0; i < dark; i++) Lamp(Storeys[i], true);
                Storeys.Clear();
                return;
            }
            if (part == "spire_bay") { Storeys.Add(m); return; }
            if (part == "spire_base") Storeys.Clear();
            else if (part != "gable_rose") return;
            Lamp(m, part == "spire_base");
        }

        /// <summary>The lamp of a storey or of a round gable window, where the roll of the place lights one.</summary>
        private static void Lamp(Matrix4x4 m, bool storey)
        {
            Vector3 at = m.MultiplyPoint3x4(new Vector3(0f, storey ? 0.46f : 0.5f, 0f));
            if (LookFarLightRules.Roll(at, 3) >= (storey ? LookFarLightRules.StoreyShare : LookFarLightRules.GableShare)) return;
            float size = storey ? Mathf.Clamp(((Vector3)m.GetColumn(1)).magnitude * 0.085f, 0.5f, 1.3f) : 0.6f;
            Note(at, size, LookFarLightRules.Storey(at, LandmarkRules.FamilyAt(at.x, at.z)));
        }

        /// <summary>
        /// The crystal in the crown of a tower: it hangs free between the ribs, over the old landing. Gives back the number of
        /// the lowest storey its vein reaches, or a number past all storeys when there is none.
        /// </summary>
        private static int Crown(Matrix4x4 m, Transform owner, float lift, float size)
        {
            Vector3 foot = m.GetColumn(3);
            if (foot.y > 700f || foot.y < -30f) return int.MaxValue;
            float wide = Mathf.Min(((Vector3)m.GetColumn(0)).magnitude, ((Vector3)m.GetColumn(2)).magnitude), high = ((Vector3)m.GetColumn(1)).magnitude;
            WarFamily f = LookFarLightRules.Crown(foot, LandmarkRules.FamilyAt(foot.x, foot.z));
            string name = Names[(int)f & 3];
            if (!LookKit.Has("crown_" + name)) return int.MaxValue;
            float tall = LookFarLightRules.CrownTall(wide, high) * size;
            Vector3 at = m.MultiplyPoint3x4(new Vector3(0f, lift, 0f));
            if (!LookField.Add("crown_" + name, name, Matrix4x4.TRS(at, Quaternion.AngleAxis(LookFarLightRules.Roll(foot, 13) * 360f, Vector3.up), Vector3.one * tall), owner)) return int.MaxValue;
            Crowns++;
            Note(at + Vector3.up * (tall * 0.45f), Mathf.Clamp(tall * 0.20f, 0.7f, 1.6f), LookFarLightRules.Of(f));
            return Grow(foot, name, f, owner);
        }

        /// <summary>
        /// The crystal of the crown grows down through the storeys that wait and ends in a point that hangs free. The storey on
        /// the street stays empty: people walk and drive through it.
        /// </summary>
        private static int Grow(Vector3 foot, string name, WarFamily f, Transform owner)
        {
            int n = Storeys.Count;
            if (n == 0 || !LookKit.Has("vein_" + name) || !LookKit.Has("veintip_" + name)) return int.MaxValue;
            int low = LookFarLightRules.VeinEnd(foot, n);
            for (int i = n - 1; i >= low; i--)
            {
                Matrix4x4 s = Storeys[i];
                Vector3 at = s.GetColumn(3);
                if (MathUtil.FlatDistance(at, foot) > 1f) continue;
                float wide = Mathf.Min(((Vector3)s.GetColumn(0)).magnitude, ((Vector3)s.GetColumn(2)).magnitude), high = ((Vector3)s.GetColumn(1)).magnitude;
                float turn = 60f * Mathf.Floor(LookFarLightRules.Roll(at, 19) * 6f);
                if (!LookField.Add((i == low ? "veintip_" : "vein_") + name, name, Matrix4x4.TRS(at, Quaternion.AngleAxis(turn, Vector3.up), new Vector3(wide, high, wide)), owner)) continue;
                Veins++;
                Note(at + Vector3.up * (high * 0.5f), Mathf.Clamp(wide * 0.075f, 0.7f, 1.5f), LookFarLightRules.Of(f));
            }
            return low;
        }

        /// <summary>The crystal of a crown keeps its light at night and has its heart in the middle, where it is widest (called by LookKit).</summary>
        internal static Material CrownSkin(string style) { return Skin(Skins, style, false); }

        /// <summary>The crystal of a vein: the light runs through all storeys without a break (called by LookKit).</summary>
        internal static Material VeinSkin(string style) { return Skin(VeinSkins, style, true); }

        /// <summary>The crystals of a sign in the sky: many of different size in one mesh, each with a pattern of its own size.</summary>
        internal static Material SignSkin(string style)
        {
            int i = System.Array.IndexOf(Names, style);
            if (i < 0 || SignSkins[i] != null) return i < 0 ? null : SignSkins[i];
            Material vein = VeinSkin(style);
            if (vein == null) return null;
            Material m = new Material(vein) { name = "Look sign crystal " + style };
            if (m.HasProperty("_Joined")) m.SetFloat("_Joined", 2f);
            // The light sits in the waist (the middle of the corner scale) and both ends run dark, so the shape is clear by day.
            if (m.HasProperty("_Heart")) m.SetVector("_Heart", new Vector4(0.5f, 0.17f, 0.20f, 0.8f));
            SignSkins[i] = m;
            return m;
        }

        private static Material Skin(Material[] kept, string style, bool vein)
        {
            int i = System.Array.IndexOf(Names, style);
            if (i < 0) return null;
            if (kept[i] != null) return kept[i];
            Material fight = LookMats.FightCrystal(style);
            if (fight == null) return null;
            Material m = new Material(fight) { name = (vein ? "Look tower vein " : "Look crown crystal ") + style };
            if (m.HasProperty("_Heart"))
            {
                Vector4 heart = m.GetVector("_Heart");
                m.SetVector("_Heart", new Vector4(0.45f, Mathf.Max(heart.y, vein ? 0.34f : 0.26f), vein ? Mathf.Max(heart.z, 0.35f) : heart.z, 0.8f));
                // The eye is wide open when one looks up at a tower at night: deep light only, or Ember burns to pale yellow.
                m.SetColor("_HeartColor", HeartOf(i));
                m.SetColor("_HotColor", HotOf(i));
                if (m.HasProperty("_EyeOwn")) m.SetFloat("_EyeOwn", 0.85f);
                if (vein && m.HasProperty("_Joined")) m.SetFloat("_Joined", 1f);
            }
            m.enableInstancing = true;
            kept[i] = m;
            return m;
        }

        private static Color HeartOf(int f)
        {
            return f == 0 ? new Color(1.45f, 0.17f, 0.016f, 1f) : f == 1 ? new Color(0.03f, 0.52f, 0.50f, 1f) : f == 2 ? new Color(0.42f, 0.07f, 1.10f, 1f) : new Color(0.08f, 0.30f, 0.62f, 1f);
        }

        private static Color HotOf(int f)
        {
            return f == 0 ? new Color(1.60f, 0.42f, 0.05f) : f == 1 ? new Color(0.10f, 0.60f, 0.56f) : f == 2 ? new Color(0.70f, 0.22f, 1.50f) : new Color(0.16f, 0.42f, 0.70f);
        }

        private void Awake()
        {
            Shader shader = LookMats.LoadShader("LookFarLight", "NeonSyndicate/Look Far Light");
            _filter = gameObject.AddComponent<MeshFilter>();
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (shader != null) _renderer.sharedMaterial = _mat = new Material(shader) { name = "Look far light" };
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
            if (_instance != this) return;
            // The world leaves with its scene; the next one tells its own lights.
            _instance = null;
            Stars.Clear();
            Storeys.Clear();
            Crowns = Veins = 0;
            _dirty = false;
        }

        private void LateUpdate()
        {
            if (_mat == null) return;
            if (_dirty)
            {
                // The world is still being built: gather until nothing new came for a moment, then make the mesh once.
                _dirty = false;
                _wait = 1.5f;
            }
            else if (_wait > 0f)
            {
                _wait -= Time.unscaledDeltaTime;
                if (_wait <= 0f) Build();
            }
            Camera cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam : Camera.main;
            float height = cam != null ? cam.transform.position.y : 0f;
            // Rooms far above the street and the halls below it do not see the city.
            float amount = _mesh == null || height > 900f || height < -20f ? 0f : LookFarLightRules.Amount(Game.Atmo != null ? Game.Atmo.NightFactor : 0f);
            if (Game.Inner != null) amount *= 1f - 0.8f * Game.Inner.Blend;
            bool on = amount > 0.004f;
            if (_renderer.enabled != on) _renderer.enabled = on;
            if (on) _mat.SetFloat(AmountId, amount);
        }

        /// <summary>The paint of the far lights, for the lights of something that moves (the signs of the hidden places), or null.</summary>
        internal static Material Paint { get { return _instance != null ? _instance._mat : null; } }
        /// <summary>True while the far lights are seen (dusk to dawn, under the open sky).</summary>
        internal static bool Shining { get { return _instance != null && _instance._renderer != null && _instance._renderer.enabled; } }

        private void Build()
        {
            int n = Stars.Count;
            if (n == 0) return;
            if (_mesh != null) Destroy(_mesh);
            _filter.sharedMesh = _mesh = MeshOf("Look far lights", Stars);
            Log.Info("Far lights: " + n + " stars, " + Crowns + " tower crowns with a crystal, " + Veins + " storeys with a vein");
        }

        /// <summary>One mesh for a list of lights, for the far light paint. The corners of a star are spread in the shader.</summary>
        internal static Mesh MeshOf(string name, List<Star> Stars)
        {
            int n = Stars.Count;
            Vector3[] at = new Vector3[n * 4];
            Vector4[] uv = new Vector4[n * 4];
            Color[] tone = new Color[n * 4];
            int[] tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Star s = Stars[i];
                float seed = LookFarLightRules.Roll(s.At, 17);
                for (int k = 0; k < 4; k++)
                {
                    int v = i * 4 + k;
                    at[v] = s.At;
                    uv[v] = new Vector4(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f, s.Size, seed);
                    tone[v] = s.Tone;
                }
                int t = i * 6, b = i * 4;
                tri[t] = b; tri[t + 1] = b + 2; tri[t + 2] = b + 1;
                tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
            }
            Mesh _mesh = new Mesh { name = name };
            _mesh.indexFormat = n * 4 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            _mesh.vertices = at;
            _mesh.SetUVs(0, uv);
            _mesh.colors = tone;
            _mesh.triangles = tri;
            // The corners are spread in the shader, so the size of the mesh says nothing about what is seen.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(9000f, 1500f, 9000f));
            return _mesh;
        }
    }
}
