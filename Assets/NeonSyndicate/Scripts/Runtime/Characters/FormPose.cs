using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Every place in a form's set of moves that may have a body movement of its own.</summary>
    public enum FormSlot
    {
        /// <summary>How he stands in a fight with this form on his arm.</summary>
        Rest,
        /// <summary>The light chain, hit by hit, and the extra hit that mastery opens.</summary>
        Light1, Light2, Light3, Light4, More,
        /// <summary>The heavy hit, and how he holds it while it charges.</summary>
        Heavy, Charge,
        /// <summary>The hit that throws them up, the dash attack, the hit in the air and the fall out of the air.</summary>
        Launch, Dash, Air, Plunge,
        /// <summary>The far move and the off hand special (the body only, the effect has its own code).</summary>
        Far, Special,
        /// <summary>The big end of a chain, the counter hit after a parry, and the hit out of a roll.</summary>
        Finish, Counter, Roll,
        /// <summary>The hand moves that have a row only in the row of the hands (FormPoseBook.Hands): palm blast of the right and of the left hand, volley, clap, beam, the grab and the throw, the slam after the uppercut.</summary>
        Palm, PalmLeft, Volley, Clap, Beam, Grab, Throw, Slam,
        Count
    }

    /// <summary>
    /// One key of a movement: body turn, lean, drop and step, and where the hands and the weapon are. Unit body height, right
    /// handed, facing +Z. The fields mean the same as in the pose solver's own keys. The solver mirrors a left hand by itself.
    /// </summary>
    public struct FormKey
    {
        /// <summary>Hips turn, chest turn against the hips and forward lean in degrees; how far the hips drop, step and slide back.</summary>
        public float Yaw, Twist, Pitch, Drop, Step, Back;
        /// <summary>Added half width of the feet.</summary>
        public float Wide;
        /// <summary>Weapon hand, its elbow's side, the way the weapon points and its edge; the other hand and its elbow's side.</summary>
        public Vector3 R, RPole, RBlade, REdge, L, LPole;
        /// <summary>A point halfway into the strike that the hand and the weapon pass, so a swing is an arc (with HasMid).</summary>
        public Vector3 RMid, RBladeMid;
        public bool HasL, HasMid;
        /// <summary>
        /// True when this key says how the hands are held (every key of the row of the hands and of the powers). A key that
        /// was written before the hands leaves it false and the solver chooses, whatever the fields below hold.
        /// </summary>
        public bool Shaped;
        /// <summary>The shape of the right and of the left hand; Count = no wish.</summary>
        public HandShape ShapeR, ShapeL;
        /// <summary>The way each palm faces and the way its fingers point (he faces +Z); zero = no wish, the wrist stays in line with the forearm.</summary>
        public Vector3 PalmR, PalmL, FingersR, FingersL;
    }

    /// <summary>One movement: wind-up, hit and end. Set is false when the form has none of its own for this slot.</summary>
    public struct FormMove
    {
        public bool Set;
        public FormKey Wind, Hit, End;
        /// <summary>The share of the wind-up the body has reached 0.08 seconds after the press (at least 0.35).</summary>
        public float Snap;
    }

    /// <summary>How a form bends every movement that has no row of its own.</summary>
    public struct FormStyle
    {
        /// <summary>Added half width of the feet, how deep he crouches, forward lean and hip turn in degrees, and the length of his steps (1 = as it is).</summary>
        public float Wide, Crouch, Lean, HipTurn, StepScale;
    }

    /// <summary>
    /// The body movements of the twelve gauntlet forms as tables, free of the engine. Each form fills its rows in a file of its
    /// own (FormPose.&lt;Form&gt;.cs). A form without a file keeps the shared movements. Times, reach and damage stay in
    /// <see cref="GauntletMoves"/>.
    /// </summary>
    public static partial class FormPoseBook
    {
        /// <summary>The number of the row of the bare hands, after the twelve forms (PoseInput.Form1 is this plus one).</summary>
        public const int Hands = GauntletRules.Forms;

        private static readonly FormMove[][] Rows = new FormMove[GauntletRules.Forms + 1][];
        private static readonly FormStyle[] Styles = new FormStyle[GauntletRules.Forms + 1];

        static FormPoseBook()
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                Rows[i] = new FormMove[(int)FormSlot.Count];
                Styles[i].StepScale = 1f;
            }
            Ember(Rows[(int)ArmKind.Ember], ref Styles[(int)ArmKind.Ember]);
            Storm(Rows[(int)ArmKind.Storm], ref Styles[(int)ArmKind.Storm]);
            Void(Rows[(int)ArmKind.Void], ref Styles[(int)ArmKind.Void]);
            Glass(Rows[(int)ArmKind.Glass], ref Styles[(int)ArmKind.Glass]);
            EmberClaws(Rows[(int)ArmKind.EmberClaws], ref Styles[(int)ArmKind.EmberClaws]);
            StormWhip(Rows[(int)ArmKind.StormWhip], ref Styles[(int)ArmKind.StormWhip]);
            VoidScythe(Rows[(int)ArmKind.VoidScythe], ref Styles[(int)ArmKind.VoidScythe]);
            GlassBow(Rows[(int)ArmKind.GlassBow], ref Styles[(int)ArmKind.GlassBow]);
            EmberMaul(Rows[(int)ArmKind.EmberMaul], ref Styles[(int)ArmKind.EmberMaul]);
            StormSpear(Rows[(int)ArmKind.StormSpear], ref Styles[(int)ArmKind.StormSpear]);
            VoidHook(Rows[(int)ArmKind.VoidHook], ref Styles[(int)ArmKind.VoidHook]);
            GlassFans(Rows[(int)ArmKind.GlassFans], ref Styles[(int)ArmKind.GlassFans]);
            HandRows(Rows[Hands], ref Styles[Hands]);
        }

        static partial void Ember(FormMove[] row, ref FormStyle s);
        static partial void Storm(FormMove[] row, ref FormStyle s);
        static partial void Void(FormMove[] row, ref FormStyle s);
        static partial void Glass(FormMove[] row, ref FormStyle s);
        static partial void EmberClaws(FormMove[] row, ref FormStyle s);
        static partial void StormWhip(FormMove[] row, ref FormStyle s);
        static partial void VoidScythe(FormMove[] row, ref FormStyle s);
        static partial void GlassBow(FormMove[] row, ref FormStyle s);
        static partial void EmberMaul(FormMove[] row, ref FormStyle s);
        static partial void StormSpear(FormMove[] row, ref FormStyle s);
        static partial void VoidHook(FormMove[] row, ref FormStyle s);
        static partial void GlassFans(FormMove[] row, ref FormStyle s);
        static partial void HandRows(FormMove[] row, ref FormStyle s);

        /// <summary>The movement of a form for one slot. Set is false when the shared movement stays (bent by <see cref="Style"/>).</summary>
        public static FormMove Get(ArmKind form, FormSlot slot)
        {
            int f = (int)form, s = (int)slot;
            return f < 0 || f >= Rows.Length || s < 0 || s >= (int)FormSlot.Count ? default(FormMove) : Rows[f][s];
        }

        /// <summary>How this form bends the shared movements.</summary>
        public static FormStyle Style(ArmKind form)
        {
            int f = (int)form;
            return f < 0 || f >= Styles.Length ? new FormStyle { StepScale = 1f } : Styles[f];
        }

        /// <summary>Which slot a move of the gauntlets fills. Count when it has none (a kick that opens a guard).</summary>
        public static FormSlot SlotOf(MeleeClass c, MeleeMove m)
        {
            if (m == null || !GauntletMoves.Is(c)) return FormSlot.Count;
            MeleeMove[] first = GauntletMoves.Lights(c, 1), all = GauntletMoves.Lights(c, GauntletRules.MasteryLevels);
            for (int i = 0; i < all.Length; i++)
                if (ReferenceEquals(all[i], m)) return i < first.Length && i < 4 ? (FormSlot)((int)FormSlot.Light1 + i) : FormSlot.More;
            if (ReferenceEquals(m, GauntletMoves.Heavy(c))) return FormSlot.Heavy;
            if (ReferenceEquals(m, GauntletMoves.Running(c))) return FormSlot.Dash;
            if (ReferenceEquals(m, GauntletMoves.RollAttack(c))) return FormSlot.Roll;
            if (ReferenceEquals(m, GauntletMoves.Riposte(c))) return FormSlot.Counter;
            if (ReferenceEquals(m, GauntletMoves.InAir(c, false))) return FormSlot.Air;
            if (ReferenceEquals(m, GauntletMoves.InAir(c, true))) return FormSlot.Plunge;
            MeleeMove[] ends = GauntletMoves.Enders(c);
            for (int i = 1; i < ends.Length; i++)
                if (ReferenceEquals(ends[i], m)) return i == 1 ? FormSlot.Launch : i == 2 ? FormSlot.Finish : FormSlot.Count;
            return FormSlot.Count;
        }
    }
}
