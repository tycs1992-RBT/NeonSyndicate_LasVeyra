using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How the coloured quads of the hand moves get a body. Every corner tells the light shader (LookLight, _Flame) where it lies
    /// in its quad: a strip is soft across, a blade runs out into two points, a hard face stays as it was painted. The shader
    /// makes the rim deep and torn and the heart hot, so fire is fire and a bolt glows. Glass alone keeps hard edges.
    /// </summary>
    public static partial class HandFx
    {
        /// <summary>What a quad is: added to the place of its corners, read back by LookLight.shader.</summary>
        private const float Strip = 0f, Blade = 2f, Face = 4f;

        /// <summary>A soft edge eats into a strip, so it is cut this much wider than it shall look.</summary>
        private const float Softer = 1.45f;

        /// <summary>True while something of glass is drawn: its strips and blades stay hard and thin.</summary>
        private static bool _hard;

        private static void Corners(Vector2[] at, int n, float kind)
        {
            at[n] = new Vector2(kind, kind);
            at[n + 1] = new Vector2(kind + 1f, kind);
            at[n + 2] = new Vector2(kind + 1f, kind + 1f);
            at[n + 3] = new Vector2(kind, kind + 1f);
        }

        /// <summary>
        /// The material of one table of quads. It is laid over the picture, not added: an added orange turns cream before a bright
        /// sky. Without the light shader (the old renderer) light and dark keep the plain materials.
        /// </summary>
        private static Material TableMat(string name, float gain, bool dark)
        {
            Material m = BattleFx.LightMat(name, Color.white, null);
            if (dark && (m == null || !m.HasProperty("_Flame"))) m = Mats.SpriteMat(name + " plain", Color.white, null);
            if (m == null) return null;
            if (m.HasProperty("_Flame")) m.SetFloat("_Flame", 1f);
            if (m.HasProperty("_DstBlend") && (!dark || m.HasProperty("_Flame")))
            {
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.color = new Color(gain, gain, gain, 1f);
            }
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            return m;
        }
    }
}
