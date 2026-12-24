using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The one way every page is laid out with the crystal pieces of CrystalUi: a body of dark glass, a carved head with a
    /// thin line of light under it, cards inside the body, and rows. The picked row is never told by colour alone: it has a
    /// lit edge, a brighter glass and a small cut stone at its left end; the row under the pointer or the controller gets a
    /// white edge. Nothing is kept, so there is nothing to reset. Use inside UIKit.BeginScaled.
    /// </summary>
    public static class PagePanel
    {
        /// <summary>Room between the edge of a body and what stands in it, and between two cards.</summary>
        public const float Pad = 24f, Gap = 8f;
        /// <summary>How high the head of a page and the head of a card are.</summary>
        public const float HeadHigh = 46f, CardHead = 30f;
        /// <summary>The width of the cut stone that marks the picked row, with its room.</summary>
        public const float Mark = 18f;

        /// <summary>The glass of a whole page.</summary>
        public static void Body(Rect r) { CrystalUi.Panel(r, CrystalUi.Pale, 1f, 0.78f); }

        /// <summary>A card inside a page: lighter glass, a soft edge in the family's colour (pale when the card has no family).</summary>
        public static void Card(Rect r) { Card(r, CrystalUi.Pale, 0.55f); }

        /// <summary>A card with its own colour and strength of edge.</summary>
        public static void Card(Rect r, Color family, float edge) { CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.58f), new Color(family.r, family.g, family.b, edge)); }

        /// <summary>The head of a page: carved gold letters and a line of light. Returns the y where the page goes on.</summary>
        public static float Head(Rect body, string title) { return Head(body, title, CrystalUi.Gold, 30); }

        /// <summary>The same in a chosen colour and size.</summary>
        public static float Head(Rect body, string title, Color c, int size)
        {
            CrystalUi.Head(new Rect(body.x + Pad, body.y + 8f, body.width - Pad * 2f, HeadHigh - 12f), title, size, c, TextAnchor.MiddleLeft);
            Line(new Rect(body.x + Pad, body.y + HeadHigh - 3f, body.width - Pad * 2f, 2f), c);
            return body.y + HeadHigh + Gap;
        }

        /// <summary>
        /// The title of a page where the page gives its own place for it: carved gold letters with a short line of light
        /// under them, inside r. Pass capitals.
        /// </summary>
        public static void Title(Rect r, string text) { Title(r, text, 28); }

        /// <summary>The same in another size (a narrow place takes 22).</summary>
        public static void Title(Rect r, string text, int size)
        {
            if (string.IsNullOrEmpty(text)) return;
            float high = Mathf.Min(r.height, size + 10f);
            CrystalUi.Head(new Rect(r.x, r.y, r.width, high - 2f), text, size, CrystalUi.Gold, TextAnchor.MiddleLeft);
            Line(new Rect(r.x, r.y + high - 1f, Mathf.Min(r.width, CrystalUi.HeadWidth(text, size) + 70f), 1.5f), CrystalUi.Gold);
        }

        /// <summary>The head of a card or of a group of rows: smaller carved letters in the family's colour over a line.</summary>
        public static void GroupHead(Rect r, string title, Color family)
        {
            CrystalUi.Head(new Rect(r.x, r.y, r.width, r.height - 4f), title, 18, family, TextAnchor.LowerLeft);
            Line(new Rect(r.x, r.yMax - 3f, r.width, 1.5f), family);
        }

        /// <summary>A line of light that fades toward its right end.</summary>
        public static void Line(Rect r, Color c)
        {
            UIKit.Rect(new Rect(r.x, r.y, r.width * 0.5f, r.height), new Color(c.r, c.g, c.b, 0.75f));
            UIKit.Rect(new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.3f, r.height), new Color(c.r, c.g, c.b, 0.42f));
            UIKit.Rect(new Rect(r.x + r.width * 0.8f, r.y, r.width * 0.2f, r.height), new Color(c.r, c.g, c.b, 0.18f));
        }

        /// <summary>
        /// One row or cell. picked is the one in use, hot the one under the pointer, focused the one the controller stands
        /// on, lit how awake it is (0.5 for a closed thing). The picked one gets the family's edge at full strength and its
        /// stone at the left; text of the row should start after <see cref="Mark"/> when stone is true.
        /// </summary>
        public static void Row(Rect r, bool picked, bool hot, bool focused, Color family, float lit, bool stone)
        {
            if (picked)
            {
                CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.74f), new Color(family.r, family.g, family.b, 1f));
                CrystalUi.Glow(new Rect(r.x - r.height * 0.4f, r.y - r.height * 0.2f, r.height * 1.4f, r.height * 1.4f), new Color(family.r, family.g, family.b, 0.20f));
                if (stone) CrystalUi.Gem(new Rect(r.x + 4f, r.y + (r.height - 16f) * 0.5f, 10f, 16f), Color.white, 1f);
            }
            else CrystalUi.Plate(r, new Color(0f, 0f, 0f, 0.30f + 0.22f * Mathf.Clamp01(lit)), new Color(family.r, family.g, family.b, hot ? 0.25f : 0.20f + 0.25f * Mathf.Clamp01(lit)));
            if (hot && !picked) CrystalUi.Edge(r, Color.white, 0.9f);
            if (focused) UIKit.Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), UIKit.Cyan, 3f);
        }
    }
}
