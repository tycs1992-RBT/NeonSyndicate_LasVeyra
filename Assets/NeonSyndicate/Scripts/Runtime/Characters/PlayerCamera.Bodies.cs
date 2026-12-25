using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A great enemy at Malik's back. A boss that rushes through him ends up right between him and the camera and hides him.
    /// The fight camera then swings round it until he shows again, the shorter way, and stops there. It only does so without a
    /// lock (a lock turns the view to the boss anyway) and while the player leaves the view alone. Pets and people who mean
    /// him no harm never move the camera. The numbers are in FightCamRules.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private readonly List<Vector3> _bodyMin = new List<Vector3>(4), _bodyMax = new List<Vector3>(4);
        private float _swingSide = 1f;
        private UBossLockProxy04E _tailOwner;
        private CreatureRig _tailRig;

        /// <summary>Degrees the view still has to turn to get Malik out from behind a great enemy (0: he shows).</summary>
        public float SwingLeft { get; private set; }

        private void SwingRoundBodies(PlayerController p, float dt)
        {
            GatherBodies(p);
            SwingLeft = _bodyMin.Count == 0 ? 0f : FightCamRules.Swing(_pivot, Yaw, Pitch, _dist, _swingSide, _bodyMin, _bodyMax);
            if (SwingLeft == 0f) return;
            _swingSide = SwingLeft < 0f ? -1f : 1f;
            Yaw += (SwingLeft + 4f * _swingSide) * MathUtil.Damp(FightCamRules.SwingEase, dt);
        }

        private void GatherBodies(PlayerController p)
        {
            _bodyMin.Clear();
            _bodyMax.Clear();
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c != null && !c.IsDead && FightCamRules.Hides(c.BodyHeight, c.BodyRadius) && c.IsHostileToPlayer && c.GetComponent<CompanionController>() == null && AddBody(c)) AddTail(c.CRig, c.BodyRadius);
            }
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n != null && !n.IsDead && n.BodyHeight >= FightCamRules.BodyTall && n.IsHostileToPlayer) AddBody(n);
            }
            UBossLockProxy04E under = UBossLockProxy04E.Active;
            if (under == null || !AddBody(under)) return;
            if (_tailOwner != under)
            {
                _tailOwner = under;
                _tailRig = under.GetComponentInParent<CreatureRig>();
            }
            AddTail(_tailRig, under.BodyRadius);
        }

        /// <summary>A long tail reaches far beyond the middle of its beast and can hide him alone: every joint counts, thinner towards the tip.</summary>
        private void AddTail(CreatureRig rig, float radius)
        {
            if (rig == null || rig.Bones == null || rig.Body == null || rig.Body.Skeleton == null) return;
            int[] tail = rig.Body.Skeleton.Tail;
            for (int i = 0; i < tail.Length; i++)
            {
                Transform joint = tail[i] >= 0 && tail[i] < rig.Bones.Length ? rig.Bones[tail[i]] : null;
                if (joint == null) continue;
                Vector3 min, max;
                FightCamRules.TailBox(joint.position, radius * 0.4f * (1f - 0.7f * i / tail.Length), out min, out max);
                _bodyMin.Add(min);
                _bodyMax.Add(max);
            }
        }

        private bool AddBody(CharacterBase body)
        {
            Vector3 foot = body.transform.position;
            if (MathUtil.FlatDistance(foot, _pivot) > _dist + 1f + body.BodyRadius) return false;
            Vector3 min, max;
            FightCamRules.BodyBox(foot, body.BodyRadius, body.BodyHeight, out min, out max);
            _bodyMin.Add(min);
            _bodyMax.Add(max);
            return true;
        }
    }
}
