using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The first duel of a new game: when Malik reaches the cyan light in the prologue, one echo of crystal steps out of it,
    /// bows, and fights him one to one before the Third Eye wakes (so before any hunter and before the first weapon lesson).
    /// It reuses what the Proving Ring does with its echoes (slow signs, offered attacks, leaving as broken crystal) and
    /// lends the storm cannon to the off hand for the swap. Nobody can lose it, and it never holds the story up: the rules
    /// are in PrologueDuelRules. The object lives among the mission's objects, so any end of the mission cleans it up.
    /// </summary>
    public sealed partial class PrologueDuel : MonoBehaviour
    {
        /// <summary>The mission tag of the echo.</summary>
        public const string FoeTag = "prologue_duel_echo";
        private const string LogPrefix = "[DUEL] ";
        private const string QuietKey = "prologue_duel";
        private static readonly Color Cyan = new Color(0.2f, 0.95f, 1f);

        private static PrologueDuel _live;

        /// <summary>True while the duel runs.</summary>
        public static bool Running { get { return _live != null && !_live._over; } }
        /// <summary>The beat of the running duel (Over when none runs).</summary>
        public static DuelStage Stage { get { return Running ? _live._stage : DuelStage.Over; } }
        /// <summary>How the last duel ended, how long the fight took and how many lessons were done by hand.</summary>
        public static DuelEnd LastEnd { get; private set; }
        public static float LastSeconds { get; private set; }
        public static int LastLearned { get; private set; }

        /// <summary>Clean start for Enter Play Mode without a domain reload (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _live = null;
            LastEnd = DuelEnd.None;
            LastSeconds = 0f;
            LastLearned = 0;
        }

        private MissionContext _c;
        private NpcController _echo;
        private readonly List<NpcController> _targets = new List<NpcController>();
        private Func<DamageInfo, bool> _ownLethal, _myLethal;
        private Action<CharacterBase, ArmKind, GauntletHit, bool> _onHit;
        private Action<BattleAnswer, CharacterBase, WarFamily> _onAnswer;
        private Action<ArmKind, ArmKind> _onSwap;
        private Vector3 _light, _spot;
        private DuelStage _stage = DuelStage.Arrive;
        private string _objectiveBefore = "", _shown = "";
        private float _t, _stageT, _fought, _away, _offerT, _noteAt = -99f;
        private int _count, _learned;
        private bool _talked, _spawned, _fell, _caught, _lent, _hooked, _lethalSet, _over, _closed, _exitAsked, _waitAsked, _pad;

        // ================================================================== the step of the mission

        /// <summary>
        /// The duel as one step of the prologue. It always comes to an end: won, walked away from, or bowed out. On any
        /// trouble it is left out and the story goes on.
        /// </summary>
        public static IEnumerator Run(MissionContext c, Vector3 light)
        {
            PrologueDuel d = Begin(c, light);
            if (d == null) yield break;
            IEnumerator talk = c.Talk("Third Eye", "ONE ECHO GUARDS THIS LIGHT. BEARER, SHOW IT YOUR HANDS.",
                "Luma", "It is bowing, Dad. It is not angry. It wants to see what you are.");
            while (true)
            {
                bool more;
                try { more = talk.MoveNext(); }
                catch (Exception e) { Log.Exception(LogPrefix + "The words before the duel", e); more = false; }
                if (!more) break;
                yield return talk.Current;
            }
            if (d != null) d._talked = true;
            while (d != null && !d._over) yield return null;
        }

        private static PrologueDuel Begin(MissionContext c, Vector3 light)
        {
            try
            {
                if (c == null || c.M == null || Game.Player == null || Game.Player.Health == null) return null;
                if (_live != null) _live.End(DuelEnd.Broken);
                GameObject go = new GameObject("Prologue duel");
                go.transform.SetParent(c.M.transform, false);
                c.Objects.Add(go);
                PrologueDuel d = go.AddComponent<PrologueDuel>();
                d._c = c;
                d._light = light;
                d._objectiveBefore = c.ObjectiveText ?? "";
                Vector3 from = MathUtil.Flat(light - Game.PlayerPosition);
                if (from.sqrMagnitude < 0.25f) from = MathUtil.Flat(Game.Player.transform.forward);
                if (from.sqrMagnitude < 0.01f) from = Vector3.back;
                d._spot = StoryMissions.OpenGround(c, light + from.normalized * PrologueDuelRules.EchoMetres, light);
                d.StepOutLight(d._spot);
                // Nothing that spawns foes by itself may come near while the two of them fight.
                LocalQuiet.AcquireAdmission(QuietKey, light, 45f);
                _live = d;
                LastEnd = DuelEnd.None;
                LastSeconds = 0f;
                LastLearned = 0;
                Log.Info(LogPrefix + "The echo steps out of the light.");
                return d;
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Beginning the duel", e);
                return null;
            }
        }

        /// <summary>Crystal light where the echo will stand: the same light the gates of the Proving Ring make.</summary>
        private void StepOutLight(Vector3 at)
        {
            try
            {
                bool calm = BattleFx.Calm;
                Vector3 normal;
                Vector3 g = BattleFx.Ground(at, out normal);
                BattleFx.Ring(WarFamily.Ember, g + Vector3.up * 0.06f, Vector3.up, 0.25f, calm ? 1.3f : 1.9f, 0.22f, 0.6f, true);
                BattleFx.Shards(WarFamily.Ember, g + Vector3.up * 0.9f, Vector3.up, 4.2f, 0.75f, 0.11f, 0.7f, calm ? 6 : 14);
                BattleFx.Motes(WarFamily.Ember, g + Vector3.up * 1.0f, Vector3.up, 2.2f, 0.9f, 0.05f, 0.8f, calm ? 8 : 20);
                BattleFx.Glint(g + Vector3.up * 1.2f, WarFamily.Ember, 2.6f, 6f, 0.6f);
                BattleSounds.Play(BattleSounds.Clip.WardUp, WarFamily.Ember, g, 0.8f, 1.08f);
            }
            catch (Exception e) { Log.Exception(LogPrefix + "The light of the echo", e); }
        }

        // ================================================================== every frame

        private void Update()
        {
            if (_over) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            try { Tick(dt); }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "The duel", e);
                End(DuelEnd.Broken);
            }
        }

        private void Tick(float dt)
        {
            PlayerController p = Game.Player;
            if (p == null || p.Health == null || _c == null || Game.Missions == null || Game.Missions.Active != _c)
            {
                End(DuelEnd.Broken);
                return;
            }
            _t += dt;
            if (!_spawned && _t >= PrologueDuelRules.StepOutSeconds) Spawn(p);
            KeepHimUp(p);

            // Walking away: counted from the moment the words are over, so the scene itself never ends the duel.
            bool riding = p.InVehicle;
            if (_talked)
            {
                bool away = PrologueDuelRules.Away(MathUtil.FlatDistance(p.transform.position, _light), riding && _stage != DuelStage.Arrive);
                _away = away ? _away + dt : 0f;
            }
            bool echoGone = _spawned && !_fell && (_echo == null || _echo.IsDead || Strayed(_echo));
            DuelEnd end = PrologueDuelRules.Ends(_fell, echoGone, _away, _fought);
            if (end != DuelEnd.None)
            {
                // An echo that died by another hand is beaten all the same: the story never waits for it.
                End(end == DuelEnd.Broken && _echo != null && _echo.IsDead ? DuelEnd.Won : end);
                return;
            }

            if (_stage == DuelStage.Arrive)
            {
                Arrive(p, riding);
                return;
            }
            _fought += dt;
            _stageT += dt;
            if (_echo != null && (_echo.Target == null || _echo.Target.IsDead || !_echo.Hostile)) _echo.Attack(p);
            HoldEcho();
            DuelStage next = PrologueDuelRules.Advance(_stage, _count, _stageT, _fought, !Gauntlets.Lending || _lent || Gauntlets.Two);
            if (next != _stage) Enter(next);
            else Show();
            Offer(dt);
        }

        private void Arrive(PlayerController p, bool riding)
        {
            if (!_talked) return;
            if (riding)
            {
                if (!_exitAsked)
                {
                    _exitAsked = true;
                    _c.Waits(StepKind.Exit);
                }
                Show();
                return;
            }
            if (!_waitAsked)
            {
                _waitAsked = true;
                _c.Waits(StepKind.Wait);
                Show();
            }
            if (_echo == null || _t < PrologueDuelRules.StepOutSeconds + PrologueDuelRules.BowSeconds) return;
            _echo.Attack(p);
            Enter(DuelStage.Chain);
        }

        /// <summary>A new beat: the count starts again, the step of the mission is noted, the hint and the card show.</summary>
        private void Enter(DuelStage next)
        {
            if (PrologueDuelRules.Learned(_stage, _count))
            {
                _learned++;
                MoveBook.Used(PrologueDuelRules.Card(_stage));
            }
            if (_echo != null && PrologueDuelRules.Offer(_stage) != BattleAnswer.None) _echo.RingFree();
            _stage = next;
            _count = 0;
            _stageT = 0f;
            _offerT = 0f;
            if (next == DuelStage.Swap) Lend();
            _targets.Clear();
            if (_echo != null) _targets.Add(_echo);
            _c.WaitsKill(_targets);
            string card = PrologueDuelRules.Card(next);
            if (card.Length > 0) MoveBook.Teach(card);
            _shown = "";
            Show();
        }

        /// <summary>The hint of the beat as the objective, with the buttons of the device that was used last.</summary>
        private void Show()
        {
            bool pad = PadWords.Active;
            if (_shown.Length > 0 && pad == _pad) return;
            _pad = pad;
            _shown = pad
                ? PrologueDuelRules.Hint(_stage, Pad.Glyph(PadButton.RB), Pad.Glyph(PadButton.LB), Pad.Glyph(PadButton.East), Pad.Glyph(PadButton.West))
                : PrologueDuelRules.Hint(_stage, "Left mouse", "Right mouse", "Left Shift", "R");
            if (_shown.Length > 0) _c.Objective(_shown);
        }

        /// <summary>During a lesson the echo keeps offering the attack that lesson is about.</summary>
        private void Offer(float dt)
        {
            BattleAnswer want = PrologueDuelRules.Offer(_stage);
            if (want == BattleAnswer.None || _echo == null) return;
            _offerT -= dt;
            if (_offerT > 0f) return;
            _offerT = 0.5f;
            _echo.RingOffer(want);
        }

        /// <summary>While a lesson waits the echo cannot be worn down to nothing.</summary>
        private void HoldEcho()
        {
            if (_echo == null || _echo.Health == null || _fell) return;
            float least = _echo.Health.MaxHealth * PrologueDuelRules.Floor(_stage);
            if (least > 0f && _echo.Health.Health < least) _echo.Health.Health = least;
        }

        /// <summary>He cannot die here: a blow that would end him leaves one breath, and low health is filled up.</summary>
        private void KeepHimUp(PlayerController p)
        {
            if (!_lethalSet)
            {
                _lethalSet = true;
                _myLethal = Lethal;
                _ownLethal = p.Health.OnLethal;
                p.Health.OnLethal = _myLethal;
            }
            if (p.IsDead) p.Health.Revive(p.Health.MaxHealth);
            if (!_caught && !PrologueDuelRules.Heal(p.Health.Health, p.Health.MaxHealth)) return;
            _caught = false;
            p.Health.Heal(p.Health.MaxHealth);
            p.Health.Burning = 0f;
            if (Game.Fx != null) Game.Fx.Flash(p.transform.position + Vector3.up, Cyan, 4f, 12f, 0.5f);
            if (Game.Hud != null && Time.time - _noteAt > 8f)
            {
                _noteAt = Time.time;
                Game.Hud.Notify("The light holds you up. Go on.", 3f);
            }
        }

        private bool Lethal(DamageInfo info)
        {
            _caught = true;
            return true;
        }

        private bool Strayed(NpcController n)
        {
            Vector3 pos = n.transform.position;
            return pos.y < _light.y - 12f || MathUtil.FlatDistance(pos, _light) > 60f;
        }

        // ================================================================== the echo

        /// <summary>One Ember striker of crystal, made the way the Proving Ring makes its echoes.</summary>
        private void Spawn(PlayerController p)
        {
            _spawned = true;
            System.Random rand = new System.Random(61724);
            GangDef g = Gangs.Get(0);
            Appearance look = g != null ? Gangs.Look(g, rand) : Appearance.Random(rand);
            Vector3 at = PedManager.Ground(_spot + Vector3.up * 0.5f);
            if (Mathf.Abs(at.y - _spot.y) > 3f) at = _spot;
            float yaw = MathUtil.YawOf(MathUtil.Flat(p.transform.position - at));
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
            if (n == null) return;
            // Owned at once, so a failure in the setup below can never leave a stray fighter behind.
            _echo = n;
            n.transform.SetParent(transform, true);
            n.Persistent = true;
            n.MissionTag = FoeTag;
            n.FightAs(CrewKind.Striker, WarFamily.Ember, 0);
            n.DisplayName = "Echo of the Stone";
            // An echo carries nothing and is worth nothing.
            n.DropsLoot = false;
            n.CashDrop = 0;
            n.RingSlow(PrologueDuelRules.SlowTell);
            if (n.Health != null)
            {
                n.Health.MaxHealth *= PrologueDuelRules.EchoHealth;
                n.Health.Health = n.Health.MaxHealth;
                n.Health.OnLethal = EchoLethal;
            }
            // The bow: it greets him before it raises its hands.
            if (n.Anim != null) n.Anim.Greet();
            Hook();
        }

        private bool EchoLethal(DamageInfo info)
        {
            // It never dies: it breaks into crystal (no body, no kill, nothing dropped). During a lesson the blow is held.
            if (PrologueDuelRules.Falls(_stage, StoryWalk.Busy)) _fell = true;
            return true;
        }

        private void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            _onHit = OnHit;
            _onAnswer = OnAnswer;
            _onSwap = OnSwap;
            BattleHooks.Hit += _onHit;
            BattleHooks.Answered += _onAnswer;
            BattleHooks.Swapped += _onSwap;
        }

        private void OnHit(CharacterBase target, ArmKind form, GauntletHit kind, bool killed)
        {
            if (!_over && target != null && target == _echo && PrologueDuelRules.Counts(_stage, kind)) _count++;
        }

        private void OnAnswer(BattleAnswer a, CharacterBase attacker, WarFamily f)
        {
            if (!_over && PrologueDuelRules.Counts(_stage, a)) _count++;
        }

        private void OnSwap(ArmKind main, ArmKind off)
        {
            if (!_over && _stage == DuelStage.Swap) _count++;
        }

        /// <summary>The storm cannon for the off hand, lent the way the Proving Ring lends a form. It comes after the prologue for good.</summary>
        private void Lend()
        {
            if (_lent || Gauntlets.Lending) return;
            _lent = true;
            Gauntlets.Lend(true);
            Gauntlets.SetOff(ArmKind.Storm);
            PlayerController p = Game.Player;
            if (p == null) return;
            try
            {
                BattleFx.Glint(p.ChestPosition, WarFamily.Storm, 2.2f, 5f, 0.5f);
                BattleSounds.Play(BattleSounds.Clip.WardUp, WarFamily.Storm, p.ChestPosition, 0.6f, 1.25f);
            }
            catch (Exception e) { Log.Exception(LogPrefix + "The lent storm", e); }
        }

        // ================================================================== the end

        private void End(DuelEnd how)
        {
            if (_over) return;
            _over = true;
            if (PrologueDuelRules.Learned(_stage, _count)) _learned++;
            LastEnd = how;
            LastSeconds = _fought;
            LastLearned = _learned;
            NpcController n = _echo;
            Close();
            if (n != null)
            {
                try { n.RingRetire(how != DuelEnd.Left && how != DuelEnd.Spent || n.IsDead); }
                catch (Exception e) { Log.Exception(LogPrefix + "The echo leaves", e); }
                Destroy(n.gameObject, 1.4f);
            }
            PlayerController p = Game.Player;
            if (p != null && p.Health != null && !p.IsDead && how != DuelEnd.Broken)
            {
                p.Health.Heal(p.Health.MaxHealth);
                p.Health.Burning = 0f;
            }
            string words = PrologueDuelRules.Farewell(how);
            if (Game.Hud != null && words.Length > 0)
            {
                if (how == DuelEnd.Won) Game.Hud.Banner("PROVEN", words, Cyan, 4f);
                else Game.Hud.Notify(words, 4f);
            }
            if (_c != null && Game.Missions != null && Game.Missions.Active == _c)
            {
                _c.Objective(_objectiveBefore);
                _c.Waits(StepKind.Wait);
            }
            Log.Info(LogPrefix + "Over: " + how + " after " + PrologueDuelRules.Clock(_fought) + ", lessons done by hand: " + _learned + ".");
        }

        /// <summary>Gives back everything the duel took into its hands. Safe to call twice.</summary>
        private void Close()
        {
            if (_closed) return;
            _closed = true;
            try
            {
                if (_hooked)
                {
                    BattleHooks.Hit -= _onHit;
                    BattleHooks.Answered -= _onAnswer;
                    BattleHooks.Swapped -= _onSwap;
                    _hooked = false;
                }
                if (_lent)
                {
                    _lent = false;
                    Gauntlets.Lend(false);
                }
                PlayerController p = Game.Player;
                if (_lethalSet && p != null && p.Health != null && ReferenceEquals(p.Health.OnLethal, _myLethal)) p.Health.OnLethal = _ownLethal;
                _lethalSet = false;
                LocalQuiet.Release(QuietKey);
                if (_echo != null && PrologueDuelRules.Offer(_stage) != BattleAnswer.None) _echo.RingFree();
            }
            catch (Exception e) { Log.Exception(LogPrefix + "Giving back what the duel held", e); }
        }

        private void OnDestroy()
        {
            // The mission ended under the duel (a fail, a load, a new game): nothing of it may stay behind.
            _over = true;
            Close();
            if (_live == this) _live = null;
        }
    }
}
