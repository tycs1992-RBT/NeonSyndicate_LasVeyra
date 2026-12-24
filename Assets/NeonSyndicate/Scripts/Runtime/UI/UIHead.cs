using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The letters of large headings: a carved serif from the player's own system (nothing is shipped), and a gold sheen for
    /// the title. Without such a font the normal letters are used. UIKit asks for it for every text of 34 and larger.
    /// </summary>
    public static class UIHead
    {
        /// <summary>Texts of this size and larger are headings.</summary>
        public const int From = 34;

        private static readonly string[] Names = { "Palatino Linotype", "Palatino", "Book Antiqua", "Cambria", "Times New Roman" };
        private static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        private static Font _font;
        private static bool _tried;

        /// <summary>Forgets the font and its styles (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Styles.Clear();
            _font = null;
            _tried = false;
        }

        /// <summary>The heading font, or the normal font when the system has none of ours.</summary>
        public static Font Font
        {
            get
            {
                if (!_tried)
                {
                    _tried = true;
                    try { _font = UnityEngine.Font.CreateDynamicFontFromOSFont(Names, 48); }
                    catch (Exception e) { Log.Warn("Heading font: " + e.Message); }
                }
                return _font != null ? _font : Mats.UIFont;
            }
        }

        /// <summary>
        /// Large words in gold: light at the top of the letters, deep in the middle, lit again at the foot, with a soft dark
        /// edge. top, middle and foot are the three colours of the sheen.
        /// </summary>
        public static void Metal(Rect r, string text, int size, Color top, Color middle, Color foot, float alpha)
        {
            if (string.IsNullOrEmpty(text) || alpha <= 0f) return;
            text = LookWords.Seen(text);
            GUIStyle s = Style(size);
            Color old = GUI.color;
            float d = Mathf.Max(1f, size * 0.03f);
            GUI.color = new Color(0.03f, 0.015f, 0.04f, 0.5f * alpha);
            GUI.Label(new Rect(r.x + d * 2f, r.y + d * 2.4f, r.width, r.height), text, s);
            GUI.Label(new Rect(r.x - d * 0.6f, r.y - d * 0.4f, r.width, r.height), text, s);
            GUI.color = new Color(0.10f, 0.05f, 0.03f, 0.9f * alpha);
            GUI.Label(new Rect(r.x + d, r.y + d * 1.2f, r.width, r.height), text, s);
            // The letters stand around the middle line of the box: slices from their top to their foot take the sheen.
            const int slices = 9;
            float from = r.height * 0.5f - size * 0.46f, to = r.height * 0.5f + size * 0.40f, step = (to - from) / slices, lap = 1.5f / Mathf.Max(0.2f, UIKit.Scale);
            for (int i = 0; i < slices; i++)
            {
                // The edge of a clipped slice is soft: each slice reaches a little into its neighbours, so no dark line shows.
                float a = i == 0 ? 0f : from + step * i - lap, b = i == slices - 1 ? r.height : from + step * (i + 1) + lap, t = (i + 0.5f) / slices;
                Color c = t < 0.55f ? Color.Lerp(top, middle, t / 0.55f) : Color.Lerp(middle, foot, (t - 0.55f) / 0.45f);
                c.a = alpha;
                GUI.BeginGroup(new Rect(r.x, r.y + a, r.width, b - a));
                GUI.color = c;
                GUI.Label(new Rect(0f, -a, r.width, r.height), text, s);
                GUI.EndGroup();
            }
            GUI.color = old;
        }

        /// <summary>The game's name and place, as on the loading picture and the title page. y is the top edge.</summary>
        public static void GameTitle(float width, float y, float alpha)
        {
            Metal(new Rect(0f, y, width, 130f), "NEON SYNDICATE", 108, new Color(1f, 0.96f, 0.84f), new Color(0.86f, 0.64f, 0.30f), new Color(1f, 0.86f, 0.56f), alpha);
            Color violet = new Color(0.80f, 0.70f, 1f, 0.95f * alpha);
            UIKit.Text(new Rect(0f, y + 118f, width, 56f), "L A S   V E Y R A", 40, violet, TextAnchor.MiddleCenter, FontStyle.Normal);
            // A thin gold line on both sides of the second row.
            Color line = new Color(0.86f, 0.68f, 0.38f, 0.75f * alpha);
            float half = UIKit.Measure("L A S   V E Y R A", 40, FontStyle.Normal).x * 0.5f + 34f, mid = width * 0.5f;
            UIKit.Rect(new Rect(mid - half - 210f, y + 146f, 210f, 2f), line);
            UIKit.Rect(new Rect(mid + half, y + 146f, 210f, 2f), line);
        }

        private static GUIStyle Style(int size)
        {
            GUIStyle s;
            if (Styles.TryGetValue(size, out s) && s != null) return s;
            s = new GUIStyle(GUI.skin != null ? GUI.skin.label : GUIStyle.none)
            {
                font = Font,
                fontSize = size,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            s.normal.textColor = Color.white;
            Styles[size] = s;
            return s;
        }
    }
}
