using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the new look of one child, on the bones of its rig. Seventeen empty holders, one on each bone, carry the size of
    /// this child, so hands, knees and feet sit exactly where the animation puts them. The old body is only switched off for the camera
    /// (its own on and off flags stay with their owner and are followed) and comes back when this goes away or the look is turned off.
    /// </summary>
    [DefaultExecutionOrder(2011)]
    public sealed class LookKidBody : MonoBehaviour
    {
        private readonly Transform[] _holders = new Transform[RigLayout.BodyBoneCount];
        private HumanoidRig _rig;
        private HumanoidAnimator _anim;
        private LookKids.Kid _kid;
        private Material[] _materials;
        private Transform[] _bones;
        private SkinnedMeshRenderer _old, _new;
        private bool _oldForced, _show, _took, _animated;
        private int _level, _tick;

        /// <summary>True while a camera sees the new look.</summary>
        internal bool Seen { get { return _new != null && _new.enabled && _new.isVisible; } }

        /// <summary>Gives a child its new look. False, with nothing changed, when it has to keep the old one.</summary>
        /// <param name="who">The person.</param>
        /// <param name="rig">Its rig.</param>
        /// <param name="anim">Its animation.</param>
        /// <param name="own">A look that is already chosen (Luma by her name), or null to choose by sex and height.</param>
        internal static bool Dress(GameObject who, HumanoidRig rig, HumanoidAnimator anim, KidLook own = null)
        {
            if (who == null || rig == null || rig.Body == null || rig.Bones == null || rig.Bones.Length < RigLayout.BodyBoneCount) return false;
            Appearance a = rig.Look;
            int seed = LookKidsRules.Seed(a.Shirt, a.ShirtRow, a.Pants, a.Hair, a.Skin);
            LookKids.Kid kid = LookKids.Of(own ?? LookKidsRules.For(a.Female, a.Height, seed));
            if (kid == null) return false;
            Material[] materials = LookKids.Materials(kid, seed);
            if (materials == null) return false;
            LookKidBody body;
            if (!who.TryGetComponent(out body)) body = who.AddComponent<LookKidBody>();
            body.Strip();
            body._rig = rig;
            body._anim = anim;
            body._kid = kid;
            body._materials = materials;
            if (body.Put()) return true;
            body._kid = null;
            Destroy(body);
            return false;
        }

        /// <summary>Waits for the name of somebody small who is no child by age. Always true: from now on this decides what the person wears.</summary>
        internal static bool Wait(CharacterBase who)
        {
            LookKidBody body;
            if (!who.TryGetComponent(out body)) who.gameObject.AddComponent<LookKidBody>();
            return true;
        }

        /// <summary>By now the story has given the person its name: Luma gets her own body, whatever she had until here.</summary>
        private void Start()
        {
            CharacterBase who;
            if (!TryGetComponent(out who)) return;
            KidLook own = LookKidsRules.Named(who.DisplayName);
            if (own != null && (_kid == null || _kid.Look != own)) Dress(gameObject, who.Rig, who.Anim, own);
            if (_kid != null) return;
            LookKids.Pass(who);
            Destroy(this);
        }

        private bool Put()
        {
            try
            {
                float fit = LookKidsRules.Fit(_kid.Look, _rig.Scale);
                _bones = _rig.Bones;
                for (int i = 0; i < _holders.Length; i++)
                {
                    Transform t = new GameObject("Look child " + RigLayout.Names[i]).transform;
                    t.gameObject.layer = Layers.IgnoreRaycast;
                    t.SetParent(_bones[i], false);
                    t.localScale = new Vector3(fit, fit, fit);
                    _holders[i] = t;
                }
                GameObject node = new GameObject("Look child");
                node.layer = Layers.IgnoreRaycast;
                node.transform.SetParent(transform, false);
                _new = node.AddComponent<SkinnedMeshRenderer>();
                _new.sharedMesh = _kid.Levels[_level = 0];
                _new.bones = _holders;
                _new.rootBone = _rig.Hips;
                _new.localBounds = new Bounds(new Vector3(0f, 0.05f, 0f), new Vector3(1.7f, 2f, 1.7f));
                _new.quality = SkinQuality.Bone4;
                _new.updateWhenOffscreen = false;
                _new.skinnedMotionVectors = true;
                _new.sharedMaterials = _materials;
                _new.enabled = false;
                Follow(_rig.Body);
                Show(true);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception("Look children", e);
                Strip();
                return false;
            }
        }

        /// <summary>From now on this is the old body that is kept off (a rig makes a new one when its look changes).</summary>
        private void Follow(SkinnedMeshRenderer old)
        {
            _old = old;
            _oldForced = old != null && old.forceRenderingOff;
            if (_show && old != null) old.forceRenderingOff = true;
        }

        private void Show(bool on)
        {
            _show = on;
            if (_old != null) _old.forceRenderingOff = on || _oldForced;
            if (!on && _new != null) _new.enabled = false;
            if (_anim == null || on == _took) return;
            if (on) _animated = _anim.AlwaysAnimate;
            else _anim.AlwaysAnimate = _animated;
            _took = on;
        }

        private void Strip()
        {
            Show(false);
            if (_new != null) Destroy(_new.gameObject);
            for (int i = 0; i < _holders.Length; i++)
            {
                if (_holders[i] != null) Destroy(_holders[i].gameObject);
                _holders[i] = null;
            }
            _new = null;
            _old = null;
            _bones = null;
        }

        private void LateUpdate()
        {
            if (_kid == null || _rig == null || _rig.Bones == null || _rig.Body == null) return;
            if (_new == null || _rig.Bones != _bones)
            {
                Strip();
                if (!Put()) { _kid = null; return; }
            }
            if (_rig.Body != _old) Follow(_rig.Body);
            if ((++_tick & 15) == 0)
            {
                if (LookMats.On != _show) Show(!_show);
                Refine();
            }
            bool on = _show && _old.enabled;
            if (_new.enabled != on) _new.enabled = on;
            // The old body is never seen now, so the animation is told here whether anyone looks: unseen, it rests as before.
            if (_took && _anim != null) _anim.AlwaysAnimate = _animated || (on && _new.isVisible);
            if (on && _new.shadowCastingMode != _old.shadowCastingMode) _new.shadowCastingMode = _old.shadowCastingMode;
        }

        /// <summary>The light version far away, the full one close by.</summary>
        private void Refine()
        {
            if (Game.Cam == null || _kid.Levels.Length < 2) return;
            int level = LookKidsRules.Level(_level, (Game.Cam.transform.position - transform.position).magnitude);
            if (level == _level) return;
            _level = level;
            _new.sharedMesh = _kid.Levels[level];
            _new.quality = level == 0 ? SkinQuality.Bone4 : SkinQuality.Bone2;
        }

        private void OnDisable() { Strip(); }

        private void OnDestroy() { Strip(); }
    }
}
