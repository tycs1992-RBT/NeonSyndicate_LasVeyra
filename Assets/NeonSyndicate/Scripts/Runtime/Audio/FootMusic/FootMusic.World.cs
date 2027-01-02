using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the recorded music looks at a few times a second: the place, the enemies who attack him, bosses, breaches and big
    /// battles, other music, and what has just been won. And its debug calls.
    /// </summary>
    public sealed partial class FootMusic
    {
        private const float FightRange = 46f, BossRange = 70f, BossNear = 140f, HomeRange = 60f;
        private static float _underLevel, _underDrive, _underAt = -99f;

        private int _foes;
        private bool _strong, _wasDead, _played;
        private string _otherName = "";
        private CharacterBase _boss;
        private readonly TuneWins _wins = new TuneWins();
        private QuestBook _quests;
        private UnderheartBosses _underBosses;

        /// <summary>
        /// The Underheart tells what its score wants (called every frame by its ambience): level above 0 is a skirmish, drive
        /// above 0 a boss. The same two decks play it, by the same rules.
        /// </summary>
        public static void Underheart(float level, float drive)
        {
            _underLevel = level;
            _underDrive = drive;
            _underAt = Time.unscaledTime;
        }

        private void LookAround(float dt)
        {
            PlayerController p = Game.Player;
            Vector3 at = Game.PlayerPosition;
            TuneScene s = new TuneScene { Place = _scene.Place ?? TuneRole.Day, Title = Game.State == GameState.Title && !StoryTune.Heard };
            bool dead = p != null && p.IsDead;
            bool playing = p != null && !dead && (Game.State == GameState.Playing || Game.State == GameState.Cutscene || Game.State == GameState.Paused);
            if (dead && !_wasDead && _played) { _fight.Reset(); _mind.CloseWith(TuneRole.Defeat); }
            _wasDead = dead;
            if (!playing)
            {
                if (_played && (Game.State == GameState.Title || Game.State == GameState.Loading))
                {
                    _played = false;
                    _mind.Begin();
                }
                _boss = null;
                _wins.Forget();
                _foes = 0;
                _fight.Reset();
                s.Quiet = FootQuiet.NotPlaying;
                _scene = s;
                return;
            }
            _played = true;
            bool below = WorldBounds.IsUnderground(at) || Underheart04ESounds.SurfaceGain < 0.6f;
            s.Place = Place(at, below);

            CharacterBase boss = Enemies(p, at);
            Battles(at, below, boss, ref s);
            _fight.Step(_foes, _strong, dt);
            s.Fight = _fight.On;
            Won(s);

            bool story = Time.unscaledTime < _yieldUntil || StoryTune.Heard;
            bool street = LookStreetMusic.Near(at);
            bool ride = p.InVehicle || (Game.Radio != null && Game.Radio.PlayerInVehicle);
            _otherName = StoryTune.Heard ? "Story music" : story ? _yieldWho : street ? "street music" : "";
            s.Quiet = TuneRules.Quiet(true, Settings.MusicVolume, ride, story, street, s.Fight);
            _scene = s;
        }

        private static string Place(Vector3 at, bool below)
        {
            bool veil = Game.Inner != null && Game.Inner.IsInner;
            District d = CityLayout.DistrictAt(at);
            float night = Game.Atmo != null ? Game.Atmo.NightFactor : 0f;
            return TuneRules.PlaceRole(veil, below, AtHome(at), d == District.Frostline, CityLayout.IsWilderness(d), d == District.MirageStrip, night);
        }

        /// <summary>The lofts from the inside, or the ground around Hearthspire's core.</summary>
        private static bool AtHome(Vector3 at)
        {
            if (Game.Inhabited != null && Game.Inhabited.IsInsideVenue("lofts")) return true;
            Vector3 core;
            return Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core) && MathUtil.Flat(core - at).sqrMagnitude < HomeRange * HomeRange;
        }

        /// <summary>Counts those who really attack him (one that only stalks or warns does not count) and finds a boss among them.</summary>
        private CharacterBase Enemies(PlayerController p, Vector3 at)
        {
            CharacterBase boss = null;
            _foes = 0;
            _strong = false;
            // Somebody who hunts him from afar without a blow on either side is not a fight yet.
            bool blows = CombatDirector.InCombat || _fight.On;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController c = NpcController.All[i];
                if (c != null && !c.IsDead && c.State == NpcState.Fight && c.Target == p) Foe(c, at, blows, ref boss);
            }
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c != null && !c.IsDead && c.IsEngaged && c.Mode == CreatureMode.Hunt) Foe(c, at, blows, ref boss);
            }
            CharacterBase arena = Game.Creatures != null ? Game.Creatures.ActiveBoss : null;
            if (arena != null && (arena.transform.position - at).sqrMagnitude < BossRange * BossRange) boss = arena;
            return boss;
        }

        private void Foe(CharacterBase c, Vector3 at, bool blows, ref CharacterBase boss)
        {
            if (!blows || (c.transform.position - at).sqrMagnitude > FightRange * FightRange) return;
            _foes++;
            if (CombatDirector.Ranked(c)) _strong = true;
            if (BossShow.IsBoss(c)) boss = c;
        }

        private void Battles(Vector3 at, bool below, CharacterBase boss, ref TuneScene s)
        {
            // A boss, a breach and the Underheart's own fights count as real fights as long as they run.
            bool under = Time.unscaledTime - _underAt < 0.5f && _underLevel > 0f;
            s.Boss = boss != null || (under && _underDrive > 0f);
            HordeStage stage = HordeSystem.InBreach ? HordeSystem.Stage : HordeStage.None;
            s.Breach = stage >= HordeStage.Wave && stage <= HordeStage.Falling;
            if (s.Boss || s.Breach || under) { _foes = Mathf.Max(_foes, 1); _strong = true; }
            CrystalWarSystem war = CrystalWarSystem.Instance;
            s.Big = RingSystem.BoutRunning || HearthSystem.HoldsWarClock || (war != null && war.Book != null && (war.Book.ActiveSiege != null || war.Book.ActiveAttack != null));
            s.BigNear = s.Big;
            s.BreachNear = stage != HordeStage.None;
            CharacterBase far = Game.Creatures != null ? Game.Creatures.ActiveBoss : null;
            s.BossNear = s.Boss || (far != null && (far.transform.position - at).sqrMagnitude < BossNear * BossNear);
            if (boss != null) _boss = boss;
            HeartAct act = HeartfallSystem.Act;
            if (act < HeartAct.Fall || act > HeartAct.Titan) return;
            // A Heartfall turns its music with its acts; the piece of the next act stands ready.
            _foes = Mathf.Max(_foes, 1);
            _strong = true;
            s.Asked = act == HeartAct.Fall ? TuneRole.FightBig : act == HeartAct.Storm ? TuneRole.Breach : act == HeartAct.Wardens ? TuneRole.Pair : TuneRole.Titan;
            s.AskedNext = act == HeartAct.Fall ? TuneRole.Breach : act == HeartAct.Storm ? TuneRole.Pair : act == HeartAct.Wardens ? TuneRole.Titan : TuneRole.Victory;
        }

        // ------------------------------------------------------------------ what has just been won

        private void Won(TuneScene s)
        {
            bool dead = _boss != null && _boss.IsDead;
            bool arena = Game.Encounters != null && Game.Encounters.State == EncounterState.Victory;
            int story = Game.Missions != null ? Game.Missions.StoryProgress : 0;
            bool won = _wins.Step(s.Boss, dead, HordeSystem.Closed, arena, story, _fight.On);
            if (dead || !s.Boss) _boss = null;
            Watch();
            if (!won) return;
            _fight.Reset();
            _mind.CloseWith(TuneRole.Victory);
        }

        private void Watch()
        {
            if (_quests != Game.Quests)
            {
                if (_quests != null) _quests.QuestCompleted -= OnQuest;
                _quests = Game.Quests;
                if (_quests != null) _quests.QuestCompleted += OnQuest;
            }
            if (_underBosses != Game.UnderBosses)
            {
                if (_underBosses != null) _underBosses.Defeated -= OnUnderBoss;
                _underBosses = Game.UnderBosses;
                if (_underBosses != null) _underBosses.Defeated += OnUnderBoss;
            }
        }

        private void Unwatch()
        {
            if (_quests != null) _quests.QuestCompleted -= OnQuest;
            if (_underBosses != null) _underBosses.Defeated -= OnUnderBoss;
            _quests = null;
            _underBosses = null;
        }

        private void OnQuest(string id) { if (_played && TuneRules.Closes(false, false, true, _fight.On)) _mind.CloseWith(TuneRole.Victory); }

        private void OnUnderBoss(string id) { if (_played) { _fight.Reset(); _mind.CloseWith(TuneRole.Victory); } }

        // ------------------------------------------------------------------ debug

        /// <summary>
        /// Holds a loud piece: "fight", "fight_big", "boss", "breach" or "title". "calm" lets the next calm piece of the place
        /// begin at once. "victory" and "defeat" play a closing. "reload" reads tracks.txt again. An empty word gives the
        /// choice back to the game. Returns what happens.
        /// </summary>
        public static string DebugPlay(string word)
        {
            TuneMind m = _instance != null ? _instance._mind : null;
            if (m == null) return "The recorded music is not running.";
            word = (word ?? "").Trim().ToLowerInvariant();
            m.Forced = "";
            switch (word)
            {
                case "": return "The game decides again.";
                case "reload":
                    m.Reset();
                    string said = TuneClips.DebugReload();
                    m.Book = TuneClips.Book;
                    return said;
                case TuneRole.Victory: case TuneRole.Defeat: m.CloseWith(word); return "The closing comes. " + Known(word);
                case TuneRole.Title: case TuneRole.Fight: case TuneRole.FightBig: case TuneRole.Boss: case TuneRole.Breach: m.Forced = word; return "Held. " + Known(word);
            }
            if (word != "calm") return "Unknown word. Use calm, fight, fight_big, boss, breach, title, victory, defeat, reload or nothing.";
            m.CalmNow();
            return "The next calm piece begins at once. " + Known(_instance._scene.Place);
        }

        private static string Known(string role)
        {
            return TuneClips.May(role) ? TuneClips.Book.Of(role).Count + " pieces for " + role + "." : "There is no piece for " + role + " on this PC.";
        }

        /// <summary>One line: what plays, what stands ready, how loud, and why it plays or keeps quiet.</summary>
        public static string DebugLine()
        {
            FootMusic m = _instance;
            if (m == null) return "Recorded music: not running.";
            if (m._broken) return "Recorded music: stopped after an error (see the log).";
            if (m._mind == null) return "Recorded music: not started yet.";
            StringBuilder b = new StringBuilder("Recorded music: ", 384);
            b.Append(m._mind.Now).Append(m._mind.Now == TuneMind.Use.Nothing ? "" : " " + m._mind.Role).Append(", place ").Append(m._scene.Place);
            if (m._mind.Now == TuneMind.Use.Nothing) b.Append(", only the world for ").Append(m._mind.Wait.ToString("0")).Append(" s");
            b.Append("; foes ").Append(m._foes).Append(m._strong ? " (strong)" : "").Append(m._fight.On ? ", fight" : ", no fight");
            if (m._scene.Boss) b.Append(", boss");
            if (m._scene.Breach) b.Append(", breach");
            if (m._scene.Big) b.Append(", big battle");
            b.Append("; ").Append(TuneRules.Words(m._scene.Quiet));
            if (m._otherName.Length > 0) b.Append(" [").Append(m._otherName).Append(']');
            if (Time.unscaledTime < _speechUntil) b.Append("; quiet under speech");
            if (m._mind.Forced.Length > 0) b.Append("; held on ").Append(m._mind.Forced);
            return b.Append("; ").Append(TuneClips.DebugLine()).ToString();
        }
    }
}
