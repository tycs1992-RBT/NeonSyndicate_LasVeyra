using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One carved piece of a fused form: the part file, where it hangs under its moving part, its size and its pitch in degrees.</summary>
    public struct FusedPiece
    {
        public string Part;
        public Vector3 At, Scale;
        /// <summary>Turn about the sideways axis, for pieces that follow the slope of the tail.</summary>
        public float Pitch;

        public FusedPiece(string part, Vector3 at, Vector3 scale, float pitch = 0f)
        {
            Part = part;
            At = at;
            Scale = scale;
            Pitch = pitch;
        }

        /// <summary>A point of the part file in the space of the moving part.</summary>
        public Vector3 Place(Vector3 p)
        {
            p = Vector3.Scale(p, Scale);
            float a = Pitch * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return At + new Vector3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
        }
    }

    /// <summary>
    /// Look Revamp: which carved Blender pieces stand in for the plain shapes of each fused form, and how they fit the three
    /// bikes. The pieces are modelled on the sport bike; here they are moved and stretched to the cruiser and the courier,
    /// always clear of the space for the rider and the legs. Plain numbers only, so it is tested without the engine.
    /// </summary>
    public static class LookFusedRules
    {
        /// <summary>Every part file the forms need.</summary>
        public static readonly string[] Files =
        {
            "fuse_vent_head", "fuse_vent_flank", "fuse_vent_tail", "fuse_vent_fin", "fuse_vent_vane", "fuse_vent_orb", "fuse_strut",
            "fuse_vent_wing0", "fuse_vent_wing1", "fuse_vent_wing2",
            "fuse_kiln_front0", "fuse_kiln_front1", "fuse_kiln_hump0", "fuse_kiln_hump1", "fuse_kiln_hump2", "fuse_kiln_prow", "fuse_kiln_skirt", "fuse_kiln_arms",
            "fuse_coil_tail", "fuse_coil_conduit", "fuse_coil_shock", "fuse_coil_nose", "fuse_coil_orb", "fuse_coil_spine", "fuse_coil_fin"
        };

        /// <summary>Service parts: light bar, its lens, push bar, roof sign, and the police helicopter in three pieces.</summary>
        public static readonly string[] ServiceFiles = { "serv_bar", "serv_lens", "serv_push", "serv_taxi", "air_body", "air_rotor", "air_tail" };

        /// <summary>The surfaces the part files may use.</summary>
        public static readonly string[] Slots = { "scale", "crystal", "membrane", "glow", "stone", "steel", "brass", "copper", "dark", "chrome", "bone", "lamp", "rubber", "paint", "cream", "glass" };

        /// <summary>True for the surfaces drawn as cut mineral.</summary>
        public static bool IsCut(string slot) { return slot == "scale" || slot == "crystal" || slot == "membrane"; }

        /// <summary>
        /// The vertex colour the crystal shader wants: baked shade, how milky the edges are, the tone of this facet, and clear
        /// to the tip. The tone comes from the way the facet looks, so neighbours differ and both levels agree.
        /// </summary>
        public static Color32 Facet(Vector3 normal, byte shade, string slot)
        {
            float tone = Mathf.Repeat(Mathf.Sin(Mathf.Round(normal.x * 24f) * 12.9898f + Mathf.Round(normal.y * 24f) * 78.233f + Mathf.Round(normal.z * 24f) * 37.719f) * 43758.547f, 1f);
            return new Color32(shade, (byte)(slot == "scale" ? 192 : slot == "membrane" ? 156 : 143), (byte)Mathf.RoundToInt(tone * 255f), 255);
        }

        /// <summary>The part files of one form.</summary>
        public static List<string> FilesOf(string form)
        {
            string key = form == FusionIds.Ventwing ? "vent" : form == FusionIds.Kilnback ? "kiln" : form == FusionIds.Coilrunner ? "coil" : "?";
            List<string> files = new List<string>();
            foreach (string f in Files) if (f.Contains("_" + key + "_") || key == "vent" && f == "fuse_strut") files.Add(f);
            return files;
        }

        /// <summary>The carved pieces of one moving part of a form (empty when the part has none and simply disappears).</summary>
        public static List<FusedPiece> Pieces(FormBlueprint bp, int index)
        {
            List<FusedPiece> to = new List<FusedPiece>();
            FusionFrame f = bp.Frame;
            FormPart part = bp.Parts[index];
            float k = f.Length / 2.15f, side = part.Side < 0 ? -1f : 1f;
            Vector3 even = Vector3.one * k, sided = new Vector3(side * k, k, k);
            if (bp.Form == FusionIds.Ventwing) Ventwing(to, f, part, k, even, sided);
            else if (bp.Form == FusionIds.Kilnback) Kilnback(to, f, part, Ordinal(bp, index), k);
            else if (bp.Form == FusionIds.Coilrunner) Coilrunner(to, f, part, Ordinal(bp, index), Count(bp, part.Role), k, even, sided);
            return to;
        }

        private static void Ventwing(List<FusedPiece> to, FusionFrame f, FormPart part, float k, Vector3 even, Vector3 sided)
        {
            // Wings grow in length with the bike but never deeper than on the sport bike, or they would brush the legs and the road.
            Vector3 wing = new Vector3(sided.x, k, Mathf.Min(k, 1f));
            switch (part.Role)
            {
                case FormPartRole.Static:
                {
                    Span y = Cowl(f);
                    float w = Broad(f);
                    Span z = new Span(0.54f, 1.335f, f.BarZ + 0.186f, f.NoseZ + 0.26f * k);
                    Box(to, "fuse_vent_head", w, y, z);
                    Span back = new Span(0.17f, 0.876f, Behind(f, y.At(0.703f), f.LegFrontZ + 0.006f), f.NoseZ - 0.199f);
                    for (int s = -1; s <= 1; s += 2) Box(to, "fuse_vent_flank", s * w, y, back);
                    float z0 = f.TailZ + 0.28f, z1 = f.TailZ - 0.5f * k;
                    to.Add(new FusedPiece("fuse_vent_tail", new Vector3(0f, f.TailStackTop + 0.03f, z0), new Vector3(1f, 1f, (z0 - z1) / 0.78f)));
                    to.Add(new FusedPiece("fuse_strut", new Vector3(0f, f.TailStackTop - 0.08f, z0 + 0.03f), new Vector3(1f, 0.105f, 1f)));
                    break;
                }
                case FormPartRole.TailFin: to.Add(new FusedPiece("fuse_vent_fin", Vector3.zero, even)); break;
                case FormPartRole.TailVane: to.Add(new FusedPiece("fuse_vent_vane", Vector3.zero, sided)); break;
                case FormPartRole.Emitter: to.Add(new FusedPiece("fuse_vent_orb", Vector3.zero, even)); break;
                case FormPartRole.WingRoot: to.Add(new FusedPiece("fuse_vent_wing0", Vector3.zero, wing)); break;
                case FormPartRole.WingMid: to.Add(new FusedPiece("fuse_vent_wing1", Vector3.zero, wing)); break;
                case FormPartRole.WingTip: to.Add(new FusedPiece("fuse_vent_wing2", Vector3.zero, wing)); break;
            }
        }

        private static void Kilnback(List<FusedPiece> to, FusionFrame f, FormPart part, int order, float k)
        {
            float w = Broad(f);
            switch (part.Role)
            {
                case FormPartRole.Static:
                {
                    float bottom, top, half;
                    f.HullAt(f.LegFrontZ, out bottom, out top, out half);
                    float beside = Mathf.Max(half, f.PodR) + 0.06f - 0.265f;
                    Span y = new Span(0.167f, 0.408f, 0.158f, f.PegY - 0.056f), z = new Span(-0.995f, 0.955f, f.TailZ + 0.08f, f.NoseZ - 0.12f);
                    for (int s = -1; s <= 1; s += 2) to.Add(new FusedPiece("fuse_kiln_skirt", new Vector3(s * beside, y.Move, z.Move), new Vector3(s, y.Scale, z.Scale)));
                    to.Add(new FusedPiece("fuse_kiln_arms", new Vector3(0f, 0f, f.NoseZ - 1.075f), new Vector3(w, 1f, 1f)));
                    break;
                }
                case FormPartRole.Prow:
                    Box(to, "fuse_kiln_prow", w, new Span(0.24f, 0.76f, 0.24f, f.NoseTop + 0.10f), new Span(0.935f, 1.455f, f.NoseZ - 0.14f, f.NoseZ + 0.38f * k));
                    break;
                case FormPartRole.Plate:
                {
                    int plates = FrontPlates;
                    if (order < plates)
                    {
                        Box(to, "fuse_kiln_front" + order, w, Cowl(f), new Span(0.54f, 1.0f, f.BarZ + 0.186f, f.NoseZ - 0.075f));
                        break;
                    }
                    Span y = new Span(0.52f, 0.98f, f.PillionY - 0.41f, f.TailStackTop), z = new Span(-0.625f, -1.42f, f.SeatZ0 - 0.128f, f.TailZ - 0.345f * k);
                    Box(to, "fuse_kiln_hump" + Mathf.Min(2, order - plates), Mathf.Max(1f, w), y, z);
                    break;
                }
            }
        }

        private static void Coilrunner(List<FusedPiece> to, FusionFrame f, FormPart part, int order, int count, float k, Vector3 even, Vector3 sided)
        {
            switch (part.Role)
            {
                case FormPartRole.Static:
                {
                    // On the courier the coils lie on the top box, not through it.
                    float w = Broad(f), z0 = f.TopBox ? f.TailZ + 0.20f : f.SeatZ0 - 0.178f, z1 = f.TailZ - 0.08f, y0 = Tail(f, z0) + 0.055f, y1 = Tail(f, z1) + 0.055f, run = z0 - z1, rise = y1 - y0;
                    to.Add(new FusedPiece("fuse_coil_tail", new Vector3(0f, y0, z0), new Vector3(1f, 1f, Mathf.Sqrt(run * run + rise * rise) / 0.52f), Mathf.Atan2(rise, run) * Mathf.Rad2Deg));
                    float bottom, top, half;
                    f.HullAt(f.LegFrontZ, out bottom, out top, out half);
                    float beside = Mathf.Max(half, f.PodR) + 0.05f - 0.248f;
                    Span y = Cowl(f), front = new Span(0.255f, 0.806f, Behind(f, y.At(0.785f), f.LegFrontZ + 0.075f), f.NoseZ - 0.269f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        to.Add(new FusedPiece("fuse_coil_conduit", new Vector3(s * beside, Mathf.Min(0f, f.PegY - 0.44f), 0f), new Vector3(s, 1f, k)));
                        Box(to, "fuse_coil_shock", s * w, y, front);
                    }
                    Box(to, "fuse_coil_nose", w, new Span(0f, 1f, f.NoseTop - 0.66f, f.NoseTop + 0.34f), new Span(0.54f, 1.175f, f.BarZ + 0.186f, f.NoseZ + 0.10f * k));
                    break;
                }
                case FormPartRole.Emitter: to.Add(new FusedPiece("fuse_coil_orb", Vector3.zero, even)); break;
                case FormPartRole.Fin: to.Add(new FusedPiece("fuse_coil_fin", Vector3.zero, sided)); break;
                case FormPartRole.Spine:
                {
                    float s = count > 1 ? order / (count - 1f) : 0f, h = (0.18f + 0.14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.15f + s * 0.8f))) * k;
                    to.Add(new FusedPiece("fuse_coil_spine", new Vector3(0f, 0f, -0.055f * k), Vector3.one * (h / 0.3f)));
                    break;
                }
            }
        }

        /// <summary>The front plates of the Kilnback come before the plates of its hump.</summary>
        public const int FrontPlates = 2;

        /// <summary>How many parts with this role come before this one.</summary>
        private static int Ordinal(FormBlueprint bp, int index)
        {
            int n = 0;
            for (int i = 0; i < index; i++) if (bp.Parts[i].Role == bp.Parts[index].Role) n++;
            return n;
        }

        private static int Count(FormBlueprint bp, FormPartRole role)
        {
            int n = 0;
            foreach (FormPart p in bp.Parts) if (p.Role == role) n++;
            return n;
        }

        // ------------------------------------------------------------------ from the sport bike to the other two

        /// <summary>A straight rule from two places on the sport bike to two places on this bike.</summary>
        private struct Span
        {
            public readonly float Scale, Move;

            public Span(float a, float b, float toA, float toB)
            {
                Scale = (toB - toA) / (b - a);
                Move = toA - a * Scale;
            }

            public float At(float v) { return v * Scale + Move; }
        }

        private static void Box(List<FusedPiece> to, string part, float x, Span y, Span z)
        {
            to.Add(new FusedPiece(part, new Vector3(0f, y.Move, z.Move), new Vector3(x, y.Scale, z.Scale)));
        }

        /// <summary>Heights over the fairing: from the lower edge of the nose to the top of the hull behind the screen.</summary>
        private static Span Cowl(FusionFrame f)
        {
            float bottom, top, half;
            f.HullAt(f.BarZ + 0.24f, out bottom, out top, out half);
            return new Span(0.46f, 0.90f, f.NoseBottom, top);
        }

        /// <summary>Width of the fairing beside the sport bike's.</summary>
        private static float Broad(FusionFrame f)
        {
            float bottom, top, half;
            f.HullAt(f.BarZ + 0.24f, out bottom, out top, out half);
            return (half + 0.05f) / 0.242f;
        }

        /// <summary>Where a piece beside the fairing may begin: low ones ahead of the legs, high ones ahead of the arms.</summary>
        private static float Behind(FusionFrame f, float highest, float legs)
        {
            return highest > f.SeatY - 0.055f ? Mathf.Max(legs, f.BarZ + 0.186f) : legs;
        }

        private static float Tail(FusionFrame f, float z)
        {
            float bottom, top, half;
            f.HullAt(z, out bottom, out top, out half);
            return f.TopBox && z < f.TailZ + 0.25f ? Mathf.Max(top, f.TailStackTop) : top;
        }
    }
}
