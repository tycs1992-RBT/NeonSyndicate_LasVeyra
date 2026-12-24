using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Runs the fight over the streets (TurfBook) on the in-game clock, tells the player what happens to land near him or
    /// of his own, starts turf fights, hangs the owner's banners and keeps the money of his streets. It stands still while a
    /// story mission, a siege, an attack on a keep or a Shatter Night runs. On in Free Roam and after the first mission.
    /// </summary>
    public sealed partial class TurfSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Every Console line of this system starts with it.</summary>
        public const string LogPrefix = "[TURF] ";
        /// <summary>The quiet zone a Shatter Night at home holds while it runs.</summary>
        private const string NightLease = "hearth night";
        private const string OverlayKey = "turf";

        /// <summary>The running system, or null.</summary>
        public static TurfSystem Instance { get; private set; }

        /// <summary>Who holds what.</summary>
        public TurfBook Book { get; private set; }

        /// <summary>The land the player stands in, or -1.</summary>
        public int Here { get; private set; } = -1;

        private readonly List<TurfEvent> _events = new List<TurfEvent>();
        private readonly Dictionary<int, Blip> _marks = new Dictionary<int, Blip>();
        private MenuPage _debugPage;
        private float _last = -1f, _look;

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            TurfPlaces.ResetStatics();
            TurfPage.ResetStatics();
        }

        /// <summary>Called once at boot, after the factions.</summary>
        public void Init()
        {
            Instance = this;
            Book = new TurfBook(Game.Seed, Rivals());
            WorldSystems.Register(this);
            HudOverlays.Register(OverlayKey, DrawHud);
            MapOverlays.Register(OverlayKey, 5, DrawMap);
            _debugPage = new MenuPage { Title = "Streets", Order = 63, Draw = DrawDebugPage };
            DebugPages.Register(_debugPage);
            MoveBook.Add("turf.take", "Streets", "Take land", "Beat its crew", "Beat its crew",
                "Every beaten gang member costs his gang strength on that street. At zero the land is yours. Winning a turf fight there is faster.");
            MoveBook.Add("turf.money", "Streets", "Street money", "P, Contacts, The Collector", "Hold View, Contacts, The Collector",
                "Your land pays every day. The Collector keeps the money until you call him.");
            Log.Info(LogPrefix + "Streets ready: " + Book.Count + " lands.");
        }

        private void OnDestroy()
        {
            EndFight();
            if (_signs != null) _signs.Dispose();
            WorldSystems.All.Remove(this);
            HudOverlays.Unregister(OverlayKey);
            MapOverlays.Unregister(OverlayKey);
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            if (Instance == this) Instance = null;
        }

        /// <summary>For each syndicate the one it hates, from the faction table.</summary>
        private static int[] Rivals()
        {
            int[] r = new int[TurfRules.Gangs];
            for (int g = 0; g < r.Length; g++)
            {
                FactionDef f = FactionDb.ForGang(g), rival = f != null ? FactionDb.Get(f.Rival) : null;
                r[g] = rival != null ? rival.GangId : TurfRules.Nobody;
            }
            return r;
        }

        /// <summary>The colour of an owner: the gang's map colour, or Malik's cyan.</summary>
        public static Color ColorOf(int owner)
        {
            if (owner == TurfRules.Player) return KeepLook.Malik;
            GangDef g = Gangs.Get(owner);
            return g != null ? g.MapColor : new Color(0.7f, 0.7f, 0.72f);
        }

        // ================================================================== state of the game

        /// <summary>The streets are open in Free Roam at once and in the story once their card was shown (NewPlayerGate).</summary>
        public static bool Open { get { return Instance != null && CrystalWarSystem.WarOpen && NewPlayerGate.Allows("streets"); } }

        /// <summary>True while something bigger runs: the clock of the streets stands still and no turf fight starts.</summary>
        public static bool Waits
        {
            get
            {
                if (CrystalWarSystem.StoryMission || LocalQuiet.Holds(NightLease)) return true;
                CrystalWarSystem war = CrystalWarSystem.Instance;
                return war != null && war.Book != null && (war.Book.ActiveSiege != null || war.Book.ActiveAttack != null);
            }
        }

        /// <summary>True for places that are no street: under the city, in a room, in the Veil.</summary>
        public static bool NoStreet(Vector3 p)
        {
            return p.y > 700f || WorldBounds.IsUnderground(p) || (Game.Inner != null && Game.Inner.IsInner);
        }

        // ================================================================== the frame

        private void Update()
        {
            if (!Game.IsPlaying || Game.Player == null || Book == null) return;
            float dt = Time.deltaTime;
            bool waits = !Open || Waits;
            TickClock(waits);
            _look -= dt;
            if (_look <= 0f)
            {
                _look = 0.3f;
                LookAround();
            }
            TickFight(dt, waits);
            TickSigns(dt);
        }

        private void TickClock(bool waits)
        {
            float now = CrystalWarSystem.NowHours, passed = now - _last;
            bool first = _last < 0f;
            if (!first && passed >= 0f && passed < 0.01f) return;
            _last = now;
            if (first || waits || passed <= 0f) return;
            Book.Hour = now;
            Book.Advance(passed, _events);
            Announce();
        }

        private void LookAround()
        {
            Vector3 p = Game.PlayerPosition;
            int land = Open && !NoStreet(p) ? TurfMap.LandAt(p) : -1;
            int owner = Book.Owner(land);
            if (land != Here || (land >= 0 && owner != _hereOwner)) Entered(land, owner);
            Here = land;
            _hereOwner = owner;
        }

        // ================================================================== news for the player

        private void Announce()
        {
            for (int i = 0; i < _events.Count; i++)
            {
                try { Tell(_events[i]); }
                catch (Exception e) { Log.Exception("Turf news", e); }
            }
            _events.Clear();
        }

        private void Tell(TurfEvent e)
        {
            TurfLand land = TurfMap.Get(e.Land);
            if (land == null) return;
            string by = TurfBook.Name(e.By);
            Color c = ColorOf(e.By);
            bool mine = e.From == TurfRules.Player, near = e.Land == Here;
            Log.Info(LogPrefix + land.Name + ": " + e.Kind + " by " + by + ", held by " + TurfBook.Name(e.From) + (e.ByPlayer ? " (player)" : "") + ".");
            switch (e.Kind)
            {
                case TurfEventKind.Warned:
                    Banner("YOUR LAND IS IN DANGER", by + " will come for " + land.Name + " in two hours. Be there and beat them.", c, 6f, SfxId.Notify);
                    Mark(e.Land, by);
                    break;
                case TurfEventKind.PushStarted:
                    if (mine)
                    {
                        Banner(land.Name.ToUpperInvariant() + " IS UNDER ATTACK", by + " are there. Beat them, or the land is lost.", c, 6f, SfxId.Notify);
                        Mark(e.Land, by);
                    }
                    else if (near) Note(by + " want " + land.Name + ".", 5f);
                    break;
                case TurfEventKind.PushBroken:
                    Unmark(e.Land);
                    if (e.ByPlayer) Banner("PUSH STOPPED", land.Name + " holds against " + by + ". " + Pay(250, 80, "Held a street") + ".", ColorOf(e.From), 5f, SfxId.CashPickup);
                    else if (mine) Note(land.Name + " held against " + by + ".", 6f);
                    break;
                default:
                    Unmark(e.Land);
                    Taken(e, land, by, c, near);
                    break;
            }
        }

        private void Taken(TurfEvent e, TurfLand land, string by, Color c, bool near)
        {
            if (e.By == TurfRules.Player)
            {
                Banner(land.Name.ToUpperInvariant() + " IS YOURS", Pay(500, 150, "Took a street") + ". It pays up to " + MathUtil.Money(land.Income) + " a day.", c, 6f, SfxId.MissionPassed);
                MoveBook.Used("turf.take");
                MoveBook.Teach("turf.money");
            }
            else if (e.From == TurfRules.Player) Banner("YOU LOST " + land.Name.ToUpperInvariant(), by + " hold it now. Your money is safe. Win the land back when you like.", c, 6f, SfxId.MissionFailed);
            else if (e.ByPlayer) Banner(by.ToUpperInvariant() + " TAKE " + land.Name.ToUpperInvariant(), "With your help. " + Pay(300, 100, "Helped in a turf fight") + ".", c, 5f, SfxId.CashPickup);
            else if (near) Note(by + " took " + land.Name + ".", 5f);
        }

        /// <summary>Pays money that grows with the city tier and returns it as text.</summary>
        private static string Pay(int money, int perTier, string reason)
        {
            int all = money + perTier * GearScore.Tier;
            if (Game.Economy != null) Game.Economy.Earn(all, reason);
            return MathUtil.Money(all);
        }

        private static void Banner(string title, string line, Color c, float seconds, SfxId sound)
        {
            if (Game.Hud != null) Game.Hud.Banner(title, line, c, seconds);
            if (Game.Audio != null) Game.Audio.Play2D(sound, 0.5f, 1f);
        }

        private static void Note(string line, float seconds)
        {
            if (Game.Hud != null) Game.Hud.Notify(line, seconds);
        }

        /// <summary>A flashing mark in the player's land that somebody comes for. Once they are there it also shows at the minimap's edge.</summary>
        private void Mark(int land, string by)
        {
            Blip old;
            if (_marks.TryGetValue(land, out old))
            {
                old.EdgeClamp = Book.State(land).Phase == TurfPhase.Pushed;
                return;
            }
            Vector3 at = TurfRoads.Heart(Game.Layout, land);
            Blip b = Blip.Add(BlipKind.Activity, null, at + Vector3.up * 0.1f, ColorOf(TurfRules.Player), "D", "Defend " + TurfMap.All[land].Name + " against " + by, false);
            if (b == null) return;
            b.Flash = true;
            b.EdgeClamp = Book.State(land).Phase == TurfPhase.Pushed;
            _marks[land] = b;
        }

        private void Unmark(int land)
        {
            Blip b;
            if (!_marks.TryGetValue(land, out b)) return;
            Blip.Remove(b);
            _marks.Remove(land);
        }

        // ================================================================== hooks from the rest of the game

        /// <summary>
        /// Who stands at a gang's hangout: the owner of that land, during a push also the attackers; nobody on the player's
        /// land. Before the streets are open it is the gang that always stood there.
        /// </summary>
        public static int CrewAt(Vector3 spot, int gang)
        {
            TurfSystem t = Instance;
            if (t == null || t.Book == null || !Open) return gang;
            TurfState s = t.Book.State(TurfMap.LandAt(spot));
            if (s == null) return gang;
            if (s.Phase == TurfPhase.Pushed && (s.Owner == TurfRules.Player || (Mathf.RoundToInt(spot.x + spot.z) & 1) == 0)) return s.Pusher;
            return s.Owner == TurfRules.Player ? TurfRules.Nobody : s.Owner;
        }

        /// <summary>The player beat a person: on that gang's land, or in its push, it counts.</summary>
        public static void OnEnemyKilled(NpcController n)
        {
            TurfSystem t = Instance;
            if (t == null || t.Book == null || n == null || n.GangId < 0 || n.IsCreature || n.MissionTag == TurfFight.Tag || !Open || Waits) return;
            Vector3 p = n.transform.position;
            int land = TurfMap.LandAt(p);
            if (land < 0 || NoStreet(p)) return;
            t.Book.Hour = CrystalWarSystem.NowHours;
            if (!t.Book.Kill(land, n.GangId, TurfRules.KillWeight(n.Elite, n.IsChampion), t._events)) return;
            t.ShowStrength(land);
            t.Announce();
            MoveBook.Teach("turf.take");
        }

        /// <summary>The Collector on the phone hands over the money of the player's streets; what he says about it, or nothing.</summary>
        public static string PhoneLine()
        {
            TurfSystem t = Instance;
            if (t == null || t.Book == null || !Open) return "";
            int money = t.Book.Collect();
            if (money > 0 && Game.Economy != null) Game.Economy.Earn(money, "Street money");
            if (money > 0) MoveBook.Used("turf.money");
            int lands = t.Book.LandsOf(TurfRules.Player);
            if (money > 0) return "Your streets paid " + MathUtil.Money(money) + ". Here it is. ";
            return lands > 0 ? "Nothing from your streets yet. " : "";
        }

        // ================================================================== IWorldSystem

        /// <summary>New game: everybody at home, no money waiting.</summary>
        public void ResetAll()
        {
            Clear();
            if (Book != null) Book.Reset();
        }

        /// <summary>Writes the streets into the faction block (the factions have already written theirs).</summary>
        public void Capture(SaveData d)
        {
            if (d == null || Book == null) return;
            if (d.Factions == null) d.Factions = new FactionSave();
            d.Factions.Turf = new TurfSave();
            Book.Capture(d.Factions.Turf);
        }

        /// <summary>Reads them back; a save from before has fresh streets.</summary>
        public void Restore(SaveData d)
        {
            Clear();
            if (Book != null) Book.Restore(d != null && d.Factions != null ? d.Factions.Turf : null);
            for (int i = 0; Book != null && i < Book.Count; i++)
            {
                TurfState s = Book.State(i);
                if (s.Owner == TurfRules.Player && s.Phase != TurfPhase.Quiet) Mark(i, TurfBook.Name(s.Pusher));
            }
        }

        private void Clear()
        {
            EndFight();
            foreach (KeyValuePair<int, Blip> m in _marks) Blip.Remove(m.Value);
            _marks.Clear();
            _events.Clear();
            _last = -1f;
            Here = _hereOwner = -1;
            _cardFor = 0f;
            _fightWait = FirstFight;
            if (_signs != null) _signs.Clear();
        }
    }
}
