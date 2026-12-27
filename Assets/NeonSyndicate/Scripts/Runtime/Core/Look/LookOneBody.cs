using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The body he has while he and a grown pet are one (made in Blender, tools/look/blender/stages/one). With a Master the whole of
    /// him changes and stands a head taller; with a Senior the arms, the back and the crest of the pet grow on him. The skin hangs on
    /// his own bones, so every move and every hand shape of his goes on; the jaw, the wings and the tail it brings along move here,
    /// by OneBodyRig. It takes the colours of the pet and of the crystal heart it wears, and leaves him as it found him.
    /// </summary>
    [DefaultExecutionOrder(2005)]
    public sealed class LookOneBody : MonoBehaviour
    {
        private static readonly int HeartId = Shader.PropertyToID("_LookHeart"), StainId = Shader.PropertyToID("_LookStain");
        private static readonly int FlashId = Shader.PropertyToID("_HitFlash"), GlowId = Shader.PropertyToID("_Glow");
        private static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>(StringComparer.Ordinal);

        private PlayerController _p;
        private HumanoidRig _rig;
        private SkinnedMeshRenderer _skin, _hidden;
        private bool _hiddenBefore, _whole;
        private readonly System.Collections.Generic.List<Renderer> _gear = new System.Collections.Generic.List<Renderer>();
        private string _archetype = "";
        private Transform[] _added;
        private readonly Quaternion[] _turn = new Quaternion[OneBodyRig.Count];
        private readonly Vector3[] _size = new Vector3[OneBodyRig.Count];
        private MaterialPropertyBlock _block, _his;
        private Color _heart, _stain;
        private int _crystal;
        private OneBodyMove _move;
        private float _age, _burn = 1f, _roar, _yaw, _turnRate, _wasUp;
        private float _tall, _wantTall, _tallIn;

        /// <summary>How far the wings want to be open on the ground (0 to 1): a fight, a volley, a strike.</summary>
        public float Spread;
        /// <summary>True for the whole body of a Master, false for the parts a Senior gives him.</summary>
        public bool Whole { get { return _whole; } }

        /// <summary>Forgets the bodies that were made (called with the other looks of the beasts).</summary>
        public static void ResetStatics() { Made.Clear(); }

        /// <summary>
        /// Puts the body on him: depth 3 the whole of it, depth 2 the arms, the back and the crest. Null when there is no such body on
        /// this PC (the old Bond Form is shown then).
        /// </summary>
        public static LookOneBody Show(PlayerController p, CompanionController pet, int depth, WarFamily heart)
        {
            Mesh mesh = MeshFor(p, pet, depth);
            if (mesh == null || pet.Rig.Renderer == null) return null;
            GameObject go = new GameObject("One body") { layer = p.gameObject.layer };
            go.transform.SetParent(p.transform, false);
            LookOneBody body = go.AddComponent<LookOneBody>();
            body.Begin(p, pet, mesh, depth >= 3);
            body.Heart(heart);
            return body;
        }

        /// <summary>Makes the body ahead of time, so that the first change does not stop the game for a moment. True when it is there.</summary>
        public static bool Ready(PlayerController p, CompanionController pet, int depth) { return MeshFor(p, pet, depth) != null; }

        private static Mesh MeshFor(PlayerController p, CompanionController pet, int depth)
        {
            if (depth < 2 || p == null || p.Rig == null || p.Rig.Bones == null || p.Rig.Bones.Length < RigLayout.BoneCount || p.Rig.Layout == null) return null;
            if (pet == null || pet.Rig == null || pet.Rig.Body == null || pet.Rig.Body.Look == null) return null;
            string key = pet.Archetype + (depth >= 3 ? ".whole" : ".part");
            Mesh mesh;
            if (Made.TryGetValue(key, out mesh) && mesh != null) return mesh;
            mesh = LookBeast.One(pet.Archetype, pet.Rig.Body.Look, OneBodyRig.Rest(depth >= 3 ? pet.Archetype : "", p.Rig.Layout), depth >= 3);
            Made[key] = mesh;
            return mesh;
        }

        private void Begin(PlayerController p, CompanionController pet, Mesh mesh, bool whole)
        {
            _p = p;
            _rig = p.Rig;
            _whole = whole;
            _archetype = pet.Archetype;
            _yaw = p.Yaw;
            Vector3[] local = OneBodyRig.Local(whole ? _archetype : "", _rig.Layout);
            Transform[] bones = new Transform[OneBodyRig.Count];
            for (int i = 0; i < RigLayout.BoneCount; i++)
            {
                bones[i] = _rig.Bones[i];
                if (whole && i > 0) bones[i].localPosition = local[i];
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
            _skin.sharedMaterial = CreatureRig.MaterialFor(pet.Rig.Body, pet.Rig.Renderer.sharedMesh);
            _skin.localBounds = new Bounds(new Vector3(0f, 0.2f, -0.2f), new Vector3(5.4f, 4.4f, 5.0f));
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone4;
            _skin.skinnedMotionVectors = true;
            _skin.receiveShadows = true;
            _p.MorphDepth = whole ? 3 : 2;
            _p.Morphed = whole;
            Hide();
            _move.Open = 1f;
            Move(0f);
            Paint();
        }

        /// <summary>The crystal heart colours the crystals, the seams and a part of the hide, as it does on the pet.</summary>
        public void Heart(WarFamily f)
        {
            bool born = PetHeartRules.Natural(_archetype) == f;
            _heart = PetHeartRules.Crystal(f);
            _stain = PetHeartRules.Hide(f);
            _heart.a = born ? 0f : 1f;
            _stain.a = born ? 0f : PetHeartRules.HideShare(_archetype, f);
            _crystal = (int)f + 1;
            Paint();
        }

        /// <summary>The jaw opens and the wings flare for a moment (the change, a strike of the pet out of him).</summary>
        public void Roar(float seconds) { _roar = Mathf.Max(_roar, seconds); }

        /// <summary>A flash of the heart's crystal over the whole body, 0 to 1.</summary>
        public void Burn(float power) { _burn = Mathf.Max(_burn, Mathf.Clamp01(power)); }

        /// <summary>Gives him his own body back, at once.</summary>
        public void End()
        {
            Restore();
            Destroy(gameObject);
        }

        private void OnDestroy() { Restore(); }

        private void Restore()
        {
            if (_added == null) return;
            for (int i = 0; i < _added.Length; i++) if (_added[i] != null) Destroy(_added[i].gameObject);
            _added = null;
            if (_skin != null) _skin.enabled = false;
            if (_hidden != null) _hidden.forceRenderingOff = _hiddenBefore;
            _hidden = null;
            for (int i = 0; i < _gear.Count; i++) if (_gear[i] != null) _gear[i].forceRenderingOff = false;
            _gear.Clear();
            if (_p != null)
            {
                _p.MorphDepth = 0;
                _p.Morphed = false;
                if (_p.Anim != null) _p.Anim.Grow = 1f;
            }
            if (!_whole || _rig == null || _rig.Bones == null || _rig.BindPositions == null) return;
            for (int i = 1; i < _rig.Bones.Length; i++) if (_rig.Bones[i] != null) _rig.Bones[i].localPosition = _rig.BindPositions[i];
            if (_rig.Hips != null) _rig.Hips.localScale = Vector3.one;
        }

        /// <summary>His own made body is not drawn while the whole one stands there (the imported body goes by CharacterBase.Morphed).</summary>
        private void Hide()
        {
            if (!_whole || _rig.Body == null) return;
            if (_hidden != _rig.Body)
            {
                _hidden = _rig.Body;
                _hiddenBefore = _hidden.forceRenderingOff;
            }
            if (!_hidden.forceRenderingOff) _hidden.forceRenderingOff = true;
            if (_gear.Count > 0) return;
            // The crystals of his armour rest as well: the new body has its own.
            foreach (Renderer r in _p.GetComponentsInChildren<Renderer>())
            {
                if (!r.name.StartsWith(LookPower.GearTag, System.StringComparison.Ordinal)) continue;
                r.forceRenderingOff = true;
                _gear.Add(r);
            }
        }

        private void LateUpdate()
        {
            if (_p == null || _rig == null || _rig.Hips == null || _added == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            Hide();
            _age += dt;
            if (_whole && _p.Anim != null) _p.Anim.Grow = OneRules.Growing(_age / OneRules.ChangeSeconds, Sized(dt));
            // First person hides the body or keeps only its shadow: the new one follows the old one's switches.
            if (_rig.Body != null)
            {
                bool shown = _rig.Body.enabled;
                ShadowCastingMode shadows = _rig.Body.shadowCastingMode;
                if (_skin.enabled != shown) _skin.enabled = shown;
                if (_skin.shadowCastingMode != shadows) _skin.shadowCastingMode = shadows;
            }
            if (dt > 0f) Move(dt);
            _burn = Mathf.MoveTowards(_burn, 0f, dt * 1.7f);
            Paint();
        }

        /// <summary>His size: a giant under the open sky, as large as fits under a roof or a gate. Looked at five times a second, taken on softly.</summary>
        private float Sized(float dt)
        {
            _tallIn -= dt;
            if (_tallIn <= 0f)
            {
                bool first = _tall <= 0f;
                _tallIn = 0.2f;
                Vector3 at = _p.transform.position + Vector3.up;
                float most = OneRules.Tall(OneRules.Size(_archetype)) + 0.3f, roof = most;
                RaycastHit hit;
                if (Physics.SphereCast(at, 0.4f, Vector3.up, out hit, most, Layers.WorldMask, QueryTriggerInteraction.Ignore)) roof = 1f + hit.distance + 0.4f;
                Vector3 v = MathUtil.Flat(_p.Velocity);
                if (v.sqrMagnitude > 1f && Physics.SphereCast(at + v.normalized * 1.6f, 0.4f, Vector3.up, out hit, most, Layers.WorldMask, QueryTriggerInteraction.Ignore)) roof = Mathf.Min(roof, 1f + hit.distance + 0.4f);
                _wantTall = OneRules.Fitting(_archetype, roof);
                if (first) _tall = _wantTall;
            }
            _tall = Mathf.MoveTowards(_tall, _wantTall, dt * (_wantTall < _tall ? 2.4f : 0.7f));
            return _tall;
        }

        // ------------------------------------------------------------------ the parts that are not his

        private void Move(float dt)
        {
            HumanoidAnimator a = _p.Anim;
            Vector3 v = _p.Velocity;
            float along = MathUtil.Flat(v).magnitude, up = _p.IsGroundedPublic ? 0f : v.y;
            bool fly = _p.TravelState == TravelMode.Flight, glide = _p.Gliding, air = !_p.IsGroundedPublic, fight = CombatDirector.InCombat;
            bool strikes = a != null && a.AttackT >= 0f;
            _roar = Mathf.Max(0f, _roar - dt);
            float flying = OneRules.Flies(_archetype) ? 1f : 0f;

            // The wings: folded behind him, half open in a fight, wide in the air.
            float open = Mathf.Max(Mathf.Clamp01(Spread) * (0.35f + 0.65f * flying), fight ? 0.34f : 0f);
            if (strikes) open = Mathf.Max(open, 0.5f);
            if (air) open = Mathf.Max(open, up > 2f ? 1f : 0.8f);
            if (fly) open = along > 34f ? 0.84f : 1f;
            if (glide || _roar > 0f || _age < 1.1f) open = 1f;
            if (!air && along > 7f && _roar <= 0f && _age >= 1.1f) open = Mathf.Min(open, 0.22f);
            // With a gun at his eye the camera stands close behind him: the wings lie down for it, in the air they beat low.
            bool aims = _p.AimingDownSights;
            if (aims) open = air ? Mathf.Min(open, 0.4f) : 0f;
            _move.Open = dt <= 0f ? open : Mathf.MoveTowards(_move.Open, open, dt * (open > _move.Open || aims ? 5.5f : 2.2f));
            float beat = 2.2f, size = 0.05f;
            if (fly)
            {
                bool hover = along < 6f;
                beat = hover ? 8.2f : Mathf.Lerp(7.4f, 4.6f, Mathf.InverseLerp(6f, 40f, along));
                size = hover ? 0.85f : up > 4f ? 0.95f : along > 34f ? 0.22f : 0.55f;
            }
            else if (glide) { beat = 2.4f; size = 0.10f; }
            else if (air && up > 1f) { beat = 9f; size = 1f; }
            if (aims) size = Mathf.Min(size, 0.3f);
            _move.Beat = Mathf.Repeat(_move.Beat + dt * beat, Mathf.PI * 2f);
            _move.BeatSize = dt <= 0f ? size : Mathf.MoveTowards(_move.BeatSize, size, dt * 3f);
            float prone = (fly || glide) && a != null ? Mathf.Clamp01(a.TravelLean.x / 78f) * Mathf.Clamp01(a.TravelBlend) : 0f;
            _move.Prone = dt <= 0f ? prone : Mathf.MoveTowards(_move.Prone, prone, dt * 2.6f);

            // The tail swings against his turns, lifts when he runs and trails behind him in the air.
            if (dt > 0f)
            {
                float rate = Mathf.Clamp(Mathf.DeltaAngle(_yaw, _p.Yaw) / dt, -420f, 420f);
                _yaw = _p.Yaw;
                _turnRate = Mathf.Lerp(_turnRate, rate, MathUtil.Damp(7f, dt));
            }
            // The wave is only used through sines of it and of 0.62 times it: it runs on for hours without a jump.
            _move.Wave += dt * (1.7f + Mathf.Min(5f, along * 0.45f));
            _move.WaveSize = Mathf.MoveTowards(_move.WaveSize, fly ? 0.7f : along > 1f ? 0.85f : 0.55f, dt * 2f);
            _move.Bend = Mathf.Clamp(-_turnRate * 0.16f, -55f, 55f);
            float lift = fly || glide ? 0f : air ? Mathf.Clamp(-up * 2.2f, -30f, 38f) : Mathf.Lerp(0f, 40f, Mathf.InverseLerp(2f, 9f, along)) + (fight ? 14f : 0f);
            _move.Lift = Mathf.MoveTowards(_move.Lift, lift, dt * 130f);

            float jaw = _roar > 0f ? 1f : strikes ? 0.45f : 0.05f + 0.04f * Mathf.Sin(_age * 1.9f);
            _move.Jaw = Mathf.MoveTowards(_move.Jaw, jaw, dt * 6f);

            OneBodyRig.Pose(in _move, _turn, _size);
            for (int i = 0; i < _added.Length; i++)
            {
                _added[i].localRotation = _turn[RigLayout.BoneCount + i];
                _added[i].localScale = _size[RigLayout.BoneCount + i];
            }
        }

        private void Paint()
        {
            if (_skin == null) return;
            if (_block == null) { _block = new MaterialPropertyBlock(); _his = new MaterialPropertyBlock(); }
            float flash = 0f, glow = 1f;
            if (_rig.Body != null && _rig.Body.HasPropertyBlock())
            {
                _rig.Body.GetPropertyBlock(_his);
                if (_his.HasFloat(FlashId)) flash = _his.GetFloat(FlashId);
                if (_his.HasFloat(GlowId)) glow = Mathf.Max(1f, _his.GetFloat(GlowId));
            }
            // At the change the body stands there as light of its crystal and cools down into hide and scales.
            if (_burn > 0.01f && HitTint.Strength(flash) < _burn) flash = HitTint.Pack(_burn, _crystal);
            _block.SetColor(HeartId, _heart);
            _block.SetColor(StainId, _stain);
            _block.SetFloat(FlashId, flash);
            _block.SetFloat(GlowId, glow * (1.15f + 2.6f * _burn * _burn));
            _skin.SetPropertyBlock(_block);
        }
    }
}
