using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How one row of the credits is written.</summary>
    public enum CreditKind
    {
        /// <summary>The name of the game.</summary>
        Title,
        /// <summary>Large white words.</summary>
        Big,
        /// <summary>A golden heading.</summary>
        Heading,
        /// <summary>A name.</summary>
        Line,
        /// <summary>A quiet explanation.</summary>
        Small,
        /// <summary>Empty space.</summary>
        Gap
    }

    /// <summary>One row of the credits.</summary>
    public struct CreditRow
    {
        /// <summary>How it is written.</summary>
        public CreditKind Kind;
        /// <summary>The words.</summary>
        public string Text;

        /// <summary>A row with its words.</summary>
        public CreditRow(CreditKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>
    /// Everything the credits page shows, collected by hand from the CREDITS files in the art folders. The names of the CC BY
    /// creators must stay exactly as they are: their licenses ask for it. No engine calls, so the tests can read it.
    /// </summary>
    public static class CreditsText
    {
        /// <summary>How long the page scrolls when no button is held.</summary>
        public const float Seconds = 60f;

        private static CreditRow T(string s) { return new CreditRow(CreditKind.Title, s); }
        private static CreditRow B(string s) { return new CreditRow(CreditKind.Big, s); }
        private static CreditRow H(string s) { return new CreditRow(CreditKind.Heading, s); }
        private static CreditRow L(string s) { return new CreditRow(CreditKind.Line, s); }
        private static CreditRow S(string s) { return new CreditRow(CreditKind.Small, s); }
        private static CreditRow Gap { get { return new CreditRow(CreditKind.Gap, ""); } }

        /// <summary>All rows from top to bottom.</summary>
        public static readonly CreditRow[] Rows =
        {
            T("NEON SYNDICATE"),
            B("Las Veyra"),
            Gap,
            B("Created and directed by Tyler"),
            S("Made with the help of AI, from the first street to the last line."),
            Gap,

            H("THE PEOPLE OF LAS VEYRA"),
            L("Malik Veyr and Luma"),
            L("Mara Solane, who heals"),
            L("Jax Calder, who builds"),
            L("Nico Ash, who drives"),
            L("Dante Rook, who knows the water"),
            L("June Pyre, who keeps the peace"),
            L("Iris Moon, who remembers"),
            L("Officer Valez, who reads the names"),
            L("Ion Solane, who made the first map"),
            L("Sable Knox, who wanted the crown"),
            Gap,

            H("MADE FOR THIS GAME"),
            L("The city, its people and its creatures"),
            L("Vehicles, weapons and powers"),
            L("Every sound, every song and every voice of a creature"),
            Gap,

            H("ART USED UNDER THE CC BY LICENSE"),
            L("Hair 17, by culturalibre"),
            L("Skintight body suit, by TioMegamanX"),
            S("From the MakeHuman community. Fitted to the bodies of this game; the suit was painted anew."),
            S("License: Creative Commons Attribution, creativecommons.org/licenses"),
            Gap,

            H("MORE ART FROM THE MAKEHUMAN COMMUNITY"),
            L("Hair 13, Hair 14, Hero mask 2 and Hero mask 3, by culturalibre"),
            L("Beard Sigmund and Wig bun with braids, by grinsegold"),
            L("Sporty tracksuit hoodie dress, by elvs"),
            L("Chinese bob hair, by o4saken"),
            L("Hooded bodysuit, by slayer227"),
            L("Tattooed skin and dark makeup skin, by members of the community"),
            L("Bodies, skins, eyes and teeth: MakeHuman system assets"),
            S("License: Creative Commons Attribution or CC0. Fitted to the bodies of this game."),
            Gap,

            H("SCANNED STONE, WOOD, CLOTH AND EARTH"),
            L("Rob Tuytel"),
            L("Dimitrios Savva"),
            L("Rico Cilliers"),
            L("Charlotte Baglioni"),
            L("Amal Kumar"),
            L("Dario Barresi"),
            L("colormass"),
            L("Jenelle van Heerden"),
            L("Sergej Majboroda"),
            S("Given to everybody through Poly Haven, CC0."),
            Gap,

            H("ROCKS, TREES, MOSS AND LEAVES"),
            L("Poly Haven and ambientCG"),
            S("Given to everybody, CC0. creativecommons.org/publicdomain/zero/1.0"),
            Gap,

            H("THANK YOU"),
            L("To everyone who gives their art away for free."),
            L("To everyone who tried this city while it was still being built."),
            L("And to you, for walking a father home."),
            Gap,
            B("The lights of Las Veyra stay on.")
        };

        /// <summary>The height a row takes on a page that is 1080 high.</summary>
        public static float Height(CreditKind kind)
        {
            switch (kind)
            {
                case CreditKind.Title: return 92f;
                case CreditKind.Big: return 58f;
                case CreditKind.Heading: return 58f;
                case CreditKind.Line: return 42f;
                case CreditKind.Small: return 34f;
                default: return 74f;
            }
        }

        /// <summary>The height of all rows together.</summary>
        public static float Length()
        {
            float h = 0f;
            for (int i = 0; i < Rows.Length; i++) h += Height(Rows[i].Kind);
            return h;
        }

        /// <summary>
        /// How far the page has moved after a time: the first row starts in the lower half of the page, the last row leaves at
        /// the top when Seconds are over.
        /// </summary>
        public static float Scrolled(float seconds, float pageHeight)
        {
            return Mathf.Clamp01(seconds / Seconds) * (Length() + pageHeight * StartAt);
        }

        /// <summary>Where the first row starts, as a part of the page height from the top.</summary>
        public const float StartAt = 0.62f;
    }
}
