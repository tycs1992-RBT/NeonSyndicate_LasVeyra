using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class LootArmory
    {
        /// <summary>Cards use the live crystal definition, rather than inert legacy magazine and pellet figures.</summary>
        public static CardStats ConvertedStats04F(WeaponDef d)
        {
            CrystalBehavior b = WeaponController.BehaviorOf(d);
            CrystalProfile p = CrystalFocusDb.Get(b);
            if (d == null || p == null) return new CardStats();
            bool beam = b == CrystalBehavior.PrismThread;
            float interval = beam ? CrystalFocusDb.BeamTick : Mathf.Max(0.04f, d.Interval);
            float primary = beam ? d.ShotDamage / interval : d.ShotDamage;
            float pull = d.ShotDamage * (b == CrystalBehavior.MirageChoir ? p.Count : Mathf.Max(1, d.Pellets));
            float shots = Mathf.Round(1f / Mathf.Max(0.001f, d.HeatPerShot));
            float vent = GunPartRules.ReloadSeconds(d, b, 1f);
            return new CardStats
            {
                Valid = true, Heat = true, Focus = true, Beam = beam,
                Damage = beam ? primary : pull, Dps = pull / interval,
                SustainedDps = shots * pull / (shots * interval + vent),
                Rate = beam ? 0f : 60f / interval,
                Mag = beam ? shots * interval : shots,
                Reload = vent, Accuracy = 100f / (1f + 2f * d.SpreadAim),
                Range = d.Range, Crit = d.CritChance * 100f
            };
        }
    }
}
