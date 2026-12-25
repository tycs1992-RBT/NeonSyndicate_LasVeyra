using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Storm cannon: a tap is a small bolt, a full charge a thick one that jumps to three more enemies.</summary>
    public sealed partial class ArmWeapons
    {
        private float _charge;

        private void PressStorm(PlayerController p)
        {
            Begin(Move.Charge, p, CameraYaw(p));
            _charge = 0f;
        }

        /// <summary>The fullest charge his crystal energy pays for.</summary>
        private float Affordable()
        {
            if (_free || RelicMods.FarFree || Game.Abilities == null) return 1f;
            float energy = Game.Abilities.Energy / Mathf.Max(0.05f, SkillMods.PowerCost * LootGauntlets.FarCost(_kind)), least = ArmRules.Cost(ArmKind.Storm, 0f, false);
            return Mathf.Clamp01((energy - least) / (ArmRules.Cost(ArmKind.Storm, 1f, false) - least));
        }

        private static float CameraYaw(PlayerController p) { return Game.Cam != null ? Game.Cam.Yaw : p.Yaw; }

        private void TickCharge(PlayerController p, LookArms look, float dt)
        {
            _wantYaw = GiftYaw(p);
            if (!_letGo) _charge = Mathf.Min(ArmRules.Charge(_t * LootGauntlets.ChargeSpeed(_kind)), Mathf.Max(0f, Affordable()));
            Brake(p, 0.45f, dt);
            Vector3 muzzle = look != null ? look.Muzzle : p.ChestPosition + p.transform.forward * 0.6f;
            if (look != null) look.Charge = _charge;
            ArmSounds.Charging(!_letGo && _t > ArmRules.ChargeFrom, muzzle);
            if (_charge > 0.98f && !_struck)
            {
                // Full: a clear beat in light, sound and hands, so nobody has to count.
                _struck = true;
                if (look != null) look.Kick(0.6f);
                ArmSounds.Play(ArmSounds.Clip.Tick, muzzle, 0.9f, 1.3f);
                Pad.Rumble(0.2f, 0.7f, 0.10f);
            }
            bool grown = look == null || look.Growth > 0.85f;
            // Held for too long it goes off by itself (the hum of the charge is five seconds long).
            if ((_letGo && grown && _t > 0.14f) || _t > 4.8f) Shoot(p, look, muzzle);
        }

        private void Shoot(PlayerController p, LookArms look, Vector3 muzzle)
        {
            ArmSounds.Charging(false, muzzle);
            float charge = _charge;
            PayFar(ArmRules.Cost(ArmKind.Storm, charge, false));
            Cool(_kind, ArmRules.Cooldown(ArmKind.Storm, charge));
            _move = Move.Shot;
            _t = 0f;
            if (look != null) { look.Charge = 0f; look.Kick(1f); }
            _hit.Clear();
            Vector3 eye = Game.Cam != null ? Game.Cam.transform.position : p.ChestPosition, way = (p.AimPoint - p.ChestPosition).normalized;
            Vector3 look3 = Game.Cam != null ? Game.Cam.transform.forward : way;
            CharacterBase target = InSight(p, eye, look3, charge > 0.3f ? 9f : 7f);
            Vector3 end = target != null ? target.ChestPosition : Scenery(p, way, charge);
            BattleHooks.RaiseSwung(_kind, GauntletHit.Far, end, 0.7f);
            float thick = Mathf.Lerp(0.20f, 0.46f, charge);
            LookArmFx.Strike(muzzle, end, thick, Mathf.Lerp(0.32f, 0.52f, charge));
            LookArmFx.Strike(muzzle, end, thick * 0.4f, Mathf.Lerp(0.16f, 0.50f, charge));
            BattleFx.FarShot(1, muzzle, end, 0f);
            bool split = charge >= 0.98f && LootGauntlets.Named(ArmKind.Storm);
            if (target != null)
            {
                Hit(p, target, _kind, ArmRules.BoltDamage(charge), target.ChestPosition - muzzle, DamageType.Power, 25f + 70f * charge);
                _hit.Add(target);
                if (split) SplitBolts(p, muzzle, end, target);
                Jump(p, target, charge);
            }
            else
            {
                if (split) SplitBolts(p, muzzle, end, null);
                BattleFx.Impact(end, -way, WarFamily.Storm, 0.5f + 0.5f * charge);
            }
            ArmSounds.Play(charge > 0.3f ? ArmSounds.Clip.BigBolt : ArmSounds.Clip.Bolt, muzzle, charge > 0.3f ? 1f : 0.7f, 1.06f - 0.12f * charge, 140f);
            Jolt(0.12f + 0.42f * charge, 0.3f + 0.6f * charge, 0.5f, 0.12f + 0.14f * charge);
            p.AddExternalVelocity(-Flat(way).normalized * (2.6f * charge));
            Alarm(p);
            if (Game.Fx == null) return;
            Game.Fx.Sparks(end, (muzzle - end).normalized * 5f, 10 + (int)(22f * charge));
            if (Calm) return;
            Game.Fx.Flash(muzzle, LookPower.Light("storm"), 1.6f + 3.4f * charge, 7f + 7f * charge, 0.12f);
            Game.Fx.Flash(end, LookPower.Light("storm"), 1.6f + 3f * charge, 7f + 6f * charge, 0.16f);
        }

        /// <summary>The enemy closest to the middle of the screen, with a little help for the aim and never through a wall.</summary>
        private CharacterBase InSight(PlayerController p, Vector3 eye, Vector3 look, float help)
        {
            if (_gift > 0f && Fair(_giftWho) && Seen(p.ChestPosition, _giftWho)) return _giftWho;
            // The fight camera keeps a locked enemy beside the middle of the screen, so whatever he aims goes for that one.
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            if (Fair(locked) && (locked.ChestPosition - p.ChestPosition).magnitude < ArmRules.BoltRange && Seen(p.ChestPosition, locked)) return locked;
            CharacterBase best = null;
            float least = float.MaxValue;
            List<CharacterBase> foes = Foes(p, p.ChestPosition, ArmRules.BoltRange);
            for (int i = 0; i < foes.Count; i++)
            {
                Vector3 to = foes[i].ChestPosition - eye;
                float off = Vector3.Angle(look, to) - Mathf.Atan2(Girth(foes[i]) + 0.15f, Mathf.Max(0.5f, to.magnitude)) * Mathf.Rad2Deg;
                if (off > help || off >= least || Vector3.Dot(foes[i].ChestPosition - p.ChestPosition, look) < 0f || !Seen(p.ChestPosition, foes[i])) continue;
                least = off;
                best = foes[i];
            }
            return best;
        }

        /// <summary>No enemy there: the bolt ends on the first wall, car or thing, and hurts what can break. People in the way are spared.</summary>
        private Vector3 Scenery(PlayerController p, Vector3 way, float charge)
        {
            RaycastHit hit;
            if (!Physics.Raycast(p.ChestPosition + way * 0.5f, way, out hit, ArmRules.BoltRange, Layers.ShootMask, QueryTriggerInteraction.Ignore)) return p.ChestPosition + way * ArmRules.BoltRange;
            float damage = ArmRules.BoltDamage(charge) * Abilities.PowerScale;
            Vehicle car = hit.collider.attachedRigidbody != null ? hit.collider.attachedRigidbody.GetComponent<Vehicle>() : null;
            if (car != null)
            {
                if (car == p.CurrentVehicle) return hit.point;
                car.ApplyDamage(damage, p.gameObject);
                if (charge < 0.5f) return hit.point;
                car.EngineRunning = false;
                StalledEngine stall = car.gameObject.GetComponent<StalledEngine>();
                if (stall == null) stall = car.gameObject.AddComponent<StalledEngine>();
                stall.Remaining = 6f;
                return hit.point;
            }
            if (hit.collider.GetComponentInParent<CharacterBase>() != null || hit.collider.GetComponentInParent<CompanionHitReceiver>() != null) return hit.point;
            IDamageable thing = hit.collider.GetComponentInParent<IDamageable>();
            if (thing != null) thing.TakeDamage(DamageInfo.Make(damage, hit.point, way, p.gameObject, DamageType.Power));
            if (Game.Fx != null && charge > 0.3f && thing == null) Game.Fx.Decal(hit.point, hit.normal, Mats.Scorch, 0.9f);
            return hit.point;
        }

        /// <summary>From enemy to enemy, each jump to the nearest one it has not touched yet.</summary>
        private void Jump(PlayerController p, CharacterBase from, float charge)
        {
            int jumps = ArmRules.Jumps(charge);
            Vector3 at = from.ChestPosition;
            if (jumps > 0) LookPower.Burst(from.transform.position, at, ResonanceState.Stormlit, 0.75f);
            for (int j = 0; j < jumps; j++)
            {
                CharacterBase next = null;
                float least = float.MaxValue;
                List<CharacterBase> foes = Foes(p, at, ArmRules.JumpRange);
                for (int i = 0; i < foes.Count; i++)
                {
                    float far = (foes[i].ChestPosition - at).sqrMagnitude;
                    if (far >= least || _hit.Contains(foes[i]) || !Seen(at, foes[i])) continue;
                    least = far;
                    next = foes[i];
                }
                if (next == null) return;
                Vector3 to = next.ChestPosition;
                LookArmFx.Strike(at, to, 0.13f, 0.34f + 0.06f * j);
                Hit(p, next, _kind, ArmRules.JumpDamage(charge, j), to - at, DamageType.Power, 20f);
                if (Game.Fx != null) Game.Fx.Sparks(to, Vector3.up * 3f, 10);
                _hit.Add(next);
                at = to;
            }
        }
    }
}
