using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A wild animal that gives up: it stops fighting, lands if it flies, goes down in front and looks at the player. While
    /// it kneels it hurts nobody and counts as no enemy. BondSystem.Taming decides when it kneels, and lets it run off or
    /// turns it into a companion.
    /// </summary>
    public sealed partial class Creature
    {
        private bool _kneeling, _kneelHeld;
        private float _kneelSince, _kneelGuardUntil;

        /// <summary>True while it kneels.</summary>
        public bool Kneeling { get { return _kneeling && !_dead; } }

        /// <summary>True once it kneels on the ground (a flyer has landed).</summary>
        public bool KneelSettled { get { return Kneeling && !_flying && Time.time - _kneelSince > 0.35f; } }

        /// <summary>True while no hit reaches it: the first second after it gave up, and while it is being fed.</summary>
        private bool KneelGuard { get { return _kneeling && (_kneelHeld || Time.time < _kneelGuardUntil); } }

        /// <summary>It gives up. False when it cannot (dead, not built yet, already kneeling).</summary>
        public bool StartKneel()
        {
            if (_dead || !Ready || _kneeling) return false;
            CancelAttack();
            SetMode(CreatureMode.Idle);
            _kneeling = true;
            _kneelHeld = false;
            _kneelSince = Time.time;
            _kneelGuardUntil = Time.time + 1.2f;
            _staggerUntil = 0f;
            if (Health != null) Health.Burning = 0f;
            if (_flying) ForceLanding(false);
            return true;
        }

        /// <summary>Nothing hurts it while the player feeds it.</summary>
        public void HoldKneel(bool on)
        {
            _kneelHeld = on;
            if (!on) _kneelGuardUntil = Mathf.Max(_kneelGuardUntil, Time.time + 0.4f);
        }

        /// <summary>It stands up again and runs (or flies) away from a point.</summary>
        public void EndKneel(Vector3 from, float seconds)
        {
            if (!_kneeling) return;
            _kneeling = false;
            _kneelHeld = false;
            if (!_dead) BackOff(from, seconds);
        }

        /// <summary>It turns away from a fight and runs.</summary>
        public void BackOff(Vector3 from, float seconds)
        {
            if (_dead || !Ready) return;
            Flee(from, seconds);
        }

        /// <summary>One frame of kneeling. True when it kneels: then nothing else thinks or moves for it.</summary>
        private bool KneelUpdate(float dt)
        {
            if (!_kneeling) return false;
            float step = Mathf.Min(dt, 0.1f);
            Vector3 pp = Game.PlayerPosition;
            _hurt = Mathf.MoveTowards(_hurt, 0f, step * 3f);
            float before = _yaw;
            if (_flying)
            {
                // Down to the ground first. After five seconds it lets itself fall.
                if (Time.time - _kneelSince > 5f && !_crashing) ForceLanding(true);
                FlyMove(step, FlightHuntSteer(transform.position, step), false);
            }
            else
            {
                Vector3 to = MathUtil.Flat(pp - transform.position);
                if (to.sqrMagnitude > 0.5f && to.sqrMagnitude < 900f)
                    _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 110f * step);
                GroundMove(step, Vector3.zero, true);
            }
            _yawRate = Mathf.DeltaAngle(before, _yaw) / Mathf.Max(0.0001f, step);
            Animate(step, Vector3.Distance(transform.position, pp));
            return true;
        }

        /// <summary>The pose of the kneel (called with the other quiet poses).</summary>
        private void KneelPose(ref CreaturePoseInput p)
        {
            if (!_kneeling || _dead || _flying) return;
            p.Kneel = 1f;
            p.Alert = 0f;
            if (Game.Player == null) return;
            p.HasLookTarget = true;
            p.LookTarget = Game.Player.ChestPosition;
        }
    }
}
