using UnityEngine;

namespace NeonSyndicate
{
    // Down, not out: in a great battle he falls on one knee instead of dying. He cannot walk, jump or roll, but his palm still
    // fires: the light button sends a palm blast, the heavy one the beam, and a kill lifts him (HeartfallSystem.Down).
    public sealed partial class PlayerController
    {
        /// <summary>He is down on one knee and waits for a second wind.</summary>
        public bool Kneels { get; private set; }

        /// <summary>A column of wind carries him up at this speed; above it he can glide or strike from the air.</summary>
        public void Carry(float speed)
        {
            if (Kneels || InVehicle || IsRagdolled || Mounted) return;
            _vy = Mathf.MoveTowards(_vy, speed, 60f * Time.deltaTime);
            _grounded = false;
            _airPeakSpeed = 0f;
        }

        /// <summary>Something draws him over the ground at this speed.</summary>
        public void Drawn(Vector3 speed)
        {
            if (Kneels || InVehicle || IsRagdolled || Mounted || Controller == null || !Controller.enabled) return;
            Controller.Move(speed * Time.deltaTime);
        }

        /// <summary>He goes down, or gets up again.</summary>
        public void BattleDown(bool on)
        {
            if (on == Kneels) return;
            if (on)
            {
                if (Mounted) DropMount();
                if (Game.Bonds != null) Game.Bonds.DropOneBody();
                if (InVehicle) ExitVehicleImmediate(false);
                if (IsRagdolled) GetUp();
                TravelReset();
                Combat.ResetState();
                Combat.ReleaseLock();
                _climbing = false;
                _vel = Vector3.zero;
            }
            Kneels = on;
            Crouched = on;
            Health.Invulnerable = on;
        }
    }
}
