using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The bodies of the five answers. Each has a first pose (phase 0) and, for some, a second one (phase 1).</summary>
    public enum AnswerPose
    {
        None,
        /// <summary>The off forearm across the chest, knees bent, for the whole hold.</summary>
        Guard,
        /// <summary>The off arm snaps outwards and takes the blow aside.</summary>
        Parry,
        /// <summary>The one who was parried: his weapon arm is thrown wide and he leans back.</summary>
        Parried,
        /// <summary>Phase 0: the off arm reaches out, palm open. Phase 1: the loaded arm is held away from the body (the arm only).</summary>
        Catch,
        /// <summary>Phase 0: braced low, main fist forward. Phase 1: the winner drives his fist through.</summary>
        Clash,
        /// <summary>Phase 0: braced. Phase 1: he lost and slides back low on his heels, one hand on the ground.</summary>
        ClashSkid,
        /// <summary>Phase 0: braced. Phase 1: he lost and is thrown back with his arms open.</summary>
        ClashThrown,
        Count
    }

    /// <summary>
    /// When the body of an answer comes and goes, free of the engine. A pose rises from rest, is held (by a time of its own or
    /// by whoever drives it) and goes back to rest: the weight is 0 at the start and 0 at the end, always.
    /// </summary>
    public static class AnswerPoseRules
    {
        /// <summary>Seconds until the pose is fully there.</summary>
        public static float In(AnswerPose k)
        {
            switch (k)
            {
                case AnswerPose.Parry:
                case AnswerPose.Parried: return 0.05f;
                case AnswerPose.Guard:
                case AnswerPose.Catch: return 0.09f;
                default: return 0.11f;
            }
        }

        /// <summary>Seconds a pose stays by itself; 0 for a pose that is held by its driver (guard, catch, clash).</summary>
        public static float Hold(AnswerPose k)
        {
            return k == AnswerPose.Parry ? 0.16f : k == AnswerPose.Parried ? 0.32f : 0f;
        }

        /// <summary>Seconds back to rest after it was let go.</summary>
        public static float Out(AnswerPose k)
        {
            switch (k)
            {
                case AnswerPose.Guard: return 0.15f;
                case AnswerPose.Parry: return 0.22f;
                case AnswerPose.Parried: return 0.35f;
                case AnswerPose.Catch: return 0.25f;
                case AnswerPose.ClashSkid: return 0.45f;
                default: return 0.32f;
            }
        }

        private static float Ease(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        /// <summary>
        /// How much of the pose the body shows, 0 to 1. age: seconds since it began. released: the age at which it was let go,
        /// negative while it is still held. Fast in (it must read within 0.08 s), soft out.
        /// </summary>
        public static float Weight(AnswerPose k, float age, float released)
        {
            if (k <= AnswerPose.None || k >= AnswerPose.Count || age <= 0f) return 0f;
            float up = 1f - (1f - Mathf.Clamp01(age / In(k))) * (1f - Mathf.Clamp01(age / In(k)));
            if (released < 0f || age <= released) return up;
            float top = 1f - (1f - Mathf.Clamp01(released / In(k))) * (1f - Mathf.Clamp01(released / In(k)));
            return top * (1f - Ease((age - released) / Out(k)));
        }

        /// <summary>The same for a pose with a time of its own (parry, parried): it lets go by itself.</summary>
        public static float Weight(AnswerPose k, float age)
        {
            float hold = Hold(k);
            return Weight(k, age, hold > 0f ? In(k) + hold : -1f);
        }

        /// <summary>Seconds after which a pose with a time of its own is over.</summary>
        public static float Length(AnswerPose k) { return In(k) + Hold(k) + Out(k); }

        /// <summary>The share of the pose that is the off arm alone (legs and trunk stay with what he does): the loaded arm of a Catch.</summary>
        public static float ArmOnly(AnswerPose k, float phase) { return k == AnswerPose.Catch ? Mathf.Clamp01(phase) : 0f; }

        /// <summary>The off hand is open, palm to the enemy, by this share (the reach of a Catch).</summary>
        public static float OpenPalm(AnswerPose k, float phase) { return k == AnswerPose.Catch ? 1f - Mathf.Clamp01(phase) : 0f; }
    }

    public static partial class FormPoseBook
    {
        // Filled once when the class is first used and never changed afterwards (read only tables, nothing to reset).
        private static readonly FormKey[] AnswerA = new FormKey[(int)AnswerPose.Count], AnswerB = new FormKey[(int)AnswerPose.Count];
        private static readonly bool[] AnswerTwo = MakeAnswers();

        /// <summary>
        /// The key of an answer. Phase 0 is its first pose, 1 its second (a kind without a second pose gives the first). The
        /// right arm is the main hand, the left the off hand, he faces +Z, unit body height.
        /// </summary>
        public static FormKey Answer(AnswerPose kind, float phase)
        {
            int i = (int)kind;
            if (i <= 0 || i >= (int)AnswerPose.Count) return AnswerA[0];
            if (!AnswerTwo[i] || phase <= 0f) return AnswerA[i];
            if (phase >= 1f) return AnswerB[i];
            return Mix(ref AnswerA[i], ref AnswerB[i], phase * phase * (3f - 2f * phase));
        }

        /// <summary>True when the kind has a second pose.</summary>
        public static bool AnswerHasSecond(AnswerPose kind)
        {
            int i = (int)kind;
            return i > 0 && i < (int)AnswerPose.Count && AnswerTwo[i];
        }

        private static FormKey Mix(ref FormKey a, ref FormKey b, float t)
        {
            FormKey k = new FormKey();
            k.Yaw = Mathf.Lerp(a.Yaw, b.Yaw, t); k.Twist = Mathf.Lerp(a.Twist, b.Twist, t); k.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t);
            k.Drop = Mathf.Lerp(a.Drop, b.Drop, t); k.Step = Mathf.Lerp(a.Step, b.Step, t); k.Back = Mathf.Lerp(a.Back, b.Back, t);
            k.Wide = Mathf.Lerp(a.Wide, b.Wide, t);
            k.R = Vector3.Lerp(a.R, b.R, t); k.RPole = Vector3.Lerp(a.RPole, b.RPole, t);
            k.L = Vector3.Lerp(a.L, b.L, t); k.LPole = Vector3.Lerp(a.LPole, b.LPole, t);
            Vector3 blade = Vector3.Lerp(a.RBlade, b.RBlade, t);
            float m = blade.magnitude;
            k.RBlade = m > 0.2f ? blade / m : (t < 0.5f ? a.RBlade : b.RBlade);
            k.REdge = Vector3.up;
            k.HasL = true;
            return k;
        }

        private static void Two(bool[] two, AnswerPose kind, FormKey a, FormKey b)
        {
            AnswerA[(int)kind] = a;
            AnswerB[(int)kind] = b;
            two[(int)kind] = true;
        }

        private static bool[] MakeAnswers()
        {
            bool[] two = new bool[(int)AnswerPose.Count];
            // Guard: the left shoulder leads, the off forearm lies level across the chest (elbow low on the left, fist in
            // front of the breastbone), knees bent, the main fist waits at the ribs.
            AnswerA[(int)AnswerPose.Guard] = KB.K(18f, 6f, 9f, 0.15f, 0.22f, 0.12f, 0.05f,
                KB.A(0.25f, -0.75f, 0.25f, 0.55f, 0.5f, -0.5f, -1f),
                KB.A(0.42f, -0.42f, 0.62f, 0.74f, -0.4f, -1f, 0.2f));

            // Parry: the off arm is flung out to the left and a little up, the hips turn with it, the main fist is cocked.
            AnswerA[(int)AnswerPose.Parry] = KB.K(-20f, -16f, 4f, 0.08f, 0.26f, 0.10f, 0.04f,
                KB.A(0.3f, -0.45f, -0.25f, 0.5f, 0.5f, -0.3f, -1f),
                KB.A(-0.85f, 0.18f, 0.5f, 0.97f, -0.3f, -1f, -0.2f));

            // Parried: his weapon arm is thrown wide, up and behind his right shoulder; he leans back and his right foot
            // catches him; the left arm goes out for balance.
            AnswerA[(int)AnswerPose.Parried] = KB.K(32f, 22f, -14f, 0.04f, 0.0f, 0.26f, 0.05f,
                KB.A(0.9f, 0.45f, -0.15f, 1f, 0.3f, -1f, -0.3f),
                KB.A(-0.6f, -0.3f, 0.4f, 0.8f));

            // Catch. Reach: the off arm straight out at the height of the shoulder (the palm half a metre and more in front of
            // it), the left shoulder forward, the main hand low and back. Loaded: the off arm alone, the upper arm out to the
            // side and the forearm forward and up, a hand's width clear of the body, so the crystal on it is seen.
            Two(two, AnswerPose.Catch,
                KB.K(26f, 10f, 10f, 0.10f, 0.30f, 0.10f, 0.04f,
                    KB.A(0.3f, -0.7f, -0.2f, 0.6f),
                    KB.A(0.12f, -0.04f, 1f, 0.98f, -0.4f, -1f, 0f)),
                KB.K(0f, 0f, 0f, 0.02f, 0f, 0f, 0f,
                    KB.A(0.2f, -0.85f, 0.3f, 0.6f),
                    KB.A(-0.62f, -0.42f, 0.62f, 0.74f, -1f, -0.35f, -0.4f)));

            // Clash. Braced: low, feet far apart, the front leg bent, the right shoulder driven forward and the main fist
            // straight out; the off hand back and low as a counterweight.
            FormKey brace = KB.K(-30f, -20f, 22f, 0.30f, 0.55f, 0.40f, 0.05f,
                KB.A(-0.12f, -0.12f, 1f, 0.97f, 0.6f, -0.8f, 0f),
                KB.A(-0.5f, -0.6f, -0.5f, 0.8f));
            // Through: the fist goes on through them, the body follows it, the off arm flies back.
            Two(two, AnswerPose.Clash, brace,
                KB.K(-46f, -28f, 30f, 0.30f, 0.65f, 0.40f, 0.05f,
                    KB.A(-0.16f, -0.05f, 1f, 1f, 0.6f, -0.8f, 0f),
                    KB.A(-0.4f, -0.5f, -0.8f, 0.9f)));
            // Skid: very low on bent legs, the trunk folded forward, the off hand flat on the ground beside the front foot,
            // the main arm (its light gone) flung up behind him.
            Two(two, AnswerPose.ClashSkid, brace,
                KB.K(20f, 8f, 56f, 0.68f, 0.50f, 0.35f, 0.09f,
                    KB.A(0.6f, 0.3f, -0.7f, 0.9f, 0.8f, -0.2f, -0.6f),
                    KB.A(-0.2f, -1f, 0.15f, 1f, -1f, 0f, -0.5f)));
            // Thrown: the chest opens to the sky, both arms fly out wide, the right foot is far behind.
            Two(two, AnswerPose.ClashThrown, brace,
                KB.K(0f, 0f, -28f, 0.10f, 0.0f, 0.36f, 0.06f,
                    KB.A(0.9f, 0.3f, -0.2f, 0.95f, 0.3f, -1f, -0.3f),
                    KB.A(-0.9f, 0.3f, -0.2f, 0.95f, -0.3f, -1f, -0.3f)));
            return two;
        }
    }
}
