using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The lights of the city from far away. From sixty metres on every street lamp, lit tower storey, round gable window and
    /// crown crystal is a small star with a size of at least a pixel and a half, so the city glitters at night from a roof, from
    /// the air and from the desert. All of them are one mesh and one draw call; nothing here is a real light. It also hangs a
    /// crystal of its land into the crown of every tower (parts crown_ember, crown_storm, crown_void, crown_glass).
    /// </summary>
    public sealed class LookFarLights : MonoBehaviour
    {
        private struct Star { public Vector3 At; public float Size; public Color Tone; }

        private static readonly string[] Names = { "ember", "storm", "void", "glass" };
        private static readonly int AmountId = Shader.PropertyToID("_Amount");
        private static readonly List<Star> Stars = new List<Star>(4096);
        private static readonly Material[] Skins = new Material[4];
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

        /// <summary>Forgets everything (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Stars.Clear();
            for (int i = 0; i < Skins.Length; i++) Skins[i] = null;
            _instance = null;
            _dirty = false;
            Crowns = 0;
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
            if (part == "spire_top") { Crown(m, owner); return; }
            bool storey = part == "spire_bay" || part == "spire_base";
            if (!storey && part != "gable_rose") return;
            Vector3 at = m.MultiplyPoint3x4(new Vector3(0f, storey ? 0.46f : 0.5f, 0f));
            if (LookFarLightRules.Roll(at, 3) >= (storey ? LookFarLightRules.StoreyShare : LookFarLightRules.GableShare)) return;
            float size = storey ? Mathf.Clamp(((Vector3)m.GetColumn(1)).magnitude * 0.085f, 0.5f, 1.3f) : 0.6f;
            Note(at, size, LookFarLightRules.Storey(at, LandmarkRules.FamilyAt(at.x, at.z)));
        }

        /// <summary>The crystal in the crown of a tower: it hangs free between the ribs, over the old landing.</summary>
        private static void Crown(Matrix4x4 m, Transform owner)
        {
            Vector3 foot = m.GetColumn(3);
            if (foot.y > 700f || foot.y < -30f) return;
            float wide = Mathf.Min(((Vector3)m.GetColumn(0)).magnitude, ((Vector3)m.GetColumn(2)).magnitude), high = ((Vector3)m.GetColumn(1)).magnitude;
            WarFamily f = LookFarLightRules.Crown(foot, LandmarkRules.FamilyAt(foot.x, foot.z));
            string name = Names[(int)f & 3];
            if (!LookKit.Has("crown_" + name)) return;
            float tall = LookFarLightRules.CrownTall(wide, high);
            Vector3 at = m.MultiplyPoint3x4(new Vector3(0f, 0.26f, 0f));
            if (!LookField.Add("crown_" + name, name, Matrix4x4.TRS(at, Quaternion.AngleAxis(LookFarLightRules.Roll(foot, 13) * 360f, Vector3.up), Vector3.one * tall), owner)) return;
            Crowns++;
            Note(at + Vector3.up * (tall * 0.45f), Mathf.Clamp(tall * 0.20f, 0.7f, 1.6f), LookFarLightRules.Of(f));
        }

        /// <summary>The crystal of a crown keeps its light at night and has its heart in the middle, where it is widest (called by LookKit).</summary>
        internal static Material CrownSkin(string style)
        {
            int i = System.Array.IndexOf(Names, style);
            if (i < 0) return null;
            if (Skins[i] != null) return Skins[i];
            Material fight = LookMats.FightCrystal(style);
            if (fight == null) return null;
            Material m = new Material(fight) { name = "Look crown crystal " + style };
            if (m.HasProperty("_Heart"))
            {
                Vector4 heart = m.GetVector("_Heart");
                m.SetVector("_Heart", new Vector4(0.45f, Mathf.Max(heart.y, 0.26f), heart.z, 0.8f));
            }
            m.enableInstancing = true;
            Skins[i] = m;
            return m;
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
            Crowns = 0;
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

        private void Build()
        {
            int n = Stars.Count;
            if (n == 0) return;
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
            if (_mesh == null) _mesh = new Mesh { name = "Look far lights" };
            _mesh.Clear();
            _mesh.indexFormat = n * 4 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            _mesh.vertices = at;
            _mesh.SetUVs(0, uv);
            _mesh.colors = tone;
            _mesh.triangles = tri;
            // The corners are spread in the shader, so the size of the mesh says nothing about what is seen.
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(9000f, 1500f, 9000f));
            _filter.sharedMesh = _mesh;
            Log.Info("Far lights: " + n + " stars, " + Crowns + " tower crowns with a crystal");
        }
    }
}
