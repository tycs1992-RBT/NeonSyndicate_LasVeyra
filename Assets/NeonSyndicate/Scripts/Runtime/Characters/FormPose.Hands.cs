using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The row of the bare hands: how his body, his arms and his hands move through the ten hand moves. Written for a camera
    /// four metres behind and above him: the hand that matters is wide of the shoulders or above them at the hit, never in
    /// front of the chest where his back hides it. Light2 and PalmLeft strike with the LEFT hand (not mirrored), so the chain
    /// goes right, left, right, both.
    /// </summary>
    public static partial class FormPoseBook
    {
        private const HandShape Fi = HandShape.Fist, Pa = HandShape.Palm, Sp = HandShape.Spread, Cl = HandShape.Claw, Cu = HandShape.Cup;

        private static Vector3 V3(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>Names the shapes of both hands of a key.</summary>
        private static FormKey Sh(FormKey k, HandShape r, HandShape l)
        {
            k.Shaped = true;
            k.ShapeR = r;
            k.ShapeL = l;
            return k;
        }

        /// <summary>The right palm faces there, its fingers point there.</summary>
        private static FormKey RP(FormKey k, Vector3 palm, Vector3 fingers) { k.PalmR = palm; k.FingersR = fingers; return k; }

        /// <summary>The left palm faces there, its fingers point there.</summary>
        private static FormKey LP(FormKey k, Vector3 palm, Vector3 fingers) { k.PalmL = palm; k.FingersL = fingers; return k; }

        // A palm that pushes: it faces the enemy, the fingers stand up and lean forward a third, so the wrist is bent back 60 degrees.
        private static readonly Vector3 Push = new Vector3(0f, -0.5f, 0.87f), Up = new Vector3(0f, 0.87f, 0.5f);

        /// <summary>
        /// Carries the wishes of the hands from two keys into the key between them: the shape changes early (a hand snaps),
        /// the palm and the fingers turn with the hand. A wish that only one of the two has is taken whole.
        /// </summary>
        public static void CarryHands(ref FormKey a, ref FormKey b, float t, ref FormKey k)
        {
            k.Shaped = a.Shaped || b.Shaped;
            if (!k.Shaped) return;
            bool late = t > 0.2f;
            k.ShapeR = !a.Shaped ? b.ShapeR : !b.Shaped ? a.ShapeR : late ? b.ShapeR : a.ShapeR;
            k.ShapeL = !a.Shaped ? b.ShapeL : !b.Shaped ? a.ShapeL : late ? b.ShapeL : a.ShapeL;
            k.PalmR = Way(a.PalmR, b.PalmR, t);
            k.PalmL = Way(a.PalmL, b.PalmL, t);
            k.FingersR = Way(a.FingersR, b.FingersR, t);
            k.FingersL = Way(a.FingersL, b.FingersL, t);
        }

        private static Vector3 Way(Vector3 a, Vector3 b, float t)
        {
            bool ha = a.sqrMagnitude > 0.01f, hb = b.sqrMagnitude > 0.01f;
            if (!ha) return hb && t > 0.2f ? b : Vector3.zero;
            if (!hb) return t < 0.8f ? a : Vector3.zero;
            Vector3 v = Vector3.Lerp(a, b, t);
            return v.sqrMagnitude > 0.01f ? v : (t < 0.5f ? a : b);
        }

        /// <summary>Seconds a move of the hands lasts when nobody says it (PoseInput.FormTime is 0).</summary>
        public static float HandSeconds(FormSlot slot)
        {
            switch (slot)
            {
                case FormSlot.Light1:
                case FormSlot.Light2: return 0.40f;
                case FormSlot.Light3: return 0.46f;
                case FormSlot.Light4: return 0.55f;
                case FormSlot.More: return 0.60f;
                case FormSlot.Heavy:
                case FormSlot.Charge: return 0.80f;
                case FormSlot.Plunge: return 0.80f;
                case FormSlot.Slam:
                case FormSlot.Throw: return 0.70f;
                case FormSlot.Palm:
                case FormSlot.PalmLeft: return 0.45f;
                case FormSlot.Dash:
                case FormSlot.Air:
                case FormSlot.Roll:
                case FormSlot.Counter:
                case FormSlot.Volley:
                case FormSlot.Beam: return 0.50f;
                default: return 0.60f;
            }
        }

        static partial void HandRows(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.02f;
            s.StepScale = 1f;

            // Rest: left foot ahead, both hands in front of him and wide of the ribs, open, the fingers a little hooked.
            row[(int)FormSlot.Rest] = KB.Hold(LP(RP(Sh(KB.K(14f, 4f, 6f, 0.10f, 0.20f, 0.12f, 0.05f,
                KB.A(0.62f, -0.3f, 0.72f, 0.74f, 0.8f, -0.7f, -0.2f),
                KB.A(-0.56f, -0.2f, 0.84f, 0.8f, -0.8f, -0.7f, -0.2f)), Cu, Cu),
                V3(-0.4f, -0.2f, 0.9f), V3(0.1f, 0.9f, 0.35f)), V3(0.4f, -0.2f, 0.9f), V3(-0.1f, 0.9f, 0.35f)));

            // 1 Crystal Fists. Light1: the right fist is cocked wide beside the ribs, then goes straight out, a hand outside
            // the right shoulder; the left fist is torn back wide.
            row[(int)FormSlot.Light1] = KB.M(
                LP(Sh(KB.K(24f, 12f, 4f, 0.12f, 0.20f, 0.12f, 0.05f,
                    KB.A(0.8f, -0.1f, -0.25f, 0.6f, 0.8f, -0.2f, -0.7f), KB.A(-0.5f, 0.1f, 0.85f, 0.85f)), Fi, Pa), Push, Up),
                Sh(KB.K(-34f, -22f, 14f, 0.14f, 0.36f, 0.16f, 0.05f,
                    KB.A(0.44f, 0.1f, 1f, 1f), KB.A(-0.9f, -0.15f, -0.35f, 0.72f, -0.8f, -0.1f, -0.7f)), Fi, Fi),
                Sh(KB.K(-18f, -10f, 8f, 0.12f, 0.30f, 0.14f, 0.05f,
                    KB.A(0.5f, 0.0f, 0.9f, 0.75f), KB.A(-0.75f, -0.1f, 0.2f, 0.7f)), Fi, Fi), 0.6f);

            // Light2: the LEFT fist, the same blow on the other side.
            row[(int)FormSlot.Light2] = KB.M(
                Sh(KB.K(-20f, -10f, 4f, 0.12f, 0.24f, 0.12f, 0.05f,
                    KB.A(0.6f, 0.05f, 0.7f, 0.8f), KB.A(-0.8f, -0.1f, -0.25f, 0.6f, -0.8f, -0.2f, -0.7f)), Fi, Fi),
                Sh(KB.K(34f, 22f, 14f, 0.14f, 0.38f, 0.14f, 0.05f,
                    KB.A(0.9f, -0.15f, -0.35f, 0.72f, 0.8f, -0.1f, -0.7f), KB.A(-0.44f, 0.1f, 1f, 1f)), Fi, Fi),
                Sh(KB.K(18f, 10f, 8f, 0.12f, 0.30f, 0.14f, 0.05f,
                    KB.A(0.75f, -0.1f, 0.2f, 0.7f), KB.A(-0.5f, 0.0f, 0.9f, 0.75f)), Fi, Fi), 0.6f);

            // Light3: an overhand right. The fist goes up behind the head and comes down over the top.
            row[(int)FormSlot.Light3] = KB.M(
                LP(Sh(KB.K(30f, 16f, 0f, 0.10f, 0.20f, 0.14f, 0.06f,
                    KB.A(0.8f, 0.75f, -0.3f, 0.85f, 0.9f, 0.1f, -0.5f), KB.A(-0.5f, 0.0f, 0.8f, 0.8f)), Fi, Pa), Push, Up),
                Sh(KB.K(-40f, -26f, 24f, 0.20f, 0.40f, 0.16f, 0.06f,
                    KB.A(0.48f, -0.1f, 1f, 0.96f, 0.9f, 0.3f, -0.2f), KB.A(-0.9f, 0.25f, -0.4f, 0.78f, -0.8f, 0.1f, -0.6f)), Fi, Fi),
                Sh(KB.K(-48f, -28f, 28f, 0.22f, 0.42f, 0.16f, 0.06f,
                    KB.A(0.3f, -0.45f, 0.9f, 0.85f), KB.A(-0.9f, 0.3f, -0.5f, 0.8f)), Fi, Fi), 0.6f,
                KB.A(0.55f, 0.9f, 0.5f, 0.9f));

            // Light4: both palms. Both hands at the ribs with the elbows far back, then both arms shoot out, palms first.
            row[(int)FormSlot.Light4] = KB.M(
                LP(RP(Sh(KB.K(0f, 0f, -4f, 0.16f, 0.20f, 0.20f, 0.08f,
                    KB.A(0.8f, -0.35f, -0.2f, 0.55f, 0.8f, -0.2f, -0.7f), KB.A(-0.8f, -0.35f, -0.2f, 0.55f, -0.8f, -0.2f, -0.7f)), Pa, Pa), Push, Up), Push, Up),
                LP(RP(Sh(KB.K(0f, 0f, 18f, 0.20f, 0.42f, 0.20f, 0.08f,
                    KB.A(0.4f, 0.12f, 1f, 1f), KB.A(-0.4f, 0.12f, 1f, 1f)), Pa, Pa), Push, Up), Push, Up),
                LP(RP(Sh(KB.K(0f, 0f, 12f, 0.16f, 0.36f, 0.20f, 0.08f,
                    KB.A(0.52f, 0.15f, 0.85f, 0.9f), KB.A(-0.52f, 0.15f, 0.85f, 0.9f)), Pa, Pa), Push, Up), Push, Up), 0.65f);

            // More: a spinning back fist. The right fist starts across the chest and ends straight out to the right.
            row[(int)FormSlot.More] = KB.M(
                Sh(KB.K(40f, 24f, 2f, 0.12f, 0.20f, 0.14f, 0.06f,
                    KB.A(-0.6f, 0.1f, 0.6f, 0.6f, 0.5f, -0.3f, -0.8f), KB.A(-0.7f, 0.0f, 0.5f, 0.7f)), Fi, Fi),
                Sh(KB.K(-20f, -10f, 6f, 0.12f, 0.30f, 0.14f, 0.07f,
                    KB.A(1f, 0.15f, 0.35f, 1f, 0.2f, -0.2f, -1f), KB.A(-0.7f, -0.2f, 0.3f, 0.6f)), Fi, Fi),
                Sh(KB.K(-30f, -14f, 6f, 0.12f, 0.30f, 0.14f, 0.07f,
                    KB.A(0.9f, 0.0f, -0.2f, 0.9f), KB.A(-0.7f, -0.1f, 0.5f, 0.7f)), Fi, Fi), 0.6f,
                KB.A(0.35f, 0.2f, 1f, 0.92f));

            // 3 Charged Fist. Charge: the fist far back, the body coiled, the left palm out at the enemy.
            FormKey coil = LP(Sh(KB.K(56f, 30f, -6f, 0.30f, 0.20f, 0.26f, 0.10f,
                KB.A(0.78f, 0.0f, -0.65f, 0.8f, 0.7f, 0.4f, -0.6f), KB.A(-0.4f, 0.2f, 1f, 1f)), Fi, Pa), Push, Up);
            row[(int)FormSlot.Charge] = KB.Hold(coil);
            row[(int)FormSlot.Heavy] = KB.M(
                LP(Sh(KB.K(48f, 26f, -2f, 0.22f, 0.22f, 0.20f, 0.08f,
                    KB.A(0.74f, -0.05f, -0.7f, 0.7f, 0.7f, 0.3f, -0.7f), KB.A(-0.38f, 0.15f, 1f, 0.95f)), Fi, Pa), Push, Up),
                Sh(KB.K(-50f, -30f, 22f, 0.24f, 0.55f, 0.25f, 0.08f,
                    KB.A(0.62f, 0.1f, 1f, 1f), KB.A(-0.85f, -0.1f, -0.6f, 0.85f)), Fi, Fi),
                Sh(KB.K(-60f, -32f, 28f, 0.26f, 0.60f, 0.25f, 0.08f,
                    KB.A(0.56f, -0.1f, 1f, 0.95f), KB.A(-0.85f, 0.1f, -0.7f, 0.9f)), Fi, Fi), 0.7f);

            // 5 Uppercut: from the knees, the fist ends above his head.
            row[(int)FormSlot.Launch] = KB.M(
                Sh(KB.K(26f, 14f, 26f, 0.42f, 0.20f, 0.14f, 0.08f,
                    KB.A(0.6f, -0.9f, 0.1f, 0.85f, 0.8f, -0.2f, -0.6f), KB.A(-0.7f, 0.1f, 0.6f, 0.7f)), Fi, Fi),
                Sh(KB.K(-30f, -18f, -12f, 0.0f, 0.30f, 0.10f, 0.06f,
                    KB.A(0.3f, 1f, 0.35f, 1f), KB.A(-0.85f, -0.5f, -0.3f, 0.8f)), Fi, Fi),
                Sh(KB.K(-36f, -20f, -14f, 0.0f, 0.30f, 0.10f, 0.06f,
                    KB.A(0.28f, 1f, 0.15f, 0.95f), KB.A(-0.85f, -0.5f, -0.3f, 0.8f)), Fi, Fi), 0.7f);

            // Slam: in the air, both fists high over the head and the back arched, then both come down together.
            row[(int)FormSlot.Slam] = KB.M(
                Sh(KB.K(0f, 0f, -22f, 0.0f, 0.10f, 0.10f, 0.06f,
                    KB.A(0.35f, 1f, -0.1f, 0.95f), KB.A(-0.35f, 1f, -0.1f, 0.95f)), Fi, Fi),
                Sh(KB.K(0f, 0f, 46f, 0.40f, 0.30f, 0.20f, 0.10f,
                    KB.A(0.2f, -0.7f, 0.7f, 0.95f, 0.9f, -0.2f, -0.3f), KB.A(-0.2f, -0.7f, 0.7f, 0.95f, -0.9f, -0.2f, -0.3f)), Fi, Fi),
                Sh(KB.K(0f, 0f, 56f, 0.50f, 0.30f, 0.20f, 0.10f,
                    KB.A(0.2f, -0.9f, 0.5f, 0.95f, 0.9f, -0.2f, -0.3f), KB.A(-0.2f, -0.9f, 0.5f, 0.95f, -0.9f, -0.2f, -0.3f)), Fi, Fi), 0.75f);

            // 6 Dash Punch: he flies fist first, fist, shoulder, hip and the back foot in one line.
            row[(int)FormSlot.Dash] = KB.M(
                LP(Sh(KB.K(30f, 16f, 20f, 0.20f, 0.30f, 0.20f, 0.04f,
                    KB.A(0.75f, -0.2f, -0.5f, 0.65f, 0.8f, 0.0f, -0.6f), KB.A(-0.35f, 0.1f, 1f, 0.9f)), Fi, Pa), Push, Up),
                Sh(KB.K(-50f, -30f, 52f, 0.30f, 0.70f, 0.50f, 0.03f,
                    KB.A(0.3f, 0.25f, 1f, 1f), KB.A(-0.55f, -0.6f, -0.8f, 1f)), Fi, Fi),
                Sh(KB.K(-40f, -24f, 36f, 0.26f, 0.60f, 0.40f, 0.04f,
                    KB.A(0.35f, 0.1f, 1f, 0.9f), KB.A(-0.65f, -0.5f, -0.6f, 0.9f)), Fi, Fi), 0.75f);

            // Air: a punch down out of the air, the fist comes from high behind the head.
            row[(int)FormSlot.Air] = KB.M(
                Sh(KB.K(30f, 16f, 6f, 0.05f, 0.10f, 0.20f, 0.06f,
                    KB.A(0.6f, 0.9f, -0.3f, 0.9f), KB.A(-0.55f, -0.1f, 0.8f, 0.8f)), Fi, Fi),
                Sh(KB.K(-36f, -22f, 34f, 0.15f, 0.30f, 0.30f, 0.06f,
                    KB.A(0.4f, -0.55f, 0.85f, 1f), KB.A(-0.8f, 0.5f, -0.5f, 0.9f)), Fi, Fi),
                Sh(KB.K(-40f, -22f, 38f, 0.20f, 0.30f, 0.30f, 0.06f,
                    KB.A(0.35f, -0.7f, 0.7f, 0.95f), KB.A(-0.8f, 0.5f, -0.5f, 0.9f)), Fi, Fi), 0.7f);

            // 4 Ground Pound: he falls fist first and lands on one knee with the fist in the ground, the other arm flung up behind.
            row[(int)FormSlot.Plunge] = KB.M(
                Sh(KB.K(20f, 10f, 30f, 0.10f, 0.10f, 0.30f, 0.06f,
                    KB.A(0.4f, -0.9f, 0.3f, 1f), KB.A(-0.7f, 0.7f, -0.3f, 0.9f)), Fi, Sp),
                Sh(KB.K(-10f, -6f, 50f, 0.62f, 0.45f, 0.35f, 0.10f,
                    KB.A(0.3f, -1f, 0.45f, 1f), KB.A(-0.9f, 0.4f, -0.4f, 0.9f)), Fi, Sp),
                Sh(KB.K(-10f, -6f, 44f, 0.60f, 0.45f, 0.35f, 0.10f,
                    KB.A(0.3f, -1f, 0.4f, 1f), KB.A(-0.9f, 0.2f, -0.3f, 0.85f)), Fi, Fi), 0.8f);

            // Roll: he comes up out of the roll with a rising right.
            row[(int)FormSlot.Roll] = KB.M(
                Sh(KB.K(20f, 10f, 30f, 0.45f, 0.20f, 0.20f, 0.08f,
                    KB.A(0.8f, -0.5f, -0.2f, 0.7f), KB.A(-0.6f, -0.2f, 0.7f, 0.7f)), Fi, Fi),
                Sh(KB.K(-36f, -20f, 16f, 0.25f, 0.40f, 0.20f, 0.08f,
                    KB.A(0.46f, 0.2f, 1f, 1f), KB.A(-0.88f, -0.1f, -0.4f, 0.75f)), Fi, Fi),
                Sh(KB.K(-24f, -12f, 10f, 0.16f, 0.34f, 0.16f, 0.06f,
                    KB.A(0.5f, 0.1f, 0.85f, 0.8f), KB.A(-0.75f, -0.1f, 0.1f, 0.7f)), Fi, Fi), 0.7f);

            // Counter: the heel of the right palm goes up under the chin, the fingers bent back.
            Vector3 heel = V3(0f, 0.6f, 0.8f), heelFingers = V3(0.1f, 0.8f, -0.6f);
            row[(int)FormSlot.Counter] = KB.M(
                RP(Sh(KB.K(20f, 10f, 10f, 0.20f, 0.20f, 0.14f, 0.06f,
                    KB.A(0.7f, -0.7f, 0.1f, 0.6f, 0.8f, -0.2f, -0.6f), KB.A(-0.78f, 0.2f, 0.4f, 0.8f)), Pa, Fi), heel, heelFingers),
                RP(Sh(KB.K(-30f, -18f, -6f, 0.04f, 0.36f, 0.14f, 0.06f,
                    KB.A(0.42f, 0.36f, 1f, 1f), KB.A(-0.88f, -0.3f, -0.3f, 0.8f)), Pa, Fi), heel, heelFingers),
                RP(Sh(KB.K(-34f, -18f, -8f, 0.04f, 0.36f, 0.14f, 0.06f,
                    KB.A(0.42f, 0.5f, 0.9f, 1f), KB.A(-0.88f, -0.3f, -0.3f, 0.8f)), Pa, Fi), heel, heelFingers), 0.75f);

            // 2 Palm Blast: the right palm is drawn back beside the ribs and shot out at the height of the chest.
            row[(int)FormSlot.Palm] = KB.M(
                RP(Sh(KB.K(26f, 14f, 2f, 0.12f, 0.20f, 0.14f, 0.06f,
                    KB.A(0.8f, -0.2f, -0.2f, 0.55f, 0.8f, -0.2f, -0.7f), KB.A(-0.75f, -0.1f, 0.5f, 0.75f)), Pa, Fi), Push, Up),
                RP(Sh(KB.K(-38f, -24f, 12f, 0.14f, 0.40f, 0.16f, 0.06f,
                    KB.A(0.44f, 0.06f, 1f, 1f), KB.A(-0.9f, -0.1f, -0.4f, 0.8f)), Pa, Fi), Push, Up),
                RP(Sh(KB.K(-30f, -18f, 10f, 0.12f, 0.36f, 0.16f, 0.06f,
                    KB.A(0.48f, 0.06f, 1f, 0.9f), KB.A(-0.85f, -0.1f, -0.3f, 0.75f)), Pa, Fi), Push, Up), 0.7f);
            row[(int)FormSlot.PalmLeft] = KB.M(
                LP(Sh(KB.K(-26f, -14f, 2f, 0.12f, 0.24f, 0.12f, 0.06f,
                    KB.A(0.75f, -0.1f, 0.5f, 0.75f), KB.A(-0.8f, -0.2f, -0.2f, 0.55f, -0.8f, -0.2f, -0.7f)), Fi, Pa), Push, Up),
                LP(Sh(KB.K(38f, 24f, 12f, 0.14f, 0.40f, 0.14f, 0.06f,
                    KB.A(0.9f, -0.1f, -0.4f, 0.8f), KB.A(-0.44f, 0.06f, 1f, 1f)), Fi, Pa), Push, Up),
                LP(Sh(KB.K(30f, 18f, 10f, 0.12f, 0.36f, 0.14f, 0.06f,
                    KB.A(0.85f, -0.1f, -0.3f, 0.75f), KB.A(-0.48f, 0.06f, 1f, 0.9f)), Fi, Pa), Push, Up), 0.7f);

            // 7 Shard Volley: the right arm sweeps from the left shoulder across the front out to the right, the fingers splayed.
            Vector3 fan = V3(0.35f, 0.85f, 0.4f);
            row[(int)FormSlot.Volley] = KB.M(
                RP(Sh(KB.K(36f, 20f, 4f, 0.12f, 0.20f, 0.14f, 0.06f,
                    KB.A(-0.7f, 0.25f, 0.6f, 0.7f, 0.4f, -0.4f, -0.8f), KB.A(-0.85f, -0.2f, -0.2f, 0.7f)), Sp, Fi), V3(-0.6f, -0.2f, 0.8f), V3(-0.2f, 0.9f, 0.3f)),
                RP(Sh(KB.K(-24f, -14f, 8f, 0.12f, 0.34f, 0.14f, 0.07f,
                    KB.A(0.78f, 0.3f, 0.75f, 1f), KB.A(-0.88f, -0.1f, -0.4f, 0.8f)), Sp, Fi), V3(0.3f, -0.3f, 0.9f), fan),
                RP(Sh(KB.K(-36f, -18f, 8f, 0.12f, 0.34f, 0.14f, 0.07f,
                    KB.A(1f, 0.25f, 0.1f, 1f), KB.A(-0.85f, -0.1f, -0.3f, 0.8f)), Sp, Fi), V3(0.8f, -0.2f, 0.5f), fan), 0.7f,
                KB.A(0.1f, 0.35f, 1f, 0.95f));

            // 8 Crystal Clap: both arms wide open with the chest out, then both palms meet in front of the face, the body leans in.
            Vector3 inR = V3(-1f, 0f, 0.1f), inL = V3(1f, 0f, 0.1f), fwdUp = V3(0f, 0.6f, 0.8f);
            row[(int)FormSlot.Clap] = KB.M(
                LP(RP(Sh(KB.K(0f, 0f, -10f, 0.10f, 0.20f, 0.20f, 0.10f,
                    KB.A(1f, 0.15f, -0.15f, 1f, 0f, -0.3f, -1f), KB.A(-1f, 0.15f, -0.15f, 1f, 0f, -0.3f, -1f)), Sp, Sp),
                    V3(-0.2f, 0f, 1f), V3(0.9f, 0.4f, 0f)), V3(0.2f, 0f, 1f), V3(-0.9f, 0.4f, 0f)),
                LP(RP(Sh(KB.K(0f, 0f, 22f, 0.20f, 0.42f, 0.20f, 0.10f,
                    KB.A(-0.34f, 0.2f, 1f, 0.92f, 0.9f, -0.4f, 0f), KB.A(0.34f, 0.2f, 1f, 0.92f, -0.9f, -0.4f, 0f)), Pa, Pa), inR, fwdUp), inL, fwdUp),
                LP(RP(Sh(KB.K(0f, 0f, 26f, 0.22f, 0.42f, 0.20f, 0.10f,
                    KB.A(-0.34f, 0.1f, 1f, 0.9f, 0.9f, -0.4f, 0f), KB.A(0.34f, 0.1f, 1f, 0.9f, -0.9f, -0.4f, 0f)), Pa, Pa), inR, fwdUp), inL, fwdUp), 0.8f);

            // 9 Twin Beam (held): the hands gather at his sides, then both palms go out beside each other, the fingers splayed
            // up and out so the thumbs and the first fingers frame the beam; the feet stand wide.
            row[(int)FormSlot.Beam] = KB.M(
                Sh(KB.K(0f, 0f, 0f, 0.16f, 0.20f, 0.20f, 0.16f,
                    KB.A(0.8f, -0.3f, 0.0f, 0.6f), KB.A(-0.8f, -0.3f, 0.0f, 0.6f)), Cu, Cu),
                LP(RP(Sh(KB.K(0f, 0f, 10f, 0.24f, 0.30f, 0.30f, 0.20f,
                    KB.A(-0.16f, 0.14f, 1f, 1f, 0.9f, -0.5f, 0f), KB.A(0.16f, 0.14f, 1f, 1f, -0.9f, -0.5f, 0f)), Sp, Sp),
                    V3(0f, -0.2f, 1f), V3(0.55f, 0.8f, 0.2f)), V3(0f, -0.2f, 1f), V3(-0.55f, 0.8f, 0.2f)),
                Sh(KB.K(0f, 0f, 4f, 0.14f, 0.20f, 0.20f, 0.14f,
                    KB.A(0.55f, -0.2f, 0.7f, 0.8f), KB.A(-0.55f, -0.2f, 0.7f, 0.8f)), Cu, Cu), 0.8f);

            // 10 Giant Hand. Grab: the right claw reaches forward and up, and closes.
            row[(int)FormSlot.Grab] = KB.M(
                RP(Sh(KB.K(20f, 10f, 4f, 0.12f, 0.20f, 0.14f, 0.06f,
                    KB.A(0.85f, 0.3f, 0.1f, 0.7f), KB.A(-0.75f, -0.2f, 0.3f, 0.7f)), Cl, Fi), Push, Up),
                RP(Sh(KB.K(-36f, -22f, 10f, 0.10f, 0.40f, 0.16f, 0.06f,
                    KB.A(0.38f, 0.55f, 1f, 1f), KB.A(-0.88f, -0.3f, -0.4f, 0.8f)), Cl, Fi), Push, Up),
                Sh(KB.K(-30f, -18f, 6f, 0.10f, 0.36f, 0.16f, 0.06f,
                    KB.A(0.42f, 0.5f, 0.9f, 0.85f), KB.A(-0.88f, -0.3f, -0.4f, 0.8f)), Fi, Fi), 0.75f);

            // Throw: the whole body turns, the arm comes over from far behind and flings, the hand opens.
            row[(int)FormSlot.Throw] = KB.M(
                LP(Sh(KB.K(50f, 28f, -4f, 0.16f, 0.20f, 0.20f, 0.08f,
                    KB.A(0.7f, 0.5f, -0.6f, 0.9f, 0.8f, 0.2f, -0.5f), KB.A(-0.35f, 0.1f, 1f, 0.9f)), Fi, Pa), Push, Up),
                Sh(KB.K(-56f, -32f, 20f, 0.20f, 0.50f, 0.24f, 0.08f,
                    KB.A(0.75f, 0.35f, 1f, 1f), KB.A(-0.85f, -0.2f, -0.6f, 0.9f)), Sp, Fi),
                Sh(KB.K(-70f, -36f, 26f, 0.22f, 0.55f, 0.24f, 0.08f,
                    KB.A(-0.5f, -0.1f, 0.8f, 0.95f), KB.A(-0.75f, 0.1f, -0.7f, 0.9f)), Sp, Fi), 0.75f,
                KB.A(0.9f, 0.7f, 0.4f, 1f));
        }
    }
}
