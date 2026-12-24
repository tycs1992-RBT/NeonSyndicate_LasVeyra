using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What happens in the middle of a boss fight: the safe pause when a phase begins, the extra attacks of the bosses that
    /// had none, the open moments in which more damage lands, and the health that fits the player's level.
    /// </summary>
    public sealed partial class BossShow
    {
        /// <summary>How far the player may be from a boss for an extra attack.</summary>
        private const float MoveReach = 30f, CaptainReach = 22f;

        /// <summary>The phase a fight is in now: its own where it has phases, otherwise by its health. It never goes back.</summary>
        private static int PhaseNow(Fight f)
        {
            if (f.Brain != null) return f.Brain.Phase;
            if (f.Under != null) return f.Under.Phase;
            return Mathf.Max(f.Phase, BossShowRules.PhaseOf(f.Entry, f.Health.Health / Mathf.Max(1f, f.Health.MaxHealth)));
        }

        private void TickPhases(Fight f, float dt)
        {
            int phase = PhaseNow(f);
            if (phase > f.Phase)
            {
                f.Phase = phase;
                BeginPause(f);
            }
            if (f.Shield && Time.time >= f.PauseUntil) EndPause(f);
            TickOpen(f);
            TickMoves(f, dt);
            TickCrystal(f, dt);
        }

        // ================================================================== the pause between two phases

        /// <summary>The boss roars, the ground breaks around it and nothing hurts it for 1.2 seconds.</summary>
        private void BeginPause(Fight f)
        {
            _moves.Clear();
            StopCrystal(f, BossShowRules.PauseSeconds + 3f);
            f.OpenUntil = 0f;
            SetBonus(f, false);
            if (!f.Shield)
            {
                f.OwnShield = !f.Health.Invulnerable;
                f.Health.Invulnerable = true;
                f.Shield = true;
            }
            f.PauseUntil = Time.time + BossShowRules.PauseSeconds;
            f.NextMove = f.PauseUntil + 1.4f;
            if (f.Under != null) f.Under.ShowHold(BossShowRules.PauseSeconds);
            Hold(f, BossShowRules.PauseSeconds + 0.2f);
            Roar(f, 1f);
            BossShowSounds.Play(BossShowSounds.Clip.Break, GroundOf(f), 0.9f, 1f);
            BreakGround(f, 1f);
            Pad.Rumble(0.6f, 0.3f, 0.35f);
            PushPlayer(f);
            string say = f.Phase >= 2 ? f.Entry.ThirdSay : f.Entry.SecondSay;
            // What to do now is worth more than a name that is still on the screen.
            if (_card != null && !_card.Reward) _card = null;
            // The creature bosses have put their banner up already; this one adds what to do about the new attack.
            if (f.Brain == null || say.Length > 0) CombatBannerH8S.ShowPhase(f.Name, f.Phase, 3, say.Length > 0 ? say : null);
            Log.Info(LogPrefix + f.Entry.Id + " begins phase " + (f.Phase + 1) + " after " + Mathf.RoundToInt(f.Age) + " s.");
        }

        private void EndPause(Fight f)
        {
            if (f.OwnShield && f.Health != null) f.Health.Invulnerable = false;
            f.Shield = false;
            f.OwnShield = false;
            if (f.Brain != null) f.Brain.ShowKneelAgain();
        }

        /// <summary>The roar pushes a player on foot back. It never hurts.</summary>
        private static void PushPlayer(Fight f)
        {
            PlayerController p = Game.Player;
            if (p == null || p.InVehicle || p.IsRagdolled) return;
            Vector3 away = p.transform.position - FeetOf(f);
            if (Mathf.Abs(away.y) > 3f) return;
            away.y = 0f;
            float push = BossShowRules.Push(Mathf.Max(0f, away.magnitude - WideOf(f)));
            if (push > 0f) p.AddExternalVelocity((away.sqrMagnitude > 0.04f ? away.normalized : -MathUtil.Flat(p.transform.forward)) * push);
        }

        // ================================================================== open moments

        private void TickOpen(Fight f)
        {
            bool stagger = f.Person != null ? f.Person.IsStaggered : f.Beast != null && f.Beast.IsStaggered;
            bool own = f.Brain != null ? f.Brain.ShowOpen : f.Under != null && f.Under.WindowOpen;
            bool after = Time.time < f.OpenUntil;
            f.Stagger = stagger;
            if (stagger) f.StaggeredAt = Time.time;
            bool open = !f.Shield && (stagger || own || after);
            if (open && !f.Open) MoveBook.Teach("boss.open");
            f.Open = open;
            // Bosses with an opening of their own already take more damage in it.
            SetBonus(f, open && !own && f.Under == null);
        }

        private static void SetBonus(Fight f, bool on)
        {
            if (f.Bonus == on || f.Health == null) return;
            f.Bonus = on;
            if (on) f.Health.DamageScale *= BossShowRules.OpenBonus;
            else f.Health.DamageScale /= BossShowRules.OpenBonus;
        }

        // ================================================================== extra attacks

        private void TickMoves(Fight f, float dt)
        {
            if (_moves.Busy)
            {
                // A stagger breaks the attack: its marks go and nothing lands.
                if (f.Shield || f.Stagger)
                {
                    _moves.Clear();
                    f.NextMove = Mathf.Max(f.NextMove, Time.time + 2.5f);
                }
                else if (_moves.Tick(dt)) AfterMove(f);
                return;
            }
            if (f.Under != null || Running || f.Shield || f.Phase < 1 || Time.time < f.NextMove) return;
            BossMove move = BossShowRules.MoveFor(f.Entry, f.Phase, f.Turn);
            if (move == BossMove.None || !MayMove(f)) return;
            Attack(f, move);
        }

        private void Attack(Fight f, BossMove move)
        {
            Vector3 player = Game.Player.InVehicle ? Game.Player.CurrentVehicle.transform.position : Game.Player.transform.position;
            if (!_moves.Begin(move, FeetOf(f), player, WideOf(f), f.Hit, f.Entry.Look, f.Body.gameObject, _shards))
            {
                f.NextMove = Time.time + 1.5f;
                return;
            }
            f.Turn++;
            f.NextMove = Time.time + _moves.Lasts + BossShowRules.MoveGap(f.Phase, CombatDirector.EnemyWindupScale);
            float cast = Mathf.Min(_moves.Lasts, 2.6f);
            if (f.Brain != null) f.Brain.ShowCast(cast);
            else
            {
                Hold(f, cast);
                Roar(f, 0.45f);
            }
        }

        /// <summary>After an extra attack the boss stands open for a moment: the reward for staying close.</summary>
        private static void AfterMove(Fight f)
        {
            f.OpenUntil = Time.time + BossShowRules.OpenAfterMove;
            if (f.Brain != null && f.Brain.Regional04OD) f.Brain.ShowOpenGuardian();
            else Hold(f, 0.9f);
        }

        private static bool MayMove(Fight f)
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || Game.State != GameState.Playing) return false;
            Vector3 at = p.transform.position, boss = FeetOf(f);
            if (!WorldBounds.SameLayer(at, boss) || Mathf.Abs(at.y - boss.y) > 7f) return false;
            bool human = f.Person != null && !f.Person.IsCreature;
            if (MathUtil.FlatDistance(at, boss) > (human ? CaptainReach : MoveReach) + WideOf(f)) return false;
            if (f.Brain != null) return f.Brain.ShowFree;
            if (f.Beast != null) return !f.Beast.Burrowed && !f.Beast.IsStaggered && !f.Beast.IsWindingUp;
            if (f.Person == null || f.Person.IsStaggered || f.Person.IsRagdolled) return false;
            if (!human) return Time.time >= f.Person.CreatureBusyUntil && !f.Person.CreatureAttacking;
            return !Physics.Linecast(f.Person.ChestPosition, p.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        // ================================================================== health and damage for the player's level

        /// <summary>Once per boss, a moment after it appeared (the city tier has scaled it by then): the share of health stays.</summary>
        private void Scale(Fight f)
        {
            f.Scaled = true;
            if (!_scaled.Add(f.Body.GetInstanceID())) return;
            int level = GearScore.PlayerLevel, tier = GearScore.Tier;
            float tierHealth = f.Under != null ? 1f : GearScoreRules.EnemyHealthScale(tier), tierDamage = f.Under != null ? 1f : GearScoreRules.EnemyDamageScale(tier);
            CharacterHealth h = f.Health;
            float share = Mathf.Clamp01(h.Health / Mathf.Max(1f, h.MaxHealth)), before = h.MaxHealth;
            h.MaxHealth = BossShowRules.HealthFor(f.Entry, h.MaxHealth, h.Armor, level, tierHealth);
            h.Health = Mathf.Max(1f, h.MaxHealth * share);
            float harder = BossShowRules.DamageFactor(level, tierDamage);
            if (f.Person != null && f.Person.CreatureOptions != null) f.Person.CreatureOptions.DamageScale *= harder;
            else if (f.Person != null)
            {
                f.Person.MeleeDamageScale *= harder;
                if (f.Person.Weapons != null) f.Person.Weapons.DamageScale *= harder;
            }
            Log.Info(LogPrefix + f.Entry.Id + " for level " + level + ", tier " + tier + ": health " + Mathf.RoundToInt(before) + " becomes " + Mathf.RoundToInt(h.MaxHealth) + ", about "
                + Mathf.RoundToInt(BossShowRules.Seconds(f.Entry, h.MaxHealth, h.Armor, level)) + " s of ordinary shooting, damage x" + harder.ToString("0.00") + ".");
        }

        /// <summary>How much harder the bosses of the Underheart hit at the player's level (UnderBossFight asks for every hit).</summary>
        public static float UnderDamage
        {
            get { return Instance != null ? BossShowRules.DamageFactor(GearScore.PlayerLevel, 1f) : 1f; }
        }
    }
}
