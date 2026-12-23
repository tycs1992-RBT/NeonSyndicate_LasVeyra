using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What a hover bike shows while the player does tricks: only the model and the rider turn, around a point between them.
    /// The physics body stays upright all the time, so the bike is under control the moment it lands.
    /// </summary>
    public sealed partial class Vehicle
    {
        private static readonly Vector3 TrickPivot = new Vector3(0f, 0.75f, 0f);
        private Quaternion _trickTurn = Quaternion.identity;
        private bool _trickOn;
        private float _trickGrace, _trickWobble, _trickWobbleAt;
        private Vector3 _trickMoved, _trickAt;

        /// <summary>True while a trick turns the model in the air (steering and throttle do not tip the body then).</summary>
        public bool Tricking { get { return _trickOn; } }

        /// <summary>True for a moment around a landing: the held handbrake does not start a slide yet.</summary>
        public bool TrickGrace { get { return Time.time < _trickGrace; } }

        private bool TrickShown { get { return _trickOn || Quaternion.Angle(_trickTurn, Quaternion.identity) > 0.5f; } }

        /// <summary>Turns the model of the bike and its riders for this frame.</summary>
        public void ShowTrick(Quaternion turn)
        {
            _trickOn = true;
            _trickTurn = turn;
            _trickGrace = Time.time + 0.4f;
        }

        /// <summary>Ends a trick: what is left of the turn goes back quickly, and a bad landing shakes the bike for a second (degrees).</summary>
        public void EndTrick(float wobble)
        {
            _trickOn = false;
            _trickWobble = wobble;
            _trickWobbleAt = Time.time;
        }

        private void TrickVisual(float dt)
        {
            Transform root = Parts.LeanRoot;
            // The hover bob writes the position every frame; when it did not, take our own move back first.
            Vector3 at = root.localPosition;
            if (_trickMoved != Vector3.zero && at == _trickAt) at -= _trickMoved;
            _trickMoved = Vector3.zero;
            float shake = 0f;
            float t = Time.time - _trickWobbleAt;
            if (_trickWobble > 0f)
            {
                if (t > 1.2f) _trickWobble = 0f;
                else shake = Mathf.Sin(t * 19f) * Mathf.Exp(-3.2f * t) * _trickWobble;
            }
            if (!_trickOn && _trickTurn != Quaternion.identity) _trickTurn = Quaternion.RotateTowards(_trickTurn, Quaternion.identity, 800f * dt);
            if (!TrickShown && shake == 0f)
            {
                root.localPosition = at;
                return;
            }
            Quaternion turn = _trickTurn * Quaternion.Euler(0f, 0f, shake);
            root.localRotation = turn * root.localRotation;
            _trickMoved = TrickPivot - turn * TrickPivot;
            _trickAt = at + _trickMoved;
            root.localPosition = _trickAt;
            _trickAt = root.localPosition;
        }

        /// <summary>The rotation of the seats: upright, or turned with the bike during a trick.</summary>
        private Quaternion SeatTurn()
        {
            return TrickShown ? transform.rotation * _trickTurn : transform.rotation;
        }
    }
}
