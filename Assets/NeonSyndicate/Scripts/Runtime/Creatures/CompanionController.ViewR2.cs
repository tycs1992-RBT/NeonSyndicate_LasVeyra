using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet and the camera: while Malik aims or fights, a flying pet climbs above the picture, and whatever of a pet still
    /// hangs in front of the camera dissolves until it has moved on. Its shadow stays, so it never seems to be gone.
    /// </summary>
    public sealed partial class CompanionController
    {
        private static readonly int FadeId = Shader.PropertyToID("_LookFade");
        private MaterialPropertyBlock _fadeBlock;
        private float _fade, _fadeSent;

        private static bool BusyR2 { get { return LookMats.On && (CombatDirector.InCombat || (Game.Player != null && Game.Player.Aiming)); } }

        /// <summary>The height a flyer wants while it follows.</summary>
        private float HoverR2 { get { return CompanionViewRules.Hover(Profile.HoverHeight, BusyR2 && Mode == CompanionMode.Follow); } }

        /// <summary>How wide the body counts when it looks for a place beside the player: a flyer brings its wings.</summary>
        private float ViewRadiusR2()
        {
            float r = Mathf.Max(0.15f, Profile.BodyRadius);
            return LookMats.On && Profile.Locomotion == CompanionLocomotion.Hover ? Mathf.Max(0.9f, r * 2f) : r;
        }

        private void LateUpdate()
        {
            if (Rig == null || Rig.Renderer == null) return;
            float want = WantedFadeR2();
            if (want <= 0f && _fade <= 0f && _fadeSent <= 0f) return;
            _fade = Mathf.MoveTowards(_fade, want, Time.unscaledDeltaTime * (want > _fade ? 6f : 2.5f));
            float send = Mathf.Round(_fade * 32f) / 32f;
            if (Mathf.Approximately(send, _fadeSent)) return;
            _fadeSent = send;
            if (_fadeBlock == null) _fadeBlock = new MaterialPropertyBlock();
            Rig.Renderer.GetPropertyBlock(_fadeBlock);
            _fadeBlock.SetFloat(FadeId, send);
            Rig.Renderer.SetPropertyBlock(_fadeBlock);
        }

        private float WantedFadeR2()
        {
            PlayerController pl = Game.Player;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            if (!LookMats.On || cam == null || pl == null || Mode != CompanionMode.Follow) return 0f;
            if (Game.State != GameState.Playing || (Game.Bonds != null && Game.Bonds.HeartWheelOpen)) return 0f;
            return CompanionViewRules.Fade(cam.transform.position, cam.transform.forward, pl.ChestPosition, transform.position + Vector3.up * (Profile.BodyHeight * 0.5f),
                CompanionViewRules.Span(Profile.BodyRadius, Profile.Locomotion == CompanionLocomotion.Hover), BusyR2);
        }
    }
}
