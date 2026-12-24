using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The clash: the player's charged hit meets the great blow of an elite, a champion or a boss. For a moment both push
    /// against each other, every press of an attack button pushes harder, and the winner staggers the loser.
    /// </summary>
    public sealed partial class CrewBattle
    {
        private CharacterBase _with;
        private WarFamily _mine, _theirs;
        private float _balance, _for, _push, _seen, _grindAt;
        private Action<bool> _over;
        private Func<Vector3> _hand;
        private ClashLook _clash;

        /// <summary>True while a clash runs.</summary>
        public static bool Clashing { get { return Instance != null && Instance._with != null; } }
        /// <summary>Minus 1: the enemy has all but won. Plus 1: the player has.</summary>
        public static float Balance { get { return Instance != null ? Instance._balance : 0f; } }
        /// <summary>The balance as the bar shows it (it follows softly).</summary>
        public static float Shown { get { return Instance != null ? Instance._seen : 0f; } }
        public static CharacterBase With { get { return Instance != null ? Instance._with : null; } }
        public static WarFamily Theirs { get { return Instance != null ? Instance._theirs : WarFamily.Ember; } }

        /// <summary>A crystal fighter's great blow meets the player's charged hit.</summary>
        public static bool TryClash(NpcController n, float charge)
        {
            if (n == null || !n.ClashWaits) return false;
            if (!Begin(n, n.CrewFamily, charge, n.IsChampion, n.CrewHand, n.ClashOver)) return false;
            n.ClashBegan();
            return true;
        }

        /// <summary>Starts a clash with anybody. The call back gets true when the player wins.</summary>
        public static bool Begin(CharacterBase with, WarFamily theirs, float charge, bool boss, Func<Vector3> hand, Action<bool> over)
        {
            CrewBattle b = Instance;
            PlayerController p = Game.Player;
            if (b == null || b._with != null || with == null || p == null || p.IsDead || p.Combat == null) return false;
            b._with = with;
            b._mine = GauntletRules.Family(Gauntlets.Main);
            b._theirs = theirs;
            // Wheelbreaker: his crystal is never the weak one, so the clash starts even at the worst.
            bool even = GauntletRules.Edge(b._mine, theirs) < 0 && LootGauntlets.NeverWeak(b._mine);
            b._balance = ClashRules.Start(even ? theirs : b._mine, theirs, charge);
            b._seen = b._balance;
            b._for = 0f;
            b._push = ClashRules.Enemy(Settings.Difficulty, boss);
            b._hand = hand;
            b._over = over;
            b._clash = BattleFx.Clash(b._mine, theirs);
            if (b._clash != null) b._clash.Fighters(p, with);
            p.Combat.HoldClash(with);
            BattleSounds.Play(BattleSounds.Clip.ClashStart, theirs, Middle(p, with), 1f, 1f);
            AnswerFeelRow r = AnswerFeel.Of(BattleAnswer.Clash, BattleFx.Calm);
            CombatDirector.HitStop(r.Pause);
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds);
            if (Game.Cam != null)
            {
                Game.Cam.Shake(r.Shake);
                Game.Cam.LeanIn(r.Lean, ClashRules.Longest);
            }
            b._grindAt = Time.unscaledTime + 0.15f;
            MoveBook.Teach("answer.clash");
            return true;
        }

        private static Vector3 Middle(PlayerController p, CharacterBase c) { return (p.ChestPosition + c.ChestPosition) * 0.5f; }

        private void TickClash()
        {
            if (_with == null || GameTime.Paused) return;
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || _with.IsDead || p.Combat == null || !p.Combat.Clashing || Vector3.Distance(p.transform.position, _with.transform.position) > 14f)
            {
                CancelClash();
                return;
            }
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            int presses = (GInput.GameMouseDown(0) ? 1 : 0) + (Act.PadLight ? 1 : 0) + (Act.PadHeavy ? 1 : 0);
            bool held = GInput.GameMouse(0) || Act.PadHeavyHeld;
            _for += dt;
            _balance = ClashRules.Step(_balance, dt, presses * LootGauntlets.ClashPress, held, _push);
            _seen = Mathf.Lerp(_seen, _balance, 1f - Mathf.Exp(-14f * dt));
            if (Time.unscaledTime >= _grindAt)
            {
                // Two crystals grind on each other: higher when he wins.
                _grindAt = Time.unscaledTime + 1.15f;
                BattleSounds.Play(BattleSounds.Clip.Grind, _seen >= 0f ? _mine : _theirs, Middle(p, _with), 0.6f, 1f + 0.25f * _seen);
            }
            if (presses > 0)
            {
                if (_clash != null) _clash.Press();
                Pad.Rumble(0.35f, 0.5f, 0.07f);
                if (Game.Cam != null) Game.Cam.Shake(0.07f);
            }
            Vector3 mine = p.Rig != null && p.Rig.HandR != null ? p.Rig.HandR.position + p.transform.forward * 0.25f : p.ChestPosition;
            if (_clash != null) _clash.Set(mine, _hand != null ? _hand() : _with.ChestPosition, _seen);
            if (ClashRules.Over(_balance, _for)) EndClash(_balance >= 0f);
        }

        private void EndClash(bool won)
        {
            CharacterBase with = _with;
            Action<bool> over = _over;
            WarFamily theirs = _theirs;
            if (_clash != null) _clash.End(won);
            Forget();
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null) return;
            BattleSounds.Play(won ? BattleSounds.Clip.ClashWin : BattleSounds.Clip.ClashLose, won ? _mine : theirs, Middle(p, with), 1f, 1f);
            BattleSounds.Play(BattleSounds.Clip.GrindBreak, won ? theirs : _mine, Middle(p, with), 0.9f, 1f);
            AnswerFeelRow r = AnswerFeel.ClashEnd(won, BattleFx.Calm);
            CombatDirector.HitStop(r.Pause);
            if (r.SlowSeconds > 0f) CombatDirector.Slow(r.SlowSeconds, r.Slow, true);
            if (Game.Cam != null) Game.Cam.Shake(r.Shake);
            Pad.Rumble(r.PadLow, r.PadHigh, r.PadSeconds);
            // The winner's family burns into the ground where the loser was thrown back.
            Transform loser = won ? with.transform : p.transform, winner = won ? p.transform : with.transform;
            BattleFx.Trace(won ? _mine : theirs, loser.position, MathUtil.Flat(loser.position - winner.position), 1.2f);
            p.Combat.ClashOver(won, with, theirs);
            try { if (over != null) over(won); }
            catch (Exception e) { Log.Exception("Clash", e); }
        }

        /// <summary>The enemy cannot go on (a boss begins a new phase, or his fight is over): nobody wins this clash.</summary>
        internal static void BreakOff() { if (Instance != null) Instance.CancelClash(); }

        /// <summary>Ends a clash without a winner (somebody left, died or the game went to a menu).</summary>
        private void CancelClash()
        {
            if (_with == null && _clash == null) return;
            if (_clash != null) _clash.Cancel();
            NpcController n = _with as NpcController;
            Forget();
            if (n != null) n.ClashFellApart();
            if (Game.Player != null && Game.Player.Combat != null) Game.Player.Combat.LetGoOfClash();
        }

        private void Forget()
        {
            _with = null;
            _clash = null;
            _over = null;
            _hand = null;
        }
    }
}
