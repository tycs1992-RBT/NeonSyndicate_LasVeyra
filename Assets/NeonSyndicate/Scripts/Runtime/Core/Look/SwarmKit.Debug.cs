using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A quick look at the swarm bodies in the running game, for the builder.</summary>
    public static partial class SwarmKit
    {
        /// <summary>
        /// Stands the four bodies in a row at a place, near ones in front and far ones 2 m behind them, in a plain colour
        /// of their family, and returns the root (destroy it to clear). The Glass Eye floats at its height.
        /// </summary>
        public static GameObject DebugRow(Vector3 at)
        {
            GameObject root = new GameObject("Swarm bodies (debug)");
            root.transform.position = at;
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                for (int l = 0; l < SwarmMesh.Levels; l++)
                {
                    GameObject g = new GameObject(FileName(k) + (l == 0 ? " near" : " far"));
                    g.transform.SetParent(root.transform, false);
                    g.transform.localPosition = new Vector3((k - 1.5f) * 1.6f, k == (int)SwarmKind.GlassEye ? SwarmMesh.EyeFloats : 0f, l * 2f);
                    g.AddComponent<MeshFilter>().sharedMesh = Body(k, l);
                    g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Solid(BattleFx.Tint((WarFamily)k) * 0.7f, 0.2f);
                }
            Log.Info(Describe());
            return root;
        }

        /// <summary>One line with the triangles and shards of every body.</summary>
        public static string Describe()
        {
            string text = "SwarmKit:";
            for (int k = 0; k < SwarmMesh.Kinds; k++)
                text += " " + FileName(k) + " " + Data(k, 0).Triangles + " and " + Data(k, 1).Triangles + " triangles, " + ShardCount(k) + " shards;";
            return text;
        }
    }
}
