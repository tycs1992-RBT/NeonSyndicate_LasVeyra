using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: what one live body wears now. Shows thinner clothes when the camera is far away: the thin ones beyond
    /// 22 metres and the lightest beyond 40 (LookClothRules.Level). They keep hat, bag, apron and tool, so the outline stays.
    /// </summary>
    public sealed class LookWardrobeBody : MonoBehaviour
    {
        internal string Body = "";
        internal SkinnedMeshRenderer Clothes;
        internal Material Dyes;
        internal Dictionary<string, SkinnedMeshRenderer> Skins;
        internal Matrix4x4[] Bind;
        internal LookWardrobe.Outfit Worn;
        /// <summary>The new head, or null when this body keeps its old one.</summary>
        internal SkinnedMeshRenderer Face;
        /// <summary>The name of the outfit that is worn now.</summary>
        internal string Outfit = "";
        /// <summary>The meshes and skin materials the body came with.</summary>
        internal readonly Dictionary<string, Mesh> First = new Dictionary<string, Mesh>();
        internal readonly Dictionary<string, Material> Flesh = new Dictionary<string, Material>();
        /// <summary>The player's gear: one renderer and one material for each of the four parts that show (null on everyone else).</summary>
        internal SkinnedMeshRenderer[] Gear;
        internal Material[] GearDyes;
        /// <summary>Which sets are shown now, and what has to step aside for them.</summary>
        internal string GearKey = "";
        internal readonly List<SkinnedMeshRenderer> Hair = new List<SkinnedMeshRenderer>();
        internal readonly Dictionary<string, Mesh> Bare = new Dictionary<string, Mesh>();
        private Mesh[] _heads;
        private int _level, _tick;

        internal void Wear(LookWardrobe.Outfit outfit)
        {
            Worn = outfit;
            _level = 0;
            if (Clothes != null) Clothes.sharedMesh = outfit.Levels[0];
        }

        internal void Head(Mesh[] levels)
        {
            _heads = levels;
            if (Face != null) Face.sharedMesh = levels[Mathf.Min(_level, levels.Length - 1)];
        }

        private void Update()
        {
            if ((++_tick & 15) != 0 || Worn == null || Worn.Levels == null || Worn.Levels.Length < 2 || Clothes == null) return;
            if (Game.Cam == null) return;
            float away = (Game.Cam.transform.position - transform.position).magnitude;
            int level = Mathf.Min(LookWardrobe.Thin ? Mathf.Max(1, LookClothRules.Level(_level, away)) : LookClothRules.Level(_level, away), Worn.Levels.Length - 1);
            if (level == _level) return;
            _level = level;
            Clothes.sharedMesh = Worn.Levels[level];
            if (Face != null && _heads != null && _heads.Length > 0) Face.sharedMesh = _heads[Mathf.Min(level, _heads.Length - 1)];
        }

        /// <summary>Looks at the distance again on the next frame (after the debug switch for thin clothes).</summary>
        internal void Recheck() { _tick = 14; }

        /// <summary>Which level of the clothes is drawn now: 0 near, 1 thin, 2 far.</summary>
        internal int Level { get { return _level; } }

        private void OnDestroy()
        {
            if (Dyes != null) Destroy(Dyes);
            for (int i = 0; GearDyes != null && i < GearDyes.Length; i++) if (GearDyes[i] != null) Destroy(GearDyes[i]);
            foreach (KeyValuePair<string, Mesh> pair in Bare) if (pair.Value != null) Destroy(pair.Value);
        }
    }
}
