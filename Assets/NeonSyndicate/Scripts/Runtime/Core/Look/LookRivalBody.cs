using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The body the rival has while he and his beast are one: the same made body his enemy gets with that kind of pet (LookOneBody),
    /// in white glass with red seams, on the rival's own bones. Every attack of his goes on; jaw and tail move here.
    /// </summary>
    [DefaultExecutionOrder(2005)]
    public sealed class LookRivalBody : MonoBehaviour
    {
        private const string Kind = BondIds.NeonJackal;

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
        private bool _hidden;
        private float _age, _burn, _roar, _yaw, _turnRate;
        private Vector3 _was;

        /// <summary>Puts the body on him. Null when the made body is not on this PC or his own has too few bones (the lowest graphics).</summary>
        public static LookRivalBody Show(NpcController n, Creature beast)
        {
            if (n == null || n.Rig == null || n.Rig.Bones == null || n.Rig.Bones.Length < RigLayout.BoneCount || n.Rig.Layout == null) return null;
            if (beast == null || beast.CRig == null || beast.CRig.Body == null || beast.CRig.Body.Look == null || beast.CRig.Renderer == null) return null;
            Mesh mesh = LookBeast.One(Kind, beast.CRig.Body.Look, OneBodyRig.Rest(Kind, n.Rig.Layout), true);
            if (mesh == null) return null;
            GameObject go = new GameObject("Rival body") { layer = n.gameObject.layer };
            go.transform.SetParent(n.transform, false);
            LookRivalBody body = go.AddComponent<LookRivalBody>();
            body.Begin(n, beast, mesh);
            return body;
        }

        private void Begin(NpcController n, Creature beast, Mesh mesh)
        {
            _n = n;
            _rig = n.Rig;
            _mesh = mesh;
            _was = n.transform.position;
            _yaw = n.transform.eulerAngles.y;
            Vector3[] local = OneBodyRig.Local(Kind, _rig.Layout);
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
            _skin.sharedMaterial = CreatureRig.MaterialFor(beast.CRig.Body, beast.CRig.Renderer.sharedMesh);
            _skin.localBounds = new Bounds(new Vector3(0f, 0.2f, -0.2f), new Vector3(5.4f, 4.4f, 5.0f));
            _skin.quality = SkinQuality.Bone4;
            _skin.skinnedMotionVectors = true;
            _n.Morphed = true;
            Hide();
            RivalFx.Look(_skin, true);
            Move(0f);
        }

        /// <summary>The jaw stays open for a moment.</summary>
        public void Roar(float seconds) { _roar = Mathf.Max(_roar, seconds); }

        /// <summary>A flash of white light over the whole body, 0 to 1.</summary>
        public void Burn(float power) { _burn = Mathf.Max(_burn, Mathf.Clamp01(power)); }

        /// <summary>Gives him his own body back.</summary>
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

        /// <summary>His made body and the crystal of his crew rest while this one stands there (the imported body goes by CharacterBase.Morphed).</summary>
        private void Hide()
        {
            if (_rig.Body != null && !_rig.Body.forceRenderingOff)
            {
                _rig.Body.forceRenderingOff = true;
                _hidden = true;
            }
            if (_gear.Count > 0) return;
            foreach (Transform t in new[] { _rig.ForearmL, _rig.ForearmR, _rig.HandL, _rig.HandR, _rig.Chest, _rig.UpperArmL, _rig.UpperArmR })
            {
                if (t == null) continue;
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.forceRenderingOff || _gear.Contains(r)) continue;
                    r.forceRenderingOff = true;
                    _gear.Add(r);
                }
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
            if (_n.Anim != null) _n.Anim.Grow = OneRules.Growing(_age / OneRules.ChangeSeconds, OneRules.Size(Kind));
            if (dt > 0f) Move(dt);
            _burn = Mathf.MoveTowards(_burn, 0f, dt * 1.7f);
            if (_block == null) _block = new MaterialPropertyBlock();
            _skin.GetPropertyBlock(_block);
            _block.SetFloat("_HitFlash", _burn > 0.01f ? HitTint.Pack(_burn, (int)WarFamily.Glass + 1) : 0f);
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
            _move.Open = 0.3f;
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
