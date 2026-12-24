using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal attack of the six bosses that had no new attack: it comes from the first phase on, about every 10 to 14
    /// seconds, always alone and never through a wall, a scene, an entrance or the pause between two phases. The right
    /// answer opens the boss and wears his balance down; a clash he loses hurts him too, but never kills him. The attack
    /// itself is BossCrystal, its numbers are BossCrystalRules.
    /// </summary>
    public sealed partial class BossShow
    {
        /// <summary>Beyond this distance the attack is broken off.</summary>
        private const float CrystalLost = 48f;
        private readonly BossCrystal _crystal = new BossCrystal();

        /// <summary>The crystal attack the running boss winds up now, for the screen and for testers. Null when there is none.</summary>
        public static ICrystalSign Sign { get { return Instance != null && Instance._crystal.Busy ? Instance._crystal : null; } }

        private void TickCrystal(Fight f, float dt)
        {
            BossCrystalMove m = f.Crystal;
            if (m == null) return;
            float now = Time.time;
            if (_crystal.Busy)
            {
                if (CrystalBreaks(f))
                {
                    StopCrystal(f, 3f);
                    return;
                }
                _crystal.Tick(dt);
                BattleAnswer a = _crystal.TakeAnswer();
                if (a != BattleAnswer.None) CrystalAnswered(f, a);
                return;
            }
            if (!f.Introduced || Running)
            {
                f.CrystalAt = now + BossCrystalRules.First;
                return;
            }
            if (now < f.CrystalAt) return;
            if (!MayCrystal(f, m))
            {
                f.CrystalBy = 0f;
                return;
            }
            if (CrystalFree(f))
            {
                StartCrystal(f, m);
                return;
            }
            // Its turn comes as soon as what he does now is over: nothing new begins before it, but he never waits long.
            if (f.CrystalBy <= 0f) f.CrystalBy = now + BossCrystalRules.Patience;
            if (now < f.CrystalBy)
            {
                if (f.Brain != null) f.Brain.CrystalWait(0.3f);
                else if (f.Under != null) f.Under.CrystalWait(0.3f);
                return;
            }
            f.CrystalBy = 0f;
            f.CrystalAt = now + 1.5f;
        }

        private void StartCrystal(Fight f, BossCrystalMove m)
        {
            f.CrystalBy = 0f;
            f.CrystalAt = Time.time + BossCrystalRules.Gap(UnityEngine.Random.value);
            _crystal.Begin(m, f.Body, f.Brain, f.Under, f.Entry.Look, f.Hit, WideOf(f), _shards);
            Roar(f, 0.4f);
        }

        /// <summary>Ends a running crystal attack without a trace; the next one waits at least these seconds.</summary>
        private void StopCrystal(Fight f, float wait)
        {
            _crystal.Stop();
            if (f == null) return;
            f.CrystalBy = 0f;
            f.CrystalAt = Mathf.Max(f.CrystalAt, Time.time + wait);
            DropSwing(f);
        }

        private static void DropSwing(Fight f)
        {
            if (!f.Swing) return;
            f.Swing = false;
            if (f.Person != null && f.Person.Anim != null) f.Person.Anim.AttackT = -1f;
        }

        private static bool CrystalFree(Fight f) { return f.Brain != null ? f.Brain.CrystalFree : f.Under != null && f.Under.CrystalFree; }

        /// <summary>The attack may begin: the player plays, on foot, in sight, in its reach, and the boss is neither safe nor open.</summary>
        private bool MayCrystal(Fight f, BossCrystalMove m)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || p.InVehicle || p.IsRagdolled || Game.State != GameState.Playing || SceneNow() || Running) return false;
            if (f.Shield || f.Stagger || f.Open || _moves.Busy || CrewBattle.Clashing) return false;
            Vector3 at = p.transform.position, boss = FeetOf(f), to = MathUtil.Flat(at - boss);
            bool flies = m.Shape == BossCrystalShape.Lance || m.Shape == BossCrystalShape.Ray;
            if (!WorldBounds.SameLayer(at, boss) || Mathf.Abs(at.y - boss.y) > (flies ? 7f : 2.2f)) return false;
            float wide = WideOf(f), far = to.magnitude - wide;
            if (far > BossCrystalRules.Starts(m)) return false;
            // A great machine only lifts its arm against somebody in front of it.
            if (f.Under != null && m.Shape == BossCrystalShape.Blow && Vector3.Angle(f.Under.BodyTransform != null ? f.Under.BodyTransform.forward : to, to) > 65f) return false;
            Vector3 eye = flies ? f.Under != null ? f.Under.HeadPoint : f.Body.HeadPosition : boss + Vector3.up * 1.6f;
            return !Physics.Linecast(eye, p.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>What ends a crystal attack before it is over: a stagger, a new phase, a scene, a menu, a player who is gone.</summary>
        private bool CrystalBreaks(Fight f)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || Game.State != GameState.Playing || f.Shield || Running || SceneNow()) return true;
            if (f.Stagger && !_crystal.Clashing) return true;
            if (f.Under != null && !f.Under.CrystalGoesOn) return true;
            Vector3 at = p.transform.position, boss = FeetOf(f);
            return !WorldBounds.SameLayer(at, boss) || MathUtil.FlatDistance(at, boss) > CrystalLost;
        }

        // ================================================================== what a good answer is worth

        private void CrystalAnswered(Fight f, BattleAnswer a)
        {
            if (a == BattleAnswer.Clash) ClashWon(f);
            if (_fight != f || f.Health == null || !f.Health.IsAlive) return;
            float open = BossCrystalRules.Opening(a), share = BossCrystalRules.Balance(a);
            if (f.Brain != null)
            {
                f.Brain.CrystalBalance(share);
                f.Brain.CrystalOpen(open, a == BattleAnswer.Clash ? BossCrystalRules.ClashReel : 0f);
                f.OpenUntil = Mathf.Max(f.OpenUntil, Time.time + open);
            }
            else if (f.Under != null)
            {
                f.Under.CrystalBalance(share);
                f.Under.CrystalOpen(open);
            }
            _shards.Crown(GroundOf(f), f.Entry.Look, WideOf(f) + 0.9f, 1.1f, 9, 0f);
            // The player gets all of his opening before the next one is due.
            f.CrystalAt = Mathf.Max(f.CrystalAt, Time.time + open + 5f);
            Log.Info(LogPrefix + f.Entry.Id + ": " + f.Crystal.Name + " answered with " + a + ", open for " + open.ToString("0.0") + " s.");
        }

        /// <summary>The lost clash hurts him, but his last point of health stays: a boss never falls in a clash.</summary>
        private static void ClashWon(Fight f)
        {
            PlayerController p = Game.Player;
            CharacterHealth h = f.Health;
            if (p == null || h == null || !h.IsAlive) return;
            Vector3 chest = f.Under != null ? f.Under.BodyCenter : f.Body.ChestPosition, way = MathUtil.Flat(chest - p.transform.position);
            DamageInfo info = DamageInfo.Make(BossCrystalRules.ClashDamage(h.MaxHealth), chest - way.normalized * 0.4f, way, p.gameObject, DamageType.Power);
            info.HasFamily = true;
            info.Family = GauntletRules.Family(Gauntlets.Main);
            info.Flags = DamageFlags.Unblockable;
            Func<DamageInfo, bool> before = h.OnLethal;
            h.OnLethal = hit => true;
            try
            {
                if (f.Under != null) f.Under.CrystalHurt(info);
                else h.TakeDamage(info);
            }
            finally { h.OnLethal = before; }
            BattleFx.Impact(info.Point, -way, info.Family, 2.6f);
        }

        // ================================================================== debug

        /// <summary>The boss that is being fought uses its crystal attack now. Says why when it cannot.</summary>
        internal string DebugCrystal(CharacterBase boss)
        {
            Fight f = _fight;
            if (f == null) return "No boss is being fought. BossDebug.Start(n) begins one: 0 Foreman, 1 Djinn, 2 Queen, 7 Matron, 8 Vaultbreaker, 9 Regent.";
            if (boss != null && boss != f.Body && (f.Under == null || !boss.transform.IsChildOf(f.Under.transform))) return "That is not the boss being fought now (" + f.Name + ").";
            if (f.Crystal == null) return f.Name + " has another new attack. The six are 0 Foreman, 1 Djinn, 2 Queen, 7 Matron, 8 Vaultbreaker, 9 Regent.";
            if (!f.Introduced || Running || f.Shield || SceneNow()) return f.Name + " is still entering or between two phases: try again in a moment.";
            StopCrystal(f, 0f);
            f.OpenUntil = 0f;
            bool room = f.Brain != null ? f.Brain.CrystalMakeRoom() : f.Under != null && f.Under.CrystalMakeRoom();
            TickOpen(f);
            if (f.Stagger) return f.Name + " is staggered: try again in a moment.";
            if (!MayCrystal(f, f.Crystal)) return f.Name + " cannot reach you: stand on foot in its sight, no more than " + Mathf.RoundToInt(BossCrystalRules.Starts(f.Crystal) + WideOf(f)) + " m away" + (f.Entry.Id == "vaultbreaker" ? " and in front of it." : ".");
            if (!room)
            {
                f.CrystalAt = 0f;
                return f.Name + " is in the middle of something: " + f.Crystal.Name + " comes as soon as that is over.";
            }
            StartCrystal(f, f.Crystal);
            return f.Name + " uses " + f.Crystal.Name + ": answer with " + AnswerRules.Word(f.Crystal.Best) + ", it lands in " + _crystal.Sign.ToString("0.00") + " s.";
        }
    }
}
