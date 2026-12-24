using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The night look (F4): a cool fill from the side of the moon on everything outdoors, a pool of coloured light on the
    /// ground at the foot of the crystals nearest the eye, and soot round the nearest fires. Nothing here is a real light:
    /// every frame a handful of shader globals are set (LookCommon.hlsl: _LookMoon, _LookPool, _LookSoot) and the look
    /// shaders add the light themselves. Crystals report themselves through Note (LookField does it for kit crystals).
    /// When this never starts the globals stay zero and every shader draws as it did before.
    /// </summary>
    public sealed class LookNight : MonoBehaviour
    {
        private static readonly int MoonId = Shader.PropertyToID("_LookMoon"), MoonDirId = Shader.PropertyToID("_LookMoonDir");
        private static readonly int PoolId = Shader.PropertyToID("_LookPool"), TintId = Shader.PropertyToID("_LookPoolTint");
        private static readonly int SootId = Shader.PropertyToID("_LookSoot"), CountId = Shader.PropertyToID("_LookNightCount");

        private static LookNight _instance;
        private static readonly List<Vector4> Spots = new List<Vector4>(1024);
        private static readonly List<byte> Families = new List<byte>(1024);
        private static readonly Dictionary<long, List<int>> Grid = new Dictionary<long, List<int>>();
        private static readonly List<Vector4> Fires = new List<Vector4>(64);
        private static bool _warned;

        private readonly List<int> _near = new List<int>(256), _picks = new List<int>(LookNightRules.MostPools + 1);
        private readonly List<float> _dist = new List<float>(LookNightRules.MostPools + 1);
        private readonly Vector4[] _pool = new Vector4[LookNightRules.MostPools], _tint = new Vector4[LookNightRules.MostPools];
        private readonly Vector4[] _soot = new Vector4[LookNightRules.MostFires];
        private Vector3 _eye = Vector3.one * 1e9f;
        private float _next, _cut = LookNightRules.PoolSight;
        private int _known = -1;

        /// <summary>How many crystals have reported themselves, and how many pools and fires the last frame drew.</summary>
        public static int Crystals { get { return Spots.Count; } }
        public static int LastPools { get; private set; }
        public static int LastFires { get; private set; }

        /// <summary>Forgets everything and switches the night terms off (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _warned = false;
            Spots.Clear();
            Families.Clear();
            Grid.Clear();
            Fires.Clear();
            LastPools = LastFires = 0;
            Shader.SetGlobalVector(MoonId, Vector4.zero);
            Shader.SetGlobalVector(CountId, Vector4.zero);
        }

        /// <summary>Starts the night look (safe to call again). The braziers of the city give the first soot.</summary>
        public static void Begin(CityLayout layout)
        {
            if (_instance == null && Application.isPlaying && LookMats.On) _instance = new GameObject("Look night").AddComponent<LookNight>();
            if (layout == null || Fires.Count > 0) return;
            foreach (Vector3 p in layout.BrazierSpots) NoteFire(new Vector3(p.x, p.y + 1.1f, p.z), 0.9f);
        }

        /// <summary>
        /// A grown crystal stands here: foot is where it meets the ground, height its size in metres, family one of
        /// "ember", "storm", "void", "glass" (older style names are mapped). Small crystals are ignored.
        /// </summary>
        public static void Note(Vector3 foot, float height, string family)
        {
            if (height < LookNightRules.SmallestGlow || foot.y > 700f || foot.y < -30f) return;
            if (_instance == null) Begin(null);
            int index = Spots.Count;
            Spots.Add(new Vector4(foot.x, foot.y, foot.z, LookNightRules.PoolReach(height)));
            Families.Add((byte)LookNightRules.FamilyIndex(LookMats.Family(family)));
            long key = LookNightRules.Key(foot.x, foot.z);
            List<int> cell;
            if (!Grid.TryGetValue(key, out cell)) { cell = new List<int>(4); Grid.Add(key, cell); }
            cell.Add(index);
        }

        /// <summary>The same for a kit part placed with a matrix (called by LookField for the parts LookNightRules.Glows names).</summary>
        public static void Note(Matrix4x4 m, string family)
        {
            Note(new Vector3(m.m03, m.m13, m.m23), ((Vector3)m.GetColumn(1)).magnitude, family);
        }

        /// <summary>A fire burns here (a brazier, a torch on a wall): the stone round it is sooted. size: the flame in metres.</summary>
        public static void NoteFire(Vector3 at, float size)
        {
            Fires.Add(new Vector4(at.x, at.y, at.z, LookNightRules.SootReach(size)));
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            Shader.SetGlobalVector(MoonId, Vector4.zero);
            Shader.SetGlobalVector(CountId, Vector4.zero);
        }

        private void LateUpdate()
        {
            Camera cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam : Camera.main;
            if (cam == null) return;
            try { Tick(cam.transform.position); }
            catch (System.Exception e)
            {
                if (!_warned) Log.Warn("Look night: switched off (" + e.Message + ")");
                _warned = true;
                Shader.SetGlobalVector(MoonId, Vector4.zero);
                Shader.SetGlobalVector(CountId, Vector4.zero);
                enabled = false;
            }
        }

        private void Tick(Vector3 eye)
        {
            Atmosphere atmo = Game.Atmo;
            float night = atmo != null ? atmo.NightFactor : 0f;
            // Clouds and the Inner World take the moon away; some of its fill stays, as the sky still glows a little.
            float moonUp = atmo != null && atmo.Moon != null && night > 0.05f ? Mathf.Clamp01(atmo.Moon.intensity / (0.48f * night)) : 1f;
            Vector4 moon = LookNightRules.Moon(night, 0f) * Mathf.Lerp(0.4f, 1f, moonUp);
            Shader.SetGlobalVector(MoonId, moon);
            Shader.SetGlobalVector(MoonDirId, LookNightRules.MoonFrom(atmo != null ? atmo.MoonDir : Vector3.up));

            float now = Time.unscaledTime;
            if (now >= _next || (eye - _eye).sqrMagnitude > 4f || _known != Spots.Count)
            {
                _next = now + 0.5f;
                _eye = eye;
                _known = Spots.Count;
                Gather(eye);
            }
            int pools = 0;
            if (night > 0.02f)
            {
                for (int i = 0; i < _picks.Count; i++)
                {
                    Vector4 s = Spots[_picks[i]];
                    float dx = s.x - eye.x, dy = s.y - eye.y, dz = s.z - eye.z;
                    float fade = LookNightRules.PoolFade(Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy + dz * dz) - s.w), _cut) * night;
                    if (fade <= 0.003f) continue;
                    Vector3 c = LookNightRules.Family(LookNightRules.FamilyName(Families[_picks[i]])).Pool * fade;
                    _pool[pools] = s;
                    _tint[pools] = new Vector4(c.x, c.y, c.z, 0f);
                    pools++;
                }
            }
            int fires = NearestFires(eye);
            if (pools > 0) { Shader.SetGlobalVectorArray(PoolId, _pool); Shader.SetGlobalVectorArray(TintId, _tint); }
            if (fires > 0) Shader.SetGlobalVectorArray(SootId, _soot);
            Shader.SetGlobalVector(CountId, new Vector4(pools, fires, 0f, 0f));
            LastPools = pools;
            LastFires = fires;
        }

        /// <summary>The crystals of the grid squares round the eye, then the nearest few of them.</summary>
        private void Gather(Vector3 eye)
        {
            _near.Clear();
            int reach = Mathf.CeilToInt((LookNightRules.PoolSight + 14f) / LookNightRules.GridCell);
            int cx = Mathf.FloorToInt(eye.x / LookNightRules.GridCell), cz = Mathf.FloorToInt(eye.z / LookNightRules.GridCell);
            for (int x = cx - reach; x <= cx + reach; x++)
                for (int z = cz - reach; z <= cz + reach; z++)
                {
                    List<int> cell;
                    if (Grid.TryGetValue(((long)x << 32) ^ (uint)z, out cell)) _near.AddRange(cell);
                }
            _cut = LookNightRules.Pick(eye, Spots, _near, LookNightRules.MostPools, _picks, _dist);
        }

        private int NearestFires(Vector3 eye)
        {
            int n = 0;
            float far = 60f * 60f;
            for (int i = 0; i < Fires.Count; i++)
            {
                Vector4 f = Fires[i];
                float d = (f.x - eye.x) * (f.x - eye.x) + (f.y - eye.y) * (f.y - eye.y) + (f.z - eye.z) * (f.z - eye.z);
                if (d > far) continue;
                if (n < _soot.Length) { _soot[n++] = f; continue; }
                // Full: the new fire takes the place of the furthest one kept, when it is nearer.
                int worst = 0;
                float worstD = 0f;
                for (int k = 0; k < n; k++)
                {
                    float dk = (_soot[k].x - eye.x) * (_soot[k].x - eye.x) + (_soot[k].y - eye.y) * (_soot[k].y - eye.y) + (_soot[k].z - eye.z) * (_soot[k].z - eye.z);
                    if (dk > worstD) { worstD = dk; worst = k; }
                }
                if (d < worstD) _soot[worst] = f;
            }
            return n;
        }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// Takes the player to a place where this work shows and sets the hour: 0 the Strip's crystals at night, 1 a court at
        /// night, 2 a wall foot by day, 3 the Steppe by day, 4 the Barrens at night. Returns where he stands and looks.
        /// </summary>
        public static LandmarkView DebugGo(int n)
        {
            CityLayout layout = Game.Layout;
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            Vector3 stand, look;
            float hour;
            switch (n)
            {
                case 0: { Vector3 at = LookLandmarks.At(1); if (at == Vector3.zero) at = LandmarkRules.Get(1).Target; stand = at + new Vector3(-46f, 0f, -38f); look = at; hour = 23f; break; }
                case 1: stand = new Vector3(7.5f, 0f, -12f); look = new Vector3(-30f, 0f, 14f); hour = 23f; break;
                case 2: stand = new Vector3(-6f, 0f, 112f); look = new Vector3(-6f, 0f, 152f); hour = 13f; break;
                case 3: stand = LookWildDetail.Sight(WildBiome.ScrubSteppe, out look); hour = 13f; break;
                default: stand = LookWildDetail.Sight(WildBiome.CrystalBarrens, out look); hour = 23f; break;
            }
            stand.y = (layout != null ? LookRoadPlan.GroundAt(layout, wilds, stand) : 0f) + 0.1f;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(stand.x, stand.y + 60f, stand.z), Vector3.down, out hit, 200f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) stand.y = hit.point.y + 0.1f;
            Vector3 aim = new Vector3(look.x - stand.x, 0f, look.z - stand.z);
            LandmarkView view = new LandmarkView { Ok = true, Stand = stand, Look = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector3.forward };
            view.Yaw = Mathf.Atan2(view.Look.x, view.Look.z) * Mathf.Rad2Deg;
            if (Game.Atmo != null) { Game.Atmo.SetWeather(Weather.Clear, true); Game.Atmo.SetTime(hour); }
            if (Game.Player != null) Game.Player.Teleport(stand, view.Yaw);
            if (Game.Cam != null) Game.Cam.SnapBehindPlayer();
            return view;
        }
    }
}
