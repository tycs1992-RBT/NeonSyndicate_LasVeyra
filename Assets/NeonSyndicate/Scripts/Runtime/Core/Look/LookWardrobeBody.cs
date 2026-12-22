using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Look Revamp: what one live body wears now. Shows the thinner version of the clothes when the camera is far away.</summary>
    public sealed class LookWardrobeBody : MonoBehaviour
    {
        /// <summary>Beyond this distance the thin version is drawn (it comes back a little closer, so it never flickers).</summary>
        private const float Far = 13f, Near = 11.5f;

        internal string Body = "";
        internal SkinnedMeshRenderer Clothes;
        internal Material Dyes;
        internal Dictionary<string, SkinnedMeshRenderer> Skins;
        internal Matrix4x4[] Bind;
        internal LookWardrobe.Outfit Worn;
        private int _level, _tick;

        internal void Wear(LookWardrobe.Outfit outfit)
        {
            Worn = outfit;
            _level = 0;
            if (Clothes != null) Clothes.sharedMesh = outfit.Levels[0];
        }

        private void Update()
        {
            if ((++_tick & 15) != 0 || Worn == null || Worn.Levels == null || Worn.Levels.Length < 2 || Clothes == null) return;
            if (Game.Cam == null) return;
            float away = (Game.Cam.transform.position - transform.position).magnitude;
            int level = away > (_level == 0 ? Far : Near) ? 1 : 0;
            if (level == _level) return;
            _level = level;
            Clothes.sharedMesh = Worn.Levels[level];
        }

        private void OnDestroy()
        {
            if (Dyes != null) Destroy(Dyes);
        }
    }
}
