using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a horde boss needs from the creature whose body it wears: the species' own attacks are taken away and replaced
    /// by poses (HordeBoss runs the real moves), a flyer stays on the ground, a wisp stays solid, and the boss may turn and
    /// carry the body for a rush. Nothing here runs for any other creature.
    /// </summary>
    public sealed partial class Creature
    {
        private bool _hordeBoss;
        private bool _hordeStill;

        /// <summary>True for the body of a horde boss.</summary>
        public bool IsHordeBoss { get { return _hordeBoss; } }

        /// <summary>Makes this creature the body of a horde boss. poses are attacks without a hit: the body only moves for them.</summary>
        internal void HordeBegin(CreatureAttack[] poses, float hold)
        {
            if (_dead || poses == null) return;
            _hordeBoss = true;
            CancelAttack();
            _flies = false;
            _flying = false;
            if (_wisp)
            {
                // The Tear Itself never fades out of sight.
                if (CRig != null) CRig.SetVisibility(1f, Health != null ? Health.SurfaceTint : Color.white);
                _wisp = false;
            }
            _attacks = poses;
            _readyAt = new float[poses.Length];
            _roleKeepRange = Mathf.Max(0f, hold);
            _nextAttackAt = Time.time + 60f;
            Persistent = true;
        }

        /// <summary>Every frame of the fight: it never attacks by itself, and it hunts the player while he lives.</summary>
        internal void HordeHold()
        {
            if (!_hordeBoss || _dead) return;
            _nextAttackAt = Time.time + 60f;
            PlayerController p = Game.Player;
            if (p != null && !p.IsDead && (Mode != CreatureMode.Hunt || Target != p)) BeginHunt(p);
        }

        /// <summary>Starts one of the poses. False when the body cannot move now.</summary>
        internal bool HordePose(int pose)
        {
            if (!_hordeBoss || _dead || IsStaggered || pose < 0 || pose >= _attacks.Length) return false;
            CancelAttack();
            StartAttack(pose);
            return _atk == pose;
        }

        /// <summary>Ends the pose that runs.</summary>
        internal void HordePoseEnd()
        {
            if (_hordeBoss && !_dead) CancelAttack();
        }

        /// <summary>The way the body looks, flat.</summary>
        internal Vector3 HordeFacing { get { return MathUtil.DirFromYaw(_yaw); } }

        /// <summary>Turns the body towards a way at once (a rush has to look where it goes).</summary>
        internal void HordeFace(Vector3 way)
        {
            if (!_hordeBoss || _dead || way.x * way.x + way.z * way.z < 0.0004f) return;
            _yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        /// <summary>Carries the body to a point on the ground (a rush).</summary>
        internal void HordePlace(Vector3 at)
        {
            if (!_hordeBoss || _dead) return;
            at.y = GroundY(at.x, at.z);
            transform.position = at;
            _vel = Vector3.zero;
            _hasGoal = false;
        }

        /// <summary>Beaten: the body stands as it is, without a breath, until HordeBoss takes it away.</summary>
        internal void HordeStill()
        {
            if (!_hordeBoss) return;
            _hordeStill = true;
            enabled = false;
        }

        /// <summary>True once the body stands still for its fall.</summary>
        internal bool HordeIsStill { get { return _hordeStill; } }
    }
}
