using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a pet goes after the strike of a leap.</summary>
    public enum LeapEnd
    {
        /// <summary>A second leap back to its place beside the player.</summary>
        BesidePlayer,
        /// <summary>Back to the spot it was told to wait at.</summary>
        WaitPoint,
        /// <summary>It stays where it landed (the warden in front of the player).</summary>
        Stay
    }

    /// <summary>
    /// The pet's attack leap: off the ground, through the air at the enemy, a bite or a claw while it hangs on him, and a
    /// second leap back to its place beside the player. Every step is swept against walls, cars and debris like normal
    /// walking, so it never lands inside something; the body has no colliders, so it never blocks a door. When a step is
    /// blocked it strikes from where it is, or simply walks back. The pet's own hit freezes only the pet for a blink.
    /// </summary>
    public sealed partial class CompanionController
    {
        private enum LeapPhase { None, Out, Strike, Back }

        private const float StrikeSeconds = 0.34f;

        private LeapPhase _leap;
        private float _leapT, _leapLen, _leapRise, _leapStop, _strikePause;
        private Vector3 _leapFrom, _leapTo, _leapLast;
        private Func<Vector3> _leapAim;
        private Action _leapHit;
        private CreatureAction _leapBite;
        private LeapEnd _leapEnd;

        /// <summary>True from the jump off the ground until the pet has landed again.</summary>
        public bool Leaping { get { return _leap != LeapPhase.None && !Hidden; } }

        /// <summary>
        /// Leaps at a moving point (an enemy's chest), stops this many metres before it, plays the bite and calls onHit when
        /// it lands. The end says where it goes after that. False when the way is not free: nothing happens then.
        /// </summary>
        public bool StartLeap(Func<Vector3> aim, float stop, CreatureAction bite, Action onHit, LeapEnd end)
        {
            if (aim == null || Hidden || Rig == null || Leaping || _hopT >= 0f) return false;
            if (Mode == CompanionMode.Downed || Mode == CompanionMode.Rescue) return false;
            Vector3 pos = transform.position;
            Vector3 to = LeapPoint(pos, aim(), stop, end == LeapEnd.Stay), free;
            // Pressed against a wall it cannot spring off (the same sweep that guards every step).
            if (!SweepStep04G(pos, pos + Vector3.up * 0.05f, out free) || !ClearPath(pos, to) || HazardPoint(to)) return false;
            _leapAim = aim;
            _leapHit = onHit;
            _leapBite = bite;
            _leapStop = stop;
            _leapEnd = end;
            Launch(LeapPhase.Out, pos, to);
            return true;
        }

        /// <summary>Ends the leap where it is (called away, knocked out). Normal movement takes over from here.</summary>
        public void StopLeap()
        {
            if (_leap == LeapPhase.None) return;
            _leap = LeapPhase.None;
            _leapAim = null;
            _leapHit = null;
            _vel = Vector3.zero;
            _vy = 0f;
            _stuck.Reset();
            ProbeGround(transform.position, true);
        }

        /// <summary>Freezes this body alone for a moment: the bite of its own hit. The player's world keeps running.</summary>
        public void PauseStrike(float seconds) { _strikePause = Mathf.Max(_strikePause, Mathf.Clamp(seconds, 0f, 0.1f)); }

        /// <summary>Takes over a new profile (the colours and texts of another heart). The body and its movement stay the same.</summary>
        public void WearProfile(CompanionProfile profile)
        {
            if (profile != null && profile.Archetype == Archetype) Profile = profile;
        }

        private bool StrikePaused(float dt)
        {
            if (_strikePause <= 0f) return false;
            _strikePause -= dt;
            return true;
        }

        private void Launch(LeapPhase phase, Vector3 from, Vector3 to)
        {
            _leap = phase;
            _leapFrom = from;
            _leapTo = to;
            _leapLast = from;
            _leapT = 0f;
            float d = (to - from).magnitude;
            _leapLen = PetHeartRules.LeapSeconds(d);
            ProbeGround(from, true);
            float room = CeilingAbove((from + to) * 0.5f) - Mathf.Max(from.y, to.y) - Profile.BodyHeight - 0.2f;
            _leapRise = Mathf.Clamp(PetHeartRules.LeapHeight(d), 0f, Mathf.Max(0.1f, room));
            _vel = Vector3.zero;
            _vy = 0f;
            // Wings open in the air: a bird of prey dives, a walker springs.
            if (CanFly) Flying = true;
            PlayAction(CanFly && phase == LeapPhase.Out ? CreatureAction.Dive : CreatureAction.Pounce, _leapLen, 0.18f, 0.72f, null);
        }

        /// <summary>One frame of the leap. False when no leap is on: the normal movement runs.</summary>
        private bool LeapStep(float dt, ref Vector3 pos)
        {
            if (_leap == LeapPhase.None) return false;
            bool gone = Mode == CompanionMode.Downed || Mode == CompanionMode.Rescue || (pos - _leapLast).sqrMagnitude > 1f;
            if (gone)
            {
                StopLeap();
                return false;
            }
            _leapT += dt;
            if (_leap == LeapPhase.Strike) Hang(dt, ref pos);
            else Glide(ref pos);
            _leapLast = pos;
            return true;
        }

        private void Glide(ref Vector3 pos)
        {
            float t = Mathf.Clamp01(_leapT / Mathf.Max(0.1f, _leapLen));
            if (_leap == LeapPhase.Out && t < 0.9f && _leapEnd != LeapEnd.Stay) _leapTo = LeapPoint(_leapFrom, LeapAim(), _leapStop, false);
            // Out: it gathers speed into the hit. Back: it lands softly.
            float e = _leap == LeapPhase.Out ? Mathf.Lerp(t, t * t, 0.55f) : Mathf.Lerp(t, 1f - (1f - t) * (1f - t), 0.55f);
            Vector3 want = Vector3.Lerp(_leapFrom, _leapTo, e);
            want.y += Mathf.Sin(e * Mathf.PI) * _leapRise;
            Vector3 way = _leapTo - _leapFrom;
            Turn(way);
            bool free = SweepStep04G(pos, want, out pos);
            if (free && t < 1f) return;
            if (_leap == LeapPhase.Out)
            {
                Bite();
                return;
            }
            bool landed = free;
            StopLeap();
            if (landed && Game.Fx != null && Profile.Locomotion != CompanionLocomotion.Hover) Game.Fx.GroundDust(pos, 0.45f, 4);
        }

        /// <summary>It has reached the enemy (or the place it could reach): the bite, with the hit in the middle of it.</summary>
        private void Bite()
        {
            _leap = LeapPhase.Strike;
            _leapT = 0f;
            Action hit = _leapHit;
            _leapHit = null;
            PlayAction(_leapBite, StrikeSeconds, 0.10f, 0.24f, hit);
        }

        private void Hang(float dt, ref Vector3 pos)
        {
            if (_leapEnd != LeapEnd.Stay && _leapAim != null)
            {
                Vector3 aim = LeapAim();
                Turn(aim - pos);
                // A staggering enemy takes the pet along, a dead one lets it go.
                Vector3 want = LeapPoint(_leapFrom, aim, _leapStop, false);
                if ((want - pos).sqrMagnitude < 9f) SweepStep04G(pos, Vector3.MoveTowards(pos, want, 7f * dt), out pos);
            }
            if (_leapT < StrikeSeconds && _action != CreatureAction.None) return;
            if (_leapEnd == LeapEnd.Stay || !LeapHome(pos)) StopLeap();
        }

        /// <summary>Starts the leap back to the place beside the player (or to the spot it was told to wait at).</summary>
        private bool LeapHome(Vector3 pos)
        {
            PlayerController pl = Game.Player;
            if (pl == null) return false;
            Vector3 pp = pl.transform.position;
            bool waits = _leapEnd == LeapEnd.WaitPoint;
            // In a fight it goes back to its place beside the enemy, not across the picture to him.
            Vector3 home = waits ? WaitPoint : FightSet && !ShelterH8S ? FightAt : FollowSlotH8S(pl, pp);
            if ((home - pos).sqrMagnitude > 28f * 28f) return false;
            if (!LeapFloor(ref home) || !ClearPath(pos, home))
            {
                if (waits) return false;
                home = pp - MathUtil.Flat(pl.transform.forward).normalized * (Profile.BodyRadius + 1.1f);
                if (!LeapFloor(ref home) || !ClearPath(pos, home)) return false;
            }
            Launch(LeapPhase.Back, pos, home);
            return true;
        }

        /// <summary>Puts a landing place on the floor (a hovering body at its height above it). False over a drop or on hot ground.</summary>
        private bool LeapFloor(ref Vector3 p)
        {
            RaycastHit hit;
            if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out hit, 3.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            p = hit.point;
            if (HazardPoint(p)) return false;
            if (Profile.Locomotion == CompanionLocomotion.Hover) p.y += Profile.HoverHeight;
            return true;
        }

        /// <summary>The point the leap ends at: stop metres before the aim, with the head at the height of the aim.</summary>
        private Vector3 LeapPoint(Vector3 from, Vector3 aim, float stop, bool ground)
        {
            Vector3 flat = new Vector3(aim.x - from.x, 0f, aim.z - from.z);
            float d = flat.magnitude;
            Vector3 dir = d > 0.01f ? flat / d : transform.forward;
            float go = Mathf.Max(0f, d - stop);
            Vector3 p = new Vector3(from.x + dir.x * go, aim.y, from.z + dir.z * go);
            if (!ground) p.y = Mathf.Max(aim.y - Profile.BodyHeight * 0.65f, Mathf.Min(from.y, aim.y));
            return p;
        }

        private Vector3 LeapAim()
        {
            try { return _leapAim != null ? _leapAim() : _leapTo; }
            catch (Exception e)
            {
                Log.Exception("Companion leap", e);
                _leapAim = null;
                return _leapTo;
            }
        }

        private void Turn(Vector3 way)
        {
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f) _yaw = Mathf.MoveTowardsAngle(_yaw, MathUtil.YawOf(way), 1400f * Time.deltaTime);
        }
    }
}
