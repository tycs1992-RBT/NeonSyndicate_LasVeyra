using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Two quiet poses for taming: the kneel of a wild animal that gives up (the front goes down, the head sinks, the ears
    /// lie back) and the rest of a tame one at the den (the whole body lies low). The feet stay where they are.
    /// </summary>
    public sealed partial class CreaturePose
    {
        private float _kneelWeight, _lieWeight;

        /// <summary>Adds the kneel and the rest to the standing pose. They come in under half a second and leave as fast.</summary>
        private void KneelOverlay(ref CreaturePoseInput p, ref Overlay o, float dt)
        {
            _kneelWeight = Mathf.MoveTowards(_kneelWeight, Mathf.Clamp01(p.Kneel), dt * 2.4f);
            _lieWeight = Mathf.MoveTowards(_lieWeight, _speed > 0.3f || p.Flying ? 0f : Mathf.Clamp01(p.Lie), dt * 1.4f);
            if (_kneelWeight <= 0f && _lieWeight <= 0f) return;
            float w = _kneelWeight * _kneelWeight * (3f - 2f * _kneelWeight), l = _lieWeight * _lieWeight * (3f - 2f * _lieWeight);
            float breath = Mathf.Sin(_clock * 3.1f), slow = Mathf.Sin(_clock * 1.3f);
            o.CrouchFront += w * (KneelFront + 0.03f * breath);
            o.Crouch += w * KneelAll + l * (LieAll + 0.02f * slow);
            o.NeckPitch += w * 20f + l * 14f;
            o.HeadPitch += w * (12f + 1.5f * breath) + l * 6f;
            o.EarsBack += w * 0.8f + l * 0.3f;
            o.TailPitch -= w * 10f + l * 2f;
            o.WingSpread = Mathf.Max(o.WingSpread, w * 0.10f);
        }

        // Shares of 30 percent of the leg length each.
        private const float KneelFront = 1.25f, KneelAll = 0.25f, LieAll = 1.6f;
    }
}
