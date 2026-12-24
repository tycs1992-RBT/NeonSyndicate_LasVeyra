using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The look and sound of a breach: the tear, the pillar of light one sees from far away, the stream that pours out, the
    /// cracks in the ground, and the chest it folds into. Look only, nothing here is solid. Everything is drawn by one
    /// shader (LookBreach) from meshes made once; a standing tear is four draw calls and one small script.
    /// Each family has its own shape: Ember a flame with fat leaning crystals, Storm a zigzag bolt with needle trees, Void
    /// a stack of square blocks with blocks adrift, Glass a clean diamond with fans of thin blades.
    /// Without the Look shaders (low settings) plain stand in shapes are used and every call still works.
    /// </summary>
    public static partial class BreachLook
    {
        /// <summary>After Open the tear pinches shut in silence for this long, then splits: let the boss step out then.</summary>
        public const float OpenDelay = BreachSounds.DropSilence;

        internal static readonly int ModeId = Shader.PropertyToID("_Mode"), ShapeId = Shader.PropertyToID("_Shape"), RoughId = Shader.PropertyToID("_Rough"),
            VeinId = Shader.PropertyToID("_Vein"), OpenId = Shader.PropertyToID("_Open"), GrowId = Shader.PropertyToID("_Grow"), LightId = Shader.PropertyToID("_Light"),
            FadeId = Shader.PropertyToID("_Fade"), PourId = Shader.PropertyToID("_Pour"), BreathId = Shader.PropertyToID("_Breath"), BurstId = Shader.PropertyToID("_Burst"),
            GravId = Shader.PropertyToID("_Grav"), FloorId = Shader.PropertyToID("_Floor"), FlashId = Shader.PropertyToID("_Flash"), SeedId = Shader.PropertyToID("_Seed"),
            CalmId = Shader.PropertyToID("_Calm"), HalfId = Shader.PropertyToID("_Half"), NearId = Shader.PropertyToID("_Near"), WideId = Shader.PropertyToID("_Wide"),
            SpeedId = Shader.PropertyToID("_Speed"), SrcId = Shader.PropertyToID("_Src"), DstId = Shader.PropertyToID("_Dst"), ZwId = Shader.PropertyToID("_ZW"),
            TintId = Shader.PropertyToID("_BaseColor"), HotId = Shader.PropertyToID("_Hot"), DarkId = Shader.PropertyToID("_Dark"), BodyId = Shader.PropertyToID("_Body"),
            RimId = Shader.PropertyToID("_Rim"), DeepId = Shader.PropertyToID("_Deep"), InnerId = Shader.PropertyToID("_Inner");

        private const int Families = 4, Tiers = 5, Rarities = 6;

        private static Shader _shader;
        private static bool _tried;
        private static Transform _root;
        private static Mesh _sheet, _motes, _beam;
        private static readonly Mesh[] _splinters = new Mesh[Families * Tiers], _pillars = new Mesh[Tiers], _chests = new Mesh[Rarities];
        private static readonly Material[] _pillarMats = new Material[Families];
        private static Texture2D _icon, _iconBack;
        private static int _count, _debug;

        /// <summary>Forgets every mesh, material and sound (they went with the scene). Call it from a reset hub.</summary>
        public static void ResetStatics()
        {
            _shader = null;
            _tried = false;
            _root = null;
            _sheet = null;
            _motes = null;
            _beam = null;
            for (int i = 0; i < _splinters.Length; i++) _splinters[i] = null;
            for (int i = 0; i < _pillars.Length; i++) _pillars[i] = null;
            for (int i = 0; i < _chests.Length; i++) _chests[i] = null;
            for (int i = 0; i < _pillarMats.Length; i++) _pillarMats[i] = null;
            _icon = null;
            _iconBack = null;
            _sign = null;
            _count = 0;
            _debug = 0;
            BreachSounds.ResetStatics();
        }

        /// <summary>Loads the shader and starts making the sounds. Optional: the first pillar or tear does it too.</summary>
        public static void Warm()
        {
            if (Root == null) return;
            if (Ready) LookWorld.Ensure();
            BreachSounds.Warm();
        }

        /// <summary>True when the real look can be drawn; false means the plain stand in shapes.</summary>
        internal static bool Ready
        {
            get
            {
                if (!LookMats.On) return false;
                if (!_tried)
                {
                    _tried = true;
                    _shader = LookMats.LoadShader("LookBreach", "NeonSyndicate/Look Breach");
                }
                return _shader != null;
            }
        }

        /// <summary>The object the sounds hang under; its script hands the finished sounds to the engine. Made again when the scene took it.</summary>
        internal static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    GameObject go = new GameObject("Breach look");
                    go.AddComponent<BreachRunner>();
                    _root = go.transform;
                }
                return _root;
            }
        }

        // ------------------------------------------------------------------ what the builder calls

        /// <summary>The tear over its place on the ground: 6 m tall, its middle 4 m up. It waits closed until Stage is called.</summary>
        public static GameObject Tear(Vector3 at, WarFamily f, int tier)
        {
            tier = BreachShapes.Tier(tier);
            GameObject go = new GameObject("Breach tear");
            go.transform.position = at + Vector3.up * BreachShapes.MiddleUp;
            BreachTear tear = go.AddComponent<BreachTear>();
            try
            {
                Warm();
                tear.Build(f, tier, Ready, _count++);
            }
            catch (System.Exception e)
            {
                Log.Exception("Breach tear", e);
            }
            return go;
        }

        /// <summary>A wave begins (1 to waves), 0 is the quiet before the first and between two: the cracks grow, the light changes.</summary>
        public static void Stage(GameObject tear, int wave, int waves)
        {
            BreachTear t = Of(tear);
            if (t != null) t.Stage(wave, waves);
        }

        /// <summary>The stream of bodies pours out, or stops.</summary>
        public static void Pour(GameObject tear, bool on)
        {
            BreachTear t = Of(tear);
            if (t != null) t.Pour(on);
        }

        /// <summary>The tear splits wide for the boss: it pinches shut in silence for OpenDelay, then bursts open.</summary>
        public static void Open(GameObject tear)
        {
            BreachTear t = Of(tear);
            if (t != null) t.Open();
        }

        /// <summary>The tear closes and is gone within two seconds; won: it folds into the chest, else it just goes out.</summary>
        public static void Fold(GameObject tear, bool won)
        {
            if (tear == null) return;
            BreachTear t = tear.GetComponent<BreachTear>();
            if (t != null) t.Fold(won);
            else Object.Destroy(tear, 0.5f);
        }

        /// <summary>The pillar over a mark, seen from 900 m by day and night. It fades away by itself nearer than about 60 m.</summary>
        public static GameObject Pillar(Vector3 at, WarFamily f, int tier)
        {
            tier = BreachShapes.Tier(tier);
            try
            {
                Warm();
                if (Ready)
                {
                    GameObject go = new GameObject("Breach pillar");
                    // Each leans its own way.
                    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Mathf.Repeat(at.x * 13.7f + at.z * 7.3f, 360f), 0f));
                    Part(go, PillarMesh(tier), PillarMat(f));
                    return go;
                }
            }
            catch (System.Exception e)
            {
                Log.Exception("Breach pillar", e);
            }
            GameObject plain = Shapes.MeshObject("Breach pillar", Shapes.CylinderMesh, new[] { Mats.Glow(BattleFx.Tint(f)) }, null, false);
            plain.transform.position = at + Vector3.up * 90f;
            plain.transform.localScale = new Vector3(1.5f, 90f, 1.5f);
            return plain;
        }

        private static BreachTear Of(GameObject tear) { return tear != null ? tear.GetComponent<BreachTear>() : null; }

        // ------------------------------------------------------------------ meshes and materials

        /// <summary>A material of the breach shader of one kind, in the colours of a family. The caller owns it.</summary>
        internal static Material Make(string name, int mode, WarFamily f, bool solid)
        {
            Material m = new Material(_shader);
            m.name = name;
            m.SetFloat(ModeId, mode);
            m.SetFloat(ShapeId, (int)f & 3);
            Paint(m, f);
            Solid(m, solid);
            return m;
        }

        /// <summary>Solid crystal writes depth and covers; everything else is laid over the picture.</summary>
        internal static void Solid(Material m, bool solid)
        {
            m.SetFloat(SrcId, (float)(solid ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            m.SetFloat(DstId, (float)(solid ? UnityEngine.Rendering.BlendMode.Zero : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat(ZwId, solid ? 1f : 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + (solid ? 4 : 12);
        }

        /// <summary>The colours of a family: its light, its hottest light, the dark body, the lit crystal, the rim and the depth of the hole.</summary>
        internal static void Paint(Material m, WarFamily f)
        {
            m.SetColor(TintId, BattleFx.Tint(f));
            m.SetColor(HotId, BattleFx.Hot(f));
            switch (f)
            {
                case WarFamily.Ember:
                    Set(m, new Color(0.07f, 0.012f, 0.008f), new Color(0.42f, 0.06f, 0.03f), new Color(1f, 0.45f, 0.1f, 1f), new Color(0.03f, 0.006f, 0.003f), 1f, 0.35f, 0.8f);
                    break;
                case WarFamily.Storm:
                    Set(m, new Color(0.008f, 0.06f, 0.07f), new Color(0.08f, 0.42f, 0.42f), new Color(0.6f, 1f, 0.95f, 1f), new Color(0.003f, 0.025f, 0.03f), 0.55f, 0.5f, 0.6f);
                    break;
                case WarFamily.Void:
                    // The Void is black inside: its violet lives in the seam and the cracks only.
                    Set(m, new Color(0.012f, 0.006f, 0.03f), new Color(0.06f, 0.035f, 0.10f), new Color(0.5f, 0.2f, 0.95f, 1f), new Color(0.008f, 0.003f, 0.02f), 0.15f, 1f, 0.22f);
                    break;
                default:
                    // Glass is pale, so its edges are dark instead of lit: that is what reads against a bright sky. Its light is a
                    // deep ice blue here: at twice a white wall the pale family colour was plain white in the seam and the cracks.
                    m.SetColor(TintId, new Color(0.10f, 0.38f, 1f));
                    m.SetColor(HotId, new Color(0.46f, 0.80f, 1f));
                    Set(m, new Color(0.03f, 0.06f, 0.11f), new Color(0.50f, 0.68f, 0.80f), new Color(0.04f, 0.08f, 0.15f, 0f), new Color(0.01f, 0.02f, 0.04f), 0.08f, 0.25f, 0.5f);
                    break;
            }
        }

        private static void Set(Material m, Color dark, Color body, Color rim, Color deep, float rough, float vein, float inner)
        {
            m.SetColor(DarkId, dark);
            m.SetColor(BodyId, body);
            m.SetColor(RimId, rim);
            m.SetColor(DeepId, deep);
            m.SetFloat(RoughId, rough);
            m.SetFloat(VeinId, vein);
            m.SetFloat(InnerId, inner);
        }

        /// <summary>Turns the plain lists of a shape into a mesh, with room around it for what the shader moves.</summary>
        internal static Mesh ToMesh(BreachMesh d, string name, float room)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(d.P);
            mesh.SetColors(d.C);
            mesh.SetUVs(0, d.A);
            mesh.SetUVs(1, d.B);
            mesh.SetUVs(2, d.D);
            mesh.SetTriangles(d.T, 0);
            Vector3 min, max;
            d.Box(out min, out max);
            mesh.bounds = new Bounds((min + max) * 0.5f, max - min + Vector3.one * (room * 2f));
            return mesh;
        }

        /// <summary>Makes an object draw a mesh with a material, without shadows.</summary>
        internal static MeshRenderer Part(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        internal static Mesh Sheet()
        {
            if (_sheet != null) return _sheet;
            float x = BreachShapes.SheetHalfX, y = BreachShapes.SheetHalfY;
            _sheet = new Mesh();
            _sheet.name = "Breach sheet";
            _sheet.vertices = new[] { new Vector3(-x, -y, 0f), new Vector3(-x, y, 0f), new Vector3(x, y, 0f), new Vector3(x, -y, 0f) };
            _sheet.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _sheet.bounds = new Bounds(Vector3.zero, new Vector3(x * 2f, y * 2f, 0.5f));
            return _sheet;
        }

        internal static Mesh Splinters(WarFamily f, int tier)
        {
            int i = ((int)f & 3) * Tiers + tier - 1;
            if (_splinters[i] == null) _splinters[i] = ToMesh(BreachShapes.Splinters(f, tier, 1), "Breach splinters " + f + " " + tier, 3f);
            return _splinters[i];
        }

        internal static Mesh Motes()
        {
            if (_motes == null)
            {
                _motes = ToMesh(BreachShapes.Motes(1), "Breach shards", 0f);
                // The shader carries every shard: out to 9 m in front, down to the ground, in from 8 m around.
                _motes.bounds = new Bounds(new Vector3(0f, -0.5f, 1f), new Vector3(22f, 12f, 22f));
            }
            return _motes;
        }

        private static Mesh PillarMesh(int tier)
        {
            if (_pillars[tier - 1] == null) _pillars[tier - 1] = ToMesh(BreachShapes.Pillar(tier, 1), "Breach pillar " + tier, 40f);
            return _pillars[tier - 1];
        }

        internal static Mesh Beam()
        {
            if (_beam == null) _beam = ToMesh(BreachShapes.Beam(20f, 1), "Breach beam", 2f);
            return _beam;
        }

        internal static Mesh ChestMesh(int rarity)
        {
            if (_chests[rarity] == null) _chests[rarity] = ToMesh(BreachShapes.Chest(rarity, 1), "Breach chest " + rarity, 3f);
            return _chests[rarity];
        }

        /// <summary>One material for all pillars of a family, so they cost nothing to keep and one draw call each.</summary>
        private static Material PillarMat(WarFamily f)
        {
            int i = (int)f & 3;
            if (_pillarMats[i] == null)
            {
                Material m = Make("Breach pillar " + f, 4, f, false);
                m.SetVector(NearId, new Vector4(BreachShapes.PillarNearFrom, BreachShapes.PillarNearTo, 0f, 0f));
                m.SetFloat(WideId, 0.0036f);
                m.SetFloat(SpeedId, 0.22f);
                m.SetFloat(SeedId, i * 0.37f);
                _pillarMats[i] = m;
            }
            _pillarMats[i].SetFloat(CalmId, BattleFx.Calm ? 0.5f : 1f);
            return _pillarMats[i];
        }
    }

    /// <summary>The one object behind the breach looks: it hands the finished sounds to the engine, one a frame.</summary>
    public sealed class BreachRunner : MonoBehaviour
    {
        private void Update()
        {
            BreachSounds.Step();
        }
    }
}
