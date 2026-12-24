using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One body of the machine wave: which kit file it wears, on which bones, and what it does to the body below.</summary>
    public sealed class MachineBody
    {
        /// <summary>The species id, the kit file, and the family of its crystal ("ember", "storm", "glass"; "pane" is plain glass).</summary>
        public string Species, File, Clear;
        /// <summary>The bone of every bone number in the file (tools/look/blender/kit_machines.py holds the same list).</summary>
        public string[] Bones;
        /// <summary>Two bones whose distance tells how big this body is, and that distance on the body the file was made for.</summary>
        public string From, To;
        public float Span;
        /// <summary>True for the two machines: the suit is the whole body, the old one is no longer drawn.</summary>
        public bool Whole;
        /// <summary>The colour of its lamps and coals, and how strong they burn.</summary>
        public Color Light;
        public float Power;
    }

    /// <summary>
    /// The rules of the machine bodies and the plated beasts (engine free, tested by LookMachineTests): the table of bodies, the paint
    /// of a corner, what the number in a corner means, and when the thin level is drawn.
    /// </summary>
    public static class LookMachineRules
    {
        /// <summary>From this distance on the thin level is drawn; it switches back a little nearer so it does not flicker.</summary>
        public const float FarAt = 25f, Slack = 2f;

        private static readonly string[] Person =
        {
            "Hips", "Spine", "Chest", "Neck", "Head", "UpperArm.L", "Forearm.L", "Hand.L", "UpperArm.R", "Forearm.R", "Hand.R",
            "Thigh.L", "Shin.L", "Foot.L", "Thigh.R", "Shin.R", "Foot.R"
        };

        private static readonly MachineBody[] Table =
        {
            new MachineBody
            {
                Species = "extraction_sentinel", File = "machine_sentinel", Clear = "ember", Bones = Person, From = "Hips", To = "Head", Span = 0.8807f,
                Whole = true, Light = new Color(1f, 0.42f, 0.07f), Power = 2.4f
            },
            new MachineBody
            {
                Species = "repair_construct", File = "machine_construct", Clear = "pane", From = "Spine", To = "Pelvis", Span = 0.5199f,
                Whole = true, Light = new Color(0.08f, 0.85f, 0.80f), Power = 2.2f,
                Bones = new[]
                {
                    "Spine", "Chest", "Head", "Tail1", "Pelvis", "ForeUpper.L", "ForeLower.L", "ForeFoot.L", "ForeUpper.R", "ForeLower.R", "ForeFoot.R",
                    "HindUpper.L", "HindLower.L", "HindFoot.L", "HindUpper.R", "HindLower.R", "HindFoot.R"
                }
            },
            new MachineBody
            {
                Species = "ash_burrower", File = "beast2_ash_burrower", Clear = "ember", From = "Chest", To = "Pelvis", Span = 0.7999f,
                Light = new Color(1f, 0.35f, 0.05f), Power = 2.2f,
                Bones = new[] { "Chest", "Spine", "Pelvis", "Tail1", "Head", "ForeFoot.L", "ForeFoot.R", "ForeUpper.L", "ForeUpper.R", "HindUpper.L", "HindUpper.R" }
            },
            new MachineBody
            {
                Species = "glasswing_ambusher", File = "beast2_glasswing_ambusher", Clear = "glass", From = "Chest", To = "Pelvis", Span = 0.6442f,
                Light = new Color(0.35f, 0.75f, 1f), Power = 2.0f,
                Bones = new[]
                {
                    "Chest", "Spine", "Pelvis", "Head", "Tail2", "Tail4", "Tail6", "Tail8", "WingArm.L", "WingFore.L", "WingHand.L", "WingArm.R", "WingFore.R", "WingHand.R"
                }
            },
            new MachineBody
            {
                Species = "furnace_caster", File = "beast2_furnace_caster", Clear = "ember", From = "Chest", To = "Pelvis", Span = 0.7956f,
                Light = new Color(1f, 0.40f, 0.06f), Power = 2.2f,
                Bones = new[]
                {
                    "Chest", "Spine", "Pelvis", "Head", "Jaw", "ForeUpper.L", "ForeLower.L", "ForeUpper.R", "ForeLower.R", "HindUpper.L", "HindLower.L", "HindUpper.R", "HindLower.R"
                }
            }
        };

        /// <summary>How many bodies the wave has.</summary>
        public static int Count { get { return Table.Length; } }

        /// <summary>A body by its place in the table.</summary>
        public static MachineBody At(int i) { return i >= 0 && i < Table.Length ? Table[i] : null; }

        /// <summary>The body of a species, or null when the wave does not dress it.</summary>
        public static MachineBody Of(string species)
        {
            for (int i = 0; species != null && i < Table.Length; i++) if (Table[i].Species == species) return Table[i];
            return null;
        }

        /// <summary>The bone number in the blue of a corner (0 to 31).</summary>
        public static int Bone(int blue) { return (blue & 255) >> 3; }

        /// <summary>The group in the blue of a corner: 0 stays for ever, 1 and 2 fall off with the first and second breakable part.</summary>
        public static int Group(int blue) { return blue & 7; }

        /// <summary>True when a piece of this group is gone: broken says which parts of the species are broken (bit 0 the first part).</summary>
        public static bool Gone(int group, int broken) { return group > 0 && (broken & (1 << (group - 1))) != 0; }

        /// <summary>How much bigger than the body of the file this body is (limited, so a wrong bone cannot blow the suit up).</summary>
        public static float Grow(float span, float reference)
        {
            if (reference < 0.0001f || span < 0.0001f) return 1f;
            float k = span / reference;
            return k < 0.5f ? 0.5f : k > 2.5f ? 2.5f : k;
        }

        /// <summary>True when the thin level is to be drawn at this distance (far is what is drawn now).</summary>
        public static bool Far(bool far, float distance) { return far ? distance > FarAt - Slack : distance > FarAt + Slack; }

        /// <summary>0 solid surface, 1 light (lamps and coals), 2 clear (crystal and glass).</summary>
        public static int Kind(string slot)
        {
            return slot == "coals" || slot == "lamp" ? 1 : slot == "crystal" || slot == "glass" ? 2 : 0;
        }

        /// <summary>The colour of a painted surface as the eye sees it (not yet shaded).</summary>
        public static Color Tone(string slot)
        {
            switch (slot)
            {
                case "iron": return new Color(0.115f, 0.115f, 0.125f);
                case "brass": return new Color(0.56f, 0.39f, 0.17f);
                case "enamel": return new Color(0.88f, 0.66f, 0.10f);
                case "leather": return new Color(0.25f, 0.15f, 0.09f);
                case "soot": return new Color(0.045f, 0.045f, 0.045f);
                case "moss": return new Color(0.20f, 0.27f, 0.08f);
                case "slag": return new Color(0.10f, 0.085f, 0.08f);
                case "ash": return new Color(0.50f, 0.48f, 0.46f);
                case "horn": return new Color(0.16f, 0.13f, 0.11f);
                case "chitin": return new Color(0.07f, 0.08f, 0.10f);
                default: return new Color(0.5f, 0.5f, 0.5f);
            }
        }

        private static float Step(float a, float b, float x)
        {
            float t = (x - a) / (b - a);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }

        private static float Linear(float c) { return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f); }

        /// <summary>
        /// The colour a corner gets in the game (as the shader multiplies it): metal is bare and bright on its edges, enamel is chipped
        /// down to the primer there, soot lies in the creases and moss where a crease looks up. shade and wear are the baked numbers of the
        /// corner (0 to 1), up is how far its face looks to the sky (-1 to 1).
        /// </summary>
        public static Color Paint(string slot, float shade, float wear, float up)
        {
            Color c = Tone(slot);
            float edge = Step(0.80f, 0.98f, wear), crease = 1f - Step(0.15f, 0.55f, shade);
            if (slot == "iron" || slot == "brass" || slot == "horn" || slot == "chitin" || slot == "slag") c *= 1f + 0.25f * edge;
            else if (slot == "enamel") c = Color.Lerp(c, new Color(0.19f, 0.16f, 0.14f), edge * 0.35f);
            else if (slot == "ash") c *= 1f - 0.25f * edge;
            if (slot != "moss")
            {
                c = Color.Lerp(c, new Color(0.045f, 0.042f, 0.04f), crease * 0.72f);
                if (slot == "iron" || slot == "brass" || slot == "enamel") c = Color.Lerp(c, new Color(0.17f, 0.23f, 0.07f), crease * (up < 0f ? 0f : up > 1f ? 1f : up) * 0.55f);
            }
            float k = 0.62f + 0.38f * shade;
            return new Color(Linear(Mathf.Clamp01(c.r * k)), Linear(Mathf.Clamp01(c.g * k)), Linear(Mathf.Clamp01(c.b * k)), 1f);
        }
    }
}
