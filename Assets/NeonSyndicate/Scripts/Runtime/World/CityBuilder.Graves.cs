using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The stones of the old burial ground in the new look: pointed slabs, small obelisks and table tombs of pale weathered
    /// stone, each leaning its own way, and a small crystal beside one in seven. Only drawn: the box that stops the player
    /// stays the one the city builder always made.
    /// </summary>
    public sealed partial class CityBuilder
    {
        private static readonly string[] GraveCrystals = { "violet", "teal", "glass", "violet", "ember" };

        /// <summary>Draws one gravestone (false: the look is off, draw the plain box).</summary>
        private bool GraveLook(Vector3 foot, Quaternion rot, int kind)
        {
            Material stone = LookMats.Grave();
            if (stone == null) return false;
            int h = Mathf.Abs(MathUtil.Hash(Mathf.RoundToInt(foot.x * 3f) + 11, Mathf.RoundToInt(foot.z * 3f) - 5));
            MeshBuilder m = Get(foot, stone, 1f);
            // Nobody set them with a ruler: each stands turned a little, one in eight has sunk to one side.
            rot *= Quaternion.Euler(0f, h / 13 % 37 - 18, 0f);
            float sunk = h / 17 % 8 == 0 ? 1.9f : 1f;
            Quaternion lean = rot * Quaternion.Euler((h % 9 - 4) * 1.4f * sunk, (h / 9 % 11 - 5) * 1.6f, (h / 99 % 9 - 4) * 1.2f * sunk);
            float tall = 0.76f + h / 891 % 9 * 0.055f;
            if (kind == 0)
            {
                m.Box(0, foot + Vector3.up * 0.07f, new Vector3(0.84f, 0.18f, 0.36f), rot, UVMode.Unit);
                m.Box(0, foot + lean * new Vector3(0f, 0.42f * tall, 0f), new Vector3(0.62f, 0.66f * tall, 0.15f), lean, UVMode.Unit);
                Gable(m, foot, lean, 0.62f, 0.15f, 0.75f * tall, 1.06f * tall);
            }
            else if (kind == 1)
            {
                m.Box(0, foot + Vector3.up * 0.10f, new Vector3(0.68f, 0.24f, 0.48f), rot, UVMode.Unit);
                Taper(m, foot, lean, 0.20f, 0.13f, 0.20f, 1.22f * tall);
                Taper(m, foot, lean, 0.17f, 0.005f, 1.22f * tall, 1.46f * tall);
            }
            else
            {
                m.Box(0, foot + Vector3.up * 0.05f, new Vector3(1.14f, 0.14f, 0.58f), rot, UVMode.Unit);
                m.Box(0, foot + Vector3.up * 0.30f, new Vector3(0.90f, 0.38f, 0.40f), rot, UVMode.Unit);
                m.Box(0, foot + lean * new Vector3(0f, 0.53f, 0f), new Vector3(1.10f, 0.10f, 0.56f), rot * Quaternion.Euler(0f, 0f, (h / 99 % 5 - 2) * 0.8f), UVMode.Unit);
            }
            if (h % 7 == 0)
                LookBuild.Crystal("solo_" + (1 + h / 7 % 3), GraveCrystals[h / 21 % GraveCrystals.Length], foot + rot * new Vector3((h & 1) == 0 ? 0.55f : -0.55f, 0f, -0.32f), 0.42f + h / 50 % 4 * 0.09f, h % 360);
            return true;
        }

        /// <summary>The pointed top of a slab: two gable faces and two slopes.</summary>
        private static void Gable(MeshBuilder m, Vector3 o, Quaternion q, float w, float d, float y0, float y1)
        {
            float x = w * 0.5f, z = d * 0.5f;
            Vector3 a = o + q * new Vector3(-x, y0, -z), b = o + q * new Vector3(x, y0, -z), p = o + q * new Vector3(0f, y1, -z);
            Vector3 a2 = o + q * new Vector3(-x, y0, z), b2 = o + q * new Vector3(x, y0, z), p2 = o + q * new Vector3(0f, y1, z);
            Vector3 left = new Vector3(-(y1 - y0), x, 0f).normalized;
            Vector2 u0 = Vector2.zero, u1 = Vector2.up, u2 = Vector2.one, u3 = Vector2.right;
            m.Triangle(0, a, p, b, q * Vector3.back, u0, u1, u3);
            m.Triangle(0, b2, p2, a2, q * Vector3.forward, u0, u1, u3);
            m.Quad(0, a2, p2, p, a, q * left, u0, u1, u2, u3);
            m.Quad(0, b, p, p2, b2, q * new Vector3(-left.x, left.y, 0f), u0, u1, u2, u3);
        }

        /// <summary>A square shaft that narrows from half width r0 at y0 to r1 at y1.</summary>
        private static void Taper(MeshBuilder m, Vector3 o, Quaternion q, float r0, float r1, float y0, float y1)
        {
            Vector2 u0 = Vector2.zero, u1 = Vector2.up, u2 = Vector2.one, u3 = Vector2.right;
            for (int i = 0; i < 4; i++)
            {
                Quaternion s = q * Quaternion.Euler(0f, i * 90f, 0f);
                Vector3 n = s * new Vector3(0f, r0 - r1, -(y1 - y0)).normalized;
                m.Quad(0, o + s * new Vector3(-r0, y0, -r0), o + s * new Vector3(-r1, y1, -r1), o + s * new Vector3(r1, y1, -r1), o + s * new Vector3(r0, y0, -r0), n, u0, u1, u2, u3);
            }
        }
    }
}
