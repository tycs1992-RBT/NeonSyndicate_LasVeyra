using UnityEngine;

namespace NeonSyndicate
{
    // What the Proving Ring asks of a crystal fighter: slower signs, one attack offered again and again for a lesson, and
    // leaving the floor as broken crystal without dying (so nothing in the world counts him as killed).
    public sealed partial class NpcController
    {
        private bool _ringOwnMoves, _ringStands;

        /// <summary>True once the ring has sent him away: he is crystal dust and no fighter any more.</summary>
        public bool RingRetired { get; private set; }

        /// <summary>His signs take this much longer (1.6 is 60 percent more time to answer). Only his own copy of the attacks changes.</summary>
        public void RingSlow(float factor)
        {
            if (!_crewOn || _crewMoves == null || factor <= 1.01f) return;
            if (!_ringOwnMoves)
            {
                _crewMoves = (CrewMove[])_crewMoves.Clone();
                _ringOwnMoves = true;
            }
            for (int i = 0; i < _crewMoves.Length; i++) _crewMoves[i].Tell *= factor;
        }

        /// <summary>
        /// He keeps offering the attacks that are best met with this answer and holds the others back. Call it again every
        /// half second while the lesson lasts. False when he has no such attack.
        /// </summary>
        public bool RingOffer(BattleAnswer want)
        {
            if (!_crewOn || _crewMoves == null || _crewReady == null) return false;
            bool any = false;
            for (int i = 0; i < _crewMoves.Length; i++) if (_crewMoves[i].Best == want) any = true;
            if (!any) return false;
            for (int i = 0; i < _crewMoves.Length; i++)
            {
                CrewMove m = _crewMoves[i];
                if (m.Act == CrewAct.Ward || m.Act == CrewAct.Call) continue;
                if (m.Best == want) _crewReady[i] = Mathf.Min(_crewReady[i], Time.time + 1.4f);
                else _crewReady[i] = Mathf.Max(_crewReady[i], Time.time + 4f);
            }
            return true;
        }

        /// <summary>He is there to practice on: he stands and takes it, and never strikes back.</summary>
        public void RingStand()
        {
            _ringStands = true;
            IgnoreThreats = true;
            CancelAttack();
            Target = null;
            SetState(NpcState.Idle);
        }

        /// <summary>He turns to look at this point while he stands.</summary>
        public void RingFace(Vector3 at)
        {
            Vector3 to = MathUtil.Flat(at - transform.position);
            if (to.sqrMagnitude < 0.04f) return;
            _yaw = Mathf.MoveTowardsAngle(_yaw, MathUtil.YawOf(to), 220f * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        /// <summary>His balance breaks: he sways for so long, open for the giant hand.</summary>
        public void RingSway(float seconds) { if (!IsDead && !IsRagdolled) Stagger(seconds); }

        /// <summary>The lesson is over: he fights with everything again.</summary>
        public void RingFree()
        {
            if (!_crewOn || _crewMoves == null || _crewReady == null) return;
            for (int i = 0; i < _crewMoves.Length; i++) _crewReady[i] = Mathf.Min(_crewReady[i], Time.time + Random.Range(0.4f, 2.2f));
        }

        /// <summary>
        /// He leaves the floor as broken crystal: attacks, signs, ward and beast go, he stops fighting, and his body is hidden
        /// by the shards. He does not die, so no kill, drop, crime or quest counts him. The ring destroys the object a moment later.
        /// </summary>
        public void RingRetire(bool shatter)
        {
            if (RingRetired) return;
            RingRetired = true;
            try
            {
                CancelAttack();
                if (_crewOn)
                {
                    CancelCrew();
                    ClashFellApart();
                    if (_crewBeast != null && !_crewBeast.IsDead) LeaveWithHim(_crewBeast);
                    if (shatter)
                    {
                        BattleFx.Shatter(this, CrewFamily, _crewRank == 2 ? 1.5f : _crewRank == 1 ? 1.2f : 1f, ChestPosition, Vector3.zero, ShatterTier.Auto);
                    }
                }
            }
            catch (System.Exception e) { Log.Exception("A ring echo leaves", e); }
            CombatDirector.ReleaseMeleeToken(this);
            CombatDirector.ReleaseShotToken(this);
            Hostile = false;
            HostileUntil = 0f;
            Target = null;
            if (Health != null) Health.Invulnerable = true;
            if (_cap != null) _cap.enabled = false;
            // Disabling takes him out of the list of people and drops what is left of his crystal (OnDisable).
            enabled = false;
        }
    }
}
