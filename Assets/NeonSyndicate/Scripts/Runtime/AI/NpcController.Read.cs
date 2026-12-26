using UnityEngine;

namespace NeonSyndicate
{
    // What a crystal fighter does with a hand move he knows: he blocks it with the plate on his arm or steps aside, and when
    // something else comes he stands open. CrewBattle.Read decides, this is his body.
    public sealed partial class NpcController
    {
        private float _readOpenUntil = -9f, _slideFrom = -9f, _slideDone;
        private Vector3 _slideWay;
        private CharacterController _slideBody;

        /// <summary>The frame in which he last blocked or dodged a hand move he knew.</summary>
        internal int RefusedFrame { get; set; } = -1;

        /// <summary>A crystal fighter who remembers hand moves: every man of a crew and every captain, never a boss (he only shows a plate), a dummy of the ring or somebody in the duel of the prologue.</summary>
        internal bool Learns { get { return _crewOn && !IsDead && !IsCreature && !_ringStands && !RingRetired && !PrologueDuel.Running && !BossShow.IsBoss(this); } }

        /// <summary>He fights the player now.</summary>
        internal bool FightsHim { get { return Target != null ? Target.IsPlayer : State == NpcState.Fight || State == NpcState.Chase; } }

        /// <summary>True while he stands open because his plate broke.</summary>
        internal bool ReadOpen { get { return !IsDead && Time.time < _readOpenUntil; } }

        /// <summary>
        /// His arms have nothing to do: no blow, no fall, no sway, and no gun or heavy weapon in both hands (those arms are up already).
        /// While he knows a move he holds the plates up with them.
        /// </summary>
        internal bool ArmsFree
        {
            get
            {
                if (IsDead || IsStaggered || IsRagdolled || InVehicle || ReadOpen || _crewClash || _crewNow >= 0 || _attack != null) return false;
                return Anim != null && !Anim.TwoHanded && (Weapons == null || !Weapons.Current.IsGun);
            }
        }

        /// <summary>He can block or dodge now: on his feet, not swaying, not in a clash, and the hit (it goes this way) does not come from behind.</summary>
        internal bool CanRefuse(Vector3 way)
        {
            if (IsDead || IsStaggered || IsRagdolled || _crewClash || InVehicle || ReadOpen) return false;
            way.y = 0f;
            return way.sqrMagnitude < 0.01f || Vector3.Angle(transform.forward, -way) <= ReadRules.SeesHalf;
        }

        /// <summary>The arm with the plate comes up between him and the blow. On the harder settings his own blow follows.</summary>
        internal void ReadBlocks(PlayerController p, bool strikesBack)
        {
            bool busy = _crewNow >= 0 || _attack != null;
            if (!busy)
            {
                Anim.ParryT = 0f;
                if (p != null) _yaw = MathUtil.YawOf(MathUtil.Flat(p.transform.position - transform.position));
            }
            if (!strikesBack || busy || _crewMoves == null) return;
            _nextAttackAt = 0f;
            _cadenceRetryAtH8S = 0f;
            if (_crewMoves[0].Act == CrewAct.Chain && Target != null && (!Target.IsPlayer || CombatDirector.TryMeleeToken(this))) StartBlow(0, 0);
        }

        /// <summary>He steps aside and leaves a ghost of himself where the hit goes. False while he is still in the last step.</summary>
        internal bool ReadSlides(PlayerController p)
        {
            if (Time.time < _slideFrom + ReadRules.SlideSeconds) return false;
            Vector3 away = p != null ? MathUtil.Flat(transform.position - p.transform.position) : -transform.forward;
            away = away.sqrMagnitude < 0.01f ? -transform.forward : away.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, away);
            if (Random.value < 0.5f) side = -side;
            // To the side with room for it.
            if (Physics.Raycast(transform.position + Vector3.up, side, ReadRules.SlideMetres + 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) side = -side;
            _slideWay = (side + away * 0.25f).normalized * ReadRules.SlideMetres;
            _slideFrom = Time.time;
            _slideDone = 0f;
            if (_slideBody == null) _slideBody = GetComponent<CharacterController>();
            Anim.DodgeDir = transform.InverseTransformDirection(_slideWay.normalized);
            Anim.DodgeT = 0f;
            if (Game.Fx != null && Rig != null && Rig.Body != null) Game.Fx.TravelAfterimage(Rig.Body, 0.45f, CrewFamily);
            if (Game.Audio != null) Game.Audio.PlayVar(SfxId.Whoosh, transform.position, 0.5f, 0.1f, 25f);
            return true;
        }

        /// <summary>After a step aside he does not wait for his next turn: his own attack follows as soon as he stands (never on Story).</summary>
        internal void ReadAnswers()
        {
            if (_crewNow >= 0 || _attack != null) return;
            _nextAttackAt = Time.time + ReadRules.SlideSeconds;
            _cadenceRetryAtH8S = 0f;
        }

        /// <summary>One frame of his step aside. False when it is over.</summary>
        internal bool TickSlide(float dt)
        {
            float t = (Time.time - _slideFrom) / ReadRules.SlideSeconds;
            if (IsDead || IsRagdolled || t >= 1f)
            {
                Anim.DodgeT = -1f;
                return false;
            }
            float done = 1f - (1f - t) * (1f - t);
            if (_slideBody != null && _slideBody.enabled) _slideBody.Move(_slideWay * (done - _slideDone) + Vector3.down * (2f * dt));
            _slideDone = done;
            Anim.DodgeT = t;
            return true;
        }

        /// <summary>His plate broke: he sways and stands open.</summary>
        internal void ReadOpens(float seconds)
        {
            if (IsDead) return;
            if (Time.time < _slideFrom + ReadRules.SlideSeconds) _slideFrom = -9f;
            _readOpenUntil = Time.time + seconds;
            Open(seconds, true);
        }
    }
}
