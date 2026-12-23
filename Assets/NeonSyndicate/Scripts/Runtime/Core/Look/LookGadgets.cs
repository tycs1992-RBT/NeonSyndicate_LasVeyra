using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the six gadgets as real things made in Blender (tools/look/blender/gadgets.py): worn brass, dark steel, glass and one
    /// light each in the gadget's own colour. Only what is drawn: sizes, pivots, muzzles and colliders stay where GadgetModels has them.
    /// Every builder gives null when the look is off or a part is missing, and GadgetModels then builds its plain shapes.
    /// </summary>
    public static class LookGadgets
    {
        private static readonly Dictionary<string, Material> Panes = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Mesh> Sheets = new Dictionary<string, Mesh>(StringComparer.Ordinal);
        private static Shader _glass;

        /// <summary>How wide one hexagon of the Lattice shield is, in metres.</summary>
        private const float Comb = 0.115f;

        public static void ResetStatics()
        {
            Panes.Clear();
            Sheets.Clear();
            _glass = null;
        }

        /// <summary>True when all these parts exist and the look is on.</summary>
        private static bool Has(string part, string second = null)
        {
            if (!LookMats.On || !LookGear.Has("gadget_" + part) || (second != null && !LookGear.Has("gadget_" + second))) return false;
            if (_glass == null) _glass = Resources.Load<Shader>("Look/Shaders/LookGlass");
            return _glass != null && _glass.isSupported;
        }

        // ------------------------------------------------------------------ surfaces

        /// <summary>Glass in a colour (alpha = how strong it stands); cells above 0 make it the hard light of the Lattice shield.</summary>
        private static Material Glass(Color c, float alpha, float cells)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + " " + Mathf.RoundToInt(alpha * 100f) + " " + Mathf.RoundToInt(cells * 1000f);
            Material m;
            if (Panes.TryGetValue(key, out m) && m != null) return m;
            m = new Material(_glass) { name = "Look glass " + key, enableInstancing = true };
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha));
            m.SetFloat("_Cells", cells);
            Panes[key] = m;
            return m;
        }

        private static Material Skin(string slot, Color light)
        {
            Material m = null;
            switch (slot)
            {
                case "glow": m = LookMats.GearGlow(light, 2.2f); break;
                case "lens": m = LookMats.GearGlow(Color.Lerp(light, Color.white, 0.2f), 1.4f); break;
                case "core": m = Mats.Emissive(Color.Lerp(light, Color.white, 0.1f), 2.4f); break;
                case "glass": m = Glass(Color.Lerp(light, Color.white, 0.6f), 0.14f, 0f); break;
                case "brass": m = LookGear.Worn("gild", LookGear.Usual("brass")); break;
                default: m = LookGear.Worn(slot, LookGear.Usual(slot)); break;
            }
            return m != null ? m : Mats.Emissive(light, 2f);
        }

        // ------------------------------------------------------------------ hanging parts

        private static Transform Node(Transform parent, string name, Vector3 at)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.transform;
        }

        private static Renderer Draw(Transform parent, string part, int level, Color light)
        {
            GearPart p = LookGear.Get("gadget_" + part, level);
            Material[] mats = new Material[p.Slots.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = Skin(p.Slots[i], light);
            return Shapes.MeshObject("Look " + part + " " + level, LookGear.Solid("gadget_" + part, level), mats, parent, true).GetComponent<MeshRenderer>();
        }

        /// <summary>Hangs a part on a node: the full shape close by, the thin one further off.</summary>
        private static void Hang(Transform node, string part, Color light)
        {
            LOD[] lods = { new LOD(0.07f, new[] { Draw(node, part, 0, light) }), new LOD(0.004f, new[] { Draw(node, part, 1, light) }) };
            LODGroup group = node.gameObject.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        /// <summary>A standing sheet with cut corners, its foot on the origin. Texture places are metres; red is 1 at the rim and 0 inside.</summary>
        private static Mesh Sheet(float w, float h, float cut, float rim)
        {
            string key = Mathf.RoundToInt(w * 1000f) + "x" + Mathf.RoundToInt(h * 1000f);
            Mesh m;
            if (Sheets.TryGetValue(key, out m) && m != null) return m;
            Vector3[] v = new Vector3[16];
            Vector3[] n = new Vector3[16];
            Vector2[] uv = new Vector2[16];
            Color32[] c = new Color32[16];
            for (int ring = 0; ring < 2; ring++)
            {
                float x = w * 0.5f - ring * rim, y = h * 0.5f - ring * rim, k = cut - ring * rim * 0.586f;
                float[] px = { -x + k, x - k, x, x, x - k, -x + k, -x, -x }, py = { -y, -y, -y + k, y - k, y, y, y - k, -y + k };
                for (int i = 0; i < 8; i++)
                {
                    int at = ring * 8 + i;
                    v[at] = new Vector3(px[i], py[i] + h * 0.5f, 0f);
                    n[at] = Vector3.forward;
                    uv[at] = new Vector2(px[i], py[i]);
                    c[at] = ring == 0 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                }
            }
            int[] t = new int[8 * 6 + 6 * 3];
            for (int i = 0, at = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                t[at++] = i; t[at++] = j; t[at++] = 8 + j;
                t[at++] = i; t[at++] = 8 + j; t[at++] = 8 + i;
            }
            for (int i = 0; i < 6; i++) { t[48 + i * 3] = 8; t[49 + i * 3] = 9 + i; t[50 + i * 3] = 10 + i; }
            m = new Mesh { name = "Look lattice " + key };
            m.vertices = v;
            m.normals = n;
            m.uv = uv;
            m.colors32 = c;
            m.triangles = t;
            m.RecalculateBounds();
            Sheets[key] = m;
            return m;
        }

        private static Renderer Panel(Transform t, float w, float h, float foot, Material m)
        {
            GameObject go = Shapes.MeshObject("Panel", Sheet(w, h - foot, 0.17f, 0.05f), new[] { m }, t, false);
            go.transform.localPosition = new Vector3(0f, foot, 0f);
            return go.GetComponent<MeshRenderer>();
        }

        // ------------------------------------------------------------------ the gadgets

        /// <summary>The Spindle turret on its jointed legs; the Kiln carries a furnace mouth instead of the ring cage and needle.</summary>
        public static GameObject Turret(bool flame, Color c, out Transform head, out Transform muzzle)
        {
            head = null;
            muzzle = null;
            string top = flame ? "turret_kiln" : "turret_needle";
            if (!Has("turret_base", top)) return null;
            GameObject root = new GameObject("Spindle Turret");
            Hang(Node(root.transform, "Stand", Vector3.zero), "turret_base", c);
            head = Node(root.transform, "Head", new Vector3(0f, 0.78f, 0f));
            Hang(Node(head, "Works", Vector3.zero), top, c);
            muzzle = Node(head, "Muzzle", new Vector3(0f, -0.04f, flame ? 0.48f : 0.56f));
            return root;
        }

        /// <summary>The Skitter mine: a brass beetle with one wing case lifted over its crystal, on six legs that step.</summary>
        public static GameObject Mine(Color c, float scale, out Transform body)
        {
            body = null;
            if (!Has("mine_body", "mine_legs_a") || !Has("mine_legs_b")) return null;
            GameObject root = new GameObject("Skitter Mine");
            body = Node(root.transform, "Body", Vector3.zero);
            body.localScale = Vector3.one * scale;
            Hang(Node(body, "Shell", Vector3.zero), "mine_body", c);
            Transform[] legs = { Node(root.transform, "Legs A", Vector3.zero), Node(root.transform, "Legs B", Vector3.zero) };
            for (int i = 0; i < 2; i++)
            {
                legs[i].localScale = Vector3.one * scale;
                Hang(legs[i], i == 0 ? "mine_legs_a" : "mine_legs_b", c);
            }
            root.AddComponent<LookGadgetMotion>().Legs = legs;
            return root;
        }

        /// <summary>The Moth drone: a brass moth with four ring rotors and four glass wings that beat.</summary>
        public static GameObject Drone(Color c, out Transform[] rotors)
        {
            rotors = null;
            if (!Has("drone_body", "drone_rotor") || !Has("drone_wing", "drone_wing_back")) return null;
            GameObject root = new GameObject("Moth Drone");
            Hang(Node(root.transform, "Moth", Vector3.zero), "drone_body", c);
            rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                rotors[i] = Node(root.transform, "Rotor", Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.3f + Vector3.up * 0.04f);
                Draw(rotors[i], "drone_rotor", 0, c);
            }
            Transform[] wings = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float side = i < 2 ? 1f : -1f;
                bool back = (i & 1) == 1;
                wings[i] = Node(root.transform, "Wing", back ? new Vector3(side * 0.042f, 0.046f, 0.028f) : new Vector3(side * 0.040f, 0.052f, 0.055f));
                wings[i].localScale = new Vector3(side, 1f, 1f);
                Draw(wings[i], back ? "drone_wing_back" : "drone_wing", 1, c);
            }
            root.AddComponent<LookGadgetMotion>().Wings = wings;
            return root;
        }

        /// <summary>The Lattice shield's rail (or the small projector of the carried one) and its sheet of hexagons. Null when the parts are missing.</summary>
        public static Renderer Barrier(Transform t, bool handheld, float w, float h, Color c)
        {
            if (!Has("shield", "shield_lens")) return null;
            if (handheld) Hang(Node(t, "Projector", new Vector3(0f, h * 0.5f - 0.1f, -0.11f)), "shield_lens", c);
            else Hang(Node(t, "Rail", Vector3.zero), "shield", c);
            return Panel(t, w, h, handheld ? 0f : 0.07f, Glass(c, 0.32f, Comb));
        }

        /// <summary>The carried ward's sheet in a material of its own (its alpha shows the capacity; the caller destroys it) with the projector behind it.</summary>
        public static Renderer Ward(Transform t, float w, float h, Color c, out Material own)
        {
            own = null;
            if (!Has("shield_lens")) return null;
            Hang(Node(t, "Projector", new Vector3(0f, h * 0.52f - 0.1f, -0.11f)), "shield_lens", c);
            own = new Material(Glass(c, 0.32f, Comb * 0.8f));
            return Panel(t, w, h, 0f, own);
        }

        /// <summary>The Vapor canister: a brass drum with glass sides and a valve.</summary>
        public static GameObject Canister(Color c)
        {
            if (!Has("drum")) return null;
            GameObject root = new GameObject("Vapor Canister");
            Transform can = Node(root.transform, "Drum", Vector3.zero);
            can.localScale = Vector3.one * 0.55f;
            Hang(can, "drum", c);
            return root;
        }

        /// <summary>The Chime Scanner: a brass tuning fork round a crystal, held at its grip.</summary>
        public static GameObject Scanner(Color c)
        {
            if (!Has("scanner")) return null;
            GameObject root = new GameObject("Chime Scanner");
            Hang(Node(root.transform, "Fork", Vector3.zero), "scanner", c);
            return root;
        }

        /// <summary>Shows the scanner in the player's left hand while its ring or beam goes out.</summary>
        public static void ShowScanner(PlayerController p, Color c)
        {
            if (p == null || p.Rig == null || p.Rig.HandL == null) return;
            GameObject go = GadgetModels.Scanner(c);
            if (go == null) return;
            LookHeldGadget held = go.AddComponent<LookHeldGadget>();
            held.Hand = p.Rig.HandL;
            held.Owner = p.transform;
        }
    }
}
