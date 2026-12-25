using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The life in a maker's gun while somebody holds it. The weapons runtime feeds it the same numbers as the crystal foci:
    /// the heart brightens as a shot charges and the loose pieces draw in, the shot throws them apart and pushes the front
    /// back, a running beam keeps it bright and too much heat turns its light red. LookGun.shader draws all of it from one
    /// vector, so no part of the scene moves and nothing is made per frame.
    /// </summary>
    public sealed class LookGunRig : CrystalFocusRig
    {
        private static readonly int LifeId = Shader.PropertyToID("_Life");

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Vector4 _life, _shown;

        /// <summary>One shot.</summary>
        public override void Pulse()
        {
            _life.y = 1f;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            _life = Step(_life, Charge, Firing, Heat, Overheated, dt);
            if ((_life - _shown).sqrMagnitude < 0.00005f && (_life != Vector4.zero || _shown == Vector4.zero)) return;
            if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
            if (_renderer == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            _shown = _life;
            if (_life == Vector4.zero)
            {
                // At rest it goes back to being drawn together with the other guns.
                _renderer.SetPropertyBlock(null);
                return;
            }
            _block.SetVector(LifeId, _life);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>One step of the four numbers: x charge, y kick of the last shot, z running, w too hot. All 0 to 1.</summary>
        public static Vector4 Step(Vector4 now, float charge, bool firing, float heat, bool tooHot, float dt)
        {
            now.x = Mathf.MoveTowards(now.x, Mathf.Clamp01(charge), dt * 9f);
            now.y = Mathf.MoveTowards(now.y * Mathf.Exp(-dt * 9f), 0f, dt * 0.05f);
            now.z = Mathf.MoveTowards(now.z, firing ? 1f : 0f, dt * (firing ? 10f : 5f));
            now.w = Mathf.MoveTowards(now.w, tooHot ? 1f : Mathf.Clamp01(heat - 0.55f) * 0.9f, dt * 3f);
            return now;
        }
    }
}
