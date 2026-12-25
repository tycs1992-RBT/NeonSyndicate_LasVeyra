using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The parts of a person that clothes have to cover all round. A child is only drawn when every one of them is covered.</summary>
    [Flags]
    public enum KidCover
    {
        None = 0, Chest = 1, Belly = 2, Hips = 4, UpperArms = 8, LowerArms = 16, Thighs = 32, Shins = 64, Feet = 128,
        All = 255
    }

    /// <summary>One of the children that were made: the file name, girl or boy, the age in years and the rig size it was sewn for.</summary>
    public sealed class KidLook
    {
        /// <summary>The name in the files kids_(name).bytes and face_kids_(name).jpg.</summary>
        public readonly string Name;
        /// <summary>True for a girl.</summary>
        public readonly bool Girl;
        /// <summary>About how old the child is.</summary>
        public readonly int Years;
        /// <summary>The size of the rig (Appearance.Height) at which the child was made.</summary>
        public readonly float Rig;

        /// <summary>The one person who looks like this (the DisplayName), or null for a look that every child of the town may have.</summary>
        public readonly string Person;

        /// <summary>One row of the table in LookKidsRules.</summary>
        public KidLook(string name, bool girl, int years, float rig, string person = null)
        {
            Person = person;
            Name = name;
            Girl = girl;
            Years = years;
            Rig = rig;
        }
    }

    /// <summary>
    /// Look Revamp children, the rules without the engine: which of the four children a person is, who is Luma, how a child is fitted to
    /// the rig, which dyes it may wear, when the light version is drawn, how large it may be and what its clothes have to cover.
    /// </summary>
    public static class LookKidsRules
    {
        /// <summary>The arms were this many degrees away from the body when the clothes were sewn (kidtailor.py, SPREAD).</summary>
        public const float ArmSpread = 28f;
        /// <summary>A part of the body counts as covered when this share of all looks from inside it ends on cloth (the rest is for rounding at edges).</summary>
        public const float Closed = 0.985f;
        /// <summary>From this height on a child is the older one of the two.</summary>
        public const float OlderFrom = 0.72f;
        /// <summary>The most points a dressed child may have close by and far away.</summary>
        public const int NearPoints = 9000, FarPoints = 3500;
        /// <summary>Beyond Far metres the light version is drawn; it changes back at Near, so it never flickers.</summary>
        public const float Far = 13f, Near = 11.5f;
        /// <summary>How many sets of dyes every child has, and how many shades of skin and hair.</summary>
        public const int Sets = 3, Shades = 3;

        /// <summary>A person of this size or smaller who is no child by age waits for its name before it gets a body (Luma is 0.72).</summary>
        public const float NamedUpTo = 0.8f;

        /// <summary>The children of the town.</summary>
        public static readonly KidLook[] Looks =
        {
            new KidLook("wren", true, 6, 0.68f), new KidLook("tam", false, 6, 0.68f), new KidLook("isa", true, 11, 0.75f), new KidLook("bram", false, 11, 0.75f)
        };

        /// <summary>Luma, Malik's daughter. She is known by her name alone, and nobody else ever looks like her.</summary>
        public static readonly KidLook Luma = new KidLook("luma", true, 9, 0.72f, "Luma");

        /// <summary>Everyone there are files for: the children of the town and Luma.</summary>
        public static readonly KidLook[] Everyone = { Looks[0], Looks[1], Looks[2], Looks[3], Luma };

        /// <summary>The kinds of cloth in the order of the dye rows below. Leather, metal and linen are the same on everyone.</summary>
        private static readonly string[] Dyed = { "denim", "cloth", "cloth2", "scarf", "vest", "coat", "crystal" };
        private static readonly string[] Plain = { "leather", "leather2", "linen", "metal" };
        private static readonly Vector3[] PlainDyes = { V(0.40f, 0.28f, 0.18f), V(0.25f, 0.18f, 0.13f), V(0.72f, 0.66f, 0.56f), V(0.66f, 0.55f, 0.36f) };

        // Plant dyes: moss, madder, woad, ochre, walnut. One row per set, one column per kind of cloth in Dyed. The first set of a child
        // is the one in its preview picture.
        private static readonly Vector3[][] Wren =
        {
            new[] { V(0.36f, 0.31f, 0.27f), V(0.36f, 0.42f, 0.33f), V(0.58f, 0.49f, 0.35f), V(0.53f, 0.30f, 0.25f), V(0.36f, 0.42f, 0.33f), V(0.36f, 0.31f, 0.27f), V(0.40f, 0.80f, 0.92f) },
            new[] { V(0.31f, 0.29f, 0.30f), V(0.46f, 0.29f, 0.26f), V(0.58f, 0.51f, 0.40f), V(0.33f, 0.40f, 0.46f), V(0.46f, 0.29f, 0.26f), V(0.31f, 0.29f, 0.30f), V(0.95f, 0.70f, 0.40f) },
            new[] { V(0.33f, 0.28f, 0.23f), V(0.34f, 0.38f, 0.45f), V(0.55f, 0.44f, 0.31f), V(0.56f, 0.45f, 0.27f), V(0.34f, 0.38f, 0.45f), V(0.33f, 0.28f, 0.23f), V(0.62f, 0.90f, 0.66f) }
        };
        private static readonly Vector3[][] Tam =
        {
            new[] { V(0.33f, 0.30f, 0.29f), V(0.35f, 0.39f, 0.43f), V(0.55f, 0.47f, 0.35f), V(0.58f, 0.41f, 0.24f), V(0.35f, 0.39f, 0.43f), V(0.40f, 0.33f, 0.27f), V(0.95f, 0.66f, 0.34f) },
            new[] { V(0.29f, 0.28f, 0.30f), V(0.45f, 0.36f, 0.25f), V(0.33f, 0.36f, 0.30f), V(0.50f, 0.28f, 0.23f), V(0.45f, 0.36f, 0.25f), V(0.31f, 0.33f, 0.36f), V(0.40f, 0.80f, 0.92f) },
            new[] { V(0.35f, 0.30f, 0.25f), V(0.36f, 0.41f, 0.32f), V(0.52f, 0.44f, 0.34f), V(0.35f, 0.40f, 0.46f), V(0.36f, 0.41f, 0.32f), V(0.44f, 0.35f, 0.25f), V(0.80f, 0.62f, 0.94f) }
        };
        private static readonly Vector3[][] Isa =
        {
            new[] { V(0.31f, 0.29f, 0.30f), V(0.50f, 0.34f, 0.23f), V(0.64f, 0.57f, 0.44f), V(0.28f, 0.40f, 0.43f), V(0.50f, 0.34f, 0.23f), V(0.31f, 0.29f, 0.30f), V(0.66f, 0.56f, 0.94f) },
            new[] { V(0.33f, 0.29f, 0.26f), V(0.32f, 0.39f, 0.42f), V(0.62f, 0.54f, 0.42f), V(0.54f, 0.34f, 0.24f), V(0.32f, 0.39f, 0.42f), V(0.33f, 0.29f, 0.26f), V(0.95f, 0.70f, 0.40f) },
            new[] { V(0.29f, 0.28f, 0.31f), V(0.44f, 0.30f, 0.35f), V(0.60f, 0.55f, 0.45f), V(0.40f, 0.43f, 0.31f), V(0.44f, 0.30f, 0.35f), V(0.29f, 0.28f, 0.31f), V(0.45f, 0.86f, 0.80f) }
        };
        private static readonly Vector3[][] Bram =
        {
            new[] { V(0.37f, 0.34f, 0.29f), V(0.34f, 0.37f, 0.29f), V(0.55f, 0.47f, 0.35f), V(0.50f, 0.28f, 0.22f), V(0.34f, 0.37f, 0.29f), V(0.37f, 0.31f, 0.25f), V(0.42f, 0.84f, 0.70f) },
            new[] { V(0.31f, 0.31f, 0.34f), V(0.40f, 0.31f, 0.23f), V(0.53f, 0.46f, 0.36f), V(0.34f, 0.42f, 0.46f), V(0.40f, 0.31f, 0.23f), V(0.31f, 0.28f, 0.26f), V(0.95f, 0.66f, 0.34f) },
            new[] { V(0.36f, 0.31f, 0.25f), V(0.32f, 0.36f, 0.42f), V(0.55f, 0.48f, 0.37f), V(0.56f, 0.45f, 0.27f), V(0.32f, 0.36f, 0.42f), V(0.40f, 0.33f, 0.25f), V(0.66f, 0.56f, 0.94f) }
        };

        // A dark blue travel coat over a warm red tunic, and the blue of her father's neck cloth. She always wears the same.
        private static readonly Vector3[][] LumaRow =
        {
            new[] { V(0.33f, 0.29f, 0.26f), V(0.50f, 0.25f, 0.20f), V(0.60f, 0.53f, 0.41f), V(0.17f, 0.35f, 0.55f), V(0.50f, 0.25f, 0.20f), V(0.17f, 0.22f, 0.33f), V(0.28f, 0.86f, 0.80f) }
        };

        private static Vector3 V(float r, float g, float b) { return new Vector3(r, g, b); }

        /// <summary>By how many degrees a bone was turned round the forward axis while sewing: the arms stood away from the body.</summary>
        public static float Turn(int bone)
        {
            if (bone >= RigLayout.UpperArmL && bone <= RigLayout.HandL) return -ArmSpread;
            return bone >= RigLayout.UpperArmR && bone <= RigLayout.HandR ? ArmSpread : 0f;
        }

        /// <summary>The look that belongs to a person of exactly this name, or null for everyone else.</summary>
        public static KidLook Named(string person) { return string.Equals(person, Luma.Person, StringComparison.Ordinal) ? Luma : null; }

        /// <summary>Which child of the town a person of this sex and height is. Never Luma.</summary>
        public static KidLook For(bool girl, float height)
        {
            bool older = height >= OlderFrom;
            for (int i = 0; i < Looks.Length; i++) if (Looks[i].Girl == girl && Looks[i].Years > 8 == older) return Looks[i];
            return Looks[0];
        }

        /// <summary>
        /// Which child of the town this one person is. Two of five wear the look of the other age, drawn to their own size, so brothers and
        /// playmates are not twins. The same person always gets the same look. Never Luma.
        /// </summary>
        public static KidLook For(bool girl, float height, int seed)
        {
            KidLook own = For(girl, height);
            if (Mix(seed ^ 0x2F6E1) % 5 >= 2) return own;
            for (int i = 0; i < Looks.Length; i++) if (Looks[i].Girl == girl && Looks[i] != own) return Looks[i];
            return own;
        }

        /// <summary>How much larger or smaller than its pattern the child is drawn, so hands, knees and feet sit exactly on the bones of the rig.</summary>
        public static float Fit(KidLook look, float rigScale) { return look == null || rigScale <= 0f ? 1f : Mathf.Clamp(rigScale / look.Rig, 0.8f, 1.25f); }

        /// <summary>A number that stays the same for one person, from the numbers of its look (the same sum as for the grown-ups).</summary>
        public static int Seed(int shirt, int shirtRow, int pants, int hair, int skin) { return ((((shirt * 31 + shirtRow) * 37 + pants) * 41 + hair) * 43 + skin) & 0xFFFFFF; }

        /// <summary>The set of dyes for a seed.</summary>
        public static int SetOf(int seed) { return Mix(seed) % Sets; }

        /// <summary>The shade of skin and hair for a seed.</summary>
        public static int ShadeOf(int seed) { return Mix(seed) / 7 % Shades; }

        private static int Mix(int seed) { return (int)(((uint)seed * 2654435761u) >> 9); }

        /// <summary>The dye of one kind of cloth as a picture colour.</summary>
        public static Vector3 Dye(KidLook look, string slot, int set)
        {
            int plain = Array.IndexOf(Plain, slot);
            if (plain >= 0) return PlainDyes[plain];
            int kind = Array.IndexOf(Dyed, slot);
            Vector3[][] rows = look == null || look.Name == "wren" ? Wren : look.Name == "tam" ? Tam : look.Name == "isa" ? Isa : look == Luma ? LumaRow : Bram;
            return rows[Mathf.Clamp(set, 0, rows.Length - 1)][kind < 0 ? 1 : kind];
        }

        /// <summary>True for a kind of cloth that has a dye here.</summary>
        public static bool Knows(string slot) { return Array.IndexOf(Plain, slot) >= 0 || Array.IndexOf(Dyed, slot) >= 0; }

        /// <summary>0 = the full child, 1 = the light one, from the distance to the camera and what is drawn now.</summary>
        public static int Level(int now, float away) { return away > (now == 0 ? Far : Near) ? 1 : 0; }

        /// <summary>The height of the chin over the ground in metres, as kidhead.py places it.</summary>
        public static float Chin(KidLook look) { return 1.63f * look.Rig - 0.05f; }

        /// <summary>How many heads tall a child is: about six at the age of six, six and a half at eleven (a grown-up is seven and a half).</summary>
        public static float Heads(KidLook look, float crown) { return crown / Mathf.Max(0.01f, crown - Chin(look)); }

        // ---------------------------------------------------------------- what the clothes cover

        /// <summary>One stretch of the body to look at: from one joint to another, between two shares of the way.</summary>
        private struct Zone
        {
            public KidCover Part;
            public int A, B;
            public float From, To;
            public Zone(KidCover part, int a, int b, float from, float to) { Part = part; A = a; B = b; From = from; To = to; }
        }

        private static readonly Zone[] Zones =
        {
            new Zone(KidCover.Chest, RigLayout.Chest, RigLayout.Neck, 0f, 0.55f), new Zone(KidCover.Belly, RigLayout.Hips, RigLayout.Chest, 0.2f, 1f),
            new Zone(KidCover.Hips, RigLayout.Hips, RigLayout.ThighL, 0f, 1f), new Zone(KidCover.Hips, RigLayout.Hips, RigLayout.ThighR, 0f, 1f),
            new Zone(KidCover.UpperArms, RigLayout.UpperArmL, RigLayout.ForearmL, 0.1f, 1f), new Zone(KidCover.UpperArms, RigLayout.UpperArmR, RigLayout.ForearmR, 0.1f, 1f),
            new Zone(KidCover.LowerArms, RigLayout.ForearmL, RigLayout.HandL, 0f, 0.8f), new Zone(KidCover.LowerArms, RigLayout.ForearmR, RigLayout.HandR, 0f, 0.8f),
            new Zone(KidCover.Thighs, RigLayout.ThighL, RigLayout.ShinL, 0.1f, 1f), new Zone(KidCover.Thighs, RigLayout.ThighR, RigLayout.ShinR, 0.1f, 1f),
            new Zone(KidCover.Shins, RigLayout.ShinL, RigLayout.FootL, 0f, 0.95f), new Zone(KidCover.Shins, RigLayout.ShinR, RigLayout.FootR, 0f, 0.95f)
        };

        /// <summary>
        /// Looks from inside every part of the body to all sides and tells which parts are closed in cloth. joints: the 17 joints as sewn;
        /// triangles: three numbers per triangle, only the cloth. share: how many of the looks have to end on cloth (1 = all).
        /// </summary>
        public static KidCover Covered(Vector3[] points, int[] triangles, Vector3[] joints, float share)
        {
            KidCover found = KidCover.All;
            for (int z = 0; z < Zones.Length; z++)
            {
                Vector3 a = joints[Zones[z].A], b = joints[Zones[z].B];
                if (Hit(points, triangles, Vector3.LerpUnclamped(a, b, Zones[z].From), Vector3.LerpUnclamped(a, b, Zones[z].To), 6) < share) found &= ~Zones[z].Part;
            }
            for (int side = 0; side < 2; side++)
            {
                // A foot: from under the ankle forward to the ball of the foot.
                Vector3 ankle = joints[side == 0 ? RigLayout.FootL : RigLayout.FootR];
                if (Hit(points, triangles, ankle + new Vector3(0f, 0.012f, 0f), ankle + new Vector3(0f, -0.004f, ankle.y * 2.2f), 5) < share) found &= ~KidCover.Feet;
            }
            return found;
        }

        /// <summary>The share of all looks from a line outwards (24 around at each of the steps) that end on a triangle.</summary>
        private static float Hit(Vector3[] points, int[] triangles, Vector3 from, Vector3 to, int steps)
        {
            Vector3 along = (to - from).normalized, u = Vector3.Cross(along, Mathf.Abs(along.y) < 0.8f ? Vector3.up : Vector3.forward).normalized, v = Vector3.Cross(along, u);
            int hits = 0, all = 0;
            for (int s = 0; s < steps; s++)
            {
                Vector3 o = Vector3.LerpUnclamped(from, to, steps > 1 ? s / (float)(steps - 1) : 0.5f);
                for (int k = 0; k < 24; k++)
                {
                    float angle = (k + 0.5f * (s & 1)) * Mathf.PI / 12f;
                    all++;
                    if (Hits(points, triangles, o, u * Mathf.Cos(angle) + v * Mathf.Sin(angle), 0.6f)) hits++;
                }
            }
            return hits / (float)Mathf.Max(1, all);
        }

        private static bool Hits(Vector3[] p, int[] t, Vector3 o, Vector3 d, float reach)
        {
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = p[t[i]], e1 = p[t[i + 1]] - a, e2 = p[t[i + 2]] - a, q = Vector3.Cross(d, e2);
                float det = Vector3.Dot(e1, q);
                if (det > -1e-10f && det < 1e-10f) continue;
                Vector3 s = o - a;
                float x = Vector3.Dot(s, q) / det;
                if (x < -1e-4f || x > 1.0001f) continue;
                Vector3 r = Vector3.Cross(s, e1);
                float y = Vector3.Dot(d, r) / det;
                if (y < -1e-4f || x + y > 1.0001f) continue;
                float far = Vector3.Dot(e2, r) / det;
                if (far > 0f && far <= reach) return true;
            }
            return false;
        }
    }
}
