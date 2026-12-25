using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where everything stands on the CRYSTALS page, free of the engine: three columns (the hands and their twelve forms, the
    /// core with its sockets and Strains, the powers with their facets), each with a few words about the piece pressed last
    /// at its foot. They share the width of the page and never leave its height. Tested offline for wide, ordinary and
    /// narrow screens.
    /// </summary>
    public static class CrystalPageLayout
    {
        /// <summary>Space around the page, between two columns and between two pieces.</summary>
        public const float Pad = 18f, Gutter = 22f, Gap = 7f;
        /// <summary>The title with its line, and the heading of a column.</summary>
        public const float Head = 66f, Title = 30f;
        /// <summary>Forms stand in four rows of three (a row is a family), Strains in four columns of four (a column is a family).</summary>
        public const int FormColumns = 3, StrainRows = 4, Families = 4, Powers = 17;
        /// <summary>Below this width the texts get smaller and the small lines go.</summary>
        public const float Narrow = 1500f;

        private const float HandHigh = 74f, FormHigh = 102f, CoreHigh = 76f, SocketHigh = 60f, StrainHigh = 60f, PowerFoot = 66f;

        /// <summary>The page without its margins and its title.</summary>
        private static Rect Inside(Rect body)
        {
            return new Rect(body.x + Pad, body.y + Head, body.width - Pad * 2f, body.height - Head - 12f);
        }

        /// <summary>The column of the hands.</summary>
        public static Rect Left(Rect body)
        {
            Rect r = Inside(body);
            return new Rect(r.x, r.y, Mathf.Clamp(r.width * 0.27f, 320f, 520f), r.height);
        }

        /// <summary>The column of the powers.</summary>
        public static Rect Right(Rect body)
        {
            Rect r = Inside(body);
            float w = Mathf.Clamp(r.width * 0.30f, 360f, 580f);
            return new Rect(r.xMax - w, r.y, w, r.height);
        }

        /// <summary>The column of the core.</summary>
        public static Rect Middle(Rect body)
        {
            Rect l = Left(body), r = Right(body);
            float x = l.xMax + Gutter;
            return new Rect(x, l.y, r.x - Gutter - x, l.height);
        }

        // ------------------------------------------------------------------ hands and forms

        /// <summary>The card of one hand (0 the main hand, 1 the off hand).</summary>
        public static Rect Hand(Rect left, int hand)
        {
            float w = (left.width - Gap) * 0.5f;
            return new Rect(left.x + hand * (w + Gap), left.y + Title, w, HandHigh);
        }

        /// <summary>One of the twelve forms.</summary>
        public static Rect Form(Rect left, int form)
        {
            float w = (left.width + Gap) / FormColumns - Gap;
            return new Rect(left.x + form / Families * (w + Gap), left.y + Title + HandHigh + 10f + form % Families * (FormHigh + Gap), w, FormHigh);
        }

        /// <summary>Everything about the form pressed last, below them all.</summary>
        public static Rect FormNote(Rect left)
        {
            float top = Form(left, Families - 1).yMax + 10f;
            return new Rect(left.x, top, left.width, left.yMax - top);
        }

        // ------------------------------------------------------------------ core, sockets, Strains

        /// <summary>What the next level gives and costs, with its button.</summary>
        public static Rect Core(Rect middle)
        {
            return new Rect(middle.x, middle.y + Title, middle.width, CoreHigh);
        }

        /// <summary>The button beside the price of the next level.</summary>
        public static Rect CoreButton(Rect middle)
        {
            Rect r = Core(middle);
            float w = Mathf.Clamp(r.width * 0.29f, 150f, 210f);
            return new Rect(r.xMax - w, r.y + 8f, w, 46f);
        }

        /// <summary>One piece of the price (money first, then up to five materials): three beside each other.</summary>
        public static Rect Price(Rect middle, int piece)
        {
            Rect r = Core(middle);
            float w = (CoreButton(middle).x - 10f - r.x) / 3f;
            return new Rect(r.x + piece % 3 * w, r.y + 26f + piece / 3 * 22f, w - 6f, 22f);
        }

        /// <summary>One socket of the core.</summary>
        public static Rect Socket(Rect middle, int slot)
        {
            float w = (middle.width + Gap) / ResonatorRules.MaxSockets - Gap;
            return new Rect(middle.x + slot * (w + Gap), middle.y + Title + CoreHigh + 8f, w, SocketHigh);
        }

        /// <summary>One Strain (its place in StrainRules.All): the column is its family.</summary>
        public static Rect Strain(Rect middle, int index)
        {
            float w = (middle.width + Gap) / Families - Gap, top = middle.y + Title + CoreHigh + SocketHigh + 20f;
            return new Rect(middle.x + index % Families * (w + Gap), top + index / Families * (StrainHigh + Gap), w, StrainHigh);
        }

        /// <summary>Everything about the Strain pressed last, below them all.</summary>
        public static Rect Details(Rect middle)
        {
            float top = Strain(middle, StrainRules.All.Length - 1).yMax + 10f;
            return new Rect(middle.x, top, middle.width, middle.yMax - top);
        }

        // ------------------------------------------------------------------ powers

        /// <summary>One power with its two facets.</summary>
        public static Rect Power(Rect right, int power)
        {
            float top = right.y + Title, high = (right.yMax - PowerFoot - top) / Powers - 4f;
            return new Rect(right.x, top + power * (high + 4f), right.width, high);
        }

        /// <summary>One facet (1 or 2) inside the row of its power.</summary>
        public static Rect Facet(Rect row, int facet)
        {
            float name = row.width * 0.33f, w = (row.width - name - Gap * 2f) * 0.5f;
            return new Rect(row.x + name + Gap + (facet - 1) * (w + Gap), row.y, w, row.height);
        }

        /// <summary>The lines about the facet pressed last.</summary>
        public static Rect PowerNote(Rect right)
        {
            return new Rect(right.x, right.yMax - PowerFoot + 6f, right.width, PowerFoot - 6f);
        }

        /// <summary>Where a form comes from that he does not own yet, short enough for its card.</summary>
        public static string HowToEarn(FormSource source)
        {
            switch (source)
            {
                case FormSource.Trial: return "Win a trial in the Proving Ring in front of Veyra Lofts.";
                case FormSource.Boss: return "Beat a great boss for the first time.";
                case FormSource.Captain: return "Beat the captain of a keep.";
                case FormSource.Forge: return "Make it at the Forge with crystals.";
                default: return "The story gives it to you.";
            }
        }
    }
}
