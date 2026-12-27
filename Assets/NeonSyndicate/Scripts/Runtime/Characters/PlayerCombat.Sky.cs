using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Locking on in the air: the nearest flyer to the middle of the screen, up to 80 m away. The camera holds it and the pet follows.</summary>
    public sealed partial class PlayerCombat
    {
        /// <summary>Locks on to this one.</summary>
        internal void SkyLock(CharacterBase t)
        {
            if (t == null || t.IsDead || LockTarget == t) return;
            LockTarget = t;
            _lockLostTimer = 0f;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.UIHover, 0.5f, 1.3f);
        }

        /// <summary>The lock button in the saddle: lets go, or takes a flyer, or somebody on the ground.</summary>
        internal void SaddleLock()
        {
            if (LockTarget != null)
            {
                ReleaseLock();
                return;
            }
            CharacterBase t = P.MountAir ? SkyPick(SkyFightRules.LockAngle) : null;
            if (t != null) SkyLock(t);
            else ToggleLock();
        }

        /// <summary>The flyer nearest to the middle of the screen, or null.</summary>
        internal CharacterBase SkyPick(float angle)
        {
            Transform cam = Game.Cam != null ? Game.Cam.transform : P.transform;
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c == null || c.IsDead || !c.Targetable || (c.SkyBrain == null && !c.InSky)) continue;
                Vector3 to = c.ChestPosition - cam.position;
                float off = Vector3.Angle(cam.forward, to), far = (c.ChestPosition - P.ChestPosition).magnitude;
                if (off > angle || far > SkyFightRules.LockReach) continue;
                float score = off * 1.2f + far * 0.5f;
                if (score >= least) continue;
                least = score;
                best = c;
            }
            return best;
        }
    }
}
