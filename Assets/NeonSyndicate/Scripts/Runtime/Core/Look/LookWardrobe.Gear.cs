using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the nine named gear sets on Malik (tools/look/blender/gear.py). Every Visor, Shell, Gauntlets or Striders of
    /// a set is one skinned piece on the live body's own bones, drawn in the place of his coat. Mixed gear shows mixed. Without
    /// any piece of a set his usual clothes stay exactly as they were.
    /// </summary>
    public static partial class LookWardrobe
    {
        // Layer, tile (or the strength of the light), smoothness, metal, kind. The colours stand in the slot names.
        private static readonly Dictionary<string, Cloth> Armour = new Dictionary<string, Cloth>(StringComparer.Ordinal)
        {
            { "steel", new Cloth(3f, 0.62f, 0.60f, 0.90f, 2f) }, { "trim", new Cloth(3f, 0.50f, 0.68f, 0.95f, 2f) }, { "metal", new Cloth(3f, 0.50f, 0.66f, 0.95f, 2f) },
            { "ice", new Cloth(3f, 0.62f, 0.58f, 0.55f, 11f) }, { "rime", new Cloth(3f, 0.50f, 0.62f, 0.60f, 11f) },
            { "dark", new Cloth(3f, 0.60f, 0.46f, 0.50f, 2f) }, { "stone", new Cloth(4f, 0.55f, 0.30f, 0.10f, 7f) }, { "mail", new Cloth(3f, 1f, 0.58f, 0.90f, 8f) },
            { "leather", new Cloth(0f, 0.44f, 0.40f, 0f, 1f) }, { "leather2", new Cloth(0f, 0.36f, 0.44f, 0f, 1f) }, { "rubber", new Cloth(0f, 0.30f, 0.48f, 0f, 1f) },
            { "coat", new Cloth(1f, 0.30f, 0.34f, 0f, 1f) }, { "cloth", new Cloth(2f, 0.24f, 0.13f, 0f, 0f) }, { "cape", new Cloth(2f, 0.27f, 0.12f, 0f, 0f) },
            { "denim", new Cloth(1f, 0.34f, 0.20f, 0f, 0f) }, { "linen", new Cloth(2f, 0.30f, 0.16f, 0f, 0f) }, { "fur", new Cloth(0f, 1f, 0.15f, 0f, 6f) },
            { "glow", new Cloth(0f, 2.2f, 0.60f, 0f, 5f) }, { "crystal", new Cloth(0f, 0.9f, 0.94f, 0f, 9f) }, { "float", new Cloth(0f, 1.1f, 0.94f, 0f, 10f) },
        };

        /// <summary>Four empty renderers for the gear pieces. They must exist before the live body counts its renderers.</summary>
        private static void AddGear(GameObject visual, LookWardrobeBody worn, SkinnedMeshRenderer reference)
        {
            int parts = LookGearRules.Parts.Length;
            worn.Gear = new SkinnedMeshRenderer[parts];
            worn.GearDyes = new Material[parts];
            for (int i = 0; i < parts; i++)
            {
                worn.Gear[i] = Hang(visual, reference, "Look gear " + LookGearRules.Parts[i], out worn.GearDyes[i]);
                worn.Gear[i].forceRenderingOff = true;
            }
            foreach (SkinnedMeshRenderer r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0) worn.Hair.Add(r);
        }

        /// <summary>Shows the gear Malik has on now. Called when his gear changes and when his live body is made anew.</summary>
        internal static void DressGear(LookWardrobeBody worn)
        {
            if (worn == null || worn.Gear == null || worn.Worn == null) return;
            GearSystem gear = Game.Gear;
            int parts = LookGearRules.Parts.Length;
            int[] sets = new int[parts];
            for (int i = 0; i < parts; i++)
            {
                GearItem item = gear != null ? gear.Equipped[i] : null;
                sets[i] = item != null && LookGearRules.Known(item.Set) ? item.Set : -1;
            }
            string key = string.Join(",", sets);
            if (key == worn.GearKey) return;
            worn.GearKey = key;
            try
            {
                Outfit[] pieces = new Outfit[parts];
                bool any = LookGearRules.Any(sets);
                for (int i = 0; i < parts && any; i++)
                {
                    string id = LookGearRules.File(i, sets);
                    if (id == null) continue;
                    pieces[i] = Load(id);
                    if (pieces[i] == null || pieces[i].Slots.Length > 10 || !Same(worn.Clothes.bones, pieces[i].Bones))
                    {
                        Log.Warn("Look gear: " + id + " is missing or does not fit; Malik keeps his own clothes.");
                        any = false;
                        break;
                    }
                    if (pieces[i].Levels == null) Build(pieces[i], worn.Bind, id, false);
                }
                for (int i = 0; i < parts; i++)
                {
                    Outfit piece = any ? pieces[i] : null;
                    worn.Gear[i].sharedMesh = piece != null ? piece.Levels[0] : null;
                    worn.Gear[i].forceRenderingOff = piece == null;
                    if (piece != null) Forge(worn.GearDyes[i], piece);
                }
                worn.Clothes.forceRenderingOff = any;
                for (int i = 0; i < worn.Hair.Count; i++) if (worn.Hair[i] != null) worn.Hair[i].forceRenderingOff = any && pieces[0] != null;
                foreach (KeyValuePair<string, SkinnedMeshRenderer> pair in worn.Skins)
                {
                    if (pair.Value == null || worn.Hair.Contains(pair.Value)) continue;
                    Mesh old, usual, bare = any ? Bare(worn.First[pair.Key], pair.Key, pieces) : null;
                    if (!worn.Worn.Skins.TryGetValue(pair.Key, out usual) || usual == null) usual = worn.First[pair.Key];
                    pair.Value.sharedMesh = bare != null ? bare : usual;
                    if (worn.Bare.TryGetValue(pair.Key, out old) && old != null) UnityEngine.Object.Destroy(old);
                    worn.Bare[pair.Key] = bare;
                }
            }
            catch (Exception e)
            {
                Log.Exception("Look gear", e);
            }
        }

        /// <summary>Paints one piece: a slot with a colour in its name takes exactly that, his own clothes take their usual dyes.</summary>
        private static void Forge(Material m, Outfit piece)
        {
            bool own = true;
            for (int i = 0; i < piece.Slots.Length; i++)
            {
                string name;
                Color colour;
                if (!LookGearRules.Split(piece.Slots[i], out name, out colour)) continue;
                own = false;
                Cloth cloth;
                if (!Armour.TryGetValue(name, out cloth) && !Armour.TryGetValue(name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'), out cloth)) cloth = Armour["cloth"];
                Color c = colour.linear;
                m.SetVector("_Dye" + i, new Vector4(c.r, c.g, c.b, cloth.Layer));
                m.SetVector("_Set" + i, new Vector4(cloth.Tile, cloth.Smooth, cloth.Metal, cloth.Kind));
            }
            if (own) Dip(m, piece.Slots, MalikDye);
            // Armour is wiped clean more often than boots of plain leather.
            m.SetFloat("_Dust", own ? 1f : 0.25f);
            m.SetVector("_Skull", new Vector4(piece.Skull.x, piece.Skull.y, piece.Skull.z, 1f));
        }

        /// <summary>The body mesh with only the skin that no worn piece covers.</summary>
        private static Mesh Bare(Mesh original, string part, Outfit[] pieces)
        {
            if (original == null || !original.isReadable) return null;
            int[] all = original.triangles;
            int whole = all.Length / 3, count = 0;
            bool[] hidden = new bool[whole];
            for (int i = 0; i < pieces.Length; i++) if (pieces[i] != null && !Hide(pieces[i], part, hidden)) return null;
            for (int f = 0; f < whole; f++) if (!hidden[f]) count++;
            int[] shown = new int[count * 3];
            for (int f = 0, k = 0; f < whole; f++)
            {
                if (hidden[f]) continue;
                shown[k++] = all[f * 3]; shown[k++] = all[f * 3 + 1]; shown[k++] = all[f * 3 + 2];
            }
            Mesh cut = UnityEngine.Object.Instantiate(original);
            cut.name = original.name + " under gear";
            cut.hideFlags = HideFlags.DontSave;
            cut.subMeshCount = 1;
            cut.SetTriangles(shown, 0, false);
            return cut;
        }

        /// <summary>Marks the triangles of a body part that a piece covers. False when the piece was cut for another body.</summary>
        private static bool Hide(Outfit piece, string part, bool[] hidden)
        {
            using (BinaryReader r = new BinaryReader(new MemoryStream(piece.Raw)))
            {
                r.BaseStream.Position = piece.PartsAt;
                int parts = r.ReadInt32();
                for (int p = 0; p < parts; p++)
                {
                    string name = Text(r);
                    int kind = r.ReadInt32(), whole = r.ReadInt32(), keep = r.ReadInt32();
                    if (kind != 0) return false;
                    if (!string.Equals(name, part, StringComparison.Ordinal)) { r.BaseStream.Position += keep * 4L; continue; }
                    if (whole != hidden.Length) return false;
                    bool[] shown = new bool[whole];
                    for (int i = 0; i < keep; i++) shown[(int)r.ReadUInt32()] = true;
                    for (int i = 0; i < whole; i++) if (!shown[i]) hidden[i] = true;
                    return true;
                }
            }
            return true;
        }
    }
}
