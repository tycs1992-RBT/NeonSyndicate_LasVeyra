using UnityEngine;

namespace NeonSyndicate
{
    // What an Echo of a great battle asks of its own body. The Echo is a friend (role Companion) whose own thinking rests for good:
    // the Echo's mind says every frame where it goes and where it looks, and strikes with its own blows.
    public sealed partial class NpcController
    {
        private bool _echo;

        /// <summary>True for the body of an Echo (EchoFighter).</summary>
        internal bool IsEcho { get { return _echo; } }

        /// <summary>Once, right after the body was made.</summary>
        internal void EchoBegin()
        {
            _echo = true;
            Persistent = true;
            DropsLoot = false;
            IgnoreThreats = true;
        }

        /// <summary>
        /// One frame: it goes to a point with a speed (0 stands) and looks at another one when it stands. Its own attacks never run.
        /// </summary>
        internal void EchoDrive(Vector3 goal, float speed, Vector3 face, float dt)
        {
            if (!_echo || IsDead || IsRagdolled) return;
            // A blow can put a friend into a fight for one frame: the hold keeps his own attacks asleep there too.
            RivalHold(goal, speed, face);
            Target = null;
            if (State != NpcState.Scripted) SetState(NpcState.Scripted);
            bool go = speed > 0.1f && MathUtil.FlatSqrDistance(transform.position, goal) > 0.75f;
            _goal = goal;
            _goalSpeed = speed;
            _hasGoal = go;
            if (!go) FaceTowards(face, dt);
        }

        /// <summary>The battle is over for this body.</summary>
        internal void EchoEnd()
        {
            if (!_echo) return;
            _echo = false;
            RivalFree(0f);
            Anim.AttackT = -1f;
            Anim.DodgeT = -1f;
            Anim.CrystalCast04G = 0f;
        }

        /// <summary>An enemy's own attack runs right now (a crystal move or a blow of the arms).</summary>
        internal bool EchoStrikes { get { return !IsDead && (_crewNow >= 0 || _attack != null); } }

        /// <summary>The nearest enemy of the battle who means this body, within a reach on the ground. Null: nobody.</summary>
        internal static NpcController EchoPresser(CharacterBase who, float reach)
        {
            if (who == null) return null;
            NpcController best = null;
            float least = reach * reach;
            Vector3 at = who.transform.position;
            for (int i = 0; i < All.Count; i++)
            {
                NpcController n = All[i];
                if (n == null || n.IsDead || n.Role != NpcRole.Enemy || n.Target != who) continue;
                float d = MathUtil.FlatSqrDistance(n.transform.position, at);
                if (d >= least) continue;
                least = d;
                best = n;
            }
            return best;
        }

        /// <summary>Everybody who meant this body lets go of it (it went down): they look for somebody else.</summary>
        internal static void EchoForget(CharacterBase who)
        {
            if (who == null) return;
            for (int i = 0; i < All.Count; i++)
            {
                NpcController n = All[i];
                if (n == null || n.IsDead || n.Target != who) continue;
                n.CancelAttack();
                n.Target = null;
            }
        }
    }
}
