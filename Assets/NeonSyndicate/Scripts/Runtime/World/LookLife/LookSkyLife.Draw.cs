using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Drawing of the flying life: one instanced call for the rays, one for the moths or the dragonflies, one for the
    /// drifter and one for its shadow, all with Resources/Look/Shaders/LookFlyer.shader, which beats the wings on the
    /// graphics card. The meshes are the kit parts fly_ray, fly_small (level 0 moth, 1 dragonfly) and fly_drifter.
    /// A part or the shader that is missing is reported once and that kind is simply not drawn.
    /// </summary>
    public sealed partial class LookSkyLife
    {
        public const string ShaderFile = "LookFlyer", ShaderName = "NeonSyndicate/Look Flyer";
        public const string RayPart = "fly_ray", SmallPart = "fly_small", DrifterPart = "fly_drifter";

        private static readonly int IdA = Shader.PropertyToID("_FlA"), IdB = Shader.PropertyToID("_FlB"), ShadowId = Shader.PropertyToID("_Shadow");

        // The glass of the four families (Ember, Storm, Void, Glass), the warm lantern and the drifter's amber.
        private static readonly Color[] Glass = { new Color(1.0f, 0.36f, 0.05f), new Color(0.08f, 0.85f, 0.80f), new Color(0.52f, 0.20f, 1.0f), new Color(0.20f, 0.58f, 1.0f) };
        private static readonly Color Lantern = new Color(1.0f, 0.62f, 0.16f);

        private static Shader _shader;
        private static bool _looked, _warned;

        private readonly Matrix4x4[] _rayPut = new Matrix4x4[SkyLifeRules.MaxFlyers], _smallPut = new Matrix4x4[SkyLifeRules.MaxMoths], _onePut = new Matrix4x4[1];
        private readonly Vector4[] _rayA = new Vector4[SkyLifeRules.MaxFlyers], _rayB = new Vector4[SkyLifeRules.MaxFlyers];
        private readonly Vector4[] _smallA = new Vector4[SkyLifeRules.MaxMoths], _smallB = new Vector4[SkyLifeRules.MaxMoths];
        private readonly Vector4[] _oneA = new Vector4[1], _oneB = new Vector4[1];
        private readonly float[] _bank = new float[SkyLifeRules.MaxFlyers], _yaw = new float[SkyLifeRules.MaxFlyers];
        private readonly int[] _order = new int[LandmarkRules.Count + 1];
        private MaterialPropertyBlock _rayBlock, _smallBlock, _oneBlock;
        private Material _rayMat, _smallMat, _drifterMat, _shadowMat;
        private Mesh _box;

        private static void ResetDraw()
        {
            _shader = null;
            _looked = false;
            _warned = false;
        }

        private void FreeDraw()
        {
            // The meshes of the parts belong to the kit; the materials and the box were made here.
            if (_rayMat != null) Destroy(_rayMat);
            if (_smallMat != null) Destroy(_smallMat);
            if (_drifterMat != null) Destroy(_drifterMat);
            if (_shadowMat != null) Destroy(_shadowMat);
            if (_box != null) Destroy(_box);
        }

        /// <summary>The flyer shader, or null when the Look materials are off or it is missing (said once).</summary>
        private static Shader Find()
        {
            if (_looked) return _shader;
            _looked = true;
            _shader = LookMats.On ? LookMats.LoadShader(ShaderFile, ShaderName) : null;
            if (_shader != null) LookWorld.Ensure();
            return _shader;
        }

        private static Mesh Part(string name, int level)
        {
            if (!LookKit.On) return null;
            LookPart part = LookKit.Get(name);
            if (part == null || part.Levels == null || part.Levels.Length <= level || part.Levels[level] == null)
            {
                if (!_warned) { _warned = true; Log.Warn("Sky life: kit part " + name + " is missing; that flyer is not drawn."); }
                return null;
            }
            return part.Levels[level];
        }

        private static Material Make(string name, Vector4 wave, float ribs, float day, float night, float eyeShare, Color stone)
        {
            Shader s = Find();
            if (s == null) return null;
            Material m = new Material(s) { name = name, enableInstancing = true };
            m.SetVector("_Wave", wave);
            m.SetFloat("_Ribs", ribs);
            m.SetFloat("_DayGlow", day);
            m.SetFloat("_NightGlow", night);
            m.SetFloat("_EyeShare", eyeShare);
            m.SetColor("_Stone", stone);
            return m;
        }

        private static RenderParams Params(Material mat, Bounds bounds, MaterialPropertyBlock block)
        {
            return new RenderParams(mat)
            {
                layer = Layers.World,
                worldBounds = bounds,
                receiveShadows = false,
                shadowCastingMode = ShadowCastingMode.Off,
                lightProbeUsage = LightProbeUsage.Off,
                motionVectorMode = MotionVectorGenerationMode.Camera,
                matProps = block
            };
        }

        private static Vector4 Tint(Color c, float lift) { return new Vector4(c.r, c.g, c.b, lift); }

        // ------------------------------------------------------------------ the glass rays

        private void DrawRays(Vector3 eye)
        {
            Mesh mesh = Part(RayPart, 0);
            if (mesh == null) return;
            if (_rayMat == null) _rayMat = Make("Look glass ray", new Vector4(2.2f, 0.22f, 1.6f, 0f), 5f, 0.5f, 1.25f, 0.75f, new Color(0.30f, 0.28f, 0.26f));
            if (_rayMat == null) return;
            int n = 0;
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            if (_debug == 0) n = Fill(_debugFlock, 1, _clock - _debugSince, n, ref lo, ref hi);
            else
            {
                // The flocks nearest to the eye first, until the forty are used up.
                int count = Mathf.Min(_flocks.Count, _order.Length);
                for (int i = 0; i < count; i++) _order[i] = i;
                for (int i = 1; i < count; i++)
                {
                    int k = _order[i], j = i - 1;
                    float d = (_flocks[k].Centre - eye).sqrMagnitude;
                    while (j >= 0 && (_flocks[_order[j]].Centre - eye).sqrMagnitude > d) { _order[j + 1] = _order[j]; j--; }
                    _order[j + 1] = k;
                }
                float reach = Mathf.Min(SkyLifeRules.FlockReach, Settings.ViewDistance);
                for (int i = 0; i < count; i++)
                {
                    RayFlock f = _flocks[_order[i]];
                    if (MathUtil.FlatDistance(f.Centre, eye) > reach) break;
                    n = Fill(f, _flockLand[_order[i]], _clock, n, ref lo, ref hi);
                }
            }
            if (n == 0) return;
            if (_rayBlock == null) _rayBlock = new MaterialPropertyBlock();
            _rayBlock.SetVectorArray(IdA, _rayA);
            _rayBlock.SetVectorArray(IdB, _rayB);
            Bounds bounds = new Bounds((lo + hi) * 0.5f, hi - lo + Vector3.one * 16f);
            Graphics.RenderMeshInstanced(Params(_rayMat, bounds, _rayBlock), mesh, 0, _rayPut, n);
            LastRays = n;
            LastCalls++;
            LastTriangles += n * (int)(mesh.GetIndexCount(0) / 3);
        }

        /// <summary>Puts the rays of one flock into the arrays from slot n on; returns the next free slot.</summary>
        private int Fill(RayFlock f, int land, float time, int n, ref Vector3 lo, ref Vector3 hi)
        {
            Color glass = Glass[Mathf.Clamp((int)LandmarkRules.Get(land).Family, 0, 3)];
            float dt = Mathf.Max(Time.deltaTime, 1e-3f);
            for (int i = 0; i < f.Count && n < SkyLifeRules.MaxFlyers; i++, n++)
            {
                Vector3 p = SkyLifeRules.Ray(f, i, time), way = SkyLifeRules.Heading(f, i, time);
                // The lean into the turn comes from how fast the heading turns; it is eased so it never snaps.
                float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                float turn = Mathf.DeltaAngle(_yaw[n], yaw) * Mathf.Deg2Rad / dt;
                _yaw[n] = yaw;
                float lean = Mathf.Clamp(turn * f.Speed / 9.81f * 1.5f, -0.75f, 0.75f);
                _bank[n] = Mathf.Abs(turn) > 6f ? _bank[n] : Mathf.Lerp(_bank[n], lean, Mathf.Clamp01(dt * 2.5f));
                float beat = SkyLifeRules.Beat(f, i, time), span = SkyLifeRules.Span(land, i);
                Quaternion turnTo = Quaternion.LookRotation(way, Vector3.up) * Quaternion.AngleAxis(-_bank[n] * Mathf.Rad2Deg, Vector3.forward);
                float size = span / 4f;
                _rayPut[n] = Matrix4x4.TRS(p, turnTo, new Vector3(size, size, size));
                _rayA[n] = new Vector4(i * 1.3f + land, 1.6f + 0.15f * (i % 3), 0.30f * beat, 1f);
                _rayB[n] = Tint(glass, 0.05f + 0.07f * (1f - beat));
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
            }
            return n;
        }

        // ------------------------------------------------------------------ lantern moths and glass dragonflies

        private void DrawSmall(Vector3 eye, Vector3 player, float night)
        {
            bool reduced = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            bool moths = _debug == 1 || SkyLifeRules.MothsOut(night, reduced);
            bool flies = !moths && _debug != 1 && SkyLifeRules.DragonfliesOut(night);
            if (!moths && !flies) return;
            Mesh mesh = Part(SmallPart, moths ? 0 : 1);
            if (mesh == null) return;
            if (_smallMat == null) _smallMat = Make("Look lantern moth", new Vector4(0.3f, 0f, 0f, 0f), 3f, 0.9f, 1.7f, 0.8f, new Color(0.30f, 0.28f, 0.26f));
            if (_smallMat == null) return;
            int n = 0;
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            Color land = Glass[Mathf.Clamp((int)LookLandmarks.Family(player), 0, 3)];
            if (moths)
            {
                if (_debug == 1) { _lights.Clear(); _lights.Add(_debugAt); }
                else if (_clock >= _nextLights) { _nextLights = _clock + 1f; FindLights(player); }
                if (_lights.Count == 0) return;
                bool struck = Time.time - _struckAt < 0.4f;
                for (int l = 0; l < _lights.Count; l++)
                {
                    float d = MathUtil.FlatDistance(player, _lights[l]);
                    if (_clock - _fright[l] > 5.6f && SkyLifeRules.Startles(_playerSpeed, d, struck)) _fright[l] = _clock;
                }
                for (int i = 0; i < SkyLifeRules.MaxMoths; i++, n++)
                {
                    int l = i % _lights.Count;
                    Vector3 away = _lights[l] - player;
                    away.y = 0f;
                    away = away.sqrMagnitude > 1e-3f ? away.normalized : Vector3.forward;
                    float scatter = SkyLifeRules.Scatter(_clock - _fright[l]);
                    Vector3 p = SkyLifeRules.Moth(_lights[l], i, _clock, scatter, away), q = SkyLifeRules.Moth(_lights[l], i, _clock + 0.08f, scatter, away);
                    Put(n, p, q - p, 38f, 1f, new Vector4(i * 2.1f, 58f, 1.05f, 1f), Tint(i % 3 == 2 ? land : Lantern, 0.3f), ref lo, ref hi);
                }
            }
            else
            {
                if (_clock >= _nextPatches) { _nextPatches = _clock + 2.5f; FindPatches(player); }
                if (_patchCount == 0) return;
                for (int i = 0; i < SkyLifeRules.MaxDragonflies; i++, n++)
                {
                    Vector3 patch = _patches[i % _patchCount];
                    Vector3 p = SkyLifeRules.Dragonfly(patch, i, _clock), q = SkyLifeRules.Dragonfly(patch, i, _clock + 0.1f);
                    Vector3 way = q - p;
                    // While it hangs it keeps looking the way it came.
                    if (way.sqrMagnitude < 1e-5f) way = new Vector3(Mathf.Sin(i * 2.3f), 0f, Mathf.Cos(i * 2.3f));
                    Put(n, p, way, 4f, 1.25f, new Vector4(i * 1.7f, 75f, 0.9f, 1f), Tint(i % 2 == 0 ? land : Glass[1], 0.1f), ref lo, ref hi);
                }
            }
            if (n == 0) return;
            if (_smallBlock == null) _smallBlock = new MaterialPropertyBlock();
            _smallBlock.SetVectorArray(IdA, _smallA);
            _smallBlock.SetVectorArray(IdB, _smallB);
            Bounds bounds = new Bounds((lo + hi) * 0.5f, hi - lo + Vector3.one * 2f);
            Graphics.RenderMeshInstanced(Params(_smallMat, bounds, _smallBlock), mesh, 0, _smallPut, n);
            LastSmall = n;
            LastCalls++;
            LastTriangles += n * (int)(mesh.GetIndexCount(0) / 3);
        }

        private void Put(int n, Vector3 p, Vector3 way, float nose, float size, Vector4 a, Vector4 b, ref Vector3 lo, ref Vector3 hi)
        {
            way.y = 0f;
            Quaternion turn = (way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way, Vector3.up) : Quaternion.identity) * Quaternion.AngleAxis(-nose, Vector3.right);
            _smallPut[n] = Matrix4x4.TRS(p, turn, new Vector3(size, size, size));
            _smallA[n] = a;
            _smallB[n] = b;
            lo = Vector3.Min(lo, p);
            hi = Vector3.Max(hi, p);
        }

        // ------------------------------------------------------------------ the great drifter and its shadow

        private void DrawDrifter(Camera cam, Vector3 eye, Vector3 player, float night, float rain)
        {
            Vector3 at, way;
            if (_debug == 2)
            {
                // Side on, 150 m ahead, sliding slowly to the right.
                way = new Vector3(_debugWay.z, 0f, -_debugWay.x);
                at = _debugAt + way * (4f * (_clock - _debugSince) - 20f);
            }
            else
            {
                if (_debug != 4 || rain >= SkyDriftRules.RainGone) return;
                int crossing = SkyLifeRules.Crossing(_clock);
                if (crossing != _crossing)
                {
                    // Each crossing leans towards where the player is when it begins.
                    _crossing = crossing;
                    _toPlayer = new Vector3(player.x, 0f, player.z);
                    _along = -1f;
                }
                DrifterSpot spot = SkyLifeRules.Drifter(_clock, Vector3.zero, _toPlayer, SkyLifeRules.DrifterHalf(Settings.ViewDistance));
                if (!spot.Visible) return;
                if (SkyLifeRules.CallDue(_along, spot.Along)) Call(spot.Position, eye);
                _along = spot.Along;
                at = spot.Position;
                way = spot.Forward;
            }
            Mesh mesh = Part(DrifterPart, 0);
            if (mesh == null) return;
            if (_drifterMat == null)
            {
                _drifterMat = Make("Look great drifter", new Vector4(1.3f, 1.6f, 1.5f, 1f), 7f, 0.5f, 1.5f, 0.75f, new Color(0.42f, 0.40f, 0.37f));
                if (_drifterMat != null) { _drifterMat.SetColor("_Dark", new Color(0.040f, 0.038f, 0.036f)); _drifterMat.SetColor("_Moss", new Color(0.13f, 0.23f, 0.06f)); }
            }
            if (_drifterMat == null) return;
            DrifterInSky = true;
            // It rolls and noses a little as it swims.
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up) * Quaternion.Euler(2.5f * Mathf.Sin(_clock * 0.17f), 0f, 3.5f * Mathf.Sin(_clock * 0.11f));
            _onePut[0] = Matrix4x4.TRS(at, turn, Vector3.one);
            _oneA[0] = new Vector4(0.6f, 0.5f, 0.16f, 1f);
            _oneB[0] = Tint(Lantern, 0.03f);
            if (_oneBlock == null) _oneBlock = new MaterialPropertyBlock();
            _oneBlock.SetVectorArray(IdA, _oneA);
            _oneBlock.SetVectorArray(IdB, _oneB);
            Graphics.RenderMeshInstanced(Params(_drifterMat, new Bounds(at + way * -20f, Vector3.one * 160f), _oneBlock), mesh, 0, _onePut, 1);
            LastCalls++;
            LastTriangles += (int)(mesh.GetIndexCount(0) / 3);

            // The soft shadow under it when the sun is out: a box that dims what lies inside it, in the drifter's outline.
            Vector3 sun = Game.Atmo != null ? Game.Atmo.SunDir : Vector3.up;
            float strength = SkyLifeRules.ShadowStrength(sun.y, night, rain);
            if (strength < 0.03f) return;
            Vector3 spot2 = SkyLifeRules.ShadowSpot(at, sun, player.y);
            if (MathUtil.FlatDistance(spot2, eye) > Settings.ViewDistance) return;
            if (_shadowMat == null)
            {
                Shader s = Find();
                if (s == null) return;
                _shadowMat = new Material(s) { name = "Look drifter shadow", enableInstancing = true, renderQueue = 2601 };
                _shadowMat.EnableKeyword("_FLYER_SHADOW");
                _shadowMat.SetFloat("_SrcBlend", (float)BlendMode.DstColor);
                _shadowMat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                _shadowMat.SetFloat("_ZWrite", 0f);
                _shadowMat.SetFloat("_ZTest", (float)CompareFunction.Always);
                _shadowMat.SetFloat("_Cull", (float)CullMode.Front);
            }
            if (_box == null) _box = Box();
            _shadowMat.SetColor(ShadowId, new Color(0.40f, 0.44f, 0.56f, 0.62f * strength));
            Matrix4x4 put = Matrix4x4.TRS(spot2, Quaternion.LookRotation(way, Vector3.up), new Vector3(68f, 240f, 70f));
            Graphics.RenderMesh(Params(_shadowMat, new Bounds(spot2, new Vector3(110f, 240f, 110f)), null), _box, 0, put);
            LastCalls++;
            LastTriangles += 12;
        }

        /// <summary>A cube of side 1 about its middle, faces outward.</summary>
        private static Mesh Box()
        {
            Mesh m = new Mesh { name = "Sky life shadow box" };
            const float h = 0.5f;
            m.vertices = new[]
            {
                new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, h, -h), new Vector3(-h, h, -h),
                new Vector3(-h, -h, h), new Vector3(h, -h, h), new Vector3(h, h, h), new Vector3(-h, h, h)
            };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 3, 6, 2, 3, 7, 6, 0, 4, 7, 0, 7, 3, 1, 2, 6, 1, 6, 5 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
