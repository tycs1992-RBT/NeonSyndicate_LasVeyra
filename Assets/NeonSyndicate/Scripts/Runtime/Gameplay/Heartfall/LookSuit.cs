using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A made body (Resources/Look/Beasts/one_[file]) worn by any person of the battle on their own bones: the Wardens, the one
    /// body two of them become, and the Echoes. The person's attacks and steps go on as they were; jaw, wings and tail move here.
    /// Taking it off gives the person their own body back.
    /// </summary>
    [DefaultExecutionOrder(2005)]
    public sealed class LookSuit : MonoBehaviour
    {
        private static readonly int HeartId = Shader.PropertyToID("_LookHeart"), StainId = Shader.PropertyToID("_LookStain"), GlowId = Shader.PropertyToID("_Glow"), FlashId = Shader.PropertyToID("_HitFlash");

        private static readonly int GlassHeartId = Shader.PropertyToID("_HeartColor"), GlassHotId = Shader.PropertyToID("_HotColor"), GlassGlowId = Shader.PropertyToID("_EmissionColor");

        private NpcController _n;
        private HumanoidRig _rig;
        private SkinnedMeshRenderer _skin;
        private Mesh _mesh;
        private Transform[] _added;
        private readonly Quaternion[] _turn = new Quaternion[OneBodyRig.Count];
        private readonly Vector3[] _size = new Vector3[OneBodyRig.Count];
        private readonly List<Renderer> _gear = new List<Renderer>();
        private MaterialPropertyBlock _block;
        private OneBodyMove _move;
        private WarFamily _family;
        private bool _hidden, _tinted, _ownLight;
        private Color _light, _glassHeart, _glassHot, _glassGlow;
        private bool _glass;
        private float _age, _burn, _roar, _yaw, _turnRate, _full = 1f, _open = 0.3f;
        private float _heart = 1f, _stain, _glow = 1f;
        private Vector3 _was;

        /// <summary>The renderer of the worn body (for light, cracks and fading).</summary>
        public Renderer Skin { get { return _skin; } }

        /// <summary>The last bone of the tail (the end of a thread), or null once the body is taken off.</summary>
        public Transform TailTip { get { return _added != null && _added.Length > 0 ? _added[_added.Length - 1] : null; } }

        /// <summary>
        /// Puts the body on. File: the name after "one_" (warden_kaerd, echo_onn); kind: the pet whose frame the 62 bones follow;
        /// look: the colours (null: those of a grown pet of that kind); size: how large the person grows (1 stays).
        /// Null when the made body is not on this PC or the person has too few bones: the caller goes on without it.
        /// </summary>
        public static LookSuit Wear(NpcController n, string file, string kind, CreatureLook look, WarFamily family, float size)
        {
            if (n == null || string.IsNullOrEmpty(file) || n.Rig == null || n.Rig.Bones == null || n.Rig.Bones.Length < RigLayout.BoneCount || n.Rig.Layout == null) return null;
            Mesh mesh = null;
            try
            {
                if (look == null) look = CompanionLooks.For(kind, 7, 3);
                if (look == null) return null;
                mesh = LookBeast.One(file, look, OneBodyRig.Rest(kind, n.Rig.Layout), true);
            }
            catch (System.Exception e) { Log.Warn("Look suit: " + file + " failed: " + e.Message); }
            if (mesh == null) return null;
            LookSuit old = n.GetComponentInChildren<LookSuit>();
            if (old != null) old.Restore();
            GameObject go = new GameObject("Look suit " + file) { layer = n.gameObject.layer };
            go.transform.SetParent(n.transform, false);
            LookSuit suit = go.AddComponent<LookSuit>();
            suit.Begin(n, kind, look, family, Mathf.Clamp(size, 0.5f, 3f), mesh);
            if (old != null) Destroy(old.gameObject);
            return suit;
        }

        private void Begin(NpcController n, string kind, CreatureLook look, WarFamily family, float size, Mesh mesh)
        {
            _n = n;
            _rig = n.Rig;
            _mesh = mesh;
            _family = family;
            _full = size;
            _was = n.transform.position;
            _yaw = n.transform.eulerAngles.y;
            Vector3[] local = OneBodyRig.Local(kind, _rig.Layout);
            Transform[] bones = new Transform[OneBodyRig.Count];
            for (int i = 0; i < RigLayout.BoneCount; i++)
            {
                bones[i] = _rig.Bones[i];
                if (i > 0) bones[i].localPosition = local[i];
            }
            _added = new Transform[OneBodyRig.Count - RigLayout.BoneCount];
            for (int i = RigLayout.BoneCount; i < bones.Length; i++)
            {
                Transform t = new GameObject(OneBodyRig.Names[i]).transform;
                t.SetParent(bones[OneBodyRig.Parent[i]], false);
                t.localPosition = local[i];
                bones[i] = t;
                _added[i - RigLayout.BoneCount] = t;
            }
            GameObject skin = new GameObject("Skin") { layer = gameObject.layer };
            skin.transform.SetParent(transform, false);
            _skin = skin.AddComponent<SkinnedMeshRenderer>();
            _skin.sharedMesh = mesh;
            _skin.bones = bones;
            _skin.rootBone = _rig.Hips;
            Material m = CreatureSurfaceH8S.For(look);
            _skin.sharedMaterial = m != null ? m : Mats.CharacterMaterial;
            _skin.localBounds = new Bounds(new Vector3(0f, 0.2f, -0.2f), new Vector3(5.4f, 4.4f, 5.0f));
            _skin.quality = SkinQuality.Bone4;
            _skin.skinnedMotionVectors = true;
            _n.Morphed = true;
            Hide();
            Move(0f);
        }

        /// <summary>The jaw stays open for a moment.</summary>
        public void Roar(float seconds) { _roar = Mathf.Max(_roar, seconds); }

        /// <summary>A flash of the family's light over the whole body, 0 to 1.</summary>
        public void Burn(float power) { _burn = Mathf.Max(_burn, Mathf.Clamp01(power)); }

        /// <summary>How far the wings stand open from now on, 0 folded to 1 wide (0.3 at rest).</summary>
        public void Open(float k) { _open = Mathf.Clamp01(k); }

        /// <summary>The colour of the light in its crystal from now on, in place of the family's own (the Echoes).</summary>
        public void Light(Color colour)
        {
            _light = colour;
            _ownLight = true;
        }

        /// <summary>
        /// Paints the body from now on: heart is the strength of the family's light in the crystal hearts and seams (1 plain, 2 burning),
        /// stain how far a dark stone coat lies over the hide (0 none to 1), glow the strength of everything that shines.
        /// </summary>
        public void Tint(float heart, float stain, float glow)
        {
            _heart = Mathf.Max(0f, heart);
            _stain = Mathf.Clamp01(stain);
            _glow = Mathf.Max(0f, glow);
            _tinted = true;
        }

        /// <summary>The body is of living crystal from now on: this glass with a burning heart lies in place of the hide.</summary>
        public void Glass(Material m)
        {
            if (m == null || _skin == null || !m.HasProperty(GlassHeartId)) return;
            _skin.sharedMaterial = m;
            _glassHeart = m.GetColor(GlassHeartId);
            _glassHot = m.GetColor(GlassHotId);
            _glassGlow = m.GetColor(GlassGlowId);
            _glass = true;
        }

        private static Color Times(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        /// <summary>Gives the person their own body back.</summary>
        public void End()
        {
            Restore();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Restore();
            if (_mesh != null) Destroy(_mesh);
        }

        private void Restore()
        {
            if (_added == null) return;
            for (int i = 0; i < _added.Length; i++) if (_added[i] != null) Destroy(_added[i].gameObject);
            _added = null;
            if (_skin != null) _skin.enabled = false;
            for (int i = 0; i < _gear.Count; i++) if (_gear[i] != null) _gear[i].forceRenderingOff = false;
            _gear.Clear();
            if (_n != null)
            {
                _n.Morphed = false;
                if (_n.Anim != null) _n.Anim.Grow = 1f;
            }
            if (_rig == null || _rig.Bones == null) return;
            if (_rig.Body != null && _hidden) _rig.Body.forceRenderingOff = false;
            _hidden = false;
            if (_rig.BindPositions == null) return;
            for (int i = 1; i < _rig.Bones.Length; i++) if (_rig.Bones[i] != null) _rig.Bones[i].localPosition = _rig.BindPositions[i];
            if (_rig.Hips != null) _rig.Hips.localScale = Vector3.one;
        }

        /// <summary>The person's own body and the crystal on arms and chest rest while this one is worn.</summary>
        private void Hide()
        {
            if (_rig.Body != null && !_rig.Body.forceRenderingOff)
            {
                _rig.Body.forceRenderingOff = true;
                _hidden = true;
            }
            HideUnder(_rig.ForearmL);
            HideUnder(_rig.ForearmR);
            HideUnder(_rig.HandL);
            HideUnder(_rig.HandR);
            HideUnder(_rig.Chest);
            HideUnder(_rig.UpperArmL);
            HideUnder(_rig.UpperArmR);
            HideUnder(_rig.Head);
        }

        private void HideUnder(Transform t)
        {
            if (t == null) return;
            MeshRenderer[] all = t.GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < all.Length; i++)
            {
                MeshRenderer r = all[i];
                if (r == null || r.forceRenderingOff || _gear.Contains(r)) continue;
                r.forceRenderingOff = true;
                _gear.Add(r);
            }
        }

        private static Color StoneOf(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.20f, 0.12f, 0.08f);
                case WarFamily.Storm: return new Color(0.16f, 0.19f, 0.22f);
                case WarFamily.Void: return new Color(0.07f, 0.06f, 0.10f);
                default: return new Color(0.62f, 0.60f, 0.55f);
            }
        }

        private void LateUpdate()
        {
            if (_n == null || _rig == null || _rig.Hips == null || _added == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            _age += dt;
            if (_n.Anim != null) _n.Anim.Grow = _full > 1.001f || _full < 0.999f ? OneRules.Growing(_age / OneRules.ChangeSeconds, _full) : 1f;
            if (dt > 0f) Move(dt);
            _burn = Mathf.MoveTowards(_burn, 0f, dt * 1.7f);
            if (_block == null) _block = new MaterialPropertyBlock();
            _skin.GetPropertyBlock(_block);
            _block.SetFloat(FlashId, _burn > 0.01f ? HitTint.Pack(_burn, (int)_family + 1) : 0f);
            if (_tinted)
            {
                Color light = _ownLight ? _light : MarkFusionRules.FamilyColor(_family), stone = StoneOf(_family);
                float breath = 0.5f + 0.5f * Mathf.Sin(_age * 2.1f);
                float k = _heart * (0.8f + 0.4f * breath);
                _block.SetColor(HeartId, new Color(light.r * k, light.g * k, light.b * k, 1f));
                _block.SetColor(StainId, new Color(stone.r, stone.g, stone.b, _stain));
                _block.SetFloat(GlowId, _glow * (0.85f + 0.3f * breath));
            }
            if (_glass)
            {
                // Its heart breathes, flares when it is hit and sinks when it lies down.
                float k = _heart * (0.85f + 0.15f * Mathf.Sin(_age * 2.1f)) + 1.6f * _burn;
                _block.SetColor(GlassHeartId, Times(_glassHeart, k));
                _block.SetColor(GlassHotId, Times(_glassHot, k));
                _block.SetColor(GlassGlowId, Times(_glassGlow, _glow + 1.2f * _burn));
            }
            _skin.SetPropertyBlock(_block);
        }

        private void Move(float dt)
        {
            HumanoidAnimator a = _n.Anim;
            Vector3 now = _n.transform.position;
            float along = dt > 0f ? MathUtil.Flat(now - _was).magnitude / dt : 0f, yaw = _n.transform.eulerAngles.y;
            if (dt > 0f) _turnRate = Mathf.Lerp(_turnRate, Mathf.Clamp(Mathf.DeltaAngle(_yaw, yaw) / dt, -420f, 420f), MathUtil.Damp(7f, dt));
            _was = now;
            _yaw = yaw;
            _roar = Mathf.Max(0f, _roar - dt);
            bool strikes = a != null && a.AttackT >= 0f;
            _move.Open = Mathf.MoveTowards(_move.Open, _open, dt * 2.5f);
            _move.Wave += dt * (1.7f + Mathf.Min(5f, along * 0.45f));
            _move.WaveSize = Mathf.MoveTowards(_move.WaveSize, along > 1f ? 0.85f : 0.55f, dt * 2f);
            _move.Bend = Mathf.Clamp(-_turnRate * 0.16f, -55f, 55f);
            _move.Lift = Mathf.MoveTowards(_move.Lift, Mathf.Lerp(14f, 44f, Mathf.InverseLerp(2f, 9f, along)), dt * 130f);
            _move.Jaw = Mathf.MoveTowards(_move.Jaw, _roar > 0f ? 1f : strikes ? 0.5f : 0.08f, dt * 6f);
            OneBodyRig.Pose(in _move, _turn, _size);
            for (int i = 0; i < _added.Length; i++)
            {
                _added[i].localRotation = _turn[RigLayout.BoneCount + i];
                _added[i].localScale = _size[RigLayout.BoneCount + i];
            }
        }
    }
}
