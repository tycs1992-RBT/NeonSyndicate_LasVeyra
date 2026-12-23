using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The collision of the scenes: a few boxes for each own piece, and for kit parts the same boxes or coarse shapes the rest
    /// of the city uses (LookSolidRules). One mesh per square of ground. Pure lists, so a worker thread fills them.
    /// </summary>
    public sealed class AvenueSolids
    {
        /// <summary>The coarsest mesh of a kit part, read once on the main thread.</summary>
        public sealed class Coarse { public Vector3[] Points; public int[] Faces; public float High; }

        /// <summary>The corners in world space.</summary>
        public readonly List<Vector3> Points = new List<Vector3>(1024);
        /// <summary>Three corners per face, seen from outside.</summary>
        public readonly List<int> Faces = new List<int>(3072);

        private static Bounds B(float x, float y, float z, float wide, float high, float deep) { return new Bounds(new Vector3(x, y, z), new Vector3(wide, high, deep)); }

        private static readonly Dictionary<AvenueProp, Bounds[]> Table = new Dictionary<AvenueProp, Bounds[]>
        {
            { AvenueProp.Stall, new[] { B(0f, 0.45f, 0.1f, 2.6f, 0.9f, 0.96f), B(0f, 0.38f, -1.32f, 2.3f, 0.76f, 0.34f) } },
            { AvenueProp.Crates, new[] { B(0.02f, 0.6f, 0.03f, 1.5f, 1.2f, 0.8f) } },
            { AvenueProp.Barrels, new[] { B(0.02f, 0.42f, -0.08f, 1.2f, 0.84f, 0.62f) } },
            { AvenueProp.Sacks, new[] { B(0f, 0.2f, 0.03f, 1.1f, 0.4f, 0.8f) } },
            { AvenueProp.Bench, new[] { B(0f, 0.23f, 0f, 1.8f, 0.46f, 0.46f) } },
            { AvenueProp.Lamp, new[] { B(0f, 0.16f, 0f, 0.44f, 0.32f, 0.44f), B(0f, 1.7f, 0f, 0.16f, 3.4f, 0.16f) } },
            { AvenueProp.CrystalLamp, new[] { B(0f, 0.6f, 0f, 0.5f, 1.2f, 0.5f) } },
            { AvenueProp.Wall, new[] { B(0f, 0.38f, 0f, 2.5f, 0.77f, 0.46f) } },
            { AvenueProp.StoneRing, new[] { B(0f, 0.12f, 0f, 1.75f, 0.28f, 1.75f) } },
            { AvenueProp.FlowerBed, new[] { B(0f, 0.15f, 0f, 1.75f, 0.36f, 1.75f) } },
            { AvenueProp.Statue, new[] { B(0f, 0.58f, 0f, 1.05f, 1.16f, 1.05f), B(0f, 2.0f, 0.02f, 0.62f, 1.75f, 0.5f) } },
            { AvenueProp.Well, new[] { B(0f, 0.43f, 0f, 1.7f, 0.86f, 1.7f) } },
            { AvenueProp.Cart, new[] { B(0f, 0.6f, 0f, 1.4f, 1.1f, 1.95f) } },
            { AvenueProp.Shrine, new[] { B(0f, 0.47f, 0.05f, 1.5f, 0.95f, 0.95f), B(0f, 1.65f, -0.12f, 1.2f, 1.5f, 0.5f) } },
            { AvenueProp.Blocks, new[] { B(0f, 0.42f, 0f, 2.1f, 0.84f, 0.62f) } },
            { AvenueProp.Trestle, new[] { B(0f, 0.37f, 0f, 1.75f, 0.76f, 0.9f), B(-0.1f, 1.0f, 0f, 0.6f, 0.6f, 0.6f) } },
            { AvenueProp.Hoist, new[] { B(0f, 0.6f, 0f, 0.66f, 1.2f, 0.6f) } },
            { AvenueProp.Banner, new[] { B(0f, 2.2f, 0f, 0.2f, 4.4f, 0.2f) } },
            { AvenueProp.Drum, new[] { B(0f, 0.6f, 0f, 0.95f, 1.2f, 0.85f) } },
            { AvenueProp.Sign, new[] { B(0f, 1.1f, 0f, 0.2f, 2.2f, 0.2f) } }
        };

        /// <summary>The boxes of an own piece, or null when nobody can bump into it.</summary>
        public static Bounds[] Boxes(AvenueProp prop, int look)
        {
            Bounds[] b;
            return (prop == AvenueProp.CrystalLamp && look == 3) || !Table.TryGetValue(prop, out b) ? null : b;
        }

        /// <summary>True for pieces that stop a body.</summary>
        public static bool Hard(AvenuePiece p)
        {
            return p.Part == null ? Boxes(p.Prop, p.Look) != null : LookSolidRules.Boxes(p.Part) != null || LookSolidRules.UsesMesh(p.Part);
        }

        /// <summary>Adds the solid of one piece. The coarse shape is only needed for kit parts that use their mesh.</summary>
        public void Add(AvenuePiece p, Coarse shape)
        {
            Matrix4x4 m = p.Frame;
            Bounds[] boxes = p.Part == null ? Boxes(p.Prop, p.Look) : LookSolidRules.Boxes(p.Part);
            if (boxes != null)
            {
                for (int i = 0; i < boxes.Length; i++) Box(m, boxes[i]);
                // The round borders are two squares laid across each other.
                if (p.Prop == AvenueProp.StoneRing || p.Prop == AvenueProp.FlowerBed) Box(LookStandIn.Frame(p.At, QMath.AY(p.Yaw + 45f), p.Scale), boxes[0]);
            }
            if (p.Part == null || shape == null || !LookSolidRules.UsesMesh(p.Part)) return;
            if (LookSolidRules.Natural(p.Part) && shape.High * p.Scale.y < LookSolidRules.LowestRock) return;
            int from = Points.Count;
            for (int i = 0; i < shape.Points.Length; i++) Points.Add(m.MultiplyPoint3x4(shape.Points[i]));
            for (int i = 0; i < shape.Faces.Length; i++) Faces.Add(from + shape.Faces[i]);
        }

        private static readonly int[] Sides = { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5 };

        private void Box(Matrix4x4 m, Bounds box)
        {
            int from = Points.Count;
            Vector3 lo = box.min, hi = box.max;
            for (int i = 0; i < 8; i++) Points.Add(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z)));
            for (int i = 0; i < Sides.Length; i++) Faces.Add(from + Sides[i]);
        }
    }
}
