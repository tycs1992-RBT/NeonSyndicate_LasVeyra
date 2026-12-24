using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the things that stand around in story scenes (a ruined gate, lanterns, braziers, market stalls, a watch post) made of
    /// the real parts of the game. They belong to the mission's own object and leave with it; nothing here is solid, like before.
    /// </summary>
    public static partial class LookProps
    {
        private static readonly Color LanternLight = new Color(0.45f, 0.9f, 1f), WarmLight = new Color(1f, 0.62f, 0.26f), EmberLight = new Color(1f, 0.42f, 0.16f);

        /// <summary>Dresses one story scene. False: the old plain shapes are drawn.</summary>
        public static bool Stage(Transform root, SagaSet04L kind)
        {
            if (root == null || !LookKit.On) return false;
            switch (kind)
            {
                case SagaSet04L.ManorFracture:
                case SagaSet04L.Heart:
                    if (!LookKit.Has("cluster_column") || !LookKit.Has("hall_pier")) return false;
                    for (int side = -1; side <= 1; side += 2) Ruin(root, side);
                    return true;
                case SagaSet04L.GhostLights:
                    if (!Has("prop_lantern")) return false;
                    for (int n = 0; n < 5; n++)
                        for (int side = -1; side <= 1; side += 2)
                            Hang(root, new LookPiece("prop_lantern", new Vector3(side * 4.5f, 0f, n * 3f), n * 37f, 1.5f), LanternLight, true);
                    return true;
                case SagaSet04L.Clinic:
                    if (!Has("prop_brazier", "prop_medcase")) return false;
                    for (int side = -1; side <= 1; side += 2) Hang(root, new LookPiece("prop_brazier", new Vector3(side * 2.5f, 0f, 0f), side * 20f, 1f), WarmLight);
                    Hang(root, new LookPiece("prop_medcase", new Vector3(3.15f, 0f, 0.2f), 25f, 1.2f), WarmLight, true);
                    return true;
                case SagaSet04L.Market:
                    if (!Has("prop_stall", "prop_sack", "prop_barrel")) return false;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Hang(root, new LookPiece("prop_stall", new Vector3(side * 3.8f, 0f, 0f), -90f * side), WarmLight);
                        Hang(root, new LookPiece("prop_barrel", new Vector3(side * 3.7f, 0f, 1.95f), side * 40f), WarmLight);
                        Hang(root, new LookPiece("prop_sack", new Vector3(side * 3.35f, 0f, -1.8f), side * 70f, 1.1f), WarmLight, true);
                    }
                    return true;
                case SagaSet04L.Ashline:
                    if (!Has("prop_brazier", "prop_crate", "prop_bench")) return false;
                    Hang(root, new LookPiece("prop_brazier", Vector3.zero, 15f, 1.1f), EmberLight);
                    Hang(root, new LookPiece("prop_crate", new Vector3(-1.7f, 0f, 0.5f), 24f), EmberLight);
                    Hang(root, new LookPiece("prop_crate", new Vector3(1.6f, 0f, 0.7f), -35f), EmberLight);
                    return true;
                default:
                    if (!Has("prop_crate", "prop_radio", "prop_toolbox")) return false;
                    Hang(root, new LookPiece("prop_crate", Vector3.zero, 8f), LanternLight);
                    Hang(root, new LookPiece("prop_radio", new Vector3(0.1f, 0.84f, 0f), 15f), LanternLight, true);
                    Hang(root, new LookPiece("prop_toolbox", new Vector3(0.95f, 0f, 0.25f), 60f, 1.1f), LanternLight, true);
                    return true;
            }
        }

        /// <summary>The lantern in Luma's hand: it hangs from her fingers by its ring.</summary>
        public static bool Carried(Transform root)
        {
            if (root == null || !Has("prop_lantern")) return false;
            Hang(root, new LookPiece("prop_lantern", new Vector3(0f, -0.24f, 0f), 0f, 0.78f), LanternLight, true);
            return true;
        }

        /// <summary>One side of the broken gate: a foot, what is left of the column, the drums that fell, rubble and the crystal that broke it.</summary>
        private static void Ruin(Transform root, int side)
        {
            float tall = side < 0 ? 0.40f : 0.27f;
            Set(root, "hall_pier", "dark", new Vector3(side * 2.5f, 0f, 0f), Quaternion.Euler(0f, side * 6f, 0f), new Vector3(0.88f, 0.72f, 0.68f));
            Set(root, "cluster_column", "dark", new Vector3(side * 2.5f, 0.66f, 0f), Quaternion.Euler(side * 1.5f, side * 11f, side * -2.2f), new Vector3(0.52f, tall, 0.52f));
            Set(root, "cluster_column", "dark", new Vector3(side * 4.4f, 0.4f, -1.1f), Quaternion.Euler(90f, side * 33f, 0f), new Vector3(0.5f, 0.19f, 0.5f));
            Set(root, "cluster_column", "dark", new Vector3(side * 5.9f, 0.34f, 0.9f), Quaternion.Euler(84f, side * -58f, 0f), new Vector3(0.48f, 0.1f, 0.48f));
            Set(root, side < 0 ? "rock_3" : "rock_5", "dark", new Vector3(side * 3.5f, -0.05f, 0.9f), Quaternion.Euler(0f, side * 50f, 0f), new Vector3(1.1f, 0.55f, 0.9f));
            Set(root, side < 0 ? "rock_2" : "rock_4", "dark", new Vector3(side * 1.9f, -0.04f, 1.1f), Quaternion.Euler(0f, side * 130f, 0f), new Vector3(0.55f, 0.32f, 0.5f));
            Set(root, side < 0 ? "cluster_2" : "cluster_5", "teal", new Vector3(side * 3.3f, 0f, -0.75f), Quaternion.Euler(0f, side * 80f, 0f), Vector3.one * (side < 0 ? 1.7f : 1.25f));
            Set(root, side < 0 ? "cluster_7" : "cluster_8", "veil", new Vector3(side * 5.3f, 0f, 0f), Quaternion.Euler(0f, side * 20f, 0f), Vector3.one * 0.8f);
        }

        /// <summary>One copy of a building part, laid in the space of a node and gone with it.</summary>
        private static void Set(Transform root, string part, string style, Vector3 at, Quaternion turn, Vector3 scale)
        {
            LookField.Add(part, style, LookStandIn.Frame(root.TransformPoint(at), root.rotation * turn, scale), root);
        }
    }
}
