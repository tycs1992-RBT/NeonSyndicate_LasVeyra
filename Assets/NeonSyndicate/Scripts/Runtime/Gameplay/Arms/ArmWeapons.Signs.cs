using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The small signs of the eight newer forms, drawn from diamonds in the light of their family so that each is told apart
    /// at the size of a button: three claws, a curling whip, a scythe, a bow with its arrow, a maul, a spear, a hook on its
    /// chain and an open fan.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>Draws the sign of a newer form around a middle; s is about half its height. False for a form without one.</summary>
        private static bool FormSign(int kind, Vector2 c, float s, Color light)
        {
            Color white = new Color(1f, 1f, 1f, light.a);
            switch ((ArmKind)kind)
            {
                case ArmKind.EmberClaws:
                    for (int i = -1; i <= 1; i++) Gem(c + new Vector2(i * s * 0.52f, Mathf.Abs(i) * s * 0.14f), s * 0.30f, s * 1.75f, 20f, i == 0 ? Color.Lerp(light, white, 0.3f) : light);
                    return true;
                case ArmKind.StormWhip:
                    for (int i = 0; i < 7; i++)
                    {
                        float u = i / 6f;
                        Gem(c + new Vector2(Mathf.Sin(u * 5.6f) * s * 0.55f, Mathf.Lerp(-0.85f, 0.85f, u) * s), s * Mathf.Lerp(0.46f, 0.20f, u), s * Mathf.Lerp(0.46f, 0.20f, u), 0f, light);
                    }
                    Dot(c + new Vector2(0f, -s * 0.85f), s * 0.2f, white);
                    return true;
                case ArmKind.VoidScythe:
                    Gem(c + new Vector2(s * 0.28f, s * 0.12f), s * 0.20f, s * 2.0f, 18f, light);
                    Gem(c + new Vector2(-s * 0.02f, -s * 0.78f), s * 1.25f, s * 0.40f, -10f, light);
                    Gem(c + new Vector2(-s * 0.66f, -s * 0.44f), s * 0.80f, s * 0.30f, -52f, light);
                    return true;
                case ArmKind.GlassBow:
                    for (int i = -2; i <= 2; i++)
                    {
                        float a = i * 32f * Mathf.Deg2Rad;
                        Gem(c + new Vector2(s * 0.45f - Mathf.Cos(a) * s * 0.95f, Mathf.Sin(a) * s * 0.95f), s * 0.24f, s * 0.70f, -i * 32f, light);
                    }
                    Gem(c + new Vector2(s * 0.05f, 0f), s * 1.8f, s * 0.20f, 0f, white);
                    return true;
                case ArmKind.EmberMaul:
                    Gem(c + new Vector2(0f, s * 0.38f), s * 0.24f, s * 1.5f, 0f, light);
                    Gem(c + new Vector2(-s * 0.36f, -s * 0.48f), s * 1.0f, s * 1.0f, 45f, light);
                    Gem(c + new Vector2(s * 0.36f, -s * 0.48f), s * 1.0f, s * 1.0f, 45f, light);
                    return true;
                case ArmKind.StormSpear:
                    Gem(c, s * 0.20f, s * 2.3f, 35f, light);
                    Gem(c + new Vector2(s * 0.49f, -s * 0.70f), s * 0.50f, s * 0.90f, 35f, Color.Lerp(light, white, 0.3f));
                    Dot(c + new Vector2(-s * 0.20f, s * 0.29f), s * 0.16f, white);
                    return true;
                case ArmKind.VoidHook:
                    for (int i = 0; i < 3; i++) Gem(c + new Vector2(s * 0.28f, (-0.85f + i * 0.42f) * s), s * 0.34f, s * 0.34f, 0f, light);
                    Gem(c + new Vector2(s * 0.28f, s * 0.45f), s * 0.30f, s * 0.75f, 0f, light);
                    Gem(c + new Vector2(-s * 0.05f, s * 0.82f), s * 0.80f, s * 0.30f, 0f, light);
                    Gem(c + new Vector2(-s * 0.44f, s * 0.50f), s * 0.30f, s * 0.85f, -14f, light);
                    return true;
                case ArmKind.GlassFans:
                    Vector2 pivot = c + new Vector2(0f, s * 0.75f);
                    for (int i = -2; i <= 2; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        Gem(pivot + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (s * 0.80f), s * 0.34f, s * 1.45f, i * 30f, i % 2 == 0 ? light : new Color(light.r, light.g, light.b, light.a * 0.7f));
                    }
                    Dot(pivot, s * 0.18f, white);
                    return true;
                default:
                    return false;
            }
        }

        private static void Dot(Vector2 c, float half, Color k) { UIKit.Tex(new Rect(c.x - half, c.y - half, half * 2f, half * 2f), UIKit.Circle, k); }
    }
}
