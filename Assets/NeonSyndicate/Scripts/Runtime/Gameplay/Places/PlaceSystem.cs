using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The six hidden places. PlacePlanner finds their ground while the wilds are planned; this system builds a place when he
    /// comes near, one room in a frame, takes it down behind him, shows its far shape from a kilometre away, keeps its mark on
    /// the map and remembers what was done there (BattleSave.PlaceState). The ground is in PlaceSystem.Ground.cs, what happens
    /// inside in PlaceSystem.Beats.cs, how he is cared for in PlaceSystem.Care.cs, the plain rooms for a place whose maker is
    /// not done yet in PlaceSystem.Shell.cs, the debug calls in PlaceSystem.Debug.cs, the rules without the engine in
    /// PlaceRules, the storm in PlaceStorm.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed partial class PlaceSystem : MonoBehaviour, IWorldSystem
    {
        private const string LogPrefix = "[PLACE] ";
        private const float PollEvery = 0.5f;
        private static readonly string[] QuietKeys = { "Place:kiln", "Place:choir", "Place:tide", "Place:cage", "Place:rime", "Place:well" };
        private static readonly Color Seen = new Color(0.72f, 0.74f, 0.80f), Gold = new Color(1f, 0.80f, 0.32f);

        public static PlaceSystem Instance { get; private set; }

        /// <summary>One hidden place as it stands in the world now.</summary>
        private sealed class Place
        {
            public PlaceSite Site;
            public int Index;
            public Transform Root;
            public PlaceParts Parts;
            public GameObject Far;
            public PlaceSign Sign;
            public bool Signed;
            public Coroutine Work;
            public Blip Mark;
            public int MarkLook = -1;
            public bool Ready, Shell, FarDone;
            public readonly bool[] Door = new bool[5];
            public readonly List<int> Needs = new List<int>(), Lessons = new List<int>();
        }

        private readonly Place[] _places = new Place[PlacePlanner.Count];
        private Transform _root;
        private MenuPage _debugPage;
        private BattleSave _spare;
        private Place _building;
        private float _poll, _cost, _logged;
        private int _troubles;
        private bool _awake;

        // ================================================================== start and end

        /// <summary>Boot step (GameExtras.Boot, after the outer lands). Uses only the registries; everything else waits for the first Update.</summary>
        public void Init()
        {
            Instance = this;
            WorldSystems.Register(this);
            _debugPage = new MenuPage { Title = "Places", Order = 64, Draw = DrawDebug };
            DebugPages.Register(_debugPage);
            _root = new GameObject("Hidden places").transform;
            _root.SetParent(transform, false);
            for (int i = 0; _plan != null && i < PlacePlanner.Count; i++)
                if (_plan.Sites[i] != null) _places[i] = new Place { Site = _plan.Sites[i], Index = i };
            WorldObjects.Struck += OnStruck;
            WorldObjects.Opened += OnOpened;
            BattleHooks.Swung += OnSwung;
            BattleHooks.Cast += OnCast;
            PlaceCage.WayOpened += OnWayOpened;
            PlaceCage.CoilWoken += OnCoil;
            WriteLessons();
        }

        private void OnDestroy()
        {
            try { DropAll("closing"); } catch (Exception e) { Log.Exception(LogPrefix + "Closing", e); }
            WorldObjects.Struck -= OnStruck;
            WorldObjects.Opened -= OnOpened;
            BattleHooks.Swung -= OnSwung;
            BattleHooks.Cast -= OnCast;
            PlaceCage.WayOpened -= OnWayOpened;
            PlaceCage.CoilWoken -= OnCoil;
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            WorldSystems.All.Remove(this);
            if (Instance == this) Instance = null;
        }

        private static void WriteLessons()
        {
            MoveBook.Add("places.ember", "Hidden ways", "Ember opens glass", "Any Ember hit or power", "Any Ember hit or power", "Slag doors, cold braziers, ice, thorn hedges and wax seals.");
            MoveBook.Add("places.storm", "Hidden ways", "Storm wakes the dead", "Any Storm hit or power", "Any Storm hit or power", "Lifts, gates, beacons, pumps and chained posts.");
            MoveBook.Add("places.void", "Hidden ways", "Void pulls and breaks", "Any Void hit or power", "Any Void hit or power", "Cracked walls, far slabs, keystones, hollow boulders, anchor rings.");
            MoveBook.Add("places.glass", "Hidden ways", "Glass grows the way", "Any Glass hit or power", "Any Glass hit or power", "Bridge seeds, prisms, mirror stairs and cages of light.");
        }

        // ================================================================== saves

        /// <summary>The battle part of the war's save, where the places and objects keep their marks.</summary>
        internal static BattleSave Book
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                if (war != null && war.Book != null && war.Book.Battle != null) return war.Book.Battle;
                if (Instance == null) return new BattleSave();
                return Instance._spare ?? (Instance._spare = new BattleSave());
            }
        }

        /// <summary>What was done in a place (PlaceRules bits).</summary>
        public static int State(PlaceId id)
        {
            int[] all = Book.PlaceState;
            return all != null && (int)id < all.Length ? all[(int)id] : 0;
        }

        private static int Bits(Place a) { return State(a.Site.Id); }

        /// <summary>Notes that something was done. A finished beat is saved at once.</summary>
        private void Mark(Place a, int bit)
        {
            int[] all = Book.PlaceState;
            if (all == null || a.Index >= all.Length || (all[a.Index] & bit) == bit) return;
            all[a.Index] |= bit;
            Dress(a);
            Doors(a, false);
            if ((bit & (PlaceRules.Wheel | PlaceRules.Breach | PlaceRules.Guardian | PlaceRules.Artifact)) != 0 && Game.Root != null) Game.Root.Autosave();
        }

        public void ResetAll()
        {
            DropAll("a new game");
            _spare = null;
        }

        /// <summary>The bits are written with the war. A fight in a place is never saved.</summary>
        public void Capture(SaveData d) { }

        public void Restore(SaveData d)
        {
            DropAll("a load");
            _spare = null;
            _loaded = true;
        }

        /// <summary>Everything of the places leaves the world at once.</summary>
        private void DropAll(string why)
        {
            EndFight(why);
            LeavePlace();
            EndMove(true);
            EndLook();
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a == null) continue;
                TakeDown(a);
                if (a.Far != null) Destroy(a.Far);
                a.Far = null;
                if (a.Sign != null) Destroy(a.Sign.gameObject);
                a.Sign = null;
                a.Signed = false;
                Blip.Remove(a.Mark);
                a.Mark = null;
                a.MarkLook = -1;
                LocalQuiet.Release(QuietKeys[i]);
            }
            PlaceStorm.Clear();
            _building = null;
            _awake = false;
        }

        // ================================================================== the frame

        private void Update()
        {
            GameState state = Game.State;
            if (state == GameState.Title || state == GameState.Loading)
            {
                if (_awake) DropAll("the title");
                return;
            }
            float dt = Time.deltaTime;
            PlayerController p = Game.Player;
            if (dt <= 0f || p == null || _plan == null) return;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                dt = Mathf.Min(dt, 0.1f);
                if (!_awake) WakeUp();
                Vector3 me = p.transform.position;
                PlaceStorm.Follow(me, p.IsGroundedPublic || p.InVehicle);
                PlaceStorm.Draw(Game.Cam != null ? Game.Cam.transform.position : me, dt);
                TickMove(p);
                TickLook(dt);
                _poll -= dt;
                if (_poll <= 0f)
                {
                    _poll = PollEvery;
                    Poll(p, me);
                }
                if (Game.IsPlaying) TickHere(p, me, dt);
            }
            catch (Exception e)
            {
                // A bug here must never shut him into a room.
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "Frame", e);
                }
                if (++_troubles > 20)
                {
                    _troubles = 0;
                    EndFight("a fault");
                }
            }
            float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000f / System.Diagnostics.Stopwatch.Frequency;
            _cost = Mathf.Lerp(_cost, ms, 0.05f);
        }

        /// <summary>The first frame of a play: the storms rise round every place that is not done.</summary>
        private void WakeUp()
        {
            _awake = true;
            _poll = 0f;
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a == null) continue;
                a.Site.Done = PlaceRules.Done(Bits(a));
                PlaceStorm.Set(a.Site, !a.Site.Done, true);
                Dress(a);
            }
        }

        /// <summary>Twice a second: what is near enough to be seen, marked, built or taken down.</summary>
        private void Poll(PlayerController p, Vector3 me)
        {
            // The rooms of the city hang 1200 m up and the Underheart lies below: from there no place is near.
            bool madeFar = false, madeSign = false, away = WorldBounds.IsUnderground(me) || me.y > 700f;
            for (int i = 0; i < _places.Length; i++)
            {
                Place a = _places[i];
                if (a == null) continue;
                float d = away ? float.MaxValue : PlacePlanner.Outside(a.Site, me);
                if (d < PlaceRules.SeenFrom) Mark(a, PlaceRules.Found);
                // He flies toward a storm: it is heard before it takes his wings.
                if (d < PlacePlanner.StormRadius && !a.Site.Done && p.TravelState == TravelMode.Flight && !PlaceStorm.NoFlight(me)) PlaceSounds.Beat(a.Site.Id, 11, me);
                if (i != (int)PlaceId.Choir && !LocalQuiet.Holds(QuietKeys[i]))
                    LocalQuiet.AcquireAdmission(QuietKeys[i], PlacePlanner.ToWorld(a.Site.Origin, a.Site.Yaw, PlacePlanner.Rooms[i].Middle), 105f);
                if (a.Root == null && _building == null && d < PlaceRules.BuildFrom) Raise(a);
                else if (a.Root != null && a != _here && d > PlaceRules.DropFrom) TakeDown(a);
                bool far = d < PlaceRules.FarFrom && !a.Ready;
                if (far && (a.Far == null || a.FarDone != a.Site.Done) && !madeFar)
                {
                    madeFar = true;
                    if (a.Far != null) Destroy(a.Far);
                    a.Far = MakeFar(a.Site);
                    a.FarDone = a.Site.Done;
                    if (a.Far != null) a.Far.transform.SetParent(_root, true);
                }
                if (a.Far != null && a.Far.activeSelf != far) a.Far.SetActive(far);
                // What hangs in the sky over it, near or far, so that he sees from over a kilometre away that something is there.
                if (!a.Signed && !madeSign && LookFarLights.Paint != null)
                {
                    madeSign = a.Signed = true;
                    a.Sign = PlaceSign.Make(a.Site, _root);
                }
                if (a.Sign != null) a.Sign.Show(d < PlaceSignRules.SeenFrom);
            }
            Lid();
            if (_loaded)
            {
                _loaded = false;
                WakeInside(me);
            }
            if (_fight != PlaceFight.None && Greater() != null) EndFight(Greater());
        }

        /// <summary>The greater thing that goes on now, or null: a fight in a place ends for it.</summary>
        private static string Greater()
        {
            if (CrystalWarSystem.StoryMission || (Game.Missions != null && Game.Missions.Active != null)) return "a task";
            if (QaTools.Busy) return "a test run";
            if (HearthSystem.HoldsWarClock) return "the Shatter Night";
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) return "a great beast";
            return null;
        }

        // ================================================================== building and taking down

        private void Raise(Place a)
        {
            a.Root = new GameObject("Place " + a.Site.Name).transform;
            a.Root.SetParent(_root, false);
            a.Site.Done = PlaceRules.Done(Bits(a));
            a.Ready = a.Shell = false;
            _building = a;
            Try("sound", () => PlaceSounds.Warm(a.Site.Id, a.Site.Done));
            a.Work = StartCoroutine(Build(a));
        }

        /// <summary>One step a frame. When a maker's step fails the rest still comes, and at worst the plain rooms stand.</summary>
        private IEnumerator Build(Place a)
        {
            PlaceParts parts = null;
            IEnumerator steps = null;
            if (GroundOpen(a.Site.Id))
            {
                try { steps = Steps(a.Site, a.Root, out parts); }
                catch (Exception e) { Log.Exception(LogPrefix + a.Site.Name, e); }
            }
            else Log.Warn(LogPrefix + a.Site.Name + " lies under the sand, but the ground there was not opened (PlaceSystem.OpenGround in CityBuilder.BuildGround): plain rooms stand on it instead");
            while (steps != null)
            {
                bool more = false;
                try { more = steps.MoveNext(); }
                catch (Exception e) { Log.Exception(LogPrefix + a.Site.Name, e); }
                if (!more) break;
                yield return null;
            }
            if (parts == null || parts.Doors == null || parts.Doors.Length < 5 || parts.Doors[0] == null)
            {
                a.Shell = true;
                steps = Shell(a.Site, a.Root, parts = new PlaceParts());
                while (steps.MoveNext()) yield return null;
            }
            // A maker who spreads his own work gets a moment for his solid boxes.
            for (int i = 0; i < 4; i++) yield return null;
            a.Parts = parts;
            Try("bare floor", () => Bare(a.Site));
            PlaceRules.WheelNeeds(parts.Objects, a.Needs);
            PlaceRules.Lessons(parts.Objects, parts.GuardianCentre, parts.GuardianRadius, a.Lessons);
            // The lift, the anchor rings, the engines and the coils of the Stormcage Spire are part of the tower itself: it
            // draws them and answers for them (StrikePlace), so they are not put there a second time.
            if (a.Site.Id == PlaceId.Cage && !a.Shell)
            {
                a.Lessons.Clear();
                a.Lessons.Add(PlaceCage.CoilA);
                a.Lessons.Add(PlaceCage.CoilB);
                parts.Objects.RemoveAll(o => PlaceRules.TowersOwn(o.Id));
            }
            if (WorldObjects.Instance != null) WorldObjects.Instance.AddPlace(a.Site.Id, parts.Objects);
            Try("done look", () => { if (parts.SetDone != null) parts.SetDone(a.Site.Done); });
            Doors(a, true);
            Try("sound", () => PlaceSounds.Bed(a.Site.Id, a.Root, a.Site.Done));
            a.Ready = true;
            a.Work = null;
            if (_building == a) _building = null;
            Lid();
            Log.Info(LogPrefix + a.Site.Name + " stands" + (a.Shell ? " as plain rooms (its maker is not done)" : "") + ", " + parts.Objects.Count + " objects.");
            WakeInside(Game.Player != null ? Game.Player.transform.position : a.Site.Origin);
        }

        /// <summary>
        /// How each place is built: a maker who cut his work into steps offers BuildSteps, the others give their parts at once
        /// and spread the rest themselves.
        /// </summary>
        private static IEnumerator Steps(PlaceSite s, Transform root, out PlaceParts parts)
        {
            switch (s.Id)
            {
                case PlaceId.Kiln:
                    parts = new PlaceParts();
                    return PlaceKiln.BuildSteps(s, root, parts);
                case PlaceId.Tide:
                    parts = new PlaceParts();
                    return PlaceTide.BuildSteps(s, root, parts);
                case PlaceId.Choir: parts = PlaceChoir.Build(s, root); return null;
                case PlaceId.Cage:
                    parts = new PlaceParts();
                    return PlaceCage.BuildSteps(s, root, parts);
                case PlaceId.Rime:
                    parts = new PlaceParts();
                    return PlaceRime.BuildSteps(s, root, parts);
                default:
                    parts = new PlaceParts();
                    return PlaceWell.BuildSteps(s, root, parts);
            }
        }

        private static GameObject MakeFar(PlaceSite s)
        {
            try
            {
                switch (s.Id)
                {
                    case PlaceId.Kiln: return Landmark(s, PlaceKiln.Far(s));
                    case PlaceId.Choir: return Landmark(s, PlaceChoir.Far(s));
                    case PlaceId.Tide: return Landmark(s, PlaceTide.Far(s));
                    case PlaceId.Cage: return Landmark(s, PlaceCage.Far(s));
                    case PlaceId.Rime: return Landmark(s, PlaceRime.Far(s));
                    default: return Landmark(s, PlaceWell.Far(s));
                }
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + s.Name + " from afar", e);
                return new GameObject("Far " + s.Name);
            }
        }

        /// <summary>A maker's far shape, or a tall plain crystal while he has none.</summary>
        private static GameObject Landmark(PlaceSite s, GameObject made)
        {
            if (made != null && made.transform.childCount > 0) return made;
            if (made != null && made.GetComponent<Renderer>() != null) return made;
            if (made != null) Destroy(made);
            return PlainFar(s);
        }

        private void TakeDown(Place a)
        {
            if (a.Work != null) StopCoroutine(a.Work);
            a.Work = null;
            if (_building == a) _building = null;
            if (a.Root == null) return;
            if (_fightIn == a) EndFight("the place goes");
            DropKeeper(a);
            DropPrize(a);
            if (WorldObjects.Instance != null) WorldObjects.Instance.RemovePlace(a.Site.Id);
            Destroy(a.Root.gameObject);
            a.Root = null;
            a.Parts = null;
            a.Ready = a.Shell = false;
            Lid();
            a.Needs.Clear();
            a.Lessons.Clear();
        }

        /// <summary>Sets every door as the bits and the fight want it. Told anew when the place was just built.</summary>
        /// <summary>
        /// Keeps the floors of the Kiln and the pit of the Tidegrave free of plants and stones. The Choir hangs in the air, the
        /// other three tell the ground themselves.
        /// </summary>
        private static void Bare(PlaceSite s)
        {
            if (s.Id == PlaceId.Kiln)
                for (int i = 0; i < 5; i++) LookGround.Bare(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, -10f + i * 31f)), 22f);
            else if (s.Id == PlaceId.Tide) LookGround.Bare(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 0f, PlaceTidePlan.PitZ)), PlaceTidePlan.PitRadius + 3f);
        }

        private void Doors(Place a, bool all)
        {
            if (a.Parts == null || a.Parts.SetDoor == null) return;
            int bits = Bits(a);
            PlaceFight fight = _fightIn == a ? _fight : PlaceFight.None;
            for (int i = 0; i < 5; i++)
            {
                // The plain rooms have no way round their gate.
                bool open = (i == 0 && a.Shell) || PlaceRules.DoorOpen(a.Site.Id, i, bits, fight);
                if (!all && a.Door[i] == open) continue;
                bool sound = !all && open && a.Door[i] != open;
                a.Door[i] = open;
                try
                {
                    a.Parts.SetDoor(i, open);
                    if (sound && a.Parts.Doors[i] != null) PlaceSounds.Beat(a.Site.Id, i == 3 ? 9 : 1, a.Parts.Doors[i].position);
                }
                catch (Exception e) { Log.Exception(LogPrefix + "Door " + i + " of " + a.Site.Name, e); }
            }
        }

        // ================================================================== the map

        /// <summary>The mark of a place: grey when it was seen, its family's colour when he was there, gold when it is done.</summary>
        private void Dress(Place a)
        {
            int bits = Bits(a), look = PlaceRules.Done(bits) ? 3 : PlaceRules.Has(bits, PlaceRules.Entered) ? 2 : PlaceRules.Has(bits, PlaceRules.Found) ? 1 : 0;
            if (look == a.MarkLook) return;
            a.MarkLook = look;
            if (look == 0)
            {
                Blip.Remove(a.Mark);
                a.Mark = null;
                return;
            }
            if (a.Mark == null)
            {
                a.Mark = Blip.Add(BlipKind.Activity, null, a.Site.Origin, Seen, "?", "", false);
                a.Mark.Size = 1.1f;
            }
            a.Mark.Color = look == 3 ? Gold : look == 2 ? CrystalUi.Family(a.Site.Family) : Seen;
            a.Mark.Letter = look == 1 ? "?" : "";
            a.Mark.Label = look == 1 ? "A strange light" : a.Site.Name + (look == 3 ? " (done)" : "");
        }

        private static void Try(string what, Action run)
        {
            try { run(); }
            catch (Exception e) { Log.Exception(LogPrefix + what, e); }
        }
    }
}
