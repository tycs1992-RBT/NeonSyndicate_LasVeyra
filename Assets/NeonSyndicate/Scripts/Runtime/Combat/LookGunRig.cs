using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The life in a maker's gun while somebody holds it. The weapons runtime feeds it the same numbers as the crystal foci:
    /// the heart brightens as a shot charges and the loose pieces draw in, the shot throws them apart and pushes the front
    /// back, a running beam keeps it bright and too much heat turns its light red. LookGun.shader draws all of it from one
    /// vector, so no part of the scene moves and nothing is made per frame. A few metres away the gun wears its mesh of few
    /// faces.
    /// </summary>
    public sealed class LookGunRig : CrystalFocusRig
    {
        private static readonly int LifeId = Shader.PropertyToID("_Life");

        /// <summary>Beyond this many metres the gun wears few faces, and all of them again a little nearer.</summary>
        public const float FarFrom = 9f, NearAgain = 7.5f;

        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private Mesh _near, _far;
        private System.Func<Mesh> _make;
        private int _wait;
        private bool _isFar;
        private MaterialPropertyBlock _block;
        private Vector4 _life, _shown;

        /// <summary>One shot.</summary>
        public override void Pulse()
        {
            _life.y = 1f;
        }

        /// <summary>The mesh of this gun and the maker of its mesh of few faces; without the second it always wears the first.</summary>
        public void Levels(Mesh near, System.Func<Mesh> far)
        {
            _near = near;
            _far = null;
            _make = far;
            _wait = 0;
        }

        private void Choose()
        {
            _wait = 8 + (GetInstanceID() & 7);
            Transform eye = Game.Cam != null ? Game.Cam.transform : (Camera.main != null ? Camera.main.transform : null);
            if (eye == null) return;
            float away = (eye.position - transform.position).sqrMagnitude, edge = _isFar ? NearAgain : FarFrom;
            bool far = away > edge * edge;
            if (far == _isFar) return;
            if (_filter == null) _filter = GetComponent<MeshFilter>();
            if (_filter == null) return;
            if (far && _far == null) _far = _make();
            if (far && _far == null) { _make = null; return; }
            _isFar = far;
            _filter.sharedMesh = far ? _far : _near;
        }

        private void LateUpdate()
        {
            if (_make != null && --_wait <= 0) Choose();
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
