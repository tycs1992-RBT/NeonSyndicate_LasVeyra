using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The things a player picks up or uses, as real objects made in Blender (tools/look/blender/kit_props.py): dark steel, aged brass, leather,
    /// oak, stone and crystal. The old builders still make everything the game needs (colliders, moving nodes, flames, lights, prompts); then
    /// their plain boxes are taken away and the made part is hung in the same place. When the look is off or a part is missing the boxes stay.
    /// </summary>
    public static partial class LookProps
    {
        private static readonly Dictionary<string, Material> Skins = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static Shader _glass;

        /// <summary>Forgets the materials and the picture row (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Skins.Clear();
            _glass = null;
            _row = null;
            _rowPage = _rowAsked = -1;
        }

        /// <summary>True when the look is on and every one of these parts exists.</summary>
        private static bool Has(params string[] parts)
        {
            if (!LookMats.On) return false;
            for (int i = 0; i < parts.Length; i++) if (!LookGear.Has(parts[i])) return false;
            return true;
        }

        // ------------------------------------------------------------------ surfaces

        private static Color Rgb(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }

        /// <summary>A scanned surface of its own for wood and stone: laid in the thing's own metres, so nothing swims when it turns.</summary>
        private static Material Scan(string key, LookRow row, Color target)
        {
            Material m = LookMats.Make("Look prop " + key, row, LookMats.TintTo(row, target));
            if (m != null) m.SetFloat("_VColor", 1f);
            return m;
        }

        private static Material Pane()
        {
            if (_glass == null) _glass = Resources.Load<Shader>("Look/Shaders/LookGlass");
            if (_glass == null || !_glass.isSupported) return Mats.Glass;
            Material m = new Material(_glass) { name = "Look prop glass", enableInstancing = true };
            m.SetColor("_BaseColor", new Color(0.80f, 0.92f, 0.98f, 0.13f));
            m.SetFloat("_Cells", 0f);
            return m;
        }

        /// <summary>The surface of a slot. light tints the crystals and lamps; paint is only for the van and the bike.</summary>
        private static Material Skin(string slot, Color light)
        {
            switch (slot)
            {
                case "glow": return Lit(LookMats.GearGlow(light, 1.9f), light);
                case "gem": return Lit(LookMats.GearGlow(light, 0.55f), light);
                case "liquid": return Lit(LookMats.GearGlow(Rgb(1f, 0.10f, 0.08f), 1.7f), light);
                case "lens": return Lit(LookMats.GearGlow(Color.Lerp(light, Color.white, 0.25f), 1.4f), light);
                case "core": return Mats.Emissive(Color.Lerp(light, Color.white, 0.1f), 2.2f);
                case "accent": return Mats.Emissive(light, 1.6f);
                case "screen": return Mats.Emissive(Rgb(0.30f, 0.46f, 0.92f), 1.3f);
                case "hot": return Mats.Emissive(Rgb(1f, 0.42f, 0.10f), 2.2f);
                case "beacon": return Mats.Emissive(Rgb(1f, 0.15f, 0.12f), 3f);
            }
            Material m;
            if (Skins.TryGetValue(slot, out m) && m != null) return m;
            switch (slot)
            {
                case "coals": m = LookMats.Coals(Rgb(1f, 0.42f, 0.10f), 2.6f); break;
                case "glass": m = Pane(); break;
                case "brass": m = LookGear.Worn("gild", Rgb(0.56f, 0.40f, 0.18f)); break;
                case "coin": m = LookGear.Worn("gild", Rgb(0.80f, 0.60f, 0.26f)); break;
                case "silver": m = LookGear.Worn("chrome", Rgb(0.72f, 0.73f, 0.75f)); break;
                case "cloth": m = LookGear.Worn("canvas", Rgb(0.40f, 0.10f, 0.11f)); break;
                case "pale": m = LookGear.Worn("canvas", Rgb(0.66f, 0.58f, 0.45f)); break;
                case "paper": m = LookGear.Worn("canvas", Rgb(0.74f, 0.66f, 0.50f)); break;
                case "bone": m = LookGear.Worn("canvas", Rgb(0.68f, 0.62f, 0.49f)); break;
                case "signal": m = LookGear.Worn("paint", Rgb(0.74f, 0.27f, 0.07f)); break;
                case "paint": m = LookGear.Worn("paint", Rgb(0.52f, 0.53f, 0.54f)); break;
                case "wood": m = Scan("wood", new LookRow { Map = "WoodDark", Tile = 1.1f, Desat = 0.35f, Bump = 1f, Smooth = 0.55f, Macro = 0f, Grime = 0.15f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0.35f }, Rgb(0.33f, 0.215f, 0.13f)); break;
                case "stone": m = Scan("stone", new LookRow { Map = "RockDry", Tile = 1.5f, Desat = 0.65f, Bump = 1.1f, Smooth = 0.6f, Macro = 0f, Grime = 0.15f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0.4f }, Rgb(0.40f, 0.385f, 0.36f)); break;
                case "steel": m = LookGear.Worn("steel", Rgb(0.30f, 0.31f, 0.33f)); break;
                default: m = LookGear.Worn(slot, LookGear.Usual(slot)); break;
            }
            if (m == null) m = Mats.DarkMetal;
            Skins[slot] = m;
            return m;
        }

        private static Material Lit(Material m, Color light)
        {
            return m != null ? m : Mats.Emissive(light, 1.8f);
        }

        // ------------------------------------------------------------------ hanging parts

        private static Renderer Draw(Transform parent, string part, int level, Color light)
        {
            GearPart p = LookGear.Get(part, level);
            Material[] mats = new Material[p.Slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = Skin(p.Slots[i], light);
            return Shapes.MeshObject("Look " + part + " " + level, LookGear.Solid(part, level), mats, parent, true).GetComponent<MeshRenderer>();
        }

        /// <summary>Hangs a part on a node: the full shape close by, the thin one further off. small = pickups, which stay visible for longer.</summary>
        private static Transform Hang(Transform parent, LookPiece piece, Color light, bool small = false)
        {
            GameObject go = new GameObject("Look " + piece.Part);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = piece.At;
            go.transform.localRotation = Quaternion.Euler(piece.Turn);
            go.transform.localScale = piece.Scale;
            Renderer near = Draw(go.transform, piece.Part, 0, light);
            Renderer far = LookGear.Get(piece.Part, 1) != null ? Draw(go.transform, piece.Part, 1, light) : near;
            LOD[] lods = far == near ? new[] { new LOD(small ? 0.002f : 0.004f, new[] { near }) } : new[] { new LOD(small ? 0.05f : 0.09f, new[] { near }), new LOD(small ? 0.002f : 0.004f, new[] { far }) };
            LODGroup group = go.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            // Drawn only, never solid: the camera is told, so it does not sit behind a stall's roof (CameraScenery).
            if (!small) CameraScenery.Note(near);
            return go.transform;
        }

        private static Transform Hang(Transform parent, string part, Vector3 at, Color light, bool small = false)
        {
            return Hang(parent, new LookPiece(part, at), light, small);
        }

        /// <summary>
        /// Takes the old plain shapes under a node away and leaves everything else: nodes, colliders, lights, sounds. keep: shapes that stay
        /// because the game moves or colours them itself.
        /// </summary>
        private static void Strip(Transform root, params Transform[] keep)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool stays = false;
                for (int i = 0; i < keep.Length; i++) stays |= keep[i] != null && r.transform.IsChildOf(keep[i]);
                if (stays) continue;
                r.enabled = false;
                if (r.transform != root && r.transform.childCount == 0 && r.GetComponent<Collider>() == null) UnityEngine.Object.Destroy(r.gameObject);
                else UnityEngine.Object.Destroy(r);
            }
        }

        /// <summary>Hides what a node itself shows; the node stays, because the game turns or moves it.</summary>
        private static void Bare(Transform node)
        {
            MeshRenderer r = node != null ? node.GetComponent<MeshRenderer>() : null;
            if (r == null) return;
            r.enabled = false;
            UnityEngine.Object.Destroy(r);
        }

        // ------------------------------------------------------------------ quest props

        /// <summary>Gives a built quest prop its made look. False (and nothing changed) when the look is off or a part is missing.</summary>
        public static bool Dress(QuestProp p, string kind, Color accent)
        {
            if (p == null || !LookMats.On) return false;
            LookPiece[] all = LookPropsRules.Of(kind);
            for (int i = 0; i < all.Length; i++) if (!LookGear.Has(all[i].Part)) return false;
            Transform root = p.transform;
            Strip(root);
            Color light = LookPropsRules.LightOf(kind, accent);
            Transform last = null;
            for (int i = 0; i < all.Length; i++)
            {
                Transform node = root;
                if (all[i].Node == "Bob" && p.Bob != null) node = p.Bob;
                else if (all[i].Node != null && root.Find(all[i].Node) != null) node = root.Find(all[i].Node);
                last = Hang(node, all[i], light);
            }
            Vector4 f;
            if (p.Flame != null && LookPropsRules.FlameOf(kind, out f))
            {
                Color tint = kind == "Shrine" ? Rgb(0.55f, 0.82f, 1f) : Color.white;
                LookRoadStopView.Flame(p.Flame.transform, new Vector3(f.x, f.y, f.z), f.w, tint);
                p.Flame.AddComponent<LookPropFire>().Watch(last, all[all.Length - 1].Part, Skin("dark", light));
            }
            return true;
        }

        /// <summary>After a machine was blown up: every part of it goes as dark as its first surface, so no lamp shines on in a wreck.</summary>
        public static void Burnt(GameObject go)
        {
            if (go == null || !LookMats.On) return;
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material dark = r.sharedMaterial;
                int n = r.sharedMaterials.Length;
                if (dark == null || n < 2) continue;
                Material[] all = new Material[n];
                for (int i = 0; i < n; i++) all[i] = dark;
                r.sharedMaterials = all;
            }
        }
    }

    /// <summary>Sits on a prop's flame node: while the flame is out, the coals and the light in the bowl are dark too.</summary>
    public sealed class LookPropFire : MonoBehaviour
    {
        private Renderer[] _parts;
        private Material[][] _lit, _out;

        /// <summary>Remembers the part whose coals follow the flame; cold is what they look like when it is out.</summary>
        public void Watch(Transform look, string part, Material cold)
        {
            if (look == null || cold == null) return;
            _parts = look.GetComponentsInChildren<MeshRenderer>(true);
            _lit = new Material[_parts.Length][];
            _out = new Material[_parts.Length][];
            for (int i = 0; i < _parts.Length; i++)
            {
                _lit[i] = _parts[i].sharedMaterials;
                _out[i] = _parts[i].sharedMaterials;
                GearPart p = LookGear.Get(part, i);
                for (int k = 0; p != null && k < _out[i].Length && k < p.Slots.Length; k++)
                    if (p.Slots[k] == "coals" || p.Slots[k] == "core") _out[i][k] = cold;
            }
            if (!gameObject.activeInHierarchy) Show(_out);
        }

        private void OnEnable()
        {
            Show(_lit);
        }

        private void OnDisable()
        {
            Show(_out);
        }

        private void Show(Material[][] set)
        {
            if (_parts == null || set == null) return;
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) _parts[i].sharedMaterials = set[i];
        }
    }
}
