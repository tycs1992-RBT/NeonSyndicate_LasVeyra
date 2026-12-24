using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the last hits did to this body: the way it reels and a short flinch that fades by itself.</summary>
    public sealed partial class HumanoidAnimator
    {
        private Vector3 _reelDir, _flinchDir;
        private float _reelPower, _reelAt = -9f, _flinchPower, _flinchAt = -9f;
        private const float ReelMemory = 2.2f, FlinchSeconds = 0.26f;
        /// <summary>The jolt of the pose at strength 1 turns head and chest by about this many degrees.</summary>
        private const float JoltDegrees = 16f;
        private HitFeel _feel;
        private float _feelAt = -9f;

        /// <summary>The next stagger goes this way (world direction of the push).</summary>
        public void ReelFrom(Vector3 worldPush, float power)
        {
            _reelDir = ToRoot(worldPush);
            _reelPower = power;
            _reelAt = Time.time;
        }

        /// <summary>A short jolt on top of the current pose.</summary>
        public void FlinchFrom(Vector3 worldPush, float power)
        {
            float left = FlinchLeft();
            if (left * _flinchPower > power) return;
            _flinchDir = ToRoot(worldPush);
            _flinchPower = power;
            _flinchAt = Time.time;
        }

        /// <summary>
        /// The jolt of a landed blow, by its weight: head and chest are thrown away from it and come back. It starts almost
        /// at its peak, because the world stands still for a moment right after the hit and the picture must show it.
        /// </summary>
        public void FlinchFrom(Vector3 worldPush, HitFeel feel)
        {
            _flinchDir = ToRoot(worldPush);
            _feel = feel;
            _feelAt = Time.time - FeelRules.SnapSeconds * 0.8f;
        }

        /// <summary>How strongly the body reels now (0 when the last hit is long gone).</summary>
        public float ReelPower { get { return Time.time - _reelAt < ReelMemory ? _reelPower : 0f; } }

        private float FlinchLeft() { return Mathf.Clamp01(1f - (Time.time - _flinchAt) / FlinchSeconds); }

        private Vector3 ToRoot(Vector3 world)
        {
            Vector3 d = Quaternion.Inverse(transform.rotation) * world;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.back;
        }

        private void ImpactInput(ref PoseInput p)
        {
            p.StaggerDir = _reelDir;
            p.StaggerPower = ReelPower;
            float left = FlinchLeft();
            p.FlinchDir = _flinchDir;
            p.FlinchPower = left <= 0f ? 0f : _flinchPower * Mathf.Sin(Mathf.PI * Mathf.Sqrt(1f - left));
            p.FlinchPower = Mathf.Max(p.FlinchPower, FeelRules.Flinch(_feel, Time.time - _feelAt) / JoltDegrees);
        }
    }
}
