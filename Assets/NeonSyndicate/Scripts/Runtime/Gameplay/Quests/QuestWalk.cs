using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A test driver for Play mode (off unless a tester calls BeginAll): starts every quest and every contract the normal way
    /// and brings each step to its end: it moves the player to the place, talks, presses, scans, shifts through the Veil,
    /// beats the creatures, closes the rifts and picks the answers. One line for every quest says PASSED or the step it hung
    /// in. The owner's autosave stays untouched for the rest of the session. The acts for each step are in QuestWalk.Acts.cs
    /// and QuestWalk.Special.cs, the plain rules in QuestWalkRules.
    /// </summary>
    public sealed partial class QuestWalk : MonoBehaviour
    {
        /// <summary>True while a walk runs.</summary>
        public static bool Busy { get; private set; }

        /// <summary>One line for every quest and contract, with remarks below it.</summary>
        public static string Report { get { return _report.ToString(); } }

        /// <summary>Only what needs a look: quests that did not pass or start, and the remarks.</summary>
        public static string Trouble { get { return _trouble.ToString(); } }

        /// <summary>The number of quests and contracts that did not pass or did not start.</summary>
        public static int Problems { get; private set; }

        /// <summary>The answer given to every question first (0 or 1). A question that comes back gets the next answer.</summary>
        public static int ChoiceAnswer;

        private static readonly StringBuilder _report = new StringBuilder();
        private static readonly StringBuilder _trouble = new StringBuilder();
        private static QuestWalk _live;

        /// <summary>One quest or one contract template on the list.</summary>
        private sealed class Item
        {
            public QuestDef Quest;
            public ContractDef Contract;
            public bool Again;
        }

        private readonly List<Item> _items = new List<Item>();
        private readonly List<string> _notes = new List<string>();
        private readonly Dictionary<string, int> _asked = new Dictionary<string, int>();
        private int _next, _ready = -1, _passed, _skipped, _remarks, _number;
        private bool _started, _won, _wasInvulnerable, _wasEye;
        private string _id = "", _title = "", _why = "", _stuck = "", _longest = "";
        private float _began, _itemAt, _stepAt, _actAt, _waitUntil, _startBy, _longestTime;
        private QuestStep _step;
        private ContractOffer _offer;
        private MissionContext _seen;

        /// <summary>
        /// Plays every quest, then every contract, whose id contains the filter ("" for all; a comma separated list takes
        /// exactly those ids). A game must be running, best a fresh Free Roam.
        /// </summary>
        public static void BeginAll(string filter = "")
        {
            if (Busy) return;
            _report.Length = 0;
            _trouble.Length = 0;
            Problems = 0;
            if (Game.Missions == null || Game.Quests == null || Game.Player == null)
            {
                Write("No game is running. Start Free Roam first: NeonSyndicate.Game.Root.NewGame(true)", true);
                return;
            }
            GameObject go = new GameObject("Quest walk");
            _live = go.AddComponent<QuestWalk>();
            foreach (QuestDef q in Game.Quests.Quests) if (QuestWalkRules.Wanted(q.Id, filter)) _live._items.Add(new Item { Quest = q });
            int quests = _live._items.Count;
            foreach (ContractDef t in Game.Quests.ContractTemplates) if (QuestWalkRules.Wanted(t.Id, filter)) _live._items.Add(new Item { Contract = t });
            _live._wasInvulnerable = Game.Player.Health.Invulnerable;
            _live._wasEye = Game.Abilities != null && Game.Abilities.ThirdEyeUnlocked;
            _live._began = Time.unscaledTime;
            Busy = true;
            Write("Quest walk: " + quests + " quests, " + (_live._items.Count - quests) + " contracts.", false);
        }

        /// <summary>Stops the walk and ends the running quest cleanly.</summary>
        public static void Stop()
        {
            if (_live == null) return;
            if (_live._started && Game.Missions != null && Game.Missions.Active != null)
            {
                Game.Missions.Fail("Quest walk stopped.");
                Game.Missions.CancelRetry();
            }
            _live.End("stopped by the tester");
        }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            Busy = false;
            Problems = 0;
            ChoiceAnswer = 0;
            _report.Length = 0;
            _trouble.Length = 0;
            _live = null;
        }

        private static void Write(string line, bool trouble)
        {
            _report.Append(line).Append('\n');
            if (trouble) _trouble.Append(line).Append('\n');
            Log.Info("[QuestWalk] " + line);
        }

        private static string Seconds(float s) { return s.ToString("0.0", CultureInfo.InvariantCulture) + " s"; }

        private static string Place(Vector3 p) { return "(" + Mathf.RoundToInt(p.x) + ", " + Mathf.RoundToInt(p.y) + ", " + Mathf.RoundToInt(p.z) + ")"; }

        /// <summary>A remark for the quest that runs now, written once below its line.</summary>
        private void Note(string text)
        {
            string line = (_step != null ? "step " + _number + " [" + _step.Type + "] " : "") + text;
            if (!_notes.Contains(line)) _notes.Add(line);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            // Rewards and story flags move during a walk: the owner's autosave must never see that.
            LookShots.HoldAutosave(true);
            MissionManager m = Game.Missions;
            if (m == null || Game.Quests == null || Game.Player == null || Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                End("the game was left");
                return;
            }
            Game.Player.Health.Invulnerable = true;
            if (Game.Abilities != null) Game.Abilities.ThirdEyeUnlocked = true;
            try { AnswerScreens(); }
            catch (Exception e) { Note("ERROR in the walk (screens): " + e.Message); Log.Exception("Quest walk", e); }
            if (now < _waitUntil) return;
            if (!_started) { StartNext(now); return; }
            MissionContext ctx = m.Active;
            if (ctx == null) { ItemOver(now); return; }
            if (ctx != _seen) Watch(ctx);
            ctx.SkipTalk();
            QuestRun run = Game.Quests.Running;
            if (run == null || run.StepNumber <= 0)
            {
                if (now - _stepAt > QuestWalkRules.Grace && _stuck.Length == 0) GiveUp(m, "the quest never reached its first step");
                return;
            }
            if (run.StepNumber != _number) NextStep(run, now);
            try
            {
                EveryFrame(ctx, run, _step);
                if (now >= _actAt)
                {
                    _actAt = now + 0.3f;
                    Act(ctx, run, _step, now - _stepAt);
                }
            }
            catch (Exception e) { Note("ERROR in the walk: " + e.Message); Log.Exception("Quest walk", e); }
            if (_stuck.Length == 0 && now - _stepAt > QuestWalkRules.Limit(_step))
                GiveUp(m, "step " + _number + " [" + _step.Type + "] \"" + ctx.ObjectiveText + "\" at " + Place(run.Last) + ", player " + Place(Game.PlayerPosition) + ", after " + Seconds(now - _stepAt));
        }

        private void NextStep(QuestRun run, float now)
        {
            CloseStep(now);
            _number = run.StepNumber;
            QuestPhase phase = run.Quest.Phases[Mathf.Clamp(run.Phase, 0, run.Quest.Phases.Count - 1)];
            _step = phase.Steps[Mathf.Clamp(run.Step, 0, phase.Steps.Count - 1)];
            _stepAt = now;
            _actAt = now + 0.15f;
            NewStep();
            GameTime.SetFast(QuestWalkRules.Speed(_step.Type));
        }

        private void CloseStep(float now)
        {
            if (_step == null || now - _stepAt <= _longestTime) return;
            _longestTime = now - _stepAt;
            _longest = "[" + _step.Type + "] " + Seconds(_longestTime);
        }

        private void GiveUp(MissionManager m, string where)
        {
            _stuck = where;
            m.Fail("Quest walk: a step did not end.");
            m.CancelRetry();
        }

        /// <summary>Listens to the running quest itself for passed and failed (the quest's own callbacks still run).</summary>
        private void Watch(MissionContext ctx)
        {
            _seen = ctx;
            MissionDef def = ctx.Def;
            Action pass = def.OnPass;
            Action<string> fail = def.OnFail;
            def.OnPass = () => { _won = true; if (pass != null) pass(); };
            def.OnFail = reason => { _why = reason ?? ""; if (fail != null) fail(reason); };
        }

        // ------------------------------------------------------------------ from quest to quest

        private void StartNext(float now)
        {
            if (_next >= _items.Count)
            {
                End("done: " + _passed + " passed, " + Problems + " not passed, " + _skipped + " skipped, " + _remarks + " remark(s), " + Mathf.RoundToInt((now - _began) / 60f) + " min");
                return;
            }
            Item item = _items[_next];
            bool contract = item.Contract != null;
            QuestDef q = contract ? (_offer != null ? _offer.Quest : null) : item.Quest;
            if (_ready != _next)
            {
                // First a clean slate and the player at the start, one moment for the world around him, then the start.
                _ready = _next;
                Fresh(now);
                string skip;
                if (contract)
                {
                    _id = item.Contract.Id;
                    _title = item.Contract.Title;
                    _offer = MakeOffer(item.Contract, out skip);
                    if (_offer != null) q = _offer.Quest;
                }
                else
                {
                    _id = q.Id;
                    _title = q.Title;
                    skip = WhySkipped(q);
                }
                if (skip != null)
                {
                    Write("SKIPPED " + _id + " \"" + _title + "\": " + skip, true);
                    _skipped++;
                    _next++;
                    return;
                }
                Clear();
                Vector3 start = Game.Quests.StartPosition(q);
                Put(start, WorldBounds.IsUnderground(start));
                _startBy = now + 15f;
                _waitUntil = now + 0.4f;
                return;
            }
            bool ok = contract ? Game.Quests.StartContract(_offer) : Game.Quests.StartQuest(q, true);
            if (ok)
            {
                _started = true;
                _itemAt = _stepAt = now;
                if (Game.Missions.Active != null) Watch(Game.Missions.Active);
                return;
            }
            if (now < _startBy)
            {
                Clear();
                _waitUntil = now + 0.5f;
                return;
            }
            _next++;
            if (!item.Again)
            {
                // Something else was going on (a raid, a world event): once more at the end of the list.
                item.Again = true;
                _items.Add(item);
                return;
            }
            Problems++;
            Write("NOT STARTED " + _id + " \"" + _title + "\": " + WhyNotStarted(q), true);
        }

        private void Fresh(float now)
        {
            _notes.Clear();
            _asked.Clear();
            _won = false;
            _why = _stuck = _longest = "";
            _longestTime = 0f;
            _number = 0;
            _step = null;
            _seen = null;
            _offer = null;
            _itemAt = now;
        }

        private void ItemOver(float now)
        {
            CloseStep(now);
            GameTime.SetFast(1f);
            Game.Missions.CancelRetry();
            string head = _id + " \"" + _title + "\"";
            if (_won) _passed++;
            else Problems++;
            if (_won) Write("PASSED " + head + ", " + _number + " steps in " + Seconds(now - _itemAt) + (_longest.Length > 0 ? ", longest " + _longest : ""), false);
            else if (_stuck.Length > 0) Write("NOT PASSED " + head + ": " + _stuck, true);
            else Write("NOT PASSED " + head + ": failed in step " + _number + (_step != null ? " [" + _step.Type + "]" : "") + " after " + Seconds(now - _itemAt) + ". Reason: " + _why, true);
            foreach (string n in _notes)
            {
                _remarks++;
                Write("    " + (_won ? _id + ": " : "") + n, true);
            }
            _notes.Clear();
            _step = null;
            _started = false;
            _next++;
            _waitUntil = now + 0.6f;
        }

        private static string WhySkipped(QuestDef q)
        {
            if (!QuestLogic.WorldMatches(q.Requires, Game.Layout != null ? (int)Game.Layout.Revision04O : 0)) return "it belongs to another version of the world";
            if ((QuietSignal04C.IsChapterQuest(q.Id) || QuestBook.IsCampaign(q)) && Game.Quests.IsDone(q.Id)) return "already done in this game, it can be played only once";
            return null;
        }

        private static string WhyNotStarted(QuestDef q)
        {
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return "the police are after the player";
            if (Game.Territories != null && Game.Territories.HasActiveEncounter) return "a territory fight is running";
            if (Game.Strongholds != null && Game.Strongholds.Book != null && Game.Strongholds.Book.ActiveRaid != null) return "a raid is running";
            if (Game.Events != null && Game.Events.AnyEventActive) return "a world event is running";
            if (Game.Missions.Active != null) return "another mission is running";
            if (q != null && !string.IsNullOrEmpty(q.VenueGiver)) return "its house is not available: " + (Game.Inhabited != null ? Game.Inhabited.QuestVenueProblem(q) : "no houses");
            return "refused, the game state is " + Game.State;
        }

        /// <summary>A real offer of this contract, made the way the boards make them.</summary>
        private static ContractOffer MakeOffer(ContractDef t, out string why)
        {
            QuestBook book = Game.Quests;
            why = null;
            for (int serial = 1; serial <= 16; serial++)
            {
                ContractOffer o;
                if (CampaignRegistry04E.Has(t.Guild))
                {
                    CampaignBoardContext c = new CampaignBoardContext { Endgame = serial > 8 };
                    c.Choice = k => book.Choice(k);
                    foreach (QuestDef q in book.Quests) c.Completed.Add(q.Id);
                    o = CampaignContracts04E.Make(t, serial, c, 0);
                }
                else
                {
                    GiverDef g = book.GiverFor(t.Guild);
                    Vector3 at;
                    if (g == null || !QuestPlaces.GiverPosition(Game.Layout, g.At, g.OffsetX, g.OffsetZ, out at)) at = Game.PlayerPosition;
                    o = QuestLogic.MakeContract(t, Game.Layout, at, g != null ? g.Name : "", serial, 0);
                }
                if (o != null && o.Quest != null) return o;
            }
            why = "the board makes no offer of it here";
            return null;
        }

        private void End(string how)
        {
            Write("Quest walk " + how + ".", true);
            Busy = false;
            if (_live == this) _live = null;
            GameTime.SetFast(1f);
            if (Game.Abilities != null)
            {
                Game.Abilities.SetThirdEye(false);
                Game.Abilities.ThirdEyeUnlocked = _wasEye;
            }
            if (Game.Player != null && Game.Player.Health != null) Game.Player.Health.Invulnerable = _wasInvulnerable;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_live != this) return;
            _live = null;
            Busy = false;
            GameTime.SetFast(1f);
        }
    }
}
