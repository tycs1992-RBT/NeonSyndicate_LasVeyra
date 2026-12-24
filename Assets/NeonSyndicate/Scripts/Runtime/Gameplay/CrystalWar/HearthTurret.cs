using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A ward turret on the home walls (the Spindle Turret gadget's model and firing, larger and permanent). It turns, looks
    /// for enemies, shoots them, and every few seconds leaves a storm mark on its target, so the player's off hand,
    /// swap, power, pet or gun can set off a Resonance Burst on it. It never shoots police, protected people or anyone who is not an enemy.
    /// </summary>
    public sealed class HearthTurret : MonoBehaviour
    {
        private const float Size = 1.75f, MarkEvery = 5f;

        private Transform _head, _muzzle;
        private CharacterBase _target;
        private float _look, _fire, _mark, _sound, _smoke;
        private bool _silent;

        /// <summary>Where attackers aim when they come for the turret.</summary>
        public Vector3 Feet { get { return transform.position; } }

        /// <summary>Builds a turret standing at a point.</summary>
        public static HearthTurret Create(Transform parent, Vector3 at, float yaw)
        {
            GameObject go = new GameObject("Home ward turret");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            HearthTurret t = go.AddComponent<HearthTurret>();
            GameObject model = GadgetModels.Turret(false, LookPower.Light("storm"), out t._head, out t._muzzle);
            model.transform.SetParent(go.transform, false);
            model.transform.localScale = Vector3.one * Size;
            return t;
        }

        /// <summary>A silent turret hangs its head and smokes (shot down, or offline after a lost night).</summary>
        public void SetSilent(bool silent)
        {
            if (_silent == silent) return;
            _silent = silent;
            _target = null;
            if (_head != null) _head.localRotation = silent ? Quaternion.Euler(34f, _head.localEulerAngles.y, 9f) : Quaternion.identity;
        }

        /// <summary>One frame of play. Level: the Watchtower's level. Tier: the city tier.</summary>
        public void Tick(float dt, int level, int tier)
        {
            if (_head == null || _muzzle == null) return;
            if (_silent)
            {
                _smoke -= dt;
                if (_smoke <= 0f && Game.Fx != null)
                {
                    _smoke = 0.9f;
                    Game.Fx.Dust(_head.position, Vector3.up * 0.8f, 0.5f);
                }
                return;
            }
            float range = HearthRules.TowerRange(level);
            if (range <= 0f) return;
            _look -= dt;
            _fire -= dt;
            _mark -= dt;
            _sound -= dt;
            if (_look <= 0f || !Good(_target) || (_target.transform.position - transform.position).sqrMagnitude > range * range)
            {
                _look = 0.35f;
                _target = Nearest(range);
            }
            if (_target == null)
            {
                _head.Rotate(0f, 45f * dt, 0f, Space.World);
                return;
            }
            Vector3 way = _target.ChestPosition - _head.position;
            if (way.sqrMagnitude < 0.01f) return;
            Quaternion want = Quaternion.LookRotation(way);
            _head.rotation = Quaternion.RotateTowards(_head.rotation, want, 300f * dt);
            if (_fire > 0f || Quaternion.Angle(_head.rotation, want) > 14f) return;
            _fire = HearthRules.TowerInterval;
            Shoot(HearthRules.TowerDamage(level, tier));
        }

        private void Shoot(float damage)
        {
            Vector3 from = _muzzle.position, to = _target.ChestPosition + Random.insideUnitSphere * 0.15f;
            if (!Clear(from, to))
            {
                _look = 0f;
                return;
            }
            // No source: enemies keep to their own goal instead of climbing after a turret they cannot reach.
            DamageInfo info = DamageInfo.Make(damage, to, to - from, null, DamageType.Bullet);
            info.Poise = 4f;
            info.Force = 0.8f;
            _target.Health.TakeDamage(info);
            if (Game.Fx != null)
            {
                Game.Fx.Muzzle(from, (to - from).normalized, 0.6f);
                Game.Fx.Tracer(from, to);
            }
            if (_sound <= 0f)
            {
                _sound = 0.12f;
                GadgetSounds.Play(GadgetSounds.Clip.TurretShot, from, 0.4f, Random.Range(0.86f, 0.96f), 1f);
            }
            if (_mark > 0f || _target == null || _target.IsDead) return;
            _mark = MarkEvery;
            ResonanceSystem.Prime(_target, ResonanceState.Stormlit);
        }

        private CharacterBase Nearest(float range)
        {
            Vector3 from = _muzzle.position;
            CharacterBase best = null;
            float near = range * range;
            List<NpcController> people = NpcController.All;
            for (int i = 0; i < people.Count; i++)
            {
                NpcController n = people[i];
                if (n == null || n.InVehicle || !n.IsHostileToPlayer || n.Role == NpcRole.Police || n.Role == NpcRole.Swat || !Good(n)) continue;
                float d = (n.transform.position - from).sqrMagnitude;
                if (d < near && Clear(from, n.ChestPosition)) { near = d; best = n; }
            }
            List<Creature> beasts = Creature.All;
            for (int i = 0; i < beasts.Count; i++)
            {
                Creature c = beasts[i];
                // Calm animals outside are left alone: only those that hunt somebody are enemies.
                if (c == null || !c.Targetable || c.Mode != CreatureMode.Hunt || !Good(c)) continue;
                float d = (c.transform.position - from).sqrMagnitude;
                if (d < near && Clear(from, c.ChestPosition)) { near = d; best = c; }
            }
            return best;
        }

        private static bool Good(CharacterBase c)
        {
            return c != null && !c.IsDead && !c.NeverHarmed && c.Health != null && c.Health.IsAlive;
        }

        private static bool Clear(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from, to, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }
    }
}
