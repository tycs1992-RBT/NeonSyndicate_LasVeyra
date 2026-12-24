using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where everything stands on the shelf of the Artifacts (Pause > GAUNTLETS, the ARTIFACT socket), free of the engine: two rows
    /// of six, over them what each row is, under them one wide plate for the chosen one. The upper row lies in the six hidden
    /// places, the lower row is earned. Nothing overlaps and nothing leaves the page, tested offline for wide and narrow screens.
    /// The place of the socket itself is GauntletsPageLayout.Artifact.
    /// </summary>
    public static class ArtifactShelfLayout
    {
        public const int Columns = 6, Rows = 2, Buttons = 2;
        /// <summary>The lines of the plate: its state, the name, the short line, the whole rule, where it lies, and an answer to a press.</summary>
        public const int State = 0, Name = 1, Line = 2, Rule = 3, Where = 4, Note = 5, Lines = 6;

        private const float HeadHigh = 30f, RowHead = 22f, Gap = 10f, FootHigh = 26f, PlateLeast = 216f, ButtonHigh = 50f;
        private static readonly float[] LineTop = { 11f, 30f, 67f, 95f, 163f, 191f }, LineHigh = { 18f, 36f, 26f, 66f, 26f, 24f };

        /// <summary>The title of the shelf with the count.</summary>
        public static Rect Head(Rect inside) { return new Rect(inside.x, inside.y, inside.width, HeadHigh); }

        private static float CardHigh(Rect inside)
        {
            return Mathf.Clamp(Mathf.Floor((inside.height - HeadHigh - FootHigh - 4f - PlateLeast - Gap - Rows * (RowHead + Gap)) / Rows), 130f, 196f);
        }

        /// <summary>The words over a row (0 the hidden places, 1 the earned ones).</summary>
        public static Rect RowName(Rect inside, int row)
        {
            return new Rect(inside.x, inside.y + HeadHigh + row * (RowHead + CardHigh(inside) + Gap), inside.width, RowHead);
        }

        /// <summary>The card of one Artifact.</summary>
        public static Rect Card(Rect inside, int id)
        {
            Rect head = RowName(inside, id / Columns);
            float w = (inside.width + Gap) / Columns - Gap;
            return new Rect(inside.x + id % Columns * (w + Gap), head.yMax, w, CardHigh(inside));
        }

        /// <summary>The round picture on a card.</summary>
        public static Rect CardIcon(Rect card)
        {
            float s = Mathf.Min(card.width - 24f, card.height - 62f);
            return new Rect(card.center.x - s * 0.5f, card.y + 7f, s, s);
        }

        public static Rect CardName(Rect card) { return new Rect(card.x + 6f, card.yMax - 53f, card.width - 12f, 22f); }

        /// <summary>The short words under the name: what it does, or how far he is.</summary>
        public static Rect CardWords(Rect card) { return new Rect(card.x + 6f, card.yMax - 31f, card.width - 12f, 18f); }

        /// <summary>How far he is with one that is counted.</summary>
        public static Rect CardBar(Rect card) { return new Rect(card.x + 24f, card.yMax - 11f, card.width - 48f, 6f); }

        /// <summary>The wide plate with everything about the chosen one.</summary>
        public static Rect Plate(Rect inside)
        {
            float top = Card(inside, Columns).yMax + Gap;
            return new Rect(inside.x, top, inside.width, inside.yMax - FootHigh - 4f - top);
        }

        /// <summary>The ring of stones on the plate; the picture stands inside it.</summary>
        public static Rect PlateRing(Rect plate)
        {
            float s = Mathf.Min(plate.height - 24f, 194f);
            return new Rect(plate.x + 14f, plate.center.y - s * 0.5f, s, s);
        }

        /// <summary>The buttons at the right end of the plate (0 wear or take off, 1 back).</summary>
        public static Rect Button(Rect plate, int button)
        {
            float w = Mathf.Clamp(plate.width * 0.16f, 206f, 280f);
            return new Rect(plate.xMax - 16f - w, plate.y + 18f + button * (ButtonHigh + 12f), w, ButtonHigh);
        }

        /// <summary>One line of words on the plate.</summary>
        public static Rect PlateLine(Rect plate, int line)
        {
            float x = PlateRing(plate).xMax + 22f;
            return new Rect(x, plate.y + LineTop[line], Button(plate, 0).x - 22f - x, LineHigh[line]);
        }

        /// <summary>The line at the bottom that says which keys do what.</summary>
        public static Rect Foot(Rect inside) { return new Rect(inside.x, inside.yMax - FootHigh, inside.width, FootHigh); }
    }
}
