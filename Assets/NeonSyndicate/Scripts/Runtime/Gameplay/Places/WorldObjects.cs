using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// All things of the world a gauntlet can work on: some five hundred of the open world (WorldObjectPlanner) and those of the
    /// hidden places that stand now (AddPlace). Nothing here has an Update of its own. Twice a second the 64 m cells round him
    /// are read: what is within 60 m gets one of 48 bodies with solid boxes, what is farther, to 220 m, is drawn as instanced
    /// plain shapes. The parts: WorldObjects.Strike (a strike comes in, a thing opens, it pays), WorldObjects.Live (what moves
    /// for longer than a moment), WorldObjects.View (bodies, far shapes, signs), WorldObjects.Read (steles, the beacon map),
    /// WorldObjects.Debug. The rules without the engine are in WorldObjectTable.
    /// </summary>
    [DefaultExecutionOrder(111)]
    public sealed partial class WorldObjects : MonoBehaviour, IWorldSystem
    {
        private const string LogPrefix = "[PLACE] ";
        private const string OverlayKey = "World objects", MapKey = "World objects";
        private const float PollEvery = 0.5f, CellSize = 64f, HalfWorld = 1664f;
        private const int CellSide = 52;

        public static WorldObjects Instance { get; private set; }

        /// <summary>An object was opened, woken, broken or grown.</summary>
        public static event Action<ObjSpot> Opened;
        /// <summary>A strike of the right family (or any hit where any counts) reached an object, also when it takes more to open it.</summary>
        public static event Action<ObjSpot> Struck;

        private readonly List<WorldThing> _all = new List<WorldThing>(700);
        private readonly Dictionary<int, WorldThing> _byId = new Dictionary<int, WorldThing>(700);
        private readonly WorldThing[] _cells = new WorldThing[CellSide * CellSide];
        private Transform _root;
        private float _poll, _cost, _logged;
        private int _troubles;
        private bool _planned;

        // ================================================================== start and end

        /// <summary>Boot step (GameExtras.Boot, right before the places). Uses only the registries.</summary>
        public void Init()
        {
            Instance = this;
            ObjectSounds.Warm();
            WorldSystems.Register(this);
            _root = new GameObject("World objects").transform;
            _root.SetParent(transform, false);
            HudOverlays.Register(OverlayKey, DrawOverlay);
            MapOverlays.Register(MapKey, 46, DrawMap);
            BattleHooks.Swung += OnSwung;
            BattleHooks.Cast += OnCast;
            Settle();
        }

        private void OnDestroy()
        {
            HudOverlays.Unregister(OverlayKey);
            MapOverlays.Unregister(MapKey);
            BattleHooks.Swung -= OnSwung;
            BattleHooks.Cast -= OnCast;
            WorldSystems.All.Remove(this);
            if (Instance == this) Instance = null;
        }

        /// <summary>Forgets everything that outlives a scene. Called from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            _world = null;
            WorldObjectRock.ResetStatics();
            Opened = null;
            Struck = null;
            ResetView();
        }

        internal static void RaiseOpened(ObjSpot s) { Tell(Opened, s); }

        private static void Tell(Action<ObjSpot> who, ObjSpot s)
        {
            if (who == null) return;
            foreach (Delegate d in who.GetInvocationList())
                try { ((Action<ObjSpot>)d)(s); } catch (Exception e) { Log.Exception(LogPrefix + "Object listener", e); }
        }

        // ================================================================== the list

        /// <summary>Puts one object into the world and gives back its id. An id that is there already is moved.</summary>
        public int Add(ObjSpot s)
        {
            WorldThing t = Put(s, PlaceRules.PlaceOf(s.Id));
            Tie(t);
            for (int i = 0; i < _all.Count; i++) if (_all[i].Spot.Link == s.Id && _all[i].To != t) Tie(_all[i]);
            _poll = 0f;
            return s.Id;
        }

        private WorldThing Put(ObjSpot s, int place)
        {
            WorldThing t;
            if (_byId.TryGetValue(s.Id, out t)) Drop(t);
            t = new WorldThing { Spot = s, Bit = WorldObjectTable.Bit(s.Id), Place = place };
            WarFamily own;
            // A maker may leave the family of a brazier or a slab open: the kind knows it.
            if (WorldObjectTable.FamilyOf(s.Kind, out own)) t.Spot.Family = own;
            t.Open = WorldObjectTable.Read(PlaceSystem.Book.ObjOpen, t.Bit);
            _all.Add(t);
            _byId[s.Id] = t;
            int cell = CellOf(s.At);
            t.NextInCell = _cells[cell];
            _cells[cell] = t;
            return t;
        }

        /// <summary>Ties a thing to what its Link points at. Called when both ends may be there.</summary>
        private void Tie(WorldThing t)
        {
            t.To = null;
            WorldThing to;
            if (t.Spot.Link <= 0 || !_byId.TryGetValue(t.Spot.Link, out to) || to == t) return;
            t.To = to;
            if (!WorldObjectTable.Holds(t.Kind)) return;
            for (WorldThing l = to.Lock; l != null; l = l.NextLock) if (l == t) return;
            t.NextLock = to.Lock;
            to.Lock = t;
            to.Hidden = to.Kind == ObjKind.Node && t.Kind == ObjKind.HollowBoulder && !t.Open;
        }

        private void Drop(WorldThing t)
        {
            if (t.Body != null) LetGo(t.Body);
            _all.Remove(t);
            _byId.Remove(t.Spot.Id);
            int cell = CellOf(t.Spot.At);
            if (_cells[cell] == t) _cells[cell] = t.NextInCell;
            else
                for (WorldThing o = _cells[cell]; o != null; o = o.NextInCell)
                    if (o.NextInCell == t) { o.NextInCell = t.NextInCell; break; }
            t.NextInCell = null;
        }

        private static int CellOf(Vector3 p) { return CellAxis(p.x) + CellAxis(p.z) * CellSide; }
        private static int CellAxis(float v) { return Mathf.Clamp((int)((v + HalfWorld) / CellSize), 0, CellSide - 1); }

        /// <summary>The things of a hidden place that was just built. Its bits decide what stands open.</summary>
        public void AddPlace(PlaceId id, List<ObjSpot> spots)
        {
            RemovePlace(id);
            if (spots == null) return;
            BattleSave book = PlaceSystem.Book;
            // A day passed since its nodes were cut: they grew back while nobody was there.
            bool grown = book.PlaceState != null && (int)id < book.PlaceState.Length && PlaceRules.Has(book.PlaceState[(int)id], PlaceRules.Regrow);
            if (grown) book.PlaceState[(int)id] &= ~PlaceRules.Regrow;
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i].Id <= 0) continue;
                if (grown && spots[i].Kind == ObjKind.Node) WorldObjectTable.Write(book.ObjOpen, WorldObjectTable.Bit(spots[i].Id), false);
                Put(spots[i], (int)id);
            }
            for (int i = 0; i < _all.Count; i++) if (_all[i].Place == (int)id) Tie(_all[i]);
            _poll = 0f;
        }

        /// <summary>The things of a place leave with it.</summary>
        public void RemovePlace(PlaceId id)
        {
            for (int i = _all.Count - 1; i >= 0; i--) if (_all[i].Place == (int)id) Drop(_all[i]);
        }

        /// <summary>The things of the open world. Called once, when the wilds are planned.</summary>
        internal void AddWorld(WorldObjectPlan plan)
        {
            if (plan == null || _planned) return;
            _planned = true;
            for (int i = 0; i < plan.All.Count; i++)
            {
                WorldThing t = Put(plan.All[i].Spot, -1);
                t.Veil = plan.All[i].Veil;
                t.Wild = plan.All[i].Wild;
            }
            for (int i = 0; i < _all.Count; i++) if (_all[i].Place < 0) Tie(_all[i]);
            _poll = 0f;
        }

        // ================================================================== open or not

        /// <summary>True when an object stands open now, or was opened for good when its place is not built.</summary>
        public bool IsOpen(int id)
        {
            WorldThing t;
            return _byId.TryGetValue(id, out t) ? t.Open : WorldObjectTable.Read(PlaceSystem.Book.ObjOpen, WorldObjectTable.Bit(id));
        }

        /// <summary>Puts an object at rest, open or shut, without a sound and without paying (lessons, debug).</summary>
        public void SetOpen(int id, bool open)
        {
            WorldObjectTable.Write(PlaceSystem.Book.ObjOpen, WorldObjectTable.Bit(id), open);
            WorldThing t;
            if (!_byId.TryGetValue(id, out t)) return;
            t.Open = open;
            Rest(t);
        }

        /// <summary>A place begins anew (debug): its things are shut again; its wheel may stand open already.</summary>
        internal void ForgetPlace(PlaceId id, bool openWheel)
        {
            int[] bits = PlaceSystem.Book.ObjOpen;
            int from = WorldObjectTable.Bit(PlaceRules.FirstId(id) + 1) - 1;
            for (int i = 1; i < WorldObjectTable.PlaceIds; i++) WorldObjectTable.Write(bits, from + i, false);
            for (int i = 0; i < _all.Count; i++)
            {
                WorldThing t = _all[i];
                if (t.Place != (int)id) continue;
                bool wheel = openWheel && (t.Kind == ObjKind.GlassDoor || t.Kind == ObjKind.WheelLock);
                if (wheel) WorldObjectTable.Write(bits, t.Bit, true);
                t.Open = wheel;
                Rest(t);
            }
        }

        /// <summary>A thing stands as its open flag says, with nothing running on it, and what it holds is told.</summary>
        private void Rest(WorldThing t)
        {
            t.Step = 0;
            t.Way = 0f;
            t.Moved = Vector3.zero;
            t.Until = t.Again = t.SignUntil = 0f;
            if (t.To != null && t.To.Kind == ObjKind.Node && t.Kind == ObjKind.HollowBoulder) Show(t.To, t.Open);
            if (t.Body != null) Dress(t.Body, t);
        }

        private void Show(WorldThing t, bool on)
        {
            t.Hidden = !on;
            if (t.Hidden && t.Body != null) LetGo(t.Body);
        }

        // ================================================================== saves

        public void ResetAll() { Again(); }

        /// <summary>The bits are written with the war's battle block.</summary>
        public void Capture(SaveData d) { }

        public void Restore(SaveData d) { Again(); }

        /// <summary>Another play begins: every body goes back, every thing stands as the saved bits say.</summary>
        private void Again()
        {
            ClearBlows();
            EndPull();
            CloseText();
            for (int i = 0; i < _bodies.Count; i++) LetGo(_bodies[i]);
            _wakes = 0;
            _batches = 0;
            _poll = 0f;
            BattleSave book = PlaceSystem.Book;
            Array.Clear(_opened, 0, _opened.Length);
            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].Open = WorldObjectTable.Read(book.ObjOpen, _all[i].Bit);
                if (_all[i].Open) _opened[(int)_all[i].Kind]++;
            }
            for (int i = 0; i < _all.Count; i++) Rest(_all[i]);
            _marksDirty = true;
            // The Artifacts count what he read and cut: they hear the whole count after a load and after a new game.
            Artifacts.Told("Steles", SteleText.Read(book.Steles));
            Artifacts.Told("NodesCut", book.NodesCut);
        }

        // ================================================================== the frame

        private void Update()
        {
            GameState state = Game.State;
            if (state == GameState.Title || state == GameState.Loading) return;
            float dt = Time.deltaTime;
            PlayerController p = Game.Player;
            if (dt <= 0f || p == null) return;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                dt = Mathf.Min(dt, 0.1f);
                Vector3 me = p.transform.position;
                _poll -= dt;
                if (_poll <= 0f)
                {
                    _poll = PollEvery;
                    Poll(me);
                }
                WakeOne();
                TickBlows();
                TickLive(p, me, dt);
                TickPull(p, dt);
                TickText(me);
                DrawFar(me);
            }
            catch (Exception e)
            {
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "Objects", e);
                }
                if (++_troubles > 20)
                {
                    _troubles = 0;
                    EndPull();
                    ClearBlows();
                }
            }
            float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000f / System.Diagnostics.Stopwatch.Frequency;
            _cost = Mathf.Lerp(_cost, ms, 0.05f);
        }

        /// <summary>Twice a second: a new day for the nodes, who gets a body, who loses it, what is drawn from afar.</summary>
        private void Poll(Vector3 me)
        {
            NewDay();
            // The rooms of the city hang 1200 m up: there is nothing of ours near them.
            bool away = me.y > 700f;
            bool veil = Game.Inner != null && Game.Inner.IsInner;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldThing t = _bodies[i].Of;
                if (t != null && (away || t.Hidden || (t.Veil && !veil) || Away(t, me) > DropFrom)) LetGo(_bodies[i]);
            }
            _wakes = 0;
            _batches = 0;
            if (away) return;
            int x0 = CellAxis(me.x - FarFrom), x1 = CellAxis(me.x + FarFrom), z0 = CellAxis(me.z - FarFrom), z1 = CellAxis(me.z + FarFrom);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (WorldThing t = _cells[x + z * CellSide]; t != null; t = t.NextInCell)
                    {
                        if (t.Hidden || t.Body != null || (t.Veil && !veil)) continue;
                        float d = Away(t, me);
                        if (d > FarFrom) continue;
                        if (d <= NearFrom) Wish(t, d);
                        ShowFar(t);
                    }
        }

        /// <summary>How far a thing is for the eye: along the ground, with the height counted by half (roofs, canyons, the pit).</summary>
        private static float Away(WorldThing t, Vector3 me)
        {
            return MathUtil.FlatDistance(t.Spot.At, me) + Mathf.Max(0f, Mathf.Abs(t.Spot.At.y - me.y) - 20f) * 0.5f;
        }

        /// <summary>Crystal nodes that were cut grow back when a new day of the game begins.</summary>
        private void NewDay()
        {
            if (Game.Atmo == null) return;
            BattleSave book = PlaceSystem.Book;
            int day = Game.Atmo.Day;
            if (book.NodeDay == day) return;
            book.NodeDay = day;
            int grown = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                WorldThing t = _all[i];
                if (t.Kind != ObjKind.Node) continue;
                WorldObjectTable.Write(book.ObjOpen, t.Bit, false);
                if (!t.Open) continue;
                t.Open = false;
                Rest(t);
                grown++;
            }
            // The nodes of a place that is not built now grow when it is built again.
            int[] places = book.PlaceState;
            for (int i = 0; places != null && i < places.Length; i++) places[i] |= PlaceRules.Regrow;
            if (grown > 0) Log.Info(LogPrefix + "Day " + day + ": " + grown + " crystal nodes grew back.");
        }
    }
}
