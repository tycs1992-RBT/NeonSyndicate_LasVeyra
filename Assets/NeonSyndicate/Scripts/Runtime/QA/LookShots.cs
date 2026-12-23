using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The repeatable look picture run: the same places, hours and weather every time, seen through the player's own
    /// camera with Malik in the picture and the HUD hidden, so a change can be compared before and after. Pictures go to
    /// Builds/Look/(set name) as 1920x1080 PNGs with a shots.csv (frame time and, in the editor, triangles and batches).
    /// Start it from code: LookShots.Begin("BEFORE", "") for every place or LookShots.Begin("round_3", "forge,court") for some.
    /// </summary>
    [DefaultExecutionOrder(31500)]
    public sealed class LookShots : MonoBehaviour
    {
        /// <summary>True while a run is going.</summary>
        public static bool Busy { get; private set; }
        /// <summary>What the run is doing, or how it ended.</summary>
        public static string Message = "";

        private sealed class Spot
        {
            public string Id;
            public bool Outdoor;
            public Func<IEnumerator> Arrive;
            public Action Leave;
            public float Settle = 2.6f;
        }

        private readonly List<Spot> _spots = new List<Spot>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly StringBuilder _csv = new StringBuilder();
        private Vector3 _eye, _aim;
        private float _lens;
        private string _folder;
        private string _filter;
        private string _when;
        private Vector3 _holdAt;
        private float _holdYaw, _camYaw, _camPitch;
        private bool _hold, _look;
        /// <summary>How far in front of (or behind) the player the close-up camera stands; 0 for a fixed camera.</summary>
        private float _onMalik;
        private Vector3 _cinePos, _cineLook;
        private float _cineFov;
        private bool _cine;

        /// <summary>Keeps the autosave quiet while a picture run or the autopilot plays, so the owner's own save is never written over.</summary>
        internal static void HoldAutosave(bool hold)
        {
            if (Game.Root == null) return;
            System.Reflection.FieldInfo last = LastAutosave();
            if (last != null) last.SetValue(Game.Root, hold ? Time.unscaledTime + 1000000f : Time.unscaledTime);
        }

        /// <summary>True while a picture run, a test walk or the autopilot holds the saves: shrines and event receipts then write nothing either.</summary>
        public static bool SavesHeld
        {
            get
            {
                if (Game.Root == null) return false;
                System.Reflection.FieldInfo last = LastAutosave();
                return last != null && (float)last.GetValue(Game.Root) > Time.unscaledTime + 1000f;
            }
        }

        private static System.Reflection.FieldInfo LastAutosave()
        {
            return typeof(GameRoot).GetField("_lastAutosave", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        }

        public static void ResetStatics()
        {
            Busy = false;
            Message = "";
        }

        /// <summary>Starts a run in Play mode. only is a comma list of place ids (empty for all); when picks day, night, rain (empty for all).</summary>
        public static string Begin(string set, string only, string when = "")
        {
            if (!Application.isPlaying) return "not in Play mode";
            if (Busy) return "busy: " + Message;
            GameObject go = new GameObject("Look Shots");
            DontDestroyOnLoad(go);
            LookShots run = go.AddComponent<LookShots>();
            run._folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Look/" + set));
            run._filter = only ?? "";
            run._when = when ?? "";
            Busy = true;
            Message = "starting";
            run.StartCoroutine(run.Run());
            return "started " + set;
        }

        private IEnumerator Run()
        {
            Directory.CreateDirectory(_folder);
            float limit = Time.realtimeSinceStartup + 240f;
            float nextTry = 0f;
            while (Time.realtimeSinceStartup < limit)
            {
                if (Game.Root != null && Game.State == GameState.Title && Time.realtimeSinceStartup > nextTry)
                {
                    nextTry = Time.realtimeSinceStartup + 6f;
                    Game.Root.NewGame(true);
                }
                if (Game.State == GameState.Playing && Game.Player != null && Game.Cam != null && Game.Atmo != null && QaSession.Interruption() == null) break;
                Message = "waiting for Free Roam (" + Game.State + ")";
                yield return null;
            }
            if (Game.State != GameState.Playing) { Finish("the game did not reach Free Roam"); yield break; }
            BuildSpots();
            Game.Atmo.Frozen = true;
            Game.Player.ControlsEnabled = false;
            if (Game.Player.Health != null) Game.Player.Health.Invulnerable = true;
            bool grain = Settings.FilmGrain;
            Settings.FilmGrain = false;
            _csv.Append("file,ms,triangles,batches,setpass,x,y,z,cx,cy,cz,pitch,yaw,fov\n");
            int count = 0;
            foreach (Spot spot in _spots)
            {
                if (_filter.Length > 0 && ("," + _filter + ",").IndexOf("," + spot.Id + ",", StringComparison.Ordinal) < 0) continue;
                string[] conditions = spot.Outdoor ? new[] { "day", "night", "rain" } : new[] { "day" };
                bool arrived = false;
                foreach (string condition in conditions)
                {
                    if (_when.Length > 0 && ("," + _when + ",").IndexOf("," + condition + ",", StringComparison.Ordinal) < 0) continue;
                    Message = spot.Id + " " + condition;
                    SetSky(condition);
                    if (!arrived)
                    {
                        arrived = true;
                        IEnumerator go = null;
                        try { go = spot.Arrive(); }
                        catch (Exception e) { Log.Exception("[Look] " + spot.Id, e); }
                        while (go != null)
                        {
                            bool more;
                            try { more = go.MoveNext(); }
                            catch (Exception e) { Log.Exception("[Look] " + spot.Id, e); break; }
                            if (!more) break;
                            yield return go.Current;
                        }
                    }
                    if (Game.Cam != null) Game.Cam.CutHistory();
                    yield return Settle(spot.Settle + (condition == "day" ? 0.6f : 1.2f));
                    float t0 = Time.realtimeSinceStartup;
                    int f0 = Time.frameCount;
                    while (Time.frameCount - f0 < 12) yield return null;
                    float ms = (Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, Time.frameCount - f0);
                    yield return new WaitForEndOfFrame();
                    string file = spot.Id + "_" + condition + ".png";
                    int w, h;
                    string error = GoldenShots.SaveScreen(Path.Combine(_folder, file), out w, out h);
                    if (error != null) Log.Warn("[Look] " + error);
                    else count++;
                    int tris = 0, batches = 0, setpass = 0;
#if UNITY_EDITOR
                    tris = UnityEditor.UnityStats.triangles;
                    batches = UnityEditor.UnityStats.batches;
                    setpass = UnityEditor.UnityStats.setPassCalls;
#endif
                    Vector3 at = Game.PlayerPosition;
                    if (Game.Cam != null && Game.Cam.Cam != null) { Transform eye = Game.Cam.Cam.transform; _eye = eye.position; _aim = eye.eulerAngles; _lens = Game.Cam.Cam.fieldOfView; }
                    _csv.AppendFormat(CultureInfo.InvariantCulture, "{0},{1:0.0},{2},{3},{4},{5:0.0},{6:0.0},{7:0.0},{8:0.00},{9:0.00},{10:0.00},{11:0.0},{12:0.0},{13:0}\n", file, ms, tris, batches, setpass, at.x, at.y, at.z, _eye.x, _eye.y, _eye.z, _aim.x, _aim.y, _lens);
                    if (w != 1920 || h != 1080) Log.Warn("[Look] picture is " + w + "x" + h + ", not 1920x1080");
                }
                if (arrived)
                {
                    try { if (spot.Leave != null) spot.Leave(); }
                    catch (Exception e) { Log.Exception("[Look] leaving " + spot.Id, e); }
                    Clear();
                    if (!spot.Outdoor && spot.Leave != null) yield return Wait(1.6f); // the door fades before it lets the player out
                }
            }
            Settings.FilmGrain = grain;
            File.WriteAllText(Path.Combine(_folder, "shots_" + DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture) + ".csv"), _csv.ToString());
            SetSky("day");
            Finish("done: " + count + " pictures in " + _folder);
        }

        private void Finish(string message)
        {
            HoldAutosave(false);
            Message = message;
            Log.Info("[Look] " + message);
            _hold = false;
            _cine = false;
            if (Game.Cam != null && Game.Cam.InCinematic) Game.Cam.ClearCinematic();
            if (Game.Hud != null) Game.Hud.Hidden = false;
            if (Game.Atmo != null) Game.Atmo.Frozen = false;
            if (Game.Player != null)
            {
                Game.Player.ControlsEnabled = true;
                if (Game.Player.Health != null) Game.Player.Health.Invulnerable = false;
            }
            Busy = false;
            Destroy(gameObject);
        }

        private void Update()
        {
            HoldAutosave(true);
            // Story cards and shop screens must not cover a picture.
            if (Game.State != GameState.Title && Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
        }

        private void LateUpdate()
        {
            if (Game.Hud != null) Game.Hud.Hidden = true;
            if (Game.Cam == null) return;
            if (_cine)
            {
                // Placed directly: the game's cinematic camera steps in from walls and people, and blurs the background.
                if (_onMalik != 0f && Game.Player != null)
                {
                    Transform t = Game.Player.transform;
                    Vector3 f = MathUtil.Flat(t.forward).normalized, r = new Vector3(f.z, 0f, -f.x);
                    _cinePos = t.position + f * _onMalik + r * 0.55f + Vector3.up * 1.5f;
                    _cineLook = t.position + Vector3.up * 1.12f;
                }
                Game.Cam.transform.SetPositionAndRotation(_cinePos, Quaternion.LookRotation((_cineLook - _cinePos).normalized, Vector3.up));
                Game.Cam.Cam.fieldOfView = _cineFov;
                Game.Cam.Cam.nearClipPlane = 0.1f;
                return;
            }
            if (_look)
            {
                Game.Cam.Yaw = _camYaw;
                Game.Cam.Pitch = _camPitch;
            }
        }

        private static void SetSky(string condition)
        {
            Atmosphere a = Game.Atmo;
            if (a == null) return;
            a.SetWeather(condition == "rain" ? Weather.Rain : Weather.Clear, true);
            a.SetTime(condition == "night" ? 22f : (condition == "rain" ? 16f : 10.5f));
        }

        private static IEnumerator Settle(float seconds)
        {
            float start = Time.realtimeSinceStartup;
            int frames = 0;
            while (true)
            {
                frames++;
                float elapsed = Time.realtimeSinceStartup - start;
                bool compiling = false;
#if UNITY_EDITOR
                compiling = UnityEditor.ShaderUtil.anythingCompiling && elapsed < seconds + 40f;
#endif
                if (frames >= 30 && elapsed >= seconds && !compiling) yield break;
                yield return null;
            }
        }

        // ------------------------------------------------------------------ moving about

        /// <summary>Puts the player on the ground at a point and points the ordinary camera the way they face.</summary>
        private void Stand(Vector3 at, float yaw, float pitch)
        {
            _cine = false;
            if (Game.Cam != null && Game.Cam.InCinematic) Game.Cam.ClearCinematic();
            Vector3 ground = GameRoot.FindGround(at + Vector3.up * 1.2f);
            Game.Player.Teleport(ground + Vector3.up * 0.05f, yaw);
            _holdAt = ground;
            _holdYaw = yaw;
            _camYaw = yaw;
            _camPitch = pitch;
            _hold = true;
            _look = true;
        }

        private static float YawTo(Vector3 from, Vector3 to) { return MathUtil.YawOf(MathUtil.Flat(to - from)); }

        private void StandLooking(Vector3 at, Vector3 lookAt, float pitch) { Stand(at, YawTo(at, lookAt), pitch); }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private void Clear()
        {
            for (int i = 0; i < _spawned.Count; i++) if (_spawned[i] != null) Destroy(_spawned[i]);
            _spawned.Clear();
            _cine = false;
            _onMalik = 0f;
            if (Game.Cam != null && Game.Cam.InCinematic) Game.Cam.ClearCinematic();
        }

        private static VenueBinding04C Venue(string part)
        {
            if (Game.Inhabited == null || Game.Inhabited.Venues == null) return null;
            foreach (VenueBinding04C v in Game.Inhabited.Venues)
                if (v != null && v.Definition != null && v.Definition.Id != null && v.Definition.Id.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return v;
            return null;
        }

        private void Add(string id, bool outdoor, Func<IEnumerator> arrive, Action leave = null, float settle = 2.6f)
        {
            _spots.Add(new Spot { Id = id, Outdoor = outdoor, Arrive = arrive, Leave = leave, Settle = settle });
        }

        private void BuildSpots()
        {
            _spots.Clear();
            Add("home_court", true, () => At(new Vector3(7.5f, 0f, -12f), new Vector3(-30f, 0f, 14f), 2f));
            Add("court_plaza", true, () => At(new Vector3(6f, 0f, 14f), new Vector3(-6f, 0f, 120f), 0f));
            Add("archive", true, () => At(new Vector3(-6f, 0f, 112f), new Vector3(-6f, 0f, 152f), -4f));
            Add("busy_street", true, BusyStreet);
            Add("strip", true, () => At(GoldenGround("strip_street"), GoldenLook("strip_street"), 2f));
            Add("shop", false, ShopInterior, LeaveInterior);
            Add("home_inside", false, () => VenueInside("loft"));
            Add("forge", true, () => VenueOutside("forge", 22f, -2f));
            Add("forge_inside", false, () => VenueInside("forge"));
            Add("keep", true, Keep, null, 3.4f);
            Add("waterside", true, () => At(GoldenGround("sunken_row_canal"), GoldenLook("sunken_row_canal"), 4f));
            Add("badlands", true, Badlands, null, 3.2f);
            Add("snow", true, () => At(CityLayout.WardenOutpostCenter + new Vector3(-26f, 0f, -26f), CityLayout.WardenOutpostCenter, 2f), null, 3.4f);
            Add("veil", false, Veil, LeaveVeil, 4f);
            Add("fight", true, Fight, EndFight, 1.4f);
            Add("creature", true, CreatureCloseUp, EndFight, 1.6f);
            Add("malik_front", true, () => MalikView(true));
            Add("malik_back", true, () => MalikView(false));
            Add("people", true, People, EndFight, 1.2f);
            Add("driving", true, Driving, StopDriving, 1.4f);
        }

        private IEnumerator At(Vector3 at, Vector3 look, float pitch)
        {
            StandLooking(at, look, pitch);
            yield return Wait(0.6f);
            StandLooking(at, look, pitch);
            yield return Wait(0.6f);
        }

        private static Vector3 GoldenGround(string id)
        {
            foreach (GoldenView v in GoldenViews.Build(Game.Layout)) if (v.Id == id) return new Vector3(v.Position.x, 0f, v.Position.z);
            return Vector3.zero;
        }

        private static Vector3 GoldenLook(string id)
        {
            foreach (GoldenView v in GoldenViews.Build(Game.Layout)) if (v.Id == id) return v.LookAt;
            return Vector3.forward;
        }

        /// <summary>The pavement beside the longest street near the centre, looking along it.</summary>
        private IEnumerator BusyStreet()
        {
            CityLayout layout = Game.Layout;
            RoadEdge best = null;
            float bestScore = float.MinValue;
            foreach (RoadEdge e in layout.Edges)
            {
                Vector3 a = layout.Nodes[e.A].Pos, b = layout.Nodes[e.B].Pos;
                Vector3 mid = (a + b) * 0.5f;
                if (Mathf.Abs(mid.y) > 1f) continue;
                float score = Vector3.Distance(a, b) * 0.6f - Mathf.Abs(new Vector2(mid.x, mid.z).magnitude - 420f) * 0.35f;
                if (score > bestScore) { bestScore = score; best = e; }
            }
            if (best == null) yield break;
            Vector3 from = layout.Nodes[best.A].Pos, to = layout.Nodes[best.B].Pos;
            Vector3 dir = MathUtil.Flat(to - from).normalized;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            Vector3 at = Vector3.Lerp(from, to, 0.3f) + side * (best.Width * 0.5f + 1.6f);
            yield return At(at, at + dir * 60f - side * 9f, 3f);
            yield return Wait(4f);
        }

        private IEnumerator ShopInterior()
        {
            InteriorSite pick = null;
            if (Game.Interiors != null)
                foreach (InteriorSite s in Game.Interiors.Sites)
                    if (pick == null || s.Kind.ToString().IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0 || s.Name.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0) { pick = s; if (pick.Name.IndexOf("Shop", StringComparison.OrdinalIgnoreCase) >= 0) break; }
            if (pick == null) yield break;
            Stand(pick.Outside, pick.Yaw, 4f);
            yield return Wait(0.5f);
            _look = false;
            System.Reflection.MethodInfo enter = typeof(CityInteriors).GetMethod("TryEnter", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (enter != null) enter.Invoke(Game.Interiors, new object[] { pick });
            yield return Wait(1.4f);
            _look = true;
            _camYaw = pick.Yaw;
            _camPitch = 6f;
        }

        private void LeaveInterior()
        {
            if (Game.Interiors != null) Game.Interiors.Leave();
        }

        private IEnumerator VenueOutside(string id, float back, float pitch)
        {
            VenueBinding04C v = Venue(id);
            if (v == null) { Log.Warn("[Look] no venue " + id); yield break; }
            Vector3 outward = MathUtil.Flat(v.Outward).normalized;
            Vector3 side = new Vector3(outward.z, 0f, -outward.x);
            Vector3 at = v.Entrance + outward * back + side * 5f;
            yield return At(at, v.Entrance - outward * 6f, pitch);
        }

        private IEnumerator VenueInside(string id)
        {
            VenueBinding04C v = Venue(id);
            if (v == null) { Log.Warn("[Look] no venue " + id); yield break; }
            Vector3 outward = MathUtil.Flat(v.Outward).normalized;
            Vector3 at = v.Entrance - outward * 5.5f;
            Stand(new Vector3(at.x, v.Entrance.y, at.z), MathUtil.YawOf(-outward), 5f);
            yield return Wait(1f);
        }

        private IEnumerator Keep()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Views == null || war.Views.Count == 0) { Log.Warn("[Look] no keeps"); yield break; }
            KeepView k = war.Views[0];
            Vector3 gate = k.GateWorld;
            Vector3 dir = MathUtil.Flat(gate - k.Center).normalized;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            yield return At(gate + dir * 26f + side * 9f, k.Center, -3f);
            yield return Wait(1f);
        }

        private IEnumerator Badlands()
        {
            Vector3 at = GoldenGround("desert_motel"), look = GoldenLook("desert_motel");
            WildsPlan wilds = Game.Wilds != null ? Game.Wilds.Plan : null;
            if (wilds != null)
            {
                float best = float.MaxValue;
                foreach (WildPiece p in wilds.Pieces)
                {
                    if (p.Kind != WildPieceKind.RockSpire || p.Position.x > -960f) continue;
                    float d = Mathf.Abs(p.Position.x + 1150f) + Mathf.Abs(p.Position.z) - p.Size.y * 14f;
                    if (d < best) { best = d; look = p.Position; at = p.Position + new Vector3(30f, 0f, -18f); }
                }
            }
            yield return At(at, look, -3f);
            yield return Wait(1f);
        }

        private IEnumerator Veil()
        {
            StandLooking(new Vector3(6f, 0f, 14f), new Vector3(-6f, 0f, 120f), 0f);
            yield return Wait(0.8f);
            if (Game.Inner != null) { Game.Inner.Shift(true, true); Game.Inner.DrainPaused = true; }
            yield return Wait(1.5f);
        }

        private void LeaveVeil()
        {
            if (Game.Inner != null && Game.Inner.IsInner) Game.Inner.Shift(false, true);
        }

        private static readonly Vector3 Stage = new Vector3(2f, 0f, 20f);

        private IEnumerator Fight()
        {
            StandLooking(Stage, Stage + new Vector3(-10f, 0f, 60f), 3f);
            yield return Wait(0.6f);
            Vector3 f = MathUtil.Flat(Game.Player.transform.forward).normalized, r = new Vector3(f.z, 0f, -f.x);
            System.Random rnd = new System.Random(77);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = GameRoot.FindGround(Stage + f * (7f + i * 1.7f) + r * ((i - 2) * 2.7f) + Vector3.up);
                NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, YawTo(p, Stage), i == 2 ? NpcRole.Swat : NpcRole.Enemy, Appearance.Random(rnd), -1);
                if (n != null) { n.gameObject.name = "Look enemy " + i; _spawned.Add(n.gameObject); }
            }
            if (Game.Player.Weapons != null)
            {
                Game.Player.Weapons.Inventory.Give(WeaponId.ArcCarbine, 200);
                Game.Player.Weapons.Inventory.Select(WeaponId.ArcCarbine);
            }
            yield return Wait(1.2f);
        }

        private IEnumerator CreatureCloseUp()
        {
            StandLooking(Stage, Stage + new Vector3(-10f, 0f, 60f), 4f);
            yield return Wait(0.5f);
            Vector3 f = MathUtil.Flat(Game.Player.transform.forward).normalized, r = new Vector3(f.z, 0f, -f.x);
            string[] ids = { "neon_jackal", "quartz_drake", "shard_golem" };
            for (int i = 0; i < ids.Length; i++)
            {
                Vector3 p = GameRoot.FindGround(Stage + f * (3.0f + i * 1.8f) + r * ((i - 1) * 2.7f + 0.5f) + Vector3.up);
                CreatureSpawnOptions o = new CreatureSpawnOptions { Hostile = false, CalmUntilProvoked = true, NoRewards = true, Persistent = true, Tag = "look_shots", Seed = 11 + i };
                CharacterBase c = Game.Creatures != null ? Game.Creatures.Spawn(ids[i], p, YawTo(p, Stage) + 24f, o) : null;
                if (c != null) _spawned.Add(c.gameObject);
            }
            yield return Wait(1.2f);
        }

        private void EndFight()
        {
            if (Game.Creatures != null) Game.Creatures.DespawnTag("look_shots");
        }

        private IEnumerator MalikView(bool front)
        {
            StandLooking(Stage, Stage + new Vector3(-10f, 0f, 60f), 4f);
            yield return Wait(0.7f);
            _onMalik = front ? 2.0f : -2.3f;
            _cineFov = 46f;
            _cine = true;
            yield return Wait(0.4f);
        }

        private IEnumerator People()
        {
            StandLooking(Stage + new Vector3(0f, 0f, 14f), Stage + new Vector3(-10f, 0f, 60f), 4f);
            yield return Wait(0.5f);
            Vector3 o = Stage + new Vector3(0f, 0f, 14f);
            Vector3 f = MathUtil.Flat(Game.Player.transform.forward).normalized, r = new Vector3(f.z, 0f, -f.x);
            System.Random rnd = new System.Random(5);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = GameRoot.FindGround(o + f * (4.2f + (i % 2) * 1.5f) + r * ((i - 2.5f) * 1.25f) + Vector3.up);
                NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, YawTo(p, o) + (i - 2) * 9f, NpcRole.Civilian, BodyFactory.CivilianLook(rnd), -1);
                if (n != null) _spawned.Add(n.gameObject);
            }
            _cinePos = o + f * 0.6f + Vector3.up * 1.6f;
            _cineLook = o + f * 5f + Vector3.up * 1.15f;
            _cineFov = 50f;
            _cine = true;
            yield return Wait(0.8f);
        }

        private Vehicle _car;

        private IEnumerator Driving()
        {
            IEnumerator street = BusyStreet();
            while (street.MoveNext()) yield return street.Current;
            Vector3 f = Quaternion.Euler(0f, _holdYaw, 0f) * Vector3.forward, r = new Vector3(f.z, 0f, -f.x);
            VehicleDef def = VehicleDatabaseForPictures();
            Vector3 at = GameRoot.FindGround(_holdAt - r * 6f + f * 4f + Vector3.up);
            _car = Vehicle.Spawn(def, at, _holdYaw, null, false);
            _look = false;
            _hold = false;
            yield return Wait(0.4f);
            if (_car != null) Game.Player.EnterVehicleImmediate(_car, 0);
            yield return Wait(0.8f);
        }

        private static VehicleDef VehicleDatabaseForPictures() { return VehicleDb.FirstOfClass(VehicleClass.Sports) ?? VehicleDb.Get(0); }

        private void StopDriving()
        {
            if (Game.Player != null && Game.Player.InVehicle) Game.Player.ExitVehicleImmediate(false);
            if (_car != null) Destroy(_car.gameObject);
            _car = null;
        }
    }
}
