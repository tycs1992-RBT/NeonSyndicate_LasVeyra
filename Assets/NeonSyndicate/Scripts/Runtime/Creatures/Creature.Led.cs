using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Somebody who leads a beast step by step (the rival his Vesk while the line holds).</summary>
    internal interface IBeastLead
    {
        /// <summary>One frame of the beast: the lead moves it with LedGo or LedSet.</summary>
        void StepBeast(float dt);
    }

    /// <summary>
    /// A beast that is led on the ground from outside: its own brain sleeps meanwhile, it keeps its body, its health and its voice.
    /// </summary>
    public sealed partial class Creature
    {
        private IBeastLead _lead;

        internal bool Led { get { return _lead != null; } }

        /// <summary>It strikes beside its lord without waiting for the leave that the fighters round him share.</summary>
        internal bool FreeHand;

        /// <summary>Hands the body to a lead. False when it cannot be led now.</summary>
        internal bool LedTake(IBeastLead by)
        {
            if (_dead || !Ready || by == null) return false;
            CancelAttack();
            ReleaseTokens();
            _lead = by;
            _vel = Vector3.zero;
            return true;
        }

        /// <summary>Its own brain wakes again.</summary>
        internal void LedLeave()
        {
            _lead = null;
            _skyActT = -1f;
            _vel = Vector3.zero;
        }

        /// <summary>Runs over the ground to a point and looks at another one; a wall stops it.</summary>
        internal void LedGo(Vector3 to, float speed, Vector3 face, float dt)
        {
            Vector3 pos = transform.position, way = MathUtil.Flat(to - pos);
            float far = way.magnitude;
            Vector3 want = far > 0.3f && speed > 0.1f ? way / far * Mathf.Min(speed, far * 4f) : Vector3.zero;
            RaycastHit hit;
            if (want.sqrMagnitude > 0.01f && Physics.SphereCast(pos + Vector3.up * 1.1f, 0.5f, want.normalized, out hit, want.magnitude * dt + 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) want = Vector3.zero;
            _vel = Vector3.MoveTowards(_vel, want, 40f * dt);
            pos += _vel * dt;
            Vector3 look = _vel.sqrMagnitude > 4f ? _vel : MathUtil.Flat(face - pos);
            LedStand(pos, look.sqrMagnitude > 0.01f ? Mathf.MoveTowardsAngle(_yaw, MathUtil.YawOf(look), 420f * dt) : _yaw, dt);
        }

        /// <summary>Stands exactly here with this speed (a leap, a trade, its way round him).</summary>
        internal void LedSet(Vector3 at, float yaw, Vector3 speed, bool ground, float dt)
        {
            _vel = speed;
            if (ground) LedStand(at, yaw, dt);
            else
            {
                _grounded = false;
                Turn(yaw, dt);
                transform.SetPositionAndRotation(at, Quaternion.Euler(0f, _yaw, 0f));
            }
        }

        private void LedStand(Vector3 pos, float yaw, float dt)
        {
            RaycastHit hit;
            if (Physics.Raycast(pos + Vector3.up * 2.2f, Vector3.down, out hit, 12f, GroundMask, QueryTriggerInteraction.Ignore)) pos.y = Mathf.Lerp(pos.y, hit.point.y, MathUtil.Damp(18f, dt));
            _grounded = true;
            Turn(yaw, dt);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, _yaw, 0f));
        }

        private void Turn(float yaw, float dt)
        {
            _yawRate = Mathf.DeltaAngle(_yaw, yaw) / Mathf.Max(0.0001f, dt);
            _yaw = yaw;
        }

        /// <summary>One frame under a lead. True when it took the frame.</summary>
        private bool LedFrame(float dt, float playerDist)
        {
            if (_lead == null) return false;
            if (_skyActT >= 0f)
            {
                _skyActT += dt;
                if (_skyActT >= _skyActFor) _skyActT = -1f;
            }
            _lead.StepBeast(dt);
            Animate(dt, playerDist);
            return true;
        }
    }
}
