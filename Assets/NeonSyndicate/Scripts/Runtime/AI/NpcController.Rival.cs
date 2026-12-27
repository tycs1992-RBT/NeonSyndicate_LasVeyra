using UnityEngine;

namespace NeonSyndicate
{
    // What the rival asks of his own body. He is a crystal captain with the captain's own attacks; while he and his beast do something
    // together those attacks rest, and the duel moves him, turns him and says when a blow lands.
    public sealed partial class NpcController
    {
        /// <summary>He wears the coat of the Pale Heir (LookWardrobe.DressRival).</summary>
        [System.NonSerialized] public bool PaleHeir;

        /// <summary>He speaks, or he and his beast are becoming one: nobody strikes at him now, the pet waits beside Malik.</summary>
        internal bool RivalTalks;

        private bool _rivalHeld;
        private Vector3 _rivalGoal, _rivalFace;
        private float _rivalSpeed;

        /// <summary>None of his own attacks runs and he stands on his feet.</summary>
        internal bool RivalQuiet { get { return !IsDead && _crewNow < 0 && _attack == null && !_crewClash && !IsRagdolled && !IsStaggered; } }

        /// <summary>His own attacks rest; he goes to a point and looks at another one. Call it every frame.</summary>
        internal void RivalHold(Vector3 goal, float speed, Vector3 face)
        {
            if (!_rivalHeld)
            {
                CancelAttack();
                CancelCrew();
                CombatDirector.ReleaseMeleeToken(this);
            }
            _rivalHeld = true;
            _rivalGoal = goal;
            _rivalSpeed = speed;
            _rivalFace = face;
        }

        /// <summary>He fights with his own attacks again, after a short rest.</summary>
        internal void RivalFree(float rest)
        {
            if (!_rivalHeld) return;
            _rivalHeld = false;
            Anim.AttackT = -1f;
            Anim.CrystalCast04G = 0f;
            _nextAttackAt = Mathf.Max(_nextAttackAt, Time.time + rest);
        }

        private bool RivalDrives(float dt, out float speed)
        {
            speed = 0f;
            if (!_rivalHeld) return false;
            FaceTowards(_rivalFace, dt);
            _goal = _rivalGoal;
            _hasGoal = _rivalSpeed > 0.1f && MathUtil.FlatDistance(transform.position, _rivalGoal) > 0.35f;
            speed = _hasGoal ? _rivalSpeed : 0f;
            return true;
        }

        /// <summary>He stands here from now on (a trade, a rush).</summary>
        internal void RivalPlace(Vector3 at, float yaw)
        {
            _yaw = yaw;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>One moment of a blow of his arms: windup and active are shares of the whole, t runs from 0 to 1.</summary>
        internal void RivalSwing(MeleeAnim anim, bool mirror, float windup, float active, float t)
        {
            Anim.AttackAnim = anim;
            Anim.AttackMirror = mirror;
            Anim.FormSlot = (int)FormSlot.Heavy;
            Anim.AttackWindup = windup;
            Anim.AttackActive = active;
            Anim.AttackT = Mathf.Clamp01(t);
        }

        /// <summary>His hand is raised with crystal in it (0 to 1).</summary>
        internal void RivalRaise(float k)
        {
            Anim.CrystalCast04G = Mathf.Clamp01(k);
            Anim.CrystalStyle04G = CrystalBehavior.None;
            if (_crewLook != null) _crewLook.Flare(false, Mathf.Clamp01(k));
        }

        /// <summary>One blow of the two of them, through every answer he has. raw is what it deals, whatever his own strength is. True when it was stopped.</summary>
        internal bool RivalHurt(CharacterBase who, float raw, Vector3 way, BattleAnswer best, bool block, bool heavy)
        {
            if (who == null || who.Health == null || who.IsDead) return false;
            way = way.sqrMagnitude < 1e-4f ? transform.forward : way.normalized;
            float before = who.Health.Health + who.Health.Armor;
            CrewHurt(who, raw / Mathf.Max(0.1f, MeleeDamageScale), who.ChestPosition - way * 0.3f, way, best, block, heavy);
            return who.Health.LastBlocked || who.Health.Health + who.Health.Armor >= before;
        }

        /// <summary>One bolt of his crystal from any place (his hand, the jaw of his beast).</summary>
        internal void RivalBolt(Vector3 from, Vector3 way, float raw, BattleAnswer best) { CrewBattle.Fire(this, CrewFamily, from, way, 19f, raw / Mathf.Max(0.1f, MeleeDamageScale), 0.32f, 34f, best); }

        /// <summary>Shows the answer to his attack the first time it comes.</summary>
        internal void RivalTeach(BattleAnswer best) { TeachAnswer(best); }

        /// <summary>The bout is over: he stops fighting for good and stands where he is. Nothing can hurt him any more.</summary>
        internal void RivalRest()
        {
            RivalFree(0f);
            CancelAttack();
            CancelCrew();
            ClashFellApart();
            CombatDirector.ReleaseMeleeToken(this);
            CombatDirector.ReleaseShotToken(this);
            Hostile = false;
            HostileUntil = 0f;
            Target = null;
            Pacifist = true;
            IgnoreThreats = true;
            NeverHarmed = true;
            if (Health != null) Health.Invulnerable = true;
            GuardAt(transform.position);
        }

        /// <summary>His hand, where the line begins.</summary>
        internal Vector3 RivalHand { get { return Rig != null && Rig.HandL != null ? Rig.HandL.position : ChestPosition; } }
    }
}
