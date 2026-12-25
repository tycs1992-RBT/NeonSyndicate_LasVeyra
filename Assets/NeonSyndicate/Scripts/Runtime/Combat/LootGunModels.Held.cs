using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The gun a fighter really holds: the maker's own shape, not one crystal shape for all of them.</summary>
    public static partial class LootGunModels
    {
        /// <summary>
        /// The maker's own gun for the hand: every loot gun, and every story or shop gun in the look of its maker (StoryLook).
        /// Its rig lights the heart while a shot charges, throws the loose pieces apart when it fires and burns red when it runs
        /// too hot. Null for the six named foci, which have shapes of their own, and when the look or its shader is missing: the
        /// caller then takes the crystal shape of the way it fires.
        /// </summary>
        public static GameObject CreateHeld(WeaponId id, LootGun loot, CrystalBehavior b, string name, Transform parent, out Transform muzzle)
        {
            muzzle = null;
            LootGun g = loot ?? StoryLook(id);
            if (g == null || CrystalFocusDb.BehaviorOfUnique(g.Unique) != CrystalBehavior.None || LookMaterial(g) == null) return null;
            Built made;
            GameObject go = Assemble(g, name, parent, out muzzle, out made);
            LookGunRig rig = go.AddComponent<LookGunRig>();
            rig.Behavior = b;
            if (made.Source != null || made.Far != null) rig.Levels(made.Mesh, () => FarOf(made));
            // The first gun seen builds the crystal sound bank (synthesis), so the first shot never stalls on it.
            CrystalSounds.Prewarm();
            return go;
        }
    }
}
