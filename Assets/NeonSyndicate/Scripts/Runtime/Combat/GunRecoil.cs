using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The recoil of the gun in hand as plain maths (engine-free, tested offline). Every kick has a part that comes back
    /// by itself and a part that stays until the player pulls it down. Pulling against the kick first uses up the part
    /// that would have come back, so the view never drops below what the player asked for.
    /// </summary>
    public sealed class GunRecoil
    {
        /// <summary>Degrees the view is pushed up and to the right right now and will come back by itself.</summary>
        public float Up { get; private set; }
        /// <summary>Degrees to the right that come back by themselves.</summary>
        public float Side { get; private set; }
        /// <summary>Degrees this burst has moved the view for good (the player pulls them back).</summary>
        public float Climbed { get; private set; }

        private float _inUp, _inSide, _inTime;
        private float _stayUp, _staySide;
        private float _recover = 9f;
        private float _shiver, _shiverT;
        private float _quiet = 9f;
        private bool _holding;

        /// <summary>Forgets everything (a new gun, a scene, a cutscene).</summary>
        public void Clear()
        {
            Up = 0f;
            Side = 0f;
            Climbed = 0f;
            _inUp = _inSide = _inTime = 0f;
            _stayUp = _staySide = 0f;
            _shiver = 0f;
            _quiet = 9f;
        }

        /// <summary>One shot: up and side in degrees, split by the maker into what returns and what stays.</summary>
        public void Kick(float up, float side, GunMakerFeel m)
        {
            if (m == null) return;
            // A climb the player has already been given is limited, so a long burst never ends in the sky.
            float room = Mathf.Clamp01(1f - Climbed / GunFeelRules.MaxClimb);
            float stay = up * m.Stay * room;
            float staySide = side * m.StaySide * room;
            _inUp += up - stay;
            _inSide += side - staySide;
            _stayUp += stay;
            _staySide += staySide;
            _inTime = Mathf.Max(0.01f, m.Push);
            _recover = m.Recover;
            if (m.Shiver > 0f)
            {
                _shiver = m.Shiver;
                _shiverT = 0f;
            }
            _quiet = 0f;
        }

        /// <summary>
        /// A steady push (the beam): holds the view "up" degrees higher while it is called every frame, and climbs slowly
        /// for makers whose kick stays.
        /// </summary>
        public void Hold(float up, float side, float dt, GunMakerFeel m)
        {
            if (m == null || !(dt > 0f)) return;
            float k = 1f - Mathf.Exp(-6f * dt);
            Up += (up - Up) * k;
            Side += (side - Side) * k;
            _stayUp += up * m.Stay * dt * Mathf.Clamp01(1f - Climbed / GunFeelRules.MaxClimb);
            _inTime = 0.05f;
            _recover = m.Recover;
            _quiet = 0f;
            _holding = true;
        }

        /// <summary>
        /// One frame. climbUp and climbSide are the degrees the view itself must move (the part that stays).
        /// </summary>
        public void Step(float dt, out float climbUp, out float climbSide)
        {
            climbUp = 0f;
            climbSide = 0f;
            if (!(dt > 0f)) return;
            _quiet += dt;
            // The kick arrives over its push time.
            float share = _inTime > 0f ? 1f - Mathf.Exp(-3f * dt / _inTime) : 1f;
            float a = _inUp * share, b = _inSide * share;
            _inUp -= a;
            _inSide -= b;
            Up += a;
            Side += b;
            climbUp = _stayUp * share;
            climbSide = _staySide * share;
            _stayUp -= climbUp;
            _staySide -= climbSide;
            Climbed += Mathf.Abs(climbUp) + Mathf.Abs(climbSide);
            if (!_holding)
            {
                float back = Mathf.Exp(-_recover * dt);
                Up *= back;
                Side *= back;
            }
            _holding = false;
            if (_quiet > GunFeelRules.BurstPause) Climbed = Mathf.MoveTowards(Climbed, 0f, dt * 12f);
            _shiverT += dt;
            if (_shiverT > 0.4f) _shiver = 0f;
        }

        /// <summary>The crystal shiver after a shot in degrees (dies out within 0.4 s).</summary>
        public float Shiver { get { return _shiver <= 0f ? 0f : _shiver * Mathf.Sin(_shiverT * 95f) * Mathf.Exp(-_shiverT * 9f); } }

        /// <summary>
        /// The player pulls down by "degrees" (positive is down). The part of the kick that would have come back by itself
        /// is used up first; returns that part, which the caller takes out of the view's own turn.
        /// </summary>
        public float PullDown(float degrees)
        {
            if (!(degrees > 0f)) return 0f;
            float eat = Mathf.Min(degrees, Mathf.Max(0f, Up));
            Up -= eat;
            Climbed = Mathf.Max(0f, Climbed - (degrees - eat));
            return eat;
        }

        /// <summary>The same sideways: degrees is the player's turn to the right; returns the signed part used up.</summary>
        public float PullSide(float degrees)
        {
            if (degrees == 0f || Side == 0f || (degrees > 0f) == (Side > 0f)) return 0f;
            float eat = Mathf.Min(Mathf.Abs(degrees), Mathf.Abs(Side));
            Side -= Mathf.Sign(Side) * eat;
            return Mathf.Sign(degrees) * eat;
        }
    }
}
