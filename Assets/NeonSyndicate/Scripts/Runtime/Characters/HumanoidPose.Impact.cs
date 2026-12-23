using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How bodies take and give the new close combat: reeling the way the hit went (back, forward, to either side, up or
    /// down), standing dazed when the balance broke, a short flinch on top of anything else, the push kick and the rising
    /// slash. Pure maths like the rest of the solver.
    /// </summary>
    public sealed partial class HumanoidPose
    {
        /// <summary>From this power on the reel ends in a dazed stand that says "finish me".</summary>
        private const float DazedFrom = 1.4f;

        private void Reel(ref PoseInput p, ref Body b, float t)
        {
            Vector3 d = p.StaggerDir;
            float power = Mathf.Clamp(p.StaggerPower, 0.3f, 1.8f);
            bool dazed = power >= DazedFrom;
            float peak = dazed ? 0.12f : 0.2f;
            float hit = t < peak ? EOut(t / peak) : 1f - E3((t - peak) / (dazed ? 0.38f : 0.8f));
            hit = Mathf.Clamp01(hit) * Mathf.Min(power, 1.35f);
            // The head follows the chest a moment later.
            float late = Mathf.Clamp01((t - 0.03f) / Mathf.Max(0.05f, peak));
            float whip = hit * (late * 1.6f - 0.6f);
            float back = -d.z, side = d.x, up = Mathf.Max(0f, d.y), down = Mathf.Max(0f, -d.y);
            Body a = b;
            a.Pelvis = new Vector3(b.Pelvis.x + side * 0.05f * _s * hit, b.Pelvis.y + (0.05f * up - 0.05f - 0.13f * down) * _s * hit, b.Pelvis.z - back * 0.06f * _s * hit);
            a.Hips = QMath.AY(side * 16f * hit) * b.Hips;
            a.Spine = QMath.AX((-back * 17f - up * 12f + down * 26f) * hit) * QMath.AY(side * 16f * hit) * QMath.AZ(-side * 13f * hit) * b.Spine;
            a.Chest = QMath.AX((-back * 11f - up * 8f + down * 14f) * hit) * QMath.AY(side * 18f * hit) * QMath.AZ(-side * 8f * hit) * b.Chest;
            a.Head = QMath.AX((-back * 20f - up * 24f + down * 16f) * whip) * QMath.AY(side * 22f * whip) * QMath.AZ(-side * 12f * whip) * b.Head;
            // Arms are left behind by the body, then swing after it.
            Vector3 lag = new Vector3(-side * 0.16f, 0.1f - down * 0.2f + up * 0.16f, back * 0.2f) * hit;
            a.AR = IkArm(ref a, 1, S(0.4f + lag.x, 1.16f + lag.y, 0.02f + lag.z), new Vector3(0.7f, -0.6f, -0.4f));
            a.AL = IkArm(ref a, -1, S(-0.4f + lag.x, 1.18f + lag.y, 0.06f + lag.z), new Vector3(-0.7f, -0.6f, -0.4f));
            // Feet: a real step in the direction of the push, one foot after the other.
            Vector3 ankle = new Vector3(0f, _ankleH, 0f);
            float first = Mathf.Clamp01(t / 0.16f), second = Mathf.Clamp01((t - 0.14f) / 0.2f);
            bool rightFirst = side >= 0f;
            float stepR = (rightFirst ? first : second) * Mathf.Min(1f, power), stepL = (rightFirst ? second : first) * Mathf.Min(1f, power);
            a.LR.Ankle = S(0.14f + side * 0.2f * stepR, 0f, -0.02f - back * 0.27f * stepR) + ankle;
            a.LL.Ankle = S(-0.13f + side * 0.2f * stepL, 0f, 0.04f - back * 0.2f * stepL) + ankle;
            a.LR.Foot = QMath.AY(16f);
            a.LL.Foot = QMath.AY(-12f);
            a.Plant = 1f;
            a.Urgency = 1f;
            float w = Mathf.Max(Mathf.Min(1f, hit * 1.2f), dazed ? SS(0f, 0.1f, t) * (1f - SS(0.86f, 1f, t)) : 0f);
            if (dazed)
            {
                float slump = SS(0.16f, 0.36f, t) * (1f - SS(0.84f, 1f, t));
                float sway = Mathf.Sin(t * 13f);
                a.Pelvis.y -= 0.11f * _s * slump;
                a.Pelvis.x += 0.035f * _s * sway * slump;
                a.Spine = QMath.AX(20f * slump) * QMath.AZ(sway * 5f * slump) * a.Spine;
                a.Chest = QMath.AX(9f * slump) * QMath.AZ(sway * 3f * slump) * a.Chest;
                a.Head = QMath.AX(17f * slump) * QMath.AZ(sway * 9f * slump) * a.Head;
                Arm hangR = IkArm(ref a, 1, S(0.24f, 0.86f, 0.2f), new Vector3(0.5f, -0.4f, -0.6f));
                Arm hangL = IkArm(ref a, -1, S(-0.22f, 0.9f, 0.24f), new Vector3(-0.5f, -0.4f, -0.6f));
                a.AR.Hand = Vector3.Lerp(a.AR.Hand, hangR.Hand, slump);
                a.AL.Hand = Vector3.Lerp(a.AL.Hand, hangL.Hand, slump);
            }
            Blend(ref b, ref a, w);
        }

        /// <summary>A short jolt on top of whatever the body does (a bullet, a splinter): it never interrupts.</summary>
        private void FlinchJolt(ref PoseInput p, ref Body b)
        {
            Vector3 d = p.FlinchDir;
            float k = Mathf.Clamp(p.FlinchPower, 0f, 1.2f);
            b.Spine = QMath.AX(d.z * 7f * k) * QMath.AY(d.x * 6f * k) * b.Spine;
            b.Chest = QMath.AX(d.z * 9f * k) * QMath.AY(d.x * 10f * k) * QMath.AZ(-d.x * 6f * k) * b.Chest;
            b.Head = QMath.AX(d.z * 9f * k - Mathf.Max(0f, d.y) * 12f * k) * QMath.AZ(-d.x * 8f * k) * b.Head;
        }

        /// <summary>The push kick: knee up, sole forward into the middle of the body, back on guard.</summary>
        private void KickPose(ref PoseInput p, ref Body b, float t, float W, float A)
        {
            float R0 = W + A;
            float chamber = SS(0f, W * 0.8f, t) * (1f - SS(R0 + (1f - R0) * 0.35f, R0 + (1f - R0) * 0.75f, t));
            float drive = t < W ? 0f : (t < R0 ? EOut((t - W) / A) : 1f - SS(R0 + (1f - R0) * 0.12f, R0 + (1f - R0) * 0.45f, t));
            Body a = b;
            a.Pelvis = new Vector3(-0.05f * _s * chamber, _h0 - 0.03f * _s, (0.02f * chamber + 0.1f * drive) * _s);
            a.Hips = QMath.AY(-14f * drive + 8f * chamber);
            a.Spine = QMath.AX(-6f * chamber - 15f * drive) * QMath.AY(6f * drive);
            a.Chest = QMath.AX(-2f * chamber - 6f * drive) * QMath.AY(-8f * drive);
            a.Head = QMath.AX(6f * chamber + 14f * drive) * QMath.AY(6f * drive);
            Vector3 ankle = new Vector3(0f, _ankleH, 0f);
            Vector3 rest = S(0.13f, 0f, -0.1f) + ankle, high = S(0.1f, 0.66f, 0.2f), hit = S(0.03f, 0.98f, 0.92f);
            Vector3 foot = Vector3.Lerp(rest, high, chamber);
            a.LR.Ankle = Vector3.Lerp(foot, hit, drive);
            a.LR.KneeDir = new Vector3(0.12f, 0.35f + 0.4f * chamber, 0.9f).normalized;
            a.LR.Foot = QMath.AX(-18f * chamber - 52f * drive);
            a.LR.Lift = 0f;
            a.LL.Ankle = S(-0.07f, 0f, 0.03f) + ankle;
            a.LL.Foot = QMath.AY(-22f);
            a.LL.KneeDir = QMath.AY(-14f) * Vector3.forward;
            // Arms open for balance, the front hand stays near the guard.
            a.AL = IkArm(ref a, -1, S(-0.2f, 1.4f, 0.24f - 0.06f * drive), new Vector3(-0.7f, -0.8f, -0.2f));
            Arm open = IkArm(ref a, 1, S(0.42f, 1.16f, -0.1f - 0.12f * drive), new Vector3(0.7f, -0.5f, -0.6f));
            if (!p.TwoHanded) a.AR = open;
            a.Plant = Mathf.Max(1f - SS(W * 0.15f, W * 0.5f, t), SS(R0 + (1f - R0) * 0.72f, R0 + (1f - R0) * 0.86f, t));
            a.Urgency = 1f;
            float w = Mathf.Min(SS(0f, W * 0.45f, t), 1f - SS(R0 + (1f - R0) * 0.6f, 1f, t));
            Blend(ref b, ref a, w);
        }

        /// <summary>The rising slash: from low beside the right knee up across the body, the blade ends over the left shoulder.</summary>
        private static void RisingKeys(out Key k1, out Key k2, out Key k3)
        {
            k1 = K(34f, 34f, 20f, 0.17f, 0f, 0.05f, V(0.42f, 0.8f, -0.1f), V(0.8f, -0.2f, -0.6f), V(0.35f, -0.55f, -0.76f), V(-0.3f, -0.6f, 0.7f));
            k2 = K(-26f, -30f, -12f, -0.03f, 0.24f, 0f, V(-0.12f, 1.82f, 0.4f), V(0.7f, -0.7f, 0f), V(-0.42f, 0.88f, 0.22f), V(-0.4f, 0.3f, -0.86f));
            k2 = Mid(k2, V(0.2f, 1.16f, 0.52f), V(0.28f, -0.1f, 0.95f));
            k3 = K(-24f, -40f, -8f, 0f, 0.2f, 0f, V(-0.26f, 1.78f, 0.16f), V(0.6f, -0.8f, -0.2f), V(-0.7f, 0.6f, -0.4f), V(0f, -0.5f, -0.86f));
        }
    }
}
