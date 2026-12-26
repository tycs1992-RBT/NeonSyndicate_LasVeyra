using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// For its one part in a link of his hand moves the pet is drawn larger and its whole body wears the light of that family, so that
    /// one sees it on a single picture. Only the look: the body it walks and is measured with stays as it is, and it has no colliders
    /// that could grow with it.
    /// </summary>
    public sealed partial class CompanionController
    {
        private float _bigAt = -99f;
        private WarFamily _bigForm;
        private bool _bigOn, _bigWears;
        private float _bigGrown, _onGround = 1f;
        private Bounds _bigBounds;

        /// <summary>How much of its part in the link is left to be seen: 0 not at all, 1 in full.</summary>
        internal float LinkLight { get { return _bigOn && !Hidden ? LinkRules.PetLight(Time.time - _bigAt) : 0f; } }

        /// <summary>It joins a link: it grows at once, glows in this colour and shrinks again by itself. Asked again it stays large for longer.</summary>
        internal void Swell(WarFamily f)
        {
            bool other = _bigOn && f != _bigForm;
            _bigForm = f;
            // Already large, or on its way back: it goes on from the size it has.
            _bigAt = Time.time - (_bigOn ? LinkRules.PetGrows * LinkRules.PetLight(Time.time - _bigAt) : 0f);
            if (Rig == null || Rig.Renderer == null) return;
            if (other) Wear(true);
            if (_bigOn) return;
            _bigOn = true;
            // Or the camera would leave it out at the edge of the picture, where only the larger body still shows.
            _bigBounds = Rig.Renderer.localBounds;
            _bigGrown = LinkRules.PetGrown(PetStageRules.BodyHeight(Profile.Archetype, BuiltStage));
            Rig.Renderer.localBounds = new Bounds(_bigBounds.center * LinkRules.PetBig, _bigBounds.size * LinkRules.PetBig);
            Wear(true);
        }

        /// <summary>The light of the family lies over its whole body as a second skin, or is taken off again. Its own skin stays underneath.</summary>
        private void Wear(bool on)
        {
            Material[] now = Rig.Renderer.sharedMaterials;
            Material light = on ? Skin(0f) : null;
            int own = _bigWears ? now.Length - 1 : now.Length;
            Material[] next = new Material[light != null ? own + 1 : own];
            for (int i = 0; i < own; i++) next[i] = now[i];
            if (light != null) next[own] = light;
            Rig.Renderer.sharedMaterials = next;
            _bigWears = light != null;
        }

        /// <summary>After the pose: the size and the light of this moment. It grows out of the place where it stands, so its feet stay on the ground.</summary>
        private void SwellLook()
        {
            int root = Rig.Body != null ? Rig.Body.Skeleton.Root : -1;
            // A baby is drawn larger while it runs on the ground, seen from the camera behind him (a baby has no part in a link).
            _onGround = Mathf.MoveTowards(_onGround, BuiltStage == PetStageRules.Baby && !Perched ? PetStageRules.BabyOnGround : 1f, Time.deltaTime * 1.6f);
            if (BuiltStage == PetStageRules.Baby && _onGround > 1.001f && root >= 0)
            {
                Rig.SetDissolve(_dissolve);
                Rig.Bones[root].localScale *= _onGround;
                Rig.Bones[root].localPosition = Rig.Pose.LocalPositions[root] * _onGround;
                return;
            }
            if (!_bigOn) return;
            float light = LinkRules.PetLight(Time.time - _bigAt);
            bool over = Time.time - _bigAt > LinkRules.PetGrows && light <= 0f;
            if (root >= 0)
            {
                float size = LinkRules.PetSize(light, BattleFx.Calm, PetStageRules.BodyHeight(Profile.Archetype, BuiltStage));
                Rig.SetDissolve(_dissolve);
                Rig.Bones[root].localScale *= size;
                Rig.Bones[root].localPosition = Rig.Pose.LocalPositions[root] * size;
            }
            if (over)
            {
                _bigOn = false;
                Rig.Renderer.localBounds = _bigBounds;
                Wear(false);
                return;
            }
            Skin(light);
            // The light a struck body gives back, in the colour of the family and held for as long as its part lasts.
            Rig.HitCrystal((int)_bigForm + 1);
            Rig.HitFlash((BattleFx.Calm ? 0.6f : 1f) * Mathf.Lerp(1f, 0.12f, _bigGrown) * light);
        }

        /// <summary>A small one wears the light all over; on a great body that would be one flat colour, so there it runs along the edges.</summary>
        private Material Skin(float light) { return _bigGrown > 0.5f ? LinkSign.PetEdge(_bigForm, light) : LinkSign.PetSkin(_bigForm, light); }
    }
}
