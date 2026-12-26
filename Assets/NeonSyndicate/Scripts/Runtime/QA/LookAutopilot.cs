using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace NeonSyndicate
{
    /// <summary>
    /// Plays the game by itself, so a finished build can be checked with nobody at the PC. A pretend gamepad walks, runs,
    /// jumps, shoots and drives through a round of places, while frame times and every error go to a file with a picture of
    /// each place. It starts only with "-lookAutopilot minutes" on the command line, and nothing is saved while it runs.
    /// </summary>
    public sealed partial class LookAutopilot : MonoBehaviour
    {
        private enum Kind { Walk, Fight, Drive, Beasts, Ten, Horde, Hands, Breach, Unleash, Ride, One }

        private struct Leg
        {
            public string Name;
            public Vector3 At;
            public float Yaw;
            public Kind Do;
            /// <summary>For the places of the hands: the family of his gauntlets, and whether mouse and keyboard play instead of the gamepad.</summary>
            public int Family;
            public bool OnKeys;
            public Leg(string name, float x, float y, float z, float yaw, Kind what, int family = 0, bool onKeys = false) { Name = name; At = new Vector3(x, y, z); Yaw = yaw; Do = what; Family = family; OnKeys = onKeys; }
        }

        private static readonly Leg[] Round =
        {
            new Leg("home_court", 7.5f, 0.3f, -12f, 304.7f, Kind.Walk), new Leg("fight", 2f, 0.3f, 20f, 350.5f, Kind.Fight),
            new Leg("driving", -156.6f, 0.3f, -405f, 171.5f, Kind.Drive), new Leg("archive", -6f, 0.4f, 100f, 0f, Kind.Walk),
            new Leg("strip", 372f, 0.3f, -280f, 0.2f, Kind.Walk), new Leg("waterside", -200f, -5.2f, -560f, 90f, Kind.Walk),
            new Leg("beasts", 6f, 0.3f, 14f, 353.5f, Kind.Beasts), new Leg("badlands", -1123.7f, 0.3f, -71.5f, 301f, Kind.Walk),
            new Leg("keep", -899f, 0.3f, -1064.5f, 191.7f, Kind.Walk), new Leg("snow", -350f, 0.3f, 1150f, 135f, Kind.Walk),
            new Leg("fight_ten", 2f, 0.3f, 20f, 350.5f, Kind.Ten), new Leg("horde", 1130f, 0.3f, -560f, 0f, Kind.Horde)
        };

        private static readonly float[] Hours = { 10f, 13f, 16.5f, 19.3f, 22f, 8f, 11f };

        private float _minutes;
        private int _quality, _slot = -1, _bank = 10;
        private string _folder;
        private static string _only = "";
        private Vector2 _move, _turn;
        private bool _aim, _run, _jump, _measure;
        private float _fire;
        private readonly List<float> _frames = new List<float>(4096), _all = new List<float>(65536);
        private readonly StringBuilder _rows = new StringBuilder("leg,place,hour,weather,seconds,frames,avg_ms,p95_ms,p99_ms,worst_ms,main_ms,draw_ms,gpu_ms\n");
        private readonly Dictionary<string, int> _errors = new Dictionary<string, int>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private Vehicle _car;
        /// <summary>Swarmers alive in every measured frame of a horde leg, added up, and how many frames that were.</summary>
        private long _alive;
        private int _aliveFrames;
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
        private Gamepad _pad;
        private readonly List<InputDevice> _real = new List<InputDevice>();
#endif

        /// <summary>True while the autopilot plays: no save is written.</summary>
        public static bool Running { get; private set; }

        public static void ResetStatics()
        {
            Running = false;
            FrameParts.ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FromCommandLine()
        {
            if (Application.isEditor) return;
            string[] a = Environment.GetCommandLineArgs();
            float minutes = 0f;
            int quality = -1;
            string folder = null, load = null;
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-lookAutopilot") float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out minutes);
                else if (a[i] == "-lookQuality") { if (!int.TryParse(a[i + 1], out quality)) quality = -1; }
                else if (a[i] == "-lookOut") folder = a[i + 1];
                else if (a[i] == "-lookLoad") load = a[i + 1];
                else if (a[i] == "-lookOnly") _only = a[i + 1];
            }
            if (minutes > 0f) Begin(minutes, folder, quality, load);
        }

        /// <summary>
        /// Starts the round. quality is a graphics preset number for this run only, or -1 to keep the player's own. load is
        /// "slot:world revision" to play a saved game instead of a new Free Roam.
        /// </summary>
        public static void Begin(float minutes, string folder, int quality, string load = null)
        {
            if (Running) return;
            Running = true;
            GameObject go = new GameObject("Look autopilot");
            DontDestroyOnLoad(go);
            LookAutopilot p = go.AddComponent<LookAutopilot>();
            p._minutes = minutes;
            p._quality = quality;
            string[] parts = string.IsNullOrEmpty(load) ? null : load.Split(':');
            if (parts != null && parts.Length == 2 && int.TryParse(parts[0], out p._slot)) int.TryParse(parts[1], out p._bank);
            else p._slot = -1;
            p._folder = string.IsNullOrEmpty(folder) ? Path.Combine(Application.temporaryCachePath, "LookAutopilot") : folder;
            Directory.CreateDirectory(p._folder);
            FrameParts.Begin();
            p.StartCoroutine(p.Run());
        }

        private void OnEnable() { Application.logMessageReceived += Heard; }

        private void OnDisable()
        {
            Application.logMessageReceived -= Heard;
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            _pad = null;
            QaPads.Free(_real);
#endif
        }

        private void Heard(string text, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            string key = type + ": " + (text.Length > 240 ? text.Substring(0, 240) : text).Replace('\n', ' ');
            if (type == LogType.Exception && !string.IsNullOrEmpty(stack)) key += " | " + stack.Split('\n')[0];
            int n;
            _errors.TryGetValue(key, out n);
            _errors[key] = n + 1;
        }

        /// <summary>A frame longer than this (seconds) gets a row of its own that says where the time went.</summary>
        private const float LongFrame = 0.12f;

        private float _playedFrom = -1f;
        private int _collected, _longTold;
        private string _place = "start";
        private bool _clearTold;

        /// <summary>Notes a long frame of the game itself: when, where, how much memory was cleaned up and which part of the frame was long.</summary>
        private void NoteLong()
        {
            int collected = GC.CollectionCount(0);
            float dt = Time.unscaledDeltaTime, now = Time.realtimeSinceStartup;
            if (_playedFrom < 0f)
            {
                if (Game.State == GameState.Playing) _playedFrom = now;
            }
            else if (!_clearTold && Game.Hud != null && Game.Hud.FadeAlpha < 0.02f)
            {
                _clearTold = true;
                _rows.Append("# the picture was clear " + (now - _playedFrom).ToString("0.0", CultureInfo.InvariantCulture) + " s after play began\n");
            }
            if (_playedFrom >= 0f && _playedFrom < now && dt >= LongFrame && _longTold < 80)
            {
                _longTold++;
                _rows.Append("# long frame " + (dt * 1000f).ToString("0", CultureInfo.InvariantCulture) + " ms in " + _place + (_measure ? "" : " (not measured)") + (Game.Hud != null && Game.Hud.FadeAlpha > 0.98f ? " (behind the black)" : "") + ", "
                    + (now - _playedFrom).ToString("0.0", CultureInfo.InvariantCulture) + " s after play began, collections +" + (collected - _collected)
                    + ", heap " + (UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20) + " of " + (UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() >> 20) + " MB: " + FrameParts.Report(4.0) + ". Log in it: " + FrameParts.Said(Time.frameCount - 1) + "\n");
            }
            _collected = collected;
        }

        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private double _main, _render, _gpu;
        private int _timed;

        private void Update()
        {
            LookShots.HoldAutosave(true);
            NoteLong();
            if (_measure) _frames.Add(Time.unscaledDeltaTime * 1000f);
            if (_measure)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, _timing) == 1)
                {
                    _main += _timing[0].cpuMainThreadFrameTime;
                    _render += _timing[0].cpuRenderThreadFrameTime;
                    _gpu += _timing[0].gpuFrameTime;
                    _timed++;
                }
            }
            // The game's own story cards wait for a key that nobody presses here, and the world stands still behind them.
            if (Game.State != GameState.Title && Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
            HoldKeys();
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
            if (_pad == null) return;
            // While mouse and keyboard play, the pretend gamepad rests.
            GamepadState s = _onKeys ? new GamepadState() : new GamepadState { leftStick = _move, rightStick = _turn, leftTrigger = _aim ? 1f : 0f, rightTrigger = _fire };
            if (_run && !_onKeys) s = s.WithButton(GamepadButton.East);
            if (_jump && !_onKeys) s = s.WithButton(GamepadButton.South);
            if (_light && !_onKeys) s = s.WithButton(GamepadButton.RightShoulder);
            if (_clap && !_onKeys) s = s.WithButton(GamepadButton.West);
            if (_grab && !_onKeys) s = s.WithButton(GamepadButton.North);
            InputSystem.QueueStateEvent(_pad, s);
#endif
        }

        private IEnumerator Run()
        {
            Application.runInBackground = true;
#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _pad = InputSystem.AddDevice<Gamepad>("Look autopilot");
            QaPads.Hold(_real);
#endif
            float limit = Time.realtimeSinceStartup + 300f, nextTry = 0f;
            while (Time.realtimeSinceStartup < limit)
            {
                if (Game.Root != null && Game.State == GameState.Title && Time.realtimeSinceStartup > nextTry)
                {
                    nextTry = Time.realtimeSinceStartup + 6f;
                    if (_slot < 0) Game.Root.NewGame(true);
                    else if (!Game.Root.LoadGame(_slot, _bank)) _rows.Append("# the save in slot " + _slot + " was not loaded yet\n");
                }
                if (Game.State == GameState.Playing && Game.Player != null && Game.Cam != null && Game.Atmo != null && QaSession.Interruption() == null) break;
                yield return null;
            }
            if (Game.State != GameState.Playing) { Finish("the game did not reach Free Roam"); yield break; }
            _rows.Insert(0, "# boot to play " + Time.realtimeSinceStartup.ToString("0") + " s\n");
            if (_slot >= 0) _rows.Insert(0, "# loaded slot " + _slot + " of world " + _bank + ": " + SaveSystem.Describe(_slot, _bank) + ", standing at " + Game.Player.transform.position + "\n");
            if (_quality >= 0)
            {
                Settings.Graphics = (GraphicsPreset)Mathf.Clamp(_quality, 0, 3);
                Settings.ApplyGraphics();
            }
            if (Game.Player.Health != null) Game.Player.Health.Invulnerable = true;
            if (Game.Player.Weapons != null) Game.Player.Weapons.Inventory.Give(WeaponId.ArcCarbine, 600);
            float end = Time.realtimeSinceStartup + _minutes * 60f;
            // "-lookOnly fight,fight_ten" plays just those places, at the same hours each time. The places of the hands play only so.
            List<Leg> round = new List<Leg>(Round);
            if (!string.IsNullOrEmpty(_only)) round.AddRange(HandLegs);
            if (!string.IsNullOrEmpty(_only)) round.AddRange(UnleashLegs);
            if (!string.IsNullOrEmpty(_only)) round.AddRange(PetLegs);
            for (int leg = 0, played = 0; Time.realtimeSinceStartup < end && leg < 400; leg++)
            {
                Leg next = round[leg % round.Count];
                if (!string.IsNullOrEmpty(_only) && Array.IndexOf(_only.Split(','), next.Name) < 0) continue;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Play(next, string.IsNullOrEmpty(_only) ? leg : played);
                played++;
            }
            Finish("done");
        }

        private IEnumerator Play(Leg leg, int number)
        {
            LetGo();
            _place = leg.Name;
            bool rain = number % 7 == 4;
            float hour = Hours[number % Hours.Length];
            Game.Atmo.SetWeather(rain ? Weather.Rain : Weather.Clear, true);
            Game.Atmo.SetTime(hour);
            Game.Player.Teleport(leg.At, leg.Yaw);
            yield return new WaitForSecondsRealtime(4.5f);
            try { Prepare(leg); }
            catch (Exception e) { Log.Exception("Look autopilot " + leg.Name, e); }
            yield return new WaitForSecondsRealtime(1f);
            _frames.Clear();
            _alive = 0;
            _aliveFrames = 0;
            _measure = true;
            float start = Time.realtimeSinceStartup, stuckAt = start, turnUntil = 0f, turnTo = 0.35f;
            Vector3 last = Game.Player.transform.position;
            bool shot = false;
            while (Time.realtimeSinceStartup - start < 24f)
            {
                float t = Time.realtimeSinceStartup - start;
                if (Game.Player == null || Game.State != GameState.Playing) { yield return null; continue; }
                if (Time.realtimeSinceStartup - stuckAt > 2f)
                {
                    Vector3 now = Game.Player.transform.position;
                    if (leg.Do != Kind.Fight && leg.Do != Kind.Ten && leg.Do < Kind.Horde && (now - last).sqrMagnitude < 1f) { turnUntil = Time.realtimeSinceStartup + 0.8f; turnTo = -turnTo * 1.05f; }
                    last = now;
                    stuckAt = Time.realtimeSinceStartup;
                }
                bool turning = Time.realtimeSinceStartup < turnUntil;
                switch (leg.Do)
                {
                    case Kind.Drive:
                        _fire = turning ? 0f : 0.75f;
                        _aim = turning; // the left trigger brakes and backs out
                        _move = new Vector2(Mathf.Sin(t * 0.6f) * 0.18f, 0f);
                        _turn = Vector2.zero;
                        break;
                    case Kind.Fight:
                    case Kind.Ten:
                    case Kind.Beasts:
                        Fight(t);
                        break;
                    case Kind.Horde:
                        Horde(t);
                        break;
                    case Kind.Hands:
                    case Kind.Breach:
                        Hands(leg, t);
                        break;
                    case Kind.Unleash:
                        Unleash(leg, t);
                        break;
                    case Kind.Ride:
                        Ride(leg, t);
                        break;
                    case Kind.One:
                        AsOne(leg, t);
                        break;
                    default:
                        _run = t % 12f > 5f;
                        _jump = t % 7f < 0.12f;
                        _move = new Vector2(0f, 1f);
                        _turn = new Vector2(turning ? Mathf.Sign(turnTo) : Mathf.Sin(t * 0.35f) * 0.22f, 0f);
                        break;
                }
                if (!shot && (leg.Do >= Kind.Unleash ? _unleashed > 2.6f : t > (leg.Do == Kind.Drive ? 6f : 3.5f)))
                {
                    shot = true;
                    // Saving a picture stalls the game for a moment: those frames are left out of the speed numbers.
                    _measure = false;
                    yield return new WaitForEndOfFrame();
                    int width, height;
                    string error = GoldenShots.SaveScreen(Path.Combine(_folder, number.ToString("00") + "_" + leg.Name + ".png"), out width, out height);
                    if (!string.IsNullOrEmpty(error)) Log.Warn("Look autopilot picture: " + error);
                    yield return null;
                    yield return null;
                    _measure = true;
                }
                yield return null;
            }
            _measure = false;
            LetGo();
            // The name of a horde row says how many swarmers were alive on average while it was measured.
            Row(number, _aliveFrames > 0 ? leg.Name + "_" + _alive / _aliveFrames : leg.Name, hour, rain, Time.realtimeSinceStartup - start);
            if (leg.Do >= Kind.Hands) NoteHands(leg.Name);
            if (leg.Do >= Kind.Unleash) _rows.Append("# " + leg.Name + (leg.Do == Kind.Unleash ? " unleashed for " : leg.Do == Kind.Ride ? " in the saddle for " : " as one for ") + _unleashed.ToString("0.0", CultureInfo.InvariantCulture) + " s\n");
            try { Clear(); }
            catch (Exception e) { Log.Exception("Look autopilot clean-up", e); }
            yield return null;
        }

        private void Prepare(Leg leg)
        {
            Vector3 o = Game.Player.transform.position, f = MathUtil.Flat(Game.Player.transform.forward).normalized, r = new Vector3(f.z, 0f, -f.x);
            System.Random rnd = new System.Random(91);
            if (leg.Do == Kind.Drive)
            {
                _car = Vehicle.Spawn(VehicleDb.FirstOfClass(VehicleClass.Sports) ?? VehicleDb.Get(0), GameRoot.FindGround(o + f * 4f + Vector3.up), leg.Yaw, null, false);
                if (_car != null) Game.Player.EnterVehicleImmediate(_car, 0);
            }
            else if (leg.Do == Kind.Fight)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = GameRoot.FindGround(o + f * (8f + i * 2f) + r * ((i - 2) * 3f) + Vector3.up);
                    NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, leg.Yaw + 180f, i == 2 ? NpcRole.Swat : NpcRole.Enemy, Appearance.Random(rnd), -1);
                    if (n != null) _spawned.Add(n.gameObject);
                }
            }
            else if (leg.Do == Kind.Ten)
            {
                // The largest fight the game promises to keep smooth: ten crew fighters, with the pet beside the player.
                for (int i = 0; i < 10; i++)
                {
                    Vector3 p = GameRoot.FindGround(o + f * (7f + i % 3 * 3f) + r * ((i - 4.5f) * 1.8f) + Vector3.up);
                    NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, leg.Yaw + 180f, NpcRole.Gang, Appearance.Random(rnd), i % 8);
                    if (n == null) continue;
                    n.Hostile = true;
                    n.HostileUntil = Time.time + 120f;
                    n.Target = Game.Player;
                    n.Health.Invulnerable = true;
                    _spawned.Add(n.gameObject);
                }
            }
            else if (leg.Do == Kind.Beasts && Game.Creatures != null)
            {
                string[] ids = { "neon_jackal", "shard_golem", "crystal_basilisk" };
                for (int i = 0; i < ids.Length; i++)
                {
                    Vector3 p = GameRoot.FindGround(o + f * (9f + i * 2f) + r * ((i - 1) * 4f) + Vector3.up);
                    CharacterBase c = Game.Creatures.Spawn(ids[i], p, leg.Yaw + 180f, new CreatureSpawnOptions { NoRewards = true, Tag = "look_auto", Seed = 21 + i });
                    if (c != null) _spawned.Add(c.gameObject);
                }
            }
            else if (leg.Do == Kind.Horde)
            {
                // Sixty swarmers at once from a tear of the second tier, whatever the frame time says, fought with the gauntlets.
                HordeSystem.DebugCap(60);
                Log.Info("Look autopilot horde: " + HordeSystem.DebugSwarm(400));
            }
            else if (leg.Do >= Kind.Hands) PrepareHands(leg, o, f, r, rnd);
            if (leg.Do == Kind.Fight || leg.Do == Kind.Beasts || leg.Do == Kind.Ten) Game.Player.Weapons.Inventory.Select(WeaponId.ArcCarbine);
        }

        /// <summary>Stays in the thick of it, turns slowly and strikes heavy blows without a pause.</summary>
        private void Horde(float t)
        {
            HordeSwarm swarm = HordeSwarm.Instance;
            if (swarm != null) { _alive += swarm.Alive; _aliveFrames++; }
            _aim = _run = false;
            _move = new Vector2(Mathf.Sin(t * 0.8f) * 0.6f, Mathf.Sin(t * 0.5f) * 0.6f);
            _turn = new Vector2(0.3f, 0f);
            _fire = t % 0.7f < 0.12f ? 1f : 0f;
        }

        /// <summary>Turns the camera to the nearest one that still stands, shoots in bursts and steps from side to side.</summary>
        private void Fight(float t)
        {
            GameObject near = null;
            float best = 60f;
            Vector3 me = Game.Player.transform.position;
            foreach (GameObject g in _spawned)
            {
                if (g == null) continue;
                CharacterHealth h = g.GetComponent<CharacterHealth>();
                if (h != null && !h.IsAlive) continue;
                float d = Vector3.Distance(g.transform.position, me);
                if (d < best) { best = d; near = g; }
            }
            _move = new Vector2(Mathf.Sin(t * 1.3f), near != null && best > 9f ? 0.5f : 0f);
            _aim = near != null;
            _run = false;
            if (near == null) { _fire = 0f; _turn = new Vector2(0.25f, 0f); return; }
            Transform eye = Game.Cam.Cam.transform;
            Vector3 to = near.transform.position + Vector3.up * 1.1f - eye.position;
            float yaw = Mathf.DeltaAngle(eye.eulerAngles.y, MathUtil.YawOf(MathUtil.Flat(to)));
            float pitch = Mathf.DeltaAngle(-eye.eulerAngles.x, Mathf.Atan2(to.y, MathUtil.Flat(to).magnitude) * Mathf.Rad2Deg);
            _turn = new Vector2(Mathf.Clamp(yaw / 14f, -1f, 1f), Mathf.Clamp(pitch / 14f, -0.8f, 0.8f));
            _fire = Mathf.Abs(yaw) < 7f && t % 0.8f < 0.5f ? 1f : 0f;
        }

        private void LetGo()
        {
            _move = _turn = Vector2.zero;
            _aim = _run = _jump = _light = _clap = _grab = _bond = false;
            _fire = 0f;
        }

        private void Clear()
        {
            ApartAgain();
            if (Game.Player != null && Game.Player.InVehicle) Game.Player.ExitVehicleImmediate(false);
            if (_car != null) Destroy(_car.gameObject);
            _car = null;
            if (HordeSystem.InBreach)
            {
                HordeSystem.DebugFold();
                HordeSystem.DebugCap(0);
            }
            if (Game.Creatures != null) Game.Creatures.DespawnTag("look_auto");
            foreach (GameObject g in _spawned) if (g != null) Destroy(g);
            _spawned.Clear();
        }

        private static float Share(List<float> sorted, float part) { return sorted.Count == 0 ? 0f : sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * part))]; }

        private static string Numbers(List<float> frames)
        {
            List<float> s = new List<float>(frames);
            s.Sort();
            double sum = 0;
            foreach (float v in s) sum += v;
            return s.Count + "," + (s.Count > 0 ? sum / s.Count : 0).ToString("0.00", CultureInfo.InvariantCulture) + "," + Share(s, 0.95f).ToString("0.00", CultureInfo.InvariantCulture)
                + "," + Share(s, 0.99f).ToString("0.00", CultureInfo.InvariantCulture) + "," + Share(s, 1f).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private void Row(int number, string place, float hour, bool rain, float seconds)
        {
            _all.AddRange(_frames);
            _rows.Append(number + "," + place + "," + hour.ToString("0.0", CultureInfo.InvariantCulture) + "," + (rain ? "rain" : "clear") + ","
                + seconds.ToString("0", CultureInfo.InvariantCulture) + "," + Numbers(_frames) + "," + Each(_main) + "," + Each(_render) + "," + Each(_gpu) + "\n");
            _main = _render = _gpu = 0;
            _timed = 0;
            Write("running");
        }

        private string Each(double sum) { return _timed == 0 ? "-" : (sum / _timed).ToString("0.0", CultureInfo.InvariantCulture); }

        private void Write(string how)
        {
            StringBuilder b = new StringBuilder(_rows.ToString());
            b.Append("all,,,,," + Numbers(_all) + "\n# " + how + ", preset " + Settings.Graphics + ", " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName + "\n# errors " + _errors.Count + " different\n");
            foreach (KeyValuePair<string, int> e in _errors) b.Append("# " + e.Value + " x " + e.Key + "\n");
            try { File.WriteAllText(Path.Combine(_folder, "autopilot.csv"), b.ToString()); }
            catch (IOException e) { Debug.LogWarning("Look autopilot could not write its file: " + e.Message); }
        }

        private void Finish(string how)
        {
            LetGo();
            LookShots.HoldAutosave(false);
            FrameParts.End();
            Write(how);
            if (Application.isEditor) { Running = false; Destroy(gameObject); }
            else Application.Quit(0);
        }
    }
}
