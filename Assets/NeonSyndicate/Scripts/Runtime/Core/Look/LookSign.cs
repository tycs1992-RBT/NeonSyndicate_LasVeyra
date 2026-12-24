using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Name boards: a slab of carved pale stone in a brass frame, with a seam and end crystals of one of the four crystal
    /// families, for shops, services and every building with a name. Fable F4 took the neon out: the letters are inlaid in
    /// the family's colour on a dark bed, and a glyph of the trade stands beside them. The board is stretched to the
    /// length of the name, the ends keep their shape. All boards are drawn together by the shared field of building parts.
    /// </summary>
    public static class LookSign
    {
        /// <summary>How deep a sign is at most: a tall inn sign gets wider and higher, not thicker.</summary>
        private const float Deepest = 1.5f;
        private static readonly Color Lamplight = new Color(1f, 0.76f, 0.36f);
        private static readonly string[] FamilyNames = { "ember", "storm", "void", "glass" };
        // Inlaid letters: about twice as bright as a lit pale wall, and never white (Glass is clear ice blue).
        private static readonly Color[] Inlay = { new Color(1f, 0.38f, 0.08f), new Color(0.22f, 0.92f, 0.84f), new Color(0.70f, 0.42f, 1f), new Color(0.50f, 0.80f, 1f) };

        /// <summary>
        /// Puts up a board with its middle at a point, read from the side it faces, in the family of one of the old neon colours.
        /// False when the look is off or a part is missing: the caller then keeps its plain board.
        /// </summary>
        public static bool Put(Vector3 at, Vector3 facing, float width, float height, int neon)
        {
            if (!LookKit.On || !LookKit.Has("sign_mid") || !LookKit.Has("sign_end")) return false;
            Quaternion turn = Quaternion.LookRotation(facing, Vector3.up);
            Vector3 side = turn * Vector3.right * (width * 0.5f), end = new Vector3(height, height, Mathf.Min(height, Deepest));
            string style = CarveStyle + FamilyNames[(int)Family(neon)];
            bool ok = LookField.Add("sign_mid", style, Matrix4x4.TRS(at, turn, new Vector3(width, end.y, end.z)));
            ok &= LookField.Add("sign_end", style, Matrix4x4.TRS(at + side, turn, end));
            ok &= LookField.Add("sign_end", style, Matrix4x4.TRS(at - side, turn * Quaternion.Euler(0f, 180f, 0f), end));
            return ok;
        }

        /// <summary>The start of the style of a carved board ("carve_ember"); LookKit turns its oak to stone, its iron to brass and its lamps to crystal.</summary>
        public const string CarveStyle = "carve_";

        /// <summary>How far in front of the middle of a sign its letters stand.</summary>
        public static float Face(float height) { return Mathf.Min(height, Deepest) * 0.040f + 0.015f; }

        // The eight old neon colours in turn: pink, cyan, yellow, green, purple, red, orange, blue.
        private static readonly WarFamily[] Families = { WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Ember, WarFamily.Ember, WarFamily.Glass };

        /// <summary>The crystal family a board of one of the old neon colours belongs to.</summary>
        public static WarFamily Family(int neon)
        {
            return Families[Wrap(neon) % Families.Length];
        }

        /// <summary>The colour of the inlaid letters of a board.</summary>
        public static Color Letters(int neon) { return Inlay[(int)Family(neon)]; }

        /// <summary>Grown crystal of the board's family, for seams and glyphs. The old neon material when the look is off.</summary>
        public static Material Crystal(int neon)
        {
            if (!LookKit.On) return Mats.Neon(neon);
            int f = (int)Family(neon);
            if (_crystals[f] == null)
            {
                // One material for each family, so every seam and glyph of a town piece joins into one mesh.
                _crystals[f] = LookMats.FamilyCrystal(FamilyNames[f]);
                if (_crystals[f] == null)
                {
                    if (!_warned) Log.Warn("Look signs: no crystal material, the seams and glyphs keep the old lit colour.");
                    _warned = true;
                    return Mats.Neon(neon);
                }
                _crystals[f].name = "Look sign crystal " + FamilyNames[f];
            }
            return _crystals[f];
        }

        private static readonly Material[] _crystals = new Material[4];
        private static bool _warned;

        /// <summary>Forgets the crystal materials (Enter Play Mode without a domain reload starts clean).</summary>
        public static void ResetStatics()
        {
            for (int i = 0; i < _crystals.Length; i++) _crystals[i] = null;
            _warned = false;
        }

        /// <summary>
        /// Lays the glyph of a trade into a mesh: one thin bar of crystal for each stroke, on a square of the given size
        /// whose middle is at a point. turn looks from the reader to the board. About 12 triangles a stroke.
        /// </summary>
        public static void Glyph(MeshBuilder b, int trade, Vector3 middle, Quaternion turn, float size)
        {
            if (b == null) return;
            byte[] s = SignGlyphs.Strokes(trade);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up, ahead = turn * Vector3.forward;
            float cell = size / 16f, thick = Mathf.Max(0.03f, size * 0.075f);
            for (int i = 0; i + 3 < s.Length; i += 4)
            {
                float x0 = (s[i] - 7.5f) * cell, y0 = (s[i + 1] - 7.5f) * cell, x1 = (s[i + 2] - 7.5f) * cell, y1 = (s[i + 3] - 7.5f) * cell;
                float length = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                if (length < 0.001f) continue;
                Vector3 at = middle + right * ((x0 + x1) * 0.5f) + up * ((y0 + y1) * 0.5f);
                Quaternion lie = Quaternion.AngleAxis(Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg, ahead) * turn;
                b.Box(0, at, new Vector3(length + thick * 0.6f, thick, Mathf.Max(0.02f, thick * 0.5f)), lie, UVMode.Unit);
            }
        }

        /// <summary>The light of the lamps of an old style ("neon3").</summary>
        public static Color Lamp(string style)
        {
            int neon;
            return int.TryParse(style.Replace("neon", ""), out neon) ? Color.Lerp(Mats.NeonColors[Wrap(neon)], Lamplight, 0.35f) : Lamplight;
        }

        /// <summary>The neon colour closest to any colour, so that shop signs share the family of the buildings.</summary>
        public static int Nearest(Color c)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Mats.NeonColors.Length; i++)
            {
                Color n = Mats.NeonColors[i];
                float d = (n.r - c.r) * (n.r - c.r) + (n.g - c.g) * (n.g - c.g) + (n.b - c.b) * (n.b - c.b);
                if (d >= least) continue;
                least = d;
                best = i;
            }
            return best;
        }

        private static int Wrap(int neon) { int n = Mats.NeonColors.Length; return ((neon % n) + n) % n; }
    }
}
