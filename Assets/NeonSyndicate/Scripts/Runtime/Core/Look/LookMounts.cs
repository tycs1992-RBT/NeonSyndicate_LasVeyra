using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mountains round the map as carved Blender parts (tools/look/blender/kit_mounts.py): the ridge the player can walk up
    /// to, and pale far ranges behind it. The skins are painted by the mountain part of the Look Surface shader.
    /// </summary>
    public static class LookMounts
    {
        /// <summary>Draws one mountain of the ridge inside the footprint the layout keeps free (false: the parts are not here).</summary>
        public static bool Draw(MountainSpec s, int index)
        {
            if (!LookKit.On) return false;
            // The land at its foot decides the rock, not the empty plain beyond the border.
            float m = Mathf.Max(1f, Mathf.Max(Mathf.Abs(s.Position.x), Mathf.Abs(s.Position.z)));
            string rock = LookBuild.Rock(s.Position * Mathf.Min(1f, (CityLayout.MapHalf - 110f) / m)), part = MountRules.Part(rock, index);
            return LookKit.Has(part) && LookField.Add(part, MountRules.Skin(rock, s.Snow), Frame(s), null);
        }

        /// <summary>Draws the ranges behind the ridge.</summary>
        public static void DrawFar()
        {
            if (!LookKit.On || !LookKit.Has(MountRules.Alps[0])) return;
            List<MountainSpec> far = new List<MountainSpec>();
            MountRules.FarRanges(far, CityLayout.MapHalf);
            for (int i = 0; i < far.Count; i++) LookField.Add(MountRules.Alps[i % MountRules.Alps.Length], MountRules.Style + "far", Frame(far[i]), null);
        }

        private static Matrix4x4 Frame(MountainSpec s)
        {
            return Matrix4x4.TRS(s.Position, Quaternion.Euler(0f, s.Yaw, 0f), new Vector3(s.Radii.x, s.Radii.y * MountRules.Rise, s.Radii.z));
        }

        /// <summary>The paint of a mountain skin ("mount_red", "mount_far"): one scan taken twice, large for the far view and small for the hand.</summary>
        public static Material Skin(string style)
        {
            LookRow r = new LookRow { Map = "RockCliff", Tile = 3.8f, Map2 = "RockCliff", Tile2 = 4.6f, Bump = 1.35f, Smooth = 0.55f, Grime = 0.12f, Moss = 0.30f, Dust = 1f, Vary = true, Wet = 0.5f, Strata = 0.35f, Desat = 0.60f, Tint = new Color(0.86f, 0.86f, 0.88f) };
            switch (style)
            {
                case MountRules.Style + "red": case MountRules.Style + "redsnow": r.Desat = 0.05f; r.Tint = new Color(1.02f, 0.72f, 0.56f); r.Strata = 1f; r.Moss = 0.05f; break;
                case MountRules.Style + "pale": r.Desat = 0.35f; r.Tint = new Color(1.20f, 1.05f, 0.90f); r.Strata = 0.9f; r.Moss = 0.05f; break;
                case MountRules.Style + "dark": r.Desat = 0.85f; r.Tint = new Color(0.52f, 0.53f, 0.58f); r.Smooth = 0.8f; break;
                case MountRules.Style + "frost": r.Desat = 0.80f; r.Tint = new Color(0.72f, 0.77f, 0.86f); r.Snow = 1.25f; r.Moss = 0.1f; break;
                case MountRules.Style + "snow": case MountRules.Style + "far": r.Desat = 0.70f; r.Tint = new Color(0.80f, 0.82f, 0.88f); r.Moss = 0.15f; break;
            }
            r.Tint2 = r.Tint;
            Material m = LookMats.Make("Look kit rock " + style, r);
            if (m == null) return null;
            m.SetFloat("_Mount", 1f);
            m.SetFloat("_SnowLine", MountRules.SnowLine(style));
            return m;
        }

        /// <summary>True for the skins above.</summary>
        public static bool IsSkin(string style) { return style.StartsWith(MountRules.Style, StringComparison.Ordinal); }
    }
}
