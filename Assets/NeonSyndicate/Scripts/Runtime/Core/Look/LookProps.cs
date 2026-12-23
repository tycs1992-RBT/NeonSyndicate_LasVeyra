using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: a few early authored props were drawn as plain crystal from root to leaf. They keep their place, their
    /// size and everything the game knows about them, and a grown tree from the kit is drawn there instead.
    /// </summary>
    public static partial class LookProps
    {
        /// <summary>Draws the kit's version of a placed prop and hides the old one. False when the old prop should stay.</summary>
        internal static bool Swap(string piece, GameObject holder, Vector3 at, float yaw, float scale)
        {
            if (piece != "ShardwoodElder" || holder == null || !LookMats.On || !LookKit.HasLeaves || !LookKit.Has("jacaranda")) return false;
            MeshBuilder notes = new MeshBuilder(1);
            notes.StandIn(-1, "jacaranda", null, LookStandIn.Frame(at, yaw, Vector3.one * (1.12f * scale)));
            for (int i = 0; i < 3; i++)
            {
                float a = (yaw + 40f + i * 118f) * Mathf.Deg2Rad, away = 1.5f + 0.35f * i;
                Vector3 foot = at + new Vector3(Mathf.Sin(a) * away, -0.08f, Mathf.Cos(a) * away);
                notes.StandIn(-1, "cluster_" + (1 + i % 3), "violet", LookStandIn.Frame(foot, yaw + i * 77f, Vector3.one * (1.15f - 0.22f * i)));
            }
            LookBuild.Draw(notes, Mats.Concrete, null, holder.transform);
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            return true;
        }
    }
}
