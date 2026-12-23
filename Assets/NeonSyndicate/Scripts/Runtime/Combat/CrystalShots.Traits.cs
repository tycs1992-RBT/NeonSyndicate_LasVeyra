using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The two moments of a flying shard that a gun trait may change: it met a wall, or it struck a body. The decision is the
    /// weapon's (WeaponController.GunTraits.Paths); here the shard only gets its new charge.
    /// </summary>
    public sealed partial class CrystalShots
    {
        /// <summary>A shard of the player's gun met a wall. True: it broke through and flies on.</summary>
        private static bool TraitWall(CrystalShot s, WeaponController owner, CrystalCastHit c, Vector3 dir)
        {
            return s.OwnerIsPlayer && s.Spec != null && s.Kind != CrystalShotKind.ChoirShard && owner.GunTraitWall(s, c, dir);
        }

        /// <summary>A shard of the player's gun struck a body. True: it goes on behind it.</summary>
        private static bool TraitThrough(CrystalShot s, WeaponController owner, CrystalCastHit c, float amount)
        {
            return s.OwnerIsPlayer && s.Spec != null && s.Kind != CrystalShotKind.ChoirShard && owner.GunTraitThrough(s, c, amount);
        }

        /// <summary>Gives a flying shard another charge; the old one goes back to the pool when nobody else uses it.</summary>
        internal static void Rearm(CrystalShot s, CrystalShotSpec next)
        {
            if (s == null || next == null || Instance == null) return;
            CrystalShotSpec old = s.Spec;
            s.Spec = next;
            next.Refs++;
            if (old == null) return;
            old.Refs--;
            if (old.Refs > 0) return;
            old.Reset();
            Instance._freeSpecs.Push(old);
        }
    }
}
