using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The live side of GunActionRules: how far, how hot and how hard an ordinary gun shoots, and the shotgun's cloud of
    /// shards. The six signature foci keep the heat and the reach of their own tables.
    /// </summary>
    public sealed partial class WeaponController
    {
        private int _gaClouds;

        /// <summary>Metres a shot reaches.</summary>
        private static float GunReach(WeaponDef d, CrystalProfile p)
        {
            return GunActionRules.Of(d) != GunAction.None ? d.Range : p.Range;
        }

        /// <summary>Heat of one shot; charged is the stronger shot of the same gun.</summary>
        private static float GunHeat(WeaponDef d, CrystalProfile p, bool charged)
        {
            if (p == null) return 0f;
            if (GunActionRules.Of(d) == GunAction.None) return charged ? p.ChargedHeat : p.Heat;
            return d.HeatPerShot * (charged ? 2.2f : 1f);
        }

        /// <summary>Times the damage of the player's shot: bosses take less, the signature foci give more.</summary>
        private static float GunShare(CrystalShotSpec spec, CharacterBase body)
        {
            float k = spec != null && spec.FocusUid04N != 0 ? GunActionRules.SignatureScale : 1f;
            return body != null && ResonanceSystem.IsBossLike(body) ? k * GunActionRules.BossShare : k;
        }

        /// <summary>One press of a shotgun: a cloud of shards as a single shot (one critical roll, one element roll), admitted whole or refused.</summary>
        private bool ScatterShot(WeaponDef d, CrystalProfile p, Vector3 target)
        {
            if (_crHeat == null) return false;
            if (!_crHeat.CanFire(CrystalKey(d)))
            {
                CrystalDeny("Overheated");
                _cooldown = 0.2f;
                return false;
            }
            Vector3 muzzle = MuzzlePosition;
            if (!CrystalLegalOrigin(muzzle, ShardRadius))
            {
                CrystalDeny("Blocked");
                _cooldown = 0.2f;
                return false;
            }
            int count = Mathf.Clamp(d.Pellets, 1, 9);
            if (!CrystalShots.CanAdmit(count))
            {
                CrystalShots.CountRefused();
                CrystalRefused();
                _cooldown = 0.2f;
                return false;
            }
            Vector3 aim = GunShotDir(CrystalBehavior.Shardwake, muzzle, target);
            if (!CrystalChargeReady(CrystalBehavior.Shardwake, false, target)) return false;
            CrystalShotSpec spec = CrystalShots.NewSpec(this, CrystalBehavior.Shardwake, d);
            if (spec == null) return false;
            spec.Secondary = d.ShotDamage;
            spec.Crit = CrystalCritRoll(d);
            // The cloud opens with the gun's own spread: a maker with a wide hip throws a wider cloud.
            float cone = GunActionRules.ScatterCone * Mathf.Lerp(0.85f, 1.35f, Mathf.InverseLerp(0.4f, 3f, _gfAsked));
            Vector3 right = Vector3.Cross(Vector3.up, aim);
            right = right.sqrMagnitude < 1e-4f ? transform.right : right.normalized;
            Vector3 up = Vector3.Cross(aim, right);
            float open = Mathf.Tan(cone * Mathf.Deg2Rad), reach = GunReach(d, p);
            int launched = 0;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = GunActionRules.Cloud(i, count, _gaClouds) * open;
                Vector3 dir = (aim + right * at.x + up * at.y).normalized;
                if (CrystalShots.Launch(spec, CrystalShotKind.FanShard, muzzle, dir * p.Speed, ShardRadius, 0f, reach, reach / p.Speed + 0.25f, null)) launched++;
            }
            _gaClouds++;
            if (launched == 0)
            {
                CrystalShots.DiscardSpec(spec);
                CrystalRefused();
                return false;
            }
            _cooldown = d.Interval;
            CrystalAfterShot(d, CrystalBehavior.Shardwake, muzzle, aim, GunHeat(d, p, false), target, 80f);
            return true;
        }
    }
}
