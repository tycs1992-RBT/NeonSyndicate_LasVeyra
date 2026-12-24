using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Name signs: an oak board in an iron frame with a crystal lantern at both ends, for shops, services and every
    /// building with a name. The board is stretched to the length of the name, the ends keep their shape. All signs are
    /// drawn together by the shared field of building parts, so a street full of them costs very little.
    /// </summary>
    public static class LookSign
    {
        /// <summary>How deep a sign is at most: a tall hotel sign gets wider and higher, not thicker.</summary>
        private const float Deepest = 1.5f;
        private static readonly Color Lamplight = new Color(1f, 0.76f, 0.36f);

        /// <summary>
        /// Puts up a sign with its middle at a point, read from the side it faces, with lamps in one of the neon colours.
        /// False when the look is off or a part is missing: the caller then keeps its plain board.
        /// </summary>
        public static bool Put(Vector3 at, Vector3 facing, float width, float height, int neon)
        {
            if (!LookKit.On || !LookKit.Has("sign_mid") || !LookKit.Has("sign_end")) return false;
            Quaternion turn = Quaternion.LookRotation(facing, Vector3.up);
            Vector3 side = turn * Vector3.right * (width * 0.5f), end = new Vector3(height, height, Mathf.Min(height, Deepest));
            string style = "neon" + Wrap(neon);
            bool ok = LookField.Add("sign_mid", style, Matrix4x4.TRS(at, turn, new Vector3(width, end.y, end.z)));
            ok &= LookField.Add("sign_end", style, Matrix4x4.TRS(at + side, turn, end));
            ok &= LookField.Add("sign_end", style, Matrix4x4.TRS(at - side, turn * Quaternion.Euler(0f, 180f, 0f), end));
            return ok;
        }

        /// <summary>How far in front of the middle of a sign its letters stand.</summary>
        public static float Face(float height) { return Mathf.Min(height, Deepest) * 0.040f + 0.015f; }

        /// <summary>The colour of painted, lamplit letters for one of the neon colours.</summary>
        public static Color Letters(int neon) { return Color.Lerp(Mats.NeonColors[Wrap(neon)], new Color(1f, 0.92f, 0.76f), 0.55f); }

        /// <summary>The light of the lamps of a style ("neon3").</summary>
        public static Color Lamp(string style)
        {
            int neon;
            return int.TryParse(style.Replace("neon", ""), out neon) ? Color.Lerp(Mats.NeonColors[Wrap(neon)], Lamplight, 0.35f) : Lamplight;
        }

        /// <summary>The neon colour closest to any colour, so that shop signs share the lamps of the buildings.</summary>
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
