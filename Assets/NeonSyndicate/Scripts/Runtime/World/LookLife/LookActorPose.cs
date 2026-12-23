using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a person at a stop, on the Strip or in the court is doing.</summary>
    public enum LookJob { Stand, Sit, SitGround, Clap, Sweep, Warm, Repair, Dance, Play, Lean, Cook, Talk, Push, Walk }

    /// <summary>A pose for the parts of a body a job needs; the rest stays with the normal animation.</summary>
    public struct LookPose
    {
        /// <summary>True when the legs and the hips are set (sitting, dancing).</summary>
        public bool Legs;
        /// <summary>True when spine and chest are set, and when the arms are set.</summary>
        public bool Trunk, Arms;
        /// <summary>Hips in metres for a body of scale 1; x sideways, y height, z forward.</summary>
        public Vector3 Hips;
        public Quaternion HipsTurn, Spine, Chest, ThighL, ShinL, FootL, ThighR, ShinR, FootR;
        /// <summary>Arm directions in the chest's frame (x right, y up, z forward): upper arm and forearm.</summary>
        public Vector3 UpL, ForeL, UpR, ForeR;
    }

    /// <summary>
    /// The poses of ordinary work and rest, as plain maths: sitting on a bench or on the ground, clapping, sweeping, warming
    /// hands, repairing, dancing, playing a string instrument, leaning, cooking and talking with the hands.
    /// </summary>
    public static class LookActorPose
    {
        /// <summary>Bone lengths of the figure at scale 1, used to put feet on the ground.</summary>
        public const float Thigh = 0.43f, Shin = 0.42f, Ankle = 0.085f, Hip = 0.95f;

        /// <summary>The pose of a job at a time in seconds. Seat is the height of the bench; seed varies people.</summary>
        public static LookPose Solve(LookJob job, float t, float seat, int seed)
        {
            LookPose p = new LookPose();
            p.HipsTurn = p.Spine = p.Chest = p.ThighL = p.ShinL = p.FootL = p.ThighR = p.ShinR = p.FootR = Quaternion.identity;
            p.UpL = new Vector3(-0.12f, -0.97f, 0.08f);
            p.ForeL = new Vector3(-0.04f, -0.96f, 0.26f);
            p.UpR = new Vector3(0.12f, -0.97f, 0.08f);
            p.ForeR = new Vector3(0.04f, -0.96f, 0.26f);
            float phase = (seed & 1023) * 0.37f, breath = Mathf.Sin(t * 1.5f + phase);
            switch (job)
            {
                case LookJob.Sit:
                    Bench(ref p, seat, seed);
                    Trunk(ref p, 5f + breath, Mathf.Sin(t * 0.31f + phase) * 7f, 0f);
                    p.UpL = new Vector3(-0.13f, -0.86f, 0.42f);
                    p.ForeL = new Vector3(0.10f, -0.42f, 0.90f);
                    p.UpR = new Vector3(0.13f, -0.86f, 0.42f);
                    p.ForeR = new Vector3(-0.10f, -0.42f, 0.90f);
                    p.Arms = true;
                    break;
                case LookJob.SitGround:
                    Ground(ref p, (seed & 1) == 0);
                    Trunk(ref p, 11f + breath, Mathf.Sin(t * 0.27f + phase) * 6f, 0f);
                    p.UpL = new Vector3(-0.20f, -0.80f, 0.52f);
                    p.ForeL = new Vector3(0.22f, -0.10f + 0.04f * breath, 0.96f);
                    p.UpR = new Vector3(0.20f, -0.80f, 0.52f);
                    p.ForeR = new Vector3(-0.22f, -0.10f - 0.04f * breath, 0.96f);
                    p.Arms = true;
                    break;
                case LookJob.Clap:
                {
                    // Hands meet quickly and part slowly, with short pauses so a crowd does not clap like one machine.
                    float rate = 2.1f + (seed % 5) * 0.11f, c = Mathf.Repeat(t * rate + phase, 1f);
                    float open = c < 0.22f ? 1f - c / 0.22f : Mathf.Sin((c - 0.22f) / 0.78f * Mathf.PI * 0.5f);
                    if (Mathf.Repeat(t * 0.13f + phase, 1f) > 0.62f) open = 0.35f;
                    Trunk(ref p, 3f + breath, Mathf.Sin(t * 0.7f + phase) * 4f, Mathf.Sin(t * 1.4f + phase) * 2f);
                    p.UpL = new Vector3(-0.17f, -0.84f, 0.51f);
                    p.UpR = new Vector3(0.17f, -0.84f, 0.51f);
                    p.ForeL = Vector3.Lerp(new Vector3(0.80f, 0.40f, 0.45f), new Vector3(0.36f, 0.45f, 0.82f), open);
                    p.ForeR = Vector3.Lerp(new Vector3(-0.80f, 0.40f, 0.45f), new Vector3(-0.36f, 0.45f, 0.82f), open);
                    p.Arms = true;
                    break;
                }
                case LookJob.Sweep:
                {
                    float s = Mathf.Sin(t * 3.4f + phase);
                    Trunk(ref p, 15f, s * 15f, 0f);
                    p.UpR = new Vector3(0.08f + 0.10f * s, -0.86f, 0.50f);
                    p.ForeR = new Vector3(-0.55f + 0.18f * s, 0.02f, 0.84f);
                    p.UpL = new Vector3(-0.05f + 0.12f * s, -0.90f, 0.43f);
                    p.ForeL = new Vector3(0.36f + 0.20f * s, -0.48f, 0.80f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Warm:
                {
                    float rub = Mathf.Sin(t * 5f + phase) * Mathf.Clamp01(Mathf.Sin(t * 0.5f + phase) * 3f);
                    Trunk(ref p, 8f + breath, Mathf.Sin(t * 0.4f + phase) * 3f, 0f);
                    p.UpL = new Vector3(-0.12f, -0.80f, 0.56f);
                    p.ForeL = new Vector3(0.16f + 0.05f * rub, 0.12f + 0.06f * rub, 0.98f);
                    p.UpR = new Vector3(0.12f, -0.80f, 0.56f);
                    p.ForeR = new Vector3(-0.16f + 0.05f * rub, 0.12f - 0.06f * rub, 0.98f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Repair:
                {
                    float w = Mathf.Sin(t * 4.2f + phase), slow = Mathf.Sin(t * 0.6f + phase);
                    Trunk(ref p, 34f + slow * 4f, slow * 8f, 0f);
                    p.UpR = new Vector3(0.12f, -0.46f, 0.88f);
                    p.ForeR = new Vector3(-0.22f + 0.10f * w, -0.35f + 0.16f * w, 0.92f);
                    p.UpL = new Vector3(-0.14f, -0.52f, 0.84f);
                    p.ForeL = new Vector3(0.22f, -0.42f + 0.06f * slow, 0.90f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Dance:
                {
                    float beat = t * 2f * Mathf.PI * 1.05f + phase, s = Mathf.Sin(beat), half = Mathf.Sin(beat * 0.5f);
                    // The knees bend on the beat; both feet stay down.
                    Knees(ref p, 17f + 13f * Mathf.Abs(half), half * 9f);
                    p.Hips.x = half * 0.05f;
                    Trunk(ref p, 4f + 5f * Mathf.Abs(half), -half * 16f, s * 5f);
                    p.UpR = new Vector3(0.74f, 0.10f + 0.45f * half, 0.25f);
                    p.ForeR = new Vector3(0.10f + 0.3f * s, 0.92f, 0.25f);
                    p.UpL = new Vector3(-0.74f, 0.10f - 0.45f * half, 0.25f);
                    p.ForeL = new Vector3(-0.10f + 0.3f * s, 0.75f, 0.45f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Play:
                {
                    float strum = Mathf.Sin(t * 7.2f + phase) * (0.6f + 0.4f * Mathf.Sin(t * 0.9f)), slide = Mathf.Sin(t * 1.1f + phase);
                    Trunk(ref p, 6f + 2f * Mathf.Sin(t * 1.8f), Mathf.Sin(t * 0.9f + phase) * 7f, Mathf.Sin(t * 1.8f + phase) * 2.5f);
                    p.UpR = new Vector3(0.40f, -0.88f, 0.10f);
                    p.ForeR = new Vector3(-0.70f, 0.05f + 0.16f * strum, 0.62f);
                    p.UpL = new Vector3(-0.46f, -0.72f, 0.46f);
                    p.ForeL = new Vector3(-0.22f + 0.10f * slide, 0.62f, 0.70f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Lean:
                    Trunk(ref p, -3f + breath, Mathf.Sin(t * 0.33f + phase) * 5f, 0f);
                    p.UpL = new Vector3(-0.10f, -0.90f, 0.40f);
                    p.ForeL = new Vector3(0.93f, 0.10f, 0.32f);
                    p.UpR = new Vector3(0.10f, -0.88f, 0.44f);
                    p.ForeR = new Vector3(-0.92f, 0.16f, 0.36f);
                    p.Arms = true;
                    break;
                case LookJob.Cook:
                {
                    float a = t * 2.6f + phase;
                    Trunk(ref p, 9f, Mathf.Sin(t * 0.35f + phase) * 12f, 0f);
                    p.UpR = new Vector3(0.14f, -0.80f, 0.56f);
                    p.ForeR = new Vector3(-0.12f + 0.18f * Mathf.Cos(a), -0.08f, 0.95f + 0.10f * Mathf.Sin(a));
                    p.UpL = new Vector3(-0.18f, -0.90f, 0.36f);
                    p.ForeL = new Vector3(0.06f, -0.12f, 0.98f);
                    p.Arms = true;
                    break;
                }
                case LookJob.Talk:
                    Trunk(ref p, 2f + breath, Mathf.Sin(t * 0.6f + phase) * 6f, 0f);
                    p.UpR = new Vector3(0.16f, -0.93f, 0.28f);
                    p.ForeR = new Vector3(-0.05f + 0.26f * Mathf.Sin(t * 1.9f + phase), 0.22f + 0.24f * Mathf.Sin(t * 2.7f), 0.92f);
                    p.Arms = true;
                    break;
                case LookJob.Push:
                {
                    float step = Mathf.Sin(t * 6f);
                    Trunk(ref p, 30f, step * 4f, 0f);
                    p.UpL = new Vector3(-0.10f, -0.05f, 0.99f);
                    p.ForeL = new Vector3(0.02f, 0.12f, 0.99f);
                    p.UpR = new Vector3(0.10f, -0.05f, 0.99f);
                    p.ForeR = new Vector3(-0.02f, 0.12f, 0.99f);
                    p.Arms = true;
                    break;
                }
            }
            return p;
        }

        private static void Trunk(ref LookPose p, float lean, float turn, float roll)
        {
            p.Trunk = true;
            Quaternion half = QMath.AY(turn * 0.5f) * QMath.AX(lean * 0.5f) * QMath.AZ(roll * 0.5f);
            p.Spine = half;
            p.Chest = half;
        }

        /// <summary>Sitting on a seat: thighs level, lower legs down, one foot a little further out.</summary>
        private static void Bench(ref LookPose p, float seat, int seed)
        {
            p.Legs = true;
            p.Hips = new Vector3(0f, seat + 0.09f, 0f);
            // The thigh leans so the knee stands exactly one lower leg above the ground.
            float knee = Mathf.Clamp((Shin + Ankle - p.Hips.y) / Thigh, -0.6f, 0.6f);
            float lift = Mathf.Asin(knee) * Mathf.Rad2Deg;
            float reach = (seed & 2) != 0 ? 12f : 4f;
            p.ThighL = QMath.AY(-7f) * QMath.AX(-90f - lift);
            p.ThighR = QMath.AY(7f) * QMath.AX(-90f - lift);
            p.ShinL = QMath.AX(90f + lift);
            p.ShinR = QMath.AX(90f + lift - reach);
            p.FootR = QMath.AX(reach);
        }

        /// <summary>Sitting on the ground with the knees up, or with crossed legs.</summary>
        private static void Ground(ref LookPose p, bool crossed)
        {
            p.Legs = true;
            p.Hips = new Vector3(0f, 0.14f, 0f);
            if (crossed)
            {
                p.ThighL = QMath.AY(-48f) * QMath.AX(-97f) * QMath.AY(-76f);
                p.ThighR = QMath.AY(48f) * QMath.AX(-97f) * QMath.AY(76f);
                p.ShinL = QMath.AX(122f);
                p.ShinR = QMath.AX(116f);
                p.FootL = p.FootR = QMath.AX(24f);
                return;
            }
            const float up = 143f;
            p.ThighL = QMath.AY(-9f) * QMath.AX(-up);
            p.ThighR = QMath.AY(9f) * QMath.AX(-up);
            p.ShinL = QMath.AX(up - 8f);
            p.ShinR = QMath.AX(up - 14f);
            p.FootL = QMath.AX(8f);
            p.FootR = QMath.AX(14f);
        }

        /// <summary>Standing with bent knees: the hips sink exactly as far as the legs shorten, so the feet stay down.</summary>
        private static void Knees(ref LookPose p, float bend, float turn)
        {
            p.Legs = true;
            float c = Mathf.Cos(bend * Mathf.Deg2Rad);
            p.Hips = new Vector3(0f, Hip - (Thigh + Shin) * (1f - c), 0f);
            p.HipsTurn = QMath.AY(turn);
            p.ThighL = QMath.AY(-turn) * QMath.AZ(-4f) * QMath.AX(-bend);
            p.ThighR = QMath.AY(-turn) * QMath.AZ(4f) * QMath.AX(-bend);
            p.ShinL = p.ShinR = QMath.AX(bend * 2f);
            p.FootL = p.FootR = QMath.AX(-bend);
        }

        /// <summary>Height of the ankle above the ground for a leg of a pose (for tests: feet must be on the ground).</summary>
        public static float AnkleHeight(LookPose p, bool left)
        {
            Quaternion thigh = p.HipsTurn * (left ? p.ThighL : p.ThighR);
            Vector3 knee = p.Hips + thigh * (Vector3.down * Thigh);
            return (knee + thigh * (left ? p.ShinL : p.ShinR) * (Vector3.down * Shin)).y;
        }
    }
}
