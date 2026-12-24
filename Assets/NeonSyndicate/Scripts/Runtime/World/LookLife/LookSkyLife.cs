using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The life overhead (sprint F4): flocks of glass rays that circle the seven landmarks and now and then sweep low
    /// along a road, lantern moths at night round the floor roses and risers near the player (a few glass dragonflies
    /// over grass by day), and the great drifter that crosses the map every five minutes. Look only: no gameplay, no
    /// collider, no light, no shadow caster. Where everything flies is decided by the pure SkyLifeRules; this class
    /// only reads the clock, fills arrays and draws them in at most four calls (LookSkyLife.Draw.cs). Hidden indoors,
    /// in the Veil, in the Underheart, on Low quality and with the setting "Sky sights" off; the moths also need
    /// "Reduced effects" off. Started by one line, LookSkyLife.Init(systems); reset through ResetStatics.
    /// </summary>
    public sealed partial class LookSkyLife : MonoBehaviour
    {
        private static LookSkyLife _instance;
        private static bool _wanted = true;
        private static int _debug = 4;

        /// <summary>
        /// Raised once on each crossing when the drifter calls, with its place. The maker of the sounds hooks a far,
        /// deep call here (one line: LookSkyLife.DrifterCalls += p => ...). While nobody listens, a creature roar that
        /// exists stands in.
        /// </summary>
        public static event Action<Vector3> DrifterCalls;

        /// <summary>The live system, or null before Init.</summary>
        public static LookSkyLife Instance { get { return _instance; } }

        /// <summary>Draw calls, triangles, rays and small flyers of the last frame, for the speed readout.</summary>
        public static int LastCalls, LastTriangles, LastRays, LastSmall;

        /// <summary>True while the drifter is in the sky right now.</summary>
        public static bool DrifterInSky { get; private set; }

        private readonly List<RayFlock> _flocks = new List<RayFlock>();
        private readonly List<int> _flockLand = new List<int>();
        private readonly List<Vector3> _lights = new List<Vector3>();
        private readonly float[] _fright = new float[MaxLights];
        private readonly Vector3[] _patches = new Vector3[2];
        private int _patchCount;
        private float _clock, _nextLights, _nextPatches, _struckAt = -100f, _along = 1f, _debugSince;
        private int _crossing = int.MinValue;
        private Vector3 _toPlayer, _lastPlayer, _debugAt, _debugWay;
        private float _playerSpeed;
        private bool _hasLast;
        private RayFlock _debugFlock;

        private const int MaxLights = 4;

        /// <summary>Clears the statics (hub: CrystalArtStatics in Combat/CrystalFocusModels.cs).</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _wanted = true;
            _debug = 4;
            DrifterCalls = null;
            LastCalls = LastTriangles = LastRays = LastSmall = 0;
            DrifterInSky = false;
            ResetDraw();
        }

        /// <summary>Starts the flying life once (boot step "Sky life", after "Sky drift"); safe to call again.</summary>
        public static LookSkyLife Init(Transform systems = null)
        {
            if (_instance != null) return _instance;
            GameObject go = new GameObject("Sky life");
            if (systems != null) go.transform.SetParent(systems, false);
            _instance = go.AddComponent<LookSkyLife>();
            try { _instance.Plan(); }
            catch (Exception e) { Log.Exception("Sky life", e); }
            return _instance;
        }

        /// <summary>Shows or hides all of it (the setting "Sky sights" is read by itself; this is for code).</summary>
        public static void Show(bool on) { _wanted = on; }

        /// <summary>
        /// Debug: 0 a flock low before the camera, 1 moths here now, 2 the drifter straight ahead at 150 m, 3 all off,
        /// 4 normal. Works at any hour; indoors and in the Veil nothing is shown.
        /// </summary>
        public static void DebugShow(int n)
        {
            _debug = Mathf.Clamp(n, 0, 4);
            if (_instance == null) Init(null);
            if (_instance != null) _instance.Stage();
        }

        /// <summary>One line for the F2 pages: what flies and what it costs.</summary>
        public static string Report()
        {
            if (_instance == null) return "Sky life: not started";
            return "Sky life: " + _instance._flocks.Count + " flocks, " + LastRays + " rays, " + LastSmall + " small, drifter " + (DrifterInSky ? "in the sky" : "away")
                + ", " + LastCalls + " calls, " + LastTriangles + " triangles";
        }

        private void OnEnable() { BattleHooks.Hit += OnHit; }
        private void OnDisable() { BattleHooks.Hit -= OnHit; }

        private void OnHit(CharacterBase target, ArmKind form, GauntletHit kind, bool killed) { _struckAt = Time.time; }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            FreeDraw();
        }

        // ------------------------------------------------------------------ the plan

        /// <summary>One flock for every landmark that stands, each with its circle and, where one fits, a road to sweep.</summary>
        private void Plan()
        {
            _flocks.Clear();
            _flockLand.Clear();
            for (int i = 0; i < _fright.Length; i++) _fright[i] = -100f;
            CityLayout layout = Game.Layout;
            int sweeps = 0;
            for (int land = 0; land < LandmarkRules.Count; land++)
            {
                Vector3 at = LookLandmarks.At(land);
                if (at == Vector3.zero) continue;
                LandmarkSpec spec = LandmarkRules.Get(land);
                float reach = spec.Room + 10f + (SkyLifeRules.FlockMax / 2) * SkyLifeRules.RankSide + 40f;
                RayFlock f = SkyLifeRules.Flock(land, at, spec.Room, Roofs(layout, at, reach + 30f) - at.y);
                if (layout != null && FindSweep(layout, ref f)) sweeps++;
                _flocks.Add(f);
                _flockLand.Add(land);
            }
            Log.Info("Sky life: " + _flocks.Count + " flocks of glass rays, " + sweeps + " with a road to sweep");
        }

        /// <summary>The top of the tallest building within reach of a point (the height of the ground when there is none).</summary>
        private static float Roofs(CityLayout layout, Vector3 at, float reach)
        {
            float top = at.y;
            if (layout == null) return top;
            for (int b = 0; b < layout.Blocks.Count; b++)
            {
                Block block = layout.Blocks[b];
                if (block.Curb.X0 > at.x + reach || block.Curb.X1 < at.x - reach || block.Curb.Z0 > at.z + reach || block.Curb.Z1 < at.z - reach) continue;
                for (int l = 0; l < block.Lots.Count; l++) top = Mathf.Max(top, Tallest(block.Lots[l], at, reach));
            }
            for (int l = 0; l < layout.DesertLots.Count; l++) top = Mathf.Max(top, Tallest(layout.DesertLots[l], at, reach));
            return top;
        }

        private static float Tallest(Lot lot, Vector3 at, float reach)
        {
            float top = at.y;
            for (int i = 0; i < lot.Buildings.Count; i++)
            {
                Building bld = lot.Buildings[i];
                RectF r = bld.Footprint;
                if (r.X0 > at.x + reach || r.X1 < at.x - reach || r.Z0 > at.z + reach || r.Z1 < at.z - reach) continue;
                top = Mathf.Max(top, at.y + bld.Height);
            }
            return top;
        }

        /// <summary>The nearest straight stretch of road that the rules accept as a place for a low sweep.</summary>
        private static bool FindSweep(CityLayout layout, ref RayFlock f)
        {
            float best = float.MaxValue;
            RayFlock chosen = f;
            bool found = false;
            for (int i = 0; i < layout.Edges.Count; i++)
            {
                RoadEdge e = layout.Edges[i];
                if (e.HasBridge || e.A < 0 || e.B < 0 || e.A >= layout.Nodes.Count || e.B >= layout.Nodes.Count) continue;
                Vector3 a = layout.Nodes[e.A].Pos, b = layout.Nodes[e.B].Pos;
                float d = SkyLifeRules.SegmentDistance(f.Centre, a, b);
                if (d > 240f || d >= best) continue;
                // A long road is cut to the 260 m that pass the landmark.
                Vector3 way = b - a;
                float length = way.magnitude;
                if (length < 60f) continue;
                way /= length;
                float mid = Mathf.Clamp(Vector3.Dot(f.Centre - a, way), 0f, length), from = Mathf.Max(0f, mid - 130f), to = Mathf.Min(length, mid + 130f);
                RayFlock trial = f;
                if (!SkyLifeRules.SetSweep(ref trial, a + way * from, a + way * to)) continue;
                best = d;
                chosen = trial;
                found = true;
            }
            if (found) f = chosen;
            return found;
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>True when the sky's life may be seen at all: on the surface, outside the Veil, sights on, Medium and up.</summary>
        private static bool Allowed()
        {
            if (!_wanted || _debug == 3) return false;
            if (!Settings.SkySights || Settings.Graphics < GraphicsPreset.Medium) return false;
            if (WorldContext.Current != WorldRegion.Surface) return false;
            if (Game.Inner != null && (Game.Inner.IsInner || Game.Inner.Blend > 0.5f)) return false;
            return true;
        }

        private void LateUpdate()
        {
            LastCalls = LastTriangles = LastRays = LastSmall = 0;
            DrifterInSky = false;
            _clock += Time.deltaTime;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (cam == null || !Allowed()) return;
            Vector3 eye = cam.transform.position;
            Vector3 player = Game.Player != null ? Game.Player.transform.position : eye;
            float dt = Time.deltaTime;
            if (_hasLast && dt > 1e-4f) _playerSpeed = Mathf.Lerp(_playerSpeed, MathUtil.FlatDistance(player, _lastPlayer) / dt, 0.25f);
            _lastPlayer = player;
            _hasLast = true;
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f, rain = Game.Atmo != null ? Game.Atmo.RainAmount : 0f;
            try
            {
                DrawRays(eye);
                DrawSmall(eye, player, night);
                DrawDrifter(cam, eye, player, night, rain);
            }
            catch (Exception e)
            {
                // Nothing here may throw every frame: one report, then the sky's life is switched off.
                Log.Exception("Sky life", e);
                _wanted = false;
            }
        }

        /// <summary>Sets the stage for a debug view from where the camera is now.</summary>
        private void Stage()
        {
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            Vector3 way = cam != null ? cam.transform.forward : Vector3.forward;
            way.y = 0f;
            way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.forward;
            float ground = Game.Player != null ? Game.Player.transform.position.y : eye.y - 1.7f;
            _debugSince = _clock;
            _debugWay = way;
            if (_debug == 0)
            {
                // A flock of seven on a small low circle right before the eye.
                _debugFlock = new RayFlock { Centre = new Vector3(eye.x + way.x * 38f, ground, eye.z + way.z * 38f), Keep = 4f, Radius = 24f, Height = 13f, Speed = 9f, Count = 7, Phase = 0f, Rounds = 1 };
            }
            else if (_debug == 1) _debugAt = eye + way * 4f + Vector3.up * 0.1f;
            else if (_debug == 2) _debugAt = new Vector3(eye.x + way.x * 150f, ground + 55f, eye.z + way.z * 150f);
        }

        // ------------------------------------------------------------------ lights and patches for the small flyers

        /// <summary>The floor roses and risers within 45 m of the player, nearest first, four at most.</summary>
        private void FindLights(Vector3 player)
        {
            _lights.Clear();
            ConduitLayout plan = LookConduits.Plan;
            if (plan == null) return;
            const float reach = 45f;
            for (int i = 0; i < plan.Roses.Count; i++) Offer(plan.Roses[i].Centre + Vector3.up * 1.5f, player, reach);
            for (int i = 0; i < plan.Risers.Count; i++) Offer(plan.Risers[i].Foot + Vector3.up * (plan.Risers[i].Height + 0.3f), player, reach);
        }

        private void Offer(Vector3 light, Vector3 player, float reach)
        {
            float d = (light - player).sqrMagnitude;
            if (d > reach * reach) return;
            int at = _lights.Count;
            for (int i = 0; i < _lights.Count; i++) if ((_lights[i] - player).sqrMagnitude > d) { at = i; break; }
            if (at >= MaxLights) return;
            _lights.Insert(at, light);
            if (_lights.Count > MaxLights) _lights.RemoveAt(MaxLights);
        }

        /// <summary>Up to two patches of grass near the player where dragonflies hang (green land, off roads and roofs).</summary>
        private void FindPatches(Vector3 player)
        {
            _patchCount = 0;
            CityLayout layout = Game.Layout;
            for (int k = 0; k < 8 && _patchCount < _patches.Length; k++)
            {
                float a = k * 2.4f + Mathf.Floor(_clock * 0.05f), r = 7f + 5f * (k % 3);
                Vector3 p = new Vector3(player.x + Mathf.Cos(a) * r, player.y, player.z + Mathf.Sin(a) * r);
                if (LookWorld.RegionAt(p.x, p.z).r < 0.6f) continue;
                if (layout != null && (layout.NearAnyRoad(p, 1.5f) || layout.IsInsideBuilding(p, 2f))) continue;
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(p.x, p.y + 4f, p.z), Vector3.down, out hit, 10f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;
                _patches[_patchCount++] = p;
            }
        }

        /// <summary>The drifter calls: the hooked sound, or a deep roar that exists, heard from its side of the sky.</summary>
        private static void Call(Vector3 at, Vector3 eye)
        {
            if (DrifterCalls != null)
            {
                try { DrifterCalls(at); }
                catch (Exception e) { Log.Exception("Sky life call", e); }
                return;
            }
            try
            {
                // The creature voices only sound within 120 m, so the roar is placed 90 m off towards the drifter.
                Vector3 to = at - eye;
                CreatureSpecies titan = CreatureSpeciesDb.Get("glacier_titan");
                if (titan != null && to.sqrMagnitude > 1f) CreatureAudio.Play(titan, CreatureCry.Roar, eye + to.normalized * 90f, 3f);
            }
            catch (Exception e) { Log.Exception("Sky life call", e); }
        }
    }
}
