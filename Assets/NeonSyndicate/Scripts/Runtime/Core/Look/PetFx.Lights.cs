using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The painted shapes of light of the pet effects: streak, pillar, floor cracks, the toothed floor flash, crescent,
    /// claw bands, the master's ring and the four signs. White with the brightness in every corner; the piece gives the colour.
    /// </summary>
    public static partial class PetFx
    {
        private const int MStreak = 0, MPillar = 1, MCracks = 2, MStar = 3, MCrescent = 4, MClaw3 = 5, MClaw2 = 6, MAura = 7, MSign = 8, MBack = 12, MDomeRim = 13, MDomeGlass = 17, MBeast = 21, MBeastB = 22, MPack = 23, MGreatClaw = 24, MLandRing = 25, MFoot = 26, LightMeshes = 27;
        private static readonly Mesh[] _lightMeshes = new Mesh[LightMeshes];
        private static List<Vector3> _lp;
        private static List<Color> _lc;
        private static List<int> _lx;

        private static Mesh StreakMesh() { return LightMesh(MStreak); }
        private static Mesh Pillar() { return LightMesh(MPillar); }
        private static Mesh Cracks() { return LightMesh(MCracks); }
        private static Mesh FloorStar() { return LightMesh(MStar); }
        private static Mesh CrescentLight() { return LightMesh(MCrescent); }
        private static Mesh ClawLight(int n) { return LightMesh(n == 3 ? MClaw3 : MClaw2); }
        private static Mesh AuraRing() { return LightMesh(MAura); }
        private static Mesh SignMesh(int sign) { return LightMesh(MSign + (sign & 3)); }
        private static Mesh SignBack() { return LightMesh(MBack); }
        private static Mesh DomeRim(WarFamily f) { return LightMesh(MDomeRim + ((int)f & 3)); }
        private static Mesh DomeGlass(WarFamily f) { return LightMesh(MDomeGlass + ((int)f & 3)); }
        private static Mesh Beast(bool gathered) { return LightMesh(gathered ? MBeastB : MBeast); }
        private static Mesh PackMarks() { return LightMesh(MPack); }
        private static Mesh GreatClaw() { return LightMesh(MGreatClaw); }
        private static Mesh LandRing() { return LightMesh(MLandRing); }
        private static Mesh FootRing() { return LightMesh(MFoot); }

        private static Mesh LightMesh(int which)
        {
            if (_lightMeshes[which] != null) return _lightMeshes[which];
            if (_lp == null) { _lp = new List<Vector3>(512); _lc = new List<Color>(512); _lx = new List<int>(1024); }
            _lp.Clear();
            _lc.Clear();
            _lx.Clear();
            switch (which)
            {
                case MStreak: DrawStreak(); break;
                case MPillar: DrawPillar(); break;
                case MCracks: DrawCracks(); break;
                case MStar: DrawStar(); break;
                case MCrescent: DrawCrescent(); break;
                case MClaw3: DrawClaws(3); break;
                case MClaw2: DrawClaws(2); break;
                case MAura: DrawAura(); break;
                case MBack: DrawBack(); break;
                case MBeast: DrawBeast(false); break;
                case MBeastB: DrawBeast(true); break;
                case MPack: DrawPack(); break;
                case MGreatClaw: DrawGreatClaw(); break;
                case MLandRing: DrawLandRing(); break;
                case MFoot: DrawFoot(); break;
                default:
                    if (which >= MDomeGlass) DrawDome((WarFamily)(which - MDomeGlass), true);
                    else if (which >= MDomeRim) DrawDome((WarFamily)(which - MDomeRim), false);
                    else DrawSign(which - MSign);
                    break;
            }
            _lightMeshes[which] = BattleFx.Kept("pet light " + which, () =>
            {
                Mesh m = new Mesh();
                m.SetVertices(_lp);
                m.SetColors(_lc);
                m.SetTriangles(_lx, 0);
                m.RecalculateBounds();
                return m;
            });
            return _lightMeshes[which];
        }

        private static Color K(float k) { return new Color(k, k, k, k); }

        private static void LTri(Vector3 a, Vector3 b, Vector3 c, float ka, float kb, float kc)
        {
            int i = _lp.Count;
            _lp.Add(a); _lp.Add(b); _lp.Add(c);
            _lc.Add(K(ka)); _lc.Add(K(kb)); _lc.Add(K(kc));
            _lx.Add(i); _lx.Add(i + 1); _lx.Add(i + 2);
        }

        /// <summary>A flat triangle on the floor that looks up.</summary>
        private static void FTri(Vector3 a, Vector3 b, Vector3 c, float ka, float kb, float kc)
        {
            if (Vector3.Cross(b - a, c - a).y < 0f) LTri(a, c, b, ka, kc, kb);
            else LTri(a, b, c, ka, kb, kc);
        }

        private static void LQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ka, float kb, float kc, float kd)
        {
            LTri(a, b, c, ka, kb, kc);
            LTri(a, c, d, ka, kc, kd);
        }

        private static void FQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ka, float kb, float kc, float kd)
        {
            FTri(a, b, c, ka, kb, kc);
            FTri(a, c, d, ka, kc, kd);
        }

        /// <summary>Two crossed sheets from the tail (z -1, thin, dark) to the head (z 0, one wide, bright), with a hot middle.</summary>
        private static void DrawStreak()
        {
            for (int k = 0; k < 2; k++)
            {
                Vector3 side = k == 0 ? Vector3.right : Vector3.up;
                LQuad(-side * 0.5f, side * 0.5f, side * 0.08f - Vector3.forward, -side * 0.08f - Vector3.forward, 0.7f, 0.7f, 0f, 0f);
                LQuad(-side * 0.16f, side * 0.16f, side * 0.03f - Vector3.forward * 0.7f, -side * 0.03f - Vector3.forward * 0.7f, 1f, 1f, 0f, 0f);
                // A pointed head so the line does not end in a flat cut.
                LTri(-side * 0.5f, side * 0.5f, Vector3.forward * 0.06f, 0.7f, 0.7f, 1f);
            }
        }

        /// <summary>A shaft one high and one in radius: five crossed sheets, soft at the edge and hot in the middle, thinning to the top.</summary>
        private static void DrawPillar()
        {
            float[] x = { -1f, -0.55f, -0.18f, 0f, 0.18f, 0.55f, 1f }, soft = { 0f, 0.16f, 0.62f, 0.95f, 0.62f, 0.16f, 0f }, y = { 0f, 0.12f, 0.45f, 1f }, wide = { 1.5f, 1.05f, 0.85f, 0.65f }, strong = { 0.95f, 0.8f, 0.45f, 0f };
            for (int s = 0; s < 5; s++)
            {
                Vector3 side = Polar(s * 36f + 8f, 1f, 0f);
                for (int b = 0; b < 3; b++)
                    for (int k = 0; k < 6; k++)
                        LQuad(side * (x[k] * wide[b]) + Vector3.up * y[b], side * (x[k + 1] * wide[b]) + Vector3.up * y[b], side * (x[k + 1] * wide[b + 1]) + Vector3.up * y[b + 1], side * (x[k] * wide[b + 1]) + Vector3.up * y[b + 1],
                            soft[k] * strong[b], soft[k + 1] * strong[b], soft[k + 1] * strong[b + 1], soft[k] * strong[b + 1]);
            }
        }

        /// <summary>Nine jagged cracks with side branches, one in radius, flat on the floor.</summary>
        private static void DrawCracks()
        {
            for (int k = 0; k < 9; k++)
            {
                float angle = k * 40f + Sg(k, 21) * 12f, r = 0.10f;
                Vector3 at = Polar(angle, r, 0f);
                float reach = 0.16f + 0.08f * H(k, 22);
                for (int s = 0; s < 4; s++)
                {
                    float next = angle + Sg(k * 4 + s, 23) * 20f;
                    Vector3 to = at + Polar(next, reach, 0f), side = Vector3.Cross(Vector3.up, (to - at).normalized);
                    float w0 = 0.034f * (1f - s * 0.25f), w1 = 0.034f * (1f - (s + 1) * 0.25f), k0 = 1f - s * 0.2f, k1 = 1f - (s + 1) * 0.2f;
                    FQuad(at - side * w0, at + side * w0, to + side * w1, to - side * w1, k0, k0, k1, k1);
                    if (s == 1 || (s == 2 && (k & 1) == 0))
                    {
                        Vector3 twig = at + Polar(next + (H(k, 24 + s) > 0.5f ? 55f : -55f), reach * 0.9f, 0f);
                        FTri(at - side * w0, at + side * w0, twig, k0, k0, 0.2f);
                    }
                    at = to;
                    angle = next;
                }
            }
        }

        /// <summary>Ten teeth of light pointing outward on the floor, long and short in turn, hollow in the middle.</summary>
        private static void DrawStar()
        {
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f + Sg(k, 31) * 6f;
                FTri(Polar(a - 10f, 0.2f, 0f), Polar(a + 10f, 0.2f, 0f), Polar(a, (k & 1) == 0 ? 1f : 0.62f, 0f), 1f, 1f, 0f);
            }
        }

        /// <summary>A flying crescent one wide: a level arc and an upright arc, bright at the front edge.</summary>
        private static void DrawCrescent()
        {
            for (int plane = 0; plane < 2; plane++)
                for (int k = 0; k < 10; k++)
                {
                    float t0 = k / 10f, t1 = (k + 1) / 10f;
                    float a0 = Mathf.Lerp(-58f, 58f, t0) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-58f, 58f, t1) * Mathf.Deg2Rad;
                    float w0 = Mathf.Sin(t0 * Mathf.PI), w1 = Mathf.Sin(t1 * Mathf.PI), size = plane == 0 ? 1f : 0.6f;
                    Vector3 o0 = Arc(a0, 0.62f, plane) * size, o1 = Arc(a1, 0.62f, plane) * size, i0 = Arc(a0, 0.62f - 0.24f * w0, plane) * size, i1 = Arc(a1, 0.62f - 0.24f * w1, plane) * size;
                    LQuad(o0, o1, i1, i0, w0, w1, 0f, 0f);
                }
        }

        private static Vector3 Arc(float a, float r, int plane)
        {
            float side = Mathf.Sin(a) * r, ahead = Mathf.Cos(a) * r - 0.45f;
            return plane == 0 ? new Vector3(side, 0f, ahead) : new Vector3(0f, side, ahead);
        }

        /// <summary>The bands of light behind two or three claw scratches.</summary>
        private static void DrawClaws(int n)
        {
            for (int j = 0; j < n; j++)
            {
                float side = (j - (n - 1) * 0.5f) * 0.24f;
                for (int k = 0; k < 8; k++)
                {
                    float t0 = k / 8f, t1 = (k + 1) / 8f, w0 = Mathf.Sin(t0 * Mathf.PI), w1 = Mathf.Sin(t1 * Mathf.PI);
                    Vector3 a = ClawPoint(t0, side), b = ClawPoint(t1, side), across = new Vector3(0.72f, 0.69f, 0f) * 0.085f;
                    LQuad(a - across * w0, a + across * w0, b + across * w1, b - across * w1, 0f, w0, w1, 0f);
                }
            }
        }

        /// <summary>The master's ring, one in radius: a thin line with a soft inner side and 32 small blades pointing outward.</summary>
        private static void DrawAura()
        {
            for (int k = 0; k < 96; k++)
            {
                float a = k * 3.75f, b = a + 3.75f;
                FQuad(Polar(a, 0.975f, 0f), Polar(b, 0.975f, 0f), Polar(b, 0.994f, 0f), Polar(a, 0.994f, 0f), 0f, 0f, 0.8f, 0.8f);
                FQuad(Polar(a, 0.994f, 0f), Polar(b, 0.994f, 0f), Polar(b, 1f, 0f), Polar(a, 1f, 0f), 0.8f, 0.8f, 1f, 1f);
                if (k % 3 == 0) FTri(Polar(a - 0.5f, 1f, 0f), Polar(a + 0.9f, 1f, 0f), Polar(a + 1.6f, (k % 12 == 0) ? 1.06f : 1.03f, 0f), 1f, 1f, 0.2f);
            }
        }

        /// <summary>The ring under a pet that fights, one in radius: a clear line with a soft inner side and four points.</summary>
        private static void DrawFoot()
        {
            for (int k = 0; k < 64; k++)
            {
                float a = k * 5.625f, b = a + 5.625f;
                FQuad(Polar(a, 0.66f, 0f), Polar(b, 0.66f, 0f), Polar(b, 0.93f, 0f), Polar(a, 0.93f, 0f), 0f, 0f, 0.32f, 0.32f);
                FQuad(Polar(a, 0.93f, 0f), Polar(b, 0.93f, 0f), Polar(b, 1f, 0f), Polar(a, 1f, 0f), 1f, 1f, 0.7f, 0.7f);
            }
            for (int k = 0; k < 4; k++) FTri(Polar(k * 90f - 8f, 1f, 0f), Polar(k * 90f + 8f, 1f, 0f), Polar(k * 90f, 1.26f, 0f), 0.9f, 0.9f, 0.3f);
        }

        /// <summary>A soft dark plate behind a sign.</summary>
        private static void DrawBack()
        {
            for (int k = 0; k < 10; k++)
            {
                Vector3 a = new Vector3(Mathf.Cos(k * 0.628f), Mathf.Sin(k * 0.628f), 0f) * 0.72f, b = new Vector3(Mathf.Cos((k + 1) * 0.628f), Mathf.Sin((k + 1) * 0.628f), 0f) * 0.72f;
                int i = _lp.Count;
                _lp.Add(new Vector3(0f, 0f, 0.01f)); _lp.Add(a); _lp.Add(b);
                _lc.Add(new Color(0f, 0f, 0f, 0.62f)); _lc.Add(new Color(0f, 0f, 0f, 0f)); _lc.Add(new Color(0f, 0f, 0f, 0f));
                _lx.Add(i); _lx.Add(i + 1); _lx.Add(i + 2);
            }
        }

        private static Vector3 V(float x, float y) { return new Vector3(x, y, 0f); }

        /// <summary>A closed outline as a fan round a middle point with its own brightness.</summary>
        private static void Fan(Vector3[] rim, Vector3 mid, float middle, float edge)
        {
            for (int k = 0; k < rim.Length; k++) LTri(mid, rim[k], rim[(k + 1) % rim.Length], middle, edge, edge);
        }

        /// <summary>The four signs, one across: 0 guard plate, 1 star burst, 2 split shard, 3 rising arrow.</summary>
        private static void DrawSign(int sign)
        {
            switch (sign)
            {
                case 0:
                    {
                        Vector3[] rim = { V(-0.38f, 0.42f), V(0f, 0.48f), V(0.38f, 0.42f), V(0.42f, 0.05f), V(0f, -0.5f), V(-0.42f, 0.05f) };
                        for (int k = 0; k < rim.Length; k++)
                        {
                            Vector3 a = rim[k], b = rim[(k + 1) % rim.Length];
                            LQuad(a, b, b * 0.72f, a * 0.72f, 1f, 1f, 0.75f, 0.75f);
                            LTri(V(0f, 0f), a * 0.72f, b * 0.72f, 0.3f, 0.18f, 0.18f);
                        }
                        Fan(new[] { V(0f, 0.24f), V(0.1f, 0f), V(0f, -0.26f), V(-0.1f, 0f) }, V(0f, 0f), 1f, 0.9f);
                    }
                    break;
                case 1:
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f, h = Mathf.PI / 8f, far = (k & 1) == 0 ? 0.5f : 0.3f;
                        LTri(V(Mathf.Cos(a - h), Mathf.Sin(a - h)) * 0.13f, V(Mathf.Cos(a + h), Mathf.Sin(a + h)) * 0.13f, V(Mathf.Cos(a), Mathf.Sin(a)) * far, 1f, 1f, 0.55f);
                        LTri(V(0f, 0f), V(Mathf.Cos(a - h), Mathf.Sin(a - h)) * 0.13f, V(Mathf.Cos(a + h), Mathf.Sin(a + h)) * 0.13f, 1f, 1f, 1f);
                        // Loose splinters between the rays: it bursts.
                        float s = a + h;
                        LTri(V(Mathf.Cos(s), Mathf.Sin(s)) * 0.36f, V(Mathf.Cos(s + 0.12f), Mathf.Sin(s + 0.12f)) * 0.40f, V(Mathf.Cos(s + 0.03f), Mathf.Sin(s + 0.03f)) * 0.5f, 0.8f, 0.8f, 0.4f);
                    }
                    break;
                case 2:
                    {
                        Vector3 up = V(-0.05f, 0.05f), down = V(0.05f, -0.05f);
                        Fan(new[] { V(0f, 0.5f) + up, V(0.26f, 0.08f) + up, V(0.08f, 0f) + up, V(-0.06f, 0.1f) + up, V(-0.26f, 0.02f) + up }, V(0f, 0.2f) + up, 0.4f, 1f);
                        Fan(new[] { V(-0.26f, -0.06f) + down, V(-0.06f, 0.02f) + down, V(0.08f, -0.08f) + down, V(0.26f, 0f) + down, V(0f, -0.5f) + down }, V(0f, -0.2f) + down, 0.4f, 1f);
                    }
                    break;
                default:
                    LTri(V(0f, 0.5f), V(0.32f, 0.12f), V(-0.32f, 0.12f), 1f, 0.85f, 0.85f);
                    LQuad(V(-0.11f, 0.12f), V(0.11f, 0.12f), V(0.11f, -0.2f), V(-0.11f, -0.2f), 0.85f, 0.85f, 0.55f, 0.55f);
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 mid = V(k * 0.2f, -0.38f + (k == 0 ? -0.04f : 0.02f));
                        Fan(new[] { mid + V(0f, 0.08f), mid + V(0.07f, 0f), mid + V(0f, -0.08f), mid + V(-0.07f, 0f) }, mid, 0.9f, 0.7f);
                    }
                    break;
            }
        }
    }
}
