using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Stands between a crystal fighter and every hit: a ward that has to break first, the wheel of the four families, how
    /// little bullets are worth against crystal, and the striker who parries when the same light hit comes again and again.
    /// It wraps the filter that was there before.
    /// </summary>
    public sealed class CrewWard : IDamageFilter
    {
        public readonly NpcController Owner;
        public readonly IDamageFilter Inner;
        private WardLook _look;
        private float _pool, _full;
        private int _row;
        private float _rowAt;

        /// <summary>True while the ward stands.</summary>
        public bool Up { get { return _pool > 0f; } }
        /// <summary>How much of the ward is left, 0 to 1.</summary>
        public float Share { get { return _full > 0f ? Mathf.Clamp01(_pool / _full) : 0f; } }

        private CrewWard(NpcController owner, IDamageFilter inner)
        {
            Owner = owner;
            Inner = inner;
        }

        /// <summary>Puts the filter on a fighter once.</summary>
        public static CrewWard Attach(NpcController n)
        {
            CrewWard have = n.Health.Filter as CrewWard;
            if (have != null) return have;
            CrewWard made = new CrewWard(n, n.Health.Filter);
            n.Health.Filter = made;
            return made;
        }

        /// <summary>Raises the ward, or fills it up again.</summary>
        public void Raise(float pool)
        {
            if (Owner == null || Owner.IsDead) return;
            _full = Mathf.Max(1f, pool);
            _pool = _full;
            if (_look == null) _look = BattleFx.Ward(Owner, Owner.CrewFamily);
            if (_look != null) _look.Set(1f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, Owner.CrewFamily, Owner.ChestPosition, 0.7f, 1f);
        }

        /// <summary>Takes the ward away without a sound (the fighter died or left).</summary>
        public void Drop()
        {
            _pool = 0f;
            if (_look != null) _look.Remove();
            _look = null;
        }

        public bool FilterDamage(ref DamageInfo info)
        {
            if (Inner != null && !Inner.FilterDamage(ref info)) return false;
            if (Owner == null || info.Type == DamageType.Fall || info.Type == DamageType.Vehicle || info.Amount <= 0f) return true;
            WarFamily mine;
            bool has = HitFamily.Of(info, out mine), bullet = info.Type == DamageType.Bullet;
            // Wheelbreaker: his crystal is never the weak one against this ward; it counts as a plain hit then.
            if (has && info.FromPlayer && LootGauntlets.NeverWeak(mine) && GauntletRules.Beats(Owner.CrewFamily) == mine) has = false;
            bool finisher = (info.Flags & DamageFlags.Riposte) != 0;
            if (Owner.InClash) return false;
            if (info.FromPlayer && info.Type == DamageType.Melee && Owner.ClashWaits && Game.Player.Combat != null && Game.Player.Combat.MeetsClash && CrewBattle.TryClash(Owner, Game.Player.Combat.Charged)) return false;
            if (Up)
            {
                float off = CrewRules.OnWard(info.Amount, bullet, has, mine, Owner.CrewFamily) * (finisher ? 3f : 1f);
                _pool -= off;
                if (_pool > 0f)
                {
                    if (_look != null)
                    {
                        _look.Hit(info.Point);
                        _look.Set(Share);
                    }
                    BattleSounds.Play(BattleSounds.Clip.WardHit, Owner.CrewFamily, info.Point, bullet ? 0.25f : 0.6f, 0.9f + 0.3f * Share);
                    if (info.FromPlayer) MoveBook.Teach("answer.ward");
                    return false;
                }
                Break(info);
                return false;
            }
            if (info.FromPlayer && Parries(info)) return false;
            info.Amount *= CrewRules.OnCrystal(bullet, has, mine, Owner.CrewFamily);
            info.Poise *= CrewRules.OnBalance(has, mine, Owner.CrewFamily);
            return true;
        }

        private void Break(DamageInfo info)
        {
            _pool = 0f;
            if (_look != null) _look.Break();
            _look = null;
            BattleSounds.Play(BattleSounds.Clip.WardBreak, Owner.CrewFamily, Owner.ChestPosition, 0.9f, 1f);
            Owner.WardBroke();
            if (!info.FromPlayer) return;
            CombatDirector.HitStop(0.07f);
            if (Game.Cam != null) Game.Cam.Shake(0.2f);
            Pad.Rumble(0.5f, 0.7f, 0.14f);
            if (Game.Hud != null) Game.Hud.CombatText("WARD BROKEN", LookPower.Light(LookPowerName(Owner.CrewFamily)));
            MoveBook.Used("answer.ward");
        }

        private static string LookPowerName(WarFamily f) { return f == WarFamily.Ember ? "ember" : f == WarFamily.Storm ? "storm" : f == WarFamily.Void ? "void" : "glass"; }

        /// <summary>The same light hit too often in a row: a striker who has his hands free and sees it coming turns it aside.</summary>
        private bool Parries(DamageInfo info)
        {
            PlayerCombat c = Game.Player.Combat;
            bool light = info.Type == DamageType.Melee && c != null && c.GauntletMove && c.PlainLight;
            if (!light || Time.time - _rowAt > CrewRules.LazyGap) _row = 0;
            _rowAt = Time.time;
            if (!light) return false;
            _row++;
            if (_row < CrewRules.LazyAfter(Owner.CrewRank) || !Owner.CanTurnAside(info.Direction)) return false;
            _row = 0;
            Owner.TurnAside(Game.Player);
            return true;
        }
    }

    /// <summary>The crystal family of a hit, read from what dealt it.</summary>
    public static class HitFamily
    {
        /// <summary>False when the hit has no family (a plain round, a fall, a car).</summary>
        public static bool Of(DamageInfo info, out WarFamily f)
        {
            f = WarFamily.Ember;
            if (info.HasFamily)
            {
                f = info.Family;
                return true;
            }
            if (info.Element != Element.None) return MarkFusionRules.FamilyOf(info.Element, out f);
            if (!info.FromPlayer) return false;
            if (info.Type == DamageType.Fire) return true;
            return info.Type == DamageType.Power && Abilities.LastFamily(out f);
        }
    }
}
