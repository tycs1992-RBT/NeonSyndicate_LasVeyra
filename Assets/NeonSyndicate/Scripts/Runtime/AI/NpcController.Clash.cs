using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the clash needs to know of a crystal fighter: when his crystal blow lands (for the glint on his fist and the
    /// window of a fist clash), whether his beam is on (for a beam clash), and how he is taken into a clash from any of them.
    /// </summary>
    public sealed partial class NpcController
    {
        private float _clashAskedAt = -99f, _clashGlintFor = -99f;

        /// <summary>A captain or champion: he may clash at any time.</summary>
        internal bool ClashAlways { get { return _crewOn && _crewRank >= 2; } }

        /// <summary>
        /// True while a blow of crystal is on its way that a fist can meet: the end of a striker's chain, every blow of an
        /// elite or a captain, a rush and the great surge. Lands is the seconds until it lands.
        /// </summary>
        internal bool ClashBlow(out float lands)
        {
            lands = 99f;
            if (!_crewOn || IsDead || _crewClash || IsStaggered || IsRagdolled || _crewMoves == null || Target == null || !Target.IsPlayer) return false;
            if (_attack != null && _crewBlowOf >= 0)
            {
                CrewMove m = _crewMoves[_crewBlowOf];
                bool end = m.Count > 1 && _crewBlow >= m.Count - 1;
                if (!end && _crewRank < 1) return false;
                lands = _attack.Windup - _attackT;
                return _attackT < _attack.Windup;
            }
            if (_crewNow < 0 || _crewLanded) return false;
            CrewAct act = _crewMoves[_crewNow].Act;
            if (act != CrewAct.Rush && act != CrewAct.Surge) return false;
            lands = _crewTell - _crewT;
            return true;
        }

        /// <summary>True once for each blow, when its glint is due (the clash paints it on his fist).</summary>
        internal bool ClashGlintDue(float lands)
        {
            if (lands > ClashRules.GlintLead || lands < ClashRules.GlintLead - 0.2f) return false;
            // One glint for one blow: a blow never lasts longer than its tell after the glint.
            if (Time.time - _clashGlintFor < ClashRules.GlintLead + 0.3f) return false;
            _clashGlintFor = Time.time;
            return true;
        }

        /// <summary>The fist his blow comes from.</summary>
        internal Vector3 ClashFist()
        {
            if (Rig == null) return ChestPosition;
            bool left = _attack != null && _crewBlowOf >= 0 && (_crewBlow & 1) == 1;
            Transform hand = left ? Rig.HandL : Rig.HandR;
            return hand != null ? hand.position : ChestPosition;
        }

        /// <summary>True while his beam burns. From and way say where it runs.</summary>
        internal bool ClashBeamOn(out Vector3 from, out Vector3 way)
        {
            from = ChestPosition;
            way = transform.forward;
            if (!_crewOn || IsDead || _crewClash || _crewNow < 0 || !_crewLanded || _crewMoves[_crewNow].Act != CrewAct.Beam) return false;
            from = CrewHand();
            way = _crewWay;
            return true;
        }

        /// <summary>
        /// A caster sees the Twin Beam come at him: when his own beam is ready and his hands are free he answers with it, with
        /// a short sign. Asked once for each beam of the player; the chance is the difficulty's.
        /// </summary>
        internal void ClashSeesBeam(float chance)
        {
            if (!_crewOn || IsDead || _crewClash || CrewKind != CrewKind.Caster || _crewMoves == null) return;
            if (Time.time - _clashAskedAt < 2.5f) return;
            if (_attack != null || _crewNow >= 0 || IsStaggered || IsRagdolled || Target == null || !Target.IsPlayer || State != NpcState.Fight) return;
            _clashAskedAt = Time.time;
            if (Random.value > chance) return;
            for (int i = 0; i < _crewMoves.Length; i++)
            {
                if (_crewMoves[i].Act != CrewAct.Beam) continue;
                // His beam may come a little early for this: it is the answer the player asked for.
                if (Time.time < _crewReady[i] - 2f) return;
                BeginMove(i, Mathf.Max(CrewRules.MinTell, 0.45f), Target.ChestPosition);
                return;
            }
        }

        /// <summary>The clash takes him out of whatever blow or beam he was in: nothing of it lands any more.</summary>
        internal void ClashGrab()
        {
            LetGoOfBlow();
            _crewClash = true;
            _hasGoal = false;
        }

        /// <summary>Somebody else's clash begins near him: a blow or a crystal move he was in is let go, so that nothing strikes into the two.</summary>
        internal void ClashLetsGo()
        {
            if (!_crewOn || IsDead || _crewClash) return;
            LetGoOfBlow();
            _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + 0.6f);
        }

        /// <summary>Whatever blow or crystal move he is in stops here, and its warnings go out.</summary>
        private void LetGoOfBlow()
        {
            if (_crewNow >= 0) EndMove(true);
            if (_attack != null)
            {
                _attack = null;
                Anim.AttackT = -1f;
                Anim.Telegraph = 0f;
            }
            _forced = false;
            if (_crewBlowOf >= 0)
            {
                _crewReady[_crewBlowOf] = Time.time + _crewMoves[_crewBlowOf].Wait;
                CancelCrew();
            }
            CombatDirector.ReleaseMeleeToken(this);
        }

        /// <summary>Somebody else's clash runs beside him: he holds his next attack back and gives the two room.</summary>
        internal void ClashStandBack(Vector3 knot, float dt)
        {
            if (!_crewOn || IsDead || _crewClash) return;
            _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + 0.6f);
            if (_attack != null || _crewNow >= 0 || IsStaggered || IsRagdolled || State != NpcState.Fight) return;
            Vector3 away = MathUtil.Flat(transform.position - knot);
            float far = away.magnitude;
            if (far > 4.2f || far < 0.05f) return;
            // A slow step back, never through a wall: the body's own mover carries it.
            _goal = transform.position + away / far * 1.5f;
            _hasGoal = true;
        }

        /// <summary>The ring of a won clash throws him back a step and stops what he was doing.</summary>
        internal void ClashKnockedBack(float seconds)
        {
            if (!_crewOn || IsDead || _crewClash || IsRagdolled) return;
            Stagger(seconds);
        }
    }
}
