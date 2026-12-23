using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The rain you see and hear: drops near and far, sheets that drift with the wind, splashes, water running off the roof
    /// edges near the player, puddles that fill and dry, and storms with bolts, lit clouds and thunder that arrives late.
    /// One mesh and one draw. A few rays per frame keep a small map of the roofs around the camera, so it never rains into
    /// a room. The old thin particle rain stays for the presets without look shaders. Snow is not touched.
    /// </summary>
    [DefaultExecutionOrder(31500)]
    public sealed class LookRain : MonoBehaviour
    {
        private const string ShaderName = "NeonSyndicate/Look Rain";
        private const float Below = 40f, Above = 45f;
        private static readonly int PuddleId = Shader.PropertyToID("_LookPuddle"), BoltId = Shader.PropertyToID("_LookBolt");
        private static readonly int FallId = Shader.PropertyToID("_Fall"), DropId = Shader.PropertyToID("_Drop"), EyeId = Shader.PropertyToID("_Eye");
        private static readonly int MoveAId = Shader.PropertyToID("_MoveA"), MoveBId = Shader.PropertyToID("_MoveB"), MoveCId = Shader.PropertyToID("_MoveC");
        private static readonly int DripsId = Shader.PropertyToID("_Drips"), BoltPointsId = Shader.PropertyToID("_Bolt"), GlowId = Shader.PropertyToID("_BoltGlow");

        private static LookRain _instance;
        private static float _falling, _fill, _roof;
        private static bool _drawing;

        private readonly LookRainGrid _grid = new LookRainGrid();
        private readonly Vector4[] _drips = new Vector4[LookRainRules.MaxEdges], _bolt = new Vector4[LookRainRules.BoltPoints];
        private readonly float[] _thunderAt = new float[4], _thunderFar = new float[4];
        private Material _material;
        private Mesh _mesh;
        private Texture2D _map;
        private LookRainAmount _amount;
        private GraphicsPreset _preset = (GraphicsPreset)(-1);
        private Vector3 _moveA, _moveB, _moveC, _eye, _eyeSpeed;
        private float _base, _run, _strike = 9f, _strikeLight, _nextUp;
        private int _edge, _drip;
        private bool _tried, _seen, _overhead, _rush, _dripsMoved = true;
        private float _overheadAt;

        /// <summary>The live rain, or null before the boot.</summary>
        public static LookRain Instance { get { return _instance; } }
        /// <summary>True while the new rain is on screen; the old particles rest then.</summary>
        public static bool Drawing { get { return _drawing; } }
        /// <summary>Rain falling now, 0 to 1 (0 in the Frostline, where it snows, and in the Veil).</summary>
        public static float Falling { get { return _falling; } }
        /// <summary>How full the puddles are, 0 to 1.</summary>
        public static float Puddles { get { return _fill; } }
        /// <summary>How much roof is over the camera, 0 to 1.</summary>
        public static float Roof { get { return _roof; } }
        /// <summary>1 while the old particle rain is needed.</summary>
        public static float OldRain { get { return _drawing ? 0f : 1f; } }
        /// <summary>How loud the open rain is: a roof takes most of it away.</summary>
        public static float Heard { get { return _drawing ? LookRainRules.OpenSound(_roof) : 1f; } }
        /// <summary>How bright a strike lights the world at once; hardly at all with reduced effects.</summary>
        public static float Flash { get { return Calm ? 0.12f : 1f; } }

        private static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        public static void ResetStatics()
        {
            _instance = null;
            _falling = _fill = _roof = 0f;
            _drawing = false;
            LookRainSounds.ResetStatics();
        }

        /// <summary>The weather tells how much rain falls, every frame (called by LookWorld.Tick).</summary>
        public static void Feed(float rain, float dt)
        {
            _falling = rain;
            float storm = Game.Atmo != null ? Game.Atmo.StormAmount : 0f;
            _fill = LookRainRules.Fill(_fill, rain, storm, dt);
            Shader.SetGlobalFloat(PuddleId, _fill);
        }

        /// <summary>Fills or empties the puddles at once (an instant weather change and the picture runs).</summary>
        public static void Snap(float wet)
        {
            _fill = Mathf.Clamp01(wet) * 0.8f;
            Shader.SetGlobalFloat(PuddleId, _fill);
        }

        /// <summary>For the F2 menu and tests in Play mode: heavy rain (or a storm) at once, with full puddles.</summary>
        public static void Force(bool storm)
        {
            if (Game.Atmo == null) return;
            Game.Atmo.SetWeather(storm ? Weather.Storm : Weather.Rain, true);
            Snap(1f);
            if (storm) Game.Atmo.StrikeNow();
        }

        /// <summary>Called by the weather when lightning strikes. False when the old thunder should play instead.</summary>
        public static bool Strike()
        {
            if (_instance == null || !_drawing) return false;
            _instance.Bolt();
            return true;
        }

        /// <summary>Called once at boot.</summary>
        public void Init()
        {
            _instance = this;
            for (int i = 0; i < _thunderAt.Length; i++) _thunderAt[i] = -1f;
            LookRainSounds.Begin(transform);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_map != null) Destroy(_map);
            if (_material != null) Destroy(_material);
            if (_instance == this) { _instance = null; _drawing = false; }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            _run = LookRainRules.RunOff(_run, _falling, dt);
            bool wanted = (_falling > 0.01f || _run > 0.02f) && cam != null && cam.isActiveAndEnabled && LookMats.On && Ready();
            Vector3 eye = cam != null ? cam.transform.position : _eye;
            // The rooms far above the city and the halls below it have no weather.
            if (eye.y > 700f || (Game.Atmo != null && Game.Atmo.UnderAmount > 0.5f)) wanted = false;
            _drawing = wanted;
            float storm = Game.Atmo != null ? Game.Atmo.StormAmount : 0f;
            if (wanted)
            {
                Follow(eye, dt);
                Look(eye);
                Edges(eye);
                Draw(cam, eye, storm, dt);
            }
            else
            {
                _seen = false;
                _roof = Mathf.MoveTowards(_roof, 0f, dt);
            }
            Thunder(dt);
            LookRainSounds.Tick(wanted ? _falling : 0f, storm, _roof, wanted ? _run : 0f, NearestDrip(eye), dt);
        }

        private bool Ready()
        {
            if (!_tried)
            {
                _tried = true;
                Shader s = Resources.Load<Shader>("Look/Shaders/LookRain");
                if (s == null) s = Shader.Find(ShaderName);
                if (s != null && s.isSupported && SystemInfo.SupportsTextureFormat(TextureFormat.RFloat))
                {
                    _material = new Material(s) { name = "Look rain" };
                    _map = new Texture2D(LookRainGrid.Size, LookRainGrid.Size, TextureFormat.RFloat, false, true) { name = "Look rain roofs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                    _material.SetTexture("_RainMap", _map);
                    _material.SetVector("_MapSize", new Vector4(0f, 1f / LookRainGrid.Cell, LookRainGrid.Size, 0f));
                }
                else Log.Warn("Look rain shader is missing or not supported; the older rain stays.");
            }
            if (_material == null) return false;
            if (_mesh == null || _preset != Settings.Graphics)
            {
                _preset = Settings.Graphics;
                _amount = LookRainRules.Amount(_preset);
                if (_mesh != null) Destroy(_mesh);
                _mesh = Build(_amount);
                for (int i = 0; i < _drips.Length; i++) _drips[i] = Vector4.zero;
                _dripsMoved = true;
            }
            return true;
        }

        /// <summary>The one mesh: every quad carries random numbers, the shader gives it its place.</summary>
        private static Mesh Build(LookRainAmount n)
        {
            int quads = n.Quads, v = 0;
            Vector3[] places = new Vector3[quads * 4];
            Vector4[] corners = new Vector4[quads * 4];
            int[] triangles = new int[quads * 6];
            GRand r = new GRand(90210);
            for (int q = 0; q < quads; q++)
            {
                int kind, i = q;
                Vector3 p = new Vector3(r.Value(), r.Value(), r.Value());
                float own = r.Value();
                if (i < n.Near) { kind = 0; own = i / (float)n.Near; }
                else if ((i -= n.Near) < n.Mid) { kind = 1; own = i / (float)n.Mid; }
                else if ((i -= n.Mid) < n.Curtains) kind = 2;
                else if ((i -= n.Curtains) < n.Splashes) { kind = 3; own = i / (float)n.Splashes; }
                else if ((i -= n.Splashes) < n.Edges * LookRainRules.DropsPerEdge) { kind = 4; p.x = i / LookRainRules.DropsPerEdge; }
                else if ((i -= n.Edges * LookRainRules.DropsPerEdge) < n.Edges) { kind = 5; p.x = i; }
                else { kind = 6; p.x = i - n.Edges; }
                for (int c = 0; c < 4; c++)
                {
                    places[v + c] = p;
                    corners[v + c] = new Vector4(c == 1 || c == 2 ? 1f : -1f, c >= 2 ? 1f : 0f, own, kind);
                }
                int t = q * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
                v += 4;
            }
            Mesh m = new Mesh { name = "Look rain", indexFormat = v > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = places;
            m.SetUVs(0, corners);
            m.SetTriangles(triangles, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>The camera's own speed slants the drops; a jump to another place does not.</summary>
        private void Follow(Vector3 eye, float dt)
        {
            Vector3 step = eye - _eye;
            bool jump = !_seen || step.sqrMagnitude > 400f;
            if (jump || Mathf.Abs(eye.y - _base) > 18f)
            {
                _grid.Clear();
                _rush = true;
                _base = eye.y;
                _edge = 0;
                if (jump) { for (int i = 0; i < _drips.Length; i++) _drips[i] = Vector4.zero; _dripsMoved = true; _eyeSpeed = Vector3.zero; }
            }
            else if (dt > 1e-4f) _eyeSpeed = Vector3.Lerp(_eyeSpeed, Vector3.ClampMagnitude(step / dt, 40f), 1f - Mathf.Exp(-8f * dt));
            _eye = eye;
            _seen = true;
        }

        // ------------------------------------------------------------------ roofs

        private void Look(Vector3 eye)
        {
            _grid.Move(eye.x, eye.z);
            if (Time.time >= _nextUp)
            {
                _nextUp = Time.time + 0.2f;
                RaycastHit up;
                // Some rooms have a ceiling that can only be met from below.
                _overhead = Physics.Raycast(eye, Vector3.up, out up, Above, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                _overheadAt = _overhead ? up.point.y : 0f;
            }
            int rays = _grid.Full ? Mathf.Max(4, _amount.Rays / 4) : _amount.Rays, slot;
            if (_grid.Full) _rush = false;
            if (_rush) rays *= 3;
            float x, z;
            while (rays-- > 0 && _grid.Next(out slot, out x, out z))
            {
                RaycastHit h;
                float top = Physics.Raycast(new Vector3(x, eye.y + Above, z), Vector3.down, out h, Above + Below, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? h.point.y : LookRainGrid.Open;
                // Under the open sky by this look, but the camera stands under something: look up from the floor as well.
                if (_overhead && top < eye.y + 0.4f && (x - eye.x) * (x - eye.x) + (z - eye.z) * (z - eye.z) < 200f)
                {
                    rays--;
                    float floor = Mathf.Max(top, eye.y - 2.5f) + 0.6f;
                    if (Physics.Raycast(new Vector3(x, floor, z), Vector3.up, out h, Mathf.Max(3f, _overheadAt - floor + 4f), Layers.WorldMask, QueryTriggerInteraction.Ignore)) top = h.point.y;
                }
                _grid.Set(slot, top);
            }
            if (_grid.Dirty)
            {
                _grid.Dirty = false;
                _map.SetPixelData(_grid.Heights, 0);
                _map.Apply(false, false);
            }
            float cover = Mathf.Max(_grid.Full || !_overhead ? _grid.Cover(eye) : 1f, Game.Atmo != null ? Game.Atmo.InteriorShelter : 0f);
            _roof = Mathf.MoveTowards(_roof, cover, Time.deltaTime * 2.2f);
        }

        /// <summary>Finds roof edges near the eye, a few cells per frame, and forgets those left behind.</summary>
        private void Edges(Vector3 eye)
        {
            int max = _amount.Edges;
            for (int n = 0; n < 2; n++)
            {
                _drip = (_drip + 1) % max;
                if (_drips[_drip].w <= 0f) continue;
                float dx = _drips[_drip].x - eye.x, dz = _drips[_drip].z - eye.z;
                if (dx * dx + dz * dz > 420f || _drips[_drip].y < eye.y - 9f || _drips[_drip].y > eye.y + 20f) { _drips[_drip] = Vector4.zero; _dripsMoved = true; }
            }
            if (!_grid.Full) return;
            for (int n = 0; n < 18; n++)
            {
                _edge = (_edge + 1) % 620;
                Vector3 high, low;
                if (!_grid.Edge(_edge, eye.y, out high, out low)) continue;
                int free = -1;
                bool taken = false;
                for (int i = 0; i < max && !taken; i++)
                {
                    if (_drips[i].w <= 0f) { if (free < 0) free = i; continue; }
                    float dx = _drips[i].x - (high.x + low.x) * 0.5f, dz = _drips[i].z - (high.z + low.z) * 0.5f;
                    taken = dx * dx + dz * dz < 1.3f;
                }
                if (taken || free < 0) continue;
                _drips[free] = Rim(high, low);
                _dripsMoved = true;
                return;
            }
        }

        /// <summary>The exact rim between a roof cell and the lower cell beside it: four looks halve the gap each time.</summary>
        private static Vector4 Rim(Vector3 high, Vector3 low)
        {
            Vector3 on = high, off = new Vector3(low.x, high.y, low.z);
            for (int i = 0; i < 4; i++)
            {
                Vector3 mid = (on + off) * 0.5f;
                RaycastHit h;
                bool roof = Physics.Raycast(new Vector3(mid.x, high.y + 1f, mid.z), Vector3.down, out h, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                if (roof) on = new Vector3(mid.x, h.point.y, mid.z);
                else off = mid;
            }
            // The carved cornices reach a little further out than the wall that can be touched.
            Vector3 edge = off + MathUtil.Flat(low - high).normalized * 0.22f;
            return new Vector4(edge.x, on.y - 0.04f, edge.z, Mathf.Max(0.5f, on.y - low.y));
        }

        private Vector3 NearestDrip(Vector3 eye)
        {
            Vector3 best = eye + Vector3.up * 1000f;
            float near = float.MaxValue;
            for (int i = 0; i < _amount.Edges; i++)
            {
                if (_drips[i].w <= 0f) continue;
                Vector3 foot = new Vector3(_drips[i].x, _drips[i].y - _drips[i].w, _drips[i].z);
                float d = (foot - eye).sqrMagnitude;
                if (d < near) { near = d; best = foot; }
            }
            return best;
        }

        // ------------------------------------------------------------------ picture

        private void Draw(Camera cam, Vector3 eye, float storm, float dt)
        {
            Vector2 wind = LookRainRules.Wind(Time.time, storm);
            Vector3 drop = new Vector3(wind.x, -LookRainRules.FallSpeed(storm), wind.y);
            _moveA = LookRainRules.Drift(_moveA, drop, LookRainRules.NearBox, dt);
            _moveB = LookRainRules.Drift(_moveB, drop * 0.88f, LookRainRules.MidBox, dt);
            _moveC = LookRainRules.Drift(_moveC, new Vector3(wind.x * 1.3f, drop.y * 0.8f, wind.y * 1.3f), LookRainRules.FarBox, dt);
            float calm = Calm ? 0.6f : 1f, density = LookRainRules.Density(_falling, storm) * calm;
            _material.SetVector(FallId, new Vector4(density, storm, density, _run * calm));
            _material.SetVector(DropId, new Vector4(drop.x, drop.y, drop.z, 0.028f));
            _material.SetVector(EyeId, new Vector4(_eyeSpeed.x * 0.55f, _eyeSpeed.y * 0.55f, _eyeSpeed.z * 0.55f, _strikeLight));
            _material.SetVector(MoveAId, _moveA);
            _material.SetVector(MoveBId, _moveB);
            _material.SetVector(MoveCId, _moveC);
            if (_dripsMoved) { _material.SetVectorArray(DripsId, _drips); _dripsMoved = false; }
            RenderParams rp = new RenderParams(_material)
            {
                camera = cam,
                layer = Layers.World,
                worldBounds = new Bounds(eye, Vector3.one * 1000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
                motionVectorMode = MotionVectorGenerationMode.Camera
            };
            Graphics.RenderMesh(rp, _mesh, 0, Matrix4x4.identity);
        }

        // ------------------------------------------------------------------ lightning

        private void Bolt()
        {
            float far = LookRainRules.StrikeDistance(Random.value);
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            // Three strikes in four stand somewhere in view.
            float yaw = (cam != null ? cam.transform.eulerAngles.y : 0f) + (Random.value < 0.75f ? Random.Range(-38f, 38f) : Random.Range(60f, 300f));
            Vector3 way = MathUtil.DirFromYaw(yaw);
            Shader.SetGlobalVector(BoltId, new Vector4(way.x, 0.34f, way.z, 1f));
            float shown = Mathf.Min(Mathf.Lerp(230f, 460f, Mathf.InverseLerp(LookRainRules.NearestStrike, LookRainRules.FarthestStrike, far)), Mathf.Max(150f, Settings.ViewDistance * 0.7f));
            Vector3 foot = _eye + way * shown;
            foot.y = Mathf.Min(_eye.y, 20f);
            LookRainRules.Bolt(_bolt, foot, shown * 0.62f, MathUtil.RightOf(way), Random.Range(1, 1 << 20));
            if (_material != null) _material.SetVectorArray(BoltPointsId, _bolt);
            _strike = 0f;
            for (int i = 0; i < _thunderAt.Length; i++)
            {
                if (_thunderAt[i] >= 0f) continue;
                _thunderAt[i] = LookRainRules.ThunderDelay(far);
                _thunderFar[i] = far;
                break;
            }
        }

        private void Thunder(float dt)
        {
            _strike += dt;
            _strikeLight = _strike < 1.3f && !Calm ? LookRainRules.Flicker(_strike) : 0f;
            if (_strikeLight > 0.01f && Game.Atmo != null) Game.Atmo.HoldFlash(_strikeLight * 0.9f);
            if (_material != null) _material.SetFloat(GlowId, _strikeLight);
            for (int i = 0; i < _thunderAt.Length; i++)
            {
                if (_thunderAt[i] < 0f) continue;
                _thunderAt[i] -= dt;
                if (_thunderAt[i] < 0f) LookRainSounds.Thunder(_thunderFar[i], _roof);
            }
        }
    }
}
