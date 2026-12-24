using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Setting a mark off without a gun: the off hand special, the other hand after a swap, a power or the pet. Two families
    /// make one of the six Fusions, one family makes the Overtone. This is the one door for all of them, and BattleHooks.SetOff
    /// tells the Strains, the pet and the hints about it.
    /// </summary>
    public sealed partial class ResonanceSystem
    {
        private struct PowerMark
        {
            public string Spell;
            public float At;
        }

        private static readonly Dictionary<int, PowerMark> PowerMarks = new Dictionary<int, PowerMark>(32);

        /// <summary>Marks a power set itself are not set off by the same cast.</summary>
        private const float SameCast = 1.6f;

        internal static void ResetBattle() { PowerMarks.Clear(); }

        /// <summary>
        /// What the Resonator's core makes of every mark that goes off: 1 to level 5, 1.1 from 6, 1.2 at 10. It is counted once,
        /// where the damage lands: in the splash of a burst, in every hit of a Fusion (MarkFusionSystem.Hurt), in the extra blow of
        /// SetOff and in the hit of a gun that sets a mark off. The numbers handed around before that never hold it.
        /// </summary>
        public static float MarkPower { get { return ResonatorRules.MarkPower(HearthCore.Level()); } }

        /// <summary>
        /// Sets off the mark on an enemy with a family. hit is what the blow was worth, source who did it. False when there is no
        /// mark. The caller asks GauntletMarks.MaySetOff first when the player himself does it.
        /// </summary>
        public static bool SetOff(CharacterBase target, WarFamily by, float hit, GameObject source, BattleSource how)
        {
            if (target == null || target.IsDead || target.Health == null) return false;
            ResonanceState s = StateOf(target);
            WarFamily mark;
            if (s == ResonanceState.None || !MarkFusionRules.FamilyOf(s, out mark)) return false;
            GauntletMarks.Used(target, how);
            bool boss = IsBossLike(target);
            float worth = Mathf.Clamp(hit * 2f, MarkFusionRules.MinBase, MarkFusionRules.MaxBase);
            Vector3 from = source != null ? source.transform.position : Game.PlayerPosition, way = target.transform.position - from;
            _bursts++;
            if (!MarkFusionSystem.Fire(target, s, by, worth, source))
            {
                // Another Fusion still runs on this enemy: then it is a plain burst of the mark.
                ClearMark(target);
                BurstAt(target, s, worth, 1f, source);
            }
            if (!target.IsDead)
            {
                float ring = mark == by ? LootGauntlets.OvertoneWorth(by) : 1f;
                Vector3 chest = target.ChestPosition;
                DamageInfo more = DamageInfo.Make(MarkRules.SetOffDamage(hit, boss, mark == by) * Abilities.PowerScale * MarkPower * ring, chest, way, source, DamageType.Power);
                more.Force = boss ? 0f : 4f;
                more.Poise = boss ? 0f : 45f;
                more.HasFamily = true;
                more.Family = by;
                target.Health.TakeDamage(more);
                // The trait Overtone: the crystal rings a second time, and one sees it.
                if (ring > 1f) BattleFx.Impact(chest, way, by, boss ? 1.7f : 1.2f);
            }
            if (how != BattleSource.Pet)
            {
                CombatDirector.HitStop(0.07f);
                if (Game.Cam != null) Game.Cam.Shake(0.26f);
                Pad.Rumble(0.7f, 0.8f, 0.16f);
                MoveBook.Used("battle.setoff");
            }
            CombatDirector.MarkCombat();
            Gauntlets.Save.Fusions++;
            // A Fusion (two different crystals) on an elite, a captain or a boss is a big move: one short slow moment.
            if (mark != by && CombatDirector.Ranked(target) && !(Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects)) CombatDirector.BigMoment();
            BattleHooks.RaiseSetOff(target, mark, by, how);
            return true;
        }

        /// <summary>
        /// A power meets an enemy that already carries the player's mark: it sets it off with its own family instead of writing
        /// over it. The hits of one and the same cast only keep their mark fresh.
        /// </summary>
        private static bool PowerSetsOff(CharacterBase c, string spellId, ResonanceState mine)
        {
            WarFamily family;
            if (c == null || mine == ResonanceState.None || !MarkFusionRules.FamilyOf(mine, out family)) return false;
            int id = c.GetInstanceID();
            PowerMark last;
            bool own = PowerMarks.TryGetValue(id, out last) && last.Spell == spellId && Time.time - last.At < SameCast;
            ResonanceState now = StateOf(c);
            if (!own && now != ResonanceState.None && GauntletMarks.MaySetOff(c) && SetOff(c, family, 45f, Game.Player != null ? Game.Player.gameObject : null, BattleSource.Power))
            {
                PowerMarks[id] = new PowerMark { Spell = spellId, At = Time.time };
                return true;
            }
            // Spent, or another family's mark that has to wait a moment: the power hurts, but it does not mark.
            if (own && now == ResonanceState.None) return true;
            PowerMarks[id] = new PowerMark { Spell = spellId, At = Time.time };
            if (PowerMarks.Count > 200) PowerMarks.Clear();
            return false;
        }
    }
}
