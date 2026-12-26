using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plate of an enemy that learned a hand move, as plain points, free of the engine: a dark crystal shield, its bevelled
    /// rim, and the picture of the move cut out of light. The viewer looks along +z, so every front looks towards -z, x is his
    /// right and y is up. The plate is 1 high.
    /// </summary>
    public static class ReadSignShapes
    {
        /// <summary>The outline of the shield, clockwise from its top point.</summary>
        private static readonly Vector2[] Outline =
        {
            new Vector2(0.03f, 0.56f), new Vector2(0.37f, 0.37f), new Vector2(0.43f, -0.06f), new Vector2(0.25f, -0.38f), new Vector2(-0.02f, -0.58f),
            new Vector2(-0.27f, -0.36f), new Vector2(-0.43f, -0.02f), new Vector2(-0.36f, 0.36f)
        };

        /// <summary>How far the front stands out, the share of the dark field inside the rim, and how big the picture is on it.</summary>
        public const float Front = 0.07f, Field = 0.80f, Picture = 0.62f;

        /// <summary>One list of faces: points, normals and triangles.</summary>
        public sealed class Faces
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<int> Tris = new List<int>();

            /// <summary>One triangle that looks the way of want, whatever the order of its corners.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 want)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, want) < 0f)
                {
                    Vector3 k = b;
                    b = c;
                    c = k;
                    n = -n;
                }
                n = n.normalized;
                int i = Points.Count;
                Points.Add(a); Points.Add(b); Points.Add(c);
                Normals.Add(n); Normals.Add(n); Normals.Add(n);
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want)
            {
                Tri(a, b, c, want);
                Tri(a, c, d, want);
            }
        }

        /// <summary>The dark body: the field in the middle, the sides and the back.</summary>
        public static Faces Slab()
        {
            Faces f = new Faces();
            int n = Outline.Length;
            Vector3 mid = new Vector3(0f, 0f, -Front), back = new Vector3(0f, 0f, 0.05f);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Outline[i], b = Outline[(i + 1) % n];
                f.Tri(mid, At(a * Field, -Front), At(b * Field, -Front), Vector3.back);
                Vector3 outward = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
                f.Quad(At(a, -0.015f), At(b, -0.015f), At(b * 0.8f, 0.05f), At(a * 0.8f, 0.05f), outward);
                f.Tri(back, At(a * 0.8f, 0.05f), At(b * 0.8f, 0.05f), Vector3.forward);
            }
            return f;
        }

        /// <summary>The bevelled rim between the dark field and the edge, with a gap at every corner so that it looks cut, not drawn.</summary>
        public static Faces Rim()
        {
            Faces f = new Faces();
            int n = Outline.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Vector2.Lerp(Outline[i], Outline[(i + 1) % n], 0.03f), b = Vector2.Lerp(Outline[i], Outline[(i + 1) % n], 0.97f);
                Vector3 want = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, -1.2f);
                f.Quad(At(a, -0.015f), At(b, -0.015f), At(b * (Field + 0.03f), -Front - 0.004f), At(a * (Field + 0.03f), -Front - 0.004f), want);
            }
            return f;
        }

        /// <summary>The picture of a move, flat on the dark field.</summary>
        public static Faces Sign(ReadShape shape)
        {
            Faces f = new Faces();
            switch (shape)
            {
                case ReadShape.Fist: Fist(f, Vector2.zero, 1f); break;
                case ReadShape.FistRush:
                    Fist(f, new Vector2(0.17f, 0f), 0.72f);
                    for (int i = 0; i < 3; i++) Bar(f, new Vector2(-0.50f + 0.05f * Mathf.Abs(i - 1), 0.22f - 0.22f * i), new Vector2(-0.24f, 0.22f - 0.22f * i), 0.085f, 0f);
                    break;
                case ReadShape.Palm: Palm(f, new Vector2(0f, -0.02f), 1f, 1f); break;
                case ReadShape.PalmRays:
                    Palm(f, new Vector2(0f, -0.19f), 0.66f, 1f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i - 2) * 24f * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                        Bar(f, new Vector2(0f, -0.22f) + d * 0.45f, new Vector2(0f, -0.22f) + d * 0.74f, 0.085f, 0f);
                    }
                    break;
                case ReadShape.TwoHands:
                    Palm(f, new Vector2(-0.24f, -0.06f), 0.70f, -1f);
                    Palm(f, new Vector2(0.24f, -0.06f), 0.70f, 1f);
                    Bar(f, new Vector2(0f, 0.34f), new Vector2(0f, 0.55f), 0.07f, 0.03f);
                    Bar(f, new Vector2(-0.14f, 0.36f), new Vector2(-0.23f, 0.52f), 0.06f, 0.03f);
                    Bar(f, new Vector2(0.14f, 0.36f), new Vector2(0.23f, 0.52f), 0.06f, 0.03f);
                    break;
                case ReadShape.TwoHandsBeam:
                    Palm(f, new Vector2(-0.29f, -0.14f), 0.60f, -1f);
                    Palm(f, new Vector2(0.29f, -0.14f), 0.60f, 1f);
                    Bar(f, new Vector2(0f, -0.50f), new Vector2(0f, 0.56f), 0.10f, 0.22f);
                    break;
                case ReadShape.ArrowUp:
                    Poly(f, new Vector2(0f, 0.55f), new Vector2(0.42f, 0.08f), new Vector2(-0.42f, 0.08f));
                    Poly(f, new Vector2(-0.16f, 0.04f), new Vector2(0.16f, 0.04f), new Vector2(0.12f, -0.52f), new Vector2(-0.12f, -0.52f));
                    break;
                case ReadShape.FistWave:
                    Fist(f, new Vector2(-0.21f, 0f), 0.62f);
                    Arc(f, new Vector2(-0.22f, 0f), 0.42f, 0.085f, -42f, 42f);
                    Arc(f, new Vector2(-0.22f, 0f), 0.62f, 0.095f, -40f, 40f);
                    break;
                default:
                    Bar(f, new Vector2(0f, 0.56f), new Vector2(0f, 0.12f), 0.05f, 0.24f);
                    Arc(f, new Vector2(0f, -0.40f), 0.22f, 0.09f, 12f, 168f);
                    Arc(f, new Vector2(0f, -0.40f), 0.42f, 0.09f, 12f, 168f);
                    Poly(f, new Vector2(-0.52f, -0.42f), new Vector2(0.52f, -0.42f), new Vector2(0.46f, -0.52f), new Vector2(-0.46f, -0.52f));
                    break;
            }
            for (int i = 0; i < f.Points.Count; i++)
            {
                Vector3 p = f.Points[i];
                f.Points[i] = new Vector3(p.x * Picture, p.y * Picture, -Front - 0.012f);
            }
            return f;
        }

        // ------------------------------------------------------------------ the parts of the pictures

        private static Vector3 At(Vector2 p, float z) { return new Vector3(p.x, p.y, z); }

        /// <summary>A flat shape with corners in a row round it. It must not have a dent.</summary>
        private static void Poly(Faces f, params Vector2[] c)
        {
            for (int i = 1; i + 1 < c.Length; i++) f.Tri(At(c[0], 0f), At(c[i], 0f), At(c[i + 1], 0f), Vector3.back);
        }

        private static void Moved(Faces f, Vector2 at, float size, float mirror, params Vector2[] c)
        {
            Vector2[] m = new Vector2[c.Length];
            for (int i = 0; i < c.Length; i++) m[i] = at + new Vector2(c[i].x * mirror, c[i].y) * size;
            Poly(f, m);
        }

        /// <summary>A bar from one point to another, so wide at its start and (more) wider at its end.</summary>
        private static void Bar(Faces f, Vector2 a, Vector2 b, float wide, float more)
        {
            Vector2 d = (b - a).normalized, s = new Vector2(-d.y, d.x);
            float w = wide * 0.5f, e = (wide + more) * 0.5f;
            Poly(f, a + s * w, b + s * e, b - s * e, a - s * w);
        }

        private static void Arc(Faces f, Vector2 mid, float radius, float thick, float from, float to)
        {
            const int steps = 9;
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1f) / steps) * Mathf.Deg2Rad;
                // Thick in the middle, thin at its ends, like a wave.
                float ta = thick * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * i / steps)), tb = thick * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * (i + 1f) / steps));
                Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Poly(f, mid + da * (radius + ta), mid + db * (radius + tb), mid + db * (radius - tb * 0.5f), mid + da * (radius - ta * 0.5f));
            }
        }

        /// <summary>A closed fist from the front: four fingers with dark gaps, the thumb across them, the heel of the hand.</summary>
        private static void Fist(Faces f, Vector2 at, float size)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -0.46f + i * 0.235f, top = i == 0 ? 0.36f : i == 3 ? 0.34f : 0.43f;
                Moved(f, at, size, 1f, new Vector2(x, 0.00f), new Vector2(x, top - 0.06f), new Vector2(x + 0.05f, top), new Vector2(x + 0.15f, top), new Vector2(x + 0.20f, top - 0.06f), new Vector2(x + 0.20f, 0.00f));
            }
            Moved(f, at, size, 1f, new Vector2(-0.46f, -0.05f), new Vector2(0.17f, -0.05f), new Vector2(0.24f, -0.14f), new Vector2(0.17f, -0.23f), new Vector2(-0.40f, -0.23f), new Vector2(-0.46f, -0.16f));
            Moved(f, at, size, 1f, new Vector2(0.29f, -0.05f), new Vector2(0.445f, -0.05f), new Vector2(0.42f, -0.28f), new Vector2(0.29f, -0.28f));
            Moved(f, at, size, 1f, new Vector2(-0.36f, -0.28f), new Vector2(0.42f, -0.28f), new Vector2(0.34f, -0.47f), new Vector2(-0.26f, -0.47f));
        }

        /// <summary>An open hand from the front: the palm, four fingers and the thumb on one side (mirror -1 turns it over).</summary>
        private static void Palm(Faces f, Vector2 at, float size, float mirror)
        {
            Moved(f, at, size, mirror, new Vector2(-0.25f, 0.03f), new Vector2(0.27f, 0.03f), new Vector2(0.24f, -0.34f), new Vector2(0.13f, -0.50f), new Vector2(-0.13f, -0.50f), new Vector2(-0.25f, -0.30f));
            for (int i = 0; i < 4; i++)
            {
                float x = -0.195f + i * 0.138f, lean = (i - 1.5f) * 0.045f, top = i == 0 ? 0.42f : i == 1 ? 0.52f : i == 2 ? 0.50f : 0.38f;
                Moved(f, at, size, mirror, new Vector2(x - 0.052f, 0.075f), new Vector2(x - 0.052f + lean, top - 0.05f), new Vector2(x + lean, top), new Vector2(x + 0.052f + lean, top - 0.05f), new Vector2(x + 0.052f, 0.075f));
            }
            Moved(f, at, size, mirror, new Vector2(-0.30f, -0.30f), new Vector2(-0.30f, -0.13f), new Vector2(-0.46f, 0.09f), new Vector2(-0.53f, 0.05f), new Vector2(-0.49f, -0.12f));
        }
    }
}
