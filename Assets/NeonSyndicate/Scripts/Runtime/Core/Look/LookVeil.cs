using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A richer Inner World, alive only while the player is inside: drifting islands of stone and crystal above the streets,
    /// streams of light that lead to open rifts and to the quest place, pale echoes of people, crystals on the walls that beat
    /// with the drain, ground mist, curtains of light with a broken moon, and a few whispered lines. It only reads the state of
    /// the Veil; nothing here has collision, and everything goes away with the shift back.
    /// </summary>
    [DefaultExecutionOrder(31600)]
    public sealed partial class LookVeil : MonoBehaviour
    {
        private const string ShaderName = "NeonSyndicate/Look Veil";
        private static readonly int IdMist = Shader.PropertyToID("_LookMist"), IdFade = Shader.PropertyToID("_Fade"), IdKind = Shader.PropertyToID("_Kind"), IdBase = Shader.PropertyToID("_BaseColor"), IdSecond = Shader.PropertyToID("_Second"),
            IdFrom = Shader.PropertyToID("_From"), IdTo = Shader.PropertyToID("_To"), IdHeart = Shader.PropertyToID("_HeartColor"), IdHot = Shader.PropertyToID("_HotColor"), IdGlow = Shader.PropertyToID("_EmissionColor"), IdCull = Shader.PropertyToID("_Cull"), IdWrites = Shader.PropertyToID("_ZWrite");

        public static LookVeil Instance { get; private set; }

        private Shader _shader;
        private Transform _root;
        private bool _shown, _dead;
        private int _step;
        private float _phase, _beat, _ground;
        /// <summary>Heights of the ground in a ring round the player: the mist lies in the lowest of them, so on a roof it stays in the street.</summary>
        private readonly float[] _ring = new float[8];
        private int _ringAt;
        private LookVeilRules.Amount _amount;
        private readonly System.Random _random = new System.Random(System.Environment.TickCount & 0xffff);

        public static void ResetStatics()
        {
            Instance = null;
            LookVeilSounds.ResetStatics();
        }

        public void Init()
        {
            Instance = this;
            HudOverlays.Register("look_veil", DrawWhisper);
        }

        private void OnDestroy()
        {
            HudOverlays.Unregister("look_veil");
            Drop(_skyMat);
            Drop(_moonMat);
            Drop(_crystal);
            if (_streams != null) for (int i = 0; i < _streams.Length; i++) Drop(_streams[i].Mat);
            if (Instance == this) Instance = null;
        }

        private static void Drop(Material m) { if (m != null) Destroy(m); }

        /// <summary>What is alive now, for debug pages.</summary>
        public string Report
        {
            get { return "shown " + _shown + ", islands " + _islands.Count + " (" + _blocked.Count + " places blocked), wall crystals " + _walls.Count + ", streams " + _leads.Count + ", echo " + (_echo != null && _echo.Busy) + ", beat " + _beat.ToString("0.00"); }
        }

        private static float Blend
        {
            get { return Game.Inner != null ? Mathf.Clamp01(Game.Inner.Blend) : 0f; }
        }

        private void Update()
        {
            float blend = Blend;
            bool on = !_dead && LookMats.On && Game.Player != null && Game.Inner != null && (Game.Inner.IsInner || blend > 0.01f);
            if (!on)
            {
                if (_shown) Hide();
                return;
            }
            if (_shader == null)
            {
                _shader = Resources.Load<Shader>("Look/Shaders/LookVeil");
                if (_shader == null) _shader = Shader.Find(ShaderName);
                if (_shader == null || !_shader.isSupported) { _dead = true; Log.Warn("The Veil's light shader is missing, the richer Veil stays off."); return; }
                LookVeilSounds.Begin();
            }
            if (!_shown) Show();
            float dt = Time.deltaTime;
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            _amount = LookVeilRules.For((int)Settings.Graphics, calm);
            // One thing is made per frame, so the shift never stutters.
            if (_step < 5 + KitParts.Length)
            {
                if (_step == 0) MakeSky();
                else if (_step == 1 && !MakeMoon()) return;
                else if (_step == 2) MakeStreams();
                else if (_step == 3 || (_step == 4 && _amount.Echoes > 1)) MakeEcho(_step - 3);
                else if (_step >= 5 && LookKit.On) LookKit.Get(KitParts[_step - 5]);
                _step++;
                if (_step > 2) TickSky(blend);
                return;
            }
            float drain = Game.Inner.DrainNow(Game.Abilities), energy = Game.Abilities != null && Game.Abilities.MaxEnergy > 0f ? Game.Abilities.Energy / Game.Abilities.MaxEnergy : 1f;
            _phase = Mathf.Repeat(_phase + dt * LookVeilRules.Beats(drain), 1f);
            // Reduced effects: a slow swell instead of a knock.
            _beat = calm ? 0.35f + 0.2f * Mathf.Sin(_phase * Mathf.PI * 2f) : LookVeilRules.Beat(_phase);
            Vector3 player = Game.Inner.FocusOverride ? Game.Inner.FocusPoint : Game.Player.transform.position;
            TickGround(player, dt);
            TickSky(blend);
            TickStreams(player, blend, dt);
            TickIslands(player, blend, dt);
            TickWalls(player, blend, dt, energy);
            DrawParts(player);
            TickEchoes(player, blend, dt);
            TickWhispers(blend, dt);
        }

        private void LateUpdate()
        {
            if (!_shown) return;
            // Set after the weather has written its own value: low violet mist that lies on the street.
            Vector2 mist = LookVeilRules.Mist(Blend);
            Shader.SetGlobalVector(IdMist, new Vector4(mist.x, mist.y, _ground - 0.1f, 0f));
        }

        private void Show()
        {
            _shown = true;
            if (_root == null)
            {
                _root = new GameObject("Veil life").transform;
                _root.SetParent(transform, false);
            }
            _root.gameObject.SetActive(true);
            Vector3 player = Game.Player.transform.position;
            for (int i = 0; i < _ring.Length; i++) _ring[i] = RingHeight(player, i, player.y);
            _ground = Lowest(player.y);
            _phase = 0f;
            _heard = 0;
            _whisperCount = 0;
            _whisperAt = Time.time + LookVeilRules.WhisperWait(0, (float)_random.NextDouble());
            _echoAt = Time.time + 5f;
            Camera cam = Camera.main;
            _moonYaw = (cam != null ? cam.transform.eulerAngles.y : 0f) + 21f;
        }

        private void Hide()
        {
            _shown = false;
            ClearIslands();
            ClearWalls();
            _leads.Clear();
            if (_streams != null)
                for (int i = 0; i < _streams.Length; i++)
                {
                    _streams[i].Fade = 0f;
                    _streams[i].Fresh = true;
                    _streams[i].Go.SetActive(false);
                }
            if (_echo != null) _echo.Stop();
            _whisper = -1;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void TickGround(Vector3 player, float dt)
        {
            if (Time.frameCount % 3 == 0)
            {
                _ringAt = (_ringAt + 1) % _ring.Length;
                _ring[_ringAt] = RingHeight(player, _ringAt, _ring[_ringAt]);
            }
            _ground = Mathf.Lerp(_ground, Lowest(player.y), 1f - Mathf.Exp(-dt * 1.6f));
        }

        /// <summary>The ground 24 metres from the player in one of eight directions (the value before when nothing is there).</summary>
        private static float RingHeight(Vector3 player, int i, float before)
        {
            float a = i * Mathf.PI * 0.25f;
            RaycastHit hit;
            Vector3 from = new Vector3(player.x + Mathf.Cos(a) * 24f, player.y + 1.5f, player.z + Mathf.Sin(a) * 24f);
            return Physics.Raycast(from, Vector3.down, out hit, 200f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : before;
        }

        private float Lowest(float player)
        {
            float low = player;
            for (int i = 0; i < _ring.Length; i++) low = Mathf.Min(low, _ring[i]);
            return low;
        }

        private Material Light(string name, float kind, Color one, Color two)
        {
            Material m = new Material(_shader) { name = name };
            m.SetFloat(IdKind, kind);
            m.SetColor(IdBase, one);
            m.SetColor(IdSecond, two);
            // Dark until its first own frame, so nothing flashes while the parts are made.
            m.SetFloat(IdFade, 0f);
            return m;
        }

        // ------------------------------------------------------------------ for tests in Play mode

        /// <summary>Opens the Veil at once where the player stands, with the drain paused; call it again to go back.</summary>
        public static bool Go()
        {
            if (Game.Inner == null || Game.Player == null) return false;
            bool enter = !Game.Inner.IsInner;
            Game.Inner.DrainPaused = enter;
            Game.Inner.Shift(enter, false);
            return true;
        }

        /// <summary>Shows the next echo and the next whisper right now.</summary>
        public static void Next()
        {
            if (Instance == null || !Instance._shown) return;
            Instance._echoAt = 0f;
            Instance._whisperAt = 0f;
        }
    }
}
