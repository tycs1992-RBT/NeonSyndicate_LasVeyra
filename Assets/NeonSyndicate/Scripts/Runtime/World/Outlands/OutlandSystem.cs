using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A place that stands in the world for good (a camp, a small Frostline place) and has a live part when the player is near.</summary>
    public abstract class OutlandPlace
    {
        protected readonly OutlandSystem Sys;
        /// <summary>The static part, turned to the place's own direction.</summary>
        protected Transform Shell { get; private set; }
        /// <summary>Lights, sounds, prompts and people: only there while the player is near.</summary>
        protected Transform Live { get; private set; }
        /// <summary>The middle of the place on the ground, and which way it looks (degrees).</summary>
        public Vector3 At { get; private set; }
        public float Yaw { get; private set; }
        /// <summary>True while the live part is there.</summary>
        public bool Awake { get { return Live != null; } }
        /// <summary>True after an error: it stays as it is and is left alone.</summary>
        public bool Broken;

        protected OutlandPlace(OutlandSystem sys) { Sys = sys; }

        /// <summary>The planned point, how much loose scatter to clear, and which way it looks.</summary>
        protected abstract void Where(out Vector3 at, out float yaw, out float room);
        protected abstract void OnShell();
        protected abstract void OnWake();
        /// <summary>Every frame while the player is near; distance is flat, to the middle.</summary>
        public abstract void Tick(float dt, float distance);
        /// <summary>Shows a found place on the map, near or far.</summary>
        public abstract void Mark();

        /// <summary>Puts the still part into the world, once.</summary>
        public void Build()
        {
            Vector3 at;
            float yaw, room;
            Where(out at, out yaw, out room);
            Yaw = yaw;
            // Loose rocks and bushes of the wilds make room; the places of the wilds were never planned over.
            if (Game.Wilds != null) Game.Wilds.ClearLandmark(this, at + new Vector3(-room, -4f, -room), at + new Vector3(room, 30f, room), room);
            At = OutlandSystem.Surface(at);
            Shell = new GameObject(GetType().Name).transform;
            Shell.SetParent(Sys.transform, false);
            Shell.SetPositionAndRotation(At, Quaternion.Euler(0f, yaw, 0f));
            OnShell();
        }

        /// <summary>The player came near: light, sound, prompts and people appear.</summary>
        public void Wake()
        {
            if (Live != null) return;
            Live = new GameObject("Live").transform;
            Live.SetParent(Shell, false);
            OnWake();
        }

        /// <summary>The player went away: the live part goes.</summary>
        public void Sleep()
        {
            if (Live != null) UnityEngine.Object.Destroy(Live.gameObject);
            Live = null;
            OnSleep();
        }

        protected virtual void OnSleep() { }

        protected Vector3 World(float x, float y, float z) { return Shell.TransformPoint(new Vector3(x, y, z)); }
    }

    /// <summary>
    /// The outer lands: one thing to do at each named place of the wilds, six rest camps and five small places in the
    /// Frostline. It plans them on a worker thread once the wilds stand, builds the still parts one by one, and wakes only
    /// what is near the player. Progress lives in the wilds' block of the save. Partials: Rewards, and the page.
    /// </summary>
    public sealed partial class OutlandSystem : MonoBehaviour, IWorldSystem
    {
        public const float Near = 195f, Far = 225f;

        /// <summary>The running system (null outside the game).</summary>
        public static OutlandSystem Instance { get; private set; }

        /// <summary>The plan, or null while it is still being made.</summary>
        public OutlandPlan Plan { get; private set; }
        /// <summary>The choice panel of camps and travellers.</summary>
        public OutlandPanel Panel { get; private set; }
        /// <summary>The task that runs now, or null.</summary>
        public OutlandActivity Current;
        /// <summary>Places the player has been told about since the start or the last load.</summary>
        public readonly HashSet<string> Told = new HashSet<string>();
        /// <summary>Counts tries, so the next one can be a little different.</summary>
        public int Tries;

        private readonly List<OutlandActivity> _live = new List<OutlandActivity>();
        private readonly List<OutlandPlace> _places = new List<OutlandPlace>();
        /// <summary>Tasks that failed to build or run: not tried again before the next start.</summary>
        private readonly HashSet<OutlandSpot> _bad = new HashSet<OutlandSpot>();
        private Task<OutlandPlan> _job;
        private int _built, _scan;
        private float _wait, _scanIn, _markIn;

        /// <summary>Forgets the running system and the shared looks and sounds.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            OutlandLook.ResetStatics();
            OutlandSounds.ResetStatics();
            OutlandPage.ResetStatics();
        }

        /// <summary>Called once at boot.</summary>
        public void Init()
        {
            Instance = this;
            Panel = gameObject.AddComponent<OutlandPanel>();
            WorldSystems.Register(this);
            OutlandPage.Register();
        }

        /// <summary>Brings the player to a point of the outer lands (F2 page, tests in Play mode).</summary>
        public static void Go(Vector3 at)
        {
            if (Game.Root != null) Game.Root.TeleportPlayer(Ground(at) + Vector3.up * 0.1f);
        }

        /// <summary>Free ground a few steps beside the start of a task.</summary>
        public static Vector3 Front(OutlandSpot s) { return s.At + new Vector3(3.5f, 0f, 3.5f); }

        /// <summary>Free ground before the fire of a camp (the tent stands on the other side).</summary>
        public static Vector3 Front(OutlandCampSpot c) { return c.At + Quaternion.Euler(0f, c.Yaw, 0f) * Vector3.forward * 4.2f; }

        /// <summary>Free ground before a small Frostline place.</summary>
        public static Vector3 Front(FrostSpot f) { return f.At + Quaternion.Euler(0f, f.Yaw, 0f) * Vector3.forward * (f.Radius + 2f); }

        /// <summary>Brings the player to the first task of a kind (tests in Play mode).</summary>
        public static void Go(OutlandKind kind)
        {
            if (Instance == null || Instance.Plan == null) return;
            foreach (OutlandSpot s in Instance.Plan.Spots) if (s.Task.Kind == kind) { Go(Front(s)); return; }
        }

        /// <summary>Starts the task the player stands near, as the use key does (tests in Play mode).</summary>
        public void StartNear()
        {
            foreach (OutlandActivity a in _live)
                if (MathUtil.FlatDistance(Game.PlayerPosition, a.Spot.At) < 40f) { a.Begin(); return; }
        }

        /// <summary>Ends the running task as won (tests in Play mode).</summary>
        public void ForceWin() { if (Current != null) Current.ForceWin(); }

        // ------------------------------------------------------------------ the frame

        private void Update()
        {
            if (Game.State == GameState.Loading) { Clear(); return; }
            // Planned and built behind the title screen when there is time, so nobody waits for it later.
            if (Plan == null) { Prepare(); return; }
            if (_built < _places.Count) { BuildNext(); return; }
            if (Game.State == GameState.Title) { Clear(); return; }
            if (!Game.IsPlaying || Game.Player == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = Game.PlayerPosition;
            bool outside = Mathf.Abs(p.y) < 450f && !WorldBounds.IsUnderground(p);
            if (OutlandPage.Leave != null)
            {
                OutlandCampSpot to = OutlandPage.Leave;
                OutlandPage.Leave = null;
                Travel(to);
            }
            _markIn -= dt;
            if (_markIn <= 0f)
            {
                _markIn = 1f;
                for (int i = 0; i < _places.Count; i++) _places[i].Mark();
            }
            _scanIn -= dt;
            if (_scanIn <= 0f)
            {
                _scanIn = 0.12f;
                Scan(p, outside);
            }
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                try { _live[i].Tick(dt, p); }
                catch (Exception e)
                {
                    Log.Exception("Outland " + _live[i].Spot.Task.Title, e);
                    _bad.Add(_live[i].Spot);
                    Drop(i);
                }
            }
            for (int i = 0; i < _places.Count; i++)
            {
                if (!_places[i].Awake || _places[i].Broken) continue;
                try { _places[i].Tick(dt, MathUtil.FlatDistance(p, _places[i].At)); }
                catch (Exception e)
                {
                    Log.Exception("Outer lands: " + _places[i].GetType().Name, e);
                    _places[i].Broken = true;
                }
            }
        }

        /// <summary>Waits for the wilds, collects what must stay free, and plans on a worker thread.</summary>
        private void Prepare()
        {
            if (_job != null)
            {
                if (!_job.IsCompleted) return;
                Task<OutlandPlan> done = _job;
                _job = null;
                if (done.IsFaulted || done.Result == null)
                {
                    Log.Warn("The outer lands were not planned: " + (done.Exception != null ? done.Exception.GetBaseException().Message : "no plan"));
                    Plan = new OutlandPlan();
                    return;
                }
                Plan = done.Result;
                OutlandSounds.Init(transform);
                foreach (OutlandCampSpot c in Plan.Camps) _places.Add(new OutlandCamp(this, c));
                foreach (FrostSpot f in Plan.Frost) _places.Add(new OutlandFrost(this, f));
                Log.Info("Outer lands: " + Plan.Spots.Count + " things to do, " + Plan.Camps.Count + " camps, " + Plan.Frost.Count + " places in the Frostline.");
                return;
            }
            _wait += Time.unscaledDeltaTime;
            // A few seconds after the wilds, so forts, chests and arenas have registered their ground.
            if (Game.Layout == null || Game.Wilds == null || !Game.Wilds.LandmarksReady || Game.Wilds.Plan == null || _wait < 4f) return;
            CityLayout layout = Game.Layout;
            WildsPlan wilds = Game.Wilds.Plan;
            List<WildsLayout.Reserved> keep = Keep(layout);
            _job = Task.Run(() =>
            {
                OutlandSounds.Compose();
                return OutlandPlanner.Plan(layout, wilds, keep);
            });
        }

        /// <summary>Ground that belongs to somebody else: forts, territories, chests, boss arenas and every prompt out there.</summary>
        private static List<WildsLayout.Reserved> Keep(CityLayout layout)
        {
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved>();
            try
            {
                foreach (LootChestSite s in LootWorldLayout.Chests(layout, Game.Seed)) keep.Add(new WildsLayout.Reserved(s.Pos, 7f));
                if (Game.Territories != null) foreach (Vector3 p in Game.Territories.PlacedOrigins()) keep.Add(new WildsLayout.Reserved(p, 85f));
                if (Game.Creatures != null) foreach (BossArena a in Game.Creatures.Arenas) keep.Add(new WildsLayout.Reserved(a.Center, a.Radius + 12f));
                foreach (Interactable it in Interactable.All)
                    if (it != null && WildsLayout.InWilds(it.transform.position.x, it.transform.position.z)) keep.Add(new WildsLayout.Reserved(it.transform.position, 12f));
                foreach (Vector3 fort in Forts) keep.Add(new WildsLayout.Reserved(fort, 125f));
                WorldObjects.Reserve(keep);
            }
            catch (Exception e) { Log.Exception("Outer lands: kept ground", e); }
            return keep;
        }

        /// <summary>The strongholds and the keeps of the crystal war (their ground is laid out later than the wilds).</summary>
        private static readonly Vector3[] Forts =
        {
            new Vector3(1120f, 0f, -740f), new Vector3(-1148f, 0f, -774f), new Vector3(1190f, 0f, 450f), new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f)
        };

        private void BuildNext()
        {
            OutlandPlace place = _places[_built++];
            try { place.Build(); }
            catch (Exception e)
            {
                Log.Exception("Outer lands: a place was not built", e);
                _places.Remove(place);
                _built--;
            }
        }

        /// <summary>Wakes and removes what came near or went away: one thing per call, so nothing is built in a burst.</summary>
        private void Scan(Vector3 p, bool outside)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
                if (!outside || MathUtil.FlatDistance(p, _live[i].Spot.At) > Far) { Drop(i); return; }
            for (int i = 0; i < _places.Count; i++)
            {
                if (_places[i].Broken) continue;
                float d = MathUtil.FlatDistance(p, _places[i].At);
                if (_places[i].Awake ? !outside || d > Far : outside && d < Near)
                {
                    try { if (_places[i].Awake) _places[i].Sleep(); else _places[i].Wake(); }
                    catch (Exception e)
                    {
                        Log.Exception("Outer lands: " + _places[i].GetType().Name, e);
                        _places[i].Broken = true;
                    }
                    return;
                }
            }
            if (!outside) return;
            for (int n = 0; n < Plan.Spots.Count; n++)
            {
                _scan = (_scan + 1) % Plan.Spots.Count;
                OutlandSpot s = Plan.Spots[_scan];
                if (MathUtil.FlatDistance(p, s.At) >= Near || _bad.Contains(s) || Living(s) != null) continue;
                OutlandActivity a = OutlandActivity.Make(this, s);
                _live.Add(a);
                try { a.Build(); }
                catch (Exception e)
                {
                    Log.Exception("Outland build " + s.Task.Title, e);
                    _bad.Add(s);
                    Drop(_live.Count - 1);
                }
                return;
            }
        }

        private OutlandActivity Living(OutlandSpot s)
        {
            for (int i = 0; i < _live.Count; i++) if (_live[i].Spot == s) return _live[i];
            return null;
        }

        private void Drop(int i)
        {
            OutlandActivity a = _live[i];
            _live.RemoveAt(i);
            if (Current == a) Current = null;
            a.Remove();
        }

        /// <summary>Removes everything live (the still parts stay).</summary>
        private void Clear()
        {
            if (Panel != null) Panel.CloseSilently();
            for (int i = _live.Count - 1; i >= 0; i--) Drop(i);
            foreach (OutlandPlace p in _places) if (p.Awake) p.Sleep();
            Current = null;
            _resting = false;
        }

        // ------------------------------------------------------------------ when it may run

        /// <summary>True while no mission, quest, cutscene or capture wants the player.</summary>
        public bool Quiet()
        {
            if (Game.State != GameState.Playing) return false;
            if (Game.Missions != null && Game.Missions.Active != null) return false;
            if (Game.Quests != null && Game.Quests.Running != null) return false;
            return !QaTools.Busy && (Game.Inner == null || !Game.Inner.IsInner);
        }

        /// <summary>True when a new task may start now.</summary>
        public bool MayStart()
        {
            return Current == null && !_resting && Quiet() && (Game.Wanted == null || Game.Wanted.Stars == 0) && (Game.Root == null || !Game.Root.InTransition);
        }

        /// <summary>Why the player cannot rest or travel now (empty when he can).</summary>
        public string CampBlock()
        {
            return OutlandRules.CampBlock((Game.Missions != null && Game.Missions.Active != null) || (Game.Quests != null && Game.Quests.Running != null), CombatDirector.InCombat,
                                          Game.Wanted != null ? Game.Wanted.Stars : 0, Game.Inner != null && Game.Inner.IsInner, Current != null);
        }

        // ------------------------------------------------------------------ helpers of the activities

        /// <summary>A point put on the planned ground (for still things: a rock that is just being cleared cannot lift them).</summary>
        public static Vector3 Surface(Vector3 p)
        {
            p.y = Game.Wilds != null && Game.Wilds.Plan != null ? WildsLayout.SurfaceAt(Game.Wilds.Plan, p.x, p.z) : 0f;
            return p;
        }

        /// <summary>A point put on the ground.</summary>
        public static Vector3 Ground(Vector3 p)
        {
            float y = Game.Wilds != null && Game.Wilds.Plan != null ? WildsLayout.SurfaceAt(Game.Wilds.Plan, p.x, p.z) : 0f;
            RaycastHit hit;
            p.y = Physics.Raycast(new Vector3(p.x, y + 3f, p.z), Vector3.down, out hit, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y : y;
            return p;
        }

        /// <summary>One creature on free ground at a distance from a point. With a name it is a champion.</summary>
        public static CharacterBase Creature(string species, string tag, Vector3 around, float degrees, float far, int seed, string champion)
        {
            if (Game.Creatures == null) return null;
            CreatureSpecies s = CreatureSpeciesDb.Get(species);
            if (s == null) return null;
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = around + Quaternion.Euler(0f, degrees + i * 37f, 0f) * Vector3.forward * (far + i % 3 * 2.5f);
                float y;
                if (!CreatureDirector.GroundAt(p, 12f, out y) || Mathf.Abs(y - around.y) > 3f) continue;
                p.y = y;
                if (Physics.CheckSphere(p + Vector3.up * 1.3f, 0.9f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                CreatureSpawnOptions o = new CreatureSpawnOptions { Tag = tag, Hostile = true, Persistent = true, Seed = seed + i };
                if (champion != null)
                {
                    o.DisplayName = champion;
                    // Small species become tough enough for a champion; a drake already is.
                    o.Elite = s.Health < 1500f;
                    o.HealthScale = OutlandRules.ChampionScale(s.Health);
                    o.DamageScale = 1.15f;
                }
                return Game.Creatures.Spawn(species, p, MathUtil.YawOf(around - p), o);
            }
            return null;
        }

        /// <summary>A calm person with a job at a place (sits, cooks, warms the hands). He cannot be hurt. Null when too many people are around.</summary>
        public static LookActor Person(LookJob job, Vector3 at, float yaw, string name, int seed, bool elder, string[] lines, LookTool tool)
        {
            System.Random r = new System.Random(seed * 7919 + 17);
            LookActor a = LookPeople.Spawn(job, at, yaw, elder ? Appearance.Elder(r) : BodyFactory.CivilianLook(r), name, lines, tool);
            if (a == null || a.Npc == null) return a;
            a.Npc.NeverHarmed = true;
            if (a.Npc.Health != null) a.Npc.Health.Invulnerable = true;
            return a;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
