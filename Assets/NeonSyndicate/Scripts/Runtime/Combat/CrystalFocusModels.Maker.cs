using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The maker's own surface and the rarity's crystals on the crystal shapes that loot guns take in the hand.</summary>
    public static partial class CrystalFocusModels
    {
        /// <summary>
        /// A loot gun keeps the look of its maker (cracked ivory, beetle brass, black shell, sandstone, copper) on the shape it is held in,
        /// and grows the crystals of its rarity. The six named foci keep their own look, and the lit parts stay with the rig.
        /// </summary>
        private static void DressAsMaker(BuiltModel bm, GameObject go, LootGun g, CrystalBehavior b)
        {
            if (!LookMats.On || g == null || go == null || CrystalFocusDb.BehaviorOfUnique(g.Unique) != CrystalBehavior.None) return;
            int step = (int)g.Rarity;
            Color color = GearSystem.RarityColor(g.Rarity);
            Material body = LookGear.Maker(g.Maker, 0, color, step), metal = LookGear.Maker(g.Maker, 1, color, step);
            if (body != null || metal != null)
            {
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    MeshRenderer r = f.GetComponent<MeshRenderer>();
                    for (int i = 0; r != null && i < bm.Parts.Length; i++)
                    {
                        BuiltPart p = bm.Parts[i];
                        if (p.Mesh != f.sharedMesh || p.Additive) continue;
                        Material[] worn = r.sharedMaterials;
                        for (int k = 0; k < worn.Length && k < p.Subs.Length; k++)
                        {
                            if (p.Subs[k] == SubStructure && body != null) worn[k] = body;
                            else if (p.Subs[k] == SubMetal && metal != null) worn[k] = metal;
                        }
                        r.sharedMaterials = worn;
                        break;
                    }
                }
            }
            LookGear.Grow(go, bm.Parts[0].Mesh, "focus " + (int)b, step, LookMats.GearGlow(color, 0.7f + 0.6f * step));
        }
    }
}
