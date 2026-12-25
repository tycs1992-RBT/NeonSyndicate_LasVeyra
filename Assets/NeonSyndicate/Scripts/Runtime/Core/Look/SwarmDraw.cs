using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Draws all swarmers of a breach in at most eight calls: one for each kind, near in full and far in the simple body.
    /// The swarm shader moves every corner on the graphics card from three numbers of four per swarmer, so the processor
    /// only sorts, culls and fills arrays, without making garbage. Only the near bodies throw shadows. Without the
    /// Universal pipeline or without the shader the bodies are drawn in plain colours and do not move their limbs.
    /// </summary>
    public static class SwarmDraw
    {
        /// <summary>Draw calls and triangles of the last frame, for the speed readout (shadow and depth passes come on top).</summary>
        public static int LastCalls, LastTriangles;
        /// <summary>Swarmers drawn and swarmers left out because the camera could not see them, last frame.</summary>
        public static int LastSeen, LastCulled;

        /// <summary>The file of the shader under a Resources folder, and its name for Shader.Find.</summary>
        public const string ShaderFile = "Look/Shaders/NeonSwarmURP", ShaderName = "NeonSyndicate/Swarm URP";

        private static readonly int IdA = Shader.PropertyToID("_SwA"), IdB = Shader.PropertyToID("_SwB"), IdC = Shader.PropertyToID("_SwC");

        private static readonly Matrix4x4[][] _put = new Matrix4x4[SwarmFeelRules.Slots][];
        private static readonly Vector4[][] _a = new Vector4[SwarmFeelRules.Slots][], _b = new Vector4[SwarmFeelRules.Slots][], _c = new Vector4[SwarmFeelRules.Slots][];
        private static readonly MaterialPropertyBlock[] _block = new MaterialPropertyBlock[SwarmFeelRules.Slots];
        private static readonly int[] _n = new int[SwarmFeelRules.Slots];
        private static readonly Material[] _mat = new Material[SwarmMesh.Kinds], _plain = new Material[SwarmMesh.Kinds];
        private static readonly Plane[] _planes = new Plane[6];
        private static readonly Vector4[] _inward = new Vector4[6];
        private static Shader _shader;
        private static bool _looked;

        // Dark body, grown crystal, its light and its hottest light for the four kinds (Ember, Storm, Void, Glass).
        private static readonly Color[] Body = { new Color(0.030f, 0.026f, 0.026f), new Color(0.022f, 0.030f, 0.035f), new Color(0.018f, 0.016f, 0.028f), new Color(0.020f, 0.040f, 0.075f) };
        private static readonly Color[] Crystal = { new Color(0.55f, 0.10f, 0.03f), new Color(0.07f, 0.48f, 0.47f), new Color(0.22f, 0.08f, 0.45f), new Color(0.035f, 0.17f, 0.50f) };
        private static readonly Color[] Light = { new Color(1.45f, 0.34f, 0.045f), new Color(0.23f, 1.3f, 1.2f), new Color(0.72f, 0.25f, 1.45f), new Color(0.035f, 0.21f, 0.80f) };
        private static readonly Color[] Hottest = { new Color(4.5f, 2.6f, 0.7f), new Color(2.6f, 4.2f, 4.0f), new Color(3.0f, 1.9f, 4.4f), new Color(0.16f, 0.85f, 1.9f) };

        /// <summary>True when the swarm shader draws the bodies (they move); false for the plain stand in.</summary>
        public static bool Animated { get { return Find() != null; } }

        /// <summary>Forgets the materials and the shader (they went with the scene). Call it from a reset hub.</summary>
        public static void ResetStatics()
        {
            LastCalls = LastTriangles = LastSeen = LastCulled = 0;
            for (int i = 0; i < _n.Length; i++) _n[i] = 0;
            for (int i = 0; i < _mat.Length; i++) { _mat[i] = null; _plain[i] = null; }
            _shader = null;
            _looked = false;
        }

        /// <summary>
        /// Draws the first so many agents for this frame. A swarmer that is dying is drawn until its Dying reaches 1.
        /// Without a camera nothing is culled and all bodies are the near ones.
        /// </summary>
        public static void Draw(SwarmAgent[] agents, int count, Camera cam)
        {
            LastCalls = LastTriangles = LastSeen = LastCulled = 0;
            if (agents == null || count <= 0) return;
            if (count > agents.Length) count = agents.Length;
            for (int i = 0; i < _n.Length; i++) _n[i] = 0;
            bool moves = Find() != null, culls = cam != null;
            Vector3 eye = Vector3.zero;
            if (culls)
            {
                eye = cam.transform.position;
                GeometryUtility.CalculateFrustumPlanes(cam, _planes);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 n = _planes[i].normal;
                    _inward[i] = new Vector4(n.x, n.y, n.z, _planes[i].distance);
                }
            }
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            for (int i = 0; i < count; i++)
            {
                SwarmAgent a = agents[i];
                if (!SwarmFeelRules.Drawn(a.Size, a.Dying, a.Pos)) continue;
                int kind = a.Kind < 0 ? 0 : a.Kind >= SwarmMesh.Kinds ? SwarmMesh.Kinds - 1 : a.Kind;
                float size = SwarmFeelRules.Clean(a.Size, 0.2f, 4f), dying = SwarmFeelRules.Clean(a.Dying, 0f, 1f);
                float lift = SwarmFeelRules.Clean(a.Lift, 0f, 200f), rise = SwarmFeelRules.Clean(a.Rise, 0f, 1f);
                float floats = kind == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f;
                Vector3 mid = new Vector3(a.Pos.x, a.Pos.y + lift + floats + SwarmMesh.Tall[kind] * 0.5f * size, a.Pos.z);
                float reach = SwarmFeelRules.Reach(size, dying, lift);
                if (culls && !SwarmFeelRules.Seen(_inward, 6, mid, reach)) { LastCulled++; continue; }
                int slot = SwarmFeelRules.Slot(kind, culls ? SwarmFeelRules.Level((a.Pos - eye).sqrMagnitude) : 0);
                if (_n[slot] >= SwarmFeelRules.SlotMost) continue;
                if (_put[slot] == null)
                {
                    _put[slot] = new Matrix4x4[SwarmFeelRules.SlotMost];
                    _a[slot] = new Vector4[SwarmFeelRules.SlotMost];
                    _b[slot] = new Vector4[SwarmFeelRules.SlotMost];
                    _c[slot] = new Vector4[SwarmFeelRules.SlotMost];
                }
                int at = _n[slot]++;
                float yaw = SwarmFeelRules.Clean(a.Yaw, -100000f, 100000f);
                if (moves)
                {
                    // The body stands on its ground point; lift, float, flight of the pieces and all the rest happen in the shader.
                    Vector3 push = SwarmFeelRules.CleanPush(a.Push);
                    _put[slot][at] = Matrix4x4.TRS(a.Pos, Quaternion.Euler(0f, yaw, 0f), new Vector3(size, size, size));
                    _a[slot][at] = new Vector4(SwarmFeelRules.Clean(a.Phase, -1e6f, 1e6f), SwarmFeelRules.Clean(a.Leap, 0f, 1f), SwarmFeelRules.Clean(a.Wind, 0f, 1f), lift);
                    _b[slot][at] = new Vector4(SwarmFeelRules.PackHurt(i, a.Hurt), SwarmFeelRules.Clean(a.Frozen, 0f, 1f), SwarmFeelRules.Clean(a.Burn, 0f, 1f), dying);
                    _c[slot][at] = new Vector4(push.x, push.y, push.z, SwarmFeelRules.PackMark(a.Mark, rise));
                }
                else
                {
                    float grown = size * (1f - dying) * (1f - 0.8f * rise);
                    Vector3 stands = new Vector3(a.Pos.x, a.Pos.y + lift + floats, a.Pos.z);
                    _put[slot][at] = Matrix4x4.TRS(stands, Quaternion.Euler(0f, yaw, 0f), new Vector3(grown, grown, grown));
                }
                lo = Vector3.Min(lo, mid - new Vector3(reach, reach, reach));
                hi = Vector3.Max(hi, mid + new Vector3(reach, reach, reach));
                LastSeen++;
            }
            if (LastSeen == 0) return;
            Bounds bounds = new Bounds((lo + hi) * 0.5f, hi - lo);
            for (int s = 0; s < _n.Length; s++)
            {
                int n = _n[s];
                if (n == 0) continue;
                if (n > SwarmFeelRules.InstancedLimit) n = SwarmFeelRules.InstancedLimit;
                int kind = s / SwarmMesh.Levels, level = s % SwarmMesh.Levels;
                Material mat = moves ? Moving(kind) : Plain(kind);
                Mesh mesh = SwarmKit.Body(kind, level);
                if (mat == null || mesh == null) continue;
                RenderParams rp = new RenderParams(mat)
                {
                    layer = Layers.Characters,
                    worldBounds = bounds,
                    receiveShadows = true,
                    shadowCastingMode = SwarmFeelRules.CastsShadow(s) ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    lightProbeUsage = LightProbeUsage.Off,
                    motionVectorMode = MotionVectorGenerationMode.Camera
                };
                if (moves)
                {
                    if (_block[s] == null) _block[s] = new MaterialPropertyBlock();
                    _block[s].SetVectorArray(IdA, _a[s]);
                    _block[s].SetVectorArray(IdB, _b[s]);
                    _block[s].SetVectorArray(IdC, _c[s]);
                    rp.matProps = _block[s];
                }
                Graphics.RenderMeshInstanced(rp, mesh, 0, _put[s], n);
                LastCalls++;
                LastTriangles += n * (int)(mesh.GetIndexCount(0) / 3);
            }
        }

        /// <summary>The swarm shader, or nothing when this build has no Universal pipeline, it is not the active one, or the shader is missing.</summary>
        private static Shader Find()
        {
            if (_looked) return _shader;
            _looked = true;
            _shader = null;
#if NS_URP
            if (RenderPath.IsURP)
            {
                Shader s = null;
                try { s = Resources.Load<Shader>(ShaderFile); } catch (System.Exception) { s = null; }
                if (s == null) s = Shader.Find(ShaderName);
                if (s != null && s.isSupported) _shader = s;
                else Log.Warn("Swarm: the shader " + ShaderName + " was not found or does not run here. The swarm is drawn plain and stiff.");
            }
#endif
            return _shader;
        }

        private static Material Moving(int kind)
        {
            if (_mat[kind] != null) return _mat[kind];
            Shader s = Find();
            if (s == null) return null;
            Material m = new Material(s) { name = "Swarm " + (SwarmKind)kind, enableInstancing = true };
            m.SetColor("_BaseColor", Body[kind]);
            m.SetColor("_CrystalColor", Crystal[kind]);
            m.SetColor("_GlowColor", Light[kind]);
            m.SetColor("_HotColor", Hottest[kind]);
            m.SetFloat("_Foe", LookFoeRules.SwarmFoe(kind));
            for (int f = 0; f < 4; f++)
            {
                Color t = BattleFx.Tint((WarFamily)f);
                m.SetColor("_Fam" + f, new Color(t.r * 1.8f, t.g * 1.8f, t.b * 1.8f, 1f));
            }
            m.SetVector("_Gait", new Vector4(SwarmMesh.Stride[kind], SwarmFeelRules.Planted[kind], SwarmFeelRules.FootLift[kind], SwarmFeelRules.Bob[kind]));
            m.SetVector("_Shape", new Vector4(SwarmMesh.Tall[kind], kind == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f, SwarmMesh.DyingSeconds, SwarmMesh.ThrownShare));
            _mat[kind] = m;
            return m;
        }

        private static Material Plain(int kind)
        {
            if (_plain[kind] != null) return _plain[kind];
            Color t = BattleFx.Tint((WarFamily)kind);
            Material from = Mats.Solid(new Color(t.r * 0.7f, t.g * 0.7f, t.b * 0.7f, 1f), 0.4f);
            if (from == null) return null;
            _plain[kind] = new Material(from) { enableInstancing = true, name = "Swarm plain " + (SwarmKind)kind };
            return _plain[kind];
        }
    }
}
