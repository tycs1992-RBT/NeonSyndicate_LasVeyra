using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The poses of Ombral the Titan as plain numbers (no engine calls besides Mathf, Vector3 and QMath). A move is a row of
    /// keys; a key is 43 numbers: where the hips are, how the trunk bends, where both wrists and both ankles are. Solve turns a
    /// key into a place and a rotation for each of the 17 bones, measured from the feet of the Titan (x right, y up, z ahead).
    /// Arms and legs are chains of two bones solved towards their targets, so the feet stand where the key puts them.
    /// The key table is written by tools/look/blender/heartfall/titan_pose.py, which holds the same formulas for the pictures.
    /// </summary>
    public static class TitanPose
    {
        public const int Bones = 17, KeySize = 43;

        // <keys> written by tools/look/blender/heartfall/titan_pose.py, do not edit by hand
        private const int NF = 43;
        private const float LUp = 4.6282f, LFore = 6.8029f, LThigh = 2.914f, LShin = 2.722f;
        private static readonly Vector3[] RestAt =
        {
            new Vector3(0f, 6.6f, 0f),   // pelvis
            new Vector3(0f, 7.6f, 0f),   // spine
            new Vector3(0f, 10.6f, 0.9f),   // chest
            new Vector3(0f, 14.5f, 3.1f),   // head
            new Vector3(-3f, 13.3f, 0.8f),   // upperarm_l
            new Vector3(3f, 13.3f, 0.8f),   // upperarm_r
            new Vector3(-3.9f, 8.8f, 0.2f),   // forearm_l
            new Vector3(3.9f, 8.8f, 0.2f),   // forearm_r
            new Vector3(-3.9f, 2.6f, 3f),   // hand_l
            new Vector3(3.9f, 2.6f, 3f),   // hand_r
            new Vector3(-1.9f, 6.3f, 0f),   // thigh_l
            new Vector3(1.9f, 6.3f, 0f),   // thigh_r
            new Vector3(-2.3444f, 3.5041f, 0.6905f),   // shin_l
            new Vector3(2.3444f, 3.5041f, 0.6905f),   // shin_r
            new Vector3(-2.4f, 0.9f, -0.1f),   // foot_l
            new Vector3(2.4f, 0.9f, -0.1f),   // foot_r
            new Vector3(0f, 11.5f, 1.6f),   // heart
        };
        private static readonly Vector3 KneePole = new Vector3(0.25f, 0f, 1f), RestPoleR = new Vector3(0.9f, -4.5f, -0.6f);
        /// <summary>The palm from the wrist, the sole from the ankle, the slit from the chest bone, the right horn tip from the head bone.</summary>
        public static readonly Vector3 PalmAt = new Vector3(0f, -1.25f, 0.15f), SoleAt = new Vector3(0f, -0.9f, 0.5f), SlitAt = new Vector3(0f, 1.1f, 2.55f), HornTipR = new Vector3(1.4f, 3.6f, 0.1f);
        private static readonly int[] MoveFirst = { 0, 1, 6, 11, 16, 22, 28, 35, 42, 49, 56, 63, 68, 73, 78, 79, 83, 88, 92, 96, 102, 107, 111 };
        private static readonly int[] MoveCount = { 1, 5, 5, 5, 6, 6, 7, 7, 7, 7, 7, 5, 5, 5, 1, 4, 5, 4, 4, 6, 5, 4, 5 };
        private static readonly float[] KeyTime = { 0f, 0f, 0.18f, 0.55f, 0.82f, 1f, 0f, 0.5f, 0.62f, 0.78f, 1f, 0f, 0.48f, 0.62f, 0.78f, 1f, 0f, 0.4f, 0.52f, 0.62f, 0.74f, 1f, 0f, 0.4f, 0.52f, 0.62f, 0.74f, 1f, 0f, 0.42f, 0.55f, 0.62f, 0.72f, 0.8f, 1f, 0f, 0.42f, 0.55f, 0.62f, 0.72f, 0.8f, 1f, 0f, 0.42f, 0.55f, 0.62f, 0.72f, 0.8f, 1f, 0f, 0.42f, 0.55f, 0.62f, 0.72f, 0.8f, 1f, 0f, 0.3f, 0.4f, 0.55f, 0.62f, 0.74f, 1f, 0f, 0.16f, 0.3f, 0.88f, 1f, 0f, 0.5f, 0.62f, 0.8f, 1f, 0f, 0.38f, 0.62f, 0.78f, 1f, 0f, 0f, 0.3f, 0.62f, 1f, 0f, 0.1f, 0.2f, 0.32f, 1f, 0f, 0.35f, 0.6f, 1f, 0f, 0.3f, 0.85f, 1f, 0f, 0.45f, 0.55f, 0.62f, 0.76f, 1f, 0f, 0.4f, 0.62f, 0.86f, 1f, 0f, 0.22f, 0.45f, 1f, 0f, 0.25f, 0.5f, 0.86f, 1f };
        private static readonly byte[] KeyEase = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 1, 2, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 1, 2, 0, 0, 0, 1, 2, 0, 0, 1, 2, 0, 0, 0, 2, 1, 0 };
        private static readonly float[] Keys =
        {
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 3.1f, -1.6f, 38f, 0f, 0f, 24f, 0f, 0f, 20f, 0f, 0f, 34f, 0f, 0f, -3.4f, 1.75f, 4.6f, 3.4f, 1.75f, 4.6f, -1f, 0.2f, -0.6f, 1f, 0.2f, -0.6f, -50f, 0f, 0f, -50f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 3.1f, -1.6f, 38f, 0f, 0f, 24f, 0f, 0f, 20f, 0f, 0f, 34f, 0f, 0f, -3.4f, 1.75f, 4.6f, 3.4f, 1.75f, 4.6f, -1f, 0.2f, -0.6f, 1f, 0.2f, -0.6f, -50f, 0f, 0f, -50f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.6f, -0.8f, 24f, 0f, 0f, 18f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -4.6f, 2f, 4.4f, 4.6f, 2f, 4.4f, -1f, 0f, -0.8f, 1f, 0f, -0.8f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.9f, 0.1f, -4f, 0f, 0f, -6f, 0f, 0f, -8f, 0f, 0f, -22f, 0f, 0f, -6.4f, 5f, 0.4f, 6.4f, 5f, 0.4f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 5.6f, -0.4f, 14f, 0f, 0f, 10f, 0f, 0f, 10f, 0f, 0f, 6f, 0f, 0f, -6.8f, 4.4f, 1.6f, 6.8f, 4.4f, 1.6f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.9f, 0.2f, -4f, 0f, 0f, -8f, 0f, 0f, -12f, 0f, 0f, -20f, 0f, 0f, -8.2f, 9.6f, 0.2f, 8.2f, 9.6f, 0.2f, -0.6f, -1f, -0.6f, 0.6f, -1f, -0.6f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.8f, 0.1f, -3f, 0f, 0f, -6f, 0f, 0f, -10f, 0f, 0f, -16f, 0f, 0f, -8.4f, 9f, 0f, 8.4f, 9f, 0f, -0.6f, -1f, -0.6f, 0.6f, -1f, -0.6f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, -3f, 0f, 0f, -6f, 0f, 0f, -8f, 0f, 0f, -26f, 0f, 0f, -5.2f, 3.6f, 0.6f, 5.2f, 3.6f, 0.6f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.3f, 0.3f, 6f, 0f, 0f, 10f, 0f, 0f, 14f, 0f, 0f, 42f, 0f, 0f, -5.6f, 3.4f, -0.8f, 5.6f, 3.4f, -0.8f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.3f, 0.3f, 6f, 0f, 0f, 9f, 0f, 0f, 12f, 0f, 0f, 38f, 0f, 0f, -5.6f, 3.4f, -0.6f, 5.6f, 3.4f, -0.6f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, -8f, 0f, -4f, -16f, 0f, -14f, 0f, 0f, -7.2f, 8.6f, -1.6f, 3.9f, 2.6f, 3f, -1f, -0.2f, -0.8f, 0.9f, -4.5f, -0.6f, -40f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, -8f, 0f, -6f, -18f, 0f, -18f, 0f, 0f, -7.4f, 9.2f, -2f, 3.9f, 2.6f, 3f, -1f, -0.2f, -0.8f, 0.9f, -4.5f, -0.6f, -60f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 2f, 8f, 0f, 2f, 14f, 0f, -26f, 0f, 0f, -2.4f, 15.4f, 8.6f, 3.9f, 2.6f, 3f, -1f, -0.5f, -0.4f, 0.9f, -4.5f, -0.6f, -35f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 2f, 8f, 0f, 4f, 14f, 0f, -22f, 0f, 0f, -2.2f, 14.2f, 8.2f, 3.9f, 2.6f, 3f, -1f, -0.5f, -0.4f, 0.9f, -4.5f, -0.6f, 20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 8f, 0f, -4f, 16f, 0f, -14f, 0f, 0f, -3.9f, 2.6f, 3f, 7.2f, 8.6f, -1.6f, -0.9f, -4.5f, -0.6f, 1f, -0.2f, -0.8f, 0f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 8f, 0f, -6f, 18f, 0f, -18f, 0f, 0f, -3.9f, 2.6f, 3f, 7.4f, 9.2f, -2f, -0.9f, -4.5f, -0.6f, 1f, -0.2f, -0.8f, 0f, 0f, 0f, -60f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 2f, -8f, 0f, 2f, -14f, 0f, -26f, 0f, 0f, -3.9f, 2.6f, 3f, 2.4f, 15.4f, 8.6f, -0.9f, -4.5f, -0.6f, 1f, -0.5f, -0.4f, 0f, 0f, 0f, -35f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 2f, -8f, 0f, 4f, -14f, 0f, -22f, 0f, 0f, -3.9f, 2.6f, 3f, 2.2f, 14.2f, 8.2f, -0.9f, -4.5f, -0.6f, 1f, -0.5f, -0.4f, 0f, 0f, 0f, 20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 8f, 0f, 0f, 12f, 0f, 0f, 28f, 0f, 0f, 0f, 0f, 3f, 12.4f, 5.8f, 5.4f, 3.4f, 0.6f, -0.5f, -0.6f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 10f, 0f, 0f, 14f, 0f, 0f, 34f, 0f, 0f, 0f, 0f, 3.6f, 13f, 5.2f, 5.4f, 3.4f, 0.4f, -0.5f, -0.6f, -1f, 0.9f, -4.5f, -0.6f, -25f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, -2f, 0f, 0f, -6f, 0f, 0f, 0f, 0f, -4f, 13.4f, 9.4f, 3.9f, 2.6f, 3f, -0.8f, -0.6f, -0.6f, 0.9f, -4.5f, -0.6f, -30f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -32f, 0f, 0f, 0f, 0f, -10.6f, 12.6f, 2.6f, 4.6f, 3.2f, 4f, -0.4f, -0.7f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -32f, 0f, 0f, 0f, 0f, -10.2f, 11.6f, 2.2f, 3.9f, 2.6f, 3f, -0.4f, -0.7f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, -8f, 0f, 0f, -12f, 0f, 0f, -28f, 0f, 0f, 0f, 0f, -5.4f, 3.4f, 0.6f, -3f, 12.4f, 5.8f, -0.9f, -4.5f, -0.6f, 0.5f, -0.6f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -34f, 0f, 0f, 0f, 0f, -5.4f, 3.4f, 0.4f, -3.6f, 13f, 5.2f, -0.9f, -4.5f, -0.6f, 0.5f, -0.6f, -1f, 0f, 0f, 0f, -25f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 2f, 0f, 0f, 6f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 4f, 13.4f, 9.4f, -0.9f, -4.5f, -0.6f, 0.8f, -0.6f, -0.6f, 0f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 10f, 0f, 0f, 14f, 0f, 0f, 32f, 0f, 0f, 0f, 0f, -4.6f, 3.2f, 4f, 10.6f, 12.6f, 2.6f, -0.9f, -4.5f, -0.6f, 0.4f, -0.7f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 10f, 0f, 0f, 14f, 0f, 0f, 32f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 10.2f, 11.6f, 2.2f, -0.9f, -4.5f, -0.6f, 0.4f, -0.7f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, 0f, 0f, 12f, 0f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 8f, 0f, 13f, 12f, 0f, 12f, 28f, 0f, -32f, 0f, 0f, 3f, 1.7f, 6.5f, 5.4f, 3.4f, 0.6f, -0.5f, -0.6f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 10f, 0f, 13f, 14f, 0f, 12f, 34f, 0f, -32f, 0f, 0f, 3.6f, 2.3f, 5.9f, 5.4f, 3.4f, 0.4f, -0.5f, -0.6f, -1f, 0.9f, -4.5f, -0.6f, -25f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, -2f, 0f, 12f, -6f, 0f, -32f, 0f, 0f, -4f, 2.7f, 10.1f, 3.9f, 2.6f, 3f, -0.8f, -0.6f, -0.6f, 0.9f, -4.5f, -0.6f, -30f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, -10f, 0f, 13f, -14f, 0f, 12f, -32f, 0f, -32f, 0f, 0f, -10.6f, 1.9f, 3.3f, 4.6f, 3.2f, 4f, -0.4f, -0.7f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, -10f, 0f, 13f, -14f, 0f, 12f, -32f, 0f, -32f, 0f, 0f, -10.2f, 0.9f, 2.9f, 3.9f, 2.6f, 3f, -0.4f, -0.7f, -1f, 0.9f, -4.5f, -0.6f, -20f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, 0f, 0f, 12f, 0f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, 0f, 0f, 12f, 0f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, -8f, 0f, 13f, -12f, 0f, 12f, -28f, 0f, -32f, 0f, 0f, -5.4f, 3.4f, 0.6f, -3f, 1.7f, 6.5f, -0.9f, -4.5f, -0.6f, 0.5f, -0.6f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, -10f, 0f, 13f, -14f, 0f, 12f, -34f, 0f, -32f, 0f, 0f, -5.4f, 3.4f, 0.4f, -3.6f, 2.3f, 5.9f, -0.9f, -4.5f, -0.6f, 0.5f, -0.6f, -1f, 0f, 0f, 0f, -25f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, 2f, 0f, 12f, 6f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 4f, 2.7f, 10.1f, -0.9f, -4.5f, -0.6f, 0.8f, -0.6f, -0.6f, 0f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 10f, 0f, 13f, 14f, 0f, 12f, 32f, 0f, -32f, 0f, 0f, -4.6f, 3.2f, 4f, 10.6f, 1.9f, 3.3f, -0.9f, -4.5f, -0.6f, 0.4f, -0.7f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 10f, 0f, 13f, 14f, 0f, 12f, 32f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 10.2f, 0.9f, 2.9f, -0.9f, -4.5f, -0.6f, 0.4f, -0.7f, -1f, 0f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.9f, -0.9f, 26f, 0f, 0f, 13f, 0f, 0f, 12f, 0f, 0f, -32f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            -1f, 6.5f, 0f, 0f, 0f, 4f, 2f, 0f, -3f, 0f, 0f, 0f, 0f, 0f, 0f, -5.2f, 3.2f, 2.6f, 5.2f, 4f, 2.2f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.5f, 3.2f, 0.6f, 0f, 0f, -10f, 0f,
            -1.2f, 6.6f, 0f, -2f, 0f, 5f, 0f, 0f, -4f, 0f, 0f, 0f, 0f, 0f, 0f, -5.4f, 3.4f, 2.4f, 5.6f, 5f, 1.8f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.6f, 4.4f, 1f, 0f, 0f, -14f, 0f,
            -1.2f, 6.7f, 0f, -3f, 0f, 5f, -2f, 0f, -4f, 0f, 0f, 0f, 0f, 0f, 0f, -5.4f, 3.4f, 2.4f, 5.8f, 5.4f, 1.6f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.6f, 4.5f, 1.2f, 0f, 0f, -16f, 0f,
            0.5f, 5.9f, 0.5f, 8f, 0f, -2f, 6f, 0f, 1f, 4f, 0f, 0f, 0f, 0f, 0f, -4.6f, 2.2f, 3.4f, 4.4f, 2f, 3.8f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.7f, 0.9f, 1.7f, 0f, 0f, 0f, 0f,
            0.4f, 6f, 0.5f, 7f, 0f, -2f, 5f, 0f, 1f, 3f, 0f, 0f, 0f, 0f, 0f, -4.6f, 2.3f, 3.4f, 4.4f, 2.2f, 3.6f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.7f, 0.9f, 1.7f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.2f, -0.2f, 8f, 0f, 0f, 8f, 0f, 0f, 8f, 0f, 0f, 0f, 0f, 0f, -3f, 6.4f, 4f, 3f, 6.4f, 4f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.5f, 0.3f, -5f, 0f, 0f, -8f, 0f, 0f, -14f, 0f, 0f, -14f, 0f, 0f, -7f, 7.6f, -2f, 7f, 7.6f, -2f, -0.8f, -0.8f, -0.6f, 0.8f, -0.8f, -0.6f, -20f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.5f, 0.3f, -5f, 0f, 0f, -8f, 0f, 0f, -14f, 0f, 0f, -14f, 0f, 0f, -7f, 7.6f, -2f, 7f, 7.6f, -2f, -0.8f, -0.8f, -0.6f, 0.8f, -0.8f, -0.6f, -20f, 0f, 0f, -20f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.1f, -0.2f, 8f, 0f, 0f, 8f, 0f, 0f, 8f, 0f, 0f, 20f, 0f, 0f, -4.6f, 5f, 4.6f, 4.6f, 5f, 4.6f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.8f, 0.1f, -4f, 0f, 0f, -6f, 0f, 0f, -10f, 0f, 0f, -38f, 0f, 0f, -6.4f, 16f, 2.4f, 6.4f, 16f, 2.4f, -1f, -0.4f, -0.6f, 1f, -0.4f, -0.6f, -40f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.8f, 0.1f, -4f, 0f, 0f, -6f, 0f, 0f, -9f, 0f, 0f, -34f, 0f, 0f, -6.8f, 15.4f, 2f, 6.8f, 15.4f, 2f, -1f, -0.4f, -0.6f, 1f, -0.4f, -0.6f, -40f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6f, 0.6f, 16f, 0f, 0f, 8f, 0f, 0f, 6f, 0f, 0f, -10f, 0f, 0f, -5f, 5.4f, 6f, 5f, 5.4f, 6f, -1f, 0f, -0.6f, 1f, 0f, -0.6f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.1f, 1.6f, 54f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.8f, 1.5f, 48f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.6f, 1.5f, 50f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.6f, 1.5f, 50f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.6f, 1.5f, 50f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.3f, 0.9f, 52f, 0f, 0f, 14f, 0f, 0f, 10f, 0f, 0f, -52f, 0f, 0f, -7.6f, 1.75f, 9.4f, 7.6f, 1.75f, 9.4f, -1f, 0.5f, -0.5f, 1f, 0.5f, -0.5f, -66f, 0f, 0f, -66f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.8f, -0.8f, 26f, 0f, 0f, 14f, 0f, 0f, 12f, 0f, 0f, -20f, 0f, 0f, -5f, 2f, 5.4f, 5f, 2f, 5.4f, -1f, 0f, -0.8f, 1f, 0f, -0.8f, -40f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0.3f, 5.6f, 0.2f, 8f, -3f, -5f, 6f, 0f, 0f, 4f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 5.4f, 2.4f, 3.6f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.5f, 1.1f, -1.4f, 0f, 0f, 30f, 0f,
            0.5f, 3.8f, 0.4f, 16f, -6f, -4f, 10f, 0f, 0f, 10f, 0f, 0f, -24f, 0f, 0f, -4.2f, 4.6f, 4.4f, 5.6f, 1.75f, 4.6f, -1f, -0.2f, -0.7f, 1f, 0.3f, -0.6f, 0f, 0f, 0f, -55f, 0f, 0f, -2.5f, 0.9f, 1.9f, 2.5f, 1.55f, -2.9f, 0f, 0f, 25f, 0f,
            0.5f, 4f, 0.3f, 16f, -6f, -4f, 10f, 0f, 0f, 10f, 0f, 0f, -24f, 0f, 0f, -4.2f, 4.6f, 4.4f, 5.6f, 1.75f, 4.6f, -1f, -0.2f, -0.7f, 1f, 0.3f, -0.6f, 0f, 0f, 0f, -55f, 0f, 0f, -2.5f, 0.9f, 1.9f, 2.5f, 1.55f, -2.9f, 0f, 0f, 25f, 0f,
            0.5f, 4f, 0.3f, 16f, -6f, -4f, 10f, 0f, 0f, 10f, 0f, 0f, -24f, 0f, 0f, -4.2f, 4.6f, 4.4f, 5.6f, 1.75f, 4.6f, -1f, -0.2f, -0.7f, 1f, 0.3f, -0.6f, 0f, 0f, 0f, -55f, 0f, 0f, -2.5f, 0.9f, 1.9f, 2.5f, 1.55f, -2.9f, 0f, 0f, 25f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 3.4f, -0.4f, 14f, 0f, 0f, 8f, 0f, 0f, 6f, 0f, 0f, 0f, 0f, 0f, -4.6f, 1.9f, 4.4f, 4.6f, 1.9f, 4.4f, -1f, 0f, -0.8f, 1f, 0f, -0.8f, -50f, 0f, 0f, -50f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, 2f, 0f, 0f, 0f, 0f, 0f, -2f, 0f, 0f, -6f, 0f, 0f, -6f, 5f, 3.4f, 6f, 5f, 3.4f, -1f, -0.4f, -0.7f, 1f, -0.4f, -0.7f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -4f, 0f, 0f, -8f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -7.6f, 14.2f, 1.2f, 7.6f, 14.2f, 1.2f, -1f, -0.6f, -0.6f, 1f, -0.6f, -0.6f, -40f, 0f, 30f, -40f, 0f, -30f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -4f, 0f, 0f, -8f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -7.6f, 14.2f, 1.2f, 7.6f, 14.2f, 1.2f, -1f, -0.6f, -0.6f, 1f, -0.6f, -0.6f, -40f, 0f, 30f, -40f, 0f, -30f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, 4f, 0f, 0f, 4f, 0f, 0f, 6f, 0f, 0f, -4f, 0f, 0f, -5f, 11f, 8.4f, 5f, 11f, 8.4f, -1f, -0.6f, -0.4f, 1f, -0.6f, -0.4f, -70f, 0f, 0f, -70f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -6f, 0f, 0f, -8f, 0f, 0f, -8f, 0f, 0f, -12f, 0f, 0f, -2.6f, 9.4f, 4.4f, 2.6f, 9.4f, 4.4f, -1f, -0.5f, -0.5f, 1f, -0.5f, -0.5f, -110f, 0f, 0f, -110f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -6f, 0f, 0f, -8f, 0f, 0f, -8f, 0f, 0f, -12f, 0f, 0f, -2.4f, 9.2f, 4.2f, 2.4f, 9.2f, 4.2f, -1f, -0.5f, -0.5f, 1f, -0.5f, -0.5f, -110f, 0f, 0f, -110f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -4f, 0f, 0f, -8f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -7.6f, 14.2f, 1.2f, 7.6f, 14.2f, 1.2f, -1f, -0.6f, -0.6f, 1f, -0.6f, -0.6f, -40f, 0f, 30f, -40f, 0f, -30f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -8f, 0f, 0f, -10f, 0f, 0f, -12f, 0f, 0f, -20f, 0f, 0f, -1.6f, 16.6f, 2f, 1.6f, 16.6f, 2f, -1f, -0.2f, -0.6f, 1f, -0.2f, -0.6f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -9f, 0f, 0f, -11f, 0f, 0f, -13f, 0f, 0f, -22f, 0f, 0f, -1.6f, 17f, 1.6f, 1.6f, 17f, 1.6f, -1f, -0.2f, -0.6f, 1f, -0.2f, -0.6f, -30f, 0f, 0f, -30f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -0.6f, 22f, 0f, 0f, 18f, 0f, 0f, 16f, 0f, 0f, -30f, 0f, 0f, -2f, 1.9f, 8.2f, 2f, 1.9f, 8.2f, -1f, 0.2f, -0.5f, 1f, 0.2f, -0.5f, -60f, 0f, 0f, -60f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -0.6f, 20f, 0f, 0f, 17f, 0f, 0f, 15f, 0f, 0f, -30f, 0f, 0f, -2f, 1.9f, 8.2f, 2f, 1.9f, 8.2f, -1f, 0.2f, -0.5f, 1f, 0.2f, -0.5f, -60f, 0f, 0f, -60f, 0f, 0f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 2.45f, -1f, -4f, 0f, 0f, -8f, 0f, 0f, -10f, 0f, 0f, -14f, 0f, 0f, -7.6f, 14.2f, 1.2f, 7.6f, 14.2f, 1.2f, -1f, -0.6f, -0.6f, 1f, -0.6f, -0.6f, -40f, 0f, 30f, -40f, 0f, -30f, -2.4f, 0.9f, -1.1f, 2.4f, 0.9f, -1.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 5.7f, -0.3f, 12f, 0f, 0f, 10f, 0f, 0f, 10f, 0f, 0f, 16f, 0f, 0f, -4.4f, 3.4f, 3.8f, 4.4f, 3.4f, 3.8f, -1f, -0.4f, -0.8f, 1f, -0.4f, -0.8f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.8f, 0.3f, -6f, 0f, 0f, -8f, 0f, 0f, -12f, 0f, 0f, -36f, 0f, 0f, -7.8f, 5.6f, -2.2f, 7.8f, 5.6f, -2.2f, -0.8f, -0.6f, -0.8f, 0.8f, -0.6f, -0.8f, -40f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.8f, 0.3f, -5f, 0f, 0f, -7f, 0f, 0f, -11f, 0f, 0f, -32f, 0f, 0f, -7.8f, 5.4f, -2f, 7.8f, 5.4f, -2f, -0.8f, -0.6f, -0.8f, 0.8f, -0.6f, -0.8f, -40f, 0f, 0f, -40f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0.2f, 6.4f, -0.6f, -6f, 5f, 2f, -6f, 4f, 0f, -8f, 6f, 3f, -16f, -8f, 0f, -5.2f, 3.8f, 1.4f, 5f, 3.6f, 1.6f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0.2f, 6.4f, -0.5f, -5f, 4f, 2f, -5f, 3f, 0f, -6f, 5f, 2f, -10f, -6f, 0f, -5f, 3.4f, 1.8f, 4.8f, 3.2f, 2f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -3.9f, 2.6f, 3f, 3.9f, 2.6f, 3f, -0.9f, -4.5f, -0.6f, 0.9f, -4.5f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 6.3f, 0.2f, 6f, 0f, 0f, 8f, 0f, 0f, 10f, 0f, 0f, 34f, 0f, 0f, -4.2f, 2.2f, 3.6f, 4.2f, 2.2f, 3.6f, -0.6f, -1f, -0.4f, 0.6f, -1f, -0.4f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 4.6f, 0.6f, 26f, 0f, 0f, 12f, 0f, 0f, 12f, 0f, 0f, 40f, 0f, 0f, -4.4f, 2f, 5f, 4.4f, 2f, 5f, -0.8f, -0.4f, -0.6f, 0.8f, -0.4f, -0.6f, 0f, 0f, 0f, 0f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 2.5f, 2.6f, 80f, 0f, 0f, 4f, 0f, 0f, 4f, 0f, 0f, -10f, 0f, 14f, -5f, 1.7f, 9.8f, 5f, 1.7f, 9.8f, -1f, 0.6f, -0.2f, 1f, 0.6f, -0.2f, -70f, 0f, 0f, -70f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
            0f, 2.5f, 2.6f, 80f, 0f, 0f, 4f, 0f, 0f, 4f, 0f, 0f, -10f, 0f, 14f, -5f, 1.7f, 9.8f, 5f, 1.7f, 9.8f, -1f, 0.6f, -0.2f, 1f, 0.6f, -0.2f, -70f, 0f, 0f, -70f, 0f, 0f, -2.4f, 0.9f, -0.1f, 2.4f, 0.9f, -0.1f, 0f, 0f, 0f, 0f,
        };
        // </keys>

        private const int Pelvis = 0, Spine = 1, Chest = 2, Head = 3, UpperArmL = 4, ForearmL = 6, HandL = 8, ThighL = 10, ShinL = 12, FootL = 14, Heart = 16;

        /// <summary>What turns the limb bones of the stand back to no rotation (upper arm, forearm, thigh, shin, left then right).</summary>
        private static readonly Quaternion[] RestInverse = MakeRest();

        /// <summary>Where a bone stands in the hunched stand, from the feet.</summary>
        public static Vector3 Rest(int bone) { return RestAt[Mathf.Clamp(bone, 0, Bones - 1)]; }

        /// <summary>The 43 numbers of a move at its time 0 to 1.</summary>
        public static void Sample(int move, float t, float[] key)
        {
            move = Mathf.Clamp(move, 0, MoveFirst.Length - 1);
            t = Mathf.Clamp01(t);
            int first = MoveFirst[move], count = MoveCount[move], at = first + count - 1;
            float u = 1f;
            for (int i = 0; i < count; i++)
            {
                if (t > KeyTime[first + i]) continue;
                at = first + i;
                if (i == 0) u = 1f;
                else
                {
                    float span = KeyTime[at] - KeyTime[at - 1];
                    u = span > 1e-6f ? (t - KeyTime[at - 1]) / span : 1f;
                    switch (KeyEase[at])
                    {
                        case 1: u = u * u; break;
                        case 2: u = 1f - (1f - u) * (1f - u); break;
                        case 3: break;
                        default: u = u * u * (3f - 2f * u); break;
                    }
                }
                break;
            }
            int b = at * NF, a = at > first ? b - NF : b;
            for (int j = 0; j < NF; j++) key[j] = Keys[a + j] + (Keys[b + j] - Keys[a + j]) * u;
        }

        /// <summary>Turns a key into its mirror picture: what the left side did the right side does.</summary>
        public static void Mirror(float[] k)
        {
            k[0] = -k[0];
            for (int i = 3; i < 15; i += 3) { k[i + 1] = -k[i + 1]; k[i + 2] = -k[i + 2]; }
            SwapFlip(k, 15, 18);
            SwapFlip(k, 21, 24);
            for (int j = 0; j < 3; j++)
            {
                float a = k[27 + j], b = k[30 + j];
                k[27 + j] = j == 0 ? b : -b;
                k[30 + j] = j == 0 ? a : -a;
            }
            SwapFlip(k, 33, 36);
            float p = k[39], y = k[40];
            k[39] = k[41]; k[40] = -k[42];
            k[41] = p; k[42] = -y;
        }

        private static void SwapFlip(float[] k, int a, int b)
        {
            float x = k[a], y = k[a + 1], z = k[a + 2];
            k[a] = -k[b]; k[a + 1] = k[b + 1]; k[a + 2] = k[b + 2];
            k[b] = -x; k[b + 1] = y; k[b + 2] = z;
        }

        /// <summary>A key between two keys.</summary>
        public static void Blend(float[] from, float[] to, float u, float[] into)
        {
            for (int j = 0; j < NF; j++) into[j] = from[j] + (to[j] - from[j]) * u;
        }

        /// <summary>
        /// What lies over every move: breathing (clock in seconds), the look of head and chest (degrees, right and down are
        /// positive) and the heavy step (phase in radians, amount 0 to 1: the left foot lifts in the first half of a turn).
        /// </summary>
        public static void Overlay(float[] k, float clock, float gazeYaw, float gazePitch, float stepPhase, float step, float stride)
        {
            float breath = Mathf.Sin(clock * 0.9f);
            k[1] += 0.07f * breath;
            k[9] += 1.3f * Mathf.Sin(clock * 0.9f - 0.6f) + 0.3f * gazePitch;
            k[10] += 0.4f * gazeYaw;
            k[12] += 0.7f * gazePitch;
            k[13] += 0.6f * gazeYaw;
            if (step <= 0.001f) return;
            float s = Mathf.Sin(stepPhase), c = Mathf.Cos(stepPhase);
            float liftL = Mathf.Max(0f, s), liftR = Mathf.Max(0f, -s);
            k[34] += 1.5f * step * liftL;
            k[37] += 1.5f * step * liftR;
            k[35] += -stride * c;
            k[38] += stride * c;
            k[39] += 14f * step * liftL;
            k[41] += 14f * step * liftR;
            // The weight goes over the foot that stands (left lifted: lean right).
            k[0] += 0.7f * step * s;
            k[1] -= 0.25f * step * Mathf.Abs(c);
            k[5] += -3f * step * s;
            k[7] += 5f * step * (stride > 0.01f ? c : 0f);
            k[10] += -6f * step * (stride > 0.01f ? c : 0f);
        }

        /// <summary>Place and rotation of every bone for a key, from the feet of the Titan.</summary>
        public static void Solve(float[] k, Vector3[] pos, Quaternion[] rot)
        {
            Vector3 pel = new Vector3(k[0], k[1], k[2]);
            Quaternion rp = QMath.Euler(k[3], k[4], k[5]);
            Quaternion rs = rp * QMath.Euler(k[6], k[7], k[8]);
            Quaternion rc = rs * QMath.Euler(k[9], k[10], k[11]);
            Quaternion rh = rc * QMath.Euler(k[12], k[13], k[14]);
            pos[Pelvis] = pel; rot[Pelvis] = rp;
            pos[Spine] = pel + rp * (RestAt[Spine] - RestAt[Pelvis]); rot[Spine] = rs;
            pos[Chest] = pos[Spine] + rs * (RestAt[Chest] - RestAt[Spine]); rot[Chest] = rc;
            pos[Head] = pos[Chest] + rc * (RestAt[Head] - RestAt[Chest]); rot[Head] = rh;
            pos[Heart] = pos[Chest] + rc * (RestAt[Heart] - RestAt[Chest]); rot[Heart] = rc;
            for (int side = 0; side < 2; side++)
            {
                int h = 15 + side * 3, p = 21 + side * 3, e = 27 + side * 3, f = 33 + side * 3, fr = 39 + side * 2;
                Vector3 mid, end, normal;
                Vector3 shoulder = pos[Chest] + rc * (RestAt[UpperArmL + side] - RestAt[Chest]);
                TwoBone(shoulder, new Vector3(k[h], k[h + 1], k[h + 2]), LUp, LFore, new Vector3(k[p], k[p + 1], k[p + 2]), out mid, out end, out normal);
                pos[UpperArmL + side] = shoulder; rot[UpperArmL + side] = Basis(mid - shoulder, normal) * RestInverse[side];
                pos[ForearmL + side] = mid; rot[ForearmL + side] = Basis(end - mid, normal) * RestInverse[2 + side];
                pos[HandL + side] = end; rot[HandL + side] = rot[ForearmL + side] * QMath.Euler(k[e], k[e + 1], k[e + 2]);
                Vector3 hip = pel + rp * (RestAt[ThighL + side] - RestAt[Pelvis]);
                TwoBone(hip, new Vector3(k[f], k[f + 1], k[f + 2]), LThigh, LShin, new Vector3(side == 0 ? -KneePole.x : KneePole.x, KneePole.y, KneePole.z), out mid, out end, out normal);
                pos[ThighL + side] = hip; rot[ThighL + side] = Basis(mid - hip, normal) * RestInverse[4 + side];
                pos[ShinL + side] = mid; rot[ShinL + side] = Basis(end - mid, normal) * RestInverse[6 + side];
                pos[FootL + side] = end; rot[FootL + side] = QMath.Euler(k[fr], k[fr + 1], 0f);
            }
        }

        private static Quaternion[] MakeRest()
        {
            Quaternion[] q = new Quaternion[8];
            for (int side = 0; side < 2; side++)
            {
                float sx = side == 0 ? -1f : 1f;
                Vector3 mid, end, normal;
                Vector3 shoulder = RestAt[UpperArmL + side];
                TwoBone(shoulder, RestAt[HandL + side], LUp, LFore, new Vector3(sx * RestPoleR.x, RestPoleR.y, RestPoleR.z), out mid, out end, out normal);
                q[side] = QMath.Inverse(Basis(mid - shoulder, normal));
                q[2 + side] = QMath.Inverse(Basis(end - mid, normal));
                Vector3 hip = RestAt[ThighL + side];
                TwoBone(hip, RestAt[FootL + side], LThigh, LShin, new Vector3(sx * KneePole.x, KneePole.y, KneePole.z), out mid, out end, out normal);
                q[4 + side] = QMath.Inverse(Basis(mid - hip, normal));
                q[6 + side] = QMath.Inverse(Basis(end - mid, normal));
            }
            return q;
        }

        /// <summary>A rotation whose y looks along a bone and whose z is the normal of the plane its limb bends in.</summary>
        private static Quaternion Basis(Vector3 along, Vector3 normal)
        {
            Vector3 a = along.normalized;
            Vector3 s = Vector3.Cross(a, normal).normalized;
            Vector3 n = Vector3.Cross(s, a);
            return QMath.FromBasis(s, a, n);
        }

        /// <summary>A chain of two bones from root towards target: the joint between them, the end it reaches, the plane's normal.</summary>
        private static void TwoBone(Vector3 root, Vector3 target, float l1, float l2, Vector3 pole, out Vector3 mid, out Vector3 end, out Vector3 normal)
        {
            Vector3 d = target - root;
            float len = d.magnitude;
            Vector3 dn = len > 1e-6f ? d / len : Vector3.forward;
            len = Mathf.Max(Mathf.Abs(l1 - l2) + 0.05f, Mathf.Min(len, (l1 + l2) * 0.999f));
            float x = (l1 * l1 - l2 * l2 + len * len) / (2f * len);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            Vector3 perp = pole - dn * Vector3.Dot(pole, dn);
            if (perp.sqrMagnitude < 1e-8f)
            {
                Vector3 other = new Vector3(0.3f, 0.2f, 1f);
                perp = other - dn * Vector3.Dot(other, dn);
            }
            perp.Normalize();
            mid = root + dn * x + perp * h;
            end = root + dn * len;
            normal = Vector3.Cross(dn, perp).normalized;
        }
    }
}
