using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a piece of an arm weapon hangs on.</summary>
    public enum ArmBone
    {
        /// <summary>The forearm of the arm that carries the weapon.</summary>
        Forearm,
        /// <summary>Its hand.</summary>
        Hand,
        /// <summary>The stand in front of him that holds the shield upright.</summary>
        Stand,
        /// <summary>The upper arm of that arm (the shoulder at 0, the elbow down the arm).</summary>
        UpperArm
    }

    /// <summary>One moving piece of an arm weapon: its file, where it hangs and when it grows.</summary>
    public struct ArmPiece
    {
        /// <summary>File name in Resources/Look/Kit.</summary>
        public string Part;
        /// <summary>What it hangs on.</summary>
        public ArmBone Bone;
        /// <summary>The point there it grows out of (metres on a body of normal size).</summary>
        public Vector3 At;
        /// <summary>Start and end of its growth inside the growth of the whole arm (0 to 1).</summary>
        public float From, To;
        /// <summary>Grows along the arm first (blades and prisms) instead of evenly.</summary>
        public bool Long;
        /// <summary>Turns around the arm, in degrees per second.</summary>
        public float Spin;
        /// <summary>Where a loose part points (the part is drawn along +z). Zero leaves it as it was drawn.</summary>
        public Vector3 Aim;
    }

    /// <summary>
    /// Look Revamp: which Blender parts make up the four arm weapons and how they grow out of the bracer one after another.
    /// The points are the PIVOT table of tools/look/blender/arm_parts.py, turned into the axes of the game's bones: the arm
    /// points along -y, +x is the back of the right hand and +z the thumb.
    /// </summary>
    public static partial class LookArmRules
    {
        /// <summary>Forearm length the parts were made for, and the body scale that goes with it.</summary>
        public const float ArmLength = 0.268f, MadeFor = 1.03f;
        /// <summary>Where the ball of lightning hangs, measured from the elbow along the arm, and the tip of the Ember blade.</summary>
        public const float Muzzle = 0.50f, BladeTip = 0.96f;

        /// <summary>The pane that is thrown.</summary>
        public const string Disc = "arm_glass_disc";

        private static readonly ArmPiece[][] FirstFour =
        {
            new[]
            {
                On("arm_ember_roots", ArmLength * 0.55f, 0.050f, 0f, 0.50f, false, 0f),
                On("arm_ember_blade", ArmLength * 0.72f, 0.078f, 0.24f, 0.86f, true, 0f),
                On("arm_ember_shards", ArmLength * 0.60f, 0.050f, 0.48f, 1f, false, 0f)
            },
            new[]
            {
                On("arm_storm_roots", ArmLength * 0.55f, 0.050f, 0f, 0.50f, false, 0f),
                // F1: three long prongs around an open muzzle take the place of the first crown, which closed it.
                On("arm_storm_crown_b", ArmLength * 0.70f, 0f, 0.24f, 0.80f, true, 0f),
                On("arm_storm_prongs", ArmLength * 0.80f, 0f, 0.36f, 0.90f, true, 0f),
                On("arm_storm_ring", ArmLength + 0.16f, 0f, 0.52f, 1f, false, 70f)
            },
            new[]
            {
                On("arm_void_spikes", ArmLength * 0.60f, 0.030f, 0f, 0.60f, false, 0f),
                new ArmPiece { Part = "arm_void_fist", Bone = ArmBone.Hand, At = new Vector3(0f, -0.062f, 0f), From = 0.26f, To = 0.86f },
                new ArmPiece { Part = "arm_void_stones", Bone = ArmBone.Hand, At = new Vector3(0f, -0.062f, 0f), From = 0.50f, To = 1f, Spin = 55f }
            },
            new[]
            {
                On("arm_glass_grip", ArmLength * 0.50f, 0.050f, 0f, 0.60f, false, 0f),
                // F1: the kite pane on the forearm is there whenever the shield is worn; the petals below still open for the guard.
                On("arm_glass_kite", ArmLength * 0.55f, 0f, 0.20f, 0.80f, false, 0f),
                Pane("arm_glass_core", 0f, 0.50f),
                Pane("arm_glass_petal_0", 0.20f, 0.70f),
                Pane("arm_glass_petal_1", 0.26f, 0.76f),
                Pane("arm_glass_petal_2", 0.32f, 0.82f),
                Pane("arm_glass_petal_3", 0.38f, 0.88f),
                Pane("arm_glass_petal_4", 0.44f, 0.94f),
                Pane("arm_glass_petal_5", 0.50f, 1f),
                Pane("arm_glass_cracks", 0.60f, 1f)
            }
        };

        /// <summary>The pieces of one weapon.</summary>
        public static ArmPiece[] Pieces(ArmKind k) { return Table[(int)k % Table.Length]; }

        /// <summary>The shield is worn on the left arm, everything else on the right one.</summary>
        public static bool LeftArm(ArmKind k) { return k == ArmKind.Glass; }

        /// <summary>The size of a piece while the arm grows: blades and prisms shoot out along the arm, roots swell evenly.</summary>
        public static Vector3 Size(ArmPiece p, float growth)
        {
            float g = ArmRules.Piece(growth, p.From, p.To);
            if (g <= 0f) return Vector3.zero;
            float wide = p.Long ? Mathf.Clamp01(0.35f + g * 0.65f) : g;
            return new Vector3(wide, g, wide);
        }

        private static ArmPiece On(string part, float along, float above, float from, float to, bool isLong, float spin)
        {
            return new ArmPiece { Part = part, Bone = ArmBone.Forearm, At = new Vector3(above, -along, 0f), From = from, To = to, Long = isLong, Spin = spin };
        }

        private static ArmPiece Pane(string part, float from, float to)
        {
            return new ArmPiece { Part = part, Bone = ArmBone.Stand, From = from, To = to };
        }
    }
}
