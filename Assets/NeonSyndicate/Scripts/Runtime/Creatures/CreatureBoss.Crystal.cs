using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Small doors for the crystal attack of the Foreman, the Djinn and the Queen (BossCrystal): when their own fight leaves
    /// room for it, how that fight waits meanwhile, and what a good answer does to them. Their own moves are not changed.
    /// </summary>
    public sealed partial class CreatureBoss
    {
        /// <summary>None of the boss's own attacks is winding up, in the air or on the ground, and it does not stand open.</summary>
        internal bool CrystalFree
        {
            get
            {
                if (!ShowFree || ShowOpen) return false;
                return _profile == null || _beat == Beat04D.Idle && LiveLanes04D == 0 && LiveShards04D == 0 && (_orb == Orb04DState.None || _orb == Orb04DState.Done);
            }
        }

        /// <summary>The next big attack of its own waits a moment longer, so the crystal attack gets its turn.</summary>
        internal void CrystalWait(float seconds)
        {
            _next04D = Mathf.Max(_next04D, Time.time + seconds);
            _nextMove = Mathf.Max(_nextMove, Time.time + seconds);
        }

        /// <summary>Breaks off what it is doing (debug call only). False while something of its own is still in the air.</summary>
        internal bool CrystalMakeRoom()
        {
            if (Npc == null || Npc.IsDead) return false;
            if (_profile != null)
            {
                if (_beat == Beat04D.Telegraph) CancelMove04D(null);
                if (_beat == Beat04D.Recovery) FinishMove04D(Time.time);
                if (_beat != Beat04D.Idle) return false;
            }
            if (_kit != null) _kit.Cancel();
            Npc.CreatureCancelAttack();
            return true;
        }

        /// <summary>
        /// True when he can stand there after a rush: inside his arena, on ground near his own height, clear of walls and
        /// with an open way to it. The height of the ground is put into the place.
        /// </summary>
        internal bool CrystalPlace(ref Vector3 at)
        {
            if (Npc == null || Npc.IsDead) return false;
            Vector3 me = Npc.transform.position;
            if (ArenaRadius > 4f && MathUtil.FlatDistance(at, ArenaCenter) > ArenaRadius - 1f) return false;
            float g;
            if (!CreatureDirector.GroundAt(at, 6f, out g) || Mathf.Abs(g - me.y) > 2.5f) return false;
            at.y = g;
            if (Physics.CheckCapsule(at + Vector3.up, at + Vector3.up * 2.4f, 0.7f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.Linecast(me + Vector3.up * 1.4f, at + Vector3.up * 1.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            return Game.Layout == null || !Game.Layout.IsInsideBuilding(at, 0.4f);
        }

        /// <summary>One step of his rush.</summary>
        internal void CrystalMove(Vector3 at, float yaw)
        {
            if (Npc != null && !Npc.IsDead) Npc.CreatureTeleport(at, yaw);
        }

        /// <summary>The hand the crystal attack comes from.</summary>
        internal Transform CrystalHand
        {
            get { return Npc != null && Npc.Rig != null ? Npc.Rig.HandR : null; }
        }

        /// <summary>The right answer wears its balance down; at nothing it reels. A boss that has just reeled loses none.</summary>
        internal void CrystalBalance(float share)
        {
            if (Npc == null || Npc.IsDead) return;
            Npc.Poise -= Npc.MaxPoise * share * BossShow.PoiseShare(Npc);
            if (Npc.Poise > 0f) return;
            Npc.Poise = Npc.MaxPoise;
            Npc.CreatureStagger(1.3f);
        }

        /// <summary>It stands open for some seconds as after one of its own big attacks (core or spent window); reel makes it stagger too.</summary>
        internal void CrystalOpen(float seconds, float reel)
        {
            if (Npc == null || Npc.IsDead) return;
            float now = Time.time;
            if (_profile != null)
            {
                if (_beat == Beat04D.Telegraph) CancelMove04D(null);
                BeginRecovery04D(now, _profile.Signature);
                _recUntil = now + seconds;
            }
            Npc.CreatureBusyUntil = Mathf.Max(Npc.CreatureBusyUntil, now + seconds);
            if (reel > 0f) Npc.CreatureStagger(reel);
        }
    }
}
