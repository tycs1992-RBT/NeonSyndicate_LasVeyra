using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The look of a crystal heart on the pet's body: the crystals, the glowing seams, the wings and the hide drift to the
    /// heart's colours in under half a second, and a small light in the same colour sits on its chest. The colours are
    /// values on the renderer, so a new heart never rebuilds the body. The heart a pet is born with shows its own natural
    /// colours. Nothing here runs when the new look is switched off.
    /// </summary>
    public sealed class PetHeartLook
    {
        private const float Seconds = 0.4f;

        private static readonly int HeartId = Shader.PropertyToID("_LookHeart");
        private static readonly int StainId = Shader.PropertyToID("_LookStain");

        private CompanionController _body;
        private Color _heart, _stain;
        private MaterialPropertyBlock _block;
        private Light _light;
        private float _flare;

        /// <summary>One frame: keeps the body in the heart's colours and the light alive.</summary>
        public void Tick(CompanionController body, WarFamily heart, float dt, bool calm)
        {
            if (body == null || body.Rig == null || body.Rig.Renderer == null || !LookMats.On)
            {
                if (_light != null) _light.enabled = false;
                _body = null;
                return;
            }
            bool born = PetHeartRules.Natural(body.Archetype) == heart;
            Color crystal = PetHeartRules.Crystal(heart), hide = PetHeartRules.Hide(heart);
            crystal.a = born ? 0f : 1f;
            hide.a = born ? 0f : PetHeartRules.HideShare(body.Archetype, heart);
            if (body != _body)
            {
                _body = body;
                _heart = crystal;
                _stain = hide;
                if (!born) Wear();
            }
            else
            {
                float step = dt / Seconds;
                bool moved = Drift(ref _heart, crystal, step);
                moved |= Drift(ref _stain, hide, step);
                if (moved) Wear();
            }
            _flare = Mathf.MoveTowards(_flare, 0f, dt * 2.2f);
            Shine(PetHeartRules.Crystal(heart), calm);
        }

        /// <summary>A short flare of the light (a strike, a new heart).</summary>
        public void Flare(float power) { _flare = Mathf.Max(_flare, Mathf.Clamp(power, 0f, 3f)); }

        /// <summary>Lets go of the body (it left or was rebuilt).</summary>
        public void Clear()
        {
            _body = null;
            _flare = 0f;
            if (_light != null) Object.Destroy(_light.gameObject);
            _light = null;
        }

        private void Wear()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            Renderer r = _body.Rig.Renderer;
            // Read first: the rig keeps its glow and its dissolve in the same block.
            r.GetPropertyBlock(_block);
            _block.SetColor(HeartId, _heart);
            _block.SetColor(StainId, _stain);
            r.SetPropertyBlock(_block);
        }

        private void Shine(Color c, bool calm)
        {
            if (_light == null)
            {
                GameObject go = new GameObject("Pet heart light");
                _light = go.AddComponent<Light>();
                _light.type = LightType.Point;
                _light.shadows = LightShadows.None;
                _light.range = 3.4f;
            }
            Transform cam = Game.Cam != null ? Game.Cam.transform : null;
            bool near = cam == null || (cam.position - _body.transform.position).sqrMagnitude < 38f * 38f;
            bool on = !_body.Hidden && near;
            if (_light.enabled != on) _light.enabled = on;
            if (!on) return;
            // Above the back and weak: right on the body a light burns the hide to plain white.
            _light.transform.position = _body.ChestPosition + Vector3.up * 1.05f;
            _light.color = c;
            float breathe = calm ? 1f : 0.9f + 0.1f * Mathf.Sin(Time.time * 2.3f);
            _light.intensity = 0.55f * breathe + (calm ? 0.4f : 1.1f) * _flare;
        }

        /// <summary>Moves a colour toward another one. Its strength is the alpha: nothing of a colour shows at zero.</summary>
        private static bool Drift(ref Color now, Color want, float step)
        {
            if (now.r == want.r && now.g == want.g && now.b == want.b && now.a == want.a) return false;
            if (want.a <= 0f)
            {
                now.a = Mathf.MoveTowards(now.a, 0f, step);
                if (now.a <= 0f) now = want;
                return true;
            }
            if (now.a <= 0f) now = new Color(want.r, want.g, want.b, 0f);
            now.r = Mathf.MoveTowards(now.r, want.r, step);
            now.g = Mathf.MoveTowards(now.g, want.g, step);
            now.b = Mathf.MoveTowards(now.b, want.b, step);
            now.a = Mathf.MoveTowards(now.a, want.a, step);
            return true;
        }
    }
}
