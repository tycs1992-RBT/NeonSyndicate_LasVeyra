using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The lamp posts of the stone roads and the courts: a carved stone foot, a black iron stem with one twist and brass
    /// knops, a curved iron arm, and a brass cage round the lamp crystal, with crystals of the land on its crown and as its drop.
    /// Every fourth post hangs a chain or a banner. It is built into the same merged meshes as the old post: the place, the
    /// height, the lit lamp material, the collider and the real light of the old lamp stay exactly as they were.
    /// </summary>
    public static class LookRoadStoneLamp
    {
        /// <summary>Set to false before the city is built to keep the old posts.</summary>
        public static bool Enabled = true;
        private static readonly Material[] Tip = new Material[4];
        private static readonly Material[] Cloth = new Material[4];

        /// <summary>Starts clean (hub: CrystalArtStatics.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Enabled = true;
            Array.Clear(Tip, 0, Tip.Length);
            Array.Clear(Cloth, 0, Cloth.Length);
        }

        /// <summary>True when lamp posts are built in the new shape.</summary>
        public static bool On { get { return Enabled && LookMats.On; } }

        private static Material TipOf(WarFamily f)
        {
            int i = (int)f & 3;
            if (Tip[i] == null) Tip[i] = Mats.Emissive(LookRoadStoneRules.Crystal(f), 1.1f);
            return Tip[i];
        }

        private static Material ClothOf(WarFamily f)
        {
            int i = (int)f & 3;
            if (Cloth[i] == null)
            {
                Color c = LookRoadStoneRules.Crystal(f);
                Cloth[i] = Mats.Solid(new Color(0.10f + c.r * 0.26f, 0.08f + c.g * 0.22f, 0.08f + c.b * 0.24f), 0.15f);
            }
            return Cloth[i];
        }

        /// <summary>
        /// Builds one post at pos, its arm reaching along rot's forward to the lamp crystal at 7.18 m up and 2.15 m out (the
        /// place of the old lamp head). get gives the mesh a material is merged into at a place.
        /// </summary>
        public static void Build(Func<Vector3, Material, MeshBuilder> get, Vector3 pos, Quaternion rot, Material lamp)
        {
            Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right, up = Vector3.up;
            WarFamily family = LandmarkRules.FamilyAt(pos.x, pos.z);
            Material stone = Mats.Curb, iron = Mats.DarkMetal, brass = Mats.Chrome;
            MeshBuilder s = get(pos, stone), m = get(pos, iron), b = get(pos, brass);
            Quaternion eighth = rot * Quaternion.Euler(0f, 22.5f, 0f);
            // The carved foot: a square plinth, an eight sided drum with a waist, a moulded cap.
            s.Box(0, pos + up * 0.09f, new Vector3(0.66f, 0.18f, 0.66f), rot, UVMode.World);
            s.Cylinder(0, pos + up * 0.18f, 0.30f, 0.24f, 0.16f, 8, eighth, false);
            s.Cylinder(0, pos + up * 0.34f, 0.21f, 0.19f, 0.40f, 8, eighth, false);
            s.Cylinder(0, pos + up * 0.74f, 0.26f, 0.26f, 0.08f, 8, eighth, true);
            s.Cylinder(0, pos + up * 0.82f, 0.20f, 0.12f, 0.10f, 8, eighth, true);
            // The stem: square iron, 0.15 across, that turns once through a quarter between 2.6 m and 4.4 m.
            const int rings = 16;
            const float y0 = 0.92f, y1 = 7.0f, half = 0.075f;
            Vector3[] prev = null;
            for (int i = 0; i <= rings; i++)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)rings);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.6f, 4.4f, y)) * 90f + 45f;
                float r = half * 1.4142f * Mathf.Lerp(1f, 0.82f, i / (float)rings);
                Vector3[] ring = new Vector3[4];
                for (int k = 0; k < 4; k++)
                    ring[k] = pos + up * y + rot * (Quaternion.Euler(0f, turn + k * 90f, 0f) * Vector3.forward) * r;
                if (prev != null)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 a = prev[k], c = prev[(k + 1) & 3], d = ring[(k + 1) & 3], e = ring[k];
                        Vector3 n = Vector3.Cross(e - a, c - a).normalized;
                        Vector3 mid = (a + c + d + e) * 0.25f - (pos + up * ((a.y + e.y) * 0.5f));
                        // Clockwise seen from outside, whichever way the ring was wound.
                        if (Vector3.Dot(n, mid) >= 0f) m.Quad(0, a, e, d, c, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        else m.Quad(0, a, c, d, e, -n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                prev = ring;
            }
            // Brass knops below and above the twist and under the arm.
            float[] knop = { 0.92f, 2.5f, 4.5f, 6.95f };
            foreach (float y in knop) b.Cylinder(0, pos + up * (y - 0.04f), 0.115f, 0.115f, 0.08f, 8, eighth, true);
            // The arm: a rising curve of iron out to the lamp, with a scroll brace under it.
            Vector3 from = pos + up * 7.02f, head = pos + up * 7.18f + fwd * 2.15f;
            const int spans = 6;
            Vector3 last = from;
            for (int i = 1; i <= spans; i++)
            {
                float t = i / (float)spans;
                Vector3 at = pos + fwd * (2.15f * t) + up * (7.02f + 0.56f * Mathf.Sin(t * Mathf.PI * 0.82f) + 0.20f * t);
                Limb(m, last, at, 0.07f, 0.09f, right);
                last = at;
            }
            Limb(m, pos + up * 6.2f + fwd * 0.07f, pos + up * 7.25f + fwd * 0.95f, 0.045f, 0.06f, right);
            Vector3 hook = last;
            // The cage: a brass crown, four bars round the crystal, a ring and a drop below; the lamp crystal hangs inside.
            Vector3 topOfCage = head + up * 0.12f;
            Limb(m, hook, topOfCage + up * 0.10f, 0.03f, 0.03f, right);
            b.Cylinder(0, topOfCage - up * 0.02f, 0.25f, 0.06f, 0.14f, 6, rot, true);
            b.Cylinder(0, head - up * 0.70f, 0.20f, 0.20f, 0.035f, 6, rot, true);
            for (int k = 0; k < 4; k++)
            {
                Vector3 side = rot * (Quaternion.Euler(0f, 45f + k * 90f, 0f) * Vector3.forward);
                Limb(b, topOfCage + side * 0.21f, head - up * 0.68f + side * 0.19f, 0.022f, 0.022f, Vector3.Cross(side, up));
            }
            // The lamp itself: the same crystal of the same lit material at the same place as before.
            LookWardens.Crystal(get(head, lamp), 0, head + up * 0.02f, 0.17f, 0.62f, Quaternion.Euler(180f, 0f, 0f));
            // Crystals of the land: one on the crown, one hanging as the drop under the cage.
            MeshBuilder tip = get(head, TipOf(family));
            LookWardens.Shard(tip, 0, topOfCage + up * 0.30f, 0.07f, 0.42f, Quaternion.identity);
            LookWardens.Crystal(tip, 0, head - up * 0.70f, 0.075f, 0.30f, Quaternion.Euler(180f, 0f, 0f));
            // Every fourth post: a chain with a brass weight, or a banner in the deep colour of the land.
            if (!LookRoadStoneRules.LampHangs(pos.x, pos.z)) return;
            Vector3 hang = pos + fwd * 1.05f + up * 7.55f;
            if (((Mathf.FloorToInt(pos.x) ^ Mathf.FloorToInt(pos.z)) & 1) == 0)
            {
                for (int i = 0; i < 7; i++)
                    m.Box(0, hang - up * (0.10f + i * 0.13f), (i & 1) == 0 ? new Vector3(0.05f, 0.12f, 0.015f) : new Vector3(0.015f, 0.12f, 0.05f), rot, UVMode.Unit);
                b.Cylinder(0, hang - up * 1.16f, 0.012f, 0.06f, 0.14f, 6, rot, true);
            }
            else
            {
                b.Box(0, hang - up * 0.06f, new Vector3(0.03f, 0.03f, 0.52f), rot, UVMode.Unit);
                MeshBuilder cloth = get(hang, ClothOf(family));
                cloth.Box(0, hang - up * 0.62f, new Vector3(0.012f, 1.10f, 0.44f), rot, UVMode.Unit);
                cloth.Box(0, hang - up * 1.25f, new Vector3(0.012f, 0.18f, 0.22f), rot, UVMode.Unit);
            }
        }

        /// <summary>A bar of iron or brass from a to b, w wide and h high.</summary>
        private static void Limb(MeshBuilder mb, Vector3 a, Vector3 b, float w, float h, Vector3 side)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Quaternion q = Quaternion.LookRotation(d / len, Vector3.Cross(d, side).sqrMagnitude > 1e-6f ? Vector3.Cross(d, side) : Vector3.up);
            mb.Box(0, (a + b) * 0.5f, new Vector3(w, h, len + 0.01f), q, UVMode.Unit);
        }
    }
}
