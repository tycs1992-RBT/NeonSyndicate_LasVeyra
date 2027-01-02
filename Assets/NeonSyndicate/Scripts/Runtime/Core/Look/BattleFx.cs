using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The light, shape and sound of a crystal fight: signs before an attack, bolts, beams, fields, wards, the five answers
    /// and beaten enemies that turn to crystal. Looks only: nothing here deals damage or decides anything. Everything is
    /// pooled under one object, shares its materials, and gets smaller when reduced effects are on.
    /// Each family speaks one language: Ember spikes and rising embers, Storm zigzags and spark rings, Void black blocks
    /// pulled inward with violet only in the cracks, Glass thin clear blades and fans.
    /// </summary>
    public static partial class BattleFx
    {
        private const int Families = 4, Lights = 3;

        private static BattleFxRunner _runner;
        private static Transform _root;
        private static Material _line, _dark, _dot, _tell;
        private static bool _tellPlain, _made;
        private static readonly Material[] _glow = new Material[Families];
        private static readonly Light[] _lights = new Light[Lights];
        private static readonly float[] _lightLife = new float[Lights], _lightMax = new float[Lights], _lightPower = new float[Lights];
        private static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>(System.StringComparer.Ordinal);

        /// <summary>Forgets every pool, mesh and material (they went with the scene). Call it from a reset hub.</summary>
        public static void ResetStatics()
        {
            ResetFlight();
            ResetFar();
            _runner = null;
            _root = null;
            _line = null;
            _dark = null;
            _dot = null;
            _tell = null;
            _tellPlain = false;
            _made = false;
            _faults = 0;
            _meshes.Clear();
            for (int i = 0; i < Families; i++) _glow[i] = null;
            _flare = null;
            _light = null;
            _lightTried = false;
            for (int i = 0; i < Lights; i++) { _lights[i] = null; _lightLife[i] = 0f; }
            ResetTells();
            ResetBolts();
            ResetBursts();
            ResetCrew();
            ResetWards();
            ResetAnswers();
            ResetBeams();
            ResetZones();
            ResetClashes();
            ResetShatter();
            ResetDebug();
            ResetFamily();
            ResetReads();
            ResetCaught();
            BattleSounds.ResetStatics();
            PetFx.ResetStatics();
            BondLineFx.ResetStatics();
            BondMirrorFx.ResetStatics();
            SkyFightFx.ResetStatics();
            GreatFx.ResetStatics();
            RivalFx.ResetStatics();
            HeartFx.ResetStatics();
            HeartSky.ResetStatics();
            PetUnleashFx.ResetStatics();
            PetRiteFx.ResetStatics();
            RiteStoneLook.ResetStatics();
        }

        /// <summary>Builds the pools and starts making the sounds, a few each frame. Optional: the first call of anything does it too.</summary>
        public static void Warm()
        {
            if (Root == null) return;
            BattleSounds.Warm();
            FirstUse.Begin(Root.gameObject);
        }

        /// <summary>True when the player asked for calmer effects: everything is smaller, shorter and without lights.</summary>
        public static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        /// <summary>The object every pooled thing hangs under. It is made again when the scene took it away.</summary>
        internal static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    if (_made) ResetStatics();
                    _made = true;
                    GameObject go = new GameObject("Battle effects");
                    _runner = go.AddComponent<BattleFxRunner>();
                    _root = go.transform;
                    BattleHooks.Swapped += OnSwapped;
                }
                return _root;
            }
        }

        // ------------------------------------------------------------------ the four languages

        /// <summary>The clear light of a family.</summary>
        public static Color Tint(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.27f, 0.05f);
                case WarFamily.Storm: return new Color(0.20f, 0.93f, 0.86f);
                case WarFamily.Void: return new Color(0.56f, 0.22f, 1f);
                default: return new Color(0.68f, 0.90f, 1f);
            }
        }

        /// <summary>The hottest light of a family, for edges, cores and the moment something lands.</summary>
        public static Color Hot(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.74f, 0.26f);
                case WarFamily.Storm: return new Color(0.82f, 1f, 0.98f);
                case WarFamily.Void: return new Color(0.84f, 0.60f, 1f);
                default: return new Color(1f, 1f, 1f);
            }
        }

        /// <summary>The solid crystal of a family, the same stone the gauntlets are made of (black for Void).</summary>
        internal static Material Stone(WarFamily f)
        {
            return LookArmShape.Skin(f == WarFamily.Ember ? "ember" : f == WarFamily.Storm ? "storm" : f == WarFamily.Void ? "void" : "ice");
        }

        /// <summary>The lit crystal of a family: molten, charged, the violet in the cracks, bright ice.</summary>
        internal static Material Lit(WarFamily f)
        {
            return LookArmShape.Skin(f == WarFamily.Ember ? "hot" : f == WarFamily.Storm ? "spark" : f == WarFamily.Void ? "voidlit" : "crack");
        }

        private static Shader _light;
        private static bool _lightTried;

        /// <summary>
        /// The material of a light the battle paints: as Mats.Additive, but it goes down as the eye opens at night
        /// (LookLight.shader), so an orange stays an orange. Without that shader the plain additive one is kept.
        /// </summary>
        internal static Material LightMat(string name, Color color, Texture2D tex)
        {
            Material m = Mats.Additive(name, color, tex);
            if (!_lightTried)
            {
                _lightTried = true;
                _light = null;
                if (RenderPath.IsURP)
                {
                    try { _light = Resources.Load<Shader>("Look/Shaders/LookLight"); } catch (System.Exception) { _light = null; }
                    if (_light == null || !_light.isSupported) { _light = null; Log.Warn("Look shader NeonSyndicate/Look Light is missing or not supported: battle light keeps the plain glow."); }
                }
            }
            if (_light != null && m != null)
            {
                int queue = m.renderQueue;
                m.shader = _light;
                m.renderQueue = queue;
            }
            return m;
        }

        /// <summary>A soft round glow in the light of a family.</summary>
        internal static Material Glow(WarFamily f)
        {
            int i = (int)f & 3;
            if (_glow[i] == null)
            {
                Color c = Tint(f);
                _glow[i] = LightMat("Battle glow " + f, new Color(c.r * 1.3f, c.g * 1.3f, c.b * 1.3f, 1f), Tex.SoftDot());
            }
            return _glow[i];
        }

        /// <summary>One white material for every line and trail of light; the colour comes from the line itself.</summary>
        internal static Material LineMat
        {
            get
            {
                if (_line == null) _line = LightMat("Battle line", new Color(1.5f, 1.5f, 1.5f, 1f), null);
                return _line;
            }
        }

        /// <summary>A line that covers instead of glowing: the black heart of everything Void.</summary>
        internal static Material DarkMat
        {
            get
            {
                if (_dark == null) _dark = Mats.SpriteMat("Battle dark", Color.white, null);
                return _dark;
            }
        }

        /// <summary>One white soft dot for every spark; the colour comes from the spark itself.</summary>
        internal static Material DotMat
        {
            get
            {
                if (_dot == null) _dot = Fading(LightMat("Battle dot", new Color(1.5f, 1.5f, 1.5f, 1f), Tex.SoftDot()), 0.8f);
                return _dot;
            }
        }

        /// <summary>The paint of the signs on the ground. Without its shader a plain blended paint is used; then it does not glow.</summary>
        internal static Material TellMat
        {
            get
            {
                if (_tell == null)
                {
                    Shader s = null;
                    try { s = Resources.Load<Shader>("Look/Shaders/LookTell"); } catch (System.Exception) { s = null; }
                    if (s != null && s.isSupported && RenderPath.IsURP) _tell = new Material(s) { name = "Battle tell" };
                    else
                    {
                        _tell = Mats.SpriteMat("Battle tell plain", Color.white, null);
                        _tellPlain = true;
                    }
                }
                return _tell;
            }
        }

        /// <summary>A mesh made once and kept under a name.</summary>
        internal static Mesh Kept(string name, System.Func<Mesh> build)
        {
            Mesh m;
            if (_meshes.TryGetValue(name, out m) && m != null) return m;
            m = build();
            m.name = "Battle " + name;
            _meshes[name] = m;
            return m;
        }

        /// <summary>Turns lists of corners, normals and triangles into a mesh.</summary>
        internal static Mesh Bake(List<Vector3> p, List<Vector3> n, List<int> t)
        {
            Mesh mesh = new Mesh();
            mesh.SetVertices(p);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A plain child with a mesh and one shared material, without shadows.</summary>
        internal static MeshRenderer Part(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>A flat square that faces along its z axis, for glows.</summary>
        internal static Mesh Square()
        {
            return Kept("square", () =>
            {
                Mesh m = new Mesh();
                m.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
                m.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
                m.SetTriangles(new int[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>The ground under a point, or the point itself when there is none within reach.</summary>
        internal static Vector3 Ground(Vector3 p, out Vector3 normal)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 4.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                normal = hit.normal;
                return hit.point;
            }
            normal = Vector3.up;
            return p;
        }

        // ------------------------------------------------------------------ the three lights

        /// <summary>A short light in the colour of a family. There are three in all; the oldest gives way. None with reduced effects.</summary>
        internal static void Glint(Vector3 at, WarFamily f, float power, float range, float seconds)
        {
            if (Calm || Root == null) return;
            // Void crystal is dimmer at night (0.6 of its day light).
            if (f == WarFamily.Void) power *= _voidShare;
            int best = 0;
            for (int i = 0; i < Lights; i++)
            {
                if (_lightLife[i] <= 0f) { best = i; break; }
                if (_lightLife[i] < _lightLife[best]) best = i;
            }
            Light l = _lights[best];
            if (l == null)
            {
                GameObject go = new GameObject("Battle light " + best);
                go.transform.SetParent(_root, false);
                l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                _lights[best] = l;
            }
            l.transform.position = at;
            l.color = Tint(f);
            l.range = range;
            l.intensity = power;
            l.enabled = true;
            _lightLife[best] = seconds;
            _lightMax[best] = Mathf.Max(0.01f, seconds);
            _lightPower[best] = power;
        }

        private static void StepLights(float dt)
        {
            for (int i = 0; i < Lights; i++)
            {
                if (_lightLife[i] <= 0f) continue;
                _lightLife[i] -= dt;
                Light l = _lights[i];
                if (l == null) { _lightLife[i] = 0f; continue; }
                if (_lightLife[i] <= 0f) l.enabled = false;
                else l.intensity = _lightPower[i] * (_lightLife[i] / _lightMax[i]);
            }
        }

        /// <summary>One frame of everything that lives. Each part is guarded, so one fault never stops the others for good.</summary>
        internal static void Step(float dt)
        {
            try
            {
                StepVoidNight(dt);
                StepLights(dt);
                StepTells(dt);
                StepBolts(dt);
                StepBursts(dt);
                StepWards(dt);
                StepAnswers(dt);
                StepBeams(dt);
                StepZones(dt);
                StepClashes(dt);
                StepShatter(dt);
                PetFx.Step(dt);
                PetUnleashFx.Step(dt);
                BondLineFx.Step(dt);
                BondMirrorFx.Step(dt);
                SkyFightFx.Step(dt);
                GreatFx.Step(dt);
                RivalFx.Step(dt);
                PetRiteFx.Step(dt);
                RiteStoneLook.Step(dt);
                StepFar(dt);
                StepReads(dt);
            }
            catch (System.Exception e)
            {
                _faults++;
                if (_faults <= 3) Log.Exception("Battle effects", e);
                if (_faults == 3) Log.Warn("Battle effects: more faults are no longer written down.");
            }
        }

        private static int _faults;
    }

    /// <summary>The one object that moves the battle effects along, once a frame, after everybody has moved.</summary>
    public sealed class BattleFxRunner : MonoBehaviour
    {
        private void LateUpdate()
        {
            BattleFx.Step(Time.deltaTime);
            BattleSounds.Step();
        }
    }
}
