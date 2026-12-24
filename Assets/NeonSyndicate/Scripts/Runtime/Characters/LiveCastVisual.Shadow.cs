using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, Run 3: the shadow of a dressed townsperson. The tailored clothes, skin, face and hair are up to five fine
    /// pieces (35,000 triangles and more), and each would be drawn again for every ring of the sun's shadow map. The slim
    /// body underneath moves on the same bones, so it casts the shadow for all of them. The player keeps the full shadow.
    /// </summary>
    public sealed partial class LiveCastVisual
    {
        private bool _standIn;

        /// <summary>The shadow mode the body's owner asked for, whatever the stand-in has done to it.</summary>
        private ShadowCastingMode OwnerShadows()
        {
            if (_body == null) return ShadowCastingMode.On;
            return _standIn && _body.shadowCastingMode == ShadowCastingMode.ShadowsOnly ? ShadowCastingMode.On : _body.shadowCastingMode;
        }

        /// <summary>Lets the slim body stand in while this visual is shown with ordinary shadows, and steps back otherwise.</summary>
        private void KeepStandIn(LiveCastPresentation look)
        {
            bool wanted = LookMats.On && _body != null && !_bodyForcedPrior && look.HideBody && look.ShowVisual && look.Shadows == ShadowCastingMode.On
                && (Game.Player == null || _owner != Game.Player);
            if (wanted == _standIn)
            {
                // The owner switched its body back on: it must not show through the clothes.
                if (_standIn && _body.shadowCastingMode != ShadowCastingMode.ShadowsOnly) _body.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                return;
            }
            _applied = false;
            if (!wanted) { StepBack(); return; }
            _standIn = true;
            _body.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            _body.forceRenderingOff = false;
        }

        private void StepBack()
        {
            _standIn = false;
            if (_body == null) return;
            if (_body.shadowCastingMode == ShadowCastingMode.ShadowsOnly) _body.shadowCastingMode = ShadowCastingMode.On;
            _body.forceRenderingOff = _hidingBody || _bodyForcedPrior;
        }
    }
}
