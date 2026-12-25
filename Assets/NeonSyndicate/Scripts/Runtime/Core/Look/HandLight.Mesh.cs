using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One shape of crystal light, split into its pieces once: the mesh and what the shader needs to pour and break it.</summary>
    public sealed class HandLightShape
    {
        public Mesh Mesh;
        /// <summary>xyz the axis it is poured along, w where it starts on it.</summary>
        public Vector4 Axis;
        /// <summary>Its length along the axis, its half width, and its longest side.</summary>
        public float Length, Wide, Size;
        /// <summary>The length that counts as its size: 1 for an echo hand (wrist to fingertip), else its whole length.</summary>
        public float Unit = 1f;
        /// <summary>How far beyond the fist the first point of a weapon lies: it is drawn back by this, so that it grows out of the hand.</summary>
        public float Near;
        public int Pieces, Triangles;
    }

    /// <summary>
    /// Builds the broken copies: echo hands from the hand_* parts (the second level of a part for hands under 0.9 m), weapons
    /// of light from the old arm_* parts.
    /// </summary>
    public static partial class HandLight
    {
        private static readonly Dictionary<string, HandLightShape> Made = new Dictionary<string, HandLightShape>(StringComparer.Ordinal);
        private static readonly HashSet<string> Missed = new HashSet<string>(StringComparer.Ordinal);

        private sealed class Soup
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<int> Tris = new List<int>();

            /// <summary>Adds a part, moved and turned. False when its file is missing.</summary>
            public bool Add(string part, Matrix4x4 at, int level = 0)
            {
                GearPart g = LookGear.Get(part, level);
                if (g == null)
                {
                    if (Missed.Add(part)) Log.Warn("Hand light: the part " + part + " is missing, it is not drawn.");
                    return false;
                }
                bool flip = at.determinant < 0f;
                for (int s = 0; s < g.Faces.Length; s++)
                {
                    int[] f = g.Faces[s];
                    for (int i = 0; i + 2 < f.Length; i += 3)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            int v = f[i + (flip ? 2 - k : k)];
                            Tris.Add(Points.Count);
                            Points.Add(at.MultiplyPoint3x4(g.Points[v]));
                            Normals.Add(at.MultiplyVector(g.Normals[v]).normalized);
                        }
                    }
                }
                return true;
            }

            /// <summary>A thin four sided rod between two points (the string of the bow).</summary>
            public void Rod(Vector3 a, Vector3 b, float r)
            {
                Vector3 way = (b - a).normalized, u = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, w = Vector3.Cross(way, u);
                for (int i = 0; i < 4; i++)
                {
                    float a0 = i * Mathf.PI * 0.5f, a1 = (i + 1) * Mathf.PI * 0.5f;
                    Vector3 o0 = (u * Mathf.Cos(a0) + w * Mathf.Sin(a0)) * r, o1 = (u * Mathf.Cos(a1) + w * Mathf.Sin(a1)) * r, n = (o0 + o1).normalized;
                    Corner(a + o0, n); Corner(a + o1, n); Corner(b + o1, n);
                    Corner(a + o0, n); Corner(b + o1, n); Corner(b + o0, n);
                }
            }

            private void Corner(Vector3 p, Vector3 n)
            {
                Tris.Add(Points.Count);
                Points.Add(p);
                Normals.Add(n);
            }
        }

        /// <summary>The echo hand of a shape (a left hand, 1 long from the wrist along +z), or null when no part is there.</summary>
        public static HandLightShape Hand(HandShape shape, bool small = false)
        {
            string instead, part = HandLightRules.HandPart(shape, out instead), key = small ? part + " small" : part;
            HandLightShape made;
            if (Made.TryGetValue(key, out made)) return made;
            Soup soup = new Soup();
            Vector3 axis = Vector3.forward;
            bool real = LookGear.Get(part, 0) != null && soup.Add(part, Matrix4x4.identity, small ? 1 : 0);
            if (!real)
            {
                if (Missed.Add(part + "?")) Log.Warn("Hand light: " + part + " is not there yet, " + instead + " stands in for it.");
                // The old arm parts lie along -y: turned so that they point along +z like a hand.
                soup.Add(instead, Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.down, Vector3.forward)));
            }
            made = Finish("Hand light " + part, soup, axis, 31 + part.Length * 17);
            if (made != null && !real) made.Unit = made.Length;
            Made[key] = made;
            return made;
        }

        /// <summary>
        /// The weapon of light of a style, in the space of the forearm of the right arm on a body of normal size (the arm
        /// points along -y). The shield is the pane alone, in the space of a stand in front of the palm.
        /// </summary>
        public static HandLightShape Weapon(ArmKind style)
        {
            string key = "style " + (int)style;
            HandLightShape made;
            if (Made.TryGetValue(key, out made)) return made;
            Soup soup = new Soup();
            ArmPiece[] list = LookArmRules.Pieces(style);
            bool pane = style == ArmKind.Glass;
            Vector3 hand = new Vector3(0f, -LookArmRules.ArmLength, 0f);
            for (int i = 0; i < list.Length; i++)
            {
                ArmPiece p = list[i];
                if (!HandLightRules.InFlash(p) || (p.Bone == ArmBone.Stand) != pane) continue;
                Vector3 at = p.Bone == ArmBone.Hand ? hand + p.At : p.At;
                soup.Add(p.Part, Matrix4x4.TRS(at, p.Aim != Vector3.zero ? Quaternion.LookRotation(p.Aim.normalized, Vector3.right) : Quaternion.identity, Vector3.one));
            }
            if (style == ArmKind.StormWhip) Chain(soup, LookArmRules.WhipLink, LookArmRules.WhipTip, LookArmRules.WhipStart, LookArmRules.WhipLinks, LookArmRules.WhipStep, 0.42f);
            if (style == ArmKind.VoidHook) Chain(soup, LookArmRules.HookLink, LookArmRules.HookHead, LookArmRules.HookStart, LookArmRules.HookLinks, LookArmRules.HookStep, 0.22f);
            if (style == ArmKind.GlassBow) soup.Rod(LookArmRules.BowNotch + Vector3.forward * LookArmRules.BowHalf, LookArmRules.BowNotch - Vector3.forward * LookArmRules.BowHalf, 0.004f);
            made = Finish("Hand light " + key, soup, pane ? Vector3.up : Vector3.down, 77 + (int)style * 131);
            if (made != null && !pane)
            {
                float first = float.MaxValue;
                for (int i = 0; i < soup.Points.Count; i++) first = Mathf.Min(first, -soup.Points[i].y);
                made.Near = Mathf.Max(0f, first - LookArmRules.ArmLength);
            }
            Made[key] = made;
            return made;
        }

        /// <summary>The loose links of a chain along a curve that leaves the hand and bends, with its tip at the end.</summary>
        private static void Chain(Soup soup, string link, string tip, Vector3 start, int links, float step, float bend)
        {
            Vector3 at = start, way = Vector3.down;
            float length = links * step;
            for (int i = 0; i <= links; i++)
            {
                float t = i / (float)links;
                // The lash of a whip: straight out of the hand, then a curl towards the thumb side.
                way = new Vector3(0f, -Mathf.Cos(t * t * bend * 4f), Mathf.Sin(t * t * bend * 4f)).normalized;
                Matrix4x4 m = Matrix4x4.TRS(at, Quaternion.LookRotation(way, Vector3.right), Vector3.one);
                if (i == links) { soup.Add(tip, m); break; }
                soup.Add(link, m);
                at += way * step;
            }
            if (length <= 0f) soup.Add(tip, Matrix4x4.Translate(start));
        }

        private static HandLightShape Finish(string name, Soup soup, Vector3 axis, int seed)
        {
            int corners = soup.Points.Count, count = corners / 3;
            if (count == 0) return null;
            Vector3[] points = soup.Points.ToArray();
            int[] tris = soup.Tris.ToArray(), pieceOf = new int[count];
            int pieces = HandLightRules.Split(points, tris, seed, pieceOf);
            bool[] sharp = HandLightRules.SharpEdges(points, tris, pieceOf);
            Vector3[] mids = new Vector3[pieces];
            int[] share = new int[pieces];
            for (int t = 0; t < count; t++)
            {
                mids[pieceOf[t]] += points[t * 3] + points[t * 3 + 1] + points[t * 3 + 2];
                share[pieceOf[t]] += 3;
            }
            for (int p = 0; p < pieces; p++) if (share[p] > 0) mids[p] /= share[p];
            List<Vector4> piece = new List<Vector4>(corners);
            List<Vector3> edge = new List<Vector3>(corners);
            float low = float.MaxValue, high = float.MinValue, wide = 0f;
            for (int t = 0; t < count; t++)
            {
                Vector3 m = mids[pieceOf[t]];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = points[t * 3 + k];
                    float along = Vector3.Dot(p, axis);
                    low = Mathf.Min(low, along);
                    high = Mathf.Max(high, along);
                    wide = Mathf.Max(wide, (p - axis * along).magnitude);
                    piece.Add(new Vector4(m.x, m.y, m.z, pieceOf[t]));
                    edge.Add(new Vector3((k == 0 ? 1f : 0f) + (sharp[t * 3] ? 0f : 1f), (k == 1 ? 1f : 0f) + (sharp[t * 3 + 1] ? 0f : 1f), (k == 2 ? 1f : 0f) + (sharp[t * 3 + 2] ? 0f : 1f)));
                }
            }
            Mesh mesh = new Mesh { name = name, indexFormat = corners > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(soup.Points);
            mesh.SetNormals(soup.Normals);
            mesh.SetUVs(1, piece);
            mesh.SetUVs(2, edge);
            mesh.SetTriangles(tris, 0, false);
            mesh.RecalculateBounds();
            Bounds b = mesh.bounds;
            float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            // The pieces fly out of the shape when it breaks: the bounds are wide enough for it, so it is never cut away.
            b.Expand(size * 3f);
            mesh.bounds = b;
            mesh.UploadMeshData(true);
            return new HandLightShape { Mesh = mesh, Axis = new Vector4(axis.x, axis.y, axis.z, low), Length = Mathf.Max(0.01f, high - low), Wide = Mathf.Max(0.01f, wide), Size = Mathf.Max(0.01f, size), Pieces = pieces, Triangles = count };
        }
    }
}
