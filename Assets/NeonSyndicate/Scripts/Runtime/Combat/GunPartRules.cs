using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the seven parts of one gun change together (1 is no change).</summary>
    public struct GunPartTotals
    {
        /// <summary>Times the spread from the hip and while aiming.</summary>
        public float Hip, Aim;
        /// <summary>Times the kick of the view.</summary>
        public float Kick;
        /// <summary>Times the length of a reload.</summary>
        public float Reload;
        /// <summary>Times the reach of a shot.</summary>
        public float Range;
        /// <summary>Times the shots before the gun overheats.</summary>
        public float Cells;
    }

    /// <summary>
    /// The seven parts of a loot gun on the live crystal guns (engine-free, tested offline). Damage, fire rate, handling,
    /// criticals and elements of the parts were always part of the rolled gun; spread, kick, reload, reach and the beam's
    /// cells got lost when every gun became a crystal gun and come back here. The maker keeps its own tables (GunFeelRules),
    /// so nothing counts twice.
    /// </summary>
    public static class GunPartRules
    {
        /// <summary>The shortest reload, in seconds.</summary>
        public const float ShortestReload = 0.45f;
        /// <summary>A rocket frame's blast and flight against a grenade frame's.</summary>
        public const float RocketRadius = 1.18f, RocketSpeed = 1.3f;

        /// <summary>The parts of a gun together, each number inside sensible limits.</summary>
        public static GunPartTotals Of(LootGun g)
        {
            GunPartTotals t = new GunPartTotals { Hip = 1f, Aim = 1f, Kick = 1f, Reload = 1f, Range = 1f, Cells = 1f };
            if (g == null || g.Parts == null) return t;
            for (int p = 0; p < LootGenerator.PartCount && p < g.Parts.Length; p++)
            {
                LootMod m = LootGenerator.PartMod(p, g.Parts[p]);
                t.Hip *= m.Hip;
                t.Aim *= m.Aim;
                t.Kick *= m.Recoil;
                t.Reload *= m.Reload;
                t.Range *= m.Range;
                t.Cells *= m.Clip;
            }
            t.Hip = Mathf.Clamp(t.Hip, 0.7f, 1.2f);
            t.Aim = Mathf.Clamp(t.Aim, 0.5f, 1.2f);
            t.Kick = Mathf.Clamp(t.Kick, 0.5f, 1.25f);
            t.Reload = Mathf.Clamp(t.Reload, 0.65f, 1.35f);
            t.Range = Mathf.Clamp(t.Range, 1f, 1.4f);
            return t;
        }

        private static LootGun Ordinary(WeaponDef d) { return d != null && GunActionRules.Of(d) != GunAction.None ? d.Loot : null; }

        /// <summary>Times the spread of the gun in hand (aiming is never helped less than the hip).</summary>
        public static float Spread(WeaponDef d, bool aiming)
        {
            LootGun g = Ordinary(d);
            if (g == null) return 1f;
            GunPartTotals t = Of(g);
            return aiming ? Mathf.Min(t.Hip, t.Aim) : t.Hip;
        }

        /// <summary>Times the kick of the gun in hand.</summary>
        public static float Kick(WeaponDef d)
        {
            LootGun g = Ordinary(d);
            return g != null ? Of(g).Kick : 1f;
        }

        /// <summary>Times the reach of the gun.</summary>
        public static float Range(LootGun g) { return g != null ? Of(g).Range : 1f; }

        /// <summary>
        /// Shots before an overheat: the magazine a gun rolled. A crystal caster rolls none, so its magazine part and the desert
        /// maker's big cells stretch the beam instead. One named gun has a number of its own.
        /// </summary>
        public static float Shots(LootGun g, GunAction a, int magazine)
        {
            if (g == null) return magazine;
            float shots = magazine;
            if (a == GunAction.Beam) shots *= Mathf.Clamp(Of(g).Cells * (g.Maker == LootMaker.Dunehold ? 1.3f : g.Maker == LootMaker.Brassjaw ? 0.9f : 1f), 0.8f, 1.9f);
            return Mathf.Max(shots, GunUniqueRules.LeastShots(g.Unique));
        }

        /// <summary>Seconds of a reload with this gun: its kind, its maker, its parts, and shorter for a cool gun.</summary>
        public static float ReloadSeconds(WeaponDef d, CrystalBehavior b, float heat)
        {
            LootGun g = Ordinary(d);
            float s = GunReloadRules.Seconds(b, GunFeelRules.MakerOf(d), heat);
            if (g == null) return s;
            return Mathf.Clamp(s * Of(g).Reload, ShortestReload, GunReloadRules.LongestReload - GunReloadRules.MissCost);
        }

        /// <summary>Times the speed of a launcher's orb: a rocket frame throws it faster.</summary>
        public static float OrbSpeed(WeaponDef d)
        {
            LootGun g = Ordinary(d);
            return g != null && LootGenerator.IsRocket(g) ? RocketSpeed : 1f;
        }

        /// <summary>Times the reach of a launcher's blast: rocket frames and one named gun.</summary>
        public static float OrbRadius(WeaponDef d)
        {
            LootGun g = Ordinary(d);
            if (g == null) return 1f;
            return Mathf.Min(1.5f, (LootGenerator.IsRocket(g) ? RocketRadius : 1f) * GunUniqueRules.BlastReach(g.Unique));
        }
    }
}
