using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What stands on the shelves of a room: books, crates, clay jars, bottles, tins and parcels on real boards, in the places
    /// where the plan has plain coloured boxes. Only for the eye: the shelf keeps its own box and collision.
    /// </summary>
    public static class InteriorGoods
    {
        private const int Wood = 0, Tan = 1, Oxblood = 2, Bottle = 3, Paper = 4, Clay = 5, Glass = 6, Brass = 7;

        /// <summary>True for a piece this class draws itself.</summary>
        public static bool Takes(InteriorPiece piece) { return LookMats.On && piece.Name == "Shelf item"; }

        public static void Dress(Transform room, IEnumerable<InteriorPiece> pieces)
        {
            Material[] materials = LookMats.Goods();
            if (materials == null) return;
            MeshBuilder mb = new MeshBuilder(materials.Length);
            Vector3 shelf = Vector3.zero, front = Vector3.back;
            bool alongX = true;
            int count = 0;
            foreach (InteriorPiece p in pieces)
            {
                if (p.Name == "Shelf back")
                {
                    alongX = p.Size.x > p.Size.z;
                    shelf = p.Center;
                    front = alongX ? Vector3.back : new Vector3(p.Center.x > 0f ? -1f : 1f, 0f, 0f);
                    Boards(mb, p, alongX, front);
                }
                else if (Takes(p))
                {
                    float along = alongX ? p.Center.x : p.Center.z, y = p.Center.y - p.Size.y * 0.5f;
                    Vector3 at = (alongX ? new Vector3(along, y, shelf.z) : new Vector3(shelf.x, y, along)) + front * 0.33f;
                    Item(mb, at, alongX ? Vector3.right : Vector3.forward, front, p.Size, ++count * 7919 + (int)(along * 1000f));
                }
            }
            if (count == 0) return;
            GameObject go = Shapes.MeshObject("Shelf goods", mb.ToMesh("Shelf goods"), materials, room, true);
            go.layer = Layers.World;
        }

        private static float Rnd(int seed, int k)
        {
            uint h = (uint)(seed * 73856093 ^ k * 19349663);
            h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }

        private static void Boards(MeshBuilder mb, InteriorPiece p, bool alongX, Vector3 front)
        {
            float width = alongX ? p.Size.x : p.Size.z, height = p.Size.y;
            Vector3 right = alongX ? Vector3.right : Vector3.forward, foot = new Vector3(p.Center.x, p.Center.y - height * 0.5f, p.Center.z);
            int levels = Mathf.Max(2, Mathf.FloorToInt(height / 0.45f)), posts = Mathf.Max(2, Mathf.RoundToInt(width / 1.5f) + 1);
            Vector3 deep = front * 0.30f;
            for (int l = 0; l <= levels; l++)
                mb.Box(Wood, foot + Vector3.up * (Mathf.Max(0.04f, l * height / levels) - 0.018f) + front * 0.34f, Abs(right * width + deep) + Vector3.up * 0.036f, UVMode.World);
            for (int i = 0; i < posts; i++)
                mb.Box(Wood, foot + right * (width * ((float)i / (posts - 1) - 0.5f)) + Vector3.up * (height * 0.5f + 0.02f) + front * 0.345f, Abs(right * 0.045f + front * 0.31f) + Vector3.up * (height + 0.05f), UVMode.World);
        }

        private static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        private static void Item(MeshBuilder mb, Vector3 at, Vector3 right, Vector3 front, Vector3 size, int seed)
        {
            float w = size.x, h = size.y, pick = Rnd(seed, 1);
            if (pick < 0.40f) Books(mb, at, right, front, Mathf.Max(0.16f, w * 1.15f), h, seed);
            else if (pick < 0.54f)
            {
                h *= 0.8f;
                mb.Box(Wood, at + Vector3.up * h * 0.5f, Abs(right * w + front * 0.22f) + Vector3.up * h, UVMode.World);
                mb.Box(Wood, at + Vector3.up * (h + 0.010f), Abs(right * (w + 0.02f) + front * 0.24f) + Vector3.up * 0.022f, UVMode.World);
                mb.Box(Tan, at + Vector3.up * (h * 0.5f + 0.012f), Abs(right * 0.030f + front * 0.246f) + Vector3.up * (h + 0.026f), UVMode.World);
            }
            else if (pick < 0.70f)
            {
                float r = Mathf.Clamp(w * 0.5f, 0.07f, 0.12f);
                Turn(mb, Rnd(seed, 2) < 0.7f ? Clay : Bottle, at, h, r * 0.55f, 0f, r * 0.92f, 0.28f, r, 0.50f, r * 0.80f, 0.70f, r * 0.50f, 0.84f, r * 0.58f, 0.92f);
                Turn(mb, Paper, at + Vector3.up * h * 0.92f, h, r * 0.66f, 0f, r * 0.60f, 0.05f, r * 0.12f, 0.085f);
            }
            else if (pick < 0.86f)
            {
                int n = w > 0.2f ? 3 : 2;
                for (int i = 0; i < n; i++)
                {
                    float r = Mathf.Lerp(0.028f, 0.044f, Rnd(seed, 20 + i)), tall = h * Mathf.Lerp(0.72f, 1f, Rnd(seed, 30 + i));
                    Vector3 p = at + right * ((i - (n - 1) * 0.5f) * 0.098f) + front * ((Rnd(seed, 40 + i) - 0.5f) * 0.07f);
                    Turn(mb, Glass, p, tall, r, 0f, r, 0.58f, r * 0.36f, 0.72f, r * 0.33f, 0.92f, r * 0.42f, 0.93f, r * 0.42f, 0.96f);
                    Turn(mb, Wood, p + Vector3.up * tall * 0.95f, tall, r * 0.30f, 0f, r * 0.34f, 0.055f);
                }
            }
            else if (pick < 0.94f)
            {
                float r = Mathf.Clamp(w * 0.42f, 0.05f, 0.10f);
                h *= 0.7f;
                Turn(mb, Brass, at, h, r, 0f, r, 0.90f, r * 1.05f, 0.905f, r * 1.05f, 0.97f, r * 0.86f, 1.0f, r * 0.12f, 1.03f, r * 0.14f, 1.10f);
            }
            else
            {
                h *= 0.6f;
                mb.Box(Paper, at + Vector3.up * h * 0.5f, Abs(right * w + front * 0.2f) + Vector3.up * h, UVMode.World);
                mb.Box(Tan, at + Vector3.up * h * 0.5f, Abs(right * 0.012f + front * 0.206f) + Vector3.up * (h + 0.006f), UVMode.World);
                mb.Box(Tan, at + Vector3.up * h * 0.5f, Abs(right * (w + 0.006f) + front * 0.012f) + Vector3.up * (h + 0.006f), UVMode.World);
            }
        }

        private static void Books(MeshBuilder mb, Vector3 at, Vector3 right, Vector3 front, float w, float h, int seed)
        {
            float x = -w * 0.5f;
            for (int i = 0; x < w * 0.5f - 0.02f && i < 9; i++)
            {
                float t = Mathf.Lerp(0.024f, 0.052f, Rnd(seed, 50 + i)), tall = h * Mathf.Lerp(0.74f, 1.02f, Rnd(seed, 60 + i)), deep = Mathf.Lerp(0.15f, 0.20f, Rnd(seed, 70 + i));
                Vector3 p = at + right * (x + t * 0.5f) + front * ((0.20f - deep) * -0.3f);
                mb.Box(Tan + (int)(Rnd(seed, 80 + i) * 2.99f), p + Vector3.up * tall * 0.5f, Abs(right * t + front * deep) + Vector3.up * tall, UVMode.World);
                mb.Box(Paper, p + Vector3.up * (tall + 0.001f) - front * 0.006f, Abs(right * (t * 0.72f) + front * (deep - 0.018f)) + Vector3.up * 0.004f, UVMode.World);
                if (Rnd(seed, 90 + i) < 0.6f)
                    for (int b = 0; b < 2; b++)
                        mb.Box(Brass, p + Vector3.up * (tall * (b == 0 ? 0.20f : 0.80f)) + front * (deep * 0.5f), Abs(right * (t * 1.01f) + front * 0.004f) + Vector3.up * 0.007f, UVMode.World);
                x += t + 0.002f;
            }
        }

        /// <summary>A turned shape: pairs of radius and height (as a part of the item's height), from the bottom up.</summary>
        private static void Turn(MeshBuilder mb, int sub, Vector3 at, float h, params float[] profile)
        {
            for (int i = 0; i + 3 < profile.Length; i += 2)
            {
                float y0 = profile[i + 1] * h, y1 = profile[i + 3] * h;
                mb.Cylinder(sub, at + Vector3.up * y0, profile[i], profile[i + 2], Mathf.Max(0.0005f, y1 - y0), 14, Quaternion.identity, i == 0 || i + 5 >= profile.Length, UVMode.World);
            }
        }
    }
}
