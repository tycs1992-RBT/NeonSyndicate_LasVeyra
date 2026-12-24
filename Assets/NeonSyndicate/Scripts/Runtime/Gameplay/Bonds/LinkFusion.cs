using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one place where the pet's Link Strike asks for the fusion of two crystal families (the fusions themselves belong
    /// to <see cref="MarkFusionSystem"/>), and the two coloured burst of the moment when Malik and the pet strike together.
    /// </summary>
    public static class LinkFusion
    {
        /// <summary>
        /// Fires the fusion of the mark on the target with another family. The base damage is the pet's own hit; source is
        /// the pet's body (the damage is credited to the player). False when nothing fired (the pet's own hit still counts).
        /// </summary>
        public static bool Fire(CharacterBase target, ResonanceState mark, WarFamily other, float baseDamage, GameObject source)
        {
            return MarkFusionSystem.Fire(target, mark, other, baseDamage, source);
        }

        /// <summary>A burst in the colours of two families at one spot (the strike together uses it).</summary>
        public static void Show(Vector3 feet, Vector3 at, WarFamily a, WarFamily b, float size)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            PlayerController pl = Game.Player;
            Vector3 side = pl != null ? MathUtil.Flat(at - pl.transform.position) : Vector3.forward;
            side = side.sqrMagnitude > 0.01f ? new Vector3(side.z, 0f, -side.x).normalized * (0.55f * size) : Vector3.right * (0.55f * size);
            // Two bursts side by side: each brings a small lamp of its own colour. Two full ones made one white ball at night.
            LookPower.Burst(feet - side, at, PetHeartRules.MarkOf(a), size, 3f);
            LookPower.Burst(feet + side, at, PetHeartRules.MarkOf(b), size, 3f);
            if (Game.Fx == null) return;
            Color ca = PetHeartRules.Crystal(a), cb = PetHeartRules.Crystal(b);
            int bits = calm ? 8 : 20;
            Game.Fx.CrystalBurst(at - side * 0.4f, ca, bits, 0.9f * size);
            Game.Fx.CrystalBurst(at + side * 0.4f, cb, bits, 0.9f * size);
            // The bursts bring their own light; without them (the old look, reduced effects) two short flashes show both colours.
            if (LookMats.On && !calm) return;
            Game.Fx.Flash(at - side, ca, calm ? 2f : 4.5f, 9f * size, 0.28f);
            Game.Fx.Flash(at + side, cb, calm ? 2f : 4.5f, 9f * size, 0.28f);
        }

        /// <summary>
        /// One hit of the pet's side on an enemy, credited to the player. False for anyone who must not be hurt: only living
        /// enemies of the player count, never children, protected people, allies or the player.
        /// </summary>
        public static bool Hit(CharacterBase c, Vector3 from, float amount, GameObject source, float poise) { return Hit(c, from, amount, source, poise, false, WarFamily.Ember); }

        /// <summary>The same with the crystal family of the pet: wards and balance answer to it.</summary>
        public static bool Hit(CharacterBase c, Vector3 from, float amount, GameObject source, float poise, WarFamily family) { return Hit(c, from, amount, source, poise, true, family); }

        private static bool Hit(CharacterBase c, Vector3 from, float amount, GameObject source, float poise, bool hasFamily, WarFamily family)
        {
            if (c == null || c.NeverHarmed || c.Health == null || amount <= 0f || source == null || !BondSystem.IsHostileTarget(c)) return false;
            Vector3 at = c.ChestPosition;
            Vector3 dir = at - from;
            DamageInfo info = DamageInfo.Make(amount, at, dir.sqrMagnitude > 0.01f ? dir : Vector3.up, source, DamageType.Power);
            info.Origin = DamageOrigin.Companion;
            info.HasFamily = hasFamily;
            info.Family = family;
            // Bosses take the damage and nothing else: a pet never staggers them.
            info.Poise = ResonanceSystem.IsBossLike(c) ? 0f : poise;
            info.Force = 3f;
            c.Health.TakeDamage(info);
            return true;
        }
    }
}
