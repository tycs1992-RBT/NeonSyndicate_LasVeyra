using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one helper for names in the world (maker streets2): takes the lettering of an old flat board and gives it a
    /// carrier from the kit (carved pale stone, a slab on chains, a scroll of dark wood with a brass rim), the serif
    /// font in small capitals, dark and sunk into stone or brass on wood. The letters have no light of their own: a small
    /// crystal of the quarter's family sits beside them. Plates are drawn by the shared field and do not move.
    /// </summary>
    public static class LookPlate
    {
        private static readonly Color Sunk = new Color(0.012f, 0.008f, 0.005f), Lip = new Color(1f, 0.96f, 0.86f, 0.62f);
        private static readonly Color Brass = new Color(0.88f, 0.66f, 0.30f), Shade = new Color(0.07f, 0.04f, 0.02f, 0.8f);
        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();
        private static readonly HashSet<string> Missing = new HashSet<string>();

        /// <summary>How many plates stand since the world was built.</summary>
        public static int Count { get; private set; }

        /// <summary>Forgets materials and warnings (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            Made.Clear();
            Missing.Clear();
            Count = 0;
        }

        /// <summary>
        /// Makes new lettering on a plate: at is the middle of the letters, turn looks from the reader to the wall, width and
        /// height are the field of the letters in metres. The lettering comes back even when the plate could not be made.
        /// </summary>
        public static TextMesh Make(Transform parent, Vector3 at, Quaternion turn, float width, float height, string words, PlateKind kind, string family = null)
        {
            Font font = LookMats.On ? UIHead.Font : Mats.UIFont;
            if (font == null || string.IsNullOrEmpty(words)) return null;
            GameObject go = new GameObject("Plate " + words);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, turn);
            TextMesh t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = words;
            t.fontSize = LookPlateRules.Large;
            t.characterSize = height * 0.1f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = new Color(1f, 0.93f, 0.73f);
            Quiet(go.GetComponent<MeshRenderer>(), font);
            Dress(t, width, height, kind, family);
            return t;
        }

        /// <summary>
        /// Gives existing lettering its plate. width and height: the field of the letters in metres (the plate is about a
        /// sixth larger). oldBoard: the flat board it stood on, which is hidden. False when the look is off or the part is
        /// missing: the caller then keeps what it has today.
        /// </summary>
        public static bool Dress(TextMesh text, float width, float height, PlateKind kind, string family = null, Renderer oldBoard = null)
        {
            if (text == null || !LookKit.On || width <= 0.05f || height <= 0.05f) return false;
            string part = LookPlateRules.Part(kind);
            if (!LookKit.Has(part))
            {
                if (Missing.Add(part)) Log.Warn("Name plate part missing, the old board stays: " + part);
                return false;
            }
            Transform t = text.transform;
            Vector3 at = t.position;
            if (string.IsNullOrEmpty(family)) family = LookWaysideRules.Style(LandmarkRules.FamilyAt(at.x, at.z));
            Matrix4x4 m = Matrix4x4.TRS(at + t.forward * 0.012f, t.rotation, new Vector3(width / LookPlateRules.FieldWide, height / LookPlateRules.FieldHigh, Mathf.Clamp(height, 0.6f, 1.2f)));
            if (!LookField.Add(part, LookPlateRules.Style + family, m, t)) return false;

            Font font = UIHead.Font;
            string plain = LookWords.Sign(text.text ?? "").ToUpperInvariant();
            text.font = font;
            text.fontSize = LookPlateRules.Large;
            text.richText = true;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.lineSpacing = 0.86f;
            float fieldWide = LookPlateRules.UsableWide(kind, width), fieldHigh = LookPlateRules.UsableHigh(height), wide, high;
            Measure(font, plain, text.characterSize, text.lineSpacing, out wide, out high);
            float fit = LookPlateRules.Fit(wide, high, fieldWide, fieldHigh);
            int cut = LookPlateRules.BreakAt(plain);
            if (cut > 0)
            {
                // A long name reads larger on two lines.
                string two = plain.Substring(0, cut) + "\n" + plain.Substring(cut + 1);
                Measure(font, two, text.characterSize, text.lineSpacing, out wide, out high);
                float fitTwo = LookPlateRules.Fit(wide, high, fieldWide, fieldHigh);
                if (fitTwo > fit * 1.15f) { plain = two; fit = fitTwo; }
            }
            text.characterSize *= fit;
            text.text = LookPlateRules.SmallCaps(plain);
            bool wood = kind == PlateKind.Scroll;
            text.color = wood ? Brass : Sunk;
            Quiet(text.GetComponent<MeshRenderer>(), font);

            // The cut of the chisel: the same letters once more, a hair lower and behind, pale on stone and dark on wood.
            GameObject cutGo = new GameObject("Carve");
            cutGo.transform.SetParent(t, false);
            float hair = text.characterSize * 0.11f;
            cutGo.transform.localPosition = new Vector3(hair, -hair, 0.003f);
            TextMesh twin = cutGo.AddComponent<TextMesh>();
            twin.font = font; twin.fontSize = text.fontSize; twin.richText = true; twin.fontStyle = text.fontStyle;
            twin.anchor = text.anchor; twin.alignment = text.alignment; twin.lineSpacing = text.lineSpacing;
            twin.characterSize = text.characterSize; twin.text = text.text; twin.color = wood ? Shade : Lip;
            Quiet(cutGo.GetComponent<MeshRenderer>(), font);
            // always painted first: seen from below its middle lies nearer to the eye and it would cover the letters
            cutGo.GetComponent<MeshRenderer>().sortingOrder = -1;

            if (oldBoard != null) oldBoard.enabled = false;
            float cx, cy;
            LookPlateRules.Crystal(kind, out cx, out cy);
            // The crystal beside the letters is the plate's light after dusk (painted by LookNight, never a real lamp).
            LookNight.Note(m.MultiplyPoint3x4(new Vector3(cx, cy - 0.4f, -0.05f)), 1f, family);
            Count++;
            return true;
        }

        /// <summary>The serif letters of the look for words that hang free in the air and turn to the reader.</summary>
        public static void Letters(TextMesh t)
        {
            if (t == null || !LookMats.On || UIHead.Font == null) return;
            t.font = UIHead.Font;
            t.fontStyle = FontStyle.Bold;
            Quiet(t.GetComponent<MeshRenderer>(), UIHead.Font);
        }

        private static void Quiet(MeshRenderer r, Font font)
        {
            if (r == null) return;
            r.sharedMaterial = LookMats.Text(font);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>The size of small capital lettering in metres, from the font's own widths (works before the first frame).</summary>
        private static void Measure(Font font, string plain, float characterSize, float lineSpacing, out float wide, out float high)
        {
            bool[] small = LookPlateRules.Smalls(plain);
            font.RequestCharactersInTexture(plain, LookPlateRules.Large, FontStyle.Bold);
            font.RequestCharactersInTexture(plain, LookPlateRules.Small, FontStyle.Bold);
            float best = 0f, line = 0f;
            int lines = 1;
            for (int i = 0; i < plain.Length; i++)
            {
                char ch = plain[i];
                CharacterInfo info;
                if (ch == '\n') { line = 0f; lines++; continue; }
                if (font.GetCharacterInfo(ch, out info, small[i] ? LookPlateRules.Small : LookPlateRules.Large, FontStyle.Bold)) line += info.advance;
                else line += LookPlateRules.Large * 0.5f;
                if (line > best) best = line;
            }
            wide = best * 0.1f * characterSize;
            // Capitals fill about seven tenths of a line; further lines add a whole line each.
            high = LookPlateRules.Large * 0.1f * characterSize * (0.72f + (lines - 1) * 1.15f * lineSpacing);
        }

        /// <summary>
        /// The material of a slot for the styles "plate_family" and "street_family" (called by LookKit): pale stone, dark or
        /// light oak, brass, black iron, cloth in the deep colour of the family, sacking, creeper green, wax and candle light.
        /// Null for a slot it does not know: the kit then uses its own.
        /// </summary>
        public static Material Surface(string slot, string style)
        {
            bool plate = style.StartsWith(LookPlateRules.Style, System.StringComparison.Ordinal);
            string family = style.Substring(style.IndexOf('_') + 1);
            switch (slot)
            {
                case "stone": return LookKit.Surface("plate", "stone", "pale");
                case "rock": return LookKit.Surface("plate", "rock", "dark");
                case "gild": return LookKit.Surface("plate", "gild", "pale");
                case "iron": return LookKit.Surface("plate", "iron", "pale");
                case "slate": return LookKit.Surface("plate", "slate", "dark");
                case "crystal": return LookKit.Surface("plate", "crystal", family);
                case "wood":
                    if (!plate) return LookKit.Surface("plate", "wood", "pale");
                    return Own("dark oak", new LookRow { Map = "WoodPlanks", Tile = 1.2f, Tint = C(0.36f, 0.27f, 0.21f), Smooth = 0.8f, Grime = 0.55f, Moss = 0.1f });
                case "cloth": return Own("cloth " + family, new LookRow { Map = "RockDry", Tile = 0.5f, Desat = 1f, Tint = Cloth(family), Bump = 0.5f, Smooth = 0.15f, Grime = 0.4f, Moss = 0f, Wet = 0.3f });
                case "sack": case "rope": return Own("sacking", new LookRow { Map = "RockDry", Tile = 0.4f, Desat = 1f, Tint = C(0.55f, 0.46f, 0.33f), Bump = 0.7f, Smooth = 0.1f, Grime = 0.5f, Moss = 0f, Wet = 0.3f });
                case "vine": return Own("creeper", new LookRow { Map = "RockDry", Tile = 0.6f, Desat = 1f, Tint = C(0.20f, 0.36f, 0.14f), Bump = 0.5f, Smooth = 0.35f, Grime = 0.3f, Moss = 0f });
                case "wax": return Own("wax", new LookRow { Map = "MarbleFloor", Tile = 0.6f, Desat = 1f, Tint = C(0.86f, 0.80f, 0.66f), Bump = 0.3f, Smooth = 0.9f, Grime = 0.3f, Moss = 0f });
                case "lamp":
                    Material flame;
                    if (Made.TryGetValue("flame", out flame) && flame != null) return flame;
                    flame = LookMats.GearGlow(new Color(1f, 0.55f, 0.14f), 1.9f);
                    if (flame != null) flame.enableInstancing = true;
                    Made["flame"] = flame;
                    return flame;
                default: return null;
            }
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b); }

        /// <summary>The deep colour of a family for awnings and banners: cloth, not light.</summary>
        private static Color Cloth(string family)
        {
            switch (family)
            {
                case "ember": return C(0.56f, 0.17f, 0.10f);
                case "storm": return C(0.12f, 0.42f, 0.40f);
                case "void": return C(0.30f, 0.17f, 0.46f);
                default: return C(0.20f, 0.33f, 0.52f);
            }
        }

        private static Material Own(string key, LookRow row)
        {
            Material m;
            if (Made.TryGetValue(key, out m) && m != null) return m;
            m = LookMats.Make("Look street " + key, row);
            if (m != null)
            {
                if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
                m.enableInstancing = true;
            }
            Made[key] = m;
            return m;
        }
    }
}
