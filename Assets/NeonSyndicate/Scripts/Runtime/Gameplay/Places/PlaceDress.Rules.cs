namespace NeonSyndicate
{
    /// <summary>
    /// The plain numbers of the hall dressing (ribs, trims, windows, lamps of painted light) of the four hidden places.
    /// Engine free, so the EditMode tests can read it. Colours are three floats, red, green and blue.
    /// </summary>
    public static class PlaceDressRules
    {
        /// <summary>The places that have a dressing part.</summary>
        public static readonly string[] Places = { "kiln", "choir", "tide", "rime" };

        /// <summary>The most surfaces one dressing part may have (one draw call each).</summary>
        public const int MostSurfaces = 6;

        /// <summary>The most triangles one dressing part may have.</summary>
        public const int MostTriangles = 60000;

        /// <summary>True when the place has a dressing part.</summary>
        public static bool Known(string place)
        {
            for (int i = 0; i < Places.Length; i++) if (Places[i] == place) return true;
            return false;
        }

        /// <summary>The kit part of a place ("halls", because the Kiln already owns a part named dress).</summary>
        public static string PartName(string place) { return "place_" + place + "_halls"; }

        /// <summary>The crystal family of a place: ember, glass, void or glass.</summary>
        public static string Family(string place)
        {
            switch (place)
            {
                case "kiln": return "ember";
                case "tide": case "well": return "void";
                default: return "glass";
            }
        }

        /// <summary>How bright the painted light of a place is drawn (1 = as painted). Tide and Rime stay low so nothing burns white.</summary>
        public static float LightGain(string place)
        {
            switch (place)
            {
                case "kiln": return 1.3f;
                case "choir": return 1.1f;
                case "tide": return 0.95f;
                case "rime": return 0.95f;
                default: return 1f;
            }
        }

        /// <summary>The power on the painted colours. They were painted as one sees them; in the light of a dark hall they burned pale.</summary>
        public const float Deepen = 2f;

        /// <summary>What the lit panes are made of (LookLight.shader _Pane): 1 glass in lead, 2 ice with cracks, 3 a slow haze.</summary>
        public static float Pane(string place)
        {
            return place == "choir" ? 1f : place == "rime" ? 2f : 3f;
        }

        /// <summary>How much the painted light follows the eye at night (0.7 to 0.85 by the night rules).</summary>
        public static float EyeShare(string place)
        {
            switch (place)
            {
                case "kiln": return 0.75f;
                case "choir": return 0.8f;
                default: return 0.7f;
            }
        }

        /// <summary>The colour of a solid surface (stone, dark or pale) of a place.</summary>
        public static float[] Tint(string place, string slot)
        {
            if (slot == "dark") return place == "rime" ? new float[] { 0.05f, 0.06f, 0.08f } : new float[] { 0.05f, 0.045f, 0.04f };
            bool pale = slot == "pale";
            switch (place)
            {
                case "kiln": return pale ? new float[] { 0.30f, 0.22f, 0.15f } : new float[] { 0.34f, 0.13f, 0.07f };
                case "choir": return pale ? new float[] { 0.62f, 0.46f, 0.18f } : new float[] { 0.50f, 0.52f, 0.57f };
                case "tide": return pale ? new float[] { 0.60f, 0.56f, 0.52f } : new float[] { 0.20f, 0.19f, 0.22f };
                case "rime": return pale ? new float[] { 0.60f, 0.66f, 0.74f } : new float[] { 0.34f, 0.38f, 0.45f };
                case "well": return new float[] { 0.47f, 0.44f, 0.39f };
                default: return new float[] { 0.4f, 0.4f, 0.4f };
            }
        }

        /// <summary>How metal like a solid surface is: the bronze pipes of the Choir and all iron.</summary>
        public static float Metal(string place, string slot)
        {
            if (slot == "dark") return 0.7f;
            return place == "choir" && slot == "pale" ? 0.8f : 0f;
        }
    }
}
