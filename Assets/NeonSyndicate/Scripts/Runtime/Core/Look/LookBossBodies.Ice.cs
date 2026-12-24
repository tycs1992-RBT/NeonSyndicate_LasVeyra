using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystals the game itself hangs on a boss: the shards on breakable parts, and the crown and the shoulder horns of the Glacier Titan.
    /// They were plain grey; here they get the boss's own crystal. Only what they are drawn with changes, not their shape or place.
    /// </summary>
    public static partial class LookBossBodies
    {
        /// <summary>Cover number of a grown crystal in NeonCharacterURP.shader.</summary>
        private const float Grown = 12f;

        /// <summary>Gives a crystal that was just hung on a boss the boss's own crystal. Does nothing for everybody else and while the look is off.</summary>
        public static void Crystals(GameObject piece, string bossId)
        {
            if (!LookMats.On || piece == null || bossId == null) return;
            try
            {
                Regrow(piece, bossId);
            }
            catch (System.Exception e)
            {
                Log.Exception("Look boss crystals " + bossId, e);
            }
        }

        private static void Regrow(GameObject piece, string bossId)
        {
            bool titan = bossId == "glacier_titan";
            string boss = bossId == "veilglass_castellan" ? LookBossBodyRules.Castellan : bossId == "stormroot_sovereign" ? LookBossBodyRules.Sovereign : null;
            if (!titan && boss == null) return;
            MeshFilter filter = piece.GetComponent<MeshFilter>();
            MeshRenderer drawn = piece.GetComponent<MeshRenderer>();
            Mesh m = filter != null ? filter.sharedMesh : null;
            Material crystal = titan ? Mats.CharacterMaterial : Surface(boss, "crystal");
            if (m == null || drawn == null || crystal == null) return;

            // The foot of a crystal is the end near its bone.
            Vector3[] p = m.vertices, n = m.normals;
            if (p.Length == 0 || n.Length != p.Length) return;
            float near = float.MaxValue, far = 0f;
            for (int i = 0; i < p.Length; i++)
            {
                float d = p[i].magnitude;
                near = Mathf.Min(near, d);
                far = Mathf.Max(far, d);
            }
            Color32[] shade = new Color32[p.Length];
            Vector2[] cell = new Vector2[p.Length];
            Vector4[] rest = new Vector4[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                float t = Mathf.Clamp01((p[i].magnitude - near) / Mathf.Max(far - near, 0.001f));
                byte light = (byte)(150f + 105f * t);
                if (titan)
                {
                    shade[i] = new Color32(light, (byte)(140f + 110f * t), LookBossBodyRules.IceTint, 255);
                    cell[i] = LookBossBodyRules.VeinCell;
                    rest[i] = new Vector4(p[i].x * LookBossBodyRules.TitanUnit, p[i].y * LookBossBodyRules.TitanUnit, p[i].z * LookBossBodyRules.TitanUnit, Grown);
                }
                else shade[i] = new Color32(light, 128, 128, (byte)(191f + 64f * t));
            }
            m.colors32 = shade;
            if (titan)
            {
                m.SetUVs(0, cell);
                m.SetUVs(1, cell);
                m.SetUVs(2, rest);
                m.SetUVs(3, n);
            }
            drawn.sharedMaterial = crystal;
        }
    }
}
