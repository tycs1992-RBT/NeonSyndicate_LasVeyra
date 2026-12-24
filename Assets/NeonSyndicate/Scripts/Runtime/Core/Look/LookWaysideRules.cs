using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4 wayside: the plain rules of the small street things of the crystal kingdom (toll stones, spring heads,
    /// crier's stands, letter pillars, baskets, bins, warding posts, casks, calling stones, banker's niches, apothecary
    /// cabinets, market barrows, signal lanterns). Which part a thing is drawn with, how big its old solid box is, where
    /// the arm of a signal runs and where the brass of a landing rose lies. No engine calls, so it is tested offline.
    /// </summary>
    public static class LookWaysideRules
    {
        /// <summary>Every kind comes in this many shapes (part names end in _a and _b).</summary>
        public const int Looks = 2;
        /// <summary>The lantern of a signal is drawn this much larger than it was modelled, so its three stones read from 40 m.</summary>
        public const float LanternScale = 1.3f;
        /// <summary>How far the hook of the lantern stands above its middle (in the model, before scaling).</summary>
        public const float LanternHook = 1.05f;
        /// <summary>How far the middle of the lantern hangs below the top of the post (the old place of the signal head).</summary>
        public const float LanternDrop = 0.9f;

        /// <summary>The kinds, in the order the debug row shows them: eight breakable things, then four places.</summary>
        public static readonly string[] Kinds = { "meter", "hydrant", "crier", "letter", "basket", "bin", "ward", "barrel", "calling", "banker", "apothecary", "barrow" };

        /// <summary>The name of the kit kind of a breakable street thing, or null when this pass does not draw it.</summary>
        public static string Kind(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.ParkingMeter: return "meter";
                case PropKind.Hydrant: return "hydrant";
                case PropKind.NewsBox: return "crier";
                case PropKind.Mailbox: return "letter";
                case PropKind.TrashCan: return "basket";
                case PropKind.Dumpster: return "bin";
                case PropKind.Cone: return "ward";
                case PropKind.Barrel: return "barrel";
                default: return null;
            }
        }

        /// <summary>The name of the kit kind of a point of interest on the pavement, or null for every other place.</summary>
        public static string Kind(PoiType type)
        {
            switch (type)
            {
                case PoiType.Payphone: return "calling";
                case PoiType.ATM: return "banker";
                case PoiType.Vending: return "apothecary";
                case PoiType.FoodCart: return "barrow";
                default: return null;
            }
        }

        /// <summary>The part file of a kind in one of its shapes: even numbers take shape a, odd numbers shape b.</summary>
        public static string Part(string kind, int variant) { return "way_" + kind + ((variant & 1) == 0 ? "_a" : "_b"); }

        /// <summary>Stone and wood come pale (0) or dark and rose (1); the second bit of the number decides, so both shapes come in both.</summary>
        public static int Tone(int variant) { return (variant >> 1) & 1; }

        /// <summary>The solid box of a breakable thing, exactly as it always was: the new bodies are modelled to fill it.</summary>
        public static Vector3 Box(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Hydrant: return new Vector3(0.4f, 0.85f, 0.4f);
                case PropKind.TrashCan: return new Vector3(0.6f, 1f, 0.6f);
                case PropKind.NewsBox: return new Vector3(0.5f, 1.1f, 0.45f);
                case PropKind.Mailbox: return new Vector3(0.55f, 1.2f, 0.5f);
                case PropKind.ParkingMeter: return new Vector3(0.25f, 1.45f, 0.25f);
                case PropKind.Barrel: return new Vector3(0.6f, 1f, 0.6f);
                case PropKind.Dumpster: return new Vector3(2f, 1.5f, 1.2f);
                default: return new Vector3(0.35f, 0.7f, 0.35f);
            }
        }

        /// <summary>The crystal style of the land's family, as the kit names it.</summary>
        public static string Style(WarFamily family)
        {
            switch (family)
            {
                case WarFamily.Ember: return "ember";
                case WarFamily.Storm: return "storm";
                case WarFamily.Void: return "void";
                default: return "glass";
            }
        }

        /// <summary>How high the arm of a signal ends above the ground: exactly where the hook of the hanging lantern is.</summary>
        public static float ArmEnd(float poleHeight) { return poleHeight - LanternDrop + LanternHook * LanternScale; }

        /// <summary>
        /// A point of the curved arm of a signal, t from 0 (at the post) to 1 (over the road): x is the way along the arm,
        /// y the height. The arm leaves the post below its top, swells upward and comes down to the hook.
        /// </summary>
        public static Vector2 Arm(float t, float armLength, float poleHeight)
        {
            float start = poleHeight - 0.3f;
            return new Vector2(armLength * t, start + (ArmEnd(poleHeight) - start) * t + 0.55f * Mathf.Sin(Mathf.PI * t));
        }

        /// <summary>
        /// The brass of a landing rose inside a circle of radius 1 around (0, 0): a rim, a hub ring, four long and four
        /// short points and a boss. Three corners per triangle, x and z, every triangle turned so that it looks up.
        /// </summary>
        public static List<Vector2> Rose()
        {
            List<Vector2> t = new List<Vector2>(360);
            Ring(t, 0.93f, 1f, 32);
            Ring(t, 0.30f, 0.345f, 24);
            for (int i = 0; i < 8; i++)
            {
                bool main = i % 2 == 0;
                float a = i * Mathf.PI / 4f, half = (main ? 13f : 10f) * Mathf.Deg2Rad;
                Add(t, At(main ? 0.90f : 0.62f, a), At(0.345f, a - half), At(0.345f, a + half));
            }
            for (int i = 0; i < 8; i++) Add(t, Vector2.zero, At(0.11f, i * Mathf.PI / 4f), At(0.11f, (i + 1) * Mathf.PI / 4f));
            return t;
        }

        /// <summary>The light on the ground under a marker inside a circle of radius 1: a thin ring and twelve ticks, four of them long.</summary>
        public static List<Vector2> MarkRing()
        {
            List<Vector2> t = new List<Vector2>(330);
            Ring(t, 0.94f, 1f, 40);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f, half = 1.6f * Mathf.Deg2Rad, from = i % 3 == 0 ? 0.66f : 0.80f;
                Add(t, At(from, a - half), At(0.90f, a - half), At(0.90f, a + half));
                Add(t, At(from, a - half), At(0.90f, a + half), At(from, a + half));
            }
            return t;
        }

        private static Vector2 At(float r, float angle) { return new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r); }

        private static void Ring(List<Vector2> t, float inner, float outer, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                float a = i * 2f * Mathf.PI / steps, b = (i + 1) * 2f * Mathf.PI / steps;
                Add(t, At(inner, a), At(outer, a), At(outer, b));
                Add(t, At(inner, a), At(outer, b), At(inner, b));
            }
        }

        /// <summary>Adds a flat triangle so that it looks up (clockwise when seen from above with x to the right and z away).</summary>
        private static void Add(List<Vector2> t, Vector2 a, Vector2 b, Vector2 c)
        {
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            t.Add(a);
            if (area > 0f) { t.Add(c); t.Add(b); }
            else { t.Add(b); t.Add(c); }
        }

        /// <summary>
        /// How large a hanging marker stone is drawn for a camera this far away: nothing nearer than 2 m, full size from
        /// 4 m, and from 30 m it grows with the distance up to four times, so it is still known at 120 m.
        /// </summary>
        public static float MarkSize(float cameraDistance)
        {
            float near = Mathf.Clamp01((cameraDistance - 2f) / 2f);
            near = near * near * (3f - 2f * near);
            return near * Mathf.Clamp(cameraDistance / 30f, 1f, 4f);
        }
    }
}
