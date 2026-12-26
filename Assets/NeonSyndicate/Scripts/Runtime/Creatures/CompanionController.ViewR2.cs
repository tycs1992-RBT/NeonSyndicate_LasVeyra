using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet and the camera: while Malik aims or fights, a flying pet climbs above the picture, and whatever part of a pet
    /// comes between the camera and him opens a window. Its shadow stays, so it never seems to be gone.
    /// </summary>
    public sealed partial class CompanionController
    {
        private static readonly int FadeId = Shader.PropertyToID("_LookFade"), HeroId = Shader.PropertyToID("_LookHero"), FoeId = Shader.PropertyToID("_LookFoe");
        private MaterialPropertyBlock _fadeBlock;
        private float _fade, _fadeSent;

        private static bool BusyR2 { get { return LookMats.On && (CombatDirector.InCombat || (Game.Player != null && Game.Player.Aiming)); } }

        /// <summary>The height a flyer wants while it follows.</summary>
        private float HoverR2 { get { return FightHoverNow(CompanionViewRules.Hover(Profile.HoverHeight, BusyR2 && Mode == CompanionMode.Follow && BuiltStage <= PetStageRules.Junior)); } }

        /// <summary>How wide the body counts when it looks for a place beside the player: a flyer brings its wings.</summary>
        private float ViewRadiusR2()
        {
            float r = Mathf.Max(0.15f, Profile.BodyRadius);
            return LookMats.On && Profile.Locomotion == CompanionLocomotion.Hover ? Mathf.Max(0.9f, r * 2f) : r;
        }

        private void LateUpdate()
        {
            if (Rig == null || Rig.Renderer == null) return;
            bool on = OpensWindow();
            if (!on && _fade <= 0f && _fadeSent <= 0f) return;
            _fade = Mathf.MoveTowards(_fade, on ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (on)
            {
                Vector3 him = Game.Player.ChestPosition, foe = FightFace;
                Shader.SetGlobalVector(HeroId, new Vector4(him.x, him.y, him.z, CompanionViewRules.HeroWindow));
                Shader.SetGlobalVector(FoeId, new Vector4(foe.x, foe.y, foe.z, FightSet ? CompanionViewRules.FoeWindow : 0f));
            }
            if (Mathf.Approximately(_fade, _fadeSent)) return;
            _fadeSent = _fade;
            if (_fadeBlock == null) _fadeBlock = new MaterialPropertyBlock();
            Rig.Renderer.GetPropertyBlock(_fadeBlock);
            _fadeBlock.SetFloat(FadeId, _fade);
            Rig.Renderer.SetPropertyBlock(_fadeBlock);
        }

        /// <summary>Whatever of it comes between the camera and Malik (or his enemy) vanishes there. Not in a scene with its own camera, not on his shoulder.</summary>
        private bool OpensWindow()
        {
            if (!LookMats.On || Game.Player == null || Game.Cam == null || Game.Cam.InCinematic || Mode == CompanionMode.Rescue || Perched || Ridden) return false;
            return Game.State == GameState.Playing && (Game.Bonds == null || !Game.Bonds.HeartWheelOpen);
        }
    }
}
