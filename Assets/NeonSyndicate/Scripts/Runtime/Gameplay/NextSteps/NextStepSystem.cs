using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What to do next, all through the game: the pause page NEXT, a quiet line when something has ended, the cards that
    /// introduce one area after another to a new player, and the card after the story. It only reads the other systems; what
    /// it remembers is in the guidance block of the save (GuidanceSave, the fields that begin with Next).
    /// </summary>
    public sealed partial class NextStepSystem : MonoBehaviour
    {
        /// <summary>The title of the page in the pause menu.</summary>
        public const string PageTitle = "NEXT";
        /// <summary>The keys of the two HUD layers.</summary>
        public const string LineKey = "next line", CardKey = "next card";
        /// <summary>Seconds after the end of something before the line comes (the big message and the phone call go first), and when it is too late for it.</summary>
        private const float LineAfter = 14f, LineGivesUp = 90f;
        /// <summary>Seconds between two lines, and how long one stays.</summary>
        private const float LineEvery = 240f, LineSeconds = 6f;
        private const float CitySeconds = 22f, Step = 0.5f;

        /// <summary>The live one, or null.</summary>
        public static NextStepSystem Instance { get; private set; }

        private readonly NextMemory _memory = new NextMemory();
        private GuidanceSave _save;
        private NextFacts _facts;
        private List<NextStep> _open = new List<NextStep>(), _steps = new List<NextStep>();
        private float _factsAt = -99f, _stepsAt = -99f, _slow, _second, _roamed, _calmFor, _blindFor, _endAge = -1f, _lineAgo = LineEvery;
        private bool _wasBusy;
        private string _lastLine = "";

        /// <summary>Forgets the live system.</summary>
        public static void ResetStatics() { Instance = null; }

        /// <summary>Registers the page and the HUD layers.</summary>
        public void Init()
        {
            Instance = this;
            MenuPages.Register(new MenuPage { Title = PageTitle, Order = 1, Draw = DrawPage });
            HudOverlays.Register(LineKey, DrawLine);
            HudOverlays.Register(CardKey, DrawCards);
            NewPlayerGate.Hold(20f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>The areas that had their card in this playthrough (null when there is no save block: everything is allowed then).</summary>
        public IList<string> Told { get { return Game.Campaign != null && Game.Campaign.Save != null ? Game.Campaign.Save.NextAreas : null; } }

        /// <summary>A card of this system shows or waits for its place: other cards wait.</summary>
        public static bool CardShows { get { return Instance != null && (Instance._card != null || Instance._cityAge >= 0f); } }

        /// <summary>This system tells what comes after the ending, so the ending needs no list of its own.</summary>
        public static bool TellsEnding
        {
            get { return Instance != null && Instance._save != null && Game.Root != null && !Game.Root.FreeRoam && (!Instance._save.NextCityCard || Instance._cityShown); }
        }

        private static bool FreeRoam { get { return Game.Root != null && Game.Root.FreeRoam; } }
        /// <summary>Free Roam, or the story is told: nothing is held back.</summary>
        internal static bool AllOpen { get { return FreeRoam || (Game.Missions != null && Game.Missions.Story.Count > 0 && StoryDone >= Game.Missions.Story.Count); } }
        private static int StoryDone { get { return Game.Missions != null ? Game.Missions.StoryProgress : 0; } }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (Game.State == GameState.Title || Game.State == GameState.Loading || Game.Campaign == null || Game.Player == null) { _save = null; return; }
            if (_save != Game.Campaign.Save) Bind(Game.Campaign.Save);
            if (_save == null || Game.State != GameState.Playing) return;
            if (_pretend != null) PretendTo(null);
            _note = "";
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            _second += dt;
            if (_second >= 1f)
            {
                // Whole seconds: a small number added to a very large one would be lost.
                _save.NextPlayed += 1f;
                _second -= 1f;
            }
            _slow -= dt;
            if (_slow > 0f) return;
            _slow = Step;
            _lineAgo += Step;
            WatchEnds();
            bool calm = Calm();
            _calmFor = calm ? _calmFor + Step : 0f;
            StepAreas(calm);
            StepCity();
            StepLine(calm);
        }

        /// <summary>Another playthrough was started or loaded: takes its memory over.</summary>
        private void Bind(GuidanceSave save)
        {
            _save = save;
            if (save == null) return;
            _memory.Shown.Clear();
            _memory.ShownAt.Clear();
            _memory.Rested.Clear();
            _memory.Shown.AddRange(save.NextShown);
            _memory.ShownAt.AddRange(save.NextShownAt);
            _memory.Rested.AddRange(save.NextRested);
            _roamed = _calmFor = _second = 0f;
            _endAge = -1f;
            _lineAgo = LineEvery;
            _wasBusy = _cityShown = false;
            _lastLine = "";
            CloseCards();
            Stale();
            if (save.NextVersion < 1)
            {
                // A new game, or a save from before this page: past the first mission nothing is held back.
                NextFacts f = Facts(0f);
                foreach (string key in NewPlayerGateRules.ForOldSave(StoryDone, k => Used(f, k))) if (!save.NextAreas.Contains(key)) save.NextAreas.Add(key);
                save.NextVersion = 1;
                Log.Info("Next steps: " + (FreeRoam ? "Free Roam, everything is open." : save.NextAreas.Count + " of " + NewPlayerGateRules.Cards.Length + " areas are known already."));
            }
            NewPlayerGate.Hold(20f);
        }

        /// <summary>What was read is out of date.</summary>
        private void Stale() { _factsAt = _stepsAt = -99f; }

        /// <summary>Notices when a mission, a quest, a siege or a night at home ends.</summary>
        private void WatchEnds()
        {
            bool busy = (Game.Missions != null && Game.Missions.Active != null) || HearthSystem.HoldsWarClock || SiegeOn();
            if (busy) _endAge = -1f;
            else if (_wasBusy) _endAge = 0f;
            else if (_endAge >= 0f) _endAge += Step;
            _wasBusy = busy;
        }

        private static bool SiegeOn()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Book == null) return false;
            if (war.Book.ActiveAttack != null) return true;
            KeepStatus s = war.Book.ActiveSiege != null ? war.Book.Status(war.Book.ActiveSiege) : null;
            // A garrison that has only woken up is no siege yet.
            return s != null && (s.State > SiegeState.Alerted || s.PylonsDown > 0);
        }

        // ------------------------------------------------------------------ the first hours

        /// <summary>Opens the next area with its card, at a calm moment and some minutes after the last one.</summary>
        private void StepAreas(bool calm)
        {
            if (AllOpen || _save.NextAreas.Count >= NewPlayerGateRules.Cards.Length) return;
            int story = StoryDone;
            if (story == 1 && calm) _roamed += Step;
            // Who plays without the HUD sees no cards: the areas open without them.
            _blindFor = Game.Hud != null && Game.Hud.Hidden && !_wasBusy ? _blindFor + Step : 0f;
            bool blind = _blindFor > 60f;
            if (_card != null)
            {
                // Something came first (a fight, a mission): the card goes back and comes at the next quiet moment.
                _cardWaits += Step;
                if (_cardAge < 0f && _cardWaits > 20f) _card = null;
                return;
            }
            float since = _save.NextCardAt < 0f ? -1f : Mathf.Max(0f, _save.NextPlayed - _save.NextCardAt);
            bool due = (calm || blind) && _cityAge < 0f && NewPlayerGateRules.Due(story, _roamed, since);
            if (story < 1 || Time.unscaledTime - _factsAt < (due ? 3f : 20f)) return;
            NextFacts f = Facts(3f);
            // What the player already does needs no card.
            foreach (AreaCard c in NewPlayerGateRules.Cards) if (!_save.NextAreas.Contains(c.Key) && Used(f, c.Key)) _save.NextAreas.Add(c.Key);
            if (!due) return;
            string next = NewPlayerGateRules.Next(_save.NextAreas, k => HasSomething(f, k));
            if (next == null) return;
            if (blind) Tell(next);
            else OpenCard(NewPlayerGateRules.Card(next));
        }

        /// <summary>The card of this area is on the screen: from now on the area may speak.</summary>
        private void Tell(string key)
        {
            if (_save == null || _save.NextAreas.Contains(key)) return;
            _save.NextAreas.Add(key);
            _save.NextCardAt = _save.NextPlayed;
            Stale();
            NewPlayerGate.Hold(90f);
            Log.Info("Next steps: the area \"" + key + "\" is open now.");
        }

        /// <summary>The player has already used an area so much that a card about it would be silly.</summary>
        private static bool Used(NextFacts f, string key)
        {
            switch (key)
            {
                case "companions": return f.Done[(int)NextArea.Companions] > 0;
                case "quests": return f.Done[(int)NextArea.Quests] > 0;
                case "wilds": return f.Done[(int)NextArea.Wilds] > 1;
                case "home": return f.Done[(int)NextArea.Home] > 0;
                case "streets": return f.Done[(int)NextArea.Streets] > 0;
                case "keeps": return f.Done[(int)NextArea.Keeps] > 0;
                case "contracts": return f.Done[(int)NextArea.Contracts] > 0;
                case "relays": return f.Done[(int)NextArea.Relays] > 0;
                case "underheart": return f.Done[(int)NextArea.Underheart] > 0;
                default: return false;
            }
        }

        /// <summary>There is something to do in this area now, so its card does not send the player nowhere.</summary>
        private static bool HasSomething(NextFacts f, string key)
        {
            switch (key)
            {
                case "companions": return Game.Bonds != null;
                case "quests": return f.Quest.Open;
                case "wilds": return f.Wild.Open || f.Room.Open || f.Chest.Open;
                case "home": return f.Home.Open;
                case "streets": return TurfSystem.Instance != null && CrystalWarSystem.WarOpen;
                case "keeps": return f.Keep.Open;
                case "contracts": return f.Contract.Open;
                case "relays": return f.Relay.Open;
                case "underheart": return f.Under.Open;
                default: return true;
            }
        }

        // ------------------------------------------------------------------ after the ending, and the quiet line

        /// <summary>Once after the story: what is left to do. A save with a finished story from before gets it too.</summary>
        private void StepCity()
        {
            if (FreeRoam || !AllOpen || _save.NextCityCard || _calmFor < 2.5f || _card != null) return;
            _save.NextCityCard = true;
            _cityShown = true;
            _endAge = -1f;
            Choose(0f);
            _cityAge = 0f;
        }

        private void StepLine(bool calm)
        {
            if (_endAge < LineAfter) return;
            if (_endAge > LineGivesUp) { _endAge = -1f; return; }
            if (!calm || _lineAgo < LineEvery || CardShows || _line.Length > 0) return;
            _endAge = -1f;
            ShowLine();
        }

        /// <summary>Puts the quiet line up now.</summary>
        internal bool ShowLine()
        {
            Choose(0f);
            NextStep s = NextStepRules.ForLine(_steps, _lastLine);
            if (s == null) return false;
            _line = "Next: " + s.Title;
            _lineAge = _lineWaits = 0f;
            _lineAgo = 0f;
            _lastLine = s.Id;
            return true;
        }

        // ------------------------------------------------------------------ choosing

        /// <summary>The picture of the playthrough, at most this many seconds old.</summary>
        internal NextFacts Facts(float maxAge)
        {
            if (_facts != null && Time.unscaledTime - _factsAt <= maxAge) return _facts;
            _facts = Read();
            _factsAt = Time.unscaledTime;
            return _facts;
        }

        /// <summary>Brings the three steps up to date and keeps the memory for the save.</summary>
        internal List<NextStep> Choose(float maxAge)
        {
            if (_factsAt <= _stepsAt && Time.unscaledTime - _stepsAt <= maxAge) return _steps;
            NextFacts f = Facts(maxAge);
            _stepsAt = Time.unscaledTime;
            _open = NextStepRules.Options(f);
            _steps = NextStepRules.Refresh(f, _memory, _save != null ? _save.NextPlayed : 0f);
            if (_save != null)
            {
                _save.NextShown = new List<string>(_memory.Shown);
                _save.NextShownAt = new List<float>(_memory.ShownAt);
                _save.NextRested = new List<string>(_memory.Rested);
            }
            return _steps;
        }

        // ------------------------------------------------------------------ a quiet moment

        /// <summary>A quiet moment without a move card.</summary>
        private static bool Calm() { return !MoveBook.Busy && Quiet(); }

        /// <summary>Nothing runs: no mission, fight, chase, scene, menu, siege or event.</summary>
        internal static bool Quiet()
        {
            PlayerController p = Game.Player;
            if (Game.State != GameState.Playing || p == null || p.IsDead || p.IsRagdolled || Game.Hud == null || Game.Hud.Hidden) return false;
            if ((Game.Missions != null && Game.Missions.Active != null) || CombatDirector.InCombat || (Game.Wanted != null && Game.Wanted.Stars > 0)) return false;
            if ((Game.Cam != null && Game.Cam.InCinematic) || (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen)) return false;
            if (LookShots.Busy || QaTools.Busy || StoryWalk.Busy || StoryEnding.Busy || (Game.Root != null && Game.Root.InTransition)) return false;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war != null && war.Book != null && (war.Book.ActiveSiege != null || war.Book.ActiveAttack != null)) return false;
            HearthSystem home = HearthSystem.Instance;
            if (home != null && home.Book != null && (home.Book.Stage == NightStage.Calling || home.Book.Stage == NightStage.Running)) return false;
            if (TurfSystem.FightOn || (Game.Strongholds != null && Game.Strongholds.Book != null && Game.Strongholds.Book.ActiveRaid != null)) return false;
            if ((Game.Territories != null && Game.Territories.HasActiveEncounter) || (Game.Events != null && Game.Events.PlayerInEvent)) return false;
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) return false;
            return OutlandSystem.Instance == null || OutlandSystem.Instance.Current == null;
        }
    }
}
