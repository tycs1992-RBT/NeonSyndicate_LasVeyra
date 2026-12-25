using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The place on his body a power leaves from.</summary>
    public enum PowerLeave
    {
        RightPalm, LeftPalm, RightFist, BothPalms, BothFists,
        /// <summary>The tips of the fingers of the right or of the left hand.</summary>
        Fingertips, LeftFingertips,
        /// <summary>The ground under the hand that touches it.</summary>
        Ground
    }

    /// <summary>The hands of one crystal power: its start, the moment it leaves, the times and where it leaves from.</summary>
    public struct PowerHandRow
    {
        /// <summary>The body and the hands when the cast begins, and at the moment the power leaves (shapes, palms and fingers are in the keys).</summary>
        public FormKey Start, Leave;
        /// <summary>Seconds from the press until it leaves (0.10 to 0.18), and seconds back to what he was doing.</summary>
        public float In, Out;
        public PowerLeave From;
    }

    /// <summary>
    /// The hands of the 17 crystal powers (places as in CrystalPowerRules), free of the engine. Every power has a hand shape and
    /// a gesture of its own; the animator plays it as a short layer over the upper body (HumanoidAnimator.CastPower).
    /// </summary>
    public static class PowerHands
    {
        public const int Count = CrystalPowerRules.Count;
        /// <summary>Seconds the leaving pose is held before he lets go of it.</summary>
        public const float Hold = 0.14f;

        // Filled once and never changed afterwards (a read only table, nothing to reset).
        private static readonly PowerHandRow[] Rows = FormPoseBook.PowerRows();

        /// <summary>The row of a power.</summary>
        public static PowerHandRow Row(int power)
        {
            return power >= 0 && power < Rows.Length ? Rows[power] : default(PowerHandRow);
        }

        /// <summary>Seconds the whole gesture lasts.</summary>
        public static float Total(int power)
        {
            PowerHandRow r = Row(power);
            return r.In + Hold + r.Out;
        }

        /// <summary>The share of the whole gesture at which the power leaves the hand (start the effect there).</summary>
        public static float LeaveAt(int power)
        {
            float total = Total(power);
            return total > 1e-4f ? Row(power).In / total : 0f;
        }

        /// <summary>
        /// The key at a share of the gesture (0 to 1 over Total) and how much of it the body shows: it is there after 40 percent
        /// of the way in, it moves from the start to the leaving pose, holds, and goes out softly. 0 at both ends, always.
        /// </summary>
        public static FormKey Key(int power, float phase, out float weight)
        {
            weight = 0f;
            if (power < 0 || power >= Rows.Length) return default(FormKey);
            PowerHandRow r = Rows[power];
            float t = Mathf.Clamp01(phase) * (r.In + Hold + r.Out);
            if (t < r.In)
            {
                float u = t / r.In, up = Mathf.Clamp01(u * 2.5f);
                weight = 1f - (1f - up) * (1f - up);
                float m = Mathf.Clamp01((u - 0.3f) / 0.7f);
                return FormPoseBook.MixHands(ref r.Start, ref r.Leave, 1f - (1f - m) * (1f - m));
            }
            if (t < r.In + Hold) { weight = 1f; return r.Leave; }
            float o = Mathf.Clamp01((t - r.In - Hold) / r.Out);
            weight = 1f - o * o * (3f - 2f * o);
            return r.Leave;
        }
    }

    public static partial class FormPoseBook
    {
        /// <summary>A key between two keys of the hands, with their shapes and palms.</summary>
        internal static FormKey MixHands(ref FormKey a, ref FormKey b, float t)
        {
            FormKey k = Mix(ref a, ref b, t);
            CarryHands(ref a, ref b, t, ref k);
            return k;
        }

        private static PowerHandRow Pw(float seconds, PowerLeave from, FormKey start, FormKey leave)
        {
            PowerHandRow r;
            r.Start = start; r.Leave = leave; r.In = Mathf.Clamp(seconds, 0.10f, 0.18f); r.Out = 0.25f; r.From = from;
            return r;
        }

        // An idle arm of a one handed power: low and wide of the hip, clear of the body.
        private static KB.Aim IdleR { get { return KB.A(0.55f, -0.8f, 0.15f, 0.8f); } }
        private static KB.Aim IdleL { get { return KB.A(-0.55f, -0.8f, 0.15f, 0.8f); } }

        internal static PowerHandRow[] PowerRows()
        {
            const HandShape Kn = HandShape.Knife, Po = HandShape.Point, Gr = HandShape.Grip, Re = HandShape.Relaxed;
            PowerHandRow[] p = new PowerHandRow[CrystalPowerRules.Count];
            Vector3 down = V3(0f, -1f, 0.1f);

            // Ember Chain: the right hand holds the lash at the left shoulder and whips it out to the right.
            p[CrystalPowerRules.EmberChain] = Pw(0.14f, PowerLeave.RightFist,
                Sh(KB.K(30f, 16f, 4f, 0.06f, 0.1f, 0.1f, 0f, KB.A(-0.7f, 0.35f, 0.5f, 0.62f, 0.4f, -0.4f, -0.8f), IdleL), Gr, Fi),
                Sh(KB.K(-26f, -14f, 8f, 0.08f, 0.2f, 0.1f, 0f, KB.A(0.85f, 0.1f, 0.6f, 1f), KB.A(-0.8f, -0.3f, -0.4f, 0.8f)), Gr, Fi));

            // Quartz Ward: both palms pushed out wide apart, the fingers up: he sets a wall.
            p[CrystalPowerRules.QuartzWard] = Pw(0.12f, PowerLeave.BothPalms,
                LP(RP(Sh(KB.K(0f, 0f, -4f, 0.06f, 0f, 0f, 0f, KB.A(0.8f, -0.1f, 0.2f, 0.5f), KB.A(-0.8f, -0.1f, 0.2f, 0.5f)), Pa, Pa), Push, Up), Push, Up),
                LP(RP(Sh(KB.K(0f, 0f, 8f, 0.10f, 0.15f, 0.1f, 0f, KB.A(0.6f, 0.15f, 0.85f, 0.95f), KB.A(-0.6f, 0.15f, 0.85f, 0.95f)), Pa, Pa), Push, Up), Push, Up));

            // Mirage Step: the left knife hand cuts across his face from right to left, like drawing a curtain.
            p[CrystalPowerRules.MirageStep] = Pw(0.10f, PowerLeave.LeftPalm,
                LP(Sh(KB.K(-16f, -8f, 4f, 0.04f, 0f, 0f, 0f, IdleR, KB.A(0.6f, 0.45f, 0.7f, 0.6f, -0.3f, -0.5f, -0.8f)), Re, Kn), V3(0f, 0f, 1f), V3(0.2f, 1f, 0f)),
                LP(Sh(KB.K(20f, 12f, 8f, 0.06f, 0.1f, 0f, 0f, KB.A(0.6f, -0.6f, -0.5f, 0.8f), KB.A(-0.95f, 0.3f, 0.3f, 1f)), Re, Kn), V3(0f, 0f, 1f), V3(-0.9f, 0.45f, 0f)));

            // Static Lance: the right arm is a spear, one finger out; the left hand braces the right elbow's side.
            p[CrystalPowerRules.StaticLance] = Pw(0.12f, PowerLeave.Fingertips,
                RP(Sh(KB.K(24f, 14f, 0f, 0.04f, 0f, 0.1f, 0f, KB.A(0.7f, 0.3f, -0.3f, 0.6f, 0.8f, 0f, -0.6f), KB.A(-0.4f, 0.1f, 0.9f, 0.8f)), Po, Fi), down, V3(0.2f, 0.2f, 1f)),
                RP(Sh(KB.K(-36f, -22f, 10f, 0.08f, 0.25f, 0.1f, 0f, KB.A(0.4f, 0.2f, 1f, 1f), KB.A(-0.85f, -0.1f, -0.4f, 0.75f)), Po, Fi), down, V3(0.15f, 0.12f, 1f)));

            // Gravity Well: the right claw is lifted high and dragged down and forward, as if he pulled the sky down.
            p[CrystalPowerRules.GravityWell] = Pw(0.18f, PowerLeave.RightPalm,
                RP(Sh(KB.K(10f, 6f, -8f, 0f, 0f, 0f, 0f, KB.A(0.45f, 1f, 0.2f, 1f), IdleL), Cl, Fi), V3(0f, 0.3f, 1f), V3(0f, 1f, -0.2f)),
                RP(Sh(KB.K(-16f, -10f, 16f, 0.14f, 0.2f, 0.1f, 0f, KB.A(0.85f, -0.2f, 0.6f, 1f), KB.A(-0.8f, -0.4f, -0.3f, 0.8f)), Cl, Fi), V3(0f, -1f, 0.2f), V3(0.5f, 0.1f, 0.8f)));

            // Glass Sight: two fingers of the left hand go to the temple, the elbow wide out.
            p[CrystalPowerRules.GlassSight] = Pw(0.12f, PowerLeave.LeftFingertips,
                Sh(KB.K(0f, 0f, 0f, 0f, 0f, 0f, 0f, IdleR, KB.A(-0.7f, 0.1f, 0.5f, 0.6f)), Re, Po),
                LP(Sh(KB.K(8f, 4f, -4f, 0f, 0f, 0f, 0f, IdleR, KB.A(-0.35f, 0.75f, 0.25f, 0.42f, -1f, 0.1f, -0.2f)), Re, Po), V3(0.6f, -0.2f, 0.7f), V3(0.8f, 0.6f, 0f)));

            // Canal Mend: both cupped hands scoop up from the hips and are lifted wide beside his face, the palms up, so they show from behind.
            p[CrystalPowerRules.CanalMend] = Pw(0.18f, PowerLeave.BothPalms,
                LP(RP(Sh(KB.K(0f, 0f, 14f, 0.10f, 0f, 0f, 0f, KB.A(0.5f, -0.9f, 0.3f, 0.85f), KB.A(-0.5f, -0.9f, 0.3f, 0.85f)), Cu, Cu), V3(0f, 0.8f, 0.4f), V3(-0.3f, 0f, 1f)), V3(0f, 0.8f, 0.4f), V3(0.3f, 0f, 1f)),
                LP(RP(Sh(KB.K(0f, 0f, -6f, 0f, 0f, 0f, 0f, KB.A(0.85f, 0.22f, 0.5f, 0.72f, 0.7f, -0.8f, 0f), KB.A(-0.85f, 0.22f, 0.5f, 0.72f, -0.7f, -0.8f, 0f)), Cu, Cu), V3(-0.15f, 1f, 0f), V3(0.35f, 0.2f, 1f)), V3(0.15f, 1f, 0f), V3(-0.35f, 0.2f, 1f)));

            // Roc Call: the right arm points straight up into the sky, the left is thrown wide.
            p[CrystalPowerRules.RocCall] = Pw(0.16f, PowerLeave.Fingertips,
                Sh(KB.K(-10f, -6f, 6f, 0.06f, 0f, 0f, 0f, KB.A(-0.3f, -0.5f, 0.7f, 0.7f), IdleL), Po, Re),
                RP(Sh(KB.K(8f, 4f, -10f, 0f, 0f, 0f, 0f, KB.A(0.2f, 1f, 0.05f, 1f), KB.A(-1f, -0.3f, 0f, 0.95f)), Po, Sp), V3(0f, 0f, 1f), V3(0f, 1f, 0f)));

            // Ghost Frequency: both hands crossed before the face are drawn apart and down, the fingers splayed: he wipes himself out.
            p[CrystalPowerRules.GhostFrequency] = Pw(0.14f, PowerLeave.BothPalms,
                LP(RP(Sh(KB.K(0f, 0f, 6f, 0.04f, 0f, 0f, 0f, KB.A(-0.5f, 0.5f, 0.7f, 0.6f, 0.8f, -0.5f, -0.2f), KB.A(0.5f, 0.4f, 0.7f, 0.6f, -0.8f, -0.5f, -0.2f)), Sp, Sp), V3(0f, 0f, -1f), V3(-0.3f, 1f, 0f)), V3(0f, 0f, -1f), V3(0.3f, 1f, 0f)),
                LP(RP(Sh(KB.K(0f, 0f, 2f, 0.08f, 0f, 0f, 0f, KB.A(1f, -0.45f, 0.1f, 1f), KB.A(-1f, -0.45f, 0.1f, 1f)), Sp, Sp), down, V3(1f, -0.4f, 0.1f)), down, V3(-1f, -0.4f, 0.1f)));

            // Drive Sigil: the right fist stamps down onto the open left palm, like a seal, at his right side where the camera sees it.
            p[CrystalPowerRules.DriveSigil] = Pw(0.12f, PowerLeave.RightFist,
                LP(Sh(KB.K(0f, 0f, 0f, 0f, 0f, 0f, 0f, KB.A(0.4f, 0.8f, 0.4f, 0.7f), KB.A(-0.1f, -0.5f, 0.85f, 0.6f)), Fi, Pa), V3(0f, 1f, 0f), V3(1f, 0f, 0.3f)),
                LP(Sh(KB.K(46f, 30f, 8f, 0.06f, 0f, 0f, 0f, KB.A(0.75f, 0.0f, 0.5f, 0.62f, 0.6f, 0.4f, -0.8f), KB.A(0.95f, -0.12f, 0.5f, 0.95f, -0.2f, -0.9f, 0.2f)), Fi, Pa), V3(0f, 1f, 0f), V3(1f, 0f, 0.3f)));

            // Sunbolt: thrown like a ball. The left hand aims, the right cup comes from behind the ear and opens overhead.
            p[CrystalPowerRules.Sunbolt] = Pw(0.14f, PowerLeave.RightPalm,
                Sh(KB.K(36f, 20f, -6f, 0.04f, 0.1f, 0.1f, 0f, KB.A(0.7f, 0.6f, -0.5f, 0.7f, 0.8f, 0.2f, -0.5f), KB.A(-0.3f, 0.15f, 1f, 0.95f)), Cu, Po),
                RP(Sh(KB.K(-40f, -24f, 16f, 0.08f, 0.3f, 0.1f, 0f, KB.A(0.4f, 0.5f, 1f, 1f), KB.A(-0.8f, -0.4f, -0.4f, 0.85f)), Pa, Fi), V3(0f, -0.6f, 0.8f), V3(0f, 0.8f, 0.6f)));

            // Shard Gaze: the right claw above and the left below, thrust out over his right shoulder: a mouth for the beam.
            p[CrystalPowerRules.ShardGaze] = Pw(0.12f, PowerLeave.BothPalms,
                Sh(KB.K(20f, 10f, 0f, 0.08f, 0f, 0.1f, 0.04f, KB.A(0.7f, -0.4f, -0.1f, 0.6f), KB.A(0.3f, -0.5f, 0.5f, 0.55f)), Cl, Cl),
                LP(RP(Sh(KB.K(0f, 0f, 8f, 0.12f, 0.2f, 0.1f, 0.06f, KB.A(0.3f, 0.5f, 0.9f, 0.9f, 0.9f, 0.3f, 0f), KB.A(0.75f, 0.12f, 0.75f, 1f, -0.4f, -0.9f, 0f)), Cl, Cl),
                    V3(0f, -0.3f, 1f), V3(0f, 1f, 0.3f)), V3(0f, 0.3f, 1f), V3(0f, -1f, 0.3f)));

            // Cinderfall: both claws reach up into the sky and both fists tear it down to his hips.
            p[CrystalPowerRules.Cinderfall] = Pw(0.18f, PowerLeave.BothFists,
                LP(RP(Sh(KB.K(0f, 0f, -14f, 0f, 0f, 0f, 0f, KB.A(0.5f, 1f, 0f, 1f), KB.A(-0.5f, 1f, 0f, 1f)), Cl, Cl), V3(0f, 0.3f, 1f), V3(0f, 1f, -0.2f)), V3(0f, 0.3f, 1f), V3(0f, 1f, -0.2f)),
                Sh(KB.K(0f, 0f, 20f, 0.18f, 0f, 0f, 0.04f, KB.A(0.6f, -0.7f, 0.35f, 0.7f, 0.9f, 0.2f, -0.4f), KB.A(-0.6f, -0.7f, 0.35f, 0.7f, -0.9f, 0.2f, -0.4f)), Fi, Fi));

            // Volt Dash: the arms cross at the chest and are thrown straight back and out, flat as blades, the chest goes first.
            p[CrystalPowerRules.VoltDash] = Pw(0.10f, PowerLeave.BothPalms,
                Sh(KB.K(0f, 0f, 10f, 0.08f, 0f, 0f, 0f, KB.A(-0.5f, 0.1f, 0.7f, 0.55f, 0.8f, -0.5f, -0.2f), KB.A(0.5f, 0f, 0.7f, 0.55f, -0.8f, -0.5f, -0.2f)), Kn, Kn),
                LP(RP(Sh(KB.K(0f, 0f, 30f, 0.14f, 0.3f, 0.2f, 0f, KB.A(0.6f, -0.35f, -0.9f, 1f), KB.A(-0.6f, -0.35f, -0.9f, 1f)), Kn, Kn), down, V3(0.5f, -0.2f, -1f)), down, V3(-0.5f, -0.2f, -1f)));

            // Null Dart: a backhand flick of the left hand from the right hip, the fingers fly open.
            p[CrystalPowerRules.NullDart] = Pw(0.10f, PowerLeave.LeftFingertips,
                Sh(KB.K(-24f, -14f, 6f, 0.04f, 0f, 0f, 0f, IdleR, KB.A(0.6f, -0.6f, 0.5f, 0.6f)), Re, Fi),
                LP(Sh(KB.K(22f, 12f, 6f, 0.06f, 0.15f, 0f, 0f, KB.A(0.6f, -0.6f, -0.4f, 0.8f), KB.A(-0.7f, 0.05f, 0.75f, 1f)), Re, Sp), V3(0.7f, 0f, 0.7f), V3(-0.6f, 0.1f, 0.8f)));

            // Glass Needles: the right hand fans out low from the left hip, flat, palm down, five fingers wide.
            p[CrystalPowerRules.GlassNeedles] = Pw(0.10f, PowerLeave.Fingertips,
                RP(Sh(KB.K(26f, 14f, 8f, 0.06f, 0f, 0.1f, 0f, KB.A(-0.6f, -0.5f, 0.6f, 0.6f, 0.5f, -0.2f, -0.8f), IdleL), Sp, Re), down, V3(-0.6f, 0f, 0.8f)),
                RP(Sh(KB.K(-24f, -14f, 12f, 0.10f, 0.2f, 0.1f, 0f, KB.A(0.8f, -0.25f, 0.7f, 1f), KB.A(-0.8f, -0.4f, -0.3f, 0.8f)), Sp, Fi), down, V3(0.7f, -0.1f, 0.7f)));

            // Shardfall Garden: he drops and slaps the right palm flat on the ground, the left arm up behind him.
            p[CrystalPowerRules.ShardfallGarden] = Pw(0.18f, PowerLeave.Ground,
                RP(Sh(KB.K(16f, 8f, 0f, 0.04f, 0f, 0.1f, 0f, KB.A(0.6f, 0.8f, 0.2f, 0.9f), IdleL), Pa, Fi), V3(0f, 0f, 1f), V3(0f, 1f, 0f)),
                RP(Sh(KB.K(-12f, -6f, 46f, 0.55f, 0.4f, 0.3f, 0.06f, KB.A(0.3f, -1f, 0.5f, 1f), KB.A(-0.9f, 0.5f, -0.4f, 0.9f)), Pa, Sp), down, V3(0.1f, 0f, 1f)));
            return p;
        }
    }
}
