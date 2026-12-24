using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The wardrobe lends its cloth to the children: the same shader, the same scanned weaves and the same way of dyeing.</summary>
    public static partial class LookWardrobe
    {
        /// <summary>The cloth material of one child in one set of dyes, or null when this machine cannot draw it.</summary>
        internal static Material KidCloth(KidLook look, string[] slots, int set)
        {
            if (look == null || slots == null || Ready() == null) return null;
            Material material = new Material(_shader) { name = "Look child cloth " + look.Name + " " + set, hideFlags = HideFlags.DontSave };
            material.SetTexture("_Cloth", _colours);
            material.SetTexture("_ClothN", _normals);
            material.SetTexture("_ClothM", _masks);
            Dip(material, slots, slot =>
            {
                Vector3 dye = LookKidsRules.Dye(look, slot, set);
                return Rgb(dye.x, dye.y, dye.z);
            });
            // The mesh stands along y, as the rig does.
            material.SetVector("_Skull", new Vector4(0f, 1.7f * look.Rig, 0f, 0f));
            return material;
        }
    }
}
